using DaDebloater11;
using DaDebloater11.Maintenance;
using System.Security;

internal static class CheckupTests
{
    sealed class TimerClock : TimeProvider
    {
        public long Seconds;
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => Seconds;
    }
    sealed class Echoes : IEchoTransport
    {
        public int Count;
        public Echo Reply = new(EchoState.Success, 4);
        public Task<Echo> SendAsync(Destination target, CancellationToken stop)
        {
            Count++;
            return Task.FromResult(Reply);
        }
    }

    sealed class Host : IServiceHost, IDisposable
    {
        public bool Accept = true, Backup = true, Restart, PointFails;
        public int FailCheck, Checks;
        public string Sequence = "";
        public Queue<ImageCondition> Images = new([ImageCondition.Repairable, ImageCondition.Healthy]);
        public TimerClock Clock = new();
        public bool Expire;
        public MaintenanceTests.Storage Db = new();
        public Task<RepairResult> Run(RepairKind kind = RepairKind.ImageRepair, Guid? nonce = null) =>
            Servicing.Run(this, Db, kind, nonce ?? Guid.NewGuid(), "test", Clock);
        public Task Check()
        {
            if (++Checks == FailCheck) throw new SecurityException();
            if (Expire && Checks == 4) Clock.Seconds += 120;
            return Task.CompletedTask;
        }
        public bool Confirm(RepairGuide guide, bool write)
        {
            Sequence += write ? "B" : "A";
            return write ? Backup : Accept;
        }
        public IDisposable RestorePoint()
        {
            if (PointFails) throw new SecurityException();
            Sequence += "(";
            return this;
        }
        public void Dispose() => Sequence += ")";
        public ImageCondition Scan() { Sequence += "S"; return Images.Dequeue(); }
        public bool Restore() { Sequence += "R"; return Restart; }
        public void Files(bool repair) => Sequence += repair ? "F" : "V";
    }

    sealed class FaultStore(int failure) : IStore
    {
        internal MaintenanceTests.Storage Db = new();
        int writes;
        public byte[]? Get(bool vault, string name) => Db.Get(vault, name);
        public bool HasHistory(string prefix) => Db.HasHistory(prefix);
        public void Put(bool vault, string name, byte[] data)
        {
            if (++writes == failure) throw new System.IO.IOException();
            Db.Put(vault, name, data);
        }
    }

    static void JournalTests(Action<string, bool> check)
    {
        static bool Denied(Action operation)
        {
            try { operation(); return false; }
            catch (SecurityException) { return true; }
        }
        var db = new MaintenanceTests.Storage();
        var journal = new RepairJournal(db);
        var id = Guid.NewGuid();
        const RepairKind kind = RepairKind.ImageRepair;
        var now = DateTimeOffset.UtcNow;
        void Write(RepairResult result) => journal.Save(kind, id, "user", result, now);
        Write(RepairResult.Started);
        check("Repair needs approval record", Denied(() => Write(RepairResult.Restored)));
        check("Different account cannot advance repair", Denied(() => journal.Save(kind, id, "other", RepairResult.Approved, now)));
        check("Different operation cannot advance repair", Denied(() => journal.Save(RepairKind.FileRepair, id, "user", RepairResult.Approved, now)));
        Write(RepairResult.Approved);
        check("No approval replay", Denied(() => Write(RepairResult.Approved)));
        check("No unrelated completion", Denied(() => Write(RepairResult.ReviewCbs)));
        Write(RepairResult.Restored);
        check("No terminal rewrite", Denied(() => Write(RepairResult.Restored)));
        var head = db.Vault[RepairJournal.Head];
        foreach (var offset in new[] { 0, 1, 2, 3, 19, 20, 51 })
        {
            head[offset] ^= 1;
            check("Reject altered servicing checkpoint", Denied(() => journal.CheckNew(Guid.NewGuid())));
            head[offset] ^= 1;
        }
        db.Vault["Authentication"][0] ^= 1;
        check("Reject replaced servicing key", Denied(() => journal.Inspect()));
        db.Vault["Authentication"][0] ^= 1;
        db.History[$"Repair.{id:N}.Restored"][^1] ^= 1;
        check("Reject changed servicing receipt", Denied(() => journal.Inspect()));
        for (int step = 1; step <= 7; step++)
        {
            var store = new FaultStore(step);
            var attempt = new RepairJournal(store);
            bool interrupted = false;
            try
            {
                foreach (var state in new[] { RepairResult.Started, RepairResult.Approved, RepairResult.Restored })
                    attempt.Save(kind, id, "user", state, now);
            }
            catch (System.IO.IOException) { interrupted = true; }
            var opened = new RepairJournal(store.Db);
            check($"Interrupted journal checkpoint {step}", interrupted &&
                (step < 3 ? opened.Inspect() == null : Denied(() => opened.CheckNew(Guid.NewGuid()))));
        }
    }

