using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11;

public sealed record ProfileApp(string Family, string Name, string Product, GameProfile Minimum);
public sealed record Removal(string Family, string Identity);

public interface IProfileDeployment
{
    Snapshot Inspect();
    bool Removable(string identity);
    string? Read(string family);
    void Save(string family, string? identity);
    void Uninstall(string identity);
    void Register(string identity);
}

public static class ProfileApps
{
    // One fixed Store destination for each reviewed family. No scan-derived names or commands.
    public static ImmutableArray<ProfileApp> Catalog { get; } =
    [
        new("Microsoft.BingNews_8wekyb3d8bbwe", "Microsoft News", "9WZDNCRFHVFW", GameProfile.Light),
        new("Microsoft.MicrosoftSolitaireCollection_8wekyb3d8bbwe", "Microsoft Solitaire Collection", "9WZDNCRFHWD2", GameProfile.Medium),
        new("Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe", "Feedback Hub", "9NBLGGH4R32N", GameProfile.Medium),
        new("Microsoft.Todos_8wekyb3d8bbwe", "Microsoft To Do", "9NBLGGH5R558", GameProfile.Heavy),
        new("Clipchamp.Clipchamp_yxz26nhyzhsrt", "Microsoft Clipchamp", "9P1J8S7CCWWT", GameProfile.Heavy)
    ];

    public static ProfileApp Lookup(string family) =>
        Catalog.SingleOrDefault(a => a.Family == family) ?? throw new SecurityException("Unknown package.");

    public static ImmutableArray<Removal> Candidates(Snapshot pc, GameProfile profile, DateOnly today)
    {
        if (!GameProfiles.Debloating(profile)) return [];
        var eligible = Debloat.Analyze(pc, today).Where(x => x.Selectable);
        return [.. from app in Catalog
                   where app.Minimum <= profile
                   from result in eligible
                   where result.App.Family == app.Family
                   select new Removal(app.Family, result.App.Identity)];
    }

    static void Require(bool ok)
    {
        if (!ok) throw new SecurityException("Package or eligibility changed. Refresh and review.");
    }

    static Entry? Current(Snapshot pc, string family, DateOnly date)
    {
        Require(Cleanup.Available(pc, date) && pc.Apps != null && Debloat.Complete(pc.Apps));
        return pc.Apps!.Entries.SingleOrDefault(x => x.Source == Source.Package &&
            string.Equals(x.Family, family, StringComparison.OrdinalIgnoreCase));
    }

    static void Validate(Removal item)
    {
        Lookup(item.Family);
        Require(item.Identity is { Length: >0 and <=256 } && Debloat.ReviewedIdentity(item.Family, item.Identity));
    }

    public static void Check(IProfileDeployment host, GameProfile profile, ImmutableArray<Removal> chosen, DateOnly date)
    {
        Require(!chosen.IsDefaultOrEmpty && chosen.Length <= Catalog.Length &&
            chosen.DistinctBy(x => x.Family).Count() == chosen.Length);
        var available = Candidates(host.Inspect(), profile, date);
        foreach (var item in chosen)
        {
            Validate(item);
            Require(available.Contains(item) && host.Read(item.Family) == null && host.Removable(item.Identity));
        }
    }

    // Intent survives an interrupted uninstall. Never repeat removal from a saved record.
    public static void Remove(IProfileDeployment host, GameProfile profile, Removal item, DateOnly date)
    {
        Check(host, profile, [item], date);
        host.Save(item.Family, item.Identity);
        Require(host.Read(item.Family) == item.Identity);
        Require(Candidates(host.Inspect(), profile, date).Contains(item));
        host.Uninstall(item.Identity);
        Require(Current(host.Inspect(), item.Family, date) == null && host.Read(item.Family) == item.Identity);
    }

    public static void Restore(IProfileDeployment host, Removal item, DateOnly date)
    {
        Validate(item);
        Require(host.Read(item.Family) == item.Identity);
        var present = Current(host.Inspect(), item.Family, date);
        if (present == null) host.Register(item.Identity);
        var verified = Current(host.Inspect(), item.Family, date);
        // A healthy newer Store copy may have been reinstalled manually. Never downgrade it.
        Require(verified is { StoreMain:true, State:InstallState.Installed } && verified.Family == item.Family &&
            Debloat.ReviewedIdentity(item.Family, verified.Identity) &&
            (present != null || verified.Identity == item.Identity) && host.Read(item.Family) == item.Identity);
        host.Save(item.Family, null);
        Require(host.Read(item.Family) == null);
    }
}
