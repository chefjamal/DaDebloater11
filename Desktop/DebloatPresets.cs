using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    GameProfile preset = GameProfile.Light;
    GamePlan? approvedPreset;
    bool runningPreset;

    void StartCustom(object sender,RoutedEventArgs e)
    {
        if(!CanRun || approvedPreset?.Undo==true) return;
        preset=GameProfile.Light;
        ReviewCustom(0);
    }

    void SelectPreset(object sender, RoutedEventArgs e)
    {
        preset = sender == HeavyPreset ? GameProfile.Heavy : sender == MediumPreset ? GameProfile.Medium : GameProfile.Light;
        picks = PresetSelection.Defaults(preset);
        ShowPreset();
    }
    ulong picks = PresetSelection.Defaults(GameProfile.Light);
    ulong Selection => Appearance.IsChecked == true ? picks : PresetSelection.WithoutAppearance(picks);

    void ResetPicks(object sender, RoutedEventArgs e)
    {
        picks = PresetSelection.Defaults(preset);
        ShowPreset(true);
    }
    void QuickGroup(object sender,RoutedEventArgs args)
    {
        if(!CanRun || approvedPreset?.Undo==true || sender is not Button { Tag:string group }) return;
        var mask=PresetSelection.QuickSelection(group);
        if(Appearance.IsChecked!=true && PresetSelection.WithoutAppearance(mask)!=mask)
        {
            ActivityMessage.Text="Enable Include UI changes to select this group.";
            return;
        }
        picks=mask;
        ShowPreset(true);
        ActivityMessage.Text="Group selected for review. Nothing applied.";
    }
    void ClearPicks(object sender, RoutedEventArgs e) { picks = 0; ShowPreset(true); }
    void AppearanceClick(object sender, RoutedEventArgs e) => ShowPreset(true);

    void HighlightPreset()
    {
        foreach (var (button, mark, profile) in new[] {
            (LightPreset,LightCheck,GameProfile.Light), (MediumPreset,MediumCheck,GameProfile.Medium),
            (HeavyPreset,HeavyCheck,GameProfile.Heavy) })
        {
            bool selected = preset == profile;
            button.SetResourceReference(BorderBrushProperty,selected ? "Accent" : "Edge");
            button.Background = (Brush)Resources[selected ? "AccentSoft" : "Panel"];
            mark.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
        }
    }

    public int SelectedSettingCount => System.Numerics.BitOperations.PopCount(Selection);
    void FillPicks()
    {
        PickRows.Children.Clear();
        bool undo = approvedPreset?.Undo == true;
        Customize.Header = undo ? "Review saved settings" : $"Customize settings   ·   {SelectedSettingCount} selected";
        Appearance.IsEnabled = !undo;
        QuickGroups.Visibility = PickHint.Visibility = PresetOptions.Visibility = undo ? Visibility.Collapsed : Visibility.Visible;
        PresetChanges.Visibility = undo ? Visibility.Visible : Visibility.Collapsed;
        SettingsApply.IsEnabled = approvedPreset is { CanCommit:true, Undo:false };
        ManualTweaks.Visibility = undo ? Visibility.Collapsed : Visibility.Visible;
        PersonalSummary.Visibility=Visibility.Collapsed;
        if (undo) return;
        var included=Preferences.Options.Where(o=>Preferences.Personalization(o.Id) && (Selection & PresetSelection.Bit(o.Id))!=0)
            .Select(o=>o.Title).ToArray();
        if (included.Length>0)
        {
            PersonalSummary.Text="Also switches off · "+string.Join(", ",included);
            PersonalSummary.Visibility=Visibility.Visible;
        }
        static int Section(Preference id) => id switch
        {
            Preference.AdvertisingId or Preference.TailoredOffers or Preference.TrackLaunches or Preference.TrackDocuments => 3,
            Preference.MenuAnimation or Preference.ComboAnimation or Preference.SmoothLists or Preference.Tooltips
                or Preference.ClientAnimations or Preference.DragContents or Preference.StorageAutomation
                or Preference.PointerAcceleration or Preference.ReplayCapture or Preference.HideEndTask
                or Preference.SuggestedApps or Preference.PromotedInstalls => 1,
            _ => PresetSelection.Appearance(id) ? 2 : 0
        };
        foreach (var group in Preferences.Options.Where(o=>!Preferences.Personalization(o.Id)).GroupBy(o => Section(o.Id)).OrderBy(g => g.Key))
        {
            var column = new StackPanel { Margin=new Thickness(0,0,18,14) };
            PickRows.Children.Add(column);
            var heading = group.Key switch { 0=>"Essential", 1=>"Advanced", 2=>"Personalization", _=>"Privacy" };
            column.Children.Add(new TextBlock { Text=heading, FontWeight=FontWeights.SemiBold, FontSize=15,
                Margin=new Thickness(0,3,0,6) });
            foreach (var option in group)
            {
                var id = option.Id;
                var bit = PresetSelection.Bit(id);
                var change = approvedPreset?.Changes.FirstOrDefault(c => c.Id == id);
                string title = id switch
                {
                    Preference.HideEndTask => "Enable taskbar End task",
                    Preference.HideExtensions => "Show file extensions",
                    Preference.HideHiddenFiles => "Show hidden files",
                    Preference.AutoHideScrollbars => "Always show scrollbars",
                    Preference.LightShell => "Dark Windows theme",
                    Preference.LightApps => "Dark app theme",
                    Preference.TaskbarCenter => "Align taskbar left",
                    _ => "Disable " + option.Title
                };
                var detail = option.Detail + "\n" + Preferences.Rating(id) +
                    (change == null ? "" : $"\n{option.Title}: {change.From} → {change.To}");
                var box = new CheckBox { Content=new TextBlock { Text=title, FontSize=14, TextWrapping=TextWrapping.Wrap },
                    Tag=id, IsChecked=(Selection & bit)!=0, ToolTip=detail,
                    HorizontalContentAlignment=HorizontalAlignment.Stretch, VerticalContentAlignment=VerticalAlignment.Center,
                    Margin=new Thickness(0,2,0,2), Padding=new Thickness(6,1,0,1),
                    IsEnabled=Appearance.IsChecked == true || !PresetSelection.Appearance(id) };
                System.Windows.Automation.AutomationProperties.SetName(box,title);
                System.Windows.Automation.AutomationProperties.SetHelpText(box,detail);
                box.Click += (_,_) =>
                {
                    if (box.IsChecked == true) picks |= bit; else picks &= ~bit;
                    ShowPreset(true);
                    PickRows.Children.OfType<StackPanel>().SelectMany(c => c.Children.OfType<CheckBox>())
                            .FirstOrDefault(c => Equals(c.Tag,id))?.Focus();
                };
                column.Children.Add(box);
            }
        }
    }

    internal void ReviewPrivacy() => ReviewCustom(PresetSelection.Bit(Preference.AdvertisingId) |
        PresetSelection.Bit(Preference.TailoredOffers) | PresetSelection.Bit(Preference.TrackLaunches) |
        PresetSelection.Bit(Preference.TrackDocuments));

    void ReviewPromotions(object sender, RoutedEventArgs e) => ReviewCustom(PresetSelection.Promotions);

    void ReviewCustom(ulong selection)
    {
        if (runningPreset || !model.Ready || !model.Tools.Ready || !model.Lab.Ready) return;
        Nav.SelectedItem = OverviewPage;
        if (approvedPreset?.Undo != true)
        {
            picks = selection;
            ShowPreset();
        }
        Customize.IsExpanded = true;
        Dispatcher.InvokeAsync(() => SettingsApply.BringIntoView());
    }

    async void ApplySettingsOnly(object sender, RoutedEventArgs e)
    {
        if (CanRun && approvedPreset is { CanCommit:true, Undo:false } plan) await SettingsOnly(plan);
    }

    void OpenApps(object sender, RoutedEventArgs e)
    {
        model.Apps.Clear();
        model.Apps.Group = "Optional";
        model.Apps.Query = "";
        InventoryPanel.SelectedIndex = 0;
        Nav.SelectedItem = DebloatPage;
        foreach (var row in model.Apps.Visible.ToArray())
            row.Selected = SelectedApps().Any(a => a.Identity == row.Result.App.Identity);
    }
    void ShowPreset(bool preserveApps = false)
    {
        if (runningPreset) return;
        var removed = preserveApps ? SelectedApps() : [];
        void Finish()
        {
            HighlightPreset();
            FillPicks();
            LoadChoices();
            foreach (var box in KeepRows.Children.OfType<CheckBox>())
                if (box.Tag is Removal item && removed.Contains(item)) box.IsChecked = false;
        }
        approvedPreset = null;
        PresetChanges.Visibility = Visibility.Collapsed;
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
        PresetChanges.ItemsSource = null;
        PresetHint.Text = "Requires a completed scan in the portable app on a supported, unmanaged PC.";
        if (!model.Ready || !model.Tools.Personal || !PersonalSettings.IsPortable)
        {
            HighlightPreset();
            FillPicks();
            return;
        }
        LoadRecovery();
        try
        {
            var plan = PersonalSettings.ReviewPreset(preset,Selection);
            var skipped = plan.Undo ? 0UL : Selection & ~plan.Backup.Selection.GetValueOrDefault();
            picks &= ~skipped;
            if (!GameProfiles.Debloating(plan.Backup.Profile))
            {
                Presets.IsEnabled = false;
                approvedPreset = plan.Undo ? plan : null;
                PresetTitle.Text = "Earlier gaming profile";
                PresetHint.Text = "Undo these settings before applying a new preset.";
                PresetChanges.ItemsSource = plan.Changes.Select(x => new Fact(GameProfiles.Label(x.Id), $"{x.From} → {x.To}"));
                Finish();
                return;
            }
            if (plan.Backup.Profile != preset) picks = PresetSelection.Defaults(plan.Backup.Profile);
            preset = plan.Backup.Profile;
            Presets.IsEnabled = !plan.Undo;
            int count = plan.Changes.Count(x => x.From != x.To);
            bool custom = picks != PresetSelection.Defaults(preset);
            PresetTitle.Text = plan.Undo ? $"{preset} · saved settings" :
                $"{(custom ? "Custom" : preset.ToString())}  ·  {count} setting{(count == 1 ? "" : "s")} to change";
            PresetHint.Text = plan.Undo ? "Undo restores the original values. Restore apps separately." :
                Selection == 0 ? "Only the apps you choose below will be affected." :
                (Selection & PresetSelection.Bit(Preference.ReplayCapture)) != 0 ?
                    "Disables background game clips. Review your selection before applying." :
                    Appearance.IsChecked == true ? "Review individual changes below. Some take effect after sign-out." :
                    "Taskbar, Explorer display, colors and motion will stay as they are.";
            PresetChanges.ItemsSource = plan.Changes.Select(x => new Fact(GameProfiles.Label(x.Id),
                $"{x.From} → {x.To}    ·    " + (x.From == x.To ? "Unchanged" : Preferences.Rating(x.Id))));
            if (skipped!=0)
                PresetHint.Text="Excluded unsupported values · "+string.Join(", ",PresetSelection.Resolve(preset,skipped).Select(GameProfiles.Label))+". "+PresetHint.Text;
            approvedPreset = plan;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetHint.Text = ex is InvalidOperationException ? ex.Message : "Settings unavailable. Check your preferences and recovery record.";
        }
        Finish();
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
        await ConfirmRemoval(preset, settings, chosen);
    }

    async Task ConfirmRemoval(GameProfile profile, GamePlan? settings, System.Collections.Immutable.ImmutableArray<Removal> chosen)
    {
        var compare=ComparisonOption();
        bool verified=false;
        var lines = chosen.Select(x => ProfileApps.Lookup(x.Family).Name + "  ·  " + x.Identity);
        if (settings != null) lines = lines.Concat(SettingsLines(settings));
        if (!ReviewChanges(settings == null ? $"Remove {chosen.Length} apps" : $"Apply settings and remove {chosen.Length} apps",
            "This account only. Uninstall can permanently erase local data and unused dependencies. Sync and back up first. " +
            "Store availability and reinstallation are not guaranteed. Undo cannot recover app data.",
            lines,settings == null ? "Remove apps" : "Apply and remove",option:compare)) return;

        await RunPackageWork(() =>
        {
            var done = new List<string>();
            try
            {
                PersonalSettings.ApplyWithApps(profile, settings, chosen, done.Add);
                verified=true;
                return (settings == null ? "" : "Settings applied. ") + "Removed " + string.Join(", ",done) + ".";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return $"Stopped after {done.Count} of {chosen.Length} verified removals. Check settings Undo and Restore apps. " +
                    "Windows must allow removal and Store access. The app or its dependencies may have changed.";
            }
        },compare.IsChecked==true,()=>verified);
    }

    async void UndoSettings(object sender, RoutedEventArgs e)
    {
        if (CanRun && approvedPreset is { Undo:true } plan) await SettingsOnly(plan);
    }

    static IEnumerable<string> SettingsLines(GamePlan plan) => plan.Changes.Where(c=>c.From!=c.To)
        .Select(c=>$"{GameProfiles.Label(c.Id)}: {c.From} → {c.To}");

    bool ReviewChanges(string title, string hint, IEnumerable<string> lines, string accept, StackPanel? content=null,CheckBox? option=null)
    {
        var dialog = new Window { Owner=this, Title=title, WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(680,ActualWidth), Height=Math.Min(580,ActualHeight), MinWidth=400, MinHeight=320,
            FontFamily=FontFamily, FontSize=FontSize, ShowInTaskbar=false };
        // Share the live theme tokens and control styles so pop-ups match the main window.
        dialog.Resources.MergedDictionaries.Add(Resources);
        dialog.SetResourceReference(BackgroundProperty,"Canvas");
        dialog.SetResourceReference(ForegroundProperty,"Ink");
        var body = new DockPanel { Margin=new Thickness(20) };
        dialog.Content=body;
        var intro = new TextBlock { Text=hint, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,0,0,14) };
        DockPanel.SetDock(intro,Dock.Top);
        body.Children.Add(intro);
        var buttons = new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right,
            Margin=new Thickness(0,12,0,0) };
        var cancel = new Button { Content="Cancel", IsCancel=true, IsDefault=true, Margin=new Thickness(0,0,8,0) };
        cancel.Click += (_,_) => dialog.DialogResult=false;
        var confirm = new Button { Content=accept };
        confirm.Click += (_,_) => dialog.DialogResult=true;
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        DockPanel.SetDock(buttons,Dock.Bottom);
        body.Children.Add(buttons);
        if(option!=null) { DockPanel.SetDock(option,Dock.Bottom); body.Children.Add(option); }
        var list = content ?? new StackPanel();
        foreach (string line in lines) list.Children.Add(new TextBlock { Text=line, TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,4,0,6) });
        body.Children.Add(new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto, Content=list });
        return dialog.ShowDialog() == true;
    }

    async Task SettingsOnly(GamePlan plan)
    {
        var compare=ComparisonOption();
        if (!plan.Undo && !ReviewChanges("Apply settings","Apps stay installed. Undo restores saved preferences.",
            SettingsLines(plan),"Apply settings",option:compare)) return;
        SetWorking(true);
        try
        {
            bool measure=!plan.Undo && compare.IsChecked==true;
            if(measure && !await CaptureSnapshot(false))
            {
                PresetResult.Text="Baseline not saved. No settings change started.";
                return;
            }
            bool verified=false;
            await model.Lab.ChangeGame(plan,()=>verified=true);
            if(measure && verified) await CaptureSnapshot(true);
        }
        finally { SetWorking(false); }
        PresetResult.Text = model.Lab.Status;
    }
}
