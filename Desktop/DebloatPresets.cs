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
    async void RefreshPreset(object sender, RoutedEventArgs e)
    {
        if (runningPreset) return;
        await model.Scan();
        ShowPreset();
    }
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
        KeepRows.Children.Clear();
        RecoveryRows.Children.Clear();
        RecoveryPanel.Visibility = UndoOnly.Visibility = Visibility.Collapsed;
        RemovalSummary.Text = "";
        KeepAll.IsEnabled = false;
        AppHint.Text = "Complete a supported personal scan to review apps.";
        Presets.IsEnabled = true;
        ApplyPreset.IsEnabled = false;
        ApplyPreset.Content = "Apply preset";
        PresetResult.Text = "";
        PresetTitle.Text = $"{preset} Debloat";
        PresetChanges.ItemsSource = GameProfiles.Keys(preset).Select(id =>
            new Fact(GameProfiles.Label(id), Preferences.Rating(id)));
        PresetHint.Text = "Requires a completed scan in the portable app on a supported, unmanaged PC.";
        if (!model.Ready || !model.Tools.Personal || !PersonalSettings.IsPortable) return;
        LoadRecovery();
        try
        {
            var plan = PersonalSettings.InspectGame(preset);
            if (!GameProfiles.Debloating(plan.Backup.Profile))
            {
                PresetHint.Text = "Undo the active gaming profile in Gaming before changing settings.";
                LoadChoices();
                return;
            }
            preset = plan.Backup.Profile;
            Presets.IsEnabled = !plan.Undo;
            int count = plan.Changes.Count(x => x.From != x.To);
            PresetTitle.Text = $"{preset} Debloat   ·   {count} changes" + (plan.Undo ? " to restore" : "");
            PresetHint.Text = plan.Undo ? "Settings saved. Undo before switching presets. Restore apps separately." :
                "Current account only. " + (preset switch
                {
                    GameProfile.Light => "You may miss Windows tips.",
                    GameProfile.Medium => "Also limits automatic suggested apps and promotional content.",
                    _ => "Also hides Task View and reduces animations. Taskbar alerts and sync notices may be missed."
                });
            PresetChanges.ItemsSource = plan.Changes.Select(x => new Fact(GameProfiles.Label(x.Id),
                $"{x.From} → {x.To}    ·    " + (x.From == x.To ? "Unchanged" : Preferences.Rating(x.Id))));
            approvedPreset = plan;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetHint.Text = ex is InvalidOperationException ? ex.Message : "Settings unavailable. Check your preferences and recovery record.";
        }
        LoadChoices();
    }

    async void RunPreset(object sender, RoutedEventArgs e)
    {
        if (!CanRun) return;
        var chosen = SelectedApps();
        if (chosen.IsEmpty)
        {
            if (approvedPreset is { CanCommit:true } plan) await SettingsOnly(plan);
            return;
        }
        var settings = approvedPreset is { Undo:false, CanCommit:true } change ? change : null;
        var profile = preset;
        string heading = settings == null ? "Remove these apps only" :
            $"Apply {profile} settings and remove these apps";
        if (MessageBox.Show(this, heading + " from your account?\n\n" +
            string.Join("\n",chosen.Select(x => ProfileApps.Lookup(x.Family).Name + "  ·  " + x.Identity)) +
            "\n\nBack up local files and sync your data first. Uninstall can permanently erase app data and unused dependencies. " +
            "Reinstall may require Microsoft Store and cannot recover lost data. Settings Undo is separate.",
            "Confirm app removal",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No) != MessageBoxResult.Yes) return;

        await RunPackageWork(() =>
        {
            var done = new List<string>();
            try
            {
                PersonalSettings.ApplyWithApps(profile, settings, chosen, done.Add);
                return (settings == null ? "" : "Settings applied. ") + "Removed " + string.Join(", ",done) + ".";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return $"Stopped after {done.Count} of {chosen.Length} verified removals. Check settings Undo and Restore apps. " +
                    "Windows must allow removal and Store access. The app or its dependencies may have changed.";
            }
        });
    }

    async void UndoSettings(object sender, RoutedEventArgs e)
    {
        if (CanRun && approvedPreset is { Undo:true } plan) await SettingsOnly(plan);
    }

    async Task SettingsOnly(GamePlan plan)
    {
        SetWorking(true);
        try { await model.Lab.ChangeGame(plan); }
        finally { SetWorking(false); }
        PresetResult.Text = model.Lab.Status;
    }
}
