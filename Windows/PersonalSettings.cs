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
    public static bool PersonalSession() => Cleanup.Available(PersonalSnapshot(),DateOnly.FromDateTime(DateTime.Today));
    internal static Snapshot? PersonalSnapshot()
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (!Environment.UserInteractive || new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return null;
        const string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        return new Snapshot(Environment.OSVersion.Version.Build, Value(key,"DisplayVersion") ?? "",
            Value(key,"EditionID") ?? "", Value(key,"InstallationType") == "Client", RuntimeInformation.OSArchitecture.ToString(),
            Management(Query("Win32_ComputerSystem","PartOfDomain")),null,null,null,null,[]);
    }
}

public static partial class PersonalSettings
{
    // Packaged registry virtualization can make an app's own readback misleading.
    [DllImport("kernel32.dll", ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetCurrentPackageFullName(ref uint length, nint name);
    public static bool IsPortable
    {
        get { uint length = 0; return GetCurrentPackageFullName(ref length,0) == 15700; } // APPMODEL_ERROR_NO_PACKAGE
    }
    static Change Single(LocalStore store, Preference id)
    {
        if (!IsPortable) throw new InvalidOperationException("Use the portable build for settings.");
        if (store.LoadProfile() is { } saved && GameProfiles.Keys(saved.Profile).Contains(id))
            throw new InvalidOperationException("Undo the active profile first.");
        return Preferences.Preview(store, id);
    }
    public static Change Inspect(Preference id) => Single(new LocalStore(), id);
    public static GamePlan InspectGame(GameProfile profile) => IsPortable ? GameProfiles.Preview(new LocalStore(), profile)
        : throw new InvalidOperationException("Use the portable build for settings.");
    public static void Apply(Change plan) => Locked(store =>
    {
        Single(store, plan.Id);
        Preferences.Commit(store, plan);
    });
    public static void ApplyGame(GamePlan plan) => Locked(store => GameProfiles.Commit(store, plan));
    static void Locked(Action<LocalStore> commit)
    {
        if (!IsPortable || !WindowsScanner.PersonalSession()) throw new InvalidOperationException("A verified, non-elevated portable session is required.");
        using var mutex = new Mutex(false,@"Local\DaDebloater11.Personal.v1");
        try { if (!mutex.WaitOne(0)) throw new InvalidOperationException("Another change is in progress."); }
        catch (AbandonedMutexException) { mutex.ReleaseMutex(); throw new InvalidOperationException("Previous change interrupted. Refresh."); }
        try { commit(new LocalStore()); }
        finally { mutex.ReleaseMutex(); }
    }

    private sealed class LocalStore : IGameStore
    {
        const string Journal = @"Software\DaDebloater11\UserUndo";
        const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string GameBar = @"Software\Microsoft\GameBar";
        const string ProfileRecord = "Gaming.v1";
        static byte[] ProfileEntropy => Encoding.UTF8.GetBytes($"DaDebloater11/{ProfileRecord}/{Environment.MachineName}");
        public GameBackup? LoadProfile()
        {
            using var key = Registry.CurrentUser.OpenSubKey(Journal);
            if (key == null || !key.GetValueNames().Contains(ProfileRecord, StringComparer.OrdinalIgnoreCase)) return null;
            if (key.GetValue(ProfileRecord) is not byte[] { Length: >0 and <=4096 } bytes) throw new InvalidDataException();
            var data = ProtectedData.Unprotect(bytes, ProfileEntropy, DataProtectionScope.CurrentUser);
            if (data.Length < 2) throw new InvalidDataException();
            return new((GameProfile)data[0], [.. data.Skip(1).Select(x => (Choice)x)]);
        }
        public void SaveProfile(GameBackup? backup)
        {
            using var key = Registry.CurrentUser.CreateSubKey(Journal);
            if (backup == null) key.DeleteValue(ProfileRecord);
            else key.SetValue(ProfileRecord, ProtectedData.Protect([(byte)backup.Profile, .. backup.Originals.Select(x => (byte)x)],
                ProfileEntropy, DataProtectionScope.CurrentUser), RegistryValueKind.Binary);
            key.Flush();
        }
        const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        static string PathFor(Preference id) => id switch
        {
            Preference.Tips or Preference.Welcome or Preference.StartSuggestions or Preference.SuggestedApps
                or Preference.SettingsOffers or Preference.LockScreenTips or Preference.SystemSuggestions => ContentDelivery,
            Preference.GameMode => GameBar,
            _ => Explorer
        };
        static string? ValueName(Preference id) => id switch
        {
            Preference.Recommendations => "Start_IrisRecommendations",
            Preference.Tips => "SubscribedContent-338389Enabled",
            Preference.Welcome => "SubscribedContent-310093Enabled",
            Preference.StartSuggestions => "SubscribedContent-338388Enabled",
            Preference.SystemSuggestions => "SystemPaneSuggestionsEnabled",
            Preference.SuggestedApps => "SilentInstalledAppsEnabled",
            Preference.SettingsOffers => "SubscribedContent-338393Enabled",
            Preference.LockScreenTips => "RotatingLockScreenOverlayEnabled",
            Preference.ExplorerPromos => "ShowSyncProviderNotifications",
            Preference.GameMode => "AutoGameModeEnabled", Preference.TaskView => "ShowTaskViewButton", Preference.TaskbarCenter => "TaskbarAl",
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
            if (ValueName(id) is string name)
            {
                foreach (var hive in new[] {Registry.LocalMachine, Registry.CurrentUser})
                {
                    using var policy = hive.OpenSubKey(@"Software\Policies\Microsoft\Windows\Explorer");
                    if (policy?.GetValue("HideTaskViewButton") != null) throw new InvalidOperationException("Task View is managed.");
                }
                using var key = Registry.CurrentUser.OpenSubKey(PathFor(id));
                if (key == null && id == Preference.GameMode) return Choice.Default;
                if (key == null) throw new IOException();
                if (!key.GetValueNames().Contains(name,StringComparer.OrdinalIgnoreCase)) return Choice.Default;
                if (key.GetValueKind(name) != RegistryValueKind.DWord) throw new InvalidDataException();
                return key.GetValue(name) switch { 0 => Choice.Off, 1 => Choice.On, _ => throw new InvalidDataException() };
            }
            if (!ReadFlag(GetAction(id),0,out int value,0)) throw new Win32Exception();
            return value == 0 ? Choice.Off : Choice.On;
        }
        public void Write(Preference id, Choice value)
        {
            if (ValueName(id) is string name)
            {
                using var key = id == Preference.GameMode ? Registry.CurrentUser.CreateSubKey(GameBar)
                    : Registry.CurrentUser.OpenSubKey(PathFor(id),true) ?? throw new IOException();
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
