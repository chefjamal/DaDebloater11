using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    bool CanRun => CanUseApps && (Nav.SelectedItem == OverviewPage || Nav.SelectedItem == RestorePage);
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

    void GoToRecovery(object sender, RoutedEventArgs e) => Nav.SelectedItem = RestorePage;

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
        InventoryResult.Text = PresetResult.Text = RestoreResult.Text = "Working on your apps. Keep this window open…";
        string result;
        try
        {
            if(compare && !await CaptureSnapshot(false))
            {
                InventoryResult.Text=PresetResult.Text="The before measurement was not saved, so nothing was changed.";
                return;
            }
            result = await Task.Run(action);
            await model.Scan();
            if(compare && succeeded?.Invoke()==true)
                result+=await CaptureSnapshot(true) ? " The comparison is saved on Home." : " The before measurement is kept. Press Save after on Home.";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            result = "The app could not be checked. Press Scan PC, or install it from Microsoft Store and press Restore again.";
        }
        finally { SetWorking(false); }
        InventoryResult.Text = PresetResult.Text = RestoreResult.Text = result;
        model.Record("App recovery or removal check finished.");
        if (Nav.SelectedItem == RestorePage) LoadRestore();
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
                var row = new Grid { ColumnDefinitions={ new(),new() { Width=GridLength.Auto },new() { Width=GridLength.Auto } } };
                bool detected=model.CurrentScan is {} scan && Debloat.Analyze(scan,DateOnly.FromDateTime(DateTime.Today))
                    .Any(f=>f.App.Source==Source.Package && f.App.Family==item.Family && f.App.State is InstallState.Installed or InstallState.Registered);
                var restore = new Button { Content=detected ? "Confirm" : "Restore", MinWidth=116, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(8,0,0,0) }.With(detected ? Icons.Check : Icons.Undo);
                var store = new Button { Content="Microsoft Store", VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(12,0,0,0) }.With(Icons.Store);
                AutomationProperties.SetName(restore, $"Restore {app.Name}");
                AutomationProperties.SetName(store, $"Open Microsoft Store for {app.Name}");
                restore.Click += async (_,_) =>
                {
                    if (!CanRun || !savedApps.Contains(item)) return;
                    await RunPackageWork(() =>
                    {
                        PersonalSettings.RestoreApp(item);
                        return $"{app.Name} is installed again.";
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
                    { RestoreResult.Text = $"Microsoft Store did not open. Look for {app.Name} in your Store library."; }
                };
                Grid.SetColumn(store,1);
                Grid.SetColumn(restore,2);
                var text = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
                text.Children.Add(new TextBlock { Text=app.Name, Style=(Style)FindResource("CardTitle") });
                text.Children.Add(new TextBlock { Text=detected ? "Back on this PC. Confirm to clear it from this list." : "Removed with this app", Style=(Style)FindResource("Hint") });
                row.Children.Add(AppMark.WithIcon(app.Name,text,item.Family));
                row.Children.Add(store);
                row.Children.Add(restore);
                RecoveryRows.Children.Add(new Border { Style=(Style)FindResource("Card"), Padding=new Thickness(18,10,12,10), Child=row });
            }
            RecoveryPanel.Visibility = savedApps.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
            recoveryAvailable = true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetResult.Text = "The list of removed apps cannot be read. The app will not remove anything until it can.";
        }
    }

    void LoadChoices()
    {
        if (recoveryAvailable && model.CurrentScan is { } pc)
        {
            var date = DateOnly.FromDateTime(DateTime.Today);
            var findings = Debloat.Analyze(pc,date);
            foreach (var item in ProfileApps.Candidates(pc,preset,date).OrderBy(c => ProfileApps.Lookup(c.Family).Name,StringComparer.CurrentCultureIgnoreCase))
            {
                if (savedApps.Any(x => x.Family == item.Family)) continue;
                var app = ProfileApps.Lookup(item.Family);
                var impact = findings.Single(x => x.Selectable && x.App.Identity == item.Identity).Reason;
                var box = new CheckBox { Content=AppLabel(app,impact), Tag=item, IsChecked=true, Padding=new Thickness(8,8,0,8), VerticalContentAlignment=VerticalAlignment.Center,
                    HorizontalAlignment=HorizontalAlignment.Stretch, HorizontalContentAlignment=HorizontalAlignment.Stretch };
                AutomationProperties.SetName(box, $"Keep {app.Name}");
                AutomationProperties.SetAutomationId(box, "Keep" + item.Family);
                box.Checked += (_,_) => UpdateRemoval();
                box.Unchecked += (_,_) => UpdateRemoval();
                KeepRows.Children.Add(box);
            }
        }
        MarkAll.IsEnabled = KeepAll.IsEnabled = KeepRows.Children.Count > 0;
        KeepAll.Visibility = KeepAll.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        AppHint.Text = KeepAll.IsEnabled ? "Uncheck an app to remove it. You confirm the list first. Removing an app can erase its data." :
            "None of the apps in this level can be removed from this PC. Try another level.";
        UpdateRemoval();
    }

    // App icon, name and what to know first. The risk keeps its own column.
    Grid AppLabel(ProfileApp app,string impact,string identity="")
    {
        var row = new Grid { ColumnDefinitions={ new(),new() { Width=new(116) } } };
        var text = new StackPanel { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,12,0) };
        text.Children.Add(new TextBlock { Text=app.Name, Style=(Style)FindResource("CardTitle") });
        text.Children.Add(new TextBlock { Text=impact, Style=(Style)FindResource("Hint") });
        if (identity.Length > 0) text.Children.Add(new TextBlock { Text=identity, Style=(Style)FindResource("Small") });
        row.Children.Add(AppMark.WithIcon(app.Name,text,app.Family));
        var pill = new RiskPill { Risk=app.Risk };
        Grid.SetColumn(pill,1);
        row.Children.Add(pill);
        return row;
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
        if (!ReviewChanges("Restore saved apps", "Windows tries to bring these back from the copy on this PC, for your account only. Any that are missing stay in the list with a link to the Store.",
            entries.Select(r => ProfileApps.Lookup(r.Family).Name), "Restore apps")) return;
        await RunPackageWork(() =>
        {
            int count = 0;
            foreach (var item in entries)
            {
                try { PersonalSettings.RestoreApp(item); count++; }
                catch (Exception ex) when (ex is not OutOfMemoryException) { /* Receipt remains for individual recovery. */ }
            }
            return $"{count} of {entries.Length} apps are installed again. Use Microsoft Store for the ones still in the list.";
        });
    }

    async void ChooseKeep(object sender, RoutedEventArgs e)
    {
        if (Nav.SelectedItem != DebloatPage || !CanUseApps || model.CurrentScan is not { } pc)
        {
            InventoryResult.Text = "This needs a finished scan on a supported PC that is not managed by work or school, in the portable version of this app.";
            return;
        }
        var available = ProfileApps.Candidates(pc,GameProfile.Heavy,DateOnly.FromDateTime(DateTime.Today));
        if (available.IsEmpty) { InventoryResult.Text = "There is nothing to remove. Choose Blocked in the list to see why."; return; }
        var boxes = available.Select(item =>
        {
            var app = ProfileApps.Lookup(item.Family);
            var box = new CheckBox { Tag=item, IsChecked=!model.Apps.Plan.Any(p=>p.Identity==item.Identity),
                Content=AppLabel(app,app.Impact),
                HorizontalAlignment=HorizontalAlignment.Stretch, HorizontalContentAlignment=HorizontalAlignment.Stretch, VerticalContentAlignment=VerticalAlignment.Center, Padding=new Thickness(8,8,0,8) };
            AutomationProperties.SetName(box,"Keep "+app.Name);
            return box;
        }).ToArray();
        var rows = new StackPanel();
        var commands = new WrapPanel();
        foreach (var keep in new[] {true,false})
        {
            var button = new Button { Content=keep ? "Keep all" : "Uncheck all", Margin=new Thickness(0,0,8,8) }.With(keep ? Icons.CheckList : Icons.Clear);
            button.Click += (_,_) => { foreach (var box in boxes) box.IsChecked = keep; };
            commands.Children.Add(button);
        }
        rows.Children.Add(commands);
        foreach (var box in boxes) rows.Children.Add(box);
        if (!ReviewChanges("Choose apps to keep","Checked apps stay. Uncheck the ones you want to remove. You see the list once more before anything is removed.",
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
        bool settings = approvedPreset?.CanCommit == true || HomeTweaks().Length > 0;
        UndoOnly.Visibility = undo && !selected.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        RemovalSummary.Text = selected.IsEmpty ? "" :
            "Will remove " + string.Join(", ", selected.Select(x => ProfileApps.Lookup(x.Family).Name));
        ApplyPreset.Content = selected.IsEmpty ? (undo ? "Undo settings" : !Edited ? $"Apply {preset}" : "Apply my choices") :
            settings && !undo ? "Review and apply" : "Review app removal";
        ApplyPreset.IsEnabled = settings || !selected.IsEmpty;
        Look.SetIcon(ApplyPreset,!selected.IsEmpty ? Icons.CheckList : undo ? Icons.Undo : Icons.Check);
        int total = KeepRows.Children.Count;
        AppsTally.Text = selected.IsEmpty ? Many(total,"app") : $"{selected.Length} of {Many(total,"app")}";
        AppsNote.Text = !selected.IsEmpty ? "Will be removed" : total == 0 ? "None to remove" : "All kept";
        AppsTile.Glyph = selected.IsEmpty ? Icons.Apps : Icons.Delete;
        AppsTile.Tone = selected.IsEmpty ? "Rose" : "Error";
    }
}
