using DaDebloater11;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LabProbe;

// A separate limited-token guest task. No installer path, URL or option is accepted.
internal static class SoftwareProbe
{
    internal static int Run(string mode,string token)
    {
        if (Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS","SystemProductName",null)
            is not "Virtual Machine") return 201;
        string folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        string tag = Path.GetFileName(folder);
        if (!Regex.IsMatch(tag,@"\ADaDebloater11Lab-[a-f0-9]{32}\z") ||
            !string.Equals(Path.GetDirectoryName(folder),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                StringComparison.OrdinalIgnoreCase) ||
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\"+tag,"Digest",null) is not string { Length:64 }) return 202;
        if(mode is "Before30" or "After30" or "Final30" or "Crash30" or "Loop30" or "Recover30" or "Network30" or "Drivers34") return token==tag ? ReleaseProbe.Run(mode,tag) : 203;
        if (mode is "SetupPages" or "SetupAsk" or "AdminHelp" or "AdminSetup" or "SetupLeave" or "SetupAfter" or "AdminSetupEnd" or "SetupKill" or "SetupLoop" or "SetupRecover" or "AdminServe" or "SetupUpdate") return token==tag ? SetupProbe.Run(mode,tag) : 203;
        if (mode.StartsWith("Tweak",StringComparison.Ordinal) || mode.StartsWith("Admin",StringComparison.Ordinal)) return token==tag ? TweakProbe.Run(mode,tag) : 203;
        if (mode is "Catalog" or "Batch") return Query(token,tag,mode == "Batch");
        if (token != tag) return 203;
        bool code = mode == "Code";
        string setup = Path.Combine(folder,mode+".exe");
        using var stream = File.OpenRead(setup);
        if (Convert.ToHexString(SHA256.HashData(stream)) != (code ?
            "D83D74EA0A886445C3860B73C7D4CA2EE8C346E89540F0419B4E122F9BB8F4DA" :
            "3DF4528EC476A548120BE47B2162107E28AD15401F7D0B758252B640A5973C6C")) return 204;

        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),tag,mode);
        string binary = Path.Combine(path,code ? "Code.exe" : "Telegram.exe");
        string uninstall = Path.Combine(path,"unins000.exe");
        bool Registered()
        {
            using var root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
            if (root == null) return false;
            foreach (string key in root.GetSubKeyNames())
            {
                using var item = root.OpenSubKey(key);
                if (item?.GetValue("DisplayName") is string name &&
                    name.StartsWith(code ? "Microsoft Visual Studio Code" : "Telegram Desktop", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        if (Path.Exists(path) || Registered()) return 205;
        string[] quiet = ["/VERYSILENT","/NORESTART","/SP-","/NOCLOSEAPPLICATIONS","/NORESTARTAPPLICATIONS"];
        var result = Execute(setup,[..quiet,"/DIR="+path,"/NOICONS",code ? "/MERGETASKS=!runcode,!addtopath,!desktopicon" : "/MERGETASKS=!desktopicon"],150);
        if (result.Exit != 0) return 206;
        if (!File.Exists(binary) || !File.Exists(uninstall) || !Registered()) return 207;
        if (new[] {path,binary,uninstall}.Any(p=>File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint))) return 208;
        if (Execute(uninstall,quiet,120).Exit != 0) return 209;
        return SpinWait.SpinUntil(()=>!Registered() && !File.Exists(binary) && !File.Exists(uninstall),30000) ? 7209 : 210;
    }

    static int Query(string package,string tag,bool batch)
    {
        if (!Regex.IsMatch(package,@"\AMicrosoft\.DesktopAppInstaller_\d+\.\d+\.\d+\.\d+_(x64|arm64|x86)__8wekyb3d8bbwe\z")) return 221;
        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps",package,"winget.exe");
        var source = Execute(file,["source","export","--name","winget"],30,true);
        if (source.Exit != 0 || !SoftwareCatalog.OfficialSource(source.Output.Trim())) return 222;
        using var results = Registry.CurrentUser.CreateSubKey(@"Software\"+tag);
        if (batch) return BatchProbe.Run();
        // Bound concurrent read-only lookups. Keep the two installs strictly serial.
        Parallel.ForEach(SoftwareCatalog.Items,new ParallelOptions { MaxDegreeOfParallelism=3 },app =>
        {
            string[] arguments = ["show","--id",app.Id,"--exact","--source","winget","--disable-interactivity"];
            int exit = Lookup(file,arguments);
            if (exit != 0) exit = Lookup(file,arguments);
            lock (results) results.SetValue(app.Id,exit,RegistryValueKind.DWord);
        });
        return 7309;
    }

    // One lookup that cannot start or stop cleanly must not discard the others. Its error code still fails the run, by ID.
    static int Lookup(string file,string[] arguments)
    {
        try { return Execute(file,arguments,60).Exit; }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or AggregateException)
        { return ex.HResult; }
    }

    internal static (int Exit,string Output) Execute(string file,string[] arguments,int seconds,bool capture=false)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute=false, CreateNoWindow=true,
            WorkingDirectory=Path.GetDirectoryName(file)!,RedirectStandardOutput=true };
        foreach (string arg in arguments) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException();
        using var output = new MemoryStream();
        var copy = process.StandardOutput.BaseStream.CopyToAsync(capture ? output : Stream.Null);
        if (!process.WaitForExit(seconds*1000)) { process.Kill(true); return (-1,""); }
        if (capture && (!copy.Wait(5000) || output.Length > 16384)) return (-1,"");
        return (process.ExitCode,capture ? System.Text.Encoding.UTF8.GetString(output.ToArray()) : "");
    }
}
