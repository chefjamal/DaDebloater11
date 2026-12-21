using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    bool CanRun => CanUseApps && Nav.SelectedItem == OverviewPage;
    bool CanUseApps => !runningPreset && model.Ready && model.Tools.Personal && model.Tools.Ready &&
        model.Lab.Ready && PersonalSettings.IsPortable;

    async void RemoveOptional(object sender, RoutedEventArgs e)
    {
        if (Nav.SelectedItem != DebloatPage || runningPreset) return;
        if (!CanUseApps || model.CurrentScan is not { } pc)
        {
            InventoryResult.Text = "Removal needs a completed scan on a supported, unmanaged PC in the portable app.";
            return;
        }
        var plan = model.Apps.Plan;
        var available = ProfileApps.Candidates(pc, GameProfile.Heavy, DateOnly.FromDateTime(DateTime.Today));
        if (plan.IsEmpty)
        {
            model.Apps.Query = "";
            model.Apps.Group = "Optional";
            InventoryResult.Text = available.IsEmpty
                ? "No eligible packages. Check Blocked for dependency or identity issues, or use Installed apps for other software."
                : "Tick the apps you want to remove, then choose Remove optional apps again.";
            return;
        }
        var chosen = available.Where(x => plan.Any(p => p.Identity == x.Identity)).ToImmutableArray();
        if (chosen.Length != plan.Length)
        {
            InventoryResult.Text = "Eligibility changed. Scan again and review the selection.";
            return;
        }
        await ConfirmRemoval(GameProfile.Heavy, null, chosen);
    }

    void GoToRecovery(object sender, RoutedEventArgs e)
    {
        Nav.SelectedItem = OverviewPage;
        if (RecoveryPanel.Visibility == Visibility.Visible) Dispatcher.InvokeAsync(() => RecoveryPanel.BringIntoView());
        else if (recoveryAvailable)
        {
            PresetResult.Text = "No recovery entries available. Check Microsoft Store for previously removed apps.";
            Dispatcher.InvokeAsync(() => PresetResult.BringIntoView());
        }
    }

    void InstalledApps(object sender, RoutedEventArgs e) =>
        OpenTool(ToolDirectory.Items.First(x => x.Settings == "appsfeatures"));
    ImmutableArray<Removal> savedApps;
    bool recoveryAvailable;

    void SetWorking(bool busy)
    {
        runningPreset = busy;
        ActivityPanel.IsEnabled = InventoryPanel.IsEnabled = PresetBody.IsEnabled = Nav.IsEnabled = !busy;
        if (busy) ScanButtons.IsEnabled = false;
        else
        {
            ScanButtons.SetBinding(IsEnabledProperty, "Lab.Ready");
            ShowPreset();
        }
    }

    async Task RunPackageWork(Func<string> action, bool compare=false, Func<bool>? succeeded=null)
    {
        SetWorking(true);
        InventoryResult.Text = PresetResult.Text = "Verifying packages for this account…";
        string result;
        try
        {
            if(compare && !await CaptureSnapshot(false))
            {
                InventoryResult.Text=PresetResult.Text="Baseline not saved. No removal or settings change started.";
                return;
            }
            result = await Task.Run(action);
            await model.Scan();
            if(compare && succeeded?.Invoke()==true)
                result+=await CaptureSnapshot(true) ? " Comparison saved on Overview." : " Baseline kept. Save After on Overview.";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            result = "Could not verify the app. Refresh, or reinstall through Microsoft Store and verify again.";
        }
        finally { SetWorking(false); }
        InventoryResult.Text = PresetResult.Text = result;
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
                bool detected=model.CurrentScan is {} scan && Debloat.Analyze(scan,DateOnly.FromDateTime(DateTime.Today))
                    .Any(f=>f.App.Source==Source.Package && f.App.Family==item.Family && f.App.State is InstallState.Installed or InstallState.Registered);
                var restore = new Button { Content=detected ? "Detected again · verify" : "Restore", Margin=new Thickness(8,0,0,0) };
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
                        Process.Start(new ProcessStartInfo(app.StoreUri)
                            { UseShellExecute=true })?.Dispose();
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    { PresetResult.Text = $"Store unavailable. Look for {app.Name} in your Store library."; }
                };
                DockPanel.SetDock(restore,Dock.Right);
                DockPanel.SetDock(store,Dock.Right);
                row.Children.Add(restore);
                row.Children.Add(store);
                row.Children.Add(AppMark.WithIcon(app.Name, new TextBlock { Text=app.Name, VerticalAlignment=VerticalAlignment.Center }, item.Family));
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
                label.Children.Add(Theme.Muted(new TextBlock { Text=impact, TextWrapping=TextWrapping.Wrap }));
                var box = new CheckBox { Content=AppMark.WithIcon(app.Name, label, item.Family), Tag=item, IsChecked=true, Margin=new Thickness(0,4,0,6),
                    HorizontalContentAlignment=HorizontalAlignment.Stretch };
                AutomationProperties.SetName(box, $"Keep {app.Name}");
                AutomationProperties.SetAutomationId(box, "Keep" + item.Family);
                box.Checked += (_,_) => UpdateRemoval();
                box.Unchecked += (_,_) => UpdateRemoval();
                KeepRows.Children.Add(box);
            }
        }
        MarkAll.IsEnabled = KeepAll.IsEnabled = KeepRows.Children.Count > 0;
        KeepAll.Visibility = KeepAll.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        AppHint.Text = KeepAll.IsEnabled ? "Uncheck apps to remove them. Removal can erase local data." :
            "No eligible apps found for this preset. Your apps will stay installed.";
        UpdateRemoval();
    }

    ImmutableArray<Removal> SelectedApps() => [.. KeepRows.Children.OfType<CheckBox>()
        .Where(b => b.IsChecked == false).Select(b => (Removal)b.Tag)];

    void MarkEveryApp(object sender, RoutedEventArgs e)
    {
        foreach (var box in KeepRows.Children.OfType<CheckBox>()) box.IsChecked = false;
    }

    async void RestoreAll(object sender, RoutedEventArgs e)
    {
        if (!CanRun || !recoveryAvailable || savedApps.IsDefaultOrEmpty) return;
        var entries = savedApps;
        if (!ReviewChanges("Restore saved apps", "Try local registration for this account. Missing packages will retain their Store recovery links.",
            entries.Select(r => ProfileApps.Lookup(r.Family).Name), "Restore locally")) return;
        await RunPackageWork(() =>
        {
            int count = 0;
            foreach (var item in entries)
            {
                try { PersonalSettings.RestoreApp(item); count++; }
                catch (Exception ex) when (ex is not OutOfMemoryException) { /* Receipt remains for individual recovery. */ }
            }
            return $"Verified {count} of {entries.Length} apps. Check remaining entries for Store recovery.";
        });
    }

    async void ChooseKeep(object sender, RoutedEventArgs e)
    {
        if (Nav.SelectedItem != DebloatPage || !CanUseApps || model.CurrentScan is not { } pc)
        {
            InventoryResult.Text = "Complete a supported, unmanaged scan in the portable app first.";
            return;
        }
        var available = ProfileApps.Candidates(pc,GameProfile.Heavy,DateOnly.FromDateTime(DateTime.Today));
        if (available.IsEmpty) { InventoryResult.Text = "No eligible optional packages. See Blocked for details."; return; }
        var boxes = available.Select(item =>
        {
            var app = ProfileApps.Lookup(item.Family);
            var box = new CheckBox { Tag=item, IsChecked=!model.Apps.Plan.Any(p=>p.Identity==item.Identity),
                Content=AppMark.WithIcon(app.Name,new TextBlock { Text=app.Name+"  ·  "+app.Impact, TextWrapping=TextWrapping.Wrap },app.Family),
                HorizontalContentAlignment=HorizontalAlignment.Stretch, Margin=new Thickness(0,4,0,4) };
            AutomationProperties.SetName(box,"Keep "+app.Name);
            return box;
        }).ToArray();
        var rows = new StackPanel();
        var commands = new WrapPanel();
        foreach (var keep in new[] {true,false})
        {
            var button = new Button { Content=keep ? "Keep all" : "Uncheck all", Margin=new Thickness(0,0,8,8) };
            button.Click += (_,_) => { foreach (var box in boxes) box.IsChecked = keep; };
            commands.Children.Add(button);
        }
        rows.Children.Add(commands);
        foreach (var box in boxes) rows.Children.Add(box);
        if (!ReviewChanges("Choose apps to keep","Checked apps stay installed. Uncheck apps to remove them. You will review removals next.",
            [],"Review removal",rows)) return;
        var chosen = boxes.Where(b=>b.IsChecked==false).Select(b=>(Removal)b.Tag).ToImmutableArray();
        if (chosen.IsEmpty) { model.Apps.Clear(); InventoryResult.Text="Keeping every app."; return; }
        if (CanUseApps && Nav.SelectedItem == DebloatPage) await ConfirmRemoval(GameProfile.Heavy,null,chosen);
    }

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
        ApplyPreset.Content = selected.IsEmpty ? (undo ? "Undo settings" : picks == PresetSelection.Defaults(preset) ? $"Apply {preset} settings" : "Apply selection") :
            settings && !undo ? "Review and apply preset" : "Review app removal";
        ApplyPreset.IsEnabled = settings || !selected.IsEmpty;
    }
}
