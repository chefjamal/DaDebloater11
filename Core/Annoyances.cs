using System.Collections.Immutable;

namespace DaDebloater11;

// Small interruptions that All tweaks can stop, named after the interruption so that Off means it is gone.
// Every one is a low-risk tweak of this account only and keeps the Undo of that tweak.
public sealed record Annoyance(string Key,string Title,string Detail)
{
    public Tweak Tweak => TweakCatalog.Items.Single(t=>t.Key==Key);

    public static ImmutableArray<Annoyance> Items { get; } =
    [
        new("BingSearch","Web results in Start search","Off keeps the search to your files, apps and settings."),
        new("StoreSearch","Store suggestions in search","Off stops the search from offering apps to install."),
        new("StartNoFiles","Suggested files in Start","Off hides them. Your files stay where they are."),
        new("CopilotNudges","Copilot prompts on the taskbar","Off hides the invitations to try Copilot."),
        new("CopilotButtons","Copilot and Recall buttons","Off hides the promoted buttons. Installed apps stay."),
        new("Feedback","Feedback requests","Off stops Windows from asking how it is doing."),
        new("NewOutlook","Automatic move to the new Outlook","Off keeps classic Outlook."),
        new("GameBarTips","Game Bar tips","Off hides the panel that opens with a game."),
        new("DropTray","Share panel while dragging files","Off hides the panel that drops from the top of the screen."),
        new("SuggestedActions","Pop-up when you copy a date or number","Off stops the offer to call or make an appointment."),
        new("FilterKeys","Filter Keys question","Off stops the question after holding the right Shift key."),
        new("ToggleKeys","Toggle Keys question","Off stops the question after holding Num Lock."),
        new("MouseKeys","Mouse Keys question","Off stops the question after Alt+Shift+Num Lock."),
        new("AccessSounds","Beeps of accessibility shortcuts","Off makes them silent. The shortcuts still work."),
        new("NoShake","Shake a window to minimize the others","Off prevents it from happening by accident."),
        new("Ducking","Quieter music and games during calls","Off keeps every sound at its own volume."),
        new("TaskbarShare","Share this window button","Off removes the Teams button from taskbar previews.")
    ];
}
