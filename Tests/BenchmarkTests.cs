using DaDebloater11;
using System.IO;
using System.Text;
using System.Text.Json;

static class BenchmarkTests
{
    static FrameRun Csv(string value) => FrameAnalysis.Import(Encoding.UTF8.GetBytes(value));
    static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }

    static string Rows(int n) => "Application,ProcessID,SwapChainAddress,MsBetweenPresents,MsGPUBusy\r\n" +
        string.Concat(Enumerable.Repeat("\"Lab, test.exe\",1,0x1,10,9\r\n", n - 1)) +
        "\"Lab, test.exe\",1,0x1,100,9\r\n";
    public static string Fixture()
    {
        string path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N") + ".csv");
        using var output = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write), new UTF8Encoding(true));
        output.Write(Rows(1000));
        return path;
    }

    static readonly GamingInfo info = new("1920 × 1080", 60, 2, "Driver 1", null, "Plan", "Battery", null, null, null, null, ["PRIVATE_OVERLAY"]);
    static readonly SystemRun system = new([new(1, 90, 10, .5, 94, 15, 4, 50), new(2, 80, 10, .8, 96, 10, 3, 52)],
        [new("PRIVATE_PROCESS", 50)], "Plan", "Battery", false, 4);
    sealed class Meter : IMeter
    {
        public bool Wait;
        public async Task<SystemRun> MeasureAsync(int seconds, IProgress<int>? progress, CancellationToken stop)
        {
            if (Wait) await Task.Delay(Timeout.Infinite, stop);
            return system;
        }
        public Task<GamingInfo> InspectAsync(CancellationToken stop) => Task.FromResult(info);
    }

    internal static async Task Run(Action<string, bool> check)
    {
        static bool Near(double a, double b) => Math.Abs(a - b) < 0.000001;
        var run = Csv(Rows(1000));
        check("FPS is elapsed-time weighted", Near(run.AverageFps, 1000000d / 10090) && Near(run.Seconds, 10.09));
        check("Worst tails", Near(run.Low1!.Value, 1000d / 19) && run.Low01 == 10);
        check("Nearest rank percentiles", run.P50 == 10 && run.P95 == 10 && run.P99 == 10 && run.P999 == 10 && run.Worst == 100);
        check("Spike location", run.Spikes == 1 && run.WorstIntervals.Length == 5 && run.WorstIntervals[0].Interval == 1000 &&
            Near(run.WorstIntervals[0].EndSeconds, 10.09));
        check("Chart keeps extremes", run.Peaks.Length == 120 && run.Peaks[^1] == 100);
        check("Quoted PresentMon row", run.Application == "Lab, test.exe" && run.GpuBusyMs == 9);
        check("Short runs unavailable", Csv(Rows(99)).Low1 == null && Csv(Rows(999)).Low01 == null);
        check("Exact tail boundary", Csv(Rows(100)).Low1 == 10);
        check("Ceiling tail length", Near(Csv(Rows(101)).Low1!.Value, 1000d / 55));
        check("Warm-up zero", Csv("FrameTime\n0\n10\n20\n").Count == 2);
        check("Missing first frame", Csv("MsBetweenPresents\nNA\n16.67\n16.67").Spikes == 0);
        check("Missing GPU metric", Csv("FrameTime,MsGPUBusy\n12,NA\n12,9").GpuBusyMs == null);
        check("PresentMon 2 GPU busy", Csv("FrameTime,GPUBusy\n12,6\n12,8").GpuBusyMs == 7);
        var interleaved = Encoding.UTF8.GetBytes("Application,FrameTime\na,10\nb,20\nb,20\na,10");
        var streams = FrameAnalysis.Streams(interleaved);
        check("Separate interleaved captures", streams.Length == 2 && streams.All(s => s.Rows == 2));
        var captures = streams.Select(s => FrameAnalysis.Import(interleaved, default, s.Stream)).ToArray();
        check("Independent stream metrics", captures[0].AverageFps == 100 && captures[1].AverageFps == 50 &&
            captures[0].CaptureId != captures[1].CaptureId);
        check("Present interval preferred", Csv("FrameTime,MsBetweenPresents\n10,20\n10,20").AverageFps == 50);
        foreach (var invalid in new[]{"","ms\n10\n11","FrameTime\n10","FrameTime\n10\n0","FrameTime\nNA\nNA\n10",
            "FrameTime\n10\n-2","FrameTime\n10\nInfinity","FrameTime\n10\nNaN","FrameTime\n10\n10000000",
            "FrameTime\n10\n1e5","FrameTime\n10\n12,34","FrameTime,frametime\n10,20\n10,20",
            "FrameTime\n10\n\"12","FrameTime\n10\n\"12\"junk","FrameTime\n10\n=cmd.exe",
            "FrameTime\n10\n"+new string('1',8193)})
            check("Malformed capture", Throws<InvalidDataException>(() => Csv(invalid)));
        foreach (var key in new[] { "Application", "ProcessID", "SwapChainAddress", "FrameType" })
            check("Mixed " + key, Throws<InvalidDataException>(() => Csv(key + ",FrameTime\nA,10\nB,12")));
        check("UTF-8 strictly enforced", Throws<DecoderFallbackException>(() => FrameAnalysis.Import([0xff, 0xff])));
        check("Size limit", Throws<InvalidDataException>(() => FrameAnalysis.Import(new byte[FrameAnalysis.Limit + 1])));
        check("Cancelled import", Throws<OperationCanceledException>(() => FrameAnalysis.Import([1], new(true))));
        check("Median even and odd", Compare.Median([4, 1, 3, 2]) == 2.5 && Compare.Median([2, 4, 100]) == 4);
        check("Invalid median", Throws<ArgumentException>(() => Compare.Median([double.NaN])));
        Run<FrameRun> Trial(bool after, double fps) => new(DateTimeOffset.UnixEpoch, after, "Test", "Warm", run with { AverageFps = fps });
        Run<FrameRun>[] trials = [Trial(false, 98), Trial(false, 100), Trial(false, 104), Trial(true, 101), Trial(true, 103), Trial(true, 109)];
        var avg = Compare.Frames(trials)[0];
        check("Before and after MAD", avg.Before == 100 && avg.After == 103 && avg.BeforeMad == 2 && avg.AfterMad == 2 && avg.Delta == 3 &&
            avg.Note == "Within observed spread");
        check("Insufficient repetitions", Compare.Frames([trials[0], trials[3]])[0].Note.StartsWith("Need"));
        check("Single group has no delta", Compare.Frames([trials[0]])[0].Delta == null);
        check("Mixed frames never pooled",Compare.Frames([trials[0],trials[1] with { Workload="Other scene" }]).All(m=>m.Before==null && m.After==null && m.Delta==null));
        check("Different cache blocks comparison", Compare.Frames([trials[0], trials[3] with { Cache = "Cold" }])[0].Delta == null);
        check("Different game blocks comparison", Compare.Frames([trials[0], trials[3] with { Data = run with { Application = "Other" } }])[0].Delta == null);
        check("Different frame types block comparison", Compare.Frames([trials[0], trials[3] with { Data = run with { FrameType = "Generated" } }])[0].Delta == null);
        check("System mean", system.Mean(x => x.Cpu) == 85);
        check("Missing CPU remains unknown", system.Mean(x => x.Seconds > 1 ? null : x.Cpu) == null);
        var sys = new Run<SystemRun>(DateTimeOffset.UnixEpoch, false, "", "Warm", system);
        check("Power change warning", Compare.SystemLoad([sys, sys with { After = true, Data = system with { PowerChanged = true } }])[0].Delta == null);
        check("Power source mismatch", Compare.SystemLoad([sys, sys with { After = true, Data = system with { Power = "AC" } }])[0].Delta == null);
        check("Boot impact event", WindowsScanner.StartupEvent(@"<Event><Data Name='Name'>C:\Tools\editor.exe</Data><Data Name='DegradationTime'>75</Data></Event>") == ("editor.exe", 75));
        check("No invented startup delay", WindowsScanner.StartupEvent("<Event/>") == null);
        check("Kernel includes idle", WindowsScanner.CpuDelta(50, 60, 40) == 50 && WindowsScanner.CpuDelta(0, 0, 0) == null &&
            WindowsScanner.CpuDelta(60, 40, 40) == null);
        var data = new byte[64]; data[0] = 32; data[32] = 32; data[50] = 1;
        check("Hybrid CPU records", WindowsScanner.Classes(data) == 2);
        data[32] = 40;
        check("Truncated CPU records", WindowsScanner.Classes(data) == null && WindowsScanner.Classes([]) == null);
        var advice = GamingAdvice.Review(info, system, run, 5, true).Select(f => f.Label).ToArray();
        foreach (var key in new[]{"Display","CPU scheduling","Possible overlays","Shader cache space","CPU demand","Memory pressure",
            "Storage activity","Frame spikes","GPU experiment","Graphics experiments"})
            check("Gaming · " + key, advice.Contains(key));
        check("No speculative advice by default", !GamingAdvice.Review(info, null, null, null, false).Any(f => f.Label == "GPU experiment" || f.Label == "CPU demand"));
        var scanner = new WindowsScanner();
        try { await scanner.MeasureAsync(0, null, default); throw new Exception(); }
        catch (ArgumentOutOfRangeException) { check("Duration bound", true); }
        try { await scanner.MeasureAsync(2, null, new(true)); throw new Exception(); }
        catch (OperationCanceledException) { check("Cancelled live sampler", true); }
        var meter = new Meter();
        var lab = new PerformanceLab(meter) { Workload = "Test", Cache = "Warm" };
        await lab.Inspect(); await lab.Measure();
        meter.Wait = true;
        var active = lab.Measure();
        lab.Cancel(); await active;
        check("Stop preserves prior run", lab.SystemHistory.Count() == 1 && lab.Ready);
        var csv = Fixture();
        await lab.Import(csv);
        await lab.Import(csv);
        check("Duplicate capture rejected", lab.FrameHistory.Count() == 1 && lab.Status.Contains("already"));
        var path = Path.ChangeExtension(csv, "json");
        var proposed = PerformanceLab.ProfileReportPath();
        check("Profile report path stays local and unique",
            Path.GetDirectoryName(proposed) == Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            && Path.GetFileName(proposed).StartsWith("DaDebloater11-report-", StringComparison.Ordinal)
            && Path.GetExtension(proposed) == ".json" && proposed != PerformanceLab.ProfileReportPath());
        await lab.Export(path);
        var report = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(report);
        check("Exported values", doc.RootElement.GetProperty("FrameRuns")[0].GetProperty("Data").GetProperty("Count").GetInt32() == 1000);
        check("Report privacy", !report.Contains("PRIVATE_") && !report.Contains(csv));
        check("No report overwrite", Throws<IOException>(() => ReportFiles.Export(path, [0])) && File.ReadAllText(path) == report);
        check("Import extension", Throws<InvalidDataException>(() => ReportFiles.ReadCapture(path, default)));
        foreach (var bad in new[] { @"\\server\share\x.csv", @"C:\folder\..\file.csv", @"file.csv", @"C:\foo.csv:evil.csv", @"C:\NUL.csv", @"C:\COM1.csv" })
            check("Reject unsafe path", Throws<InvalidDataException>(() => ReportFiles.Validate(bad, ".csv")));
        lab.RemoveLast(true, false);
        check("Remove one dataset", !lab.HasFrames && lab.HasSamples);
        lab.RemoveLast(false, true);
        check("Clear session", !lab.CanExport);
    }
}
