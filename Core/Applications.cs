using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11;

public enum Source { Package, Desktop, Startup, Provisioned }
public enum InstallState
{
    Unknown, Registered, Installed, Stub, Framework, Bundle, Component, Resource,
    Development, Partial, Unhealthy, Provisioned
}
public enum Assessment { Optional, Protected, Blocked, Inventory }

public sealed record Entry(Source Source, string Name, string Publisher, string Identity, string Version,
    string Scope, string Family = "", bool StoreMain = false, ImmutableArray<string> Dependencies = default,
    InstallState State = InstallState.Registered);

public sealed record Inventory(ImmutableArray<Entry> Entries, bool PackagesComplete, ImmutableArray<string> Notices);
public sealed record Finding(Entry App, Assessment Status, string Reason, ImmutableArray<string> RequiredBy)
{
    public bool Selectable => Status == Assessment.Optional;
    public string Caption => $"{Status}  ·  {App.Source}  ·  {App.Scope}  ·  {App.State}";
    public string PublisherVersion => $"{App.Publisher}  ·  {App.Version}";
    public string Requires => App.Dependencies.IsDefault ? "Unavailable" :
        App.Dependencies.IsEmpty ? "None reported" : string.Join(Environment.NewLine, App.Dependencies);
    public string Consumers => App.Source != Source.Package ? "Unavailable" :
        RequiredBy.IsEmpty ? "None observed" : string.Join(Environment.NewLine, RequiredBy);
}

public sealed record RemovalPreview(string Name, string Identity, string Impact)
{
    public string Scope => "Current user only";
    public string Recovery => "Reinstallation may require the Store. Local data and settings may be lost.";
}

public static class Debloat
{
    // Review candidates only. These identities confer no authority to remove a package.
    static readonly Dictionary<string, string> Catalog = new(StringComparer.Ordinal)
    {
        ["Microsoft.MicrosoftSolitaireCollection_8wekyb3d8bbwe"] = "Keep if you play Solitaire. Local game progress may be lost.",
        ["Microsoft.BingNews_8wekyb3d8bbwe"] = "Keep if you use Microsoft News or its alerts.",
        ["Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe"] = "Keep for Windows feedback, Insider reports and troubleshooting.",
        ["Microsoft.Todos_8wekyb3d8bbwe"] = "Keep if you use To Do. Check that tasks have synced first.",
        ["Clipchamp.Clipchamp_yxz26nhyzhsrt"] = "Keep if you edit videos. Back up projects and local media first."
    };

    public static ImmutableArray<string> ReviewedFamilies { get; } = [.. Catalog.Keys.Order(StringComparer.Ordinal)];

    public static bool ReviewedIdentity(string family, string fullName)
    {
        var fields = fullName.Split('_');
        return Catalog.ContainsKey(family) && fields.Length == 5 &&
            Exact(new(Source.Package,"","",fullName,fields[1],"",family));
    }

    static bool Exact(Entry item)
    {
        var fields = item.Identity.Split('_');
        return fields.Length == 5 && fields[0] + "_" + fields[4] == item.Family &&
            fields[1] == item.Version && Version.TryParse(item.Version, out var version) &&
            version.Revision >= 0 && version.ToString() == item.Version &&
            version.Major <= ushort.MaxValue && version.Minor <= ushort.MaxValue &&
            version.Build <= ushort.MaxValue && version.Revision <= ushort.MaxValue &&
            fields[2] is "x86" or "x64" or "neutral" && fields[3] == "";
    }

    internal static bool Complete(Inventory inventory)
    {
        var packages = inventory.Entries.Where(x => x.Source == Source.Package).ToArray();
        return inventory.PackagesComplete && packages.All(p =>
            !p.Dependencies.IsDefault && !string.IsNullOrWhiteSpace(p.Identity) &&
            !string.IsNullOrWhiteSpace(p.Family) && !p.Dependencies.Any(string.IsNullOrWhiteSpace)) &&
            packages.DistinctBy(p => p.Identity, StringComparer.OrdinalIgnoreCase).Count() == packages.Length;
    }

    public static ImmutableArray<Finding> Analyze(Snapshot snapshot, DateOnly today)
    {
        if (snapshot.Apps is not { } inventory) return [];
        var packages = inventory.Entries.Where(x => x.Source == Source.Package).ToArray();
        var byFamily = packages.ToLookup(p => p.Family, StringComparer.OrdinalIgnoreCase);
        var graphKnown = Complete(inventory);
        var reverse = packages.Where(p => !p.Dependencies.IsDefault)
            .SelectMany(p => p.Dependencies.Select(d => (Dependency: d, Consumer: p.Identity)))
            .ToLookup(x => x.Dependency, x => x.Consumer, StringComparer.OrdinalIgnoreCase);
        bool supported = Planner.Supported(snapshot, today);

        Finding Assess(Entry item)
        {
            if (item.Source != Source.Package)
                return new(item, Assessment.Inventory, item.Source switch
                {
                    Source.Startup => "Sign-in registration. Enabled state and startup impact are unknown. Check Task Manager before making decisions.",
                    Source.Provisioned => "Provisioned for new accounts. Outside the current-user review.",
                    _ => "Desktop registration. Dependencies and uninstall safety are unverified."
                }, []);
            ImmutableArray<string> consumers = [.. reverse[item.Identity].Distinct(StringComparer.OrdinalIgnoreCase)];
            Finding Keep(string reason) => new(item, Assessment.Protected, reason, consumers);
            Finding Block(string reason) => new(item, Assessment.Blocked, reason, consumers);
            if (string.IsNullOrWhiteSpace(item.Family) || string.IsNullOrWhiteSpace(item.Identity) ||
                !Catalog.TryGetValue(item.Family, out var impact))
                return Keep("Outside the reviewed list. Windows components, runtimes and gaming services stay protected.");
            if (!item.StoreMain || item.State != InstallState.Installed || !Exact(item))
                return Keep("Review requires a healthy, fully installed Store app with a verified identity.");
            if (!supported || snapshot.Managed != false) return Block("Windows support or device management prevents review.");
            if (!graphKnown || byFamily[item.Family].Count() != 1)
                return Block("Incomplete or ambiguous package inventory.");
            if (consumers.Length != 0) return Block("Another package references this app. Keep it installed.");
            return new(item, Assessment.Optional, impact, consumers);
        }
        return [.. inventory.Entries.Select(Assess).OrderBy(f => f.Status).ThenBy(f => f.App.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public static ImmutableArray<RemovalPreview> Preview(Snapshot snapshot, IEnumerable<string> identities, DateOnly today)
    {
        var selected = identities.Take(Catalog.Count + 1).ToArray();
        if (selected.Length > Catalog.Count || selected.Any(string.IsNullOrWhiteSpace) ||
            selected.Distinct(StringComparer.Ordinal).Count() != selected.Length)
            throw new SecurityException("Invalid package selection");
        var allowed = Analyze(snapshot, today).Where(f => f.Selectable).ToDictionary(f => f.App.Identity, StringComparer.Ordinal);
        return [.. selected.Select(id => allowed.TryGetValue(id,out var f)
            ? new RemovalPreview(f.App.Name,id,f.Reason)
            : throw new SecurityException("Review unavailable for this package"))];
    }
}
