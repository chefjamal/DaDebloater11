using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    void ChooseApps(object sender,RoutedEventArgs e)
    {
        InventoryPanel.SelectedIndex=0;
        Nav.SelectedItem=DebloatPage;
    }

    void ShowAppMenu(object sender,RoutedEventArgs e)
    {
        var menu=new ContextMenu { PlacementTarget=(Button)sender,Placement=System.Windows.Controls.Primitives.PlacementMode.Top };
        void Add(string text,string glyph,string tip,RoutedEventHandler action)
        {
            var item=Look.Item(text,glyph);
            item.ToolTip=tip;
            item.Click+=action;
            menu.Items.Add(item);
        }
        if (model.Apps.HasPlan) Add("Choose apps to keep",Icons.CheckList,"Go through every app that can be removed in one list.",ChooseKeep);
        else Add("Review plan",Icons.View,"See what the last scan found and the apps you selected.",ReviewClick);
        Add("Restore apps",Icons.Undo,"Bring back apps you removed with this app.",GoToRecovery);
        Add("Fewer promotions",Icons.Bell,"Pick the settings that turn off tips and offers in Windows.",ReviewPromotions);
        Add("Installed apps",Icons.Open,"Open the Windows page where you uninstall any program.",InstalledApps);
        menu.IsOpen=true;
    }

    static void PressRow(AppRow row)
    {
        if (row.Result.Selectable) row.Selected=!row.Selected;
        else row.Expanded=!row.Expanded;
    }
    void AppRowClick(object sender,MouseButtonEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext:AppRow row }) return;
        for (var part=e.OriginalSource as DependencyObject; part is Visual and not ListBoxItem; part=VisualTreeHelper.GetParent(part))
            if (part is FrameworkElement { Name:"Info" }) return;
        PressRow(row);
    }
    void AppRowKey(object sender,KeyEventArgs e)
    {
        if (e.OriginalSource is not ListBoxItem { DataContext:AppRow row }) return;
        if (e.Key==Key.Space) PressRow(row);
        else if (e.Key==Key.Enter) row.Expanded=!row.Expanded;
        else return;
        e.Handled=true;
    }

    const string ShellNeeds="Finish a scan in the portable app first. It needs a supported Windows 11 PC that no company or school manages.";
    bool ShellReady()
    {
        if (CanUseApps && Nav.SelectedItem==DebloatPage && ShellTab.IsSelected) return true;
        ShellStatus.Text=ShellNeeds;
        return false;
    }

    StackPanel ShellText(string title,string line)
    {
        var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,0,12,0) };
        text.Children.Add(new TextBlock { Text=title,Style=(Style)FindResource("CardTitle") });
        text.Children.Add(new TextBlock { Text=line,Style=(Style)FindResource("Hint"),Margin=new Thickness(0,2,0,0) });
        return text;
    }
    // Fixed columns keep the states and buttons of both lists in line.
    Border ShellRow(FrameworkElement icon,string title,string line,Pill? state,System.Windows.Controls.Primitives.ButtonBase button)
    {
        var row=new Grid();
        foreach (var width in new[] { GridLength.Auto,new GridLength(1,GridUnitType.Star),new GridLength(130),new GridLength(140) })
            row.ColumnDefinitions.Add(new() { Width=width });
        button.VerticalAlignment=VerticalAlignment.Center;
        button.HorizontalAlignment=HorizontalAlignment.Right;
        AutomationProperties.SetName(button,button is CheckBox ? title : $"{button.Content}: {title}");
        var parts=new FrameworkElement?[] { icon,ShellText(title,line),state,button };
        for (int i=0;i<parts.Length;i++) if(parts[i]!=null) { Grid.SetColumn(parts[i],i); row.Children.Add(parts[i]); }
        return new Border { Style=(Style)FindResource("Card"),Padding=new Thickness(16,7,16,7),Margin=new Thickness(0,0,0,6),Child=row };
    }
    // The switch shows what is true now. It moves after the change is confirmed and the list is read again.
    CheckBox ShellSwitch(bool on,string tip,bool enabled)
    {
        var flip=new CheckBox { Style=(Style)FindResource("Switch"),Content=on ? "On" : "Off",IsChecked=on,ToolTip=tip,IsEnabled=enabled };
        ToolTipService.SetShowOnDisabled(flip,true);
        flip.Click += (_,_) => flip.IsChecked=on;
        return flip;
    }
    Border ShellEmpty(string glyph,string title,string line) => new() { Style=(Style)FindResource("Card"),
        Child=new DockPanel { Children={ new IconTile { Glyph=glyph,Tone="Neutral" },ShellText(title,line) } } };

    void RefreshStartup(object sender,RoutedEventArgs e) => LoadStartup();
    void LoadStartup()
    {
        StartupRows.Children.Clear();
        RuleButtons.Children.Clear();
        if (!ShellReady())
        {
            RuleButtons.Children.Add(ShellEmpty(Icons.Start,"No Start menu options yet","They appear here after a scan."));
            StartupRows.Children.Add(ShellEmpty(Icons.Power,"No startup apps yet","They appear here after a scan."));
            return;
        }
        if (ShellStatus.Text==ShellNeeds) ShellStatus.Text="";
        try
        {
            foreach (var rule in Enum.GetValues<StartRule>())
            {
                if (rule==StartRule.SearchHistory) continue;
                var info=StartRules.Describe(rule);
                StartAction? action=null;
                var blocked="Windows did not return this setting.";
                try { action=PersonalSettings.ReviewStart(rule); }
                catch(InvalidOperationException ex) { blocked=ex.Message; }
                catch(Exception ex) when (ex is not OutOfMemoryException) { }
                bool clear=action==StartAction.ClearBackup;
                bool undo=action==StartAction.Restore;
                bool hidden=undo || action==null && blocked.StartsWith("Already off",StringComparison.Ordinal);
                var name=rule==StartRule.RecentSection ? "Recent section" : "Recently added apps";
                System.Windows.Controls.Primitives.ButtonBase button=clear ? new Button { Content="Clear backup",ToolTip=info.Effect }.With(Icons.Broom) :
                    ShellSwitch(!hidden,undo ? "Puts your previous setting back" : info.Effect,action.HasValue);
                button.Click += async (_,_) =>
                {
                    if (action==null || !ShellReady() || !ReviewChanges(info.Title,"Current account only. This is the same switch as in Windows Settings.",
                        [clear ? "The original value is already in place. Only the saved backup will be cleared." : undo ? "Restore your previous Windows Settings value." : info.Effect],clear ? "Clear backup" : undo ? "Restore" : "Apply")) return;
                    await ShellWork(()=> { PersonalSettings.ToggleStartRule(rule,action.Value); return clear ? "Backup cleared. Start was unchanged." : "Done. Open Start to see the change."; });
                };
                RuleButtons.Children.Add(ShellRow(new IconTile { Glyph=rule==StartRule.RecentSection ? Icons.History : Icons.Apps,Tone="Violet" },name,
                    action==null ? blocked : clear ? "Your original setting is back. Only a saved backup is left." : undo ? "Hidden by this app. The switch shows it again." : "Shown in the Start menu. Apps stay installed when you hide it.",
                    action==null && !hidden ? new Pill { Text="Not available",Glyph=Icons.Blocked } : null,button));
            }
            var rows=new List<(bool On,string Name,Border Row)>();
            foreach (var review in PersonalSettings.StartupList())
            {
                var (state,line)=review.State switch
                {
                    "Enabled at sign-in" => ("On","Starts when you sign in."),
                    "Disabled here" => ("Off","You turned this off here. The switch lets it start again."),
                    "Pending recovery" => ("On","An earlier change did not finish. Undo clears it."),
                    "Changed outside this app" => ("Changed","Something else changed this. Check Windows Settings, under Apps, Startup."),
                    _ => (review.On ? "On" : "Off",review.On ? "Starts when you sign in. Switch it in Windows Settings." : "Does not start by itself.")
                };
                bool here=review.Undo || review.Available;
                bool pending=review.State=="Pending recovery" || state=="Changed";
                System.Windows.Controls.Primitives.ButtonBase button=!here ? WindowsSwitch(state=="On") : pending ?
                    new Button { Content="Undo",ToolTip=review.State,IsEnabled=review.Available }.With(Icons.Undo) : ShellSwitch(state=="On",review.Undo ? "Lets it start again" : "Stops it from starting when you sign in",review.Available);
                if (review.Undo || review.Available) button.Click += async (_,_) =>
                {
                    if (!ShellReady() || !ReviewChanges(review.Undo ? "Restore startup" : "Turn off at sign-in",
                        "Only this account changes. Running programs stay open. This may stop sync, password autofill or a media server at sign-in. Check the publisher in Task Manager first.",[review.Item.Name,review.Item.Key],
                        review.Undo ? "Restore" : "Turn off")) return;
                    await ShellWork(()=> { PersonalSettings.ToggleStartup(review); return "Done. This applies the next time you sign in."; });
                };
                rows.Add((review.On,review.Item.Name,ShellRow(StartupMark(review.Item.Name),review.Item.Name,line,
                    !pending ? null : new Pill { Text=state,Glyph=state=="On" ? Icons.Check : state=="Off" ? Icons.Clear : Icons.Info,Tone=state=="On" ? "Good" : "Neutral" },button)));
            }
            var (others,complete)=PersonalSettings.OtherStartup();
            foreach (var entry in others)
            {
                CheckBox flip;
                if (entry.CanSwitch)
                {
                    flip=ShellSwitch(entry.On,entry.Undo ? "Lets it start again" : "Stops it from starting when you sign in",true);
                    flip.Click += async (_,_) =>
                    {
                        if (!ShellReady() || !ReviewChanges(entry.Undo ? "Restore startup" : "Turn off at sign-in","Only this account changes. The app stays installed and running programs stay open.",[entry.Name],entry.Undo ? "Restore" : "Turn off")) return;
                        await ShellWork(()=> { PersonalSettings.ToggleAppStartup(entry); return "Done. This applies the next time you sign in."; });
                    };
                }
                else flip=WindowsSwitch(entry.On);
                rows.Add((entry.On,entry.Name,ShellRow(StartupMark(entry.Name),entry.Name,entry.Where+(entry.On ? " · Starts when you sign in." : entry.Undo ? " · You turned this off here." : " · Does not start by itself."),null,flip)));
            }
            foreach (var row in rows.OrderByDescending(r=>r.On).ThenBy(r=>r.Name,StringComparer.CurrentCultureIgnoreCase)) StartupRows.Children.Add(row.Row);
            if (!complete) ShellStatus.Text="Windows did not share every startup entry. Check Windows Settings, under Apps, Startup.";
            if (StartupRows.Children.Count==0)
                StartupRows.Children.Add(ShellEmpty(Icons.Power,"Nothing starts when you sign in","Windows lists no startup apps for this account."));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { ShellStatus.Text="The startup settings could not be read. Scan the PC, then press Refresh."; }
    }

    // Same look as the others. This one belongs to everyone or to a policy, so pressing it opens the Windows page.
    CheckBox WindowsSwitch(bool on)
    {
        var flip=ShellSwitch(on,"Opens the Windows page for startup apps, where you can switch it",true);
        flip.Click += (_,_) => OpenShellPage("ms-settings:startupapps");
        return flip;
    }
    static Viewbox StartupMark(string name) => new() { Width=32,Height=32,Child=new AppMark { Label=name,Margin=default } };

    async Task ShellWork(Func<string> action)
    {
        if (!ShellReady()) return;
        SetWorking(true);
        ShellStatus.Text="Checking Windows…";
        try { ShellStatus.Text=await Task.Run(action); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShellStatus.Text=ex is InvalidOperationException && !string.IsNullOrEmpty(ex.Message) ? ex.Message :
                "Windows did not confirm this change. Check the setting and any Undo below.";
        }
        finally { SetWorking(false); LoadStartup(); }
    }

    // Pins can only change through an admin policy. Send people to the Windows page instead.
    void OpenStartSettings(object sender,RoutedEventArgs e) => OpenShellPage("ms-settings:personalization-start");
    void OpenShellPage(string page)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(page) { UseShellExecute=true })?.Dispose(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { ShellStatus.Text="Windows Settings could not be opened."; }
    }
}
