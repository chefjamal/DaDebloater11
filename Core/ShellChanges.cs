using System.Collections.Immutable;

namespace DaDebloater11;

// Per-user switches that Windows Settings itself writes. No policies: HKCU\Software\Policies is admin-only.
public enum StartRule { RecentSection, RecentlyAdded, SearchHistory }
public sealed record StartSetting(string Key,string Name,string Title,string Effect,string Page,string SettingsId,string? Policy);
public enum StartAction { Disable, Restore, ClearBackup }

public static class StartRules
{
    // Absent and explicitly enabled are different originals, even when both look on.
    public static StartAction Review(int? current, byte[]? receipt, out int? original)
    {
        original = current;
        if (receipt == null)
        {
            if (current == 0) throw new InvalidOperationException("Already off in Windows Settings.");
            return StartAction.Disable;
        }
        original = receipt switch
        {
            [0,0,0,0,0] => null,
            [1,_,_,_,_] when BitConverter.ToInt32(receipt,1)!=0 => BitConverter.ToInt32(receipt,1),
            _ => throw new InvalidDataException("Invalid Start backup.")
        };
        if (current == original) return StartAction.ClearBackup;
        if (current == 0) return StartAction.Restore;
        throw new InvalidOperationException("Start changed outside the app. Review it in Windows Settings.");
    }

    const string Start=@"Software\Microsoft\Windows\CurrentVersion\Start";
    public static StartSetting Describe(StartRule rule) => rule switch
    {
        StartRule.RecentSection => new(Start,"ShowRecentSection","Hide the Recent section",
            "Turn off Recent in Start, the same as Settings › Personalization › Start.","ms-settings:personalization-start",
            "SystemSettings_Start_LayoutOptions_Recent_ToggleSwitch","HideRecommendedSection"),
        StartRule.RecentlyAdded => new(Start,"ShowRecentList","Hide recently added apps",
            "Turn off Show recently added apps in Start settings. Apps stay installed.","ms-settings:personalization-start",
            "SystemSettings_Start_ShowRecentlyAddedAppsGroup_CheckBox","HideRecentlyAddedApps"),
        StartRule.SearchHistory => new(@"Software\Microsoft\Windows\CurrentVersion\SearchSettings","IsDeviceSearchHistoryEnabled",
            "Turn off search history on this device","Turn off Search history in Settings › Privacy & security › Search permissions.",
            "ms-settings:search-permissions","SystemSettings_Search_MyDeviceHistory_ToggleSwitch",null),
        _ => throw new ArgumentOutOfRangeException(nameof(rule))
    };
}

public sealed record StartupItem(string Key,string Name);
public static class StartupCatalog
{
    // Only the approval flag may change. Never read or launch a Run command.
    public static ImmutableArray<StartupItem> Items { get; } =
    [
        new("OneDrive","OneDrive"), new("Discord","Discord"), new("Spotify","Spotify"),
        new("Steam","Steam"), new("EpicGamesLauncher","Epic Games Launcher"), new("GOG Galaxy","GOG Galaxy"),
        new("com.squirrel.Teams.Teams","Teams classic"), new("Slack","Slack"), new("Zoom","Zoom"),
        new("Telegram Desktop","Telegram"), new("Dropbox","Dropbox"), new("Skype","Skype"),
        new("Battle.net","Battle.net"), new("RiotClient","Riot Client"), new("EA Desktop","EA app"),
        new("Ubisoft Game Launcher","Ubisoft Connect"), new("WhatsApp","WhatsApp"), new("Notion","Notion"),
        new("GitHubDesktop","GitHub Desktop"), new("Docker Desktop","Docker Desktop"),
        new("Epic Games Launcher","Epic Games Launcher"), new("GalaxyClient","GOG Galaxy"),
        new("Microsoft Teams","Teams classic"), new("Teams","Teams classic"), new("Telegram","Telegram"),
        new("com.squirrel.slack.slack","Slack"), new("com.squirrel.Discord.Discord","Discord"),
        new("DiscordCanary","Discord Canary"), new("DiscordPTB","Discord PTB"), new("Twitch","Twitch"),
        new("LogiOptionsPlus","Logi Options+"), new("Overwolf","Overwolf"), new("BattleNet","Battle.net"),
        new("TIDAL","TIDAL"), new("Amazon Music","Amazon Music"), new("ZoomIt","ZoomIt"),
        new("PowerToys","PowerToys"), new("Signal","Signal"), new("Opera Browser Assistant","Opera Browser Assistant"),
        new("GoogleDriveFS","Google Drive"), new("Nextcloud","Nextcloud"), new("MEGAsync","MEGA"),
        new("Plex Media Server","Plex Media Server"), new("Syncthing","Syncthing"), new("qBittorrent","qBittorrent"),
        new("Rainmeter","Rainmeter"), new("ShareX","ShareX"), new("Everything","Everything"),
        new("KeePassXC","KeePassXC"), new("Bitwarden","Bitwarden"), new("Viber","Viber"),
        new("SpotifyWebHelper","Spotify Web Helper"), new("Steam Client Bootstrapper","Steam"),
        new("com.squirrel.signal-desktop.Signal","Signal"), new("com.squirrel.Postman.Postman","Postman"),
        new("Figma","Figma"), new("obs64","OBS Studio"), new("Parsec","Parsec"),
        new("KDE Connect","KDE Connect"), new("LocalSend","LocalSend"), new("WallpaperEngine","Wallpaper Engine")
    ];

    // One hundred history rows with names this long still fit the history size limit.
    public const int LogLength = 60;
    // For showing only. Windows marks "off" with the lowest bit, whatever the other bytes say.
    public static bool Shown(byte[]? value) => value is not { Length:>0 } || (value[0] & 1)==0;
    public static string Title(string name)
    {
        if (name.StartsWith("MicrosoftEdgeAutoLaunch_",StringComparison.OrdinalIgnoreCase)) return "Microsoft Edge";
        if (name.Equals("SecurityHealth",StringComparison.OrdinalIgnoreCase)) return "Windows Security";
        if (name.Equals("OneDriveSetup",StringComparison.OrdinalIgnoreCase)) return "OneDrive setup";
        if (name.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase) && name.Length>4) name=name[..^4];
        return Items.FirstOrDefault(i=>i.Key.Equals(name,StringComparison.OrdinalIgnoreCase))?.Name ?? name;
    }
    public static bool Enabled(byte[]? value) => value == null ||
        value is { Length:12 } && value[0]==2 && value.Skip(1).All(b=>b==0);
    public static byte[] Disable(long timestamp)
    {
        if (timestamp <= 0) throw new ArgumentOutOfRangeException(nameof(timestamp));
        return [3,0,0,0,..BitConverter.GetBytes(timestamp)];
    }
}
