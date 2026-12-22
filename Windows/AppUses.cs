using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using Windows.Management.Deployment;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    const int MostApps=200;
    // The list Windows shows in Settings under Privacy & security. Read only, shown on the page and never saved or sent.
    static ImmutableArray<AppUse> AppUses(string capability,Dictionary<string,string?> names,CancellationToken stop)
    {
        var found=new List<AppUse>();
        void Read(RegistryKey list,bool desktop)
        {
            foreach(var id in list.GetSubKeyNames().Where(n=>desktop || n!="NonPackaged").Take(MostApps))
            {
                stop.ThrowIfCancellationRequested();
                using var app=list.OpenSubKey(id);
                if(app==null) continue;
                if(!names.TryGetValue(id,out var name)) names[id]=name=Try(()=>desktop ? DesktopName(id.Replace('#','\\')) : StoreName(id));
                if(name==null) continue;
                static DateTime? Time(object? value)=>value is long ticks and >0 && ticks<=DateTime.UtcNow.AddDays(1).ToFileTimeUtc() ? DateTime.FromFileTimeUtc(ticks) : null;
                var start=Time(app.GetValue("LastUsedTimeStart"));
                var end=Time(app.GetValue("LastUsedTimeStop"));
                found.Add(new(name,(app.GetValue("Value") as string) switch { "Allow"=>true,"Deny"=>false,_=>(bool?)null },end ?? start,start!=null && end==null));
            }
        }
        Try<bool?>(()=>
        {
            using var key=Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\"+capability);
            if(key==null) return false;
            Read(key,false);
            using var programs=key.OpenSubKey("NonPackaged");
            if(programs!=null) Read(programs,true);
            return true;
        });
        return AppUse.Merge(found);
    }

    // An app that was removed keeps its entry in Windows. It is no longer interesting here.
    static string? StoreName(string family) =>
        new PackageManager().FindPackagesForUser("",family).FirstOrDefault() is { } package ? AppInventory.Clean(package.DisplayName,family.Split('_')[0]) : null;
    static string DesktopName(string path)
    {
        var file=AppInventory.Clean(Path.GetFileNameWithoutExtension(path));
        // Only files on a local drive letter are opened, never a network path from the registry.
        if(path.Length<4 || path[1]!=':' || !File.Exists(path) || new DriveInfo(path[..2]).DriveType!=DriveType.Fixed) return file;
        return AppInventory.Clean(FileVersionInfo.GetVersionInfo(path).FileDescription,file);
    }
}
