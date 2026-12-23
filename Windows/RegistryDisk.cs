using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DaDebloater11;

// RegistryKey.Flush does nothing after a delete: .NET only marks a key as changed when a value is set.
// Without this, a power cut right after Undo could bring a removed value back once its saved original was gone.
static class RegistryDisk
{
    [DllImport("advapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int RegFlushKey(SafeRegistryHandle key);

    public static void Save(this RegistryKey key)
    {
        int error=RegFlushKey(key.Handle);
        if(error!=0) throw new IOException("Windows could not save the change to disk.",new Win32Exception(error));
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern SafeFileHandle CreateFileW(string name,uint access,uint share,nint security,uint creation,uint flags,nint template);
    [DllImport("kernel32.dll",SetLastError=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern bool FlushFileBuffers(SafeFileHandle file);

    static string SystemDrive=>@"\\.\"+Path.GetPathRoot(Environment.SystemDirectory)![..2];
    // Asks for no rights at all, so it only tells whether Windows knows this name.
    internal static bool DriveFound { get { using var drive=CreateFileW(SystemDrive,0,3,0,3,0,0); return !drive.IsInvalid; } }

    // For changes made by other parts of Windows, like scheduled tasks, boot options, power plans and features. Needs administrator rights.
    public static void SaveSystem(bool boot)
    {
        foreach(var hive in boot ? ["SYSTEM","SOFTWARE","BCD00000000"] : new[] { "SYSTEM","SOFTWARE" })
            using(var key=Registry.LocalMachine.OpenSubKey(hive)) key?.Save();
        // Everything Windows still holds in memory for the system drive. It writes nothing of its own.
        using var drive=CreateFileW(SystemDrive,0x40000000,3,0,3,0,0);
        if(drive.IsInvalid || !FlushFileBuffers(drive)) throw new IOException("Windows could not save the change to disk.",new Win32Exception());
    }
}
