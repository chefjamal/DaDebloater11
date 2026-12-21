using System.IO;
using System.IO.Pipes;
using System.Security;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Text.Json;
using DaDebloater11;
using DaDebloater11.Maintenance;
using static DaDebloater11.Maintenance.Protocol;

internal static class MaintenanceTests
{
    const string Sid = "test-user";
    static readonly Entry News = new(Source.Package, "News", "Publisher", "Microsoft.BingNews_1.2.3.4_x64__8wekyb3d8bbwe",
        "1.2.3.4", "Current user", "Microsoft.BingNews_8wekyb3d8bbwe", true, [], InstallState.Installed);
    static readonly Entry Framework = new(Source.Package, "Framework", "Publisher", "Runtime_1.0.0.0_x64__vendor",
        "1.0.0.0", "Current user", "Runtime_vendor", false, [], InstallState.Framework);
    static Request New(ActionKind kind = ActionKind.Remove) => new(kind, News.Family, Guid.NewGuid());
    internal sealed class Storage : IStore
    {
        public readonly Dictionary<string, byte[]> Vault = new() { ["Authentication"] = RandomNumberGenerator.GetBytes(32) };
        public readonly Dictionary<string, byte[]> History = new();
        public byte[]? Get(bool vault, string key) => (vault ? Vault : History).GetValueOrDefault(key);
        public void Put(bool vault, string key, byte[] data) => (vault ? Vault : History)[key] = data;
        public bool HasHistory(string prefix) => History.Keys.Any(k => k.StartsWith(prefix, StringComparison.Ordinal));
    }

