using System.Collections.Immutable;

namespace DaDebloater11;

public enum CleanupTarget { Optional, Installed, Startup, Background, Start, Notifications, Widgets, LockScreen, Privacy, Delivery }

public sealed record CleanupStep(CleanupTarget Target, string Group, string Title, string Instructions, string Tradeoff)
{
    public string Button => Target switch
    {
        CleanupTarget.Optional => "Review apps",
        CleanupTarget.Privacy => "Review privacy",
        _ => "Open settings"
    };
}

public static class Cleanup
{
    public static ImmutableArray<CleanupStep> Steps { get; } =
    [
        new(CleanupTarget.Optional, "Apps", "Find optional apps",
            "Filter the scan to eligible current-user packages. Select an app to preview its scope and dependencies.",
            "Selections only build a review plan. Keep apps with local data you still need."),
        new(CleanupTarget.Installed, "Apps", "Uninstall an unused app",
            "After reviewing the app, match its name and publisher in Installed apps. Use its menu to uninstall only if you have a backup and reinstall source.",
            "Uninstalling can erase local data. Reinstalling may not bring it back."),
        new(CleanupTarget.Startup, "Apps", "Reduce sign-in load",
            "Turn off automatic launch for an unused launcher. Sign in again to check the effect.",
            "Keep security, accessibility, input and sync tools you rely on. Turn the same switch back on to restore startup."),
        new(CleanupTarget.Background, "Apps", "Limit background activity",
            "In Installed apps, open Advanced options for a supported app. Under Background apps permissions, choose Never if you only use it in the foreground.",
            "This can delay alerts or sync. Restore the previous option if needed. Many desktop apps manage this themselves."),
        new(CleanupTarget.Start, "Suggestions", "Reduce Start recommendations",
            "Turn off recommendations for tips, shortcuts and new apps if offered. Leave recent files on if you use them.",
            "You may see fewer suggestions. Restore the same switch to bring them back."),
        new(CleanupTarget.Notifications, "Suggestions", "Quiet Windows tips",
            "Under Additional settings, review welcome experiences, setup suggestions and tips individually.",
            "Keep security alerts enabled. Re-enable individual tips here if you miss them."),
        new(CleanupTarget.Widgets, "Suggestions", "Hide taskbar Widgets",
            "Under Taskbar items, switch Widgets off if you do not use the feed.",
            "This hides the button. Turn it back on here. No performance gain is assumed."),
        new(CleanupTarget.LockScreen, "Suggestions", "Simplify the lock screen",
            "Choose a picture instead of Spotlight and review the tips option where available.",
            "Select Spotlight again to restore rotating pictures."),
        new(CleanupTarget.Privacy, "Privacy & bandwidth", "Review personalization",
            "Review advertising ID, tailored offers, optional diagnostic data and location on the Privacy page.",
            "Check app permissions individually. Keep access for maps or other features you use."),
        new(CleanupTarget.Delivery, "Privacy & bandwidth", "Control update sharing",
            "In Delivery Optimization, review downloads from other PCs. Choose local network only or turn peer sharing off.",
            "This can increase internet downloads on multi-PC networks. Restore your prior sharing option here. Windows Update stays enabled.")
    ];

    public static bool Available(Snapshot? snapshot, DateOnly today) =>
        snapshot is { Managed: false } && Planner.Supported(snapshot, today);

    public static string? Destination(CleanupTarget target) => target switch
    {
        CleanupTarget.Installed or CleanupTarget.Background => "ms-settings:appsfeatures",
        CleanupTarget.Startup => "ms-settings:startupapps",
        CleanupTarget.Start => "ms-settings:personalization-start",
        CleanupTarget.Notifications => "ms-settings:notifications",
        CleanupTarget.Widgets => "ms-settings:taskbar",
        CleanupTarget.LockScreen => "ms-settings:lockscreen",
        CleanupTarget.Delivery => "ms-settings:delivery-optimization",
        _ => null
    };
}
