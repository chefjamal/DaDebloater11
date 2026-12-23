using Microsoft.Win32;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text.RegularExpressions;

namespace DaDebloater11;

// Reads any compiled tweak. Writes only per-user values in the app, and machine values only in the administrator process.
internal sealed partial class WindowsTweakHost(bool admin) : ITweakHost
{
    const string AdminJournal=@"SOFTWARE\DaDebloater11\AdminUndo";
    static RegistryKey Root(EditKind kind) => kind is EditKind.User or EditKind.Graphics or EditKind.Bit or EditKind.UserPolicy ? Registry.CurrentUser : kind==EditKind.SignIn ? Registry.Users : Registry.LocalMachine;
    static string Service(string name) => @"SYSTEM\CurrentControlSet\Services\"+name;
    static string At(EditKind kind,string path) => kind==EditKind.Service ? Service(path) : path;

    static object? ScheduledTask(string path)
    {
        dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true)!)!;
        service.Connect();
        int cut=path.LastIndexOf('\\');
        try { return service.GetFolder(path[..cut]).GetTask(path[(cut+1)..]); }
        catch(Exception ex) when(ex is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    static string Tool(string file,params string[] arguments)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,file)) { UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
            WorkingDirectory=Environment.SystemDirectory };
        foreach(var argument in arguments) info.ArgumentList.Add(argument);
        using var process=Process.Start(info) ?? throw new IOException();
        var output=process.StandardOutput.ReadToEndAsync();
        if(!process.WaitForExit(20000)) { process.Kill(); throw new IOException(file+" did not finish."); }
        if(process.ExitCode!=0) throw new IOException(file+" was refused.");
        return output.GetAwaiter().GetResult();
    }

    static string? Encode(RegistryKey? key,string name) => key?.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) is not { } value ? null :
        (key.GetValueKind(name),value) switch
        {
            (RegistryValueKind.DWord,int v)=>"d:"+v.ToString(CultureInfo.InvariantCulture),
            (RegistryValueKind.QWord,long v)=>"q:"+v.ToString(CultureInfo.InvariantCulture),
            (RegistryValueKind.String,string { Length:<=4096 } v)=>"s:"+v,
            (RegistryValueKind.ExpandString,string { Length:<=4096 } v)=>"e:"+v,
            (RegistryValueKind.Binary,byte[] { Length:<=4096 } v)=>"b:"+Convert.ToHexString(v),
            _=>throw new InvalidDataException("Windows holds an unexpected kind of value here.")
        };

    static Dictionary<string,string> Flags(string? encoded)
    {
        if(encoded==null) return [];
        if(!encoded.StartsWith("s:",StringComparison.Ordinal)) throw new InvalidDataException();
        return encoded[2..].Split(';',StringSplitOptions.RemoveEmptyEntries).Select(p=>p.Split('=',2)).ToDictionary(p=>p[0],p=>p.Length==2 ? p[1] : throw new InvalidDataException());
    }
    const string GraphicsValue="DirectXUserGlobalSettings";

    public IEnumerable<string> Expand(string path)
    {
        if(path[0]=='{') return [path+@"\"+ActivePlan().ToString("B")];
        var pattern=path+@"\*";
        using var key=(pattern==TweakCatalog.TrayIcons ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(path);
        return key==null ? [] : [..key.GetSubKeyNames().Where(n=>TweakEngine.Child(pattern,n)).Select(n=>path+@"\"+n)];
    }

    public bool Available(EditKind kind,string path,string name) => kind switch
    {
        EditKind.Service=>Read(kind,path,name)!=null,
        EditKind.Task=>ScheduledTask(path)!=null,
        EditKind.Bit or EditKind.Power or EditKind.KeyOff or EditKind.Tcp=>Read(kind,path,name)!=null,
        EditKind.Feature=>(!Virtualization.Needed(name) || Virtualization.Present) && Read(kind,path,name)!=null,
        EditKind.Nvidia=>NvidiaProfile.Present,
        EditKind.Amd=>Read(kind,path,name)!=null,
        EditKind.Hibernate=>CanHibernate(),
        _=>true
    };

    [DllImport("powrprof.dll",ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern byte GetPwrCapabilities([Out] byte[] capabilities);
    // Virtual machines and some PCs cannot hibernate, so turning it back on would fail there. Byte 6 is S4, byte 8 the hibernation file.
    static bool CanHibernate()
    {
        var found=new byte[256];
        return GetPwrCapabilities(found)!=0 && (found[6]!=0 || found[8]!=0);
    }

    public string? Read(EditKind kind,string path,string name)
    {
        switch(kind)
        {
            case EditKind.Task:
                dynamic? task=ScheduledTask(path);
                return task==null ? null : (bool)task.Enabled ? "s:On" : "s:Off";
            case EditKind.Hibernate:
                using(var power=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power"))
                    return (power?.GetValue("HibernateEnabled") ?? power?.GetValue("HibernateEnabledDefault")) is 1 ? "s:On" : "s:Off";
            case EditKind.Boot:
                if(!admin) throw new UnauthorizedAccessException();
                var match=Regex.Match(Tool("bcdedit.exe","/enum","{current}"),@"^"+Regex.Escape(name)+@"\s+([A-Za-z]{1,20})\s*$",RegexOptions.Multiline);
                return match.Success ? "s:"+match.Groups[1].Value : null;
            case EditKind.Bit: return ReadBit(path,name);
            case EditKind.Power: return ReadPower(path,name);
            case EditKind.KeyOff: return ReadKey(path,name);
            case EditKind.Folder: return ReadFolder(name);
            case EditKind.Tcp: return ReadTcp(path,name);
            case EditKind.Nvidia: return admin ? NvidiaProfile.Read(name) : throw new UnauthorizedAccessException();
            // A fault inside a graphics driver ends the process, so the app window never loads one.
            case EditKind.Amd: return admin ? RadeonDriver.Read(name) : throw new UnauthorizedAccessException();
            case EditKind.Feature: return admin ? ReadFeature(name) : throw new UnauthorizedAccessException();
            default:
                using(var key=Root(kind).OpenSubKey(At(kind,path)))
                {
                    if(kind!=EditKind.Graphics) return Encode(key,name);
                    return Flags(Encode(key,GraphicsValue)).TryGetValue(name,out var flag) ? "s:"+flag : null;
                }
        }
    }

    public string? FirstMissing(EditKind kind,string path)
    {
        if(kind is not (EditKind.User or EditKind.Graphics or EditKind.Machine or EditKind.UserPolicy or EditKind.SignIn)) return null;
        for(int cut=path.IndexOf('\\');;cut=path.IndexOf('\\',cut+1))
        {
            var part=cut<0 ? path : path[..cut];
            using var key=Root(kind).OpenSubKey(part);
            if(key==null) return part;
            if(cut<0) return null;
        }
    }

    bool verified;
    void Permit(EditKind kind)
    {
        if(admin==(kind<EditKind.Machine) || admin && !(verified=verified || AdminTweaks.Ready)) throw new SecurityException();
        if(kind==EditKind.UserPolicy && !SameUser) throw new InvalidOperationException("Sign in with an administrator account to change this one.");
    }

    public void Write(EditKind kind,string path,string name,string? value)
    {
        Permit(kind);
        switch(kind)
        {
            case EditKind.Task:
                dynamic task=ScheduledTask(path) ?? throw new IOException();
                task.Enabled=value=="s:On";
                return;
            case EditKind.Hibernate:
                Tool("powercfg.exe","/hibernate",value=="s:On" ? "on" : "off");
                return;
            case EditKind.Boot:
                if(value==null) Tool("bcdedit.exe","/deletevalue","{current}",name);
                else Tool("bcdedit.exe","/set","{current}",name,value[2..]);
                return;
            case EditKind.Bit: WriteBit(path,name,value); return;
            case EditKind.Power: WritePower(path,name,value); return;
            case EditKind.KeyOff: WriteKey(path,name,value); return;
            case EditKind.Folder: WriteFolder(name,value); return;
            case EditKind.Tcp: WriteTcp(path,name,value); return;
            case EditKind.Nvidia: NvidiaProfile.Write(name,value); return;
            case EditKind.Amd: RadeonDriver.Write(name,value); return;
            case EditKind.Feature: WriteFeature(name,value); return;
        }
        using var key=Root(kind).CreateSubKey(At(kind,path));
        if(kind==EditKind.Graphics)
        {
            var flags=Flags(Encode(key,GraphicsValue));
            if(value==null) flags.Remove(name); else flags[name]=value[2..];
            name=GraphicsValue;
            value=flags.Count==0 ? null : "s:"+string.Concat(flags.Select(f=>f.Key+"="+f.Value+";"));
        }
        if(value==null) key.DeleteValue(name,false);
        else
        {
            var text=value[2..];
            (object data,RegistryValueKind type)=value[0] switch
            {
                'd'=>((object)int.Parse(text,CultureInfo.InvariantCulture),RegistryValueKind.DWord),
                'q'=>(long.Parse(text,CultureInfo.InvariantCulture),RegistryValueKind.QWord),
                's'=>(text,RegistryValueKind.String),
                'e'=>(text,RegistryValueKind.ExpandString),
                'b'=>(Convert.FromHexString(text),RegistryValueKind.Binary),
                _=>throw new InvalidDataException()
            };
            key.SetValue(name,data,type);
        }
        key.Save();
    }

    public void Prune(EditKind kind,string path,string top)
    {
        Permit(kind);
        for(var part=path;part.Length>=top.Length;part=part[..part.LastIndexOf('\\')])
        {
            using(var key=Root(kind).OpenSubKey(part))
                if(key!=null && (key.ValueCount>0 || key.SubKeyCount>0)) return;
            // Windows can guard a key it let us create. An empty one changes nothing, so it must not block the Undo.
            try { Root(kind).DeleteSubKey(part,false); }
            catch(UnauthorizedAccessException) { return; }
            using(var parent=Root(kind).OpenSubKey(part[..part.LastIndexOf('\\')])) parent?.Save();
            if(part==top) return;
        }
    }

    public void SaveToDisk(IEnumerable<EditKind> kinds)
    {
        // Plain registry values are saved where they are written.
        var others=kinds.Where(k=>k is EditKind.Task or EditKind.Boot or EditKind.Hibernate or EditKind.Power or EditKind.KeyOff or EditKind.Folder or
            EditKind.Tcp or EditKind.Feature or EditKind.Nvidia or EditKind.Amd).ToArray();
        if(others.Length>0) RegistryDisk.SaveSystem(others.Contains(EditKind.Boot));
    }

    public byte[]? Receipt(string key)
    {
        if(!admin && !TweakCatalog.Items.Single(t=>t.Key==key).Admin) return PersonalSettings.TweakReceipt(key);
        using var journal=Registry.LocalMachine.OpenSubKey(AdminJournal);
        return journal?.GetValue(key) switch { null=>null, byte[] data=>data, _=>throw new InvalidDataException() };
    }

    public void SaveReceipt(string key,byte[]? data)
    {
        if(!admin) { PersonalSettings.SaveTweakReceipt(key,data); return; }
        Permit(EditKind.Machine);
        // HKLM\SOFTWARE gives standard users read access only, so they cannot alter a saved original.
        using(var journal=Registry.LocalMachine.CreateSubKey(AdminJournal))
        {
            if(data==null) journal.DeleteValue(key,false); else journal.SetValue(key,data,RegistryValueKind.Binary);
            journal.Save();
        }
        if(data==null ? Receipt(key)!=null : Receipt(key)?.SequenceEqual(data)!=true) throw new IOException("Recovery record verification failed.");
    }
}

public static partial class PersonalSettings
{
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern IntPtr Announce(IntPtr window,uint message,IntPtr unused,string area,uint flags,uint wait,out IntPtr result);

    internal static byte[]? TweakReceipt(string key) => ShellReceipt("Tweak."+key);
    internal static void SaveTweakReceipt(string key,byte[]? data) { if(data!=null || TweakReceipt(key)!=null) SaveShell("Tweak."+key,data); }

    public static bool TweakSaved(Tweak tweak) => new WindowsTweakHost(false).Receipt(tweak.Key)!=null;
    // Values other parts of the app already own. A tweak must never share one.
    internal static IEnumerable<(string Path,string Name)> OwnedValues => LocalStore.Owned
        .Concat(Enum.GetValues<PersonalFeature>().Where(f=>f!=PersonalFeature.StickyKeys).Select(Location))
        .Concat(Enum.GetValues<StartRule>().Select(r=>(StartRules.Describe(r).Key,StartRules.Describe(r).Name)));

    // Null when only an administrator can read the current value.
    public static TweakPlan? InspectTweak(Tweak tweak)
    {
        try
        {
            var plan=TweakEngine.Inspect(new WindowsTweakHost(false),tweak);
            SharedValues.Check(plan,id=>new LocalStore().Backup(id)!=null);
            return plan;
        }
        catch(UnauthorizedAccessException) when(tweak.Admin) { return null; }
    }

    public static int ApplyTweak(TweakPlan plan)
    {
        if(plan.Tweak.Admin) throw new SecurityException();
        int left=0;
        Locked(store=>
        {
            SharedValues.Check(plan,id=>store.Backup(id)!=null);
            var host=new WindowsTweakHost(false);
            left=TweakEngine.Commit(host,plan);
            LiveDesktop.Follow(host,plan.Rows);
            RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Tweak,plan.Tweak.Key,plan.Undo)]);
        });
        return left;
    }

    public static void RecordTweaks(IEnumerable<string> keys,bool undo) => Locked(_=>RecordChanges(keys.Select(k=>new LoggedChange(DateTimeOffset.UtcNow,ChangeArea.Tweak,k,undo))));
    public static void AnnounceSettings() => Announce(0xffff,0x001A,0,"TraySettings",2,100,out _);
}

public sealed record TweakResult(string Key,bool Done,int Left,string? Problem);

public static class AdminTweaks
{
    // The EXE and ZIP never change machine settings. InstalledAdmin=true is for the installer and works only from its protected folder.
    // LabAdmin=true is for the test VM package and the owner's own local build.
#if LAB_ADMIN
    public static bool Enabled=>true;
#elif INSTALLED_ADMIN
    public static bool Enabled=>ProtectedInstall.Ready;
#else
    public static bool Enabled=>false;
#endif
    internal static bool Ready
    {
        get
        {
            using var identity=WindowsIdentity.GetCurrent();
            return Enabled && PersonalSettings.IsPortable && new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) &&
                WindowsScanner.MachineSnapshot() is { } pc && MachineCatalog.Supported(pc,DateOnly.FromDateTime(DateTime.Today));
        }
    }

    // The installed app goes through a small native starter, which drops the account's environment variables. .NET would obey some of them.
    internal static async Task<int> Elevate(params string[] arguments)
    {
#if INSTALLED_ADMIN
        string program=Path.Combine(ProtectedInstall.Folder,ProtectedInstall.Starter);
#else
        string program=Environment.ProcessPath!;
#endif
        var start=new ProcessStartInfo(program) { UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory };
        foreach(var argument in arguments) start.ArgumentList.Add(argument);
        using var process=Process.Start(start) ?? throw new IOException();
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    // Started by the standard-user app. Windows shows its own administrator prompt, then the new process asks again.
    public static async Task<int> Launch(IReadOnlyCollection<string> keys,bool undo)
    {
        string[] arguments=[undo ? TweakEngine.UndoArgument : TweakEngine.ApplyArgument,string.Join(',',keys)];
        if(!Enabled || !PersonalSettings.IsPortable || !WindowsScanner.PersonalSession() || TweakEngine.ParseArguments(arguments)==null) throw new SecurityException();
        return await Elevate(arguments);
    }

    public static TweakPlan Inspect(Tweak tweak) => TweakEngine.Inspect(new WindowsTweakHost(true),tweak);

    // One failing tweak is rolled back by the engine and does not stop the others.
    public static ImmutableArray<TweakResult> Run(ImmutableArray<Tweak> items,bool undo)
    {
        if(!Ready || items.Any(t=>!t.Admin)) throw new SecurityException();
        using var mutex=new Mutex(false,@"Global\DaDebloater11.Admin.v1");
        try { if(!mutex.WaitOne(0)) throw new InvalidOperationException("Another change is in progress."); }
        catch(AbandonedMutexException) { }
        try
        {
            var results=ImmutableArray.CreateBuilder<TweakResult>();
            var host=new WindowsTweakHost(true);
            foreach(var tweak in items)
                try
                {
                    WindowsTweakHost.Settle(tweak);
                    var plan=TweakEngine.Inspect(host,tweak);
                    if(plan.Undo!=undo) throw new InvalidOperationException(undo ? "Nothing to undo." : "Already applied by this app.");
                    results.Add(new(tweak.Key,true,TweakEngine.Commit(host,plan),null));
                }
                catch(Exception ex) when(ex is UnauthorizedAccessException or SecurityException) { results.Add(new(tweak.Key,false,0,"Windows protects this setting and refused the change.")); }
                catch(Exception ex) when(ex is not OutOfMemoryException) { results.Add(new(tweak.Key,false,0,ex.Message)); }
            return results.ToImmutable();
        }
        finally { mutex.ReleaseMutex(); }
    }

    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode,Pack=1)]
    struct Point { public uint Event,Type; public long Sequence; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string Description; }
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct PointStatus { public uint Error; public long Sequence; }
    [DllImport("srclient.dll",ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern bool SRSetRestorePointW(ref Point info,out PointStatus status);

    // False when System Protection is off. The app's own Undo works either way.
    public static bool RestorePoint()
    {
        if(!Ready) throw new SecurityException();
        var info=new Point { Event=100,Type=12,Description="DaDebloater11 advanced tweaks" };
        if(!SRSetRestorePointW(ref info,out var status) || status.Error!=0) return false;
        info.Event=101;
        info.Sequence=status.Sequence;
        return SRSetRestorePointW(ref info,out status) && status.Error==0;
    }
}
