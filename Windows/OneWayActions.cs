using Microsoft.Win32;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using Windows.Management.Deployment;

namespace DaDebloater11;

// Runs compiled one-way actions only. No path, package or command comes from the interface.
public static class OneWayActions
{
    [DllImport("shell32.dll",EntryPoint="SHEmptyRecycleBinW",CharSet=CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int EmptyBin(nint window,string? root,uint flags);

    static string Folder(Environment.SpecialFolder folder,string child="") => Path.Combine(Environment.GetFolderPath(folder),child);
    static string WindowsFolder(string child) => Folder(Environment.SpecialFolder.Windows,child);
    static string Local(string child) => Folder(Environment.SpecialFolder.LocalApplicationData,child);

    // Deletes what is inside a folder, never the folder, never through a link, and skips anything in use.
    internal static int Sweep(string folder,string pattern="*")
    {
        var root=new DirectoryInfo(folder);
        if(!root.Exists || root.LinkTarget!=null) return 0;
        int removed=0;
        FileSystemInfo[] items;
        try { items=root.GetFileSystemInfos(pattern); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { return 0; }
        foreach(var item in items)
            try
            {
                bool link=item.Attributes.HasFlag(FileAttributes.ReparsePoint);
                if(item is DirectoryInfo inner) { if(link) continue; removed+=Sweep(inner.FullName); inner.Delete(false); }
                else { if(item.Attributes.HasFlag(FileAttributes.ReadOnly)) item.Attributes=FileAttributes.Normal; item.Delete(); }
                removed++;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
        return removed;
    }

    static string Tool(string file,int minutes,params string[] arguments)
    {
        var (exit,output)=WindowsTweakHost.Run(file,minutes*60,arguments);
        if(exit==unchecked((int)0x800F0806)) throw new IOException("Windows still has to finish earlier changes. Restart the PC and try again.");
        return exit is 0 or 3010 ? output : throw new IOException($"{Path.GetFileName(file)} stopped with {exit}.");
    }

    static string ClearPins()
    {
        var file=Local(@"Packages\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\LocalState\start2.bin");
        if(!File.Exists(file)) return "There were no saved pins.";
        var copy=file+".DaDebloater11-"+DateTime.Now.ToString("yyyyMMddHHmmss",System.Globalization.CultureInfo.InvariantCulture);
        File.Move(file,copy);
        return "Pins cleared. A copy was kept.";
    }

    static string ClearTaskbar()
    {
        using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband",true);
        if(key?.GetValue("Favorites") is not byte[]) return "There were no saved pins.";
        key.SetValue("Favorites",Array.Empty<byte>(),RegistryValueKind.Binary);
        key.DeleteValue("FavoritesResolve",false);
        return "Taskbar pins cleared. Sign out to see it.";
    }

    static string TerminalDefault()
    {
        const string seven="{574e775e-4f2a-5b96-ac1e-a2962a402336}"; // Terminal gives PowerShell 7 this fixed identifier.
        if(!File.Exists(Folder(Environment.SpecialFolder.ProgramFiles,@"PowerShell\7\pwsh.exe"))) throw new IOException("Install PowerShell 7 first.");
        var file=Local(@"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json");
        if(!File.Exists(file)) throw new IOException("Open Windows Terminal once first.");
        var text=File.ReadAllText(file);
        var changed=new System.Text.RegularExpressions.Regex("(\"defaultProfile\"\\s*:\\s*\")[^\"]*(\")").Replace(text,"${1}"+seven+"${2}",1);
        if(changed==text) return text.Contains(seven,StringComparison.OrdinalIgnoreCase) ? "Terminal already uses PowerShell 7." : throw new IOException("The Terminal settings could not be read.");
        File.Copy(file,file+".DaDebloater11-"+DateTime.Now.ToString("yyyyMMddHHmmss",System.Globalization.CultureInfo.InvariantCulture));
        File.WriteAllText(file,changed);
        return "Terminal now opens with PowerShell 7.";
    }

    static string TurnOnRestore()
    {
        dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
        dynamic restore=locator.ConnectServer(".",@"root\default").Get("SystemRestore");
        var drive=Path.GetPathRoot(Environment.SystemDirectory)!;
        if(Convert.ToInt32(restore.Enable(drive),System.Globalization.CultureInfo.InvariantCulture)!=0) throw new IOException("Windows refused.");
        return "System Restore is on.";
    }

    static string ForgetViews()
    {
        const string shell=@"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell";
        using var key=Registry.CurrentUser.OpenSubKey(shell,true);
        if(key==null) return "There were no saved views.";
        key.DeleteSubKeyTree("BagMRU",false);
        using(var bags=key.OpenSubKey("Bags",true))
            // AllFolders belongs to a tweak with its own Undo.
            foreach(var name in bags?.GetSubKeyNames().Where(n=>n!="AllFolders") ?? []) bags!.DeleteSubKeyTree(name,false);
        return "Folder views cleared.";
    }

    static string RemovePackages(OneWayAction action,bool system)
    {
        var manager=new PackageManager();
        var found=manager.FindPackages().Where(p=>!p.IsFramework && !p.IsResourcePackage && OneWay.Takes(action,p.Id.Name)).ToArray();
        if(found.Length==0) return "None of these are installed.";
        var failed=new List<string>();
        foreach(var package in found.DistinctBy(p=>p.Id.FullName))
            try
            {
                if(system && package.SignatureKind==global::Windows.ApplicationModel.PackageSignatureKind.System)
                    foreach(var sid in new[]{WindowsIdentity.GetCurrent().User!.Value,"S-1-5-18"})
                        Registry.LocalMachine.CreateSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\Appx\AppxAllUserStore\EndOfLife\{sid}\{package.Id.FullName}").Dispose();
                Wait(manager.RemovePackageAsync(package.Id.FullName,RemovalOptions.RemoveForAllUsers));
                try { Wait(manager.DeprovisionPackageForAllUsersAsync(package.Id.FamilyName)); } catch(IOException) { } // Not provisioned.
            }
            catch(Exception ex) when(ex is not OutOfMemoryException) { failed.Add(package.Id.Name); }
        if(failed.Count==found.Length) throw new IOException("Windows refused to remove "+string.Join(", ",failed.Distinct())+".");
        return $"{found.Length-failed.Count} removed."+(failed.Count>0 ? " Windows kept "+string.Join(", ",failed.Distinct())+"." : "");
    }
    static void Wait(global::Windows.Foundation.IAsyncOperationWithProgress<DeploymentResult,DeploymentProgress> work)
    {
        using var done=new ManualResetEventSlim();
        work.Completed=(_,_)=>done.Set();
        if(!done.Wait(TimeSpan.FromMinutes(5))) throw new IOException("Windows did not finish.");
        if(work.Status!=global::Windows.Foundation.AsyncStatus.Completed) throw new IOException("Windows refused.",work.ErrorCode);
    }

    // Everything Disk Cleanup knows, except your downloads and the shader caches games rely on.
    internal static bool Cleans(string handler) => handler is not ("DownloadsFolder" or "D3D Shader Cache" or "Recycle Bin" or "Thumbnail Cache");
    static string DiskCleanup()
    {
        const string choice="StateFlags0911";
        using var handlers=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches") ?? throw new IOException();
        try
        {
            foreach(var name in handlers.GetSubKeyNames())
                using(var handler=handlers.OpenSubKey(name,true)) handler?.SetValue(choice,Cleans(name) ? 2 : 0,RegistryValueKind.DWord);
            return Done(Tool("cleanmgr.exe",60,"/sagerun:911"));
        }
        finally
        {
            foreach(var name in handlers.GetSubKeyNames())
                using(var handler=handlers.OpenSubKey(name,true)) handler?.DeleteValue(choice,false);
        }
    }

    static string RemoveEdge()
    {
        var root=Folder(Environment.SpecialFolder.ProgramFilesX86,@"Microsoft\Edge\Application");
        var setup=!Directory.Exists(root) ? null : Directory.GetDirectories(root).Where(d=>Version.TryParse(Path.GetFileName(d),out _)).OrderByDescending(d=>Version.Parse(Path.GetFileName(d)))
            .Select(d=>Path.Combine(d,@"Installer\setup.exe")).FirstOrDefault(File.Exists);
        if(setup==null) return "Edge is not installed.";
        // Edge's own uninstaller only proceeds when this file from the old Edge exists.
        var old=WindowsFolder(@"SystemApps\Microsoft.MicrosoftEdge_8wekyb3d8bbwe");
        var marker=Path.Combine(old,"MicrosoftEdge.exe");
        bool madeFolder=!Directory.Exists(old),madeFile=!File.Exists(marker);
        Directory.CreateDirectory(old);
        if(madeFile) File.Create(marker).Dispose();
        try { WindowsTweakHost.Run(setup,600,"--uninstall","--system-level","--force-uninstall","--delete-profile"); }
        finally
        {
            // Only what this step made itself.
            if(madeFile) File.Delete(marker);
            if(madeFolder && Directory.Exists(old) && !Directory.EnumerateFileSystemEntries(old).Any()) Directory.Delete(old);
        }
        // The uninstaller reports odd exit codes even when it works, so look at the result.
        if(File.Exists(Path.Combine(root,"msedge.exe"))) throw new IOException("Edge refused to uninstall on this version of Windows.");
        return "Edge was removed.";
    }

    static string RemoveOneDrive()
    {
        if(!WindowsTweakHost.SameUser) throw new InvalidOperationException("Sign in with an administrator account, or uninstall OneDrive under Installed apps.");
        var setup=new[]{Path.Combine(Environment.SystemDirectory,"OneDriveSetup.exe"),WindowsFolder(@"SysWOW64\OneDriveSetup.exe")}.FirstOrDefault(File.Exists);
        if(setup==null) throw new IOException("Uninstall OneDrive under Installed apps in Settings. Windows has no uninstaller of its own here.");
        WindowsTweakHost.Run(setup,600,"/uninstall");
        // The uninstaller hands over to a copy of itself.
        var app=Local(@"Microsoft\OneDrive\OneDrive.exe");
        if(!SpinWait.SpinUntil(()=>!File.Exists(app),TimeSpan.FromMinutes(2))) throw new IOException("OneDrive is still installed. Try again after a restart.");
        return "OneDrive was removed. Files already on this PC stay.";
    }

    static string RemoveCapabilities(params string[] names)
    {
        var listed=Tool("dism.exe",5,"/English","/Online","/Get-Capabilities","/Format:Table");
        var installed=listed.Split('\n').Select(l=>l.Split('|')).Where(p=>p.Length==2 && p[1].Trim()=="Installed").Select(p=>p[0].Trim()).Where(c=>names.Any(n=>c.StartsWith(n+"~",StringComparison.Ordinal))).ToArray();
        int failed=0;
        foreach(var name in installed)
            try { Tool("dism.exe",15,"/English","/Online","/Remove-Capability","/NoRestart","/CapabilityName:"+name); } catch(IOException) { failed++; }
        if(installed.Length>0 && failed==installed.Length) throw new IOException("Windows refused to remove these.");
        return installed.Length==0 ? "None of these are installed." : $"{installed.Length-failed} of {installed.Length} removed.";
    }

    static string Cleaned(int count) => count==0 ? "Nothing to delete." : $"{count:N0} items deleted.";

    // The normal app runs account actions. The administrator step runs the rest.
    public static string Run(OneWayAction action)
    {
        if(OneWay.Items.All(a=>!ReferenceEquals(a,action))) throw new SecurityException();
        if(action.Admin ? !AdminTweaks.Ready : !PersonalSettings.IsPortable || !WindowsScanner.PersonalSession()) throw new SecurityException();
        return action.Key switch
        {
            "EmptyBin"=>EmptyBin(0,null,7) is 0 or unchecked((int)0x8000FFFF) ? "The Recycle Bin is empty." : throw new IOException("Windows refused."),
            "UserTemp"=>Cleaned(Sweep(Local("Temp"))),
            "Thumbnails"=>Cleaned(Sweep(Local(@"Microsoft\Windows\Explorer"),"thumbcache_*.db")),
            "CrashFiles"=>Cleaned(Sweep(Local("CrashDumps"))+Sweep(Local(@"Microsoft\Windows\WER\ReportArchive"))+Sweep(Local(@"Microsoft\Windows\WER\ReportQueue"))),
            "FolderViews"=>ForgetViews(),
            "ClearPins"=>ClearPins(),
            "ClearTaskbar"=>ClearTaskbar(),
            "TerminalDefault"=>TerminalDefault(),
            "RestoreOn"=>TurnOnRestore(),
            "OldNotepad"=>RemoveCapabilities("Microsoft.Windows.Notepad","Microsoft.Windows.Notepad.System"),
            "WindowsTemp"=>Cleaned(Sweep(WindowsFolder("Temp"))),
            "PrefetchFiles"=>Cleaned(Sweep(WindowsFolder("Prefetch"),"*.pf")),
            "UpdateFiles"=>Cleaned(Sweep(WindowsFolder(@"SoftwareDistribution\Download"))),
            "ErrorFiles"=>Cleaned(Sweep(Folder(Environment.SpecialFolder.CommonApplicationData,@"Microsoft\Windows\WER\ReportArchive"))+Sweep(Folder(Environment.SpecialFolder.CommonApplicationData,@"Microsoft\Windows\WER\ReportQueue"))+
                Sweep(WindowsFolder("Minidump"))+Sweep(WindowsFolder("LiveKernelReports"),"*.dmp")),
            "OldComponents"=>Done(Tool("dism.exe",60,"/English","/Online","/Cleanup-Image","/StartComponentCleanup")),
            "OldComponentsAll"=>Done(Tool("dism.exe",60,"/English","/Online","/Cleanup-Image","/StartComponentCleanup","/ResetBase")),
            "DiskCleanup"=>DiskCleanup(),
            "ReservedOff"=>Done(Tool("dism.exe",15,"/English","/Online","/Set-ReservedStorageState","/State:Disabled")),
            "Decrypt"=>Done(Tool("manage-bde.exe",5,"-off",Path.GetPathRoot(Environment.SystemDirectory)![..2])),
            "RemoveEdge"=>RemoveEdge(),
            "RemoveOneDrive"=>RemoveOneDrive(),
            "RemoveAi"=>RemovePackages(action,true),
            "OldTools"=>RemoveCapabilities("App.StepsRecorder","App.Support.QuickAssist","Microsoft.Windows.WordPad","Microsoft.Windows.PowerShell.ISE","Browser.InternetExplorer","Media.WindowsMediaPlayer","Microsoft.Windows.MSPaint"),
            "RemoveSsh"=>RemoveCapabilities("OpenSSH.Client","OpenSSH.Server"),
            _ when !action.Packages.IsEmpty=>RemovePackages(action,false),
            _=>throw new SecurityException()
        };
    }
    static string Done(string _) => "Done.";

    public static async Task<int> Launch(OneWayAction action)
    {
        if(!action.Admin || !AdminTweaks.Enabled || !PersonalSettings.IsPortable || !WindowsScanner.PersonalSession()) throw new SecurityException();
        var start=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory };
        start.ArgumentList.Add(TweakEngine.OnceArgument);
        start.ArgumentList.Add(action.Key);
        using var process=System.Diagnostics.Process.Start(start) ?? throw new IOException();
        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}