    static void CheckLedger(Action<string, bool> check, Receipt removed)
    {
        var req = removed.Ticket.Request;
        var db = new Storage();
        var ledger = new Ledger(Sid, req);
        var intent = removed with { Stage = Stage.Removing };
        ledger.Persist(db, intent);
        check("Sealed intent readback", ledger.Load(db).Item?.Stage == Stage.Removing);
        var first = db.History.Values.Single();
        check("Encrypted identity", !System.Text.Encoding.UTF8.GetString(first).Contains(News.Identity));
        ledger.Persist(db, removed);
        var reopened = new Ledger(Sid, New(ActionKind.Restore));
        check("Reopen verified ledger", reopened.Load(db).Counter == 2 && reopened.Load(db).Item?.Stage == Stage.Removed);
        var head = db.Vault.Single(p => p.Value.Length == 56);
        var current = db.History.Single(pair => pair.Value != first);
        current.Value[0] ^= 1;
        check("Reject broker record corruption", Denied(() => ledger.Load(db)));
        current.Value[0] ^= 1;
        db.History[current.Key] = first;
        check("Reject record replay under later head", Denied(() => ledger.Load(db)));
        db.History[current.Key] = current.Value;
        db.Vault["Authentication"][0] ^= 1;
        check("Reject wrong broker key", Denied(() => ledger.Load(db)));
        db.Vault["Authentication"][0] ^= 1;
        db.Vault.Remove(head.Key);
        check("Reject missing counter", Denied(() => ledger.Load(db)));
        db.Vault[head.Key] = head.Value;
        head.Value[55] ^= 1;
        check("Reject altered digest", Denied(() => ledger.Load(db)));
        head.Value[55] ^= 1;
        check("Isolate accounts", new Ledger("other", req).Load(db).Item == null);
        var restore = New(ActionKind.Restore);
        var next = new Ledger(Sid, restore);
        var restoring = new Receipt(removed.Ticket with { Request = restore }, Stage.Restoring);
        next.Persist(db, restoring);
        next.Persist(db, restoring with { Stage = Stage.Restored });
        check("Protected restore history", next.Load(db).Counter == 4 && db.History.Count == 4);
        check("Reject reused nonce across operations", Denied(() => ledger.Persist(db, intent)));
        var missing = new Storage();
        missing.Vault.Clear();
        check("No initialized key", Denied(() => ledger.Persist(missing, intent)) && missing.History.Count == 0);
    }
    sealed class Point(Action close) : IDisposable { public void Dispose() => close(); }
    sealed class Host(Snapshot basis) : IAuthority
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 19, 1, 0, 0, TimeSpan.Zero);
        public Snapshot Current = basis with { Apps = new([News, Framework], true, []) };
        public Receipt? Last;
        public Storage? Durable;
        public bool EndFails;
        public Action? OnDispatch;
        public int Writes, Calls, Opened, Closed, FailWrite;
        public bool Accept = true, Permit = true, Retain = true, FailPoint, Drop, NoChange, Crash;
        public Action? OnPoint, OnConsent;
        public HashSet<Guid> Seen = [];
        public Task<Snapshot> Inspect() => Task.FromResult(Current);
        public bool Retained(Backup backup) => Retain;
        public bool Approve(Ticket ticket) => Permit;
        public Receipt? Read() => Durable == null ? Last : new Ledger(Sid, request!).Load(Durable).Item;
        public void Persist(Receipt receipt)
        {
            if (++Writes == FailWrite) throw new IOException();
            if (Durable != null)
            {
                new Ledger(Sid, request!).Persist(Durable, receipt);
                return;
            }
            Transitions.Check(Last, receipt, request!, Sid);
            if (receipt.Stage is Stage.Removing or Stage.Restoring)
                Require(Seen.Add(receipt.Ticket.Request.Nonce));
            if (!Drop) Last = receipt;
        }
        public IDisposable BeginRestorePoint()
        {
            if (FailPoint) throw new IOException();
            Opened++;
            OnPoint?.Invoke();
            return new Point(() => { Closed++; if (EndFails) throw new IOException(); });
        }
        Request? request;
        public Task Run(Request? command = null)
        {
            request = command ?? New();
            return Coordinator.Run(this, request, Sid, t =>
            {
                OnConsent?.Invoke();
                return Task.FromResult(Accept);
            }, () =>
            {
                Require(Read()?.Stage == (request.Action == ActionKind.Remove ? Stage.Removing : Stage.Restoring));
                Calls++;
                if (!NoChange)
                {
                    if (request.Action == ActionKind.Remove) Current = Current with { Apps = new([Framework], true, []) };
                    else Current = Current with { Apps = new([News, Framework], true, []) };
                }
                OnDispatch?.Invoke();
                if (Crash) throw new IOException();
                return Task.CompletedTask;
            });
        }
    }

    static bool Denied(Action operation)
    {
        try { operation(); return false; }
        catch (SecurityException) { return true; }
    }

    static async Task<bool> Refused(Host host, Request? request = null)
    {
        try { await host.Run(request); return false; }
        catch (Exception ex) when (ex is SecurityException or IOException or InvalidOperationException) { return true; }
    }

    static async Task RecoveryTests(Action<string, bool> check, Snapshot basis)
    {
        foreach (var failure in new[] { "Dispatch", "Restore point close", "Final record", "Lost payload" })
        {
            var db = new Storage();
            var remove = new Host(basis)
            {
                Durable = db, Crash = failure == "Dispatch", EndFails = failure == "Restore point close",
                FailWrite = failure == "Final record" ? 2 : 0
            };
            if (failure == "Lost payload") remove.OnDispatch = () => remove.Retain = false;
            var original = remove.Current;
            check(failure + " preserves removal intent", await Refused(remove) &&
                remove.Read()?.Stage == Stage.Removing && remove.Calls == 1 && remove.Closed == 1);
            var reconcile = new Host(basis) { Durable = db, Current = remove.Current, Retain = remove.Retain };
            check(failure + " reconciles without deployment", await Refused(reconcile) &&
                reconcile.Read()?.Stage == Stage.Removed && reconcile.Calls == 0 && reconcile.Opened == 0);
            var restore = new Host(basis) { Durable = db, Current = reconcile.Current, Retain = reconcile.Retain };
            if (!restore.Retain)
            {
                check("Missing recovery copy blocks rollback", await Refused(restore, New(ActionKind.Restore)) &&
                    restore.Calls == 0 && restore.Read()?.Stage == Stage.Removed);
                continue;
            }
            restore.Crash = true;
            check(failure + " preserves restoration intent", await Refused(restore, New(ActionKind.Restore)) &&
                restore.Calls == 1 && restore.Read()?.Stage == Stage.Restoring);
            var verify = new Host(basis) { Durable = db, Current = restore.Current };
            check(failure + " verifies original registration after restart", await Refused(verify) &&
                verify.Read()?.Stage == Stage.Restored && verify.Calls == 0 && db.History.Count == 4 &&
                verify.Current.Apps!.Entries.SequenceEqual(original.Apps!.Entries));
            check(failure + " refuses duplicate restore", await Refused(verify, New(ActionKind.Restore)) && verify.Calls == 0);
        }
    }

    internal static async Task Run(Action<string, bool> check, Snapshot basis)
    {
        await ShellTests.Run(check);
        await RecoveryTests(check, basis);
        var request = New();
        var wire = Protocol.Encode(request);
        check("Maintenance remains unenrolled", !Trust.Enrolled && Denied(() => Trust.Self(true)) && Denied(() => Trust.Self(false)));
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(true, false);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        acl.SetOwner(system);
        acl.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.ReadAndExecute, AccessControlType.Allow));
        Trust.ValidateAcl(acl);
        acl.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.Delete, AccessControlType.Allow));
        check("Reject writable installation", Denied(() => Trust.ValidateAcl(acl)));
        var untrusted = new DirectorySecurity();
        untrusted.SetOwner(users);
        untrusted.SetAccessRuleProtection(true, false);
        check("Reject untrusted installation owner", Denied(() => Trust.ValidateAcl(untrusted)));
        check("Untrusted executable refused", Denied(() => Trust.VerifySignature(typeof(MaintenanceTests).Assembly.Location)));
        check("Binary request roundtrip", Decode(wire, request.Nonce) == request);
        check("Stale challenge", Denied(() => Decode(wire, Guid.NewGuid())));
        check("Empty nonce", Denied(() => Protocol.Encode(request with { Nonce = Guid.Empty })));
        check("Reject argument string", Denied(() => Protocol.Encode(request with { Family = "../cmd.exe" })));
        check("No unknown verb", Denied(() => Protocol.Encode(request with { Action = (ActionKind)255 })));
        check("No extra payload", Denied(() => Decode([.. wire, 0], request.Nonce)));
        check("Short frames", Enumerable.Range(0, 19).All(n => Denied(() => Decode(wire.AsSpan(0, n), request.Nonce))));
        foreach (var index in new[] { 0, 1, 2, 3, 18 })
        {
            var changed = wire.ToArray();
            changed[index] ^= 0xff;
            check("Malformed field " + index, Denied(() => Decode(changed, request.Nonce)));
        }
        await Pipe(check, wire);
        var host = new Host(basis);
        await host.Run(request);
        check("Verified registration removal", host.Last?.Stage == Stage.Removed && host.Calls == 1 &&
            host.Writes == 2 && host.Opened == 1 && host.Closed == 1);
        var removed = host.Last!;
        CheckLedger(check, removed);
        var ticket = removed.Ticket;
        var copy = JsonSerializer.Deserialize<Ticket>(JsonSerializer.SerializeToUtf8Bytes(ticket, Options), Options)!;
        check("Stable review digest", Digest(copy).SequenceEqual(Digest(ticket)));
        check("Session bound to consent", !Digest(ticket with { Session = ticket.Session + 1 }).SequenceEqual(Digest(ticket)));
        check("Identity bound to approval", Denied(() => Validate(ticket, request, "another")));
        check("Wrong package family", Denied(() => Validate(ticket with { Original = ticket.Original with { Family = "Microsoft.WindowsStore_8wekyb3d8bbwe" } }, request, Sid)));
        check("Invalid dependency path", Denied(() => Validate(ticket with { Original = ticket.Original with { Dependencies = ["../something"] } }, request, Sid)));
        check("Ticket from future", Denied(() => Fresh(ticket, host.Now.AddSeconds(-1))));
        check("Expiry boundary", Denied(() => Fresh(ticket, host.Now.AddMinutes(2))));
        check("Reject duplicate remove", await Refused(host) && host.Calls == 1);
        check("Reject journal skipping intent", Denied(() => Transitions.Check(null, removed, request, Sid)));
        check("Reject forged receipt", Denied(() => Transitions.Check(removed with { Stage = Stage.Removing },
            removed with { Ticket = ticket with { Issued = host.Now.AddSeconds(1) } }, request, Sid)));
        await host.Run(New(ActionKind.Restore));
        check("Verified exact restoration", host.Last?.Stage == Stage.Restored && host.Calls == 2 && host.Closed == 2);
        check("Persistent replay refusal", await Refused(host, request) && host.Calls == 2);
        check("No blind restore", await Refused(new Host(basis), New(ActionKind.Restore)));
        foreach (var (name, configure) in new (string, Action<Host>)[]
        {
            ("No user consent",h=>h.Accept=false),
            ("Broker decline",h=>h.Permit=false),
            ("No retained package",h=>h.Retain=false),
            ("Failed backup",h=>h.FailWrite=1),
            ("Missing readback",h=>h.Drop=true),
            ("Restore point failed",h=>h.FailPoint=true),
            ("Policy changed",h=>h.OnPoint=()=>h.Current=h.Current with {Managed=true}),
            ("Expired after consent",h=>h.OnConsent=()=>h.Now=h.Now.AddMinutes(3)),
            ("Package lost after backup",h=>h.OnPoint=()=>h.Retain=false),
            ("Unknown management",h=>h.Current=h.Current with {Managed=null}),
            ("Unsupported build",h=>h.Current=h.Current with {Build=0}),
            ("Incomplete inventory",h=>h.Current=h.Current with {Apps=new([News,Framework],false,[])}),
            ("Orphan dependency",h=>h.Current=h.Current with {Apps=new([News with {Dependencies=[Framework.Identity]},Framework],true,[])}),
            ("Reverse dependency",h=>h.Current=h.Current with {Apps=new([News,Framework with {Dependencies=[News.Identity]}],true,[])}),
            ("Unhealthy target",h=>h.Current=h.Current with {Apps=new([News with {State=InstallState.Unhealthy}],true,[])})
        })
        {
            host = new(basis);
            configure(host);
            check(name, await Refused(host) && host.Calls == 0 && host.Opened == host.Closed);
        }
        host = new(basis) { NoChange = true };
        check("No false deployment success", await Refused(host) && host.Last?.Stage == Stage.Removing && host.Closed == 1);
        check("Reconcile unchanged", await Refused(host) && host.Last?.Stage == Stage.Restored && host.Calls == 1);
        host = new(basis) { FailWrite = 2 };
        check("Lost completion", await Refused(host) && host.Last?.Stage == Stage.Removing);
        check("Recover removal without repeating", await Refused(host) && host.Last?.Stage == Stage.Removed && host.Calls == 1);
        host.Crash = true;
        check("Interrupted restoration", await Refused(host, New(ActionKind.Restore)) && host.Last?.Stage == Stage.Restoring);
        check("Reconcile restore without repeating", await Refused(host) && host.Last?.Stage == Stage.Restored && host.Calls == 2);
        host = new(basis);
        await host.Run();
        host.Current = basis with { Apps = new([Framework, News with { Identity = News.Identity.Replace("1.2", "2.2") }], true, []) };
        check("Restoration version drift", await Refused(host, New(ActionKind.Restore)) && host.Calls == 1);
        host = new(basis);
        await host.Run();
        host.Retain = false;
        check("Restore refuses missing payload", await Refused(host, New(ActionKind.Restore)) && host.Calls == 1);
    }

    static async Task Pipe(Action<string, bool> check, byte[] wire)
    {
        string name = "DaDebloater11.test." + Guid.NewGuid().ToString("N");
        using var limit = new CancellationTokenSource(10000);
        using var server = Channel.Listen(name);
        using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        await Task.WhenAll(server.WaitForConnectionAsync(limit.Token), client.ConnectAsync(limit.Token));
        await client.WriteAsync(wire, limit.Token);
        check("Local pipe framing", (await Read(server, wire.Length, limit.Token)).SequenceEqual(wire));
        check("Unapproved pipe peer denied", Denied(() => Trust.CheckClient(server).Dispose()));
        foreach (var size in new[] { -1, 0, 32769, int.MaxValue })
        {
            try { await Read(server, size, limit.Token); throw new Exception("Unbounded read"); }
            catch (SecurityException) { check("Invalid frame size " + size, true); }
        }
    }
}
