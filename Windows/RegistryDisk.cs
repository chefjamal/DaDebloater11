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
}
