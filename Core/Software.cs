using System.Collections.Immutable;
using System.Text.Json;

namespace DaDebloater11;

public sealed record Software(string Name, string Id, string Category, string DownloadHost)
{
    public string AutomationId => "Install" + Id;
}

public static class SoftwareCatalog
{
    public static ImmutableArray<Software> Items { get; } =
    [
        new("Discord","Discord.Discord","Chat","stable.dl2.discordapp.net"),
        new("Slack","SlackTechnologies.Slack","Chat","downloads.slack-edge.com"),
        new("PowerToys","Microsoft.PowerToys","Utilities","github.com"),
        new("WinSCP","WinSCP.WinSCP","Utilities","sourceforge.net"),
        new("Parsec","Parsec.Parsec","Streaming","builds.parsec.app"),
        new("Notion","Notion.Notion","Notes","desktop-release.notion-static.com"),
        new("Obsidian","Obsidian.Obsidian","Notes","github.com"),
        new("Visual Studio Code","Microsoft.VisualStudioCode","Development","vscode.download.prss.microsoft.com"),
        new("GitHub Desktop","GitHub.GitHubDesktop","Development","desktop.githubusercontent.com"),
        new("Python 3.13","Python.Python.3.13","Development","www.python.org"),
        new("Telegram Desktop","Telegram.TelegramDesktop","Chat","github.com"),
        new("VSCodium","VSCodium.VSCodium","Development","github.com"),
        new("Windows Terminal","Microsoft.WindowsTerminal","Development","github.com"),
        new("Sumatra PDF","SumatraPDF.SumatraPDF","Documents","www.sumatrapdfreader.org"),
        new("Brave","Brave.Brave","Browser","github.com"),
        new("Postman","Postman.Postman","Development","dl.pstmn.io"),
        new("Figma","Figma.Figma","Design","desktop.figma.com"),
        new("JetBrains Toolbox","JetBrains.Toolbox","Development","download.jetbrains.com"),
        new("Joplin","Joplin.Joplin","Notes","github.com"),
        new("Logseq","Logseq.Logseq","Notes","github.com"),
        new("Bitwarden","Bitwarden.Bitwarden","Passwords","github.com"),
        new("Zed","ZedIndustries.Zed","Development","github.com")
    ];

    public static string[] InstallArguments(Software item)
    {
        if (!Items.Contains(item)) throw new ArgumentException("Unknown catalog entry.");
        return ["install","--id",item.Id,"--exact","--source","winget","--scope","user","--no-upgrade"];
    }

    public static bool OfficialSource(string json)
    {
        if (json.Length is 0 or > 16384) return false;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth=6, AllowDuplicateProperties=false });
            var source = doc.RootElement;
            bool Matches(string property,string expected) => source.TryGetProperty(property,out var value) &&
                value.ValueKind == JsonValueKind.String && string.Equals(expected,value.GetString(),StringComparison.OrdinalIgnoreCase);
            return source.ValueKind == JsonValueKind.Object && Matches("Name","winget") &&
                Matches("Arg","https://cdn.winget.microsoft.com/cache") &&
                Matches("Type","Microsoft.PreIndexed.Package") &&
                Matches("Identifier","Microsoft.Winget.Source_8wekyb3d8bbwe") &&
                Matches("Data","Microsoft.Winget.Source_8wekyb3d8bbwe");
        }
        catch (JsonException) { return false; }
    }
}
