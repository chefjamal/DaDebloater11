using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DaDebloater11;

public sealed class Dashboard(IScanner scanner) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    void Refresh() => PropertyChanged?.Invoke(this,new(null));

    Snapshot? sample;
    CancellationTokenSource? active;
    bool expert, showClear;
    public bool ShowClear { get => showClear; set { showClear = value; Refresh(); } }
    string filter = "";
    string category = "All categories";
    string risk = "All levels";
    public string Status { get; private set; } = "Ready to scan";
    public bool Busy => active != null;
    public bool Ready => !Busy;
    public bool Expert { get => expert; set { expert = value; Lab.Expert=value; Lab.Notify(); risk = "All levels"; UpdatePlan(); } }
    public PerformanceLab Lab { get; } = new(scanner as IMeter);
    public SystemTools Tools {get;}=new(scanner as ICheckup,WindowsScanner.NetworkTest());
    public string Filter { get => filter; set { filter = value; Refresh(); } }
    public string Category { get => category; set { if (value != null && value != category) { category = value; Refresh(); } } }
    public string Risk { get => risk; set { if (value != null && value != risk) { risk = value; Refresh(); } } }
    static readonly string[] StandardLevels = ["All levels","Low"];
    static readonly string[] ExpertLevels = ["All levels","Low","Experimental"];
    public string[] Levels => Expert ? ExpertLevels : StandardLevels;
    public ObservableCollection<string> Log { get; } = [];
    public AppReview Apps { get; private set; } = new(null);
    public IEnumerable<Fact> Facts => sample?.Facts ?? [];
    internal Snapshot? CurrentScan => sample;
    public Decision[] Plan { get; private set; } = [];
    public string Summary => sample == null ? "Waiting for a scan" :
        $"{Plan.Count(x => x.Status == Outcome.Review)} to review    ·    {Plan.Count(x => x.Status == Outcome.Clear)} clear    ·    {Plan.Count(x => x.Status == Outcome.Skipped)} skipped";
    public string Notice => sample == null ? "Scan to see your results." :
        !Planner.Supported(sample,DateOnly.FromDateTime(DateTime.Today)) ? "Windows configuration unverified. Inventory only." :
        sample.Managed != false ? "Device management detected or unknown. Inventory only." :
        "These checks explain what to inspect. No changes will be made.";
    public IEnumerable<Decision> Visible => Plan.Where(d =>
        (showClear || d.Status != Outcome.Clear) &&
        (category == "All categories" || d.Rule.Category == category) &&
        (risk == "All levels" || d.Rule.Risk == risk) &&
        $"{d.Rule.Name} {d.Rule.Description} {d.Reason} {d.Rule.Category}".Contains(filter,StringComparison.OrdinalIgnoreCase))
        .OrderBy(d => d.Status);
    internal void Record(string message)
    {
        Log.Insert(0,$"{DateTime.Now:T}    {message}");
        if (Log.Count > 100) Log.RemoveAt(100);
    }
    void UpdatePlan()
    {
        Plan = sample == null ? [] : Planner.Preview(sample,Expert);
        if (sample != null) Record($"Preview · {(Expert ? "Expert" : "Standard")} · {Summary}");
        Refresh();
    }
    public void Cancel() => active?.Cancel();
    public async Task Scan()
    {
        if (Busy || Lab.Busy || Tools.Busy) return;
        using var request = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        active = request;
        Status = "Reading this PC…";
        Record(Status);
        Refresh();
        try
        {
            var next = await scanner.ScanAsync(request.Token).WaitAsync(request.Token);
            request.Token.ThrowIfCancellationRequested();
            sample = next;
            Tools.SetSnapshot(sample);
            Lab.SetSnapshot(sample);
            Lab.FreePercent=next.FreePercent;
            Lab.Notify();
            Apps = new(next);
            Record(Apps.Summary);
            Status = $"Last scan at {DateTime.Now:t}";
            UpdatePlan();
        }
        catch (OperationCanceledException) { Status = "Scan stopped. Results unchanged."; }
        catch (Exception ex)
        {
            sample = null;
            Tools.SetSnapshot(null);
            Lab.SetSnapshot(null);
            Lab.FreePercent=null;
            Lab.Notify();
            Apps = new(null);
            Plan = [];
            Status = "Scan failed. Try again.";
            Record(ex.GetType().Name);
        }
        finally { active = null; Record(Status); Refresh(); }
    }
}