    static async Task<bool> Refuses(Func<Task> action)
    {
        try { await action(); return false; }
        catch (Exception ex) when (ex is SecurityException or InvalidOperationException or OperationCanceledException) { return true; }
    }

    internal static async Task Run(Action<string, bool> check, Snapshot pc, bool live)
    {
        byte[] stamp=[234,7,12,0,2,0,22,0,17,0,45,0,52,0,155,0];
        var evening=new DateTime(2026,12,22,18,0,0);
        var ssd=new DriveCare("C:","Windows",1L<<40,1L<<39,false,DriveCare.Time(stamp),18);
        check("Drive times come from Windows",ssd.LastRun==new DateTime(2026,12,22,17,45,52) && DriveCare.Time(new byte[16])==null && DriveCare.Time([1])==null && DriveCare.Time([234,7,13,0,2,0,40,0,17,0,45,0,52,0,0,0])==null);
        check("Drive advice fits the drive",ssd.State(evening)=="OK" && !ssd.Detail(evening).Contains("fragmented") && (ssd with { Spinning=true }).State(evening)=="Needs optimizing" &&
            (ssd with { LastRun=null }).State(evening)=="Not done yet" && ssd.State(evening.AddDays(40))=="Due");
        check("Drive tool gets fixed arguments",DriveOptimizer.Arguments(true)=="/AllVolumes /Optimize /PrintProgress" && DriveOptimizer.Arguments(false)=="/AllVolumes /Analyze /PrintProgress");
        var scanner = new WindowsScanner();
        var controls = await scanner.PrivacyAsync(default);
        check("All privacy topics", controls.Select(x => x.Topic).Distinct().Count() == Enum.GetValues<PrivacyTopic>().Length);
        check("Only unique settings links", controls.All(x => x.Destination.StartsWith("ms-settings:") && !x.Destination.Contains('?')) && controls.Select(x => x.Destination).Distinct().Count() == 11);
        check("Policy lock", !(controls[0] with { Locked = true }).CanReview);
        var day = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Local);
        var uses = AppUse.Merge([new("Chat", false, day.AddDays(-9), false), new("Old", true, null, false), new("chat", true, day.AddDays(-1), false), new("Camera", true, day, true)]);
        check("Apps that asked are merged, newest first", uses.Select(u => u.Name).SequenceEqual(["Camera", "Chat", "Old"]) && uses[1].Allowed == true && uses[1].Last == day.AddDays(-1));
        check("App use reads as plain words", AppUse.Summary(uses, day) == "Last used by Camera (in use now) and Chat (yesterday)." && AppUse.Summary([], day) == "No app asked for this yet." && uses[2].When(day) == "");
        check("Without dates the allowed apps are named", AppUse.Summary([new("A", true, null, false), new("B", false, null, false), new("C", true, null, false)], day) == "Allowed for A and C." &&
            AppUse.Summary([new("B", false, null, false)], day) == "Blocked for every app that asked." && AppUse.Summary([new("B", null, null, false)], day) == "No app has access yet.");
        check("Only four topics have an app list", controls.Where(x => x.Uses != null).All(x => x.Topic is PrivacyTopic.Camera or PrivacyTopic.Microphone or PrivacyTopic.Location or PrivacyTopic.Account));
        check("Unknown permission", WindowsScanner.Permission(null) == WindowsScanner.Permission("other"));
        check("Permission hints", WindowsScanner.Permission("Allow").Contains("allows") && WindowsScanner.Permission("Deny").Contains("denies"));
        check("Disk warning", WindowsScanner.DiskState("SSD · 1").Contains("Warning") && WindowsScanner.DiskState("SSD · 2").Contains("Unhealthy"));
        check("Disk unknown", WindowsScanner.DiskState("SSD · 3").EndsWith("Unknown") && WindowsScanner.DiskState("SSD") == "Unavailable");

