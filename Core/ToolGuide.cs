using System.Collections.Immutable;

namespace DaDebloater11;

public enum WindowsPanel { RestorePoints, Features, ControlPanel, Mouse, Power, Explorer, TaskManager, Network, Effects }

public sealed record ToolGuide(string Group, string Title, string Detail, string? Settings = null, WindowsPanel? Panel = null);

public static class ToolDirectory
{
    const string Privacy = "Privacy & AI", Desktop = "Desktop & input", Power = "Gaming & power",
        Apps = "Apps & browsers", Maintenance = "Maintenance & updates", Network = "Network & DNS";

    public static ToolGuide RestorePoint => Items.Single(x => x.Panel == WindowsPanel.RestorePoints);

    public static ImmutableArray<ToolGuide> Items { get; } =
    [
        new(Desktop,"Previous Start layout and folders","Review Start layout options. The previous Start implementation is unavailable on some builds.","personalization-start"),
        new(Desktop,"Explorer Home, Gallery and folder discovery","Choose the opening folder. Shell namespace removal and global folder detection overrides are excluded.",Panel:WindowsPanel.Explorer),
        new(Apps,"Logitech Download Assistant, Razer and device companion apps","Review vendor software. Windows driver provisioning and vendor auto-install policies remain unchanged.","appsfeatures"),
        new(Power,"Sleep and network connectivity","Review sleep timers. S0 network connectivity and S3 support depend on hardware and firmware.","powersleep"),
        new(Maintenance,"Date, time and UTC","Review time synchronization and time zone. Hardware clock interpretation is unchanged.","dateandtime"),
        new(Maintenance,"Reserved storage","Review storage usage and temporary files. Reserved storage helps Windows install updates.","storagesense"),
        new("Outside automatic presets","BitLocker and unsigned RDP file warnings","Encryption and remote connection warnings stay enabled where configured. No protection is weakened."),
        new("Outside automatic presets","WPBT, service startup and svchost splitting","Firmware tables and Windows service configuration are not modified."),
        new("Outside automatic presets","Adobe URL block list and O&O ShutUp10++","No third-party optimizer, hosts file changes or vendor block lists are applied."),
        new("Outside automatic presets","IPv4 preference, IPv6 and Teredo","Protocol changes affect VPNs and games. Use Network for diagnostics. Protocol defaults stay intact."),
        new(Privacy,"Windows telemetry and feedback","Review optional diagnostic data, tailored offers and feedback frequency. Required Windows diagnostics may still apply.","privacy-feedback"),
        new(Privacy,"Advertising ID and suggestions","Review Windows recommendations and app tracking preferences.","privacy-general"),
        new(Desktop,"Visual effects and best performance","Use Heavy for selected animations. Windows performance options can change additional visual effects.",Panel:WindowsPanel.Effects),
        new(Privacy,"Consumer features","Suggested app delivery and OEM promotions are available in Medium. Windows consumer policies are unchanged."),
        new(Privacy,"Activity history","Check history options available on your build.","privacy-activityhistory"),
        new(Privacy,"Location tracking","Choose the apps that need location access.","privacy-location"),
        new(Privacy,"Recall and AI snapshots","Under Privacy & security, look for Recall & snapshots on compatible PCs. Review snapshot storage and app exclusions.","privacy"),
        new(Privacy,"Copilot and Windows AI","Check installed apps for an optional Copilot uninstall. Review integrations in each app. Windows AI policies are outside this preset.","appsfeatures"),
        new(Privacy,"Office and PowerShell 7 telemetry","Use Office Account → Account Privacy. PowerShell telemetry is separate from Windows diagnostics. This tool leaves both products’ policies alone."),

        new(Apps,"Background apps and startup","Review startup entries. For supported Store apps, open Installed apps → Advanced options to manage background permissions.","startupapps"),
        new(Apps,"Remove Microsoft Edge","Use Uninstall only if offered. Leave WebView2 for dependent apps.","appsfeatures"),
        new(Apps,"Remove OneDrive","Back up cloud-only files and confirm sync before unlinking the account. Uninstall only after checking local copies.","appsfeatures"),
        new(Apps,"Microsoft Edge","In Edge settings check Privacy, search and services, Rewards, shopping, feedback, sidebar, Copilot, Collections and Wallet. Setup prompts, desktop shortcuts and promotions depend on version and policy."),
        new(Apps,"Brave","In Brave settings check Rewards, Wallet, VPN, Leo AI, News, Talk, Tor, analytics and usage reports. Turning off features can affect existing profiles."),
        new(Apps,"WinGet and Chocolatey","Install apps uses Microsoft WinGet. Repair App Installer through Installed apps → Advanced options. Chocolatey packages are outside the verified catalog.","appsfeatures"),

        new(Desktop,"Microsoft Store recommended search results","Review cloud content and search highlights. This page does not disable Store services.","search-permissions"),
        new(Desktop,"Search indexing","Choose which folders to index. Excluded folders may be slower to search.","search"),
        new(Desktop,"Taskbar widgets","Hide Widgets on the taskbar without removing the Windows Web Experience Pack.","taskbar"),
        new(Desktop,"Notifications and calendar","Review banners, notification center, calendar alerts and Windows tips.","notifications"),
        new(Desktop,"Explorer and context menus","Use Shift+F10 for the classic menu. Choose the default start folder in Explorer options. Use Customize Preferences for file visibility.",Panel:WindowsPanel.Explorer),

        new(Power,"Game DVR and replay clips","Review Record what happened and background recording. Turning it off removes instant replay.","gaming-gamedvr"),
        new(Power,"Fullscreen optimizations","Review windowed game optimizations here. Fullscreen compatibility overrides belong to an individual game's Properties.","display-advancedgraphics"),
        new(Power,"Hibernation and Fast Startup","Hibernation and Fast Startup share system storage.",Panel:WindowsPanel.Power),
        new(Power,"Delivery Optimization","Review peer downloads and bandwidth. Windows Update remains available.","delivery-optimization"),

        new(Maintenance,"Disk cleanup and temporary files","Review cleanup recommendations before deleting files. Keep Downloads and shader caches unless you have checked their contents.","storagerecommendations"),
        new(Maintenance,"Storage Sense scheduling","Choose how often Storage Sense runs and which files it handles.","storagepolicies"),
        new(Maintenance,"Windows Update","Review normal updates, optional updates, active hours and restart preferences. No automatic update blocking or security-only policy is applied.","windowsupdate-options"),
        new(Maintenance,"Repair Windows Update or network access","Use Windows troubleshooters first. Resetting components can discard configuration.","troubleshoot"),
        new(Maintenance,"Create a restore point","Open System Protection. Select your system drive and choose Create if protection is enabled. This is separate from preset Undo.",Panel:WindowsPanel.RestorePoints),
        new(Maintenance,"Windows recovery","View startup and recovery options.","recovery"),
        new(Maintenance,"Windows features","Review .NET, Hyper-V, Sandbox, WSL, virtualization, NFS and legacy components. Some changes require a restart.",Panel:WindowsPanel.Features),
        new(Maintenance,"Scheduled tasks, services and automatic maintenance","Use Task Manager to inspect startup load. Service startup, service host splitting, automatic maintenance, verbose logon and scheduled tasks remain unchanged.",Panel:WindowsPanel.TaskManager),
        new(Maintenance,"Control Panel and management tools","Open Control Panel to access Windows Tools. Use Repairs above for SFC and DISM requirements.",Panel:WindowsPanel.ControlPanel),

        new(Network,"DNS settings and DHCP","Open the active connection → DNS server assignment. Record current values before manual changes. Automatic uses network defaults. A custom resolver can see your queries.","network"),
        new(Network,"Adapter properties","Review network adapters, IPv4 and IPv6 settings.",Panel:WindowsPanel.Network),
        new(Network,"Network reset, IPv6 and Teredo","Use Advanced network settings for reset options. Keep protocol defaults for gaming and VPN compatibility. HomeGroup and Wi-Fi Sense controls vary by Windows version.","network"),
        new(Network,"Cloudflare","Standard  1.1.1.1  /  1.0.0.1\nMalware  1.1.1.2  /  1.0.0.2\nFamily  1.1.1.3  /  1.0.0.3"),
        new(Network,"Google, Quad9 and OpenDNS","Google  8.8.8.8  /  8.8.4.4\nQuad9  9.9.9.9  /  149.112.112.112\nOpenDNS  208.67.222.222  /  208.67.220.220"),
        new(Network,"AdGuard DNS","Standard  94.140.14.14  /  94.140.15.15\nFamily  94.140.14.15  /  94.140.15.16")
    ];

    public static IEnumerable<ToolGuide> Find(string query) => Items.Where(i =>
        (i.Group + " " + i.Title + " " + i.Detail).Contains(query.Trim(),StringComparison.OrdinalIgnoreCase));
}
