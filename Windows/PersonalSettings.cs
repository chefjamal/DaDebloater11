using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    public static bool PersonalSession()
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (!Environment.UserInteractive || new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return false;
        const string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var snapshot = new Snapshot(Environment.OSVersion.Version.Build, Value(key,"DisplayVersion") ?? "",
            Value(key,"EditionID") ?? "", Value(key,"InstallationType") == "Client", RuntimeInformation.OSArchitecture.ToString(),
            Management(Query("Win32_ComputerSystem","PartOfDomain")),null,null,null,null,[]);
        return Cleanup.Available(snapshot,DateOnly.FromDateTime(DateTime.Today));
    }
}

public static class PersonalSettings
{
    // Packaged registry virtualization can make an app's own readback misleading.
    [DllImport("kernel32.dll", ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetCurrentPackageFullName(ref uint length, nint name);
    public static bool IsPortable
    {
        get { uint length = 0; return GetCurrentPackageFullName(ref length,0) == 15700; } // APPMODEL_ERROR_NO_PACKAGE
    }
    public static Change Inspect(Preference id) => IsPortable ? Preferences.Preview(new LocalStore(),id)
        : throw new InvalidOperationException("Use the portable build for settings.");
    public static void Apply(Change plan)
    {
        if (!IsPortable || !WindowsScanner.PersonalSession()) throw new InvalidOperationException("A verified, non-elevated portable session is required.");
        using var mutex = new Mutex(false,@"Local\DaDebloater11.Personal.v1");
        try { if (!mutex.WaitOne(0)) throw new InvalidOperationException("Another change is in progress."); }
        catch (AbandonedMutexException) { mutex.ReleaseMutex(); throw new InvalidOperationException("Previous change interrupted. Refresh."); }
        try { Preferences.Commit(new LocalStore(),plan); }
        finally { mutex.ReleaseMutex(); }
    }

    private sealed class LocalStore : IPreferenceStore
    {
        const string Journal = @"Software\DaDebloater11\UserUndo";
        const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        static string? ExplorerName(Preference id) => id switch
        {
            Preference.TaskView => "ShowTaskViewButton", Preference.TaskbarCenter => "TaskbarAl",
            Preference.TaskbarFlash => "TaskbarFlashing", Preference.ShowDesktop => "TaskbarSd", _ => null
        };
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
        static extern bool ReadFlag(uint action, uint param, out int value, uint flags);
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
        static extern bool WriteFlag(uint action, uint param, nint value, uint flags);
        static uint GetAction(Preference id) => id switch
        {
            Preference.MenuAnimation => 0x1002, Preference.ComboAnimation => 0x1004,
            Preference.SmoothLists => 0x1006, Preference.Tooltips => 0x1016,
            Preference.ClientAnimations => 0x1042, Preference.DragContents => 0x26,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        public Choice Read(Preference id)
        {
            if (ExplorerName(id) is string name)
            {
                foreach (var hive in new[] {Registry.LocalMachine, Registry.CurrentUser})
                {
                    using var policy = hive.OpenSubKey(@"Software\Policies\Microsoft\Windows\Explorer");
                    if (policy?.GetValue("HideTaskViewButton") != null) throw new InvalidOperationException("Task View is managed.");
                }
                using var key = Registry.CurrentUser.OpenSubKey(Explorer) ?? throw new IOException();
                if (!key.GetValueNames().Contains(name,StringComparer.OrdinalIgnoreCase)) return Choice.Default;
                if (key.GetValueKind(name) != RegistryValueKind.DWord) throw new InvalidDataException();
                return key.GetValue(name) switch { 0 => Choice.Off, 1 => Choice.On, _ => throw new InvalidDataException() };
            }
            if (!ReadFlag(GetAction(id),0,out int value,0)) throw new Win32Exception();
            return value == 0 ? Choice.Off : Choice.On;
        }
        public void Write(Preference id, Choice value)
        {
            if (ExplorerName(id) is string name)
            {
                using var key = Registry.CurrentUser.OpenSubKey(Explorer,true) ?? throw new IOException();
                if (value == Choice.Default) key.DeleteValue(name);
                else key.SetValue(name,(int)value,RegistryValueKind.DWord);
                key.Flush();
            }
            else if (id == Preference.DragContents)
            {
                if (!WriteFlag(0x25,value == Choice.On ? 1u : 0u,0,3)) throw new Win32Exception();
            }
            else if (!WriteFlag(GetAction(id)+1,0,value == Choice.On ? 1 : 0,3)) throw new Win32Exception();
        }
        static byte[] Entropy(Preference id) => Encoding.UTF8.GetBytes($"DaDebloater11/v1/{Environment.MachineName}/{id}");
        public SavedChoice? Backup(Preference id)
        {
            using var key = Registry.CurrentUser.OpenSubKey(Journal);
            if (key == null || !key.GetValueNames().Contains(id.ToString(),StringComparer.OrdinalIgnoreCase)) return null;
            if (key.GetValue(id.ToString()) is not byte[] { Length: >0 and <=4096 } bytes) throw new InvalidDataException();
            var data = ProtectedData.Unprotect(bytes,Entropy(id),DataProtectionScope.CurrentUser);
            if (data.Length != 2) throw new InvalidDataException();
            return new((Choice)data[0],(Choice)data[1]);
        }
        public void Save(Preference id, SavedChoice? value)
        {
            using var key = Registry.CurrentUser.CreateSubKey(Journal);
            if (value == null) key.DeleteValue(id.ToString());
            else key.SetValue(id.ToString(),ProtectedData.Protect([(byte)value.Original,(byte)value.Applied],
                Entropy(id),DataProtectionScope.CurrentUser),RegistryValueKind.Binary);
            key.Flush();
        }
    }
}
