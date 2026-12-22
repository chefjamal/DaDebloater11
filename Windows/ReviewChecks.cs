using Microsoft.Win32;
using System.IO;

namespace DaDebloater11;

public static partial class PersonalSettings
{
    public static string Current(Preference id)
    {
        try { return IsPortable ? new LocalStore().Read(id).ToString() : "Unavailable"; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { return "Unavailable"; }
    }

    public static IEnumerable<string> CheckChanges()
    {
        if(!IsPortable) { yield return "Use the portable build to inspect saved changes."; yield break; }
        var store=new LocalStore();
        string Describe(Preference id,Choice original,Choice target)
        {
            string label=GameProfiles.Label(id);
            try
            {
                var current=store.Read(id);
                return $"{CleanupHints.Drift(original,target,current)} · {label} · {original} → {target} · now {current}";
            }
            catch(Exception ex) when(ex is not OutOfMemoryException) { return label+" · unavailable"; }
        }
        if(store.LoadProfile() is {} profile)
        {
            var keys=PresetSelection.Resolve(profile.Profile,profile.Selection);
            if(keys.Length!=profile.Originals.Length) throw new InvalidDataException();
            for(int i=0;i<keys.Length;i++)
                if(profile.Originals[i]!=GameProfiles.Target(keys[i]))
                    yield return Describe(keys[i],profile.Originals[i],GameProfiles.Target(keys[i]));
        }
        foreach(var id in Preferences.Options.Select(x=>x.Id).Append(Preference.GameMode).Distinct())
            if(store.Backup(id) is {} saved)
                yield return Describe(id,saved.Original,saved.Applied);
        foreach(var startup in StartupList().Where(x=>x.Undo))
            yield return "Startup · "+startup.Item.Name+" · "+startup.State;
    }

    public static IEnumerable<string> MachineReview()
    {
        foreach(var option in MachineCatalog.Options)
        {
            string status;
            try
            {
                using var key=Registry.LocalMachine.OpenSubKey(option.Path);
                status=key?.GetValue(option.Value,null,RegistryValueOptions.DoNotExpandEnvironmentNames) switch
                {
                    null=>"No explicit value found",
                    int v when v==option.Target=>"Configured",
                    0 or 1=>"Opposite value",
                    _=>"Other configuration"
                };
            }
            catch(Exception ex) when(ex is not OutOfMemoryException) { status="Unavailable"; }
            yield return option.Title+" · "+status;
        }
    }

    public static string[] LogonTasks()
    {
        var lines=new List<string>();
        try
        {
            dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true)!)!;
            scheduler.Connect();
            var folders=new Queue<dynamic>();
            folders.Enqueue(scheduler.GetFolder(@"\"));
            int remaining=500,folderCount=1;
            while(folders.TryDequeue(out var folder))
            {
                foreach(dynamic task in folder.GetTasks(0))
                {
                    if(--remaining<0 || lines.Count>=60) { lines.Add("Task review limit reached."); return lines.ToArray(); }
                    string name=task.Name;
                    if(name.Length is 0 or >120 || name.Any(char.IsControl) || !(bool)task.Enabled) continue;
                    foreach(dynamic trigger in task.Definition.Triggers)
                    {
                        if((int)trigger.Type==9 && (bool)trigger.Enabled)
                        { lines.Add("Logon task · "+name); break; }
                    }
                }
                foreach(dynamic child in folder.GetFolders(0))
                {
                    if(string.Equals((string)child.Path,@"\Microsoft",StringComparison.OrdinalIgnoreCase)) continue;
                    if(++folderCount>64) { lines.Add("Task folder limit reached."); return lines.ToArray(); }
                    folders.Enqueue(child);
                }
            }
            if(lines.Count==0) lines.Add("No visible enabled logon tasks found outside the Microsoft folder.");
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { lines.Add("Task review unavailable or incomplete."); }
        return lines.ToArray();
    }

    public static IEnumerable<string> AppDataHints()
    {
        var root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if(!Path.IsPathFullyQualified(root) || root.StartsWith(@"\\",StringComparison.Ordinal) ||
            new DriveInfo(Path.GetPathRoot(root)!).DriveType!=DriveType.Fixed) yield break;
        var packages=Path.Combine(root,"Packages");
        if(!Directory.Exists(packages) || File.GetAttributes(packages).HasFlag(FileAttributes.ReparsePoint)) yield break;
        var registered=new global::Windows.Management.Deployment.PackageManager().FindPackagesForUser("")
            .Select(p=>p.Id.FamilyName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var app in ProfileApps.Catalog)
            if(!registered.Contains(app.Family) && Directory.Exists(Path.Combine(packages,app.Family)))
                yield return "Data folder without current registration · "+app.Name;
    }
}
