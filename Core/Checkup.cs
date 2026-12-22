using System.Collections.Immutable;

namespace DaDebloater11;

public enum PrivacyTopic { Advertising, Diagnostics, Suggestions, Notifications, Activity, Camera, Microphone, Location, Speech, Typing, Account }
public sealed record PrivacyControl(PrivacyTopic Topic, string Name, string State, string Advice, bool Locked)
{
    // Which apps asked for it. Null for topics where Windows keeps no such list.
    public ImmutableArray<AppUse>? Uses { get; init; }
    public bool CanReview => !Locked;
    public string Destination => Topic switch
    {
        PrivacyTopic.Advertising => "ms-settings:privacy-general",
        PrivacyTopic.Diagnostics => "ms-settings:privacy-feedback",
        PrivacyTopic.Suggestions => "ms-settings:personalization-start",
        PrivacyTopic.Notifications => "ms-settings:notifications",
        PrivacyTopic.Activity => "ms-settings:privacy-activityhistory",
        PrivacyTopic.Camera => "ms-settings:privacy-webcam",
        PrivacyTopic.Microphone => "ms-settings:privacy-microphone",
        PrivacyTopic.Location => "ms-settings:privacy-location",
        PrivacyTopic.Speech => "ms-settings:privacy-speech",
        PrivacyTopic.Typing => "ms-settings:privacy-speechtyping",
        PrivacyTopic.Account => "ms-settings:privacy-accountinfo",
        _ => throw new ArgumentOutOfRangeException()
    };
}

public enum RepairKind : byte { ImageScan = 1, ImageRepair, FileCheck, FileRepair }
public sealed record RepairGuide(RepairKind Kind, string Title, string Purpose, string Limits, bool ChangesFiles);
public sealed record Health(bool? Reboot, bool? OnAc, double? FreePercent, ImmutableArray<Fact> Findings);

public static class RepairPolicy
{
    public static readonly ImmutableArray<RepairGuide> Guides = [
        new(RepairKind.ImageScan,"DISM · Scan image","Check the Windows component store for corruption. This can take several minutes.","Requires administrator access and writes diagnostic logs. No repair is requested.",false),
        new(RepairKind.ImageRepair,"DISM · Repair image","Perform a fresh scan. Repair only if DISM reports repairable corruption, then rescan.","Local sources only. Missing files may require official Windows installation media. Component changes cannot be individually undone.",true),
        new(RepairKind.FileCheck,"SFC · Verify files","Verify protected Windows files without requesting replacement.","Review the result and CBS log. Exit codes alone do not prove file integrity.",false),
        new(RepairKind.FileRepair,"SFC · Repair files","Verify protected files first. Proceed only after reviewing evidence of damage and checking the component store.","Windows may replace protected files. Review CBS after a second verification. Individual changes cannot be undone.",true)];
    public static RepairGuide Guide(RepairKind kind) => Guides.Single(x => x.Kind == kind);
    public static string? Block(Snapshot? pc, Health? health, DateOnly today)
    {
        if (pc == null || health == null) return "Run the local health check first.";
        if (!Planner.Supported(pc, today) || pc.Managed != false) return "Unsupported or potentially managed device. Contact the administrator.";
        if (health.Reboot != false) return health.Reboot == true ? "Restart pending. Save work and restart before servicing." : "Reboot status unavailable.";
        if (health.OnAc != true) return "Confirm AC power before servicing.";
        if (health.FreePercent is not (>= 10 and <= 100)) return "Confirm at least 10% available system drive space before servicing.";
        return null;
    }
}

public interface ICheckup
{
    Task<ImmutableArray<PrivacyControl>> PrivacyAsync(CancellationToken stop);
    Task<ImmutableArray<Adapter>> AdaptersAsync(CancellationToken stop);
    Task<Health> HealthAsync(CancellationToken stop);
    Task<string> CachedUpdatesAsync(CancellationToken stop);
}
