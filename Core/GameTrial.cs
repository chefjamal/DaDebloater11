using System.Collections.Immutable;

namespace DaDebloater11;

public sealed record WorkloadGroup(string Category, int Count, double CpuPercent);

public static class WorkloadDetection
{
    static string? Category(string name) => name.ToLowerInvariant() switch
    {
        "chrome" or "firefox" or "msedge" or "brave" or "opera" or "vivaldi" => "Browsers",
        "obs64" or "obs32" or "streamlabs desktop" or "gamebar" or "gamebarftserver" => "Capture & overlays",
        "steam" or "steamwebhelper" or "epicgameslauncher" or "epicwebhelper" or "battle.net" => "Launchers",
        "discord" or "slack" or "ms-teams" or "zoom" or "telegram" => "Chat & calls",
        "onedrive" or "dropbox" or "googledrivefs" => "File sync",
        _ => null
    };

    public static ImmutableArray<WorkloadGroup> Detect(IEnumerable<Activity> candidates) =>
        [.. candidates.Where(x => double.IsFinite(x.CpuPercent) && x.CpuPercent > 0)
            .GroupBy(x => Category(x.Process)).Where(g => g.Key != null)
            .Select(g => new WorkloadGroup(g.Key!, g.Count(), g.Sum(x => x.CpuPercent)))
            .OrderByDescending(x => x.CpuPercent)];
}

// Profile samples are isolated from the free-form Performance and PresentMon histories.
public sealed class GameTrial
{
    readonly List<Run<SystemRun>> samples = [];
    GameBackup? baseline;
    public int Before => samples.Count(x => !x.After);
    public int After => samples.Count - Before;
    public Metric[] Results => Compare.SystemLoad([.. samples]);
    public SystemRun? Latest => samples.LastOrDefault()?.Data;
    public GameProfile? Profile => baseline?.Profile;

    public void Check(GamePlan plan)
    {
        if (samples.Count >= 40) throw new InvalidOperationException("Reset the trial after 40 samples.");
        if (plan.Undo && (baseline == null || plan.Changes.Any(x => x.AlreadyRestored)))
            throw new InvalidOperationException("Undo the profile and record a baseline first.");
        if (baseline != null && !GameProfiles.Same(baseline, plan.Backup))
            throw new InvalidOperationException("Settings or profile changed. Reset this trial to start another.");
        if (!plan.CanCommit) throw new InvalidOperationException("This profile already matches your settings.");
    }

    public void Record(GamePlan start, GamePlan finish, SystemRun result)
    {
        Check(start);
        if (!start.Matches(finish) || result.Readings.Length != 10)
            throw new InvalidOperationException("Settings changed or sample incomplete. Run discarded.");
        baseline ??= start.Backup;
        samples.Add(new(DateTimeOffset.Now, start.Undo, start.Backup.Profile.ToString(), "Unspecified", result));
    }

    public void Clear()
    {
        samples.Clear();
        baseline = null;
    }
}
