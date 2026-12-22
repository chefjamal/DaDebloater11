using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11;

public sealed record ProfileApp(string Family, string Name, string? Product, GameProfile Minimum, string Impact)
{
    public string Risk => Minimum switch { GameProfile.Light=>"Low risk", GameProfile.Medium=>"Moderate risk", _=>"Higher risk" };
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
        new("Microsoft.WindowsScan_8wekyb3d8bbwe", "Windows Scan", "9WZDNCRFJ3PV", GameProfile.Heavy, "Export scans and choose a scanning tool."),
        new("Microsoft.3DBuilder_8wekyb3d8bbwe", "3D Builder", "9WZDNCRFJ3T6", GameProfile.Light, "Export 3D models first."),
        new("Microsoft.549981C3F5F10_8wekyb3d8bbwe", "Cortana", "9NFFX4SZZ23L", GameProfile.Light, "Discontinued by Microsoft. You may not be able to reinstall it."),
        new("Microsoft.BingFoodAndDrink_8wekyb3d8bbwe", "MSN Food & Drink", "9WZDNCRFHV61", GameProfile.Light, "Discontinued. Save recipes and lists first."),
        new("Microsoft.BingHealthAndFitness_8wekyb3d8bbwe", "MSN Health & Fitness", "9WZDNCRFJ3Q5", GameProfile.Light, "Discontinued. Save tracked data first."),
        new("Microsoft.BingSports_8wekyb3d8bbwe", "MSN Sports", "9WZDNCRFHVH4", GameProfile.Light, "Favorite teams and score alerts."),
        new("Microsoft.BingTravel_8wekyb3d8bbwe", "MSN Travel", "9WZDNCRFJ3FT", GameProfile.Light, "Discontinued. Save trips first."),
        new("Microsoft.MixedReality.Portal_8wekyb3d8bbwe", "Mixed Reality Portal", "9NG1H8B3ZC7M", GameProfile.Light, "Keep for a Windows Mixed Reality headset."),
        new("king.com.BubbleWitch3Saga_kgqvnymyfvs32", "Bubble Witch 3 Saga", "9PHNB71MKR4J", GameProfile.Light, "Sync progress and purchases first."),
        new("Microsoft.BingTranslator_8wekyb3d8bbwe", "Translator", "9WZDNCRFJ3PG", GameProfile.Medium, "Offline languages and saved phrases may be deleted."),
        new("Microsoft.MicrosoftPCManager_8wekyb3d8bbwe", "Microsoft PC Manager", "9PM860492SZD", GameProfile.Medium, "Cleanup and startup tools. Windows Security stays installed."),
        new("Microsoft.Office.Sway_8wekyb3d8bbwe", "Sway", "9WZDNCRD2G0J", GameProfile.Medium, "Sync presentations first."),
        new("Microsoft.SkypeApp_kzf8qxf38zg5c", "Skype", "9WZDNCRFJ364", GameProfile.Medium, "Discontinued. Export chats and contacts first."),
        new("Microsoft.WindowsMaps_8wekyb3d8bbwe", "Windows Maps", "9WZDNCRDTBVB", GameProfile.Medium, "Offline maps and saved places may be deleted. You may not be able to reinstall it."),
        new("Microsoft.NetworkSpeedTest_8wekyb3d8bbwe", "Network Speed Test", "9WZDNCRFHX52", GameProfile.Medium, "Past results may be deleted."),
        new("Microsoft.OneConnect_8wekyb3d8bbwe", "Mobile Plans", "9NBLGGH5PNB1", GameProfile.Medium, "Keep for buying mobile data on a cellular laptop."),
        new("Microsoft.Print3D_8wekyb3d8bbwe", "Print 3D", "9PBPCH085S3S", GameProfile.Medium, "Choose another 3D printing app first."),
        new("Microsoft.MicrosoftPowerBIForWindows_8wekyb3d8bbwe", "Power BI", "9NBLGGGZLXN1", GameProfile.Heavy, "Keep for work reports. Power BI Desktop is separate."),
        new("microsoft.windowscommunicationsapps_8wekyb3d8bbwe", "Mail and Calendar", "9WZDNCRFHVQM", GameProfile.Heavy, "Sync mail and export local folders first. You may not be able to reinstall it."),
        new("Microsoft.BingSearch_8wekyb3d8bbwe", "Microsoft Bing search", "9NZBF4GT040C", GameProfile.Heavy, "Web results in Windows Search may stop working."),
        new("Microsoft.XboxApp_8wekyb3d8bbwe", "Xbox Console Companion", "9WZDNCRFJBD8", GameProfile.Heavy, "Replaced by the Xbox app. You may not be able to reinstall it."),
        new("D5EA27B7.Duolingo-LearnLanguagesforFree_yx6k7tf7xvsea", "Duolingo", "9WZDNCRCV5XN", GameProfile.Light, "Progress stays in your Duolingo account."),
        new("Flipboard.Flipboard_3f5azkryzdbc4", "Flipboard", "9WZDNCRFJ32Q", GameProfile.Light, "Saved stories stay in your account."),
        new("HULULLC.HULUPLUS_fphbd361v8tya", "Hulu", "9WZDNCRFJ3L1", GameProfile.Light, "Sign in again if you reinstall."),
        new("A278AB0D.MarchofEmpires_h6adky7gbf63m", "March of Empires", "9NBLGGH33ZDV", GameProfile.Light, "Link your progress to an account first."),
        new("A278AB0D.DisneyMagicKingdoms_h6adky7gbf63m", "Disney Magic Kingdoms", "9NBLGGH6BNG3", GameProfile.Light, "Link your progress to an account first."),
        new("2FE3CB00.PicsArt-PhotoStudio_crhqpqs3x1ygc", "Picsart", "9WZDNCRFJ10M", GameProfile.Light, "Export photos and edits first."),
        new("PandoraMediaInc.29680B314EFC2_n619g4d5j0fnw", "Pandora", "9WZDNCRFJ46V", GameProfile.Light, "Stations stay in your account."),
        new("Amazon.com.Amazon_343d40qqvtj1t", "Amazon shopping", "9WZDNCRFJ13V", GameProfile.Light, "The website keeps working."),
        new("ClearChannelRadioDigital.iHeartRadio_a76a11dkgb644", "iHeartRadio", "9WZDNCRFJ223", GameProfile.Light, "Saved stations stay in your account."),
        new("6Wunderkinder.Wunderlist_b4cwydgxqx59r", "Wunderlist", "9WZDNCRDFXZS", GameProfile.Light, "Discontinued. You may not be able to reinstall it."),
        new("Drawboard.DrawboardPDF_gqbn7fs4pywxm", "Drawboard PDF", "9WZDNCRFHWQT", GameProfile.Medium, "Save marked-up documents first."),
        new("WinZipComputing.WinZipUniversal_3ykzqggjzj4z0", "WinZip Universal", "9NBLGGH5Q1ZL", GameProfile.Medium, "Windows can still open ZIP files."),
        new("89006A2E.AutodeskSketchBook_tf1gferkr813w", "Autodesk SketchBook", "9NBLGGH4VZW5", GameProfile.Medium, "Export every drawing first."),
        new("Microsoft.M365Companions_8wekyb3d8bbwe", "Microsoft 365 companions", null, GameProfile.Medium, "Taskbar People, Files and Calendar. Office apps stay installed."),
        new("Microsoft.RemoteDesktop_8wekyb3d8bbwe", "Microsoft Remote Desktop", "9WZDNCRFJ3PS", GameProfile.Heavy, "Saved connections may be deleted. The built-in Remote Desktop Connection stays."),
        new("MicrosoftCorporationII.Windows365_8wekyb3d8bbwe", "Windows App", "9N1F85V9T8BN", GameProfile.Heavy, "Keep for Cloud PCs and remote work desktops."),
        new("5A894077.McAfeeSecurity_wafk5atnkzcwy", "McAfee Personal Security", "9N1SQW2NKPDS", GameProfile.Heavy, "Check that Microsoft Defender is on afterward. The full McAfee program is separate."),
        new("MicrosoftWindows.Client.WebExperience_cw5n1h2txyewy", "Widgets", "9MSSGKG348SP", GameProfile.Heavy, "Removes the Widgets panel. Windows updates can bring it back."),
        new("Microsoft.WidgetsPlatformRuntime_8wekyb3d8bbwe", "Widgets runtime", "9N3RK8ZV2ZR8", GameProfile.Heavy, "Widgets from other apps stop working."),
        new("Microsoft.StartExperiencesApp_8wekyb3d8bbwe", "Start Experiences", "9PC1H9VN18CM", GameProfile.Heavy, "News and feeds in Widgets stop working."),
        new("Microsoft.Office.Lens_8wekyb3d8bbwe", "Microsoft Lens", null, GameProfile.Medium, "Discontinued. Save scans that are only on this PC first. You may not be able to reinstall it."),
        new("Microsoft.Wallet_8wekyb3d8bbwe", "Microsoft Wallet", null, GameProfile.Medium, "Discontinued. You may not be able to reinstall it."),
        new("Microsoft.MSPaint_8wekyb3d8bbwe", "Paint 3D", null, GameProfile.Medium, "Discontinued. Export 3D projects first. Paint stays installed."),
        new("Microsoft.Windows.DevHome_8wekyb3d8bbwe", "Dev Home", null, GameProfile.Medium, "Discontinued tool for developers. You may not be able to reinstall it."),
        new("Microsoft.Edge.GameAssist_8wekyb3d8bbwe", "Edge Game Assist", null, GameProfile.Medium, "The browser inside Game Bar. Edge can bring it back."),
        new("Microsoft.CommsPhone_8wekyb3d8bbwe", "Phone (old version)", null, GameProfile.Heavy, "For older Windows versions. Phone Link is separate."),
        new("MicrosoftCorporationII.MicrosoftFamily_8wekyb3d8bbwe", "Microsoft Family", null, GameProfile.Heavy, "Keep this if you use Family Safety. Limits for children can stop working.")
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
