using System.Collections.Immutable;
using System.ComponentModel;
using System.Security;

namespace DaDebloater11;

public sealed class AppRow(Finding finding, Action changed) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public Finding Result => finding;
    public bool Expanded { get; set; }
    bool selected;
    public bool Selected
    {
        get => selected;
        set
        {
            if (selected == value || !finding.Selectable) return;
            selected = value;
            PropertyChanged?.Invoke(this, new(nameof(Selected)));
            changed();
        }
    }
}

public sealed class CleanupRow(CleanupStep step, Action changed)
{
    public CleanupStep Step => step;
    public bool Reviewed
    {
        get;
        set { if (field != value) { field = value; changed(); } }
    }
}

public sealed class AppReview : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    readonly Snapshot? snapshot;
    readonly AppRow[] rows;
    readonly CleanupRow[] guide;
    public bool GuideAvailable => Cleanup.Available(snapshot, DateOnly.FromDateTime(DateTime.Today));
    public string[] Sections { get; } = ["All steps", .. Cleanup.Steps.Select(s => s.Group).Distinct()];
    public string Section
    {
        get;
        set { if (field != value && Sections.Contains(value)) { field = value; Refresh(); } }
    } = "All steps";
    public IEnumerable<CleanupRow> Guide => guide.Where(r => Section == "All steps" || r.Step.Group == Section);
    public string Progress => $"{guide.Count(r => r.Reviewed)} of {guide.Length} reviewed";
    public bool CanReview(CleanupRow row) => GuideAvailable && Guide.Contains(row);
    string query = "";
    string group = "All entries";
    string warning = "";
    public string[] Groups { get; } = ["All entries", "Optional", "Selected", "Protected", "Blocked", "Packages", "Desktop", "Startup", "Provisioned"];
    public string Query { get => query; set { if (value != query) { query = value; Refresh(); } } }
    public string Group { get => group; set { if (value != group && Groups.Contains(value)) { group = value; Refresh(); } } }
    public ImmutableArray<RemovalPreview> Plan { get; private set; } = [];
    public string PlanTitle => $"App review  ·  {Plan.Length} selected";
    public string Summary { get; }
    public string Coverage => warning + (snapshot?.Apps is { } apps
        ? string.Join(" ", apps.Notices) : "Inventory unavailable. Scan again to retry.");
    public string ResultCount => $"{Visible.Count()} shown   ·   {Plan.Length} selected";
    public string Empty => Visible.Any() ? "" : "No matching entries in the available inventory.";
    public IEnumerable<AppRow> Visible => rows.Where(row =>
    {
        var f = row.Result;
        var app = f.App;
        var match = group switch
        {
            "All entries" => true,
            "Selected" => row.Selected,
            "Packages" => app.Source == Source.Package,
            "Desktop" => app.Source == Source.Desktop,
            "Startup" => app.Source == Source.Startup,
            "Provisioned" => app.Source == Source.Provisioned,
            _ => f.Status.ToString() == group
        };
        return match && (string.IsNullOrWhiteSpace(query) ||
            $"{app.Name} {app.Publisher} {app.Identity} {app.Family}".Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
    });

    public AppReview(Snapshot? sample)
    {
        snapshot = sample;
        guide = Cleanup.Steps.Select(step => new CleanupRow(step,
            () => PropertyChanged?.Invoke(this, new(nameof(Progress))))).ToArray();
        rows = sample == null ? [] : Debloat.Analyze(sample, DateOnly.FromDateTime(DateTime.Today))
            .Select(f => new AppRow(f, Replan)).ToArray();
        int Count(Source type) => rows.Count(r => r.Result.App.Source == type);
        Summary = $"{Count(Source.Package)} packages   ·   {Count(Source.Desktop)} desktop entries   ·   " +
            $"{Count(Source.Startup)} startup   ·   {rows.Count(x => x.Result.Selectable)} optional";
    }

    void Refresh() => PropertyChanged?.Invoke(this, new(null));
    void Replan()
    {
        if (snapshot == null) return;
        try
        {
            Plan = Debloat.Preview(snapshot, rows.Where(r => r.Selected).Select(r => r.Result.App.Identity),
                DateOnly.FromDateTime(DateTime.Today));
        }
        catch (SecurityException)
        {
            Plan = [];
            warning = "Review expired. Scan again. ";
        }
        Refresh();
    }

    public void Clear()
    {
        foreach (var row in rows) row.Selected = false;
    }
}
