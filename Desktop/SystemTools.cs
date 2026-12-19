using System.Collections.Immutable;
using System.ComponentModel;

namespace DaDebloater11;

public enum ToolPage { Privacy, Network, Health, Repairs }

public sealed class SystemTools(ICheckup? source, Connectivity network) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<string>? Logged;
    void Refresh() => PropertyChanged?.Invoke(this, new(null));
    Snapshot? pc;
    CancellationTokenSource? active;
    public bool Busy => active != null;
    public bool Ready => !Busy;
    public string Status { get; private set; } = "Ready";
    public string UpdateStatus { get; private set; } = "The offline update catalog has not been checked.";
    public Health? Health { get; private set; }
    public ImmutableArray<PrivacyControl> Controls { get; private set; } = [];
    public ImmutableArray<Adapter> Adapters { get; private set; } = [];
    public ImmutableArray<Endpoint> Targets => Connectivity.Targets;
    public Endpoint Target
    {
        get;
        set
        {
            if (value == null || field == value || Busy) return;
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Target)));
        }
    } = Connectivity.Targets[0];
    public PingReport? Report { get; private set; }
    public int Completed { get; private set; }
    public bool HasReport => Report != null;
    public string ResultTitle => Report?.Target.Label ?? "";
    public string EchoSeries => Report == null ? "" : string.Join("   ", Report.Replies.Select(x =>
        x.Milliseconds is long ms ? $"{ms} ms" : x.State.ToString()));
    public IEnumerable<Fact> Metrics
    {
        get
        {
            if (Report is not { } r) yield break;
            yield return new("Echo replies", $"{r.Received} / {r.Sent} sent · {r.Errors} local errors");
            yield return new("Median round trip", r.Median is double ms ? $"{ms:F1} ms" : "Unavailable");
            yield return new("Echo loss", r.Loss is double loss ? $"{loss:F1}%" : "Unavailable");
            yield return new("Jitter", r.Jitter is double jitter ? $"{jitter:F1} ms" : "Unavailable");
            yield return new("Interpretation", r.Guidance);
        }
    }
    public IEnumerable<Fact> Findings => Health?.Findings ?? [];
    public ImmutableArray<RepairGuide> Guides => RepairPolicy.Guides;
    public bool Personal => pc is { Managed: false } && Planner.Supported(pc, DateOnly.FromDateTime(DateTime.Today));
    public string PrivacyNotice => Personal ?
        "Preferences may differ from effective access. Review individual permissions in Windows Settings. Save original values before changing them." :
        "Device support or management is unverified. Read-only inventory only.";
    public string RepairState => RepairPolicy.Block(pc, Health, DateOnly.FromDateTime(DateTime.Today)) ??
        "Basic checks passed. This does not establish corruption. The unsigned desktop cannot execute repairs.";
    public string AdapterSummary => Adapters.IsEmpty ? "No adapters available." : $"{Adapters.Count(a => a.State == "Up")} active of {Adapters.Length} adapters · link speed is not an internet speed test.";
    public string CheckTime { get; private set; } = "No health check in this session.";
    public void SetSnapshot(Snapshot? sample)
    {
        pc = sample;
        Controls = [];
        Health = null;
        CheckTime = "Run a new health check for this scan.";
        Refresh();
    }

    public void Cancel() => active?.Cancel();
    public void Notice(string message) { Status = message; Refresh(); }
    async Task Work(string label, Func<CancellationToken, Task<string>> action)
    {
        if (Busy) return;
        using var request = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        active = request;
        Status = label;
        Refresh();
        try { Status = await action(request.Token); }
        catch (OperationCanceledException) { Status = "Stopped or timed out. No partial result saved."; }
        catch (System.Security.SecurityException) { Status = "Consent expired or access denied. Review the request again."; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Status = "Check unavailable. Windows did not return a usable result."; }
        finally { active = null; Logged?.Invoke(Status); Refresh(); }
    }
    public Task Load(ToolPage page) => Work("Reading local information…", async token =>
    {
        switch (page)
        {
            case ToolPage.Privacy:
                Controls = [];
                Controls = await source!.PrivacyAsync(token).WaitAsync(token);
                return "Privacy review refreshed. No settings changed.";
            case ToolPage.Network:
                Adapters = [];
                Adapters = await source!.AdaptersAsync(token).WaitAsync(token);
                return "Local adapter information refreshed. No probes sent.";
            case ToolPage.Health:
            case ToolPage.Repairs:
                Health = null;
                CheckTime = "No current health result.";
                Health = await source!.HealthAsync(token).WaitAsync(token);
                CheckTime = $"Last health check · {DateTime.Now:T}";
                return "Health check complete. No repair commands executed.";
            default: throw new ArgumentOutOfRangeException(nameof(page));
        }
    });
    public Task CachedUpdates() => Work("Reading cached update metadata…", async token =>
    {
        UpdateStatus = "No current update result.";
        UpdateStatus = await source!.CachedUpdatesAsync(token).WaitAsync(token);
        return "Offline catalog check finished.";
    });
    public Task Probe(Func<ProbeReview, bool> approve)
    {
        if (Busy) return Task.CompletedTask;
        var review = network.Review(Target.Id);
        if (!approve(review))
        {
            network.Decline();
            Notice("Test declined. No probes sent.");
            return Task.CompletedTask;
        }
        Completed = 0;
        Report = null;
        return Work("Testing the confirmed destination…", async token =>
        {
            var progress = new Progress<int>(value =>
            {
                if (active?.Token != token) return;
                Completed = value;
                PropertyChanged?.Invoke(this, new(nameof(Completed)));
            });
            var result = await network.RunAsync(review, true, progress, token);
            Report = result;
            Completed = result.Replies.Length;
            return "Echo test complete. Only the last completed result is shown.";
        });
    }
}
