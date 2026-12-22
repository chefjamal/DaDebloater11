using System.ComponentModel;
using System.IO;
using System.Text.Json;

namespace DaDebloater11;

public sealed class PerformanceLab(IMeter? meter) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<string>? Logged;
    void Refresh() => PropertyChanged?.Invoke(this, new(null));
    readonly List<Run<SystemRun>> systems = [];
    readonly List<Run<FrameRun>> frames = [];
    CancellationTokenSource? active;
    public GamingInfo? Hardware { get; private set; }
    public double? FreePercent { get; set; }
    public bool Busy => active != null;
    public bool Ready => !Busy;
    Snapshot? device;
    public bool CanOpenSettings => Ready && device is { Managed: false } &&
        Planner.Supported(device, DateOnly.FromDateTime(DateTime.Today));
    internal void SetSnapshot(Snapshot? snapshot)
    {
        device = snapshot;
        Hardware = null;
        Refresh();
    }
    public bool CanExport => Ready && (systems.Count > 0 || frames.Count > 0);
    public bool After { get; set; }
    public string Workload { get; set; } = "";
    public string[] Caches { get; } = ["Unspecified", "Cold", "Warm"];
    public string Cache { get; set; } = "Unspecified";
    public int[] Durations { get; } = [10, 30, 60];
    public int Duration { get; set; } = 10;
    public string Status { get; private set; } = "Ready";
    public int Progress { get; private set; }
    public FrameRun? LastFrame => frames.LastOrDefault()?.Data;
    public SystemRun? LastSample => systems.LastOrDefault()?.Data;
    public Metric[] FrameMetrics => Compare.Frames([.. frames]);
    public Metric[] SystemMetrics => Compare.SystemLoad([.. systems]);
    public string FrameCount => Counts(frames);
    public string SystemCount => Counts(systems);
    public bool HasFrames => frames.Count > 0;
    public bool HasSamples => systems.Count > 0;
    public double[] Peaks => LastFrame?.Peaks.ToArray() ?? [];
    public double[] CpuTrace => LastSample is { } s && s.Readings.All(x => x.Cpu.HasValue) ?
        s.Readings.Select(x => x.Cpu!.Value).ToArray() : [];
    static string Counts<T>(List<Run<T>> runs) => $"{runs.Count(x => !x.After)} before   ·   {runs.Count(x => x.After)} after";
    static string Format(double? n, string unit) => n is double v ? $"{v:F2} {unit}" : "Unavailable";
    public IEnumerable<Fact> HardwareFacts
    {
        get
        {
            if (Hardware is not { } h) yield break;
            yield return new("Primary display", $"{h.Display ?? "Unavailable"} · {h.Hertz?.ToString() ?? "?"} Hz");
            yield return new("GPU and driver", h.Drivers ?? "Unavailable");
            yield return new("Device status codes", h.GpuErrors ?? "Unavailable");
            yield return new("CPU efficiency classes", h.CoreClasses?.ToString() ?? "Unavailable");
            yield return new("Power", $"{h.Source ?? "Unavailable"} · {h.PowerPlan ?? "Unavailable"}");
            yield return new("Cache files · top level", h.Caches ?? "No readable folders found");
            yield return new("Overlay-capable tools", h.Overlays.IsEmpty ? "No matches observed" : string.Join(", ", h.Overlays));
            yield return new("Last recorded boot", Format(h.BootSeconds, "s"));
            yield return new("Post-boot time", Format(h.PostBootSeconds, "s"));
            yield return new("Startup apps at boot", h.BootApps?.ToString() ?? "Unavailable");
            if (h.StartupDelays is { Length: > 0 } delays)
                foreach (var delay in delays) yield return delay;
            else yield return new("Startup delays", h.StartupDelays == null ? "Event log unavailable" : "No usable event 101 records in seven days.");
            yield return new("Thermal throttling", "Unavailable without reliable device telemetry.");
        }
    }
    public IEnumerable<Fact> Advice => Hardware is { } h ? GamingAdvice.Review(h, LastSample, LastFrame, FreePercent, false) : [];
    public IEnumerable<Fact> Top => LastSample?.TopCpu.Select(x => new Fact(x.Process, $"{x.CpuPercent:F2}% of one logical CPU")) ?? [];
    public string SampleSummary => LastSample is { } s ?
        $"{s.Readings[^1].Seconds:F1} s   ·   {s.Power ?? "Unknown power"}   ·   {s.Plan ?? "Unknown plan"}" +
        (s.PowerChanged ? "   ·   Power changed during this run" : "") : "";
    public string FrameSummary => LastFrame is { } f ?
        $"{f.Application}   ·   {f.Count:N0} intervals   ·   {f.Seconds:F2} s   ·   {f.AverageFps:F1} FPS   ·   {f.Spikes} spikes above {f.Threshold:F1} ms\n{f.Metric}   ·   Frame type {f.FrameType}" : "";
    public IEnumerable<Fact> Slowest => LastFrame?.WorstIntervals.Select(x => new Fact($"Interval {x.Interval:N0}", $"{x.Milliseconds:F2} ms · ends at {x.EndSeconds:F3} s")) ?? [];
    public IEnumerable<string> FrameHistory => frames.AsEnumerable().Reverse().Select(r => $"{Label(r)} · {r.Data.Application} · {r.Data.AverageFps:F1} FPS");
    public IEnumerable<string> SystemHistory => systems.AsEnumerable().Reverse().Select(r => $"{Label(r)} · CPU {Format(r.Data.Mean(x => x.Cpu), "%")} · {r.Data.Plan ?? "Unknown plan"}");
    static string Label<T>(Run<T> r) => $"{r.Recorded:t} · {(r.After ? "After" : "Before")} · {r.Workload} · {r.Cache}";

    public void Notify() => Refresh();
    public void Cancel() => active?.Cancel();
    public void Message(string value) { Status = value; Logged?.Invoke(value); Refresh(); }
    async Task Work(string label, Func<CancellationToken, Task<string>> action)
    {
        if (Busy) return;
        using var request = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        active = request;
        Progress = 0;
        Message(label);
        try { Message(await action(request.Token)); }
        catch (OperationCanceledException) { Message("Stopped. Previous results kept."); }
        catch (InvalidDataException ex) { Message(ex.Message); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        { Message("Operation failed. Check file access and use a new name when exporting."); }
        finally { active = null; Refresh(); }
    }
    public GameTrial Trial { get; } = new();
    public IEnumerable<Fact> Background => Describe(Trial.Latest ?? LastSample);
    static IEnumerable<Fact> Describe(SystemRun? run)
    {
        if (run == null) yield break;
        if (run.Background is not { } groups)
            yield return new("Unavailable", "The foreground app could not be tracked throughout this sample.");
        else if (groups.Length == 0)
            yield return new("No matches", "No measurable CPU use from recognized background candidates.");
        else foreach (var group in groups)
            yield return new(group.Category, $"{group.CpuPercent:F2}% of one logical CPU across {group.Count} process(es)");
    }
    public IEnumerable<Fact> GameFrames => FrameMetrics.Where(m => m.Label is "Average" or "1% low" or "P99")
        .Select(m => new Fact($"{m.Label} · {m.Unit}", $"{m.Before:0.##} → {m.After:0.##}   " +
            (m.RelativePercent is double p ? $"{p:+0.##;-0.##;0}%   " : "") + m.Note));
    public Task ChangeGame(GamePlan plan, Action? verified=null) => Work("Checking your Windows session…", async _ =>
    {
        try
        {
            await Task.Run(() => PersonalSettings.ApplyGame(plan));
            verified?.Invoke();
            return plan.Undo ? "Original settings restored." : "Profile verified. Undo is available here, even after restart.";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        { return "Could not verify the change. Review the current settings and any pending Undo below."; }
    });

    public Task SampleGame(Func<GamePlan> read, bool after) => Work("Sampling activity for 10 seconds…", async token =>
    {
        try
        {
            var start = read();
            if (start.Undo != after) return "Profile state changed. Review again.";
            Trial.Check(start);
            var progress = new Progress<int>(value =>
            {
                if (active?.Token != token) return;
                Progress = value * 10;
                PropertyChanged?.Invoke(this, new(nameof(Progress)));
            });
            var data = await meter!.MeasureAsync(10, progress, token).WaitAsync(token);
            token.ThrowIfCancellationRequested();
            Trial.Record(start, read(), data);
            return after ? "After sample recorded." : "Before sample recorded.";
        }
        catch (InvalidOperationException ex) { return ex.Message; }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        { return "Could not verify this activity sample."; }
    });
    public Task Inspect() => Work("Checking gaming hardware…", async token =>
    {
        var info = await meter!.InspectAsync(token).WaitAsync(token);
        token.ThrowIfCancellationRequested();
        Hardware = info;
        return "Hardware check complete. Device status code 0 means no reported configuration error.";
    });

    Run<T> Capture<T>(T data) => new(DateTimeOffset.Now, After, Workload.Trim(), Cache, data);
    public Task Measure() => Work("Sampling resources…", async token =>
    {
        if (systems.Count >= 40) return "40 runs stored. Export and clear to continue.";
        int seconds = Duration;
        var progress = new Progress<int>(value =>
        {
            if (active?.Token != token) return;
            Progress = value * 100 / seconds;
            PropertyChanged?.Invoke(this, new(nameof(Progress)));
        });
        var result = await meter!.MeasureAsync(seconds, progress, token).WaitAsync(token);
        token.ThrowIfCancellationRequested();
        systems.Add(Capture(result));
        return "Resource run saved in this session.";
    });
    public Task Import(string path, Func<StreamOption[], StreamOption?>? choose = null) => Work("Analyzing frame intervals…", async token =>
    {
        if (frames.Count >= 40) return "40 captures stored. Export and clear to continue.";
        var stage=After;
        var scenario=Workload.Trim();
        var cache=Cache;
        var data = await Task.Run(() => ReportFiles.ReadCapture(path, token), token);
        var streams = await Task.Run(() => FrameAnalysis.Streams(data, token), token);
        if (streams.Length == 0) return "No frame intervals found.";
        var selected = streams.Length == 1 ? streams[0] : choose?.Invoke(streams);
        if (selected == null) return "No stream selected. Previous results kept.";
        var result = await Task.Run(() => FrameAnalysis.Import(data, token, selected.Stream), token);
        token.ThrowIfCancellationRequested();
        if (frames.Any(x => x.Data.CaptureId == result.CaptureId)) return "This file is already in the session.";
        var run=new Run<FrameRun>(DateTimeOffset.Now,stage,scenario,cache,result);
        if(Compare.MixedFrames([..frames,run])) return "Different game, frame type, workload or cache state. Clear the set to start another comparison.";
        frames.Add(run);
        return "Capture analyzed. Times are relative to the first valid interval.";
    });

    public byte[] Report() => JsonSerializer.SerializeToUtf8Bytes(new
    {
        Schema = 1,
        Created = DateTimeOffset.UtcNow,
        WindowsBuild = Environment.OSVersion.Version.Build,
        LocalDiagnostics = Hardware is { } h ? h with { Overlays = [], StartupDelays = null } : null,
        Note = "Local diagnostics describe this PC only. The imported capture environment is unverified. Deltas are after minus before. MAD is median absolute deviation.",
        SystemRuns = systems.Select(r => r with { Data = r.Data with { TopCpu = [] } }),
        FrameRuns = frames,
        SystemMetrics,
        FrameMetrics
    }, new JsonSerializerOptions { WriteIndented = true });
    public static string ProfileReportPath()
    {
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Path.IsPathFullyQualified(folder)) throw new InvalidDataException("The user profile is unavailable.");
        return Path.Combine(folder, $"DaDebloater11-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");
    }

    public Task SaveToProfile() => !CanExport ? Task.CompletedTask : Work("Saving local JSON…", async token =>
    {
        string path = ProfileReportPath();
        await WriteReport(path, token);
        return $"Saved in %USERPROFILE% as {Path.GetFileName(path)}";
    });

    Task WriteReport(string path, CancellationToken token)
    {
        var bytes = Report();
        return Task.Run(() => ReportFiles.Export(path, bytes), token);
    }

    public Task Export(string path) => Work("Saving local JSON…", async token =>
    {
        await WriteReport(path, token);
        return "Report saved locally.";
    });

    public void RemoveLast(bool benchmark, bool all)
    {
        if (Busy) return;
        static void Remove<T>(List<T> list, bool clear)
        {
            if (clear) list.Clear();
            else if (list.Count > 0) list.RemoveAt(list.Count - 1);
        }
        if (benchmark) Remove(frames, all); else Remove(systems, all);
        Message(all ? "Run set cleared." : "Last run removed.");
    }
}
