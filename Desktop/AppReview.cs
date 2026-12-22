using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using System.Security;
using System.Windows.Data;

namespace DaDebloater11;

public sealed class AppRow(Finding finding, Action changed, bool starts = false) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public Finding Result => finding;
    public bool Expanded
    {
        get;
        set { if (field != value) { field = value; PropertyChanged?.Invoke(this, new(nameof(Expanded))); } }
    }
    // Pill text, tone, icon and one plain line. The exact reason stays in the details.
    readonly (string Text, string Tone, string Glyph, string Line) plain = finding switch
    {
        { Selectable: true } => ("Can be removed", "Accent", Icons.Check, finding.Reason),
        { App.Source: Source.Desktop } => ("Desktop program", "Neutral", Icons.Window, "Uninstall it in Windows, under Installed apps."),
        { App.Source: Source.Startup } => ("Startup entry", "Neutral", Icons.Power, "May start when you sign in. Task Manager shows if it is on."),
        { App.Source: Source.Provisioned } => ("For new accounts", "Neutral", Icons.People, "Windows adds this app to new accounts on this PC."),
        { Status: Assessment.Blocked, RequiredBy.IsEmpty: false } => ("Needed by an app", "Neutral", Icons.Link, "Another app uses this one, so it stays installed."),
        { Status: Assessment.Blocked } => ("Blocked for now", "Neutral", Icons.Blocked, "This PC or the last scan does not allow it. Open the details."),
        { App.State: InstallState.Framework or InstallState.Resource or InstallState.Component or InstallState.Bundle } =>
            ("Shared files", "Neutral", Icons.Layers, "Shared or extra files for other apps. They stay installed."),
        _ when ProfileApps.Catalog.Any(a => a.Family == finding.App.Family) =>
            ("Protected", "Neutral", Icons.Lock, "Only complete, healthy Store apps can be removed here."),
        _ when finding.App.Family.EndsWith("_cw5n1h2txyewy", StringComparison.OrdinalIgnoreCase) =>
            ("Part of Windows", "Neutral", Icons.Shield, "Comes with Windows, so it stays installed."),
        _ => ("Protected", "Neutral", Icons.Lock, "Not on the list of apps this page can remove.")
    };
    public string State => plain.Text;
    public string Tone => plain.Tone;
    public string Glyph => plain.Glyph;
    // The app also has a startup entry with the same name. It is shown here instead of as a second row.
    public bool Starts => starts;
    public string Line => starts ? plain.Line + " May start when you sign in." : plain.Line;
    public string Risk => finding.Selectable ? ProfileApps.Lookup(finding.App.Family).Risk : "";
    public IEnumerable<Fact> Details =>
    [
        new(finding.Selectable ? "Before you remove it" : "Why", finding.Reason),
        new("Made by", finding.App.Publisher),
        new("Version", string.IsNullOrWhiteSpace(finding.App.Version) ? "Unavailable" : finding.App.Version),
        new("Installed for", finding.App.Scope switch { "Current user" => "Your account", "Future users" => "New accounts", var scope => scope }),
        new("Windows reports", $"{finding.App.Source}, {finding.App.State}"),
        new("Starts with Windows", starts || finding.App.Source == Source.Startup ? "It may. See Startup and Start menu." : "No entry with this name."),
        new("Full name", finding.App.Identity),
        new("Uses", finding.Requires),
        new("Used by", finding.Consumers)
    ];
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

