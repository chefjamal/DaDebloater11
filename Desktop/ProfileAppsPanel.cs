using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    bool CanRun => !runningPreset && model.Ready && model.Tools.Personal && model.Tools.Ready &&
        model.Lab.Ready && PersonalSettings.IsPortable && Nav.SelectedItem == OverviewPage;
    ImmutableArray<Removal> savedApps;
    bool recoveryAvailable;

    void SetWorking(bool busy)
    {
        runningPreset = busy;
        PresetBody.IsEnabled = Nav.IsEnabled = !busy;
        if (busy) ScanButtons.IsEnabled = false;
        else
        {
            ScanButtons.SetBinding(IsEnabledProperty, "Lab.Ready");
            ShowPreset();
        }
    }

    async Task RunPackageWork(Func<string> action)
    {
        SetWorking(true);
        PresetResult.Text = "Verifying packages for this account…";
        string result;
        try
        {
            result = await Task.Run(action);
            await model.Scan();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            result = "Could not verify the app. Refresh, or reinstall through Microsoft Store and verify again.";
        }
        finally { SetWorking(false); }
        PresetResult.Text = result;
        model.Record("App recovery or removal check finished. See Overview.");
    }

    void LoadRecovery()
    {
        recoveryAvailable = false;
        try
        {
            savedApps = PersonalSettings.RecoveryList();
            foreach (var item in savedApps)
            {
                var app = ProfileApps.Lookup(item.Family);
                var row = new DockPanel { Margin=new Thickness(0,0,0,8) };
                var restore = new Button { Content="Restore", Margin=new Thickness(8,0,0,0) };
                var store = new Button { Content="Microsoft Store" };
                AutomationProperties.SetName(restore, $"Restore {app.Name}");
                AutomationProperties.SetName(store, $"Open Microsoft Store for {app.Name}");
                restore.Click += async (_,_) =>
                {
                    if (!CanRun || !savedApps.Contains(item)) return;
                    await RunPackageWork(() =>
                    {
                        PersonalSettings.RestoreApp(item);
                        return $"{app.Name} verified installed. Recovery entry cleared.";
                    });
                };
                store.Click += (_,_) =>
                {
                    if (!CanRun || !savedApps.Contains(item)) return;
                    try
                    {
                        Process.Start(new ProcessStartInfo($"ms-windows-store://pdp/?ProductId={app.Product}")
                            { UseShellExecute=true })?.Dispose();
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    { PresetResult.Text = $"Store unavailable. Product ID {app.Product}."; }
                };
                DockPanel.SetDock(restore,Dock.Right);
                DockPanel.SetDock(store,Dock.Right);
                row.Children.Add(restore);
                row.Children.Add(store);
                row.Children.Add(new TextBlock { Text=app.Name, VerticalAlignment=VerticalAlignment.Center });
                RecoveryRows.Children.Add(row);
            }
            RecoveryPanel.Visibility = savedApps.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
            recoveryAvailable = true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetResult.Text = "App recovery records unreadable. Further removals are blocked.";
        }
    }

    void LoadChoices()
    {
        if (recoveryAvailable && model.CurrentScan is { } pc)
        {
            var date = DateOnly.FromDateTime(DateTime.Today);
            var findings = Debloat.Analyze(pc,date);
            foreach (var item in ProfileApps.Candidates(pc,preset,date))
            {
                if (savedApps.Any(x => x.Family == item.Family)) continue;
                var app = ProfileApps.Lookup(item.Family);
                var impact = findings.Single(x => x.Selectable && x.App.Identity == item.Identity).Reason;
                var label = new StackPanel();
                label.Children.Add(new TextBlock { Text=app.Name, FontWeight=FontWeights.SemiBold });
                label.Children.Add(new TextBlock { Text=impact, Opacity=.78, TextWrapping=TextWrapping.Wrap });
                var box = new CheckBox { Content=label, Tag=item, IsChecked=true, Margin=new Thickness(0,4,0,6),
                    HorizontalContentAlignment=HorizontalAlignment.Stretch };
                AutomationProperties.SetName(box, $"Keep {app.Name}");
                AutomationProperties.SetAutomationId(box, "Keep" + item.Family);
                box.Checked += (_,_) => UpdateRemoval();
                box.Unchecked += (_,_) => UpdateRemoval();
                KeepRows.Children.Add(box);
            }
        }
        KeepAll.IsEnabled = KeepRows.Children.Count > 0;
        AppHint.Text = KeepAll.IsEnabled ? "Uncheck apps to remove them. Removal can erase local data." :
            "No eligible apps in this preset. Review optional apps for details.";
        UpdateRemoval();
    }

    ImmutableArray<Removal> SelectedApps() => [.. KeepRows.Children.OfType<CheckBox>()
        .Where(b => b.IsChecked == false).Select(b => (Removal)b.Tag)];

    void KeepEveryApp(object sender, RoutedEventArgs e)
    {
        foreach (var box in KeepRows.Children.OfType<CheckBox>()) box.IsChecked = true;
    }

    void UpdateRemoval()
    {
        var selected = SelectedApps();
        bool undo = approvedPreset?.Undo == true;
        bool settings = approvedPreset?.CanCommit == true;
        UndoOnly.Visibility = undo && !selected.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        RemovalSummary.Text = selected.IsEmpty ? "" :
            "Will remove " + string.Join(", ", selected.Select(x => ProfileApps.Lookup(x.Family).Name));
        ApplyPreset.Content = selected.IsEmpty ? (undo ? "Undo settings" : $"Apply {preset} settings") :
            settings && !undo ? "Review and apply preset" : "Review app removal";
        ApplyPreset.IsEnabled = settings || !selected.IsEmpty;
    }
}
