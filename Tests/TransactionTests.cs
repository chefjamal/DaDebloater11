using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using DaDebloater11.Transactions;
using static DaDebloater11.Transactions.Operation;

static class TransactionTests
{
    static readonly Value old = new(Kind.Text, "original-λ-🔬");
    static readonly Value other = new(Kind.DWord, "4294967295");
    static readonly Access user = new("test-user", 1, true, true, true, false, false);

    sealed class Clock : TimeProvider
    {
        public long Now;
        public override long GetTimestamp() => Now;
    }

    sealed class Device : ISimulation
    {
        public Access Access = user;
        public readonly Dictionary<Operation, Value> Values = new() { [CompactLabels] = old };
        public readonly List<Operation> Writes = [];
        public Action? Before, After;
        public bool Ignore;
        public Access Inspect() => Access;
        public Value Read(Operation id) => Values.GetValueOrDefault(id, Value.Missing);
        public bool CompareExchange(Operation id, Value expected, Value replacement)
        {
            Before?.Invoke();
            if (Read(id) != expected) return false;
            Writes.Add(id);
            if (!Ignore) Values[id] = replacement;
            After?.Invoke();
            return true;
        }
    }

    sealed class MemoryJournal : IJournal
    {
        public Guid Session { get; } = Guid.NewGuid();
        public ImmutableArray<Checkpoint> Records = [];
        public int FailAt = -1;
        public bool Drop;
        public Action? After;
        public ImmutableArray<Checkpoint> History() => Records;
        public void Append(Checkpoint next)
        {
            if (next.Sequence == FailAt) throw new IOException("Storage unavailable");
            if (!Drop) Records = Records.Add(next);
            After?.Invoke();
        }
    }

    sealed class Rig
    {
        public readonly Device Device = new();
        public readonly MemoryJournal Log = new();
        public readonly Clock Clock = new();
        public Coordinator Engine { get; }
        public Rig() => Engine = Restart();
        public Coordinator Restart() => new(Device, Log, Clock);
        public void Apply() => Engine.Confirm(Engine.Preview(Layout, CompactLabels), true);
        public bool Original => Device.Read(Layout) == Value.Missing && Device.Read(CompactLabels) == old;
    }

