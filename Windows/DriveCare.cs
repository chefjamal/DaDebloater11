using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace DaDebloater11;

// Reads what Windows knows about each drive and starts Windows' own optimizer. The app has no drive code of its own.
public static class DriveOptimizer
{
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool GetVolumeNameForVolumeMountPointW(string mount,StringBuilder name,uint length);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern SafeFileHandle CreateFileW(string name,uint access,uint share,nint security,uint creation,uint flags,nint template);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll")] static extern bool DeviceIoControl(SafeFileHandle device,uint code,int[] input,int inputSize,byte[] output,int outputSize,out int returned,nint overlapped);

    public static DriveCare[] Read()
    {
        var found=new List<DriveCare>();
        foreach(var drive in DriveInfo.GetDrives())
            try
            {
                if(drive.DriveType!=DriveType.Fixed || !drive.IsReady) continue;
                var letter=drive.Name[..2];
                var (last,part)=Saved(drive.Name);
                found.Add(new(letter,AppInventory.Clean(drive.VolumeLabel),drive.TotalSize,drive.TotalFreeSpace,Spins(letter),last,part));
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or SecurityException) { }
        return [..found];
    }

    static (DateTime?,int?) Saved(string root)
    {
        var name=new StringBuilder(64);
        if(!GetVolumeNameForVolumeMountPointW(root,name,64)) return default;
        // \\?\Volume{guid}\ is stored as Volume{guid}.
        using var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Dfrg\Statistics\"+name.ToString().Replace(@"\\?\","",StringComparison.Ordinal).TrimEnd('\\'));
        return (DriveCare.Time(key?.GetValue("LastRunTime") as byte[]),key?.GetValue("LastRunPercentFragmentation") is int part && part is >=0 and <=100 ? part : null);
    }

    // Asks for the seek penalty. Opened without any access right, so it works for everyone and cannot change the drive.
    static bool? Spins(string letter)
    {
        using var device=CreateFileW(@"\\.\"+letter,0,3,0,3,0,0);
        var answer=new byte[12];
        return !device.IsInvalid && DeviceIoControl(device,0x002D1400,[7,0,0],12,answer,12,out int size,0) && size>=9 ? answer[8]!=0 : null;
    }

    public static string Arguments(bool optimize) => optimize ? "/AllVolumes /Optimize /PrintProgress" : "/AllVolumes /Analyze /PrintProgress";

    // Windows asks for permission. Only its own program gets it, never this app. Null means the person said no.
    public static async Task<int?> Run(bool optimize,CancellationToken stop)
    {
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"defrag.exe"),Arguments(optimize))
            { UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Minimized,WorkingDirectory=Environment.SystemDirectory };
        try
        {
            using var process=Process.Start(start) ?? throw new IOException();
            await process.WaitForExitAsync(stop);
            return process.ExitCode;
        }
        catch(Win32Exception ex) when(ex.NativeErrorCode==1223) { return null; }
    }

    public static void OpenWindowsTool() => Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"dfrgui.exe")) { UseShellExecute=true })?.Dispose();
}
