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
        return MachineSnapshot();
    }
    internal static Snapshot MachineSnapshot()
    {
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
    // A policy set by one of our own administrator tweaks must not lock the settings and their Undo.
    static bool Managed(RegistryKey hive,string path,string name)
    {
        using var key = hive.OpenSubKey(path);
        return key?.GetValue(name) != null && !(hive == Registry.LocalMachine && TweakEngine.OwnPolicy(new WindowsTweakHost(false),path,name));
    }
    static Change Single(LocalStore store, Preference id)
    {
        if (!IsPortable) throw new InvalidOperationException("Use the portable build for settings.");
        if (store.LoadProfile() is { } saved && PresetSelection.Resolve(saved.Profile,saved.Selection).Contains(id))
            throw new InvalidOperationException("Undo the active profile first.");
        if (store.Backup(id) == null && SharedValues.TweakFor(id) is { } tweak && TweakReceipt(tweak.Key) != null) throw new TweakClashException(tweak.Title);
        return Preferences.Preview(store, id);
    }
    public static Change Inspect(Preference id) => Single(new LocalStore(), id);
    public static GamePlan InspectGame(GameProfile profile, ulong? mask = null) => IsPortable ? GameProfiles.Preview(new LocalStore(), profile, mask)
        : throw new InvalidOperationException("Use the portable build for settings.");
    public static GamePlan ReviewPreset(GameProfile profile, ulong mask)
    {
        if (!IsPortable) throw new InvalidOperationException("Use the portable build for settings.");
        var store=new LocalStore();
        if (store.LoadProfile()==null) mask=PresetSelection.Readable(profile,mask & ~PresetSelection.ChangedAlone(store),store.Read);
        return GameProfiles.Preview(store,profile,mask);
    }
    public static ulong ChangedAlone() => PresetSelection.ChangedAlone(new LocalStore());
    public static void Apply(Change plan) => Locked(store =>
    {
        Single(store, plan.Id);
        Preferences.Commit(store, plan);
        RecordPreferences([plan]);
    });
    public static void ApplyGame(GamePlan plan) => Locked(store =>
    {
        GameProfiles.Commit(store, plan);
        RecordPreferences(plan.Changes);
    });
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
            return PresetSelection.Decode(data);
        }
        public void SaveProfile(GameBackup? backup)
        {
            using var key = Registry.CurrentUser.CreateSubKey(Journal);
            if (backup == null) key.DeleteValue(ProfileRecord);
            else key.SetValue(ProfileRecord, ProtectedData.Protect(PresetSelection.Encode(backup),
                ProfileEntropy, DataProtectionScope.CurrentUser), RegistryValueKind.Binary);
            key.Save();
        }
        const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        static string PathFor(Preference id) => id switch
        {
            Preference.Tips or Preference.Welcome or Preference.StartSuggestions or Preference.SuggestedApps
                or Preference.SettingsOffers or Preference.LockScreenTips or Preference.SystemSuggestions => ContentDelivery,
            Preference.IntroTips or Preference.ManufacturerApps or Preference.PromotedInstalls or Preference.MoreOffers => ContentDelivery,
            Preference.LightApps or Preference.LightShell or Preference.Transparency => @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            Preference.StorageAutomation => @"Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy",
            Preference.ReplayCapture => @"Software\Microsoft\Windows\CurrentVersion\GameDVR",
            Preference.AutoHideScrollbars => @"Control Panel\Accessibility",
            Preference.HideEndTask => Explorer + @"\TaskbarDeveloperSettings",
            Preference.AdvertisingId => @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo",
            Preference.TailoredOffers => @"Software\Microsoft\Windows\CurrentVersion\Privacy",
            Preference.RecentFiles or Preference.FrequentFolders => @"Software\Microsoft\Windows\CurrentVersion\Explorer",
            Preference.LockScreenFacts or Preference.SettingsTips => ContentDelivery,
            Preference.SettingsAccountNotices => @"Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications",
            Preference.FinishSetup => @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement",
            Preference.SuggestedToasts => @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested",
            Preference.BackupReminders => @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder",
            Preference.ShareSuggestions => @"Software\Microsoft\Windows\CurrentVersion\CDP",
            Preference.PhoneSuggestions => @"Software\Microsoft\Windows\CurrentVersion\Mobility",
            Preference.SearchHighlights => @"Software\Microsoft\Windows\CurrentVersion\SearchSettings",
            Preference.CloudFiles => @"Software\Microsoft\Windows\CurrentVersion\Explorer",
            Preference.PhoneInStart => @"Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe",
            Preference.SpotlightIcon => @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel",
            Preference.GameMode or Preference.GameBarController => GameBar,
            _ => Explorer
        };
        internal static IEnumerable<(string Path,string Name)> Owned => Enum.GetValues<Preference>().Where(p=>ValueName(p)!=null).Select(p=>(PathFor(p),ValueName(p)!));
        static string? ValueName(Preference id) => id switch
        {
            Preference.AdvertisingId => "Enabled",
            Preference.LockScreenFacts => "SubscribedContent-338387Enabled",
            Preference.SettingsTips => "SubscribedContent-353696Enabled",
            Preference.StartAccountNotices => "Start_AccountNotifications",
            Preference.SettingsAccountNotices => "EnableAccountNotifications",
            Preference.FinishSetup => "ScoobeSystemSettingEnabled",
            Preference.SuggestedToasts or Preference.BackupReminders => "Enabled",
            Preference.ShareSuggestions => "EnablePromotionalAppsForShare",
            Preference.PhoneSuggestions => "OptedIn",
            Preference.SearchHighlights => "IsDynamicSearchBoxEnabled",
            Preference.CloudFiles => "ShowCloudFilesInQuickAccess",
            Preference.SnapSuggestions => "SnapAssist",
            Preference.AskCopilot => "TaskbarCompanion",
            Preference.PhoneInStart => "IsEnabled",
            Preference.ExplorerPreload => "ShouldPrelaunchFileExplorer",
            Preference.GameBarController => "UseNexusForGameBarEnabled",
            Preference.TaskbarAnimations => "TaskbarAnimations",
            Preference.SpotlightIcon => "{2cc5ca98-6485-489a-920e-b3e88a6ccce3}",
            Preference.TailoredOffers => "TailoredExperiencesWithDiagnosticDataEnabled",
            Preference.TrackLaunches => "Start_TrackProgs",
            Preference.TrackDocuments => "Start_TrackDocs",
            Preference.RecentFiles => "ShowRecent",
            Preference.FrequentFolders => "ShowFrequent",
            Preference.AutoHideScrollbars => "DynamicScrollbars",
            Preference.HideEndTask => "TaskbarEndTask",
            Preference.IntroTips => "SoftLandingEnabled",
            Preference.ManufacturerApps => "OemPreInstalledAppsEnabled",
            Preference.PromotedInstalls => "PreInstalledAppsEnabled",
            Preference.MoreOffers => "SubscribedContent-353694Enabled",
            Preference.ReplayCapture => "HistoricalCaptureEnabled",
            Preference.StorageAutomation => "01",
            Preference.Transparency => "EnableTransparency",
            Preference.HideExtensions => "HideFileExt",
            Preference.HideHiddenFiles => "Hidden",
            Preference.LightApps => "AppsUseLightTheme",
            Preference.LightShell => "SystemUsesLightTheme",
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
        [StructLayout(LayoutKind.Sequential)]
        struct MouseParameters { internal int First, Second, Acceleration; }
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern bool MouseInfo(uint action, uint param, ref MouseParameters value, uint flags);
        static MouseParameters ReadMouse()
        {
            MouseParameters mouse = default;
            if (!MouseInfo(3,0,ref mouse,0)) throw new Win32Exception();
            if (mouse.Acceleration is not (0 or 1)) throw new InvalidDataException();
            return mouse;
        }

        static uint GetAction(Preference id) => id switch
        {
            Preference.WindowSnap => 0x0082,
            Preference.MenuAnimation => 0x1002, Preference.ComboAnimation => 0x1004,
            Preference.SmoothLists => 0x1006, Preference.Tooltips => 0x1016,
            Preference.ClientAnimations => 0x1042, Preference.DragContents => 0x26,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        static bool OptionalPath(Preference id) => id is Preference.GameMode or Preference.ReplayCapture or Preference.StorageAutomation or Preference.HideEndTask
            or Preference.AdvertisingId or Preference.TailoredOffers or Preference.SettingsAccountNotices or Preference.FinishSetup
            or Preference.SuggestedToasts or Preference.BackupReminders or Preference.ShareSuggestions or Preference.PhoneSuggestions
            or Preference.SearchHighlights or Preference.PhoneInStart or Preference.SpotlightIcon or Preference.GameBarController;
        // These values hide something, so 1 means the feature is off.
        static bool Hides(Preference id) => id is Preference.HideEndTask or Preference.SpotlightIcon;
        public Choice Read(Preference id)
        {
            if (ValueName(id) is string name)
            {
                foreach (var hive in new[] {Registry.LocalMachine, Registry.CurrentUser})
                {
                    if (id is Preference.AdvertisingId or Preference.TailoredOffers or Preference.TrackLaunches or Preference.TrackDocuments
                        or Preference.RecentFiles or Preference.FrequentFolders)
                    {
                        foreach (var (path, nameOfPolicy) in new[] {
                            (@"Software\Policies\Microsoft\Windows\AdvertisingInfo","DisabledByGroupPolicy"),
                            (@"Software\Policies\Microsoft\Windows\CloudContent","DisableTailoredExperiencesWithDiagnosticData"),
                            (@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer","NoRecentDocsHistory"),
                            (@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer","NoInstrumentation") })
                        {
                            if (Managed(hive,path,nameOfPolicy)) throw new InvalidOperationException("Privacy preferences are managed.");
                        }
                    }
                    if (id == Preference.SearchHighlights)
                    {
                        if (Managed(hive,@"Software\Policies\Microsoft\Windows\Windows Search","EnableDynamicContentInWSB")) throw new InvalidOperationException("Search highlights are managed.");
                    }
                    if (Managed(hive,@"Software\Policies\Microsoft\Windows\Explorer","HideTaskViewButton")) throw new InvalidOperationException("Task View is managed.");
                }
                using var key = Registry.CurrentUser.OpenSubKey(PathFor(id));
                if (key == null && OptionalPath(id)) return Choice.Default;
                if (key == null) throw new IOException();
                if (!key.GetValueNames().Contains(name,StringComparer.OrdinalIgnoreCase)) return Choice.Default;
                if (key.GetValueKind(name) != RegistryValueKind.DWord) throw new InvalidDataException();
                if (Hides(id))
                    return key.GetValue(name) switch { 1 => Choice.Off, 0 => Choice.On, _ => throw new InvalidDataException() };
                if (id == Preference.HideHiddenFiles)
                    return key.GetValue(name) switch { 1 => Choice.Off, 2 => Choice.On, _ => throw new InvalidDataException() };
                return key.GetValue(name) switch { 0 => Choice.Off, 1 => Choice.On, _ => throw new InvalidDataException() };
            }
            if (id == Preference.PointerAcceleration) return (Choice)ReadMouse().Acceleration;
            if (!ReadFlag(GetAction(id),0,out int value,0)) throw new Win32Exception();
            return value == 0 ? Choice.Off : Choice.On;
        }
        public void Write(Preference id, Choice value)
        {
            if (ValueName(id) is string name)
            {
                using var key = OptionalPath(id) ? Registry.CurrentUser.CreateSubKey(PathFor(id))
                    : Registry.CurrentUser.OpenSubKey(PathFor(id),true) ?? throw new IOException();
                if (value == Choice.Default) key.DeleteValue(name);
                else if (Hides(id)) key.SetValue(name,1-(int)value,RegistryValueKind.DWord);
                else key.SetValue(name,(int)value + (id == Preference.HideHiddenFiles ? 1 : 0),RegistryValueKind.DWord);
                key.Save();
            }
            else if (id == Preference.PointerAcceleration)
            {
                var mouse = ReadMouse();
                mouse.Acceleration = value == Choice.On ? 1 : 0;
                if (!MouseInfo(4,0,ref mouse,3)) throw new Win32Exception();
            }
            else if (id == Preference.DragContents)
            {
                if (!WriteFlag(0x25,value == Choice.On ? 1u : 0u,0,3)) throw new Win32Exception();
            }
            else if (id==Preference.WindowSnap)
            {
                // Some builds consume uiParam for this flag. Keep both inputs consistent and require readback.
                uint enabled=value==Choice.On ? 1u : 0u;
                if(!WriteFlag(0x83,enabled,(nint)enabled,3)) throw new Win32Exception();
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
            key.Save();
        }
    }
}