        var time = new TimerClock();
        var echo = new Echoes();
        var net = new Connectivity(echo, time);
        var tools = new SystemTools(scanner, net);
        tools.SetSnapshot(pc with { Managed = null });
        check("Unknown management", !tools.Personal);
        check("Fixed destinations", Connectivity.Targets.Select(x => x.Address).SequenceEqual(["127.0.0.1", "1.1.1.1", "8.8.8.8"]));
        check("Local default", tools.Target.Id == Destination.Local);
        check("External disclosure", tools.Targets.Skip(1).All(t => t.Disclosure.Contains(t.Address) && t.Disclosure.Contains("source IP")));
        check("No unknown targets", await Refuses(() => Task.FromResult(net.Review((Destination)77))));
        var plan = net.Review(Destination.Cloudflare);
        check("Declined", await Refuses(() => net.RunAsync(plan, false, null, default)));
        check("No reuse", await Refuses(() => net.RunAsync(plan, true, null, default)));
        plan = net.Review(Destination.Google);
        check("Clone denied", await Refuses(() => net.RunAsync(plan with { }, true, null, default)));
        plan = net.Review(Destination.Local);
        time.Seconds = 60;
        check("Expired test", await Refuses(() => net.RunAsync(plan, true, null, default)));
        await tools.Probe(p => { plan = p; return false; });
        check("UI decline consumes approval", await Refuses(() => net.RunAsync(plan, true, null, default)));
        check("Cancellation", await Refuses(() => net.RunAsync(net.Review(Destination.Local), true, null, new(true))) && echo.Count == 0);
        echo.Reply = new(EchoState.Timeout, 4);
        check("Invalid echo", await Refuses(() => net.RunAsync(net.Review(Destination.Local), true, null, default)));
        echo.Reply = new(EchoState.Success, 4);
        var run = net.RunAsync(net.Review(Destination.Local), true, null, default);
        check("No overlap", await Refuses(() => Task.FromResult(net.Review(Destination.Local))));
        var result = await run;
        check("Ten replies", result.Received == 10 && result.Loss == 0 && result.Jitter == 0);
        var mixed = new PingReport(tools.Targets[1], [new(EchoState.Success, 1), new(EchoState.Success, 4), new(EchoState.Timeout), new(EchoState.Success, 20), new(EchoState.LocalError)]);
        check("No bridging over loss", mixed.Jitter == 3 && mixed.Loss == 25 && mixed.Median == 4 && mixed.Errors == 1);
        var errors = new PingReport(tools.Target, [new(EchoState.LocalError)]);
        check("No false zero", errors.Median == null && errors.Loss == null && errors.Jitter == null);
        check("All timed out", (errors with { Replies = [new(EchoState.Timeout)] }).Loss == 100);
        var adapter = new Adapter("test", "virtual", "Up", null, [], [], false);
        check("Missing address", adapter.Hint.Contains("DHCP"));
        check("Missing gateway", (adapter with { HasAddress = true }).Hint.Contains("gateway"));
        check("Missing DNS", (adapter with { HasAddress = true, Gateways = ["test"] }).Hint.Contains("DNS"));

