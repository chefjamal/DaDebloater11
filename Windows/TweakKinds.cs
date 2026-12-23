using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;

namespace DaDebloater11;

// The kinds of Windows setting that are not a plain registry value.
internal sealed partial class WindowsTweakHost
{
    static int Number(string? value) => value?.StartsWith("d:",StringComparison.Ordinal)==true ? int.Parse(value.AsSpan(2),CultureInfo.InvariantCulture) : throw new InvalidDataException();
    static string Text(uint value) => "d:"+unchecked((int)value).ToString(CultureInfo.InvariantCulture);

    // One bit of a binary value. Name is value:byte:mask.
    static (string Name,int Index,byte Mask) Bit(string name) { var p=name.Split(':'); return (p[0],int.Parse(p[1],CultureInfo.InvariantCulture),byte.Parse(p[2],CultureInfo.InvariantCulture)); }
    static string? ReadBit(string path,string name)
    {
        var (value,index,mask)=Bit(name);
        using var key=Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(value) is byte[] data && data.Length>index && data.Length<=256 ? (data[index]&mask)!=0 ? "s:On" : "s:Off" : null;
    }
    static void WriteBit(string path,string name,string? target)
    {
        var (value,index,mask)=Bit(name);
        using var key=Registry.CurrentUser.OpenSubKey(path,true);
        if(key?.GetValue(value) is not byte[] data || data.Length<=index || data.Length>256) throw new InvalidDataException();
        data[index]=(byte)(target=="s:On" ? data[index]|mask : data[index]&~mask);
        key.SetValue(value,data,RegistryValueKind.Binary);
        key.Save();
        if(path.EndsWith(@"\StuckRects3",StringComparison.Ordinal)) HideTaskbar(target=="s:On");
    }
    // Explorer saves its own copy over the value when it closes, so the running taskbar has to switch too.
    static void HideTaskbar(bool on)
    {
        var bar=new AppBar { Size=(uint)Marshal.SizeOf<AppBar>(),Window=FindWindow("Shell_TrayWnd",null) };
        if(bar.Window==0) return; // No Explorer running, so nothing overwrites the saved value.
        nint state=(nint)SHAppBarMessage(4,ref bar); // ABM_GETSTATE
        bar.State=on ? state|1 : state&~1; // ABS_AUTOHIDE
        SHAppBarMessage(10,ref bar); // ABM_SETSTATE
    }
    [StructLayout(LayoutKind.Sequential)] struct AppBar { public uint Size; public nint Window; public uint Callback,Edge; public int Left,Top,Right,Bottom; public nint State; }
    [DllImport("shell32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern nuint SHAppBarMessage(uint message,ref AppBar data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="FindWindowW"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern nint FindWindow(string type,string? title);

    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(nint root,out nint scheme);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(nint root,in Guid scheme);
    [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(nint root,in Guid scheme,in Guid group,in Guid setting,out uint value);
    [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(nint root,in Guid scheme,in Guid group,in Guid setting,out uint value);
    [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(nint root,in Guid scheme,in Guid group,in Guid setting,uint value);
    [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(nint root,in Guid scheme,in Guid group,in Guid setting,uint value);
    [DllImport("kernel32.dll")] static extern nint LocalFree(nint memory);
    static Guid ActivePlan()
    {
        if(PowerGetActiveScheme(0,out var pointer)!=0 || pointer==0) throw new IOException("The power plan could not be read.");
        try { return Marshal.PtrToStructure<Guid>(pointer); } finally { LocalFree(pointer); }
    }
    // The path keeps the plan that was active, so Undo restores that plan even after switching.
    static (Guid Group,Guid Setting,Guid Plan) Power(string path) { var p=path.Split('\\'); return (Guid.ParseExact(p[0],"B"),Guid.ParseExact(p[1],"B"),Guid.ParseExact(p[2],"B")); }
    static string? ReadPower(string path,string name)
    {
        var (group,setting,plan)=Power(path);
        return (name=="AC" ? PowerReadACValueIndex(0,plan,group,setting,out var value) : PowerReadDCValueIndex(0,plan,group,setting,out value))==0 ? Text(value) : null;
    }
    static void WritePower(string path,string name,string? value)
    {
        var (group,setting,plan)=Power(path);
        uint index=unchecked((uint)Number(value));
        if((name=="AC" ? PowerWriteACValueIndex(0,plan,group,setting,index) : PowerWriteDCValueIndex(0,plan,group,setting,index))!=0) throw new IOException("Windows refused this power setting.");
        if(plan==ActivePlan() && PowerSetActiveScheme(0,plan)!=0) throw new IOException("The power plan could not be refreshed.");
    }

    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int RegRenameKey(SafeRegistryHandle key,string name,string target);
    static string? ReadKey(string path,string name)
    {
        using var key=Registry.LocalMachine.OpenSubKey(path);
        if(key==null) return null;
        using var on=key.OpenSubKey(name);
        using var off=key.OpenSubKey("-"+name);
        return on!=null ? "s:On" : off!=null ? "s:Off" : null;
    }
    // Renamed, never deleted, so Undo gets back exactly what was there.
    static void WriteKey(string path,string name,string? value)
    {
        using var key=Registry.LocalMachine.OpenSubKey(path,true) ?? throw new IOException();
        int error=value=="s:Off" ? RegRenameKey(key.Handle,name,"-"+name) : RegRenameKey(key.Handle,"-"+name,name);
        if(error!=0) throw new Win32Exception(error);
    }

    static string Blocked(string name) => name switch
    {
        "Razer"=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Installer\Razer"),
        "Logitech"=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"LogiDownloadAssistant"),
        _=>throw new ArgumentOutOfRangeException(nameof(name))
    };
    static readonly SecurityIdentifier Everyone=new(WellKnownSidType.WorldSid,null);
    static FileSystemAccessRule Deny=>new(Everyone,FileSystemRights.Write,AccessControlType.Deny);
    static string? ReadFolder(string name)
    {
        var folder=new DirectoryInfo(Blocked(name));
        if(!folder.Exists) return null;
        return folder.GetAccessControl(AccessControlSections.Access).GetAccessRules(true,false,typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
            .Any(r=>r.AccessControlType==AccessControlType.Deny && r.IdentityReference.Equals(Everyone) && (r.FileSystemRights&FileSystemRights.Write)==FileSystemRights.Write) ? "s:Blocked" : "s:Open";
    }
    static void WriteFolder(string name,string? value)
    {
        var folder=new DirectoryInfo(Blocked(name));
        if(folder.Exists && folder.LinkTarget!=null) throw new IOException("The folder is a link.");
        folder.Create();
        var access=folder.GetAccessControl(AccessControlSections.Access);
        if(value=="s:Blocked") access.AddAccessRule(Deny); else access.RemoveAccessRuleSpecific(Deny);
        folder.SetAccessControl(access);
        if(value==null) folder.Delete();
    }

    static dynamic? TcpTemplate(string template)
    {
        dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
        dynamic service=locator.ConnectServer(".",@"root\StandardCimv2");
        foreach(dynamic row in service.ExecQuery("SELECT * FROM MSFT_NetTCPSetting"))
            if((string?)row.Properties_.Item("SettingName").Value==template) return row;
        return null;
    }
    static string? ReadTcp(string template,string name) => TcpTemplate(template)?.Properties_.Item(name).Value is { } value and not DBNull ?
        "d:"+Convert.ToInt32(value,CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) : null;
    static void WriteTcp(string template,string name,string? value)
    {
        if(name=="CongestionProvider")
        {
            // Windows accepts this one only through netsh. The result is read back like every other value.
            var provider=value switch { "d:0"=>"none", "d:2"=>"ctcp", "d:3"=>"dctcp", "d:5"=>"cubic", "d:6"=>"bbr2", _=>throw new InvalidDataException() };
            if(Run("netsh.exe",30,"int","tcp","set","supplemental","template="+template.ToLowerInvariant(),"congestionprovider="+provider).Exit!=0) throw new IOException("Windows refused this network setting.");
            return;
        }
        dynamic row=TcpTemplate(template) ?? throw new IOException();
        row.Properties_.Item(name).Value=Number(value);
        row.Put_();
    }

    // DISM reports English text with /English on every Windows language.
    static string? ReadFeature(string name)
    {
        var (exit,text)=Run("dism.exe",120,"/English","/Online","/Get-FeatureInfo","/FeatureName:"+name);
        var match=Regex.Match(text,@"^State : (Enable|Disable)",RegexOptions.Multiline);
        return exit==0 && match.Success ? match.Groups[1].Value=="Enable" ? "s:On" : "s:Off" : null;
    }
    static void WriteFeature(string name,string? value)
    {
        string[] arguments=value=="s:On" ? ["/English","/Online","/Enable-Feature","/All","/NoRestart","/FeatureName:"+name] : ["/English","/Online","/Disable-Feature","/NoRestart","/FeatureName:"+name];
        if(Run("dism.exe",1200,arguments).Exit is not (0 or 3010)) throw new IOException("Windows could not change this feature.");
    }
    // DISM keeps working when only this app is ended. Until it is done Windows still reports the old state, and Undo would
    // forget the original while the feature is on its way out. Waiting too long keeps the record, so Undo can be tried again.
    internal static void Settle(Tweak tweak)
    {
        if(tweak.Edits.Any(e=>e.Kind==EditKind.Feature) && !Settled(Servicing,()=>Thread.Sleep(1000),600))
            throw new IOException("Windows is still finishing an earlier change. Try again in a few minutes.");
    }
    internal static bool Settled(Func<bool> busy,Action pause,int tries)
    {
        for(;busy();pause()) if(tries--<=0) return false;
        return true;
    }
    internal static bool Servicing()
    {
        Process[] found=[..Process.GetProcessesByName("dism"),..Process.GetProcessesByName("dismhost")];
        foreach(var process in found) process.Dispose();
        return found.Length>0;
    }
    internal static (int Exit,string Output) Run(string file,int seconds,params string[] arguments)
    {
        var info=new ProcessStartInfo(Path.IsPathFullyQualified(file) ? file : Path.Combine(Environment.SystemDirectory,file)) { UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory };
        foreach(var argument in arguments) info.ArgumentList.Add(argument);
        using var process=Process.Start(info) ?? throw new IOException();
        var output=process.StandardOutput.ReadToEndAsync();
        if(!process.WaitForExit(seconds*1000)) { process.Kill(true); throw new IOException(Path.GetFileName(file)+" did not finish."); }
        return (process.ExitCode,output.Wait(5000) ? output.Result : "");
    }

    [DllImport("wtsapi32.dll",EntryPoint="WTSQuerySessionInformationW",CharSet=CharSet.Unicode)]
    static extern bool SessionInfo(nint server,int session,int kind,out nint buffer,out int bytes);
    [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(nint memory);
    // An administrator prompt can run as another person. Their account must not get this person's settings.
    internal static bool SameUser
    {
        get
        {
            if(!SessionInfo(0,-1,5,out var name,out _)) return false;
            try { return string.Equals(Marshal.PtrToStringUni(name),Environment.UserName,StringComparison.OrdinalIgnoreCase); } finally { WTSFreeMemory(name); }
        }
    }
}

// The global NVIDIA profile, through the driver's own public interface. Absent without an NVIDIA driver.
internal static class NvidiaProfile
{
    const int Size=12320;
    const uint Version=Size|1<<16;
    [DllImport("nvapi64.dll",EntryPoint="nvapi_QueryInterface",CallingConvention=CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern nint Find(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Plain();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Open(out nint session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Session(nint session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Base(nint session,out nint profile);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Get(nint session,nint profile,uint id,nint setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Set(nint session,nint profile,nint setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Reset(nint session,nint profile,uint id);
    static T Call<T>(uint id) where T:Delegate => Find(id) is var pointer and not 0 ? Marshal.GetDelegateForFunctionPointer<T>(pointer) : throw new NotSupportedException("This NVIDIA driver is not supported.");
    static void Check(int status) { if(status!=0) throw new IOException($"The NVIDIA driver refused ({status})."); }

    internal static bool Present => GraphicsCards.Has("10DE") && File.Exists(Path.Combine(Environment.SystemDirectory,"nvapi64.dll"));

    static T Use<T>(Func<nint,nint,T> work)
    {
        Check(Call<Plain>(0x0150E828)());
        Check(Call<Open>(0x0694D52E)(out var session));
        try
        {
            Check(Call<Session>(0x375DBD6B)(session));
            Check(Call<Base>(0xDA8466A0)(session,out var profile));
            return work(session,profile);
        }
        finally { Call<Session>(0xDAD9CFF8)(session); }
    }
    static uint Id(string name) => uint.Parse(name,CultureInfo.InvariantCulture);

    // Null when the profile holds nothing for this setting.
    internal static string? Read(string name) => Use((session,profile)=>
    {
        var setting=Marshal.AllocHGlobal(Size);
        try
        {
            Marshal.Copy(new byte[Size],0,setting,Size);
            Marshal.WriteInt32(setting,unchecked((int)Version));
            int status=Call<Get>(0x73BF8338)(session,profile,Id(name),setting);
            if(status==-160) return null; // Setting not found.
            Check(status);
            // Version 4, name 4096, id, type, location, two flags, predefined 4100, then the current value.
            return "d:"+Marshal.ReadInt32(setting,8220).ToString(CultureInfo.InvariantCulture);
        }
        finally { Marshal.FreeHGlobal(setting); }
    });

    internal static void Write(string name,string? value) => Use((session,profile)=>
    {
        if(value==null) Check(Call<Reset>(0x53F0381E)(session,profile,Id(name)));
        else
        {
            var setting=Marshal.AllocHGlobal(Size);
            try
            {
                Marshal.Copy(new byte[Size],0,setting,Size);
                Marshal.WriteInt32(setting,unchecked((int)Version));
                Marshal.WriteInt32(setting,4100,unchecked((int)Id(name)));
                Marshal.WriteInt32(setting,8220,int.Parse(value.AsSpan(2),CultureInfo.InvariantCulture));
                Check(Call<Set>(0x577DD202)(session,profile,setting));
            }
            finally { Marshal.FreeHGlobal(setting); }
        }
        Check(Call<Session>(0xFCBC7E14)(session));
        return 0;
    });
}
