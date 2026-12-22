using System.Text.Json;

namespace DaDebloater11;

public enum AppBundle { Essentials, Gaming, Productivity, Development, Creative }

public static class AppLists
{
    // Only IDs travel between computers. Scope, command, package source and consent never travel.
    public static Software[] Bundle(AppBundle id) => Resolve(id switch
    {
        AppBundle.Essentials => ["7zip.7zip","VideoLAN.VLC","Mozilla.Firefox.MSIX","SumatraPDF.SumatraPDF","Bitwarden.Bitwarden"],
        AppBundle.Gaming => ["Valve.Steam","Discord.Discord","EpicGames.EpicGamesLauncher","OBSProject.OBSStudio","GOG.Galaxy"],
        AppBundle.Productivity => ["TheDocumentFoundation.LibreOffice","Mozilla.Thunderbird","SumatraPDF.SumatraPDF","ShareX.ShareX","Bitwarden.Bitwarden"],
        AppBundle.Development => ["Git.Git","GitHub.GitHubDesktop","Microsoft.VisualStudioCode","Python.Python.3.13","Notepad++.Notepad++"],
        AppBundle.Creative => ["BlenderFoundation.Blender","KDE.Krita","Inkscape.Inkscape","OBSProject.OBSStudio","HandBrake.HandBrake"],
        _=>throw new InvalidDataException()
    });

    static Software[] Resolve(IEnumerable<string?> ids)
    {
        var index=SoftwareCatalog.Items.ToDictionary(a=>a.Id,StringComparer.Ordinal);
        return new InstallBatch(ids.Select(id=>id!=null && index.TryGetValue(id,out var app)
            ? app : throw new InvalidDataException())).Items.ToArray();
    }

    public static byte[] Export(IEnumerable<Software> chosen) =>
        JsonSerializer.SerializeToUtf8Bytes(new { version=1,apps=new InstallBatch(chosen).Items.Select(a=>a.Id) });
    public static Software[] Import(byte[] data)
    {
        if(data.Length is 0 or >65536) throw new InvalidDataException();
        using var doc=JsonDocument.Parse(data,new JsonDocumentOptions { MaxDepth=3,AllowDuplicateProperties=false });
        var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object || root.EnumerateObject().Count()!=2 ||
            !root.TryGetProperty("version",out var version) || version.GetInt32()!=1 ||
            !root.TryGetProperty("apps",out var apps) || apps.ValueKind!=JsonValueKind.Array)
            throw new InvalidDataException();
        return Resolve(apps.EnumerateArray().Select(i=>i.GetString()));
    }

    public static Software[] Retry(IEnumerable<InstallResult> results) =>
        results.Where(r=>r.State!=QueueItemState.Completed).Select(r=>r.App).ToArray();
}