        var ok = new Health(false, true, 10, []);
        var today = new DateOnly(2026, 12, 19);
        check("Basic service checks", RepairPolicy.Block(pc, ok, today) == null);
        foreach (var bad in new Health?[] { null, ok with { Reboot = true }, ok with { Reboot = null }, ok with { OnAc = false }, ok with { OnAc = null }, ok with { FreePercent = 9.9 }, ok with { FreePercent = null }, ok with { FreePercent = double.NaN } })
            check("Unsafe health gate", RepairPolicy.Block(pc, bad, today) != null);
        foreach (var bad in new Snapshot?[] { null, pc with { Managed = true }, pc with { Managed = null }, pc with { Client = false } })
            check("Host gate", RepairPolicy.Block(bad, ok, today) != null);
        var nonce = Guid.NewGuid();
        foreach (var kind in Enum.GetValues<RepairKind>())
            check("Wire " + kind, Servicing.Parse(Servicing.Frame(kind, nonce), nonce) == kind);
        var frame = Servicing.Frame(RepairKind.FileCheck, nonce);
        foreach (byte[] bad in new byte[][] { [], frame[..18], [.. frame, 0], [1, .. frame[1..]], [2, 9, .. frame[2..]], [2, 1, 1, .. frame[3..]], Servicing.Frame(RepairKind.FileCheck, Guid.NewGuid()) })
            check("Malformed servicing frame", await Refuses(() => Task.FromResult(Servicing.Parse(bad, nonce))));
        var host = new Host();
        check("DISM verification order", await host.Run(nonce: nonce) == RepairResult.Restored && host.Sequence == "ASB(RS)");
        check("Journal complete", host.Db.History.Count == 3 &&
            new RepairJournal(host.Db).Inspect() == new RepairCheckpoint(nonce, RepairKind.ImageRepair, RepairResult.Restored));
        JournalTests(check);
        check("Nonce replay", await Refuses(() => host.Run(nonce: nonce)));
        host.Db.Vault.Remove("Repair.Pending");
        check("Missing checkpoint", await Refuses(() => host.Run()));
        host = new() { Accept = false };
        check("Decline scan", await host.Run() == RepairResult.Declined && host.Db.History.Count == 0);
        host = new() { Backup = false };
        check("Decline backup", await host.Run() == RepairResult.Declined && host.Sequence == "ASB");
        host = new() { Images = new([ImageCondition.Healthy]) };
        check("No unnecessary repair", await host.Run() == RepairResult.Healthy && host.Sequence == "AS");
        host = new() { Images = new([ImageCondition.NonRepairable]) };
        check("Unrepairable", await host.Run() == RepairResult.NonRepairable && host.Sequence == "AS");
        host = new() { Restart = true };
        check("Restart pending", await host.Run() == RepairResult.RestartRequired && host.Sequence == "ASB(R)");
        host = new();
        check("Image scan only", await host.Run(RepairKind.ImageScan) == RepairResult.Repairable && host.Sequence == "AS");
        host = new();
        check("File scan only", await host.Run(RepairKind.FileCheck) == RepairResult.ReviewCbs && host.Sequence == "AV");
        host = new();
        check("File repair needs healthy store", await host.Run(RepairKind.FileRepair) == RepairResult.Repairable && host.Sequence == "AS");
        host = new() { Images = new([ImageCondition.Healthy]) };
        check("SFC verification order", await host.Run(RepairKind.FileRepair) == RepairResult.ReviewCbs && host.Sequence == "ASVB(FV)");
        foreach (var blocked in new Host[] { new() { PointFails = true }, new() { FailCheck = 3 }, new() { FailCheck = 4 }, new() { Expire = true } })
        {
            check("No writes on failed checks", await Refuses(() => blocked.Run()) && !blocked.Sequence.Contains('R'));
            check("Interrupted journal", await Refuses(() => blocked.Run()) &&
                new RepairJournal(blocked.Db).Inspect() is { Pending: true });
        }
        host = new();
        host.Db.Vault.Clear();
        check("Missing protected key", await Refuses(() => host.Run()) && host.Checks == 0);
        if (!live) return;
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var stop = limit.Token;
        var health = await scanner.HealthAsync(stop).WaitAsync(stop);
        foreach (var f in health.Findings) Console.WriteLine($"Health {f.Label} = {(f.Value == "Unavailable" ? "Unavailable" : "Read")}");
        check("Local health", health.Findings.Length == (health.FreePercent < 10 ? 11 : 10) &&
            health.Findings.All(f=>f.Label != "System volume") &&
            health.Findings.Any(f=>f.Label=="Low disk space") == (health.FreePercent < 10) &&
            health.Findings.All(f => !string.IsNullOrWhiteSpace(f.Value)) && health.FreePercent is > 0 and <= 100);
        check("Adapter inventory", !(await scanner.AdaptersAsync(stop)).IsDefault);
        var catalog = await scanner.CachedUpdatesAsync(stop).WaitAsync(stop);
        Console.WriteLine(catalog);
        check("Catalog response", catalog.Contains("catalog"));
        var local = WindowsScanner.NetworkTest();
        check("Loopback integration", (await local.RunAsync(local.Review(Destination.Local), true, null, stop)).Received == 10);
    }
}
