using System.Collections.Immutable;

namespace DaDebloater11;

public enum GameProfile : byte { Focus, LowMotion, Light, Medium, Heavy }
public sealed record GameBackup(GameProfile Profile, ImmutableArray<Choice> Originals, ulong? Selection = null);
public sealed record GamePlan(GameBackup Backup, ImmutableArray<Change> Changes, bool Undo)
{
    public bool CanCommit => Undo || Changes.Any(c => c.From != c.To);
    public bool Matches(GamePlan other) => Undo == other.Undo && GameProfiles.Same(Backup, other.Backup)
        && Changes.SequenceEqual(other.Changes);
}

public interface IGameStore : IPreferenceStore
{
    GameBackup? LoadProfile();
    void SaveProfile(GameBackup? backup);
}

public static class GameProfiles
{
    public static bool Debloating(GameProfile profile) => profile is GameProfile.Light or GameProfile.Medium or GameProfile.Heavy;
    public static string Label(Preference id) => id switch
    {
        Preference.Recommendations => "Start recommendations",
        Preference.Tips => "Windows tips and suggestions",
        Preference.Welcome => "Welcome screen after updates",
        Preference.StartSuggestions => "Suggested apps in Start",
        Preference.SystemSuggestions => "Start promotional suggestions",
        Preference.SuggestedApps => "Silent installation of suggested apps",
        Preference.SettingsOffers => "Suggested content in Settings",
        Preference.ExplorerPromos => "File Explorer sync provider notices",
        Preference.LockScreenTips => "Lock screen tips",
        Preference.GameMode => "Game Mode",
        _ => Preferences.Options.Single(o => o.Id == id).Title
    };

    // Order is part of the v1 backup format. Targets always come from this table.
    public static ImmutableArray<Preference> Keys(GameProfile profile) => profile switch
    {
        GameProfile.Light => [Preference.Recommendations, Preference.Tips, Preference.Welcome],
        GameProfile.Medium => [.. Keys(GameProfile.Light), Preference.StartSuggestions, Preference.SystemSuggestions,
            Preference.SettingsOffers, Preference.LockScreenTips, Preference.SuggestedApps],
        GameProfile.Heavy => [.. Keys(GameProfile.Medium), Preference.ExplorerPromos, Preference.TaskView,
            Preference.TaskbarFlash, Preference.ShowDesktop, Preference.ClientAnimations, Preference.MenuAnimation,
            Preference.ComboAnimation, Preference.SmoothLists, Preference.Tooltips, Preference.DragContents],
        GameProfile.Focus => [Preference.GameMode, Preference.TaskbarFlash, Preference.ShowDesktop],
        GameProfile.LowMotion => [Preference.GameMode, Preference.MenuAnimation, Preference.ComboAnimation, Preference.ClientAnimations],
        _ => throw new InvalidDataException("Unknown profile.")
    };

    public static Choice Target(Preference key) => key == Preference.GameMode ? Choice.On : Choice.Off;

    internal static bool Same(GameBackup a, GameBackup? b) => b != null && a.Profile == b.Profile && a.Selection == b.Selection &&
        !a.Originals.IsDefault && !b.Originals.IsDefault && a.Originals.SequenceEqual(b.Originals);

    static void Validate(Preference key, Choice value)
    {
        if (!Enum.IsDefined(value) || value == Choice.Default && !Preferences.SupportsDefault(key))
            throw new InvalidDataException("Invalid profile value.");
    }

    public static GamePlan Preview(IGameStore store, GameProfile selection, ulong? mask = null)
    {
        var saved = store.LoadProfile();
        var profile = saved?.Profile ?? selection;
        if (saved != null) mask = saved.Selection;
        var keys = PresetSelection.Resolve(profile,mask);
        if (saved != null && (saved.Originals.IsDefault || saved.Originals.Length != keys.Length))
            throw new InvalidDataException("Invalid profile record.");
        var changes = ImmutableArray.CreateBuilder<Change>();
        for (int i = 0; i < keys.Length; i++)
        {
            var key = keys[i];
            if (store.Backup(key) != null) throw new InvalidOperationException("Undo your own changes in Basic settings first.");
            var current = store.Read(key);
            var original = saved?.Originals[i] ?? current;
            Validate(key, current);
            Validate(key, original);
            if (saved != null && original == Target(key)) continue; // never owned
            if (current != original && current != Target(key))
                throw new InvalidOperationException($"{key} changed elsewhere. Undo blocked.");
            changes.Add(new(key, current, saved == null ? Target(key) : original, saved != null,
                saved != null && current == original));
        }
        if (saved != null && changes.Count == 0) throw new InvalidDataException("Empty recovery record.");
        return new(saved ?? new(profile, [.. changes.Select(c => c.From)], mask), changes.ToImmutable(), saved != null);
    }

    static void Verify(IGameStore store, GameBackup backup)
    {
        if (!Same(backup, store.LoadProfile())) throw new IOException("Recovery record changed.");
    }

    static void Clear(IGameStore store, GameBackup backup)
    {
        Verify(store, backup);
        store.SaveProfile(null);
        if (store.LoadProfile() != null) throw new IOException("Recovery record retained.");
    }

    // Caller holds the same lock as single-preference writes. Never resume an apply on startup.
    public static void Commit(IGameStore store, GamePlan approved)
    {
        var backup = approved.Backup;
        var plan = Preview(store, backup.Profile, backup.Selection);
        if (!plan.CanCommit || !plan.Matches(approved)) throw new InvalidOperationException("Review the current profile again.");
        if (!plan.Undo) store.SaveProfile(backup);
        Verify(store, backup);
        var attempted = new Stack<Change>();
        try
        {
            foreach (var c in plan.Undo ? plan.Changes.Reverse() : plan.Changes)
            {
                Verify(store, backup);
                if (store.Read(c.Id) != c.From) throw new InvalidOperationException("Preference drift detected.");
                if (c.From == c.To) continue;
                attempted.Push(c);
                store.Write(c.Id, c.To);
                if (store.Read(c.Id) != c.To) throw new IOException("Profile readback failed.");
            }
            if (plan.Changes.Any(c => store.Read(c.Id) != c.To)) throw new IOException("Final profile verification failed.");
            if (plan.Undo) Clear(store, backup);
        }
        catch (Exception ex) when (!plan.Undo && ex is not OutOfMemoryException)
        {
            // Recover only attempted writes that still match our target. Preserve uncertain records for Undo.
            foreach (var c in attempted)
            {
                Verify(store, backup);
                if (store.Read(c.Id) == c.To) store.Write(c.Id, c.From);
            }
            if (plan.Changes.All(c => store.Read(c.Id) == c.From)) Clear(store, backup);
            throw;
        }
    }
}
