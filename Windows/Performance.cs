using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    [StructLayout(LayoutKind.Sequential)]
    struct CounterValue { public uint Status; public double Number; }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhOpenQueryW(string? source, UIntPtr data, out IntPtr query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhAddEnglishCounterW(IntPtr query, string path, UIntPtr data, out IntPtr counter);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out CounterValue value);
    [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);

    sealed class Counters : IDisposable
    {
        readonly IntPtr query, disk, queue, commit;
        public Counters()
        {
            if (PdhOpenQueryW(null, 0, out var handle) != 0) return;
            query = handle;
            IntPtr Add(string path) => PdhAddEnglishCounterW(query, path, 0, out var value) == 0 ? value : IntPtr.Zero;
            disk = Add(@"\PhysicalDisk(_Total)\Disk Bytes/sec");
            queue = Add(@"\PhysicalDisk(_Total)\Avg. Disk Queue Length");
            commit = Add(@"\Memory\% Committed Bytes In Use");
            PdhCollectQueryData(query);
        }
        public (double? Rate, double? Queue, double? Commit) Next()
        {
            if (query == IntPtr.Zero || PdhCollectQueryData(query) != 0) return default;
            static double? Value(IntPtr id) => id != IntPtr.Zero &&
                PdhGetFormattedCounterValue(id, 0x200, IntPtr.Zero, out var value) == 0 && value.Status <= 1 &&
                double.IsFinite(value.Number) && value.Number >= 0 ? value.Number : null;
            return (Value(disk) / 1048576, Value(queue), Value(commit));
        }
        public void Dispose() { if (query != IntPtr.Zero) PdhCloseQuery(query); }
    }

    readonly record struct Times(long Idle, long Kernel, long User);
    static Times? CpuNow() => GetActiveProcessorGroupCount() == 1 &&
        GetSystemTimes(out var idle, out var kernel, out var user) ? new(idle, kernel, user) : null;

    internal static double? CpuDelta(long idle, long kernel, long user)
    {
        var total = (double)kernel + user;
        return kernel >= idle && idle >= 0 && user >= 0 && total > 0 ? (total - idle) * 100 / total : null;
    }

    static string? Supply() => GetSystemPowerStatus(out var power) ?
        power.Ac switch { 0 => "Battery", 1 => "Plugged in", _ => null } : null;

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern uint GetWindowThreadProcessId(nint window, out int pid);

    static bool TrackForeground(HashSet<int> seen)
    {
        if (GetWindowThreadProcessId(GetForegroundWindow(), out var pid) == 0 || pid <= 0) return false;
        seen.Add(pid);
        return true;
    }

    static Dictionary<(int Pid, long Start), (string Name, double Cpu)> Processes(out int count)
    {
        var items = Process.GetProcesses();
        count = items.Length;
        var result = new Dictionary<(int, long), (string, double)>();
        foreach (var p in items)
            using (p)
            {
                try
                {
                    if (p.Id != 0 && p.Id != Environment.ProcessId)
                        result[(p.Id, p.StartTime.ToUniversalTime().Ticks)] = (AppInventory.Clean(p.ProcessName), p.TotalProcessorTime.TotalSeconds);
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException) { }
            }
        return result;
    }

    public Task<SystemRun> MeasureAsync(int seconds, IProgress<int>? progress, CancellationToken stop) =>
        Task.Run(async () =>
        {
            if (seconds is < 2 or > 120) throw new ArgumentOutOfRangeException(nameof(seconds));
            stop.ThrowIfCancellationRequested();
            var plan = Try(Scheme);
            var supply = Supply();
            var startup = RunCount(Registry.CurrentUser) + RunCount(Registry.LocalMachine);
            var before = Processes(out _);
            HashSet<int> foreground = [];
            bool known = TrackForeground(foreground);
            bool changed = false;
            using var counters = new Counters();
            var samples = ImmutableArray.CreateBuilder<Reading>();
            var prior = CpuNow();
            var timer = Stopwatch.StartNew();
            for (int i = 1; i <= seconds; i++)
            {
                await Task.Delay(1000, stop);
                known &= TrackForeground(foreground);
                var elapsed = timer.Elapsed.TotalSeconds;
                var now = CpuNow();
                double? cpu = prior is Times a && now is Times b ? CpuDelta(b.Idle - a.Idle, b.Kernel - a.Kernel, b.User - a.User) : null;
                prior = now;
                var (disk, queue, commit) = counters.Next();
                Memory mem = new() { Size = (uint)Marshal.SizeOf<Memory>() };
                bool have = GlobalMemoryStatusEx(ref mem) && mem.Total >= mem.Available;
                var running = Process.GetProcesses();
                foreach (var p in running) p.Dispose();
                samples.Add(new(elapsed, cpu, have ? (mem.Total - mem.Available) / 1073741824d : null,
                    have ? mem.Available / 1073741824d : null, commit, disk, queue, running.Length));
                changed |= Supply() != supply || Try(Scheme) != plan;
                progress?.Report(i);
            }
            stop.ThrowIfCancellationRequested();
            var end = Processes(out _);
            double duration = timer.Elapsed.TotalSeconds;
            var active = end.Where(k => before.ContainsKey(k.Key))
                .Select(k => (k.Key.Pid, Load: new DaDebloater11.Activity(k.Value.Name, (k.Value.Cpu - before[k.Key].Cpu) * 100 / duration)))
                .Where(x => x.Load.CpuPercent > 0).ToArray();
            var top = active.Select(x => x.Load).OrderByDescending(x => x.CpuPercent).Take(6);
            return new SystemRun(samples.ToImmutable(), [.. top], plan, supply, changed, startup)
            {
                Background = known ? WorkloadDetection.Detect(active.Where(x => !foreground.Contains(x.Pid)).Select(x => x.Load)) : null
            };
        }, stop);
}
