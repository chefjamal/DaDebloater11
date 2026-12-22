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
    public string UpdateStatus { get; private set; } = "The saved update list has not been checked yet.";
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
    public bool Testing { get; private set; }
    public string StatusGlyph => Busy ? Icons.Sync : Icons.Info;
    public ToolRow? Verdict => Report == null ? null : ToolRow.Result(Report);
    public string ResultTitle => Report?.Target.Label ?? "";
    public IEnumerable<string> Replies => Report?.Replies.Select(x => x.Milliseconds is long ms ? ms < 1 ? "<1" : $"{ms}" : "–") ?? [];
    public string EchoSeries => Report == null ? "" : string.Join("   ", Report.Replies.Select(x =>
        x.Milliseconds is long ms ? $"{ms} ms" : x.State.ToString()));
    public IEnumerable<Fact> Metrics
    {
        get
        {
            if (Report is not { } r) yield break;
            static string Time(double? value) => value is not double ms ? "Unknown" : ms < 1 ? "<1 ms" : $"{ms:0.#} ms";
            yield return new("Replies received", $"{r.Received} of {r.Sent}");
            yield return new("Typical reply", Time(r.Median));
            yield return new("Lost", r.Loss is double loss ? $"{loss:0.#}%" : "Unknown");
            yield return new("Variation", Time(r.Jitter));
        }
    }
    public IEnumerable<Fact> Findings => Health?.Findings ?? [];
    public ImmutableArray<RepairGuide> Guides => RepairPolicy.Guides;
    public bool Personal => pc is { Managed: false } && Planner.Supported(pc, DateOnly.FromDateTime(DateTime.Today));
    public bool Limited => !Personal;
    public string PrivacyNotice => pc == null ? "The buttons are off because this PC was not scanned. Press Scan PC on Home." :
        pc.Managed == true ? "The buttons are off because an organization manages this PC. You can still read the list." :
        pc.Managed == null ? "The buttons are off because the app could not tell whether an organization manages this PC. You can still read the list." :
        !Personal ? "The buttons are off because this Windows version is not on the supported list. You can still read the list." : "";
    int Count(string tone) => Controls.Count(x => ToolRow.Of(x).StateTone == tone);
    public string PrivacyTitle => Controls.IsEmpty ? "No privacy settings read yet" : $"{Count("Info")} of {Controls.Length} are allowed or on";
    public string PrivacySummary
    {
        get
        {
            if (Controls.IsEmpty) return Busy ? "Reading your settings…" : "Press Refresh to read them.";
            int off = Count("Good"), hidden = Count("Neutral"), locked = Count("Violet");
            return (off == 0 ? "" : $"{off} blocked or off. ") + (locked == 0 ? "" : $"{locked} set by a policy. ") +
                (hidden == 0 ? "" : $"{hidden} can only be checked in Windows. ") + "The app lists come from Windows and stay on this PC.";
        }
    }
    public ToolRow HealthSummary => ToolRow.Checked(Health, CheckTime);
    public ToolRow Readiness => ToolRow.Ready(RepairPolicy.Block(pc, Health, DateOnly.FromDateTime(DateTime.Today)), pc, Health);
    public string RepairState => Readiness.Text;
    public bool NoAdapters => Ready && Adapters.IsEmpty;
    public string AdapterSummary => (Adapters.IsEmpty ? "" : $"{Adapters.Count(a => a.State == "Up")} of {Adapters.Length} in use. ") +
        "Link speed is not your internet speed. The addresses stay on this screen.";
    public string CheckTime { get; private set; } = "Press the button at the top to start a check.";
    public void SetSnapshot(Snapshot? sample)
    {
        pc = sample;
        Controls = [];
        Health = null;
        CheckTime = "Press the button at the top to start a check.";
        Refresh();
    }

    public void Cancel() => active?.Cancel();
    public void Notice(string message) { Status = message; Refresh(); }
    public void Dismiss(Fact fact, bool away)
    {
        if (Busy) return;
        try
        {
            DismissedFindings.Save(fact.Label, away ? ToolRow.DismissMark(fact) : null);
            ToolRow.Dismissed = DismissedFindings.Load();
            Notice(away ? "Dismissed. It comes back only if something new happens. You can find it at the bottom of this page." : "Shown again.");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Notice("This choice could not be saved."); }
    }
    async Task Work(string label, Func<CancellationToken, Task<string>> action)
    {
        if (Busy) return;
        using var request = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        active = request;
        Status = label;
        Refresh();
        try { Status = await action(request.Token); }
        catch (OperationCanceledException) { Status = "Stopped, or it took too long. No partial result was saved."; }
        catch (System.Security.SecurityException) { Status = "Your confirmation ran out or access was denied. Start the test again."; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Status = "The check did not finish. Windows gave no usable result."; }
        finally { active = null; Testing = false; Logged?.Invoke(Status); Refresh(); }
    }
    public Task Load(ToolPage page) => Work("Reading local information…", async token =>
    {
        switch (page)
        {
            case ToolPage.Privacy:
                Controls = [];
                Controls = await source!.PrivacyAsync(token).WaitAsync(token);
                return "Privacy list is up to date. No settings changed.";
            case ToolPage.Network:
                Adapters = [];
                Adapters = await source!.AdaptersAsync(token).WaitAsync(token);
                return "Network adapters are up to date. No test was sent.";
            case ToolPage.Health:
            case ToolPage.Repairs:
                Health = null;
                CheckTime = "The last check gave no result. Press the button at the top to try again.";
                try { ToolRow.Dismissed = DismissedFindings.Load(); }
                catch (Exception ex) when (ex is not OutOfMemoryException) { ToolRow.Dismissed = ToolRow.Dismissed.Clear(); }
                Health = await source!.HealthAsync(token).WaitAsync(token);
                CheckTime = $"Checked at {DateTime.Now:t}.";
                return "Health check finished. No repairs were started.";
            default: throw new ArgumentOutOfRangeException(nameof(page));
        }
    });
    public Task CachedUpdates() => Work("Reading the saved update list…", async token =>
    {
        UpdateStatus = "The last check gave no result.";
        UpdateStatus = ToolRow.Updates(await source!.CachedUpdatesAsync(token).WaitAsync(token));
        return "Saved update list checked. Nothing was downloaded.";
    });
    public Task Probe(Func<ProbeReview, bool> approve)
    {
        if (Busy) return Task.CompletedTask;
        var review = network.Review(Target.Id);
        if (!approve(review))
        {
            network.Decline();
            Notice("Test canceled. Nothing was sent.");
            return Task.CompletedTask;
        }
        Completed = 0;
        Report = null;
        Testing = true;
        return Work("Testing the connection…", async token =>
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
            return "Connection test finished. Only the last result is kept.";
        });
    }
}
