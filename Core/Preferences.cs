using System.Collections.Immutable;

namespace DaDebloater11;

public enum Preference { TaskView, MenuAnimation, ComboAnimation, SmoothLists, TaskbarCenter, TaskbarFlash, ShowDesktop, Tooltips, ClientAnimations, DragContents, GameMode,
    Recommendations, Tips, Welcome, StartSuggestions, SuggestedApps, ExplorerPromos, SettingsOffers, LockScreenTips, SystemSuggestions,
    IntroTips, ManufacturerApps, PromotedInstalls, MoreOffers, Transparency, HideExtensions, HideHiddenFiles,
    LightApps, LightShell, ReplayCapture, StorageAutomation, WindowSnap, PointerAcceleration, AutoHideScrollbars, HideEndTask,
    AdvertisingId, TailoredOffers, TrackLaunches, TrackDocuments, RecentFiles, FrequentFolders }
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
        new(Preference.Recommendations,"Start recommendations","Hide suggestions for tips, shortcuts and apps. Existing apps stay installed."),
        new(Preference.Tips,"Windows tips","Reduce Windows feature suggestions. You may miss helpful shortcuts."),
        new(Preference.Welcome,"Welcome after updates","Skip promotional welcome screens after updates."),
        new(Preference.StartSuggestions,"Suggested apps in Start","Reduce occasional app suggestions on builds that honor this preference."),
        new(Preference.SystemSuggestions,"Start promotions","Reduce suggested content in the Start pane where supported."),
        new(Preference.SettingsOffers,"Offers in Settings","Hide suggested content where supported."),
        new(Preference.LockScreenTips,"Lock screen tips","Reduce tips shown over the lock screen background."),
        new(Preference.SuggestedApps,"Automatic suggested apps","Limit silent installation of promoted apps. Does not remove existing packages or block Windows Update."),
        new(Preference.ExplorerPromos,"Explorer sync notices","Hide sync provider notices. You may miss useful account reminders."),
        new(Preference.AdvertisingId,"Advertising ID","Limits use of the Windows advertising ID. Undo restores the preference, not the original identifier."),
        new(Preference.TailoredOffers,"Diagnostic-based offers","Reduce personalized offers where Windows honors this preference. Required diagnostics continue."),
        new(Preference.TrackLaunches,"App launch tracking","Stop using launch history for Start and search suggestions. Rankings may change."),
        new(Preference.TrackDocuments,"Recent document tracking","Affects Start and jump lists. Cleared history cannot be restored by Undo."),
        new(Preference.RecentFiles,"Explorer recent files","Hide recent files in File Explorer Home. Actual files stay on disk."),
        new(Preference.FrequentFolders,"Explorer frequent folders","Hide frequently used folders in File Explorer Home. Pinned folders stay available."),
        new(Preference.AutoHideScrollbars,"Auto-hide scrollbars","Off keeps scrollbars visible in apps that respect the Windows setting."),
        new(Preference.HideEndTask,"Hide taskbar End task","Off adds End task to the taskbar menu on supported builds. Using it can discard unsaved work."),
        new(Preference.WindowSnap,"Snap windows","Off disables automatic window arrangement when dragging to an edge."),
        new(Preference.PointerAcceleration,"Mouse acceleration","Off changes how the pointer responds to fast movement. Raw-input games may ignore it."),
        new(Preference.IntroTips,"Feature introductions","Reduce tips shown when you first use Windows features."),
        new(Preference.ManufacturerApps,"Suggested manufacturer apps","Limit automatic OEM suggestions where Windows honors this setting. Existing drivers stay installed."),
        new(Preference.PromotedInstalls,"Promoted app delivery","Limit automatic delivery of promoted apps. Existing apps stay installed."),
        new(Preference.MoreOffers,"Additional Settings suggestions","Reduce promotional suggestions on supported Settings pages."),
        new(Preference.ReplayCapture,"Background game recording","Off stops recording recent gameplay for instant replays. Manual recordings remain available."),
        new(Preference.StorageAutomation,"Storage Sense","Off stops automatic storage cleanup. Monitor free space yourself."),
        new(Preference.Transparency,"Transparency effects","Off makes Windows surfaces opaque."),
        new(Preference.HideExtensions,"Hide known file extensions","Off shows file extensions, including executable types."),
        new(Preference.HideHiddenFiles,"Hide hidden files","Off shows hidden files. Protected operating system files stay protected."),
        new(Preference.LightApps,"Light app colors","Off requests dark mode in supported apps."),
        new(Preference.LightShell,"Light Windows colors","Off requests dark mode for Start and the taskbar."),
        new(Preference.TaskView,"Task View button","Hide the taskbar shortcut. Win+Tab still works. Sign out and back in if the taskbar hasn’t refreshed."),
        new(Preference.MenuAnimation,"Menu animations","Remove transitions when supported Windows menus open."),
        new(Preference.ComboAnimation,"Drop-down animations","Remove the sliding effect on classic combo boxes."),
        new(Preference.SmoothLists,"Smooth list scrolling","Use immediate scrolling in classic lists. Motion may feel more abrupt."),
        new(Preference.TaskbarCenter,"Centered taskbar icons","Off aligns icons to the left. Sign out and back in if needed."),
        new(Preference.TaskbarFlash,"Taskbar flashing","Off reduces distractions but can make urgent app requests easier to miss. Sign out if needed."),
        new(Preference.ShowDesktop,"Show desktop corner","Off avoids accidental clicks at the far end of the taskbar. Win+D still works. Sign out if needed."),
        new(Preference.Tooltips,"Tooltip animations","Off removes transitions for supported tooltips. The tips themselves remain available."),
        new(Preference.ClientAnimations,"Animations inside windows","Off reduces motion in apps that respect the Windows animation preference. On can increase motion."),
        new(Preference.DragContents,"Show contents while dragging","Off uses a window outline where supported. This may help on slower displays.")
    ];

    public static bool Personalization(Preference id) => id is Preference.LightShell or Preference.LightApps or
        Preference.HideExtensions or Preference.HideHiddenFiles or Preference.GameMode or Preference.PointerAcceleration or
        Preference.AutoHideScrollbars or Preference.Recommendations or Preference.TaskbarCenter or Preference.TaskView or Preference.WindowSnap;

    public static string Rating(Preference id) => id switch
    {
        Preference.SuggestedApps => "High impact · Moderate risk",
        Preference.TaskbarFlash or Preference.ExplorerPromos or Preference.ClientAnimations or Preference.DragContents
            or Preference.StorageAutomation or Preference.ReplayCapture or Preference.HideHiddenFiles or Preference.PromotedInstalls
            or Preference.AdvertisingId or Preference.TrackDocuments or Preference.TrackLaunches
            or Preference.WindowSnap or Preference.PointerAcceleration or Preference.HideEndTask
            => "Medium impact · Moderate risk",
        Preference.TaskView or Preference.TaskbarCenter or Preference.ShowDesktop or Preference.GameMode
            or Preference.StartSuggestions or Preference.SettingsOffers or Preference.SystemSuggestions
            => "Medium impact · Low risk",
        _ => "Light impact · Low risk"
    };

    public static bool SupportsDefault(Preference id) => id is Preference.TaskView or Preference.TaskbarCenter
        or Preference.TaskbarFlash or Preference.ShowDesktop or Preference.GameMode or Preference.Recommendations or Preference.Tips
        or Preference.Welcome or Preference.StartSuggestions or Preference.SuggestedApps or Preference.ExplorerPromos
        or Preference.SettingsOffers or Preference.LockScreenTips or Preference.SystemSuggestions
        or Preference.IntroTips or Preference.ManufacturerApps or Preference.PromotedInstalls or Preference.MoreOffers
        or Preference.Transparency or Preference.HideExtensions or Preference.HideHiddenFiles or Preference.LightApps
        or Preference.LightShell or Preference.ReplayCapture or Preference.StorageAutomation or Preference.AutoHideScrollbars or Preference.HideEndTask
        or Preference.AdvertisingId or Preference.TailoredOffers or Preference.TrackLaunches or Preference.TrackDocuments
        or Preference.RecentFiles or Preference.FrequentFolders;

    public static Change Preview(IPreferenceStore store, Preference id)
    {
        if (!Enum.IsDefined(id) || (id!=Preference.GameMode && !Options.Any(x => x.Id == id))) throw new ArgumentOutOfRangeException(nameof(id));
        bool Valid(Choice value) => value is Choice.On or Choice.Off || (SupportsDefault(id) && value == Choice.Default);
        var current = store.Read(id);
        if (!Valid(current)) throw new InvalidDataException("Unknown preference value.");
        var saved = store.Backup(id);
        Choice Toggle(Choice from) => from==Choice.Off || (from==Choice.Default && id==Preference.GameMode) ? Choice.On : Choice.Off;
        if (saved == null) return new(id,current,Toggle(current),false,false);
        if (!Valid(saved.Original) || saved.Applied != Toggle(saved.Original))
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