    static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }

    public static void Run(Action<string, bool> check)
    {
        var rig = new Rig();
        var e = rig.Engine;
        var review = e.Preview(Layout, CompactLabels);
        check("Exact diff without writes", review.Changes[0].From == Value.Missing &&
            review.Changes[1].From == old && rig.Log.Records.IsEmpty && rig.Device.Writes.Count == 0);
        check("Declined", Throws<SecurityException>(() => e.Confirm(review, false)));
        check("Consumed decline", Throws<SecurityException>(() => e.Confirm(review, true)));
        review = e.Preview(Layout);
        check("Reconstructed approval", Throws<SecurityException>(() => e.Confirm(review with { }, true)));
        review = e.Preview(Layout);
        e.Preview(Layout, CompactLabels);
        check("Superseded approval", Throws<SecurityException>(() => e.Confirm(review, true)));
        review = e.Preview(Layout);
        rig.Clock.Now += rig.Clock.TimestampFrequency * 120;
        check("Expired approval", Throws<SecurityException>(() => e.Confirm(review, true)));
        check("No unknown operation", Throws<SecurityException>(() => e.Preview(Layout, (Operation)999)));
        check("No missing prerequisite", Throws<SecurityException>(() => e.Preview(CompactLabels)));
        check("No conflicting labels", Throws<SecurityException>(() => e.Preview(Layout, CompactLabels, SpaciousLabels)));
        check("Duplicate operation", Throws<SecurityException>(() => e.Preview(Layout, Layout)));
        check("No empty request", Throws<SecurityException>(() => e.Preview()));
        check("No backup to restore", Throws<InvalidOperationException>(() => e.PreviewRestore()));
        foreach (var bad in new[] { user with {Elevated=true},user with {Local=false},user with {Authenticated=false},
            user with {Managed=true},user with {Managed=null},user with {Supported=false},
            user with {LogonSession=2},user with {Principal="other"} })
        {
            rig.Device.Access = user;
            review = e.Preview(Layout);
            rig.Device.Access = bad;
            check("Reject context " + bad, Throws<SecurityException>(() => e.Confirm(review, true)) && rig.Original);
        }
        rig.Device.Access = user;
        foreach (var bad in new[] { new Value(Kind.Missing,"data"), new(Kind.DWord,"-1"),new(Kind.DWord,"001"),
            new(Kind.Text,new string('X',1025)),new((Kind)99,""),new(Kind.Text,"a\0b") })
        {
            rig.Device.Values[Layout] = bad;
            check("Malformed original " + bad.Kind, Throws<InvalidDataException>(() => e.Preview(Layout)));
        }
        rig = new();
        e = rig.Engine;
        review = e.Preview(Layout, CompactLabels);
        rig.Device.Values[CompactLabels] = other;
        check("All values rechecked before backup", Throws<InvalidOperationException>(() => e.Confirm(review, true))
            && rig.Log.Records.IsEmpty);
        rig.Device.Values[CompactLabels] = old;
        rig.Log.Drop = true;
        check("Silent backup loss", Throws<InvalidDataException>(rig.Apply) && rig.Original);
        rig.Log.Drop = false;
        rig.Log.After = () => rig.Device.Access = user with { Managed = true };
        check("Policy changed during backup", Throws<SecurityException>(rig.Apply) && rig.Original);
        rig = new();
        rig.Device.Values[Layout] = other;
        rig.Device.Values[SpaciousLabels] = new(Kind.Text, "");
        e = rig.Engine;
        e.Confirm(e.Preview(Layout, SpaciousLabels), true);
        e.Confirm(e.PreviewRestore(), true);
        check("Exact DWORD and empty text restored", rig.Device.Read(Layout) == other &&
            rig.Device.Read(SpaciousLabels) == new Value(Kind.Text, ""));
        rig = new();
        rig.Device.Values[Layout] = Policy.Target(Layout);
        rig.Device.Values[CompactLabels] = Policy.Target(CompactLabels);
        rig.Apply();
        check("Already configured without writes", rig.Device.Writes.Count == 0 &&
            rig.Engine.PreviewRestore().Changes.IsEmpty);
        rig = new();
        rig.Device.Before = () => rig.Device.Values[Layout] = other;
        check("Compare exchange race", Throws<InvalidOperationException>(rig.Apply) && rig.Device.Read(Layout) == other);
        check("Unrelated state preserved", Throws<InvalidOperationException>(() => rig.Restart().PreviewRestore()));
        rig = new();
        rig.Device.Ignore = true;
        check("Failed verification leaves intent", Throws<InvalidOperationException>(rig.Apply) &&
            rig.Log.Records.Last().Steps[0].Phase == Phase.Applying);
        rig = new();
        using var cancel = new CancellationTokenSource();
        rig.Device.After = cancel.Cancel;
        e = rig.Engine;
        check("Cancellation between verified steps", Throws<OperationCanceledException>(() =>
            e.Confirm(e.Preview(Layout, CompactLabels), true, cancel.Token)) && rig.Device.Writes.Count == 1 &&
            rig.Log.Records.Last().Steps[0].Phase == Phase.Applied);
        e.Confirm(e.PreviewRestore(), true);
        check("Cancelled transaction recovery", rig.Original);

        rig = new();
        e = rig.Engine;
        review = e.Preview(Layout, CompactLabels);
        e.Confirm(review, true);
        check("No approval replay", Throws<SecurityException>(() => e.Confirm(review, true)));
        check("Cannot reuse session", Throws<InvalidOperationException>(() => e.Preview(Layout)));
        check("Prerequisite rollback blocked", Throws<InvalidOperationException>(() => e.PreviewRestore(Layout)));
        check("Outside session", Throws<SecurityException>(() => e.PreviewRestore(SpaciousLabels)));
        review = e.PreviewRestore(CompactLabels);
        rig.Device.Values[CompactLabels] = other;
        check("Drift after rollback preview", Throws<InvalidOperationException>(() => e.Confirm(review, true)) &&
            rig.Device.Read(CompactLabels) == other);
        rig.Device.Values[CompactLabels] = Policy.Target(CompactLabels);
        e.Confirm(e.PreviewRestore(CompactLabels), true);
        check("Single restore", rig.Device.Read(CompactLabels) == old && rig.Device.Read(Layout) == Policy.Target(Layout));
        rig.Device.Values[CompactLabels] = other;
        check("Dependent drift after individual restore", Throws<InvalidOperationException>(() => e.PreviewRestore()));
        rig.Device.Values[CompactLabels] = old;
        rig.Device.Access = user with { Principal = "other" };
        check("Recovery principal mismatch", Throws<SecurityException>(() => rig.Restart().PreviewRestore()));
        rig.Device.Access = user;
        e.Confirm(e.PreviewRestore(), true);
        e.Confirm(e.PreviewRestore(), true);
        check("Idempotent reverse rollback", rig.Original && rig.Device.Writes.SequenceEqual([Layout, CompactLabels, CompactLabels, Layout]));
        rig = new();
        rig.Device.Values[Layout] = Policy.Target(Layout);
        rig.Apply();
        rig.Engine.Confirm(rig.Engine.PreviewRestore(), true);
        check("No ownership of unchanged values", rig.Device.Writes.SequenceEqual([CompactLabels, CompactLabels]));
        for (int fail = 0; fail < 9; fail++)
        {
            rig = new();
            rig.Log.FailAt = fail;
            bool failed = Throws<IOException>(() =>
            {
                rig.Apply();
                rig.Engine.Confirm(rig.Engine.PreviewRestore(), true);
            });
            rig.Log.FailAt = -1;
            var recovered = rig.Restart();
            if (fail > 0) recovered.Confirm(recovered.PreviewRestore(), true);
            check($"Journal failure at record {fail}", failed && rig.Original &&
                (fail > 1 || rig.Device.Writes.Count == 0));
        }
        for (int fail = 1; fail <= 4; fail++)
        {
            rig = new();
            rig.Device.After = () => { if (rig.Device.Writes.Count == fail) throw new IOException(); };
            bool interrupted = Throws<IOException>(() =>
            {
                rig.Apply();
                rig.Engine.Confirm(rig.Engine.PreviewRestore(), true);
            });
            rig.Device.After = null;
            e = rig.Restart();
            e.Confirm(e.PreviewRestore(), true);
            check($"Crash after mutation {fail}", interrupted && rig.Original);
        }
        rig = new();
        rig.Log.After = () =>
        {
            if (rig.Log.Records.Length == 4) rig.Device.Values[Layout] = other;
        };
        check("Prerequisite drift during intent", Throws<InvalidOperationException>(rig.Apply) &&
            rig.Device.Writes.SequenceEqual([Layout]) && rig.Device.Read(Layout) == other);
        Disk(check);
        AcrossProcesses(check);
    }

    // Exit without disposing the lease or recording the verify result, like a terminated client.
    internal static void Interrupt()
    {
        using var journal = new DiskJournal();
        var device = new Device();
        var engine = new Coordinator(device, journal, TimeProvider.System);
        device.After = () =>
        {
            Console.WriteLine(journal.Session.ToString("N"));
            Console.Out.Flush();
            Environment.Exit(73);
        };
        engine.Confirm(engine.Preview(Layout, CompactLabels), true);
    }

    static void AcrossProcesses(Action<string, bool> check)
    {
        var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Tests.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };
        start.ArgumentList.Add("--interrupt-simulation");
        using var child = Process.Start(start) ?? throw new IOException();
        if (!child.WaitForExit(30000) || child.ExitCode != 73) throw new IOException("Child simulation failed");
        var id = Guid.ParseExact(child.StandardOutput.ReadToEnd().Trim(), "N");
        check("Discover interrupted session", DiskJournal.Discover().Contains(id));
        using var journal = new DiskJournal(id);
        check("Interrupted process left intent", journal.History().Last().Steps[0].Phase == Phase.Applying);
        var device = new Device();
        device.Values[Layout] = Policy.Target(Layout);
        var engine = new Coordinator(device, journal, TimeProvider.System);
        engine.Confirm(engine.PreviewRestore(), true);
        check("Fresh process recovery from simulated live state", device.Read(Layout) == Value.Missing &&
            device.Writes.SequenceEqual([Layout]) && journal.History().Last().Steps.All(s => s.Phase == Phase.Restored));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern bool CreateHardLinkW(string link, string existing, IntPtr security);

    static void Disk(Action<string, bool> check)
    {
        var device = new Device();
        Guid id;
        using (var journal = new DiskJournal())
        {
            id = journal.Session;
            check("Exclusive lease", Throws<IOException>(() => { using var duplicate = new DiskJournal(id); }));
            var engine = new Coordinator(device, journal, TimeProvider.System);
            device.After = () => throw new IOException();
            check("Disk interruption", Throws<IOException>(() => engine.Confirm(engine.Preview(Layout, CompactLabels), true)));
        }
        device.After = null;
        var folder = DiskJournal.Folder(id);
        var first = Path.Combine(folder, "00.record");
        var last = Path.Combine(folder, "01.record");
        var original = File.ReadAllBytes(first);
        check("No plaintext in backup", !System.Text.Encoding.UTF8.GetString(original).Contains("original"));
        File.WriteAllText(Path.Combine(folder, "test.pending"), "torn staging");
        using (var journal = new DiskJournal(id))
        {
            var engine = new Coordinator(device, journal, TimeProvider.System);
            engine.Confirm(engine.PreviewRestore(), true);
            check("Reopen encrypted backup and recover", device.Read(Layout) == Value.Missing &&
                device.Read(CompactLabels) == old && journal.History().Last().Steps.All(s => s.Phase == Phase.Restored));
            var state = journal.History().Last();
            check("Reject forged target", Throws<InvalidDataException>(() => journal.Append(state with
            {
                Sequence = state.Sequence + 1,
                Steps = state.Steps.SetItem(0, state.Steps[0] with { Target = other })
            })));
            check("Reject forged transition", Throws<InvalidDataException>(() => journal.Append(state with
            {
                Sequence = state.Sequence + 1,
                Steps = state.Steps.SetItem(0, state.Steps[0] with { Phase = Phase.Applied })
            })));
            var changed = original.ToArray();
            changed[changed.Length / 2] ^= 1;
            File.WriteAllBytes(first, changed);
            check("Corrupt ciphertext", Throws<CryptographicException>(() => journal.History()));
            File.WriteAllBytes(first, File.ReadAllBytes(last));
            check("Reordered record", Throws<CryptographicException>(() => journal.History()));
            File.WriteAllBytes(first, original);
            var tail = Path.Combine(folder, $"{state.Sequence:D2}.record");
            var bytes = File.ReadAllBytes(tail);
            File.Move(tail, tail + ".pending");
            check("Detect missing final record", Throws<InvalidDataException>(() => journal.History()));
            File.WriteAllBytes(tail, bytes);
            File.WriteAllBytes(Path.Combine(folder, "08.record"), [1]);
            check("Sequence gap", Throws<InvalidDataException>(() => journal.History()));
        }
        using var another = new DiskJournal();
        File.WriteAllBytes(Path.Combine(DiskJournal.Folder(another.Session), "00.record"), original);
        check("Cross-session copy", Throws<CryptographicException>(() => another.History()));
        check("Empty session refused", Throws<ArgumentException>(() => { using var empty = new DiskJournal(Guid.Empty); }));
        Guid marker;
        using (var j = new DiskJournal())
        {
            marker = j.Session;
            var engine = new Coordinator(new Device(), j, TimeProvider.System);
            engine.Confirm(engine.Preview(Layout), true);
        }
        var dir = DiskJournal.Folder(marker);
        using (var file = File.OpenWrite(Path.Combine(dir, "session.lock"))) file.SetLength(64);
        using (var j = new DiskJournal(marker))
        {
            check("Recover rename before commit marker", j.History().Length == 3);
            var record = Path.Combine(dir, "00.record");
            if (!CreateHardLinkW(Path.Combine(dir, "alias"), record, IntPtr.Zero))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),
                    "Cannot create hard-link fixture. Run on a local NTFS volume with hard-link creation allowed.");
            check("Reject hard-linked backup", Throws<SecurityException>(() => j.History()));
        }
        using (var file = File.OpenWrite(Path.Combine(dir, "session.lock"))) file.SetLength(95);
        using (var j = new DiskJournal(marker))
            check("Reject partial commit marker", Throws<InvalidDataException>(() => j.History()));
    }
}
