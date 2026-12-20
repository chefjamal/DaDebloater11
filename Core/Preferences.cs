using System.Collections.Immutable;

namespace DaDebloater11;

public enum Preference { TaskView, MenuAnimation, ComboAnimation, SmoothLists }
public enum Choice : byte { Off, On, Default }
public sealed record Option(Preference Id, string Title, string Detail);
public sealed record SavedChoice(Choice Original, Choice Applied);
public sealed record Change(Preference Id, Choice From, Choice To, bool Undo, bool AlreadyRestored);

public interface IPreferenceStore
{
    Choice Read(Preference id);
    SavedChoice? Backup(Preference id);
    void Save(Preference id, SavedChoice? value);
    void Write(Preference id, Choice value);
}

public static class Preferences
{
    public static ImmutableArray<Option> Options { get; } =
    [
        new(Preference.TaskView,"Task View button","Hide the taskbar shortcut. Win+Tab still works. Sign out and back in if the taskbar hasn’t refreshed."),
        new(Preference.MenuAnimation,"Menu animations","Remove transitions when supported Windows menus open."),
        new(Preference.ComboAnimation,"Drop-down animations","Remove the sliding effect on classic combo boxes."),
        new(Preference.SmoothLists,"Smooth list scrolling","Use immediate scrolling in classic lists. Motion may feel more abrupt.")
    ];

    public static Change Preview(IPreferenceStore store, Preference id)
    {
        if (!Enum.IsDefined(id)) throw new ArgumentOutOfRangeException(nameof(id));
        bool Valid(Choice value) => value is Choice.On or Choice.Off || (id == Preference.TaskView && value == Choice.Default);
        var current = store.Read(id);
        if (!Valid(current)) throw new InvalidDataException("Unknown preference value.");
        var saved = store.Backup(id);
        if (saved == null) return new(id,current,current == Choice.Off ? Choice.On : Choice.Off,false,false);
        if (!Valid(saved.Original) || saved.Applied != (saved.Original == Choice.Off ? Choice.On : Choice.Off))
            throw new InvalidDataException("Invalid preference backup.");
        if (current != saved.Applied && current != saved.Original)
            throw new InvalidOperationException("The setting changed elsewhere. Undo is blocked.");
        return new(id,current,saved.Original,true,current == saved.Original);
    }

    // Caller holds the per-user lock. Never reapply a pending intent on startup.
    public static void Commit(IPreferenceStore store, Change approved)
    {
        var id = approved.Id;
        if (Preview(store,id) != approved) throw new InvalidOperationException("Preview changed. Review again.");
        if (!approved.Undo)
        {
            var backup = new SavedChoice(approved.From, approved.To);
            store.Save(id, backup);
            if (store.Backup(id) != backup) throw new IOException("Backup verification failed.");
        }
        if (store.Read(id) != approved.From) throw new InvalidOperationException("Preference drift detected.");
        if (!approved.AlreadyRestored) store.Write(id,approved.To);
        if (store.Read(id) != approved.To) throw new IOException("Readback failed. Backup retained.");
        if (approved.Undo)
        {
            store.Save(id,null);
            if (store.Backup(id) != null) throw new IOException("Backup cleanup failed.");
        }
    }
}
