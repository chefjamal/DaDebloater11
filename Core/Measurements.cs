using System.Collections.Immutable;

namespace DaDebloater11;

public sealed record GamingInfo(string? Display, int? Hertz, int? CoreClasses, string? Drivers, string? GpuErrors,
    string? PowerPlan, string? Source, string? Caches, double? BootSeconds, double? PostBootSeconds,
    int? BootApps, ImmutableArray<string> Overlays, ImmutableArray<Fact>? StartupDelays = null);

public sealed record Reading(double Seconds, double? Cpu, double? UsedGiB, double? AvailableGiB,
    double? CommitPercent, double? DiskMiBs, double? Queue, int ProcessCount);
public sealed record Activity(string Process, double CpuPercent);
public sealed record SystemRun(ImmutableArray<Reading> Readings, ImmutableArray<Activity> TopCpu, string? Plan,
    string? Power, bool PowerChanged, int? Startup)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public ImmutableArray<WorkloadGroup>? Background { get; init; }
    public double? Mean(Func<Reading, double?> field)
    {
        if (Readings.IsDefaultOrEmpty || Readings.Any(r => !field(r).HasValue)) return null;
        return Readings.Average(field);
    }
}
public interface IMeter
{
    Task<SystemRun> MeasureAsync(int seconds, IProgress<int>? progress, CancellationToken stop);
    Task<GamingInfo> InspectAsync(CancellationToken stop);
}

public sealed record Run<T>(DateTimeOffset Recorded, bool After, string Workload, string Cache, T Data);
public sealed record Metric(string Label, string Unit, double? Before, double? After, double? Delta,
    double? BeforeMad, double? AfterMad, string Note)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double? RelativePercent => Before is > 0 && Delta is double d && double.IsFinite(d / Before.Value * 100)
        ? d / Before.Value * 100 : null;
}

