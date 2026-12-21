using System.Collections.Immutable;
using System.Text.Json;

namespace DaDebloater11;

public enum StartRule { Recommended, Websites, RecentApps, SearchHistory, Categories }
public static class StartRules
{
    public static (string Name,string Title,string Effect) Describe(StartRule rule) => rule switch
    {
        StartRule.Recommended => ("HideRecommendedSection","Hide Recommended","Hide the list of recommended files and apps."),
        StartRule.Websites => ("HideRecommendedPersonalizedSites","Hide suggested websites","Hide website recommendations based on browsing history."),
        StartRule.RecentApps => ("HideRecentlyAddedApps","Hide recently added apps","Hide recent installs in Start without uninstalling them."),
        StartRule.SearchHistory => ("DisableSearchBoxSuggestions","Stop Explorer search history","Stop File Explorer from saving new search box entries or suggesting previous queries."),
        StartRule.Categories => ("HideCategoryView","Hide Start categories","Remove category view on Windows builds that offer it."),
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
        new("KeePassXC","KeePassXC"), new("Bitwarden","Bitwarden"), new("Viber","Viber")
    ];

    public static bool Enabled(byte[]? value) => value == null ||
        value is { Length:12 } && value[0]==2 && value.Skip(1).All(b=>b==0);
    public static byte[] Disable(long timestamp)
    {
        if (timestamp <= 0) throw new ArgumentOutOfRangeException(nameof(timestamp));
        return [3,0,0,0,..BitConverter.GetBytes(timestamp)];
    }
}

public sealed record StartPin(string Kind,string Value)
{
    public string? KnownApp => Kind=="packagedAppId"
        ? ProfileApps.Catalog.FirstOrDefault(a=>Value.StartsWith(a.Family+"!",StringComparison.OrdinalIgnoreCase))?.Name
        : null;
}
public static class StartPins
{
    public static ImmutableArray<StartPin> Parse(string json)
    {
        if (json.Length is 0 or >65536) throw new InvalidDataException();
        using var doc = JsonDocument.Parse(json,new JsonDocumentOptions { MaxDepth=5 });
        var root = doc.RootElement;
        if (root.EnumerateObject().Count(p=>p.Name=="pinnedList")!=1 ||
            root.EnumerateObject().Any(p=>p.Name is not ("pinnedList" or "applyOnce"))) throw new InvalidDataException();
        var result = ImmutableArray.CreateBuilder<StartPin>();
        foreach (var item in root.GetProperty("pinnedList").EnumerateArray())
        {
            var field = item.EnumerateObject().Single();
            var value = field.Value.GetString();
            if (field.Name is not ("packagedAppId" or "desktopAppId" or "desktopAppLink") ||
                string.IsNullOrWhiteSpace(value) || value.Length>512 || value.Any(char.IsControl) ||
                result.Count>=128) throw new InvalidDataException();
            if (field.Name=="desktopAppLink")
            {
                if (!(value.StartsWith(@"%APPDATA%\Microsoft\Windows\Start Menu\Programs\",StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith(@"%ALLUSERSPROFILE%\Microsoft\Windows\Start Menu\Programs\",StringComparison.OrdinalIgnoreCase)) ||
                    value.Contains("..") || value.Contains(':') || value.Count(c=>c=='%')!=2 ||
                    !value.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
            }
            else if (value.IndexOfAny(['\\','/',':','%'])>=0) throw new InvalidDataException();
            result.Add(new(field.Name,value));
        }
        if (result.Distinct().Count()!=result.Count) throw new InvalidDataException();
        return result.ToImmutable();
    }

    public static string Filter(string original, IReadOnlyCollection<StartPin> remove)
    {
        var all = Parse(original);
        if (remove.Count==0 || remove.Distinct().Count()!=remove.Count || remove.Any(p=>!all.Contains(p)))
            throw new InvalidDataException();
        return Encode(all.Where(p=>!remove.Contains(p)));
    }

    public static string Encode(IEnumerable<StartPin> pins)
    {
        var json=JsonSerializer.Serialize(new { applyOnce=true,
            pinnedList=pins.Select(p=>new Dictionary<string,string>{{p.Kind,p.Value}}) });
        Parse(json);
        return json;
    }
}
