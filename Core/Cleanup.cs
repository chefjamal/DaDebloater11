using System.Collections.Immutable;

namespace DaDebloater11;

public enum CleanupTarget { Apps, Startup, Offers, Tracking, Leftovers, Space }

// One checked point of the cleanup page. Amount is what the check counted, or null when Windows did not answer.
public sealed record CleanupPoint(CleanupTarget Target, long? Amount)
{
    // Less than this is not worth a trip to the Storage page.
    public const long EnoughSpace = 500L * 1024 * 1024;
    public bool Done => Amount is { } n && (Target == CleanupTarget.Space ? n < EnoughSpace : n == 0);
    static string Count(long n, string one, string many) => n == 1 ? "1 " + one : $"{n} {many}";
    public string Title => Target switch
    {
        CleanupTarget.Apps => "Apps you may not need",
        CleanupTarget.Startup => "Apps that start with Windows",
        CleanupTarget.Offers => "Ads, tips and suggestions",
        CleanupTarget.Tracking => "Tracking of what you do",
        CleanupTarget.Leftovers => "Leftovers and extras",
        _ => "Temporary files and Recycle Bin"
    };
    public string Found => (Target, Amount) switch
    {
        (_, null) => "This could not be checked.",
        (CleanupTarget.Apps, 0) => "None of the extra apps is installed.",
        (CleanupTarget.Apps, { } n) => Count(n, "app that came with Windows can", "apps that came with Windows can") + " be removed.",
        (CleanupTarget.Startup, 0) => "Nothing starts when you sign in.",
        (CleanupTarget.Startup, { } n) => Count(n, "app starts", "apps start") + " when you sign in. Fewer means a faster start.",
        (CleanupTarget.Offers, 0) => "Windows shows no ads or tips that this app knows.",
        (CleanupTarget.Offers, { } n) => Count(n, "place", "places") + " where Windows still shows them.",
        (CleanupTarget.Tracking, 0) => "The advertising ID and activity tracking are off.",
        (CleanupTarget.Tracking, { } n) => Count(n, "setting still lets", "settings still let") + " Windows or apps follow what you do.",
        (CleanupTarget.Leftovers, 0) => "No trials, returned apps or old folders were found.",
        (CleanupTarget.Leftovers, { } n) => Count(n, "trial, returned app or old folder", "trials, returned apps or old folders") + " to look at.",
        (_, < EnoughSpace) => "Almost nothing to free up.",
        (_, { } n) => $"About {n / 1073741824d:F1} GB can be freed."
    };
    public string Button => Target switch
    {
        CleanupTarget.Apps => "Choose apps", CleanupTarget.Startup => "Choose startup", CleanupTarget.Leftovers => "Show list",
        CleanupTarget.Space => "Open Storage", _ => "Turn off"
    };
}

public static class Cleanup
{
    public const string StoragePage = "ms-settings:storagesense";
    public static ImmutableArray<CleanupTarget> Targets { get; } = [.. Enum.GetValues<CleanupTarget>()];
    public static bool Available(Snapshot? snapshot, DateOnly today) =>
        snapshot is { Managed: false } && Planner.Supported(snapshot, today);
}
