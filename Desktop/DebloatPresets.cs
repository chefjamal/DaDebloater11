using System.Windows;

namespace DaDebloater11;

public partial class MainWindow
{
    GameProfile preset = GameProfile.Light;
    GamePlan? approvedPreset;
    bool runningPreset;

    void SelectPreset(object sender, RoutedEventArgs e)
    {
        preset = sender == HeavyPreset ? GameProfile.Heavy : sender == MediumPreset ? GameProfile.Medium : GameProfile.Light;
        ShowPreset();
    }
    void RefreshPreset(object sender, RoutedEventArgs e) => ShowPreset();
    void OpenApps(object sender, RoutedEventArgs e)
    {
        model.Apps.Group = "Optional";
        model.Apps.Query = "";
        InventoryPanel.SelectedIndex = 0;
        Nav.SelectedItem = DebloatPage;
    }
    void OpenInstaller(object sender, RoutedEventArgs e) => Nav.SelectedItem = InstallPage;
    void OpenPreferences(object sender, RoutedEventArgs e) => Nav.SelectedItem = OptimizePage;

    void ShowPreset()
    {
        if (runningPreset) return;
        approvedPreset = null;
        Presets.IsEnabled = true;
        ApplyPreset.IsEnabled = false;
        ApplyPreset.Content = "Apply preset";
        PresetResult.Text = "";
        PresetTitle.Text = $"{preset} Debloat";
        PresetChanges.ItemsSource = GameProfiles.Keys(preset).Select(id =>
            new Fact(GameProfiles.Label(id), Preferences.Rating(id)));
        PresetHint.Text = "Requires a completed scan in the portable app on a supported, unmanaged PC.";
        if (!model.Ready || !model.Tools.Personal || !PersonalSettings.IsPortable) return;
        try
        {
            var plan = PersonalSettings.InspectGame(preset);
            if (!GameProfiles.Debloating(plan.Backup.Profile))
            {
                PresetHint.Text = "Undo the active gaming profile in Gaming first.";
                return;
            }
            preset = plan.Backup.Profile;
            Presets.IsEnabled = !plan.Undo;
            int count = plan.Changes.Count(x => x.From != x.To);
            PresetTitle.Text = $"{preset} Debloat   ·   {count} changes" + (plan.Undo ? " to restore" : "");
            PresetHint.Text = plan.Undo ? "Restore saved settings for your account. Undo before changing presets." :
                "Applies to your account with one local Undo backup. Installed apps stay in place. " + (preset switch
                {
                    GameProfile.Light => "You may miss Windows tips.",
                    GameProfile.Medium => "Also limits automatic suggested apps and promotional content.",
                    _ => "Also hides Task View and reduces animations. Taskbar alerts and sync notices may be missed."
                });
            PresetChanges.ItemsSource = plan.Changes.Select(x => new Fact(GameProfiles.Label(x.Id),
                $"{x.From} → {x.To}    ·    " + (x.From == x.To ? "Unchanged" : Preferences.Rating(x.Id))));
            ApplyPreset.Content = plan.Undo ? "Undo preset" : $"Apply {preset} Debloat";
            ApplyPreset.IsEnabled = plan.CanCommit;
            approvedPreset = plan;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetHint.Text = ex is InvalidOperationException ? ex.Message : "Unavailable. Check your settings and recovery record.";
        }
    }

    async void RunPreset(object sender, RoutedEventArgs e)
    {
        if (runningPreset || approvedPreset is not { CanCommit:true } plan || !model.Ready || !model.Tools.Personal ||
            model.Tools.Busy || model.Lab.Busy || Nav.SelectedItem != OverviewPage) return;
        runningPreset = true;
        ApplyPreset.IsEnabled = Presets.IsEnabled = Nav.IsEnabled = ScanButtons.IsEnabled = false;
        PresetResult.Text = "Checking settings…";
        try
        {
            await model.Lab.ChangeGame(plan);
        }
        finally
        {
            runningPreset = false;
            Nav.IsEnabled = true;
            ScanButtons.SetBinding(IsEnabledProperty, "Lab.Ready");
            ShowPreset();
            PresetResult.Text = model.Lab.Status;
        }
    }
}
