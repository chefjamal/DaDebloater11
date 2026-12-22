using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    GameProfile preset = GameProfile.Light;
    GamePlan? approvedPreset;
    bool runningPreset;

    void SelectPreset(object sender, RoutedEventArgs e)
    {
        preset = sender == HeavyPreset ? GameProfile.Heavy : sender == MediumPreset ? GameProfile.Medium : GameProfile.Light;
        picks = PresetSelection.Defaults(preset);
        unsupported = 0;
        skippedTweaks.Clear();
        addedExtras.Clear();
        IncludeTweaks.IsChecked = true;
        GuideMessage.Text = "";
        ShowPreset();
    }
    ulong picks = PresetSelection.Defaults(GameProfile.Light);
    ulong unsupported; // Left out because this PC does not have them. Not a choice the user made.
    ulong own; // Changed one by one in Basic settings, with their own Undo there.
    bool Edited => (picks | unsupported) != (PresetSelection.Defaults(preset) | unsupported);
    ulong Selection => Appearance.IsChecked == true ? picks : PresetSelection.WithoutAppearance(picks);

    void ResetPicks(object sender, RoutedEventArgs e)
    {
        picks = PresetSelection.Defaults(preset);
        skippedTweaks.Clear();
        addedExtras.Clear();
        IncludeTweaks.IsChecked = true;
        ShowPreset(true);
    }
    void ClearPicks(object sender, RoutedEventArgs e) { picks = 0; IncludeTweaks.IsChecked = false; ShowPreset(true); }
    void AppearanceClick(object sender, RoutedEventArgs e) => ShowPreset(true);

    void HighlightPreset()
    {
        ShowLevelSizes();
        bool undo = approvedPreset?.Undo == true;
        LevelHint.Text = undo ? "Undo the current settings first if you want another level." :
            !Presets.IsEnabled ? "Undo the earlier gaming profile first." : "Each level includes the one before it. Nothing changes until you confirm.";
        foreach (var (button, mark, profile) in new[] {
            (LightPreset,LightCheck,GameProfile.Light), (MediumPreset,MediumCheck,GameProfile.Medium),
            (HeavyPreset,HeavyCheck,GameProfile.Heavy) })
        {
            bool selected = preset == profile;
            button.SetResourceReference(BorderBrushProperty,selected ? "Accent" : "Edge");
            button.SetResourceReference(BackgroundProperty,selected ? "AccentSoft" : "Panel");
            mark.Text = undo ? "Active" : Edited ? "Edited" : "Selected";
            System.Windows.Automation.AutomationProperties.SetItemStatus(button,selected ? mark.Text : "");
            mark.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
        }
    }

    public int SelectedSettingCount => System.Numerics.BitOperations.PopCount(Selection);
    void FillPicks()
    {
        PickRows.Children.Clear();
        bool undo = approvedPreset?.Undo == true;
        CustomizeTitle.Text = undo ? "What was changed" : "Settings";
        CustomizeHint.Text = undo ? "What Undo puts back, setting by setting." : "Tick what you want. Point at a row to read what it does.";
        SettingsTally.Text = Many(undo ? approvedPreset!.Changes.Length : SelectedSettingCount,"setting");
        SettingsNote.Text = undo ? "Saved for Undo" : approvedPreset == null ? "Not read yet" : approvedPreset.Changes.Count(c => c.From != c.To) is var next && next == 0 ? "Nothing left to change" : $"{next} will change";
        Appearance.IsEnabled = !undo;
        PresetOptions.Visibility = PickRows.Visibility = undo ? Visibility.Collapsed : Visibility.Visible;
        PresetChanges.Visibility = undo ? Visibility.Visible : Visibility.Collapsed;
        PersonalLine.Visibility=Visibility.Collapsed;
        if (undo) return;
        var included=Preferences.Options.Where(o=>Preferences.Personalization(o.Id) && (Selection & PresetSelection.Bit(o.Id))!=0)
            .Select(o=>o.Title).ToArray();
        if (included.Length>0)
        {
            PersonalSummary.Text="Also turned off with this choice: "+string.Join(", ",included)+". You can change these one by one on Look & feel.";
            PersonalLine.Visibility=Visibility.Visible;
        }
        static int Section(Preference id) => id switch
        {
            Preference.AdvertisingId or Preference.TailoredOffers or Preference.TrackLaunches or Preference.TrackDocuments => 3,
            Preference.MenuAnimation or Preference.ComboAnimation or Preference.SmoothLists or Preference.Tooltips
                or Preference.ClientAnimations or Preference.DragContents or Preference.StorageAutomation
                or Preference.PointerAcceleration or Preference.ReplayCapture or Preference.HideEndTask
                or Preference.SuggestedApps or Preference.PromotedInstalls
                or Preference.ExplorerPreload or Preference.GameBarController or Preference.TaskbarAnimations => 1,
            _ => PresetSelection.Appearance(id) ? 2 : 0
        };
        foreach (var group in Preferences.Options.Where(o=>!Preferences.Personalization(o.Id)).GroupBy(o => Section(o.Id)).OrderBy(g => g.Key))
        {
            var column = new StackPanel { Margin=new Thickness(0,0,0,24) };
            PickRows.Children.Add(column);
            var (heading,glyph,tone) = group.Key switch { 0=>("Tips, offers and reminders",Icons.Bell,"Info"), 1=>("How Windows behaves",Icons.Speed,"Orange"),
                2=>("Look, taskbar and File Explorer",Icons.Colors,"Violet"), _=>("Privacy",Icons.Lock,"Info") };
            column.Children.Add(PickHeading(heading,glyph,tone));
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
                    Preference.FinishSetup => "Stop setup reminders",
                    Preference.SettingsTips => "Hide tips in Settings",
                    Preference.StartAccountNotices => "Hide account notices in Start",
                    Preference.SettingsAccountNotices => "Hide account notices in Settings",
                    Preference.CloudFiles => "Hide Office files in Explorer",
                    Preference.AskCopilot => "Hide Ask Copilot on the taskbar",
                    Preference.PhoneInStart => "Hide Phone Link panel in Start",
                    Preference.ExplorerPreload => "Stop preloading File Explorer",
                    Preference.GameBarController => "Stop the controller opening Game Bar",
                    Preference.SpotlightIcon => "Hide the Spotlight desktop icon",
                    _ => "Disable " + option.Title
                };
                var detail = option.Detail + "\n" + Preferences.Rating(id) +
                    (change == null ? "" : $"\n{option.Title}: {ValueName(change.From)} → {ValueName(change.To)}");
                var box = PickBox(PickLabel(title,Preferences.Risk(id)),title,detail);
                box.Tag = id;
                box.IsChecked = (Selection & bit)!=0;
                box.IsEnabled = (own & bit)==0 && (Appearance.IsChecked == true || !PresetSelection.Appearance(id));
                if((own & bit)!=0) { box.ToolTip="You already changed this in Basic settings. Undo it there to include it here."; ToolTipService.SetShowOnDisabled(box,true); }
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

    static string ValueName(Choice value) => value == Choice.Default ? "Windows default" : value.ToString();
    DockPanel PickHeading(string text,string glyph,string tone)
    {
        var top=new DockPanel { Margin=new Thickness(0,0,0,4) };
        top.Children.Add(new IconTile { Glyph=glyph, Tone=tone, Size=30, Margin=new Thickness(0,0,12,0) });
        top.Children.Add(new TextBlock { Text=text, Style=(Style)FindResource("CardTitle"), VerticalAlignment=VerticalAlignment.Center });
        return top;
    }
    static CheckBox PickBox(FrameworkElement label,string title,string detail)
    {
        var box=new CheckBox { Content=label, ToolTip=detail, HorizontalAlignment=HorizontalAlignment.Stretch, HorizontalContentAlignment=HorizontalAlignment.Stretch,
            VerticalContentAlignment=VerticalAlignment.Center, Margin=new Thickness(0,1,0,1), Padding=new Thickness(8,3,0,3) };
        System.Windows.Automation.AutomationProperties.SetName(box,title);
        System.Windows.Automation.AutomationProperties.SetHelpText(box,detail);
        return box;
    }
    // The pill keeps its own column, so all of them line up.
    static Grid PickLabel(string title,string risk)
    {
        var row=new Grid { ColumnDefinitions={ new(),new() { Width=new(116) } } };
        row.Children.Add(new TextBlock { Text=title, FontSize=14.5, TextWrapping=TextWrapping.Wrap, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,8,0) });
        var pill=new RiskPill { Risk=risk };
        Grid.SetColumn(pill,1);
        row.Children.Add(pill);
        return row;
    }

    // Color is an extra cue. The risk is always written out.
    internal static TextBlock RiskLabel(string title,string risk)
    {
        var text=new TextBlock { FontSize=14, TextWrapping=TextWrapping.Wrap };
        text.Inlines.Add(title);
        var note=new System.Windows.Documents.Run("  ·  "+risk) { FontSize=12 };
        note.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty,risk switch { "Low risk"=>"Muted", "High risk"=>"ErrorInk", _=>"WarningInk" });
        text.Inlines.Add(note);
        return text;
    }

    internal void ReviewPrivacy() => ReviewCustom(PresetSelection.Tracking);

    void ReviewPromotions(object sender, RoutedEventArgs e) => ReviewCustom(PresetSelection.Promotions);

    void ReviewCustom(ulong selection)
    {
        if (runningPreset || !model.Ready || !model.Tools.Ready || !model.Lab.Ready) return;
        Nav.SelectedItem = OverviewPage;
        if (approvedPreset?.Undo != true)
        {
            picks = selection;
            IncludeTweaks.IsChecked = false;
            ShowPreset();
        }
        SettingsPart.IsChecked = true;
        Dispatcher.InvokeAsync(() => PresetTitle.BringIntoView());
    }

    void ShowPart(object sender, RoutedEventArgs e)
    {
        if (AppsPane == null) return; // Still loading the window.
        SettingsPane.Visibility = SettingsPart.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        TweaksPane.Visibility = TweaksPart.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        AppsPane.Visibility = AppsPart.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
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
            ShowState(PresetIcon.Tone,PresetIcon.Glyph);
            foreach (var box in KeepRows.Children.OfType<CheckBox>())
                if (box.Tag is Removal item && removed.Contains(item)) box.IsChecked = false;
            ShowHomeTweaks();
        }
        approvedPreset = null;
        PresetChanges.Visibility = Visibility.Collapsed;
        KeepRows.Children.Clear();
        RecoveryRows.Children.Clear();
        RecoveryPanel.Visibility = UndoOnly.Visibility = Visibility.Collapsed;
        RemovalSummary.Text = "";
        KeepAll.IsEnabled = false;
        AppHint.Text = "Your apps show up here after the scan.";
        AppsTally.Text = "Apps";
        AppsNote.Text = "Waiting for the scan";
        TweaksTally.Text = "Tweaks";
        TweaksNote.Text = "Waiting for the scan";
        Presets.IsEnabled = true;
        ApplyPreset.IsEnabled = false;
        ApplyPreset.Content = $"Apply {preset}";
        Look.SetIcon(ApplyPreset,Icons.Check);
        ShowState("Accent",Icons.CheckList);
        PresetResult.Text = "";
        PresetTitle.Text = $"{preset} cleanup";
        PresetChanges.ItemsSource = null;
        PresetHint.Text = !PersonalSettings.IsPortable ? "Changes only work in the portable version of this app." :
            !IsLoaded || !model.Ready ? "Reading this PC first. This takes a few seconds." :
            model.CurrentScan == null ? "The scan did not finish. Press Scan PC to try again." :
            "You can look around, but changes are off. They need a supported Windows 11 version on a PC that is not managed by work or school.";
        if (!model.Ready || !model.Tools.Personal || !PersonalSettings.IsPortable)
        {
            HighlightPreset();
            FillPicks();
            return;
        }
        LoadRecovery();
        try
        {
            own = PersonalSettings.ChangedAlone();
            var plan = PersonalSettings.ReviewPreset(preset,Selection);
            var skipped = plan.Undo ? 0UL : Selection & ~plan.Backup.Selection.GetValueOrDefault();
            picks &= ~skipped;
            unsupported |= skipped;
            if (!GameProfiles.Debloating(plan.Backup.Profile))
            {
                Presets.IsEnabled = false;
                approvedPreset = plan.Undo ? plan : null;
                PresetTitle.Text = "An earlier gaming profile is active";
                PresetHint.Text = "Undo it first. After that you can choose a level.";
                PresetChanges.ItemsSource = plan.Changes.Select(x => new SettingRow(GameProfiles.Label(x.Id),$"{ValueName(x.From)} → {ValueName(x.To)}",""));
                ShowState("Good",Icons.Done);
                Finish();
                return;
            }
            if (plan.Backup.Profile != preset) picks = PresetSelection.Defaults(plan.Backup.Profile);
            preset = plan.Backup.Profile;
            Presets.IsEnabled = !plan.Undo;
            int count = plan.Changes.Count(x => x.From != x.To);
            string name = Edited ? "Custom" : preset.ToString();
            PresetTitle.Text = plan.Undo ? $"{preset} is active on this PC" :
                Selection == 0 ? "No settings selected yet" : count == 0 ? $"{name}: nothing left to change" :
                $"{name}: {count} setting{(count == 1 ? "" : "s")} will change";
            PresetHint.Text = plan.Undo ? $"{plan.Changes.Length} setting{(plan.Changes.Length == 1 ? " is" : "s are")} saved for Undo. Undo puts the original values back. Removed apps are on the Restore page." :
                Selection == 0 ? "Tick what you want below, or choose apps to remove." :
                count == 0 ? "Your PC already has these settings." :
                (Selection & PresetSelection.Bit(Preference.ReplayCapture)) != 0 ?
                    "This also turns off background game clips. You see the full list before anything changes." :
                    "You see the full list before anything changes. Some settings need you to sign out and back in.";
            PresetChanges.ItemsSource = plan.Changes.Select(x => new SettingRow(GameProfiles.Label(x.Id),
                x.From == x.To ? $"{ValueName(x.From)}, stays the same" : $"{ValueName(x.From)} → {ValueName(x.To)}",Preferences.Risk(x.Id)));
            if (plan.Undo) ShowState("Good",Icons.Done);
            int kept = System.Numerics.BitOperations.PopCount(skipped & own);
            if (kept>0) PresetHint.Text+=$" {kept} setting{(kept==1 ? "" : "s")} you already changed in Basic settings stay{(kept==1 ? "s" : "")} as {(kept==1 ? "it is" : "they are")}, with {(kept==1 ? "its" : "their")} own Undo there.";
            skipped &= ~own;
            if (skipped!=0)
                PresetHint.Text+=" Left out because this PC has values the app does not know: "+string.Join(", ",PresetSelection.Resolve(preset,skipped).Select(GameProfiles.Label))+".";
            approvedPreset = plan;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            PresetHint.Text = ex is InvalidOperationException ? ex.Message : "The app could not read your settings, so changes are off. Press Scan PC to try again.";
        }
        Finish();
    }

    sealed record SettingRow(string Label,string Change,string Risk);
    void ShowPresetState() => ShowState(PresetIcon.Tone,PresetIcon.Glyph);
    void ShowState(string tone,string glyph)
    {
        PresetIcon.Tone = tone;
        PresetIcon.Glyph = glyph;
        bool undo = approvedPreset?.Undo == true || !Presets.IsEnabled;
        UndoLine.Visibility = undo ? Visibility.Collapsed : Visibility.Visible;
        int look = System.Numerics.BitOperations.PopCount(picks & ~PresetSelection.WithoutAppearance(picks)) + LevelTweaks().Count(r => r.Tweak.Look);
        Appearance.ToolTip = look == 0 ? "This choice does not change how Windows looks." :
            Appearance.IsChecked == true ? $"Look changes are included: {look} for the taskbar, File Explorer, colors or motion." :
            "Look changes are left out. The taskbar, File Explorer, colors and motion stay as they are.";
    }

    async void RunPreset(object sender, RoutedEventArgs e)
    {
        if (!CanRun) return;
        var chosen = SelectedApps();
        if (chosen.IsEmpty)
        {
            var tweaks = HomeTweaks();
            if (approvedPreset is { CanCommit:true } plan) await SettingsOnly(plan,plan.Undo ? AppliedTweaks() : tweaks);
            else if (tweaks.Length > 0) await SettingsOnly(null,tweaks);
            return;
        }
        var settings = approvedPreset is { Undo:false, CanCommit:true } change ? change : null;
        await ConfirmRemoval(preset, settings, chosen, HomeTweaks());
    }

    async Task ConfirmRemoval(GameProfile profile, GamePlan? settings, System.Collections.Immutable.ImmutableArray<Removal> chosen, TweakRowView[]? tweaks = null)
    {
        tweaks ??= [];
        bool changes = settings != null || tweaks.Length > 0;
        var compare=ComparisonOption();
        bool verified=false;
        var list = new StackPanel();
        list.Children.Add(new TextBlock { Text=chosen.Length == 1 ? "This app will be removed" : $"These {chosen.Length} apps will be removed", Style=(Style)FindResource("CardTitle"), Margin=new Thickness(0,0,0,8) });
        foreach (var item in chosen)
        {
            var app = ProfileApps.Lookup(item.Family);
            list.Children.Add(new Border { Style=(Style)FindResource("Line"), Padding=new Thickness(0,8,0,8), Child=AppLabel(app,app.Impact,item.Identity) });
        }
        var lines = (settings == null ? [] : SettingsLines(settings)).Concat(TweakLines(tweaks));
        if (changes) list.Children.Add(new TextBlock { Text="These settings will change", Style=(Style)FindResource("CardTitle"), Margin=new Thickness(0,24,0,0) });
        if (!ReviewChanges(!changes ? $"Remove {chosen.Length} app{(chosen.Length == 1 ? "" : "s")}" : $"Apply settings and remove {chosen.Length} app{(chosen.Length == 1 ? "" : "s")}",
            "This account only. Removing an app can erase its data for good, and parts that only it used. Sync and back up first. " +
            "You may not be able to install every app again. Undo cannot bring back app data." +
            (tweaks.Any(r => r.Tweak.Admin) ? " Windows will ask for administrator permission for some tweaks." : ""),
            lines,!changes ? "Remove apps" : "Apply and remove",list,compare) || !AcceptRisk(tweaks)) return;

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
                return $"Stopped after {done.Count} of {chosen.Length} removals. Look at the Restore page. " +
                    "Windows must allow the removal and access to the Store. An app or a part it needs may have changed.";
            }
        },compare.IsChecked==true,()=>verified);
        if (tweaks.Length == 0) return;
        if (!verified) { PresetResult.Text += " The tweaks were not started."; return; }
        PresetResult.Text += " " + await RunHomeTweaks(tweaks);
    }

    async void UndoSettings(object sender, RoutedEventArgs e)
    {
        if (CanRun && approvedPreset is { Undo:true } plan) await SettingsOnly(plan,AppliedTweaks());
    }

    static IEnumerable<string> SettingsLines(GamePlan plan) => plan.Changes.Where(c=>c.From!=c.To)
        .Select(c=>$"{GameProfiles.Label(c.Id)}: {ValueName(c.From)} → {ValueName(c.To)}");

    // The callers pass words only, so the picture follows from what the confirm button says.
    static (string Glyph,string Tone) DialogMark(string title,string accept) =>
        title.Contains("restore point",StringComparison.Ordinal) ? (Icons.Shield,"Info") :
        title.Contains("Keep your apps",StringComparison.Ordinal) || title.StartsWith("Choose apps",StringComparison.Ordinal) ? (Icons.Apps,"Rose") :
        title.Contains("Add essentials",StringComparison.Ordinal) ? (Icons.Download,"Rose") :
        title.Contains("starting point",StringComparison.Ordinal) ? (Icons.Layers,"Accent") :
        accept.Split(' ')[0].TrimEnd('…') switch
        {
            "Remove" or "Clear" => (Icons.Delete,"Error"),
            "Undo" or "Restore" => (Icons.Undo,"Accent"),
            "Measure" => (Icons.Speed,"Orange"),
            "Check" => (Icons.Search,"Info"),
            "Done" or "Review" => (Icons.Info,"Info"),
            "Turn" => (Icons.History,"Info"),
            "Import" or "Analyze" => (Icons.Import,"Info"),
            _ when accept.EndsWith("remove",StringComparison.Ordinal) => (Icons.Delete,"Error"),
            _ => (Icons.CheckList,"Accent")
        };

    // One line of the list: "2. Step", "Setting: On → Off" or "Name  ·  Medium risk\nExplanation".
    FrameworkElement ReviewLine(string line)
    {
        var texts = line.Split('\n',2);
        var parts = texts[0].Split('·',StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        var risk = parts.Find(p => p is "Low risk" or "Medium risk" or "Moderate risk" or "High risk" or "Higher risk");
        if (risk != null) parts.Remove(risk);
        var action = parts.Count > 1 && parts[0] is "Turn on" or "Undo" or "Remove" or "Queue" ? parts[0] : null;
        if (action != null) parts.RemoveAt(0);
        var title = parts.Count > 0 ? parts[0] : "";
        var value = "";
        int arrow = title.IndexOf(" → ",StringComparison.Ordinal), colon = title.IndexOf(": ",StringComparison.Ordinal);
        if (colon > 0 && arrow > colon) (title,value) = (title[..colon],title[(colon+2)..]);
        var row = new Grid { ColumnDefinitions={ new() { Width=GridLength.Auto },new(),new() { Width=GridLength.Auto },new() { Width=GridLength.Auto } } };
        void Put(FrameworkElement part,int column,double gap) { part.Margin=new Thickness(gap,0,0,0); Grid.SetColumn(part,column); row.Children.Add(part); }
        int dot = title.IndexOf(". ",StringComparison.Ordinal);
        if (dot is 1 or 2 && int.TryParse(title[..dot],out int step))
        {
            row.Children.Add(new Pill { Text=step.ToString(),Tone="Info",Margin=new Thickness(0,0,12,0) });
            title = title[(dot+2)..];
        }
        var text = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        var detail = string.Join("  ·  ",parts.Skip(1).Concat(texts.Skip(1)));
        text.Children.Add(new TextBlock { Text=title, Style=(Style)FindResource(detail.Length > 0 ? "CardTitle" : "Body") });
        if (detail.Length > 0) text.Children.Add(new TextBlock { Text=detail, Style=(Style)FindResource("Hint"), Margin=new Thickness(0,2,0,0) });
        Put(text,1,0);
        if (value.Length > 0) Put(new TextBlock { Text=value, Style=(Style)FindResource("Hint"), VerticalAlignment=VerticalAlignment.Center },2,16);
        if (action != null) Put(new Pill { Text=action, Tone=action == "Remove" ? "Error" : "Info" },2,16);
        if (risk != null) Put(new RiskPill { Risk=risk },3,8);
        return row;
    }

    bool ReviewChanges(string title, string hint, IEnumerable<string> lines, string accept, StackPanel? content=null,CheckBox? option=null)
    {
        double tallest = Math.Max(320,Math.Min(640,ActualHeight));
        var dialog = new Window { Owner=this, Title=title, WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(680,ActualWidth), SizeToContent=SizeToContent.Height, MaxHeight=tallest, MinWidth=400, MinHeight=240,
            FontFamily=FontFamily, FontSize=FontSize, ShowInTaskbar=false };
        // Share the live theme tokens and control styles so pop-ups match the main window.
        dialog.Resources.MergedDictionaries.Add(Resources);
        dialog.SetResourceReference(BackgroundProperty,"Canvas");
        dialog.SetResourceReference(ForegroundProperty,"Ink");
        var body = new DockPanel { Margin=new Thickness(24) };
        dialog.Content=body;
        void Dock(FrameworkElement part,Dock side) { DockPanel.SetDock(part,side); body.Children.Add(part); }
        var (glyph,tone) = DialogMark(title,accept);
        var words = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        var name = title;
        if (title.Length > 5 && title[1..4] == " / " && int.TryParse(title[..1],out int step) && int.TryParse(title[4..5],out int steps))
        {
            name = title[5..].Trim();
            var bar = new System.Windows.Controls.Primitives.UniformGrid { Rows=1, Height=4, Margin=new Thickness(0,0,0,16) };
            for (int i=1;i<=steps;i++)
            {
                var piece = new Border { CornerRadius=new CornerRadius(2), Margin=new Thickness(i == 1 ? 0 : 3,0,i == steps ? 0 : 3,0) };
                piece.SetResourceReference(Border.BackgroundProperty,i <= step ? "Accent" : "Raised");
                bar.Children.Add(piece);
            }
            Dock(bar,System.Windows.Controls.Dock.Top);
            words.Children.Add(new TextBlock { Text=$"Step {step} of {steps}", Style=(Style)FindResource("Small") });
        }
        words.Children.Add(new TextBlock { Text=name, Style=(Style)FindResource("Title"), FontSize=21 });
        words.Children.Add(new TextBlock { Text=hint, Style=(Style)FindResource("Hint"), FontSize=14, Margin=new Thickness(0,4,0,0) });
        var intro = new DockPanel { Margin=new Thickness(0,0,0,16) };
        intro.Children.Add(new IconTile { Glyph=glyph, Tone=tone, Size=46, VerticalAlignment=VerticalAlignment.Top, Margin=new Thickness(0,0,16,0) });
        intro.Children.Add(words);
        Dock(intro,System.Windows.Controls.Dock.Top);
        var buttons = new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right,
            Margin=new Thickness(0,16,0,0) };
        var cancel = new Button { Content="Cancel", IsCancel=true, IsDefault=true, MinWidth=96, MinHeight=40, Margin=new Thickness(0,0,8,0) };
        cancel.Click += (_,_) => dialog.DialogResult=false;
        var confirm = new Button { Content=accept, Style=(Style)FindResource(tone == "Error" ? "Danger" : "Primary"), MinWidth=96, MinHeight=40 };
        confirm.Click += (_,_) => dialog.DialogResult=true;
        // A window that only shows something has one button, which also answers Esc.
        if (accept == "Done") confirm.IsCancel=confirm.IsDefault=true;
        else buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        Dock(buttons,System.Windows.Controls.Dock.Bottom);
        if(option!=null)
        {
            option.Margin=new Thickness(0);
            Dock(new Border { Style=(Style)FindResource("Card"), Margin=new Thickness(0,16,0,0), Padding=new Thickness(16,10,16,10), Child=option },System.Windows.Controls.Dock.Bottom);
        }
        var list = new StackPanel();
        if(content!=null) list.Children.Add(content);
        var rows = lines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(ReviewLine).ToArray();
        if(rows.Length>0)
        {
            var group = new StackPanel();
            foreach (var row in rows) group.Children.Add(new Border { Style=(Style)FindResource("Line"), Padding=new Thickness(0,10,0,10),
                BorderThickness=new Thickness(0,0,0,row == rows[^1] ? 0 : 1), Child=row });
            list.Children.Add(new Border { Style=(Style)FindResource("Card"), Padding=new Thickness(16,2,16,2), Margin=new Thickness(0,content == null ? 0 : 12,0,0), Child=group });
        }
        body.Children.Add(new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto, Content=list, Focusable=false });
        return dialog.ShowDialog() == true;
    }

    async Task<string> RunHomeTweaks(TweakRowView[] tweaks)
    {
        var job = NewJob(tweaks);
        SetWorking(true);
        try { await CommitTweaks(job,true); }
        finally { SetWorking(false); }
        return await FinishTweaks(job);
    }

    async Task SettingsOnly(GamePlan? plan,TweakRowView[] tweaks)
    {
        bool undo = plan?.Undo == true, verified = plan == null;
        var compare=ComparisonOption();
        if (!undo && !ReviewChanges("Apply settings","Your apps stay installed. The original values are saved first, so you can undo this." +
            (tweaks.Any(r => r.Tweak.Admin) ? " Windows will ask for administrator permission for some tweaks." : ""),
            (plan == null ? [] : SettingsLines(plan)).Concat(TweakLines(tweaks)),"Apply settings",option:compare) || !undo && !AcceptRisk(tweaks)) return;
        var job = NewJob(tweaks);
        SetWorking(true);
        try
        {
            bool measure=!undo && compare.IsChecked==true;
            if(measure && !await CaptureSnapshot(false))
            {
                PresetResult.Text="The before measurement was not saved, so nothing was changed.";
                return;
            }
            if(plan!=null) await model.Lab.ChangeGame(plan,()=>verified=true);
            if(verified && tweaks.Length>0) await CommitTweaks(job,true);
            if(measure && verified) await CaptureSnapshot(true);
        }
        finally { SetWorking(false); }
        var said = plan == null ? "" : model.Lab.Status;
        if (tweaks.Length > 0)
        {
            var result = verified ? await FinishTweaks(job) : "The tweaks were not started.";
            said = said.Length > 0 ? said+" "+result : result;
            model.Record(result);
        }
        PresetResult.Text = said;
    }
}
