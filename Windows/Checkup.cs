using System.Collections.Immutable;
using System.Diagnostics.Eventing.Reader;
using Microsoft.Win32;

namespace DaDebloater11;

public sealed partial class WindowsScanner : ICheckup
{
    internal static string Permission(string? stored) => stored switch
    {
        "Allow" => "User preference allows access",
        "Deny" => "User preference denies access",
        _ => "Check in Windows Settings"
    };

    static string? UserValue(string path, string name) => Try(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString();
    });

    // Only whether the history file is there. It is never opened.
    static bool? ActivityStored() => Try<bool?>(() =>
    {
        var folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConnectedDevicesPlatform");
        return System.IO.Directory.Exists(folder) && System.IO.Directory.EnumerateDirectories(folder).Any(d => System.IO.File.Exists(System.IO.Path.Combine(d, "ActivitiesCache.db")));
    });

    public Task<ImmutableArray<PrivacyControl>> PrivacyAsync(CancellationToken stop) => Task.Run(() =>
    {
        const string policies = @"SOFTWARE\Policies\Microsoft\Windows\";
        const string preferences = @"SOFTWARE\Microsoft\Windows\CurrentVersion\";
        static string? Preference(bool? on) => on switch { true => "Preference on", false => "Preference off", _ => null };
        var controls = ImmutableArray.CreateBuilder<PrivacyControl>();
        void Add(PrivacyTopic topic, string title, string hint, string? state = null, string? policy = null, ImmutableArray<AppUse>? uses = null)
        {
            stop.ThrowIfCancellationRequested();
            bool locked = policy != null;
            controls.Add(new(topic, title, locked ? "Policy detected · review with your administrator" : state ?? "Check in Windows Settings", hint, locked) { Uses = uses });
        }
        Add(PrivacyTopic.Advertising, "Advertising ID and suggestions",
            "Review ad personalization and suggested content. Turning off app ad personalization does not remove ads.",
            UserValue(preferences + "AdvertisingInfo", "Enabled") switch { "0" => "Preference off", "1" => "Preference on", _ => null },
            Value(policies + "AdvertisingInfo", "DisabledByGroupPolicy"));
        Add(PrivacyTopic.Diagnostics, "Diagnostics and personalized experiences",
            "Review optional diagnostic data and personalized offers. Leave required data and security features intact.",
            // 3 sends optional data too, 1 only what Windows requires.
            Preference(Value(preferences + @"Policies\DataCollection", "AllowTelemetry") switch { "3" => true, "0" or "1" => false, _ => null }),
            Value(policies + "DataCollection", "AllowTelemetry") ?? UserValue(policies + "DataCollection", "AllowTelemetry"));
        Add(PrivacyTopic.Suggestions, "Start recommendations", "Review tips and app promotions separately from recent files and frequently used apps.",
            Preference(UserValue(preferences + @"Explorer\Advanced", "Start_IrisRecommendations") != "0"),
            Value(policies + "Explorer", "HideRecommendedSection") == "1" ? "1" : null);
        Add(PrivacyTopic.Notifications, "Tips and notifications", "Review suggestions and individual senders. Keep security alerts and reminders you rely on.",
            Preference(UserValue(preferences + "PushNotifications", "ToastEnabled") != "0"),
            Value(policies + @"CurrentVersion\PushNotifications", "NoToastApplicationNotification") ?? UserValue(policies + @"CurrentVersion\PushNotifications", "NoToastApplicationNotification"));
        Add(PrivacyTopic.Activity, "Activity history", "Review local history where supported. Clearing it can permanently remove past activity.",
            ActivityStored() switch { true => "Stored on this PC", false => "Nothing stored", _ => null },
            Value(policies + "System", "PublishUserActivities"));
        var names = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        void Capability(PrivacyTopic topic, string title, string capability, string policy, string hint) =>
            Add(topic, title, hint, // Off for the whole PC wins over the choice of this account.
                Permission(Value(preferences + @"CapabilityAccessManager\ConsentStore\" + capability, "Value") == "Deny" ? "Deny" : UserValue(preferences + @"CapabilityAccessManager\ConsentStore\" + capability, "Value")),
                Value(policies + "AppPrivacy", policy), AppUses(capability, names, stop));
        Capability(PrivacyTopic.Camera, "Camera", "webcam", "LetAppsAccessCamera", "Keep access for video calls and camera apps you use.");
        Capability(PrivacyTopic.Microphone, "Microphone", "microphone", "LetAppsAccessMicrophone", "Check voice chat and conferencing before restricting access.");
        Capability(PrivacyTopic.Location, "Location", "location", "LetAppsAccessLocation", "Review access for maps, weather and device location.");
        Capability(PrivacyTopic.Account, "Account information", "userAccountInformation", "LetAppsAccessAccountInfo", "Review apps allowed to use account details.");
        Add(PrivacyTopic.Speech, "Online speech recognition", "Review cloud speech processing. Disabling it can affect dictation.",
            // Windows keeps this off until the account agrees to it.
            Preference(UserValue(@"SOFTWARE\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted") == "1"),
            Value(@"SOFTWARE\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization"));
        Add(PrivacyTopic.Typing, "Typing personalization", "Review the personal dictionary. Clearing learned words is irreversible.",
            Preference((UserValue(@"SOFTWARE\Microsoft\InputPersonalization", "RestrictImplicitInkCollection"), UserValue(@"SOFTWARE\Microsoft\InputPersonalization", "RestrictImplicitTextCollection")) switch
            { ("1", "1") => false, ("0", _) or (_, "0") => true, _ => null }));
        return controls.ToImmutable();
    }, stop);

    static bool? UpdateRestart() => Try<bool?>(() =>
    {
        dynamic info = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo", true)!)!;
        return (bool)info.RebootRequired;
    });

    public Task<string> CachedUpdatesAsync(CancellationToken stop) => Task.Run(() =>
    {
        stop.ThrowIfCancellationRequested();
        var result = Try(() =>
        {
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session", true)!)!;
            dynamic search = session.CreateUpdateSearcher();
            search.Online = false;
            search.CanAutomaticallyUpgradeService = false;
            if ((bool)search.Online || (bool)search.CanAutomaticallyUpgradeService) return null;
            dynamic found = search.Search("IsInstalled=0 and IsHidden=0 and Type='Software'");
            if ((int)found.ResultCode != 2) return null;
            return $"{(int)found.Updates.Count} visible, uninstalled software updates in the local catalog. It may be stale.";
        });
        stop.ThrowIfCancellationRequested();
        return result ?? "Local Windows Update catalog unavailable.";
    }, stop);

    static string? Recent(string predicate, CancellationToken stop) => Try(() =>
    {
        var query = new EventLogQuery("System", PathType.LogName,
            $"*[System[({predicate}) and TimeCreated[timediff(@SystemTime) <= 604800000]]]")
        { ReverseDirection = true };
        using var reader = new EventLogReader(query);
        int count = 0;
        DateTime? latest = null;
        while (count < 100)
        {
            stop.ThrowIfCancellationRequested();
            using var entry = reader.ReadEvent(TimeSpan.FromSeconds(2));
            if (entry == null) break;
            latest ??= entry.TimeCreated;
            count++;
        }
        return count == 0 ? "No matching events in seven days" : $"{count}{(count == 100 ? "+" : "")} events · latest {latest:g}";
    });

    public Task<Health> HealthAsync(CancellationToken stop) => Task.Run(() =>
    {
        var facts = ImmutableArray.CreateBuilder<Fact>();
        void Add(string name, string? value)
        {
            stop.ThrowIfCancellationRequested();
            facts.Add(new(name, string.IsNullOrWhiteSpace(value) ? "Unavailable" : value));
        }
        var update = UpdateRestart();
        var servicing = Try<bool?>(() =>
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing");
            return key?.GetSubKeyNames().Contains("RebootPending", StringComparer.OrdinalIgnoreCase);
        });
        var restartKey = Try<bool?>(() =>
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update");
            return key?.GetSubKeyNames().Contains("RebootRequired", StringComparer.OrdinalIgnoreCase);
        });
        bool? reboot = update | servicing | restartKey;
        Add("Restart required", reboot switch { true => "Pending · save work before restarting", false => "No flag reported by Windows Update or servicing", _ => null });
        var supply = Supply();
        Add("Power", supply);
        var free = Try<double?>(() =>
        {
            var disk = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            return disk.AvailableFreeSpace * 100d / disk.TotalSize;
        });
        if (free < 10) Add("Low disk space", "Free up space before servicing Windows.");
        var disks = Query("MSFT_PhysicalDisk", "FriendlyName,HealthStatus", @"root\Microsoft\Windows\Storage");
        Add("Physical disk health", disks == null ? null : string.Join(Environment.NewLine, disks.Split(Environment.NewLine).Select(DiskState)));
        Add("Devices with errors", DeviceIssues());
        Add("Defender real-time", Query("MSFT_MpComputerStatus", "RealTimeProtectionEnabled", @"root\Microsoft\Windows\Defender")
            switch
        { "True" => "Enabled", "False" => "Disabled · review Windows Security", _ => null });
        Add("Hardware errors", Recent("Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (Level=1 or Level=2 or Level=3)", stop));
        Add("Storage warnings", Recent("(Provider[@Name='disk'] or Provider[@Name='Ntfs'] or Provider[@Name='stornvme']) and (Level=1 or Level=2 or Level=3)", stop));
        Add("Unexpected shutdowns", Recent("Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41", stop));
        Add("Update failures", Recent("Provider[@Name='Microsoft-Windows-WindowsUpdateClient'] and EventID=20", stop));
        Add("Component integrity", "Unknown until DISM or SFC verification. Event history alone cannot diagnose corruption.");
        return new Health(reboot, supply == null ? null : supply == "Plugged in", free, facts.ToImmutable());
    }, stop);

    internal static string DiskState(string row)
    {
        var fields = row.Split(" · ");
        if (fields.Length != 2) return "Unavailable";
        return fields[0] + " · " + (fields[1] switch { "0" => "Healthy", "1" => "Warning · back up data", "2" => "Unhealthy · back up data", _ => "Unknown" });
    }

    static string? DeviceIssues() => Try(() =>
    {
        dynamic locator = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator", true)!)!;
        dynamic service = locator.ConnectServer(".", @"root\cimv2");
        List<string> errors = [];
        foreach (dynamic row in service.ExecQuery("SELECT Name,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
        {
            string name = AppInventory.Clean((string?)row.Properties_.Item("Name").Value);
            errors.Add($"{name} · code {row.Properties_.Item("ConfigManagerErrorCode").Value}");
            if (errors.Count == 12) break;
        }
        return errors.Count == 0 ? "No nonzero configuration codes reported" : string.Join(Environment.NewLine, errors);
    });
}
