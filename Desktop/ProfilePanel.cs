using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class PerformancePanel
{
    GameProfile selected;
    GamePlan? preview;
    bool Eligible => Window.GetWindow(this)?.DataContext is Dashboard { Ready: true, Tools.Personal: true, Tools.Ready: true }
        && PersonalSettings.IsPortable;

    static string Title(GameProfile p) => p == GameProfile.Focus ? "Focused play" : "Low motion";
    static string Setting(Preference id) => id == Preference.GameMode ? "Game Mode" :
        Preferences.Options.Single(o => o.Id == id).Title;

    void LoadProfile()
    {
        preview = null;
        GameConfirmation.Visibility = Visibility.Collapsed;
        ProfileActions.Visibility = Visibility.Collapsed;
        FocusProfile.IsEnabled = MotionProfile.IsEnabled = false;
        ProfileValues.Text = "";
        ProfileTitle.Text = "Profiles unavailable";
        ProfileDescription.Text = "Finish the scan and refresh settings in the portable app on a supported, unmanaged Windows PC.";
        var trial = Model.Trial;
        TrialCount.Text = trial.Profile is { } p ? $"{Title(p)}   ·   Before {trial.Before}   /   After {trial.After}" :
            "10-second activity test   ·   Optional";
        TrialResults.Visibility = trial.Latest == null ? Visibility.Collapsed : Visibility.Visible;
        if (!Eligible) return;
        try
        {
            var plan = PersonalSettings.InspectGame(selected);
            if (GameProfiles.Debloating(plan.Backup.Profile))
            {
                ProfileDescription.Text = "Undo your active debloat preset on Overview before applying a gaming profile.";
                return;
            }
            selected = plan.Backup.Profile;
            FocusProfile.IsEnabled = MotionProfile.IsEnabled = !plan.Undo;
            ProfileTitle.Text = Title(selected) + "   ·   Medium impact · " + (selected == GameProfile.Focus ? "Moderate risk" : "Low risk") + (plan.Undo ? "   ·   Saved profile, review Undo" : "   ·   Preview");
            ProfileDescription.Text = selected == GameProfile.Focus
                ? "Enable Game Mode and reduce taskbar distractions. You may miss urgent flashes. Taskbar changes can require signing out."
                : "Enable Game Mode and reduce menu, drop-down and in-app transitions. Supported apps may feel more abrupt.";
            ProfileValues.Text = string.Join("\n", plan.Changes.Select(c => $"{Setting(c.Id)}    {c.From}" +
                (c.From == c.To ? "  ·  unchanged" : $"  →  {c.To}")));
            if (!plan.CanCommit) ProfileValues.Text += "\nYour settings already match.";
            ProfileActions.Visibility = Visibility.Visible;
            ReviewProfile.IsEnabled = plan.CanCommit;
            ReviewProfile.Content = plan.Undo ? "Review undo" : "Review changes";
            TrialSample.Content = plan.Undo ? "Sample after" : "Sample before";
            TrialSample.IsEnabled = plan.CanCommit && (!plan.Undo || trial.Before > 0);
            preview = plan;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FocusProfile.IsEnabled = MotionProfile.IsEnabled = true;
            ProfileDescription.Text = ex is InvalidOperationException ? ex.Message :
                "Check your Windows preferences and saved profile. No changes were made by this review.";
        }
    }

    void SelectProfile(object sender, RoutedEventArgs e)
    {
        selected = sender == MotionProfile ? GameProfile.LowMotion : GameProfile.Focus;
        LoadProfile();
    }
    void RefreshProfile(object sender, RoutedEventArgs e) => LoadProfile();
    void ReviewGame(object sender, RoutedEventArgs e)
    {
        if (!Eligible || !Model.Ready || preview is not { CanCommit: true } plan) { LoadProfile(); return; }
        ProfileActions.Visibility = Visibility.Collapsed;
        GameConfirmation.Visibility = Visibility.Visible;
        ConfirmProfile.Content = plan.Undo ? "Confirm undo" : "Apply profile";
    }
    async void CommitGame(object sender, RoutedEventArgs e)
    {
        if (Eligible && Model.Ready && GameConfirmation.IsVisible && preview is { } plan)
        {
            preview = null;
            await Model.ChangeGame(plan);
        }
        LoadProfile();
    }
    async void SampleProfile(object sender, RoutedEventArgs e)
    {
        if (Eligible && Model.Ready && preview is { } plan)
            await Model.SampleGame(() => PersonalSettings.InspectGame(plan.Backup.Profile), plan.Undo);
        LoadProfile();
    }
    void ResetTrial(object sender, RoutedEventArgs e)
    {
        if (!Model.Ready) return;
        Model.Trial.Clear();
        LoadProfile();
    }
}
