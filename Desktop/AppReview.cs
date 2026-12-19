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

public sealed class AppReview : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    readonly Snapshot? snapshot;
    readonly AppRow[] rows;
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