public static class Compare
{
    public static double Median(IEnumerable<double> numbers)
    {
        var sorted = numbers.Order().ToArray();
        if (sorted.Length == 0 || sorted.Any(x => !double.IsFinite(x))) throw new ArgumentException("Expected finite samples.");
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    static (double? Value, double? Mad) Group(double?[] samples)
    {
        if (samples.Length == 0 || samples.Any(x => !x.HasValue)) return (null, null);
        var values = samples.Select(x => x!.Value).ToArray();
        var median = Median(values);
        return (median, values.Length < 3 ? null : Median(values.Select(x => Math.Abs(x - median))));
    }

    static Metric Row<T>(Run<T>[] runs, string label, string unit, Func<T, double?> read, bool mismatch)
    {
        var before = Group(runs.Where(x => !x.After).Select(x => read(x.Data)).ToArray());
        var after = Group(runs.Where(x => x.After).Select(x => read(x.Data)).ToArray());
        var delta = mismatch ? null : after.Value - before.Value;
        var note = mismatch ? "Conditions differ" : delta == null ? "Missing data" :
            before.Mad == null || after.Mad == null ? "Need 3 runs per set" :
            Math.Abs(delta.Value) <= before.Mad + after.Mad ? "Within observed spread" : "Beyond observed spread";
        return new(label, unit, before.Value, after.Value, delta, before.Mad, after.Mad, note);
    }

    static bool Mixed<T>(Run<T>[] runs) => runs.Select(r => (r.Workload, r.Cache)).Distinct().Skip(1).Any();

    public static bool MixedFrames(Run<FrameRun>[] runs) => Mixed(runs) || runs.Select(r => (r.Data.Application, r.Data.Metric.ToUpperInvariant(), r.Data.FrameType)).Distinct().Skip(1).Any();

    public static Metric[] Frames(Run<FrameRun>[] runs)
    {
        bool mixed=MixedFrames(runs);
        Metric F(string label, string unit, Func<FrameRun, double?> read) => mixed
            ? new(label,unit,null,null,null,null,null,"Separate different games, frame types, workloads and cache states.")
            : Row(runs, label, unit, read, false);
        return [F("Average","FPS",r=>r.AverageFps),F("1% low","FPS",r=>r.Low1),
            F("0.1% low","FPS",r=>r.Low01),F("Median","ms",r=>r.P50),F("P95","ms",r=>r.P95),
            F("P99","ms",r=>r.P99),F("P99.9","ms",r=>r.P999),F("Worst","ms",r=>r.Worst),
            F("Spikes","/min",r=>r.Spikes*60/r.Seconds),F("GPU busy","ms",r=>r.GpuBusyMs)];
    }

    public static Metric[] SystemLoad(Run<SystemRun>[] runs)
    {
        bool mixed = Mixed(runs) || runs.Any(r => r.Data.PowerChanged) ||
            runs.Select(r => (r.Data.Readings.Length, r.Data.Power, r.Data.Plan)).Distinct().Skip(1).Any();
        Metric F(string label, string unit, Func<Reading, double?> read) => Row(runs, label, unit, r => r.Mean(read), mixed);
        return [F("CPU","%",x=>x.Cpu),F("RAM used","GiB",x=>x.UsedGiB),F("Available","GiB",x=>x.AvailableGiB),
            F("Commit","%",x=>x.CommitPercent),F("Disk I/O","MiB/s",x=>x.DiskMiBs),F("Disk queue","requests",x=>x.Queue),
            F("Processes","count",x=>x.ProcessCount),Row(runs,"Startup","entries",x=>x.Startup,mixed)];
    }
}

public static class GamingAdvice
{
    public static IEnumerable<Fact> Review(GamingInfo info, SystemRun? run, FrameRun? frames, double? free, bool expert)
    {
        if (info.Source == "Battery") yield return new("Power", "Compare the same scene on AC power. Battery limits can change CPU and GPU clocks.");
        if (info.Hertz is > 0 and <= 60) yield return new("Display", "Check which refresh rates your display and cable support before testing higher frame rates.");
        if (info.CoreClasses > 1) yield return new("CPU scheduling", "Windows reports multiple efficiency classes. Keep scheduler defaults and compare Game Mode using repeated runs.");
        if (info.Overlays.Length > 0) yield return new("Possible overlays", "Running tools can include overlays or recording. Check their own settings individually. Presence alone does not establish interference.");
        if (free is < 10) yield return new("Shader cache space", "The system drive has less than 10% available. Review large files and preserve shader caches. Check the game drive separately.");
        if (run != null)
        {
            if (run.Mean(x => x.Cpu) >= 80) yield return new("CPU demand", "High average CPU use. Compare at idle and check the process list before attributing stutter to background work.");
            if (run.Mean(x => x.CommitPercent) >= 90 || run.Mean(x => x.AvailableGiB) < 1)
                yield return new("Memory pressure", "Check sustained commit and paging during the slowdown. Leave the page file managed by Windows.");
            if (run.Mean(x => x.Queue) >= 2) yield return new("Storage activity", "Compare disk queue and throughput against idle. Device parallelism varies. Queue length alone cannot confirm a bottleneck.");
        }
        if (frames?.Spikes > 0) yield return new("Frame spikes", "Repeat the same route with a warm cache. If spikes repeat at the same locations, investigate game streaming or shader compilation.");
        if (frames?.GpuBusyMs is double busy && expert)
            yield return new("GPU experiment", busy >= 0.9 * 1000 / frames.AverageFps
                ? "GPU busy time approaches the average frame interval. Repeat with lower render resolution to test GPU sensitivity."
                : "GPU busy time leaves a gap. Check frame caps, synchronization and CPU thread activity before calling the game CPU-bound.");
        yield return new("Shader compilation", "Let in-game precompilation finish. Compare a second pass after driver or game updates. Keep existing caches. Windows settings cannot eliminate engine-level stalls.");
        yield return new("Recording", "If you do not need background clips, compare identical runs with recording on and off. Keep the setting you prefer.");
        if (expert) yield return new("Graphics experiments", "Test hardware scheduling, VRR and windowed optimizations one at a time when supported. Record your original values and restart when required.");
    }
}
