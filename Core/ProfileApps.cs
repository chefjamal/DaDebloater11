using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11;

public sealed record ProfileApp(string Family, string Name, string? Product, GameProfile Minimum, string Impact)
{
    public string StoreUri => Product == null ? $"ms-windows-store://pdp/?PFN={Family}" :
        $"ms-windows-store://pdp/?ProductId={Product}";
}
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
        new("Microsoft.BingNews_8wekyb3d8bbwe", "Microsoft News", "9WZDNCRFHVFW", GameProfile.Light, "News feed and alerts."),
        new("Microsoft.MicrosoftSolitaireCollection_8wekyb3d8bbwe", "Microsoft Solitaire Collection", "9WZDNCRFHWD2", GameProfile.Medium, "Sync local game progress first."),
        new("Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe", "Feedback Hub", "9NBLGGH4R32N", GameProfile.Medium, "Keep for Insider reports and troubleshooting."),
        new("Microsoft.Todos_8wekyb3d8bbwe", "Microsoft To Do", "9NBLGGH5R558", GameProfile.Heavy, "Sync tasks before removing."),
        new("Clipchamp.Clipchamp_yxz26nhyzhsrt", "Microsoft Clipchamp", "9P1J8S7CCWWT", GameProfile.Heavy, "Back up projects and local media first."),
        new("Microsoft.BingWeather_8wekyb3d8bbwe", "MSN Weather", "9WZDNCRFJ3Q2", GameProfile.Light, "Saved locations and weather alerts."),
        new("Microsoft.Getstarted_8wekyb3d8bbwe", "Windows Tips", "9WZDNCRDTBJJ", GameProfile.Light, "Windows feature tutorials."),
        new("Microsoft.MicrosoftOfficeHub_8wekyb3d8bbwe", "Microsoft 365 Copilot hub", "9WZDNCRD29V9", GameProfile.Light, "Office shortcuts and Microsoft 365 home. Desktop Office stays installed."),
        new("Microsoft.BingFinance_8wekyb3d8bbwe", "MSN Money", "9WZDNCRFHV4V", GameProfile.Light, "Save your watch lists first."),
        new("Microsoft.Copilot_8wekyb3d8bbwe", "Microsoft Copilot", "9NHT9RB2F4HD", GameProfile.Medium, "Removes the standalone app only."),
        new("Microsoft.GetHelp_8wekyb3d8bbwe", "Get Help", "9PKDZBMV1H3T", GameProfile.Medium, "Windows troubleshooting links may stop working."),
        new("Microsoft.YourPhone_8wekyb3d8bbwe", "Phone Link", "9NMPJ99VJBWV", GameProfile.Medium, "Disconnects phone notifications and messaging."),
        new("Microsoft.Microsoft3DViewer_8wekyb3d8bbwe", "3D Viewer", "9NBLGGH42THS", GameProfile.Medium, "Choose another 3D model viewer first."),
        new("MicrosoftTeams_8wekyb3d8bbwe", "Teams personal", null, GameProfile.Medium, "Check chat sync and meeting links."),
        new("MSTeams_8wekyb3d8bbwe", "Microsoft Teams", null, GameProfile.Medium, "Keep for work or school meetings and calls."),
        new("MicrosoftCorporationII.QuickAssist_8wekyb3d8bbwe", "Quick Assist", "9P7BP5VNWKX5", GameProfile.Medium, "Windows remote support sessions."),
        new("Microsoft.PowerAutomateDesktop_8wekyb3d8bbwe", "Power Automate", "9NFTCH6J7FHV", GameProfile.Medium, "Back up local flows and check automation dependencies."),
        new("Microsoft.MicrosoftJournal_8wekyb3d8bbwe", "Microsoft Journal", "9N318R854RHH", GameProfile.Medium, "Export notebooks first."),
        new("Microsoft.OutlookforWindows_8wekyb3d8bbwe", "Outlook for Windows", "9NRX63209R7B", GameProfile.Heavy, "Sync mail, contacts, drafts and calendar first."),
        new("Microsoft.People_8wekyb3d8bbwe", "People", "9NBLGGH10PG8", GameProfile.Heavy, "Sync local contacts first."),
        new("Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe", "Sticky Notes", "9NBLGGH4QGHW", GameProfile.Heavy, "Export or sync all notes first."),
        new("Microsoft.Office.OneNote_8wekyb3d8bbwe", "OneNote for Windows", "9WZDNCRFHVJL", GameProfile.Heavy, "Sync every notebook first."),
        new("Microsoft.ZuneMusic_8wekyb3d8bbwe", "Media Player", "9WZDNCRFJ3PT", GameProfile.Heavy, "Choose another audio player and back up playlists."),
        new("Microsoft.ZuneVideo_8wekyb3d8bbwe", "Movies & TV", "9WZDNCRFJ3P2", GameProfile.Heavy, "Check purchases and offline video licenses."),
        new("Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", "Sound Recorder", "9WZDNCRFHWKN", GameProfile.Heavy, "Copy recordings to another location."),
        new("Microsoft.WindowsAlarms_8wekyb3d8bbwe", "Clock", "9WZDNCRFJ3PR", GameProfile.Heavy, "Alarms, timers and Focus sessions may stop."),
        new("Microsoft.WindowsCamera_8wekyb3d8bbwe", "Camera", "9WZDNCRFJBBG", GameProfile.Heavy, "Keep for capturing photos and videos."),
        new("Microsoft.Windows.Photos_8wekyb3d8bbwe", "Photos", "9WZDNCRFJBH4", GameProfile.Heavy, "Choose a new photo viewer and save local edits."),
        new("Microsoft.Paint_8wekyb3d8bbwe", "Paint", "9PCFS5B6T72H", GameProfile.Heavy, "Choose another image editor."),
        new("Microsoft.ScreenSketch_8wekyb3d8bbwe", "Snipping Tool", "9MZ95KL8MR0L", GameProfile.Heavy, "Screenshot and recording shortcuts may stop."),
        new("Microsoft.WindowsCalculator_8wekyb3d8bbwe", "Calculator", "9WZDNCRFHVN5", GameProfile.Heavy, "Calculator shortcuts will stop working."),
        new("Microsoft.WindowsNotepad_8wekyb3d8bbwe", "Notepad", "9MSMLRH6LZF3", GameProfile.Heavy, "Save every open tab and choose a text editor."),
        new("Microsoft.GamingApp_8wekyb3d8bbwe", "Xbox app", "9MV0B5HZVK9Z", GameProfile.Heavy, "Keep for Game Pass, Xbox installs and game management."),
        new("BytedancePte.Ltd.TikTok_6yccndn6064se", "TikTok", "9NH2GPH4JZS4", GameProfile.Light, "Save local drafts and videos first."),
        new("Facebook.InstagramBeta_8xx8rvfyw5nnt", "Instagram", "9NBLGGH5L9XT", GameProfile.Light, "Save drafts before removing."),
        new("Facebook.Facebook_8xx8rvfyw5nnt", "Facebook", "9WZDNCRFJ2WL", GameProfile.Light, "Check for unsent posts first."),
        new("4DF9E0F8.Netflix_mcm4njqhnhss8", "Netflix", "9WZDNCRFJ3TJ", GameProfile.Light, "Offline downloads may be deleted."),
        new("SpotifyAB.SpotifyMusic_zpdnekdrzrea0", "Spotify", "9NCBCSZSJRSB", GameProfile.Light, "Offline tracks and local preferences may be deleted."),
        new("AmazonVideo.PrimeVideo_pwbj9vvecjh7j", "Prime Video", "9P6RC76MSMMJ", GameProfile.Light, "Downloaded videos may be lost."),
        new("Disney.37853FC22B2CE_6rarf9sa4v8jt", "Disney+", "9NXQXXLFST89", GameProfile.Light, "Downloads and local preferences may be lost."),
        new("7EE7776C.LinkedInforWindows_w1wdnht996qgy", "LinkedIn", "9WZDNCRFJ4Q7", GameProfile.Light, "Save drafts before removing."),
        new("1424566A.147190DF3DE79_5byw4zywtsh80", "Pinterest", "9PFHDSF91B9R", GameProfile.Light, "Sync saved content first."),
        new("king.com.CandyCrushSaga_kgqvnymyfvs32", "Candy Crush Saga", "9NBLGGH18846", GameProfile.Light, "Sync progress and purchases first."),
        new("king.com.CandyCrushSodaSaga_kgqvnymyfvs32", "Candy Crush Soda Saga", "9NBLGGH1ZRPV", GameProfile.Light, "Sync progress and purchases first."),
        new("5319275A.WhatsAppDesktop_cv1g1gvanyjgm", "WhatsApp", "9NKSQGP7F2NH", GameProfile.Medium, "Check message sync and save local media first."),
        new("AdobeSystemsIncorporated.AdobeCreativeCloudExpress_ynb6jyjzte8ga", "Adobe Express", "9P94LH3Q1CP5", GameProfile.Medium, "Save local projects first."),
        new("AdobeSystemsIncorporated.AdobePhotoshopExpress_ynb6jyjzte8ga", "Adobe Photoshop Express", "9WZDNCRFJ27N", GameProfile.Medium, "Export photos and edits first."),
        new("Microsoft.Whiteboard_8wekyb3d8bbwe", "Microsoft Whiteboard", "9MSPC6MP8FM4", GameProfile.Medium, "Sync all boards before removal."),
        new("Microsoft.Messaging_8wekyb3d8bbwe", "Microsoft Messaging", "9WZDNCRFJBQ6", GameProfile.Medium, "Save local messages. Older app versions may be unavailable."),
        new("Microsoft.WindowsScan_8wekyb3d8bbwe", "Windows Scan", "9WZDNCRFJ3PV", GameProfile.Heavy, "Export scans and choose a scanning tool.")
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