// Shows fixed filter and result values in plain words. The values themselves stay the same.
public sealed class PlainWords : IValueConverter
{
    public static PlainWords Instance { get; } = new();
    internal static (string Name, string Help) Filter(string? value) => value switch
    {
        "All entries" => ("Everything", "Apps, desktop programs and startup entries on this PC."),
        "Optional" => ("Can be removed", "Extra apps you can remove on this page."),
        "Selected" => ("Selected", "Only the apps you ticked."),
        "Protected" => ("Protected", "Parts of Windows and apps this page does not remove."),
        "Blocked" => ("Blocked for now", "Known extra apps that another app or this PC holds back."),
        "Packages" => ("Windows and Store apps", "Apps from Windows or the Microsoft Store."),
        "Desktop" => ("Desktop programs", "Classic programs. You uninstall them in Windows."),
        "Startup" => ("Startup entries", "Programs that may start when you sign in."),
        "Provisioned" => ("For new accounts", "Apps Windows adds to every new account."),
        "All levels" => ("Any risk", ""),
        "Low" => ("Low risk", ""),
        _ => (value ?? "", "")
    };
    static string Result(Decision item, string? part) => part switch
    {
        "Current" => item.Current.Replace("Run entries", item.Current == "1 Run entries" ? "startup entry" : "startup entries", StringComparison.Ordinal),
        "Status" => item.Status switch { Outcome.Review => "Take a look", Outcome.Clear => "Looks good", _ => "Not checked" },
        "Tone" => item.Status switch { Outcome.Review => "Info", Outcome.Clear => "Good", _ => "Neutral" },
        "Glyph" => item.Status switch { Outcome.Review => Icons.View, Outcome.Clear => Icons.Check, _ => Icons.Blocked },
        "Icon" => item.Rule.Id switch { Probe.Startup => Icons.Power, Probe.Storage => Icons.Storage, Probe.Memory => Icons.Memory, _ => Icons.Chip },
        _ => item.Reason switch
        {
            "Unverified Windows configuration" => "Skipped, because this Windows version is not on the supported list.",
            "Management detected or unknown" => "Skipped, because this may be a work or school PC.",
            "Missing measurement" => "Skipped, because Windows did not return a value.",
            "Missing prerequisite" => "Skipped, because an earlier check has no result.",
            "No review suggested for this sample" => "Nothing to do here.",
            var reason => reason
        }
    };
    public object Convert(object? value, Type target, object? part, CultureInfo culture) =>
        value is Decision item ? Result(item, part as string) :
        part is "Help" ? Filter(value as string).Help : Filter(value as string).Name;
    public object ConvertBack(object? value, Type target, object? part, CultureInfo culture) => Binding.DoNothing;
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
    public string GroupHelp => PlainWords.Filter(group).Help;
    public ImmutableArray<RemovalPreview> Plan { get; private set; } = [];
    public bool HasPlan => !Plan.IsEmpty;
    public string PlanTitle => Plan.IsEmpty ? "Apps you selected" : $"Apps you selected  ·  {Plan.Length}";
    public string RemoveLabel => Plan.Length switch { 0 => "Remove optional apps", 1 => "Remove 1 app", var n => $"Remove {n} apps" };
    public string Summary { get; }
    public string Coverage => warning + (snapshot?.Apps is { } apps
        ? string.Join(" ", apps.Notices) : "No app list. Scan again to retry.");
    public string CountHelp => string.Join(Environment.NewLine, new[] { Summary, Coverage }.Where(x => x.Length != 0));
    public string ResultCount => $"{Visible.Count()} shown   ·   {Plan.Length} selected";
    public string Empty => Visible.Any() ? "" : snapshot?.Apps == null ? "No app list yet" :
        !string.IsNullOrWhiteSpace(query) ? "No app matches your search" :
        group switch { "Selected" => "Nothing selected yet", "Optional" => "No apps to remove", _ => "Nothing in this group" };
    public string EmptyHint => snapshot?.Apps == null ? "The list appears when a scan finishes. Press Scan PC to start one." :
        !string.IsNullOrWhiteSpace(query) ? "Try another word, or change the filter to Everything." :
        group switch
        {
            "Selected" => "Tick an app in the list and it shows up here.",
            "Optional" => "The extra apps are already gone, or this PC does not allow removing them here.",
            "Provisioned" => "Windows only shows this group to administrators.",
            _ => "Change the filter to see more."
        };
    public IEnumerable<AppRow> All => rows;
    // Names only decide what is shown together. They never decide what is removed.
    static string Plain(string name) => string.Concat(name.Where(char.IsLetterOrDigit)).ToUpperInvariant();
    static IEnumerable<AppRow> Join(IReadOnlyCollection<Finding> found, Action changed)
    {
        var apps = found.Where(f => f.App.Source is Source.Desktop or Source.Package).Select(f => Plain(f.App.Name)).Where(n => n.Length > 0).ToHashSet();
        var starts = found.Where(f => f.App.Source == Source.Startup).Select(f => Plain(f.App.Name)).ToHashSet();
        return found.Where(f => f.App.Source != Source.Startup || !apps.Contains(Plain(f.App.Name)))
            .Select(f => new AppRow(f, changed, f.App.Source is Source.Desktop or Source.Package && starts.Contains(Plain(f.App.Name))));
    }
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
            "Startup" => app.Source == Source.Startup || row.Starts,
            "Provisioned" => app.Source == Source.Provisioned,
            _ => f.Status.ToString() == group
        };
        return match && (string.IsNullOrWhiteSpace(query) ||
            $"{app.Name} {app.Publisher} {app.Identity} {app.Family}".Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
    });

    public AppReview(Snapshot? sample)
    {
        snapshot = sample;
        rows = sample == null ? [] : Join(Debloat.Analyze(sample, DateOnly.FromDateTime(DateTime.Today)), Replan)
            .OrderBy(r => Guid.TryParse(r.Result.App.Name, out _)).ThenBy(r => r.Result.App.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        int Count(Source type) => sample?.Apps?.Entries.Count(e => e.Source == type) ?? 0;
        Summary = $"{Count(Source.Package)} Windows and Store apps   ·   {Count(Source.Desktop)} desktop programs   ·   " +
            $"{Count(Source.Startup)} startup entries   ·   {rows.Count(x => x.Result.Selectable)} can be removed";
    }

    void Refresh() => PropertyChanged?.Invoke(this, new(null));
    void Notify(params string[] names)
    {
        foreach (var name in names) PropertyChanged?.Invoke(this, new(name));
    }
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
            warning = "This list is out of date. Scan again. ";
        }
        // Rebuilding the list on every tick would lose the keyboard position.
        if (group == "Selected") Refresh();
        else Notify(nameof(Plan), nameof(HasPlan), nameof(PlanTitle), nameof(RemoveLabel), nameof(ResultCount), nameof(Coverage), nameof(CountHelp));
    }

    public void Clear()
    {
        foreach (var row in rows) row.Selected = false;
    }
}
