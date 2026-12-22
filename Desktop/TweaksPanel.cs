using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    // Every option has a row from the start. Its controls are made when a group opens or a search finds it, so the window starts fast.
    class OptionRow(TweakGroupView group,string text,string risk,bool admin)
    {
        public readonly TweakGroupView Group=group;
        public readonly string Text=text,Risk=risk;
        public readonly bool Admin=admin;
        public bool Match=true;
        public Func<Border>? Build;
        public Border? Card;
    }
    sealed class TweakRowView(TweakGroupView group,Tweak tweak) : OptionRow(group,$"{tweak.Title} {tweak.Detail} {tweak.Group} {RiskWord(tweak.Risk)} risk"+(tweak.Admin ? " administrator" : ""),tweak.Risk,tweak.Admin)
    {
        public readonly Tweak Tweak=tweak;
        public bool On,Usable,Chosen;
        public TweakPlan? Plan;
        public string State="Reading…",Note="";
        public CheckBox? Switch;
        public TextBlock? Status,Extra;
    }
    sealed class TweakGroupView(string name,Expander box,StackPanel list,Border shell,TextBlock count,Pill picked)
    {
        public readonly string Name=name;
        public readonly Expander Box=box;
        public readonly StackPanel List=list;
        public readonly Border Shell=shell;
        public readonly TextBlock Count=count;
        public readonly Pill Picked=picked;
        public readonly List<OptionRow> Rows=[];
        public int Before;
        public bool Found;
    }
    readonly List<TweakRowView> tweakRows=[];
    readonly List<OptionRow> extraRows=[];
    readonly List<TweakGroupView> tweakGroups=[];
    readonly List<(TextBlock Heading,TweakGroupView[] Groups)> tweakSections=[];

    static string TweakAnchor(string group)=>"Tweaks"+string.Concat(group.Where(char.IsLetter));
    static string RiskWord(string risk)=>risk=="Moderate" ? "Medium" : risk;

    const string CleanupGroup="Removal and cleanup",PickerGroup="Personal choices";
    static readonly (string Title,(string Group,string Glyph,string Tone,string About)[] Groups)[] TweakTopics=
    [
        ("Look and desktop",
        [
            ("Taskbar",Icons.Taskbar,"Violet","Buttons, clock, search and small icons on the taskbar."),
            ("Start and windows",Icons.Start,"Violet","The Start menu, Alt+Tab and how windows snap."),
            ("File Explorer",Icons.Folder,"Violet","Which folder opens first, and what Explorer shows or hides."),
            ("Folders in File Explorer",Icons.List,"Violet","Folders under This PC and in the side panel."),
            ("Right-click menu",Icons.More,"Violet","Add or remove entries in the right-click menu."),
            ("Notifications and shortcuts",Icons.Bell,"Violet","Pop-up messages, nearby sharing and key shortcuts."),
            ("Mouse, keyboard and sound",Icons.Mouse,"Violet","Pointer speed, sounds, lights and plugged-in devices."),
            ("Wallpaper",Icons.Picture,"Violet","How your picture fits the screen and how often it changes."),
            ("Visual effects",Icons.Layers,"Violet","Animations, shadows and smooth text."),
            ("Date and region",Icons.Calendar,"Violet","Clock, dates, units and number signs."),
            (PickerGroup,Icons.Personalize,"Violet","Your own choices. Each one opens its page in Windows Settings.")
        ]),
        ("Privacy and ads",
        [
            ("Privacy and search",Icons.Lock,"Info","What Windows learns from you and where search looks."),
            ("Telemetry and AI",Icons.Robot,"Info","Usage data sent to Microsoft, Copilot, Recall and other AI."),
            ("Ads, Edge and other browsers",Icons.Blocked,"Rose","Promotions, the Store, OneDrive, Edge, Chrome and Brave."),
            ("App permissions",Icons.Camera,"Info","What apps may use, such as the camera and your files.")
        ]),
        ("Speed and power",
        [
            ("Performance",Icons.Speed,"Orange","Games, menus and background apps for your account."),
            ("System performance",Icons.Memory,"Orange","Processor time, starting up and drives for the whole PC."),
            ("Power plan",Icons.Battery,"Orange","Sleep, battery, fans and processor speed."),
            ("Graphics card",Icons.Display,"Orange","Driver settings for the graphics card in this PC."),
            ("Storage Sense",Icons.Storage,"Orange","When Windows cleans up files by itself.")
        ]),
        ("Windows and network",
        [
            ("Network",Icons.Network,"Cyan","DNS, connections and sharing with other PCs."),
            ("Sign-in and system",Icons.Person,"Info","The lock screen, starting up and scripts."),
            ("Windows services",Icons.Settings,"Info","Parts of Windows that run in the background."),
            ("Optional Windows features",Icons.Puzzle,"Info","Extra parts of Windows, such as Sandbox and Hyper-V.")
        ]),
        ("Take care here",
        [
            (TweakCatalog.ProtectionGroup,Icons.Shield,"Warning","Windows Update, Defender and questions before admin changes."),
            (CleanupGroup,Icons.Delete,"Error","Delete files or remove apps. The app cannot undo these.")
        ])
    ];

    TweakGroupView NewGroup(string name,string glyph,string tone,string about,string id)
    {
        TextBlock Text(string text,string style,HorizontalAlignment side=HorizontalAlignment.Left)=>new() { Text=text,Style=(Style)Resources[style],HorizontalAlignment=side };
        var count=Text("","Small",HorizontalAlignment.Right);
        count.TextAlignment=TextAlignment.Right;
        var picked=new Pill { Tone="Accent",Glyph=Icons.Check,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,4,0,0) };
        var side=new StackPanel { VerticalAlignment=VerticalAlignment.Center,MinWidth=116,Margin=new Thickness(12,0,8,0),Children={ count,picked } };
        var heading=new DockPanel { Margin=new Thickness(0,4,0,4) };
        var tile=new IconTile { Glyph=glyph,Tone=tone,Margin=new Thickness(0,0,14,0) };
        DockPanel.SetDock(tile,Dock.Left);
        DockPanel.SetDock(side,Dock.Right);
        heading.Children.Add(tile);
        heading.Children.Add(side);
        heading.Children.Add(new StackPanel { VerticalAlignment=VerticalAlignment.Center,Children={ Text(name,"CardTitle"),Text(about,"Hint") } });
        var list=new StackPanel();
        var box=new Expander { Header=heading,Content=list,Background=Brushes.Transparent,BorderBrush=Brushes.Transparent,HorizontalContentAlignment=HorizontalAlignment.Stretch };
        AutomationProperties.SetAutomationId(box,id);
        AutomationProperties.SetName(box,name);
        AutomationProperties.SetHelpText(box,about);
        var group=new TweakGroupView(name,box,list,new Border { Style=(Style)Resources["Card"],Padding=new Thickness(2),Child=box },count,picked);
        box.Expanded += (_,_)=>FillGroup(group);
        tweakGroups.Add(group);
        return group;
    }

    void FillGroup(TweakGroupView group)
    {
        int at=group.Before;
        foreach(var row in group.Rows)
        {
            if(row.Card==null && row.Match) group.List.Children.Insert(at,row.Card=row.Build!());
            if(row.Card==null) continue;
            row.Card.Visibility=row.Match ? Visibility.Visible : Visibility.Collapsed;
            at++;
        }
    }

    // Text, labels and one control. The two right columns have the same width in every row, so everything lines up.
    Border OptionLine(string title,string detail,Pill?[] pills,FrameworkElement control,out TextBlock note,double side,string? glyph=null)
    {
        note=new TextBlock { Style=(Style)Resources["Small"],Margin=new Thickness(0,2,0,0) };
        var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center,Children={ new TextBlock { Text=title,Style=(Style)Resources["CardTitle"] },
            new TextBlock { Text=detail,Style=(Style)Resources["Hint"],Margin=new Thickness(0,2,0,0) },note } };
        var line=new Grid { ColumnDefinitions={ new() { Width=GridLength.Auto },new(),new() { Width=GridLength.Auto },new() { Width=new(side) } } };
        if(glyph!=null) line.Children.Add(new IconTile { Glyph=glyph,Tone="Violet",Margin=new Thickness(0,0,14,0) });
        Grid.SetColumn(text,1);
        line.Children.Add(text);
        if(pills.Length>0)
        {
            var labels=new WrapPanel { ItemWidth=126,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(16,0,0,0) };
            labels.SetResourceReference(WidthProperty,"TweakLabels");
            foreach(var pill in pills) if(pill!=null) { pill.Margin=new Thickness(0,2,0,2); labels.Children.Add(pill); }
            Grid.SetColumn(labels,2);
            line.Children.Add(labels);
        }
        control.HorizontalAlignment=HorizontalAlignment.Right;
        control.VerticalAlignment=VerticalAlignment.Center;
        Grid.SetColumn(control,3);
        line.Children.Add(control);
        var card=new Border { Style=(Style)Resources["Line"],BorderThickness=new Thickness(0,1,0,0),Child=line };
        return card;
    }
    static void Say(TextBlock note,string text) { note.Text=text; note.Visibility=text.Length>0 ? Visibility.Visible : Visibility.Collapsed; }
    static Pill AdminPill()=>new() { Text="Administrator",Glyph=Icons.Admin,Tone="Info",ToolTip="Changes this for every account on this PC. Windows asks for permission." };

    Border GroupBanner(TweakGroupView group,string glyph,string tone,string text)
    {
        var icon=Look.Glyph(glyph,18,tone+"Ink");
        icon.Margin=new Thickness(0,0,12,0);
        DockPanel.SetDock(icon,Dock.Left);
        var banner=new Border { Style=(Style)Resources["Banner"],Margin=new Thickness(0,0,0,12),Child=new DockPanel { Children={ icon,new TextBlock { Text=text,Style=(Style)Resources["Body"],VerticalAlignment=VerticalAlignment.Center } } } };
        banner.SetResourceReference(Border.BackgroundProperty,tone+"Soft");
        group.List.Children.Add(banner);
        group.Before++;
        return banner;
    }

    void BuildTweaks()
    {
        TweakGroups.Resources["TweakLabels"]=252.0;
        // The open part keeps the color of its card.
        TweakGroups.Resources["ExpanderContentBackground"]=CustomRows.Resources["ExpanderContentBackground"]=Brushes.Transparent;
        TweakGroups.SizeChanged += (_,e)=>
        {
            // Narrow windows stack the labels, so the text keeps its room.
            double width=e.NewSize.Width<700 ? 126 : 252;
            if(e.WidthChanged && !width.Equals(TweakGroups.Resources["TweakLabels"])) TweakGroups.Resources["TweakLabels"]=width;
        };
        var known=TweakTopics.SelectMany(t=>t.Groups).Select(g=>g.Group).ToHashSet(StringComparer.Ordinal);
        var items=TweakCatalog.Items.Where(GraphicsCards.Fits).ToArray();
        foreach(var (title,groups) in TweakTopics)
        {
            var heading=new TextBlock { Text=title,Style=(Style)Resources["Title"],Margin=new Thickness(2,tweakSections.Count==0 ? 0 : 16,0,8) };
            TweakGroups.Children.Add(heading);
            var made=new List<TweakGroupView>();
            // A group without its own entry above still gets a place.
            foreach(var (name,glyph,tone,about) in title=="Windows and network" ? groups.Concat(items.Select(t=>t.Group).Distinct().Where(g=>!known.Contains(g)).Select(g=>(g,Icons.Sliders,"Info","More options."))) : groups)
            {
                if(name is not (PickerGroup or CleanupGroup) && !items.Any(t=>t.Group==name)) continue;
                var group=NewGroup(name,glyph,tone,about,name==CleanupGroup ? "OneWay" : name==PickerGroup ? "Pickers" : TweakAnchor(name));
                made.Add(group);
                TweakGroups.Children.Add(group.Shell);
                if(name==CleanupGroup) BuildOneWay(group);
                else if(name==PickerGroup) BuildPickers(group);
                else if(name==TweakCatalog.ProtectionGroup) GroupBanner(group,Icons.Warning,"Warning","These lower the protection of this PC. No preset ever selects the high-risk ones. Most people should leave them alone.");
            }
            tweakSections.Add((heading,[..made]));
        }
        foreach(var tweak in items)
        {
            var row=new TweakRowView(tweakGroups.Single(g=>g.Name==tweak.Group),tweak);
            row.Build=()=>BuildTweak(row);
            row.Group.Rows.Add(row);
            tweakRows.Add(row);
        }
        foreach(var group in tweakGroups) ShowGroupCount(group);
        ShowLevelSizes();
        FilterTweaks();
    }

    Border BuildTweak(TweakRowView row)
    {
        var tweak=row.Tweak;
        var toggle=new CheckBox { Style=(Style)Resources["Switch"],VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0),IsEnabled=row.Usable,IsChecked=row.Chosen };
        AutomationProperties.SetAutomationId(toggle,"Tweak"+tweak.Key);
        AutomationProperties.SetName(toggle,tweak.Title);
        AutomationProperties.SetHelpText(toggle,$"{RiskWord(tweak.Risk)} risk. {tweak.Detail}");
        // Checked, not Click: assistive tools toggle without a click.
        toggle.Checked += (_,_)=>{ Choose(row,true); ShowTweakCount(); };
        toggle.Unchecked += (_,_)=>{ Choose(row,false); ShowTweakCount(); };
        row.Switch=toggle;
        row.Status=new TextBlock { Style=(Style)Resources["Small"],VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Right };
        var card=OptionLine(tweak.Title,tweak.Detail,[new RiskPill { Risk=tweak.Risk },tweak.Admin ? AdminPill() : null],
            new StackPanel { Orientation=Orientation.Horizontal,Children={ row.Status,toggle } },out var note,144);
        row.Extra=note;
        ShowState(row);
        return card;
    }

    // Only marks the choice. Windows changes after the review.
    void Choose(TweakRowView row,bool on)
    {
        if(row.Chosen==on) return;
        row.Chosen=on;
        if(row.Switch!=null) row.Switch.IsChecked=on;
        // Two options for the same value, such as two DNS providers, cannot both be on.
        if(on && !loadingTweaks) foreach(var other in tweakRows.Where(r=>r.Usable && r.Chosen && r.Tweak.Clashes(row.Tweak))) Choose(other,false);
        ShowState(row);
    }

    static void ShowState(TweakRowView row)
    {
        if(row.Status==null) return;
        bool staged=Staged(row);
        row.Status.Text=staged ? row.On ? "Will turn off" : "Will turn on" : row.State;
        row.Status.SetResourceReference(TextBlock.ForegroundProperty,staged ? "Accent" : row.On ? "GoodInk" : "Muted");
        Say(row.Extra!,row.Note);
    }

    // No Undo, so these are buttons and not switches. One at a time.
    void BuildOneWay(TweakGroupView group)
    {
        GroupBanner(group,Icons.Warning,"Error","These delete or remove things for good. The app cannot undo them. Make a backup of anything you need first."+
            (AdminTweaks.Enabled ? "" : " The ones marked Administrator are locked in this preview."));
        foreach(var action in OneWay.Items)
        {
            var row=new OptionRow(group,$"{action.Title} {action.Detail} {RiskWord(action.Risk)} risk removal cleanup no undo"+(action.Admin ? " administrator" : ""),action.Risk,action.Admin);
            row.Build=()=>BuildOnce(action);
            group.Rows.Add(row);
            extraRows.Add(row);
        }
    }
    Border BuildOnce(OneWayAction action)
    {
        bool remove=action.Key.StartsWith("Remove",StringComparison.Ordinal),locked=action.Admin && !AdminTweaks.Enabled;
        var run=new Button { Content=remove ? "Remove" : "Run",Style=(Style)Resources["Danger"],MinWidth=104,IsEnabled=!locked }.With(locked ? Icons.Lock : remove ? Icons.Delete : Icons.Play);
        if(locked) { run.ToolTip="Locked in this preview"; ToolTipService.SetShowOnDisabled(run,true); }
        AutomationProperties.SetAutomationId(run,"Once"+action.Key);
        AutomationProperties.SetName(run,action.Title);
        AutomationProperties.SetHelpText(run,$"{RiskWord(action.Risk)} risk. {action.Detail} Cannot be undone.");
        var card=OptionLine(action.Title,action.Detail,[new RiskPill { Risk=action.Risk },new Pill { Text="No Undo",Glyph=Icons.Blocked,Tone="Error" },action.Admin ? AdminPill() : null],run,out var note,116);
        Say(note,"");
        run.Click += async (_,_)=>
        {
            if(!CanUseApps) { Say(note,"Finish the scan first. This needs the portable app on a supported personal PC."); return; }
            if(MessageBox.Show(this,$"{action.Title}?\n\n{action.Detail}\n\nThis cannot be undone from the app.","No Undo",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            SetWorking(true);
            try
            {
                TweakResult.Text=action.Admin ? await OneWayActions.Launch(action) switch { 0=>action.Title+" finished.",3=>"Canceled. Nothing changed.",_=>action.Title+" did not finish." } : await Task.Run(()=>OneWayActions.Run(action));
            }
            catch(Win32Exception) { TweakResult.Text="Administrator permission was not given."; }
            catch(Exception ex) when(ex is not OutOfMemoryException) { TweakResult.Text=action.Title+" did not finish. "+ex.Message; }
            finally { SetWorking(false); }
            Say(note,TweakResult.Text);
            model.Record(TweakResult.Text);
        };
        return card;
    }

    // Free choices such as a language or a picture. Windows has its own page for each.
    static readonly (string Key,string Glyph,string Title,string Detail,string Page)[] Pickers=
    [
        ("TimeZone",Icons.Clock,"Time zone and clock","Choose your time zone and sync the clock.","ms-settings:dateandtime"),
        ("Language",Icons.Keyboard,"Display language and keyboard","Add languages and keyboard layouts.","ms-settings:regionlanguage"),
        ("Region",Icons.Network,"Country and regional format","Dates, numbers and currency.","ms-settings:regionformatting"),
        ("Wallpaper",Icons.Picture,"Wallpaper and slideshow","Choose a picture, album, color or Spotlight.","ms-settings:personalization-background"),
        ("Color",Icons.Colors,"Colors and accent","Choose your accent color.","ms-settings:colors"),
        ("LockPicture",Icons.Lock,"Lock screen picture","Choose a picture or slideshow.","ms-settings:lockscreen")
    ];
    void BuildPickers(TweakGroupView group)
    {
        foreach(var (key,glyph,title,detail,page) in Pickers)
        {
            var row=new OptionRow(group,$"{title} {detail} personal","",false);
            row.Build=()=>
            {
                var open=new Button { Content="Open",ToolTip="Opens Windows Settings",MinWidth=104 }.With(Icons.Open);
                AutomationProperties.SetAutomationId(open,"Pick"+key);
                AutomationProperties.SetName(open,"Open "+title);
                var card=OptionLine(title,detail,[],open,out var note,116,glyph);
                Say(note,"");
                open.Click += (_,_)=>
                {
                    Say(note,"");
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(page) { UseShellExecute=true })?.Dispose(); }
                    catch(Win32Exception) { Say(note,"Windows Settings could not open."); }
                };
                return card;
            };
            group.Rows.Add(row);
            extraRows.Add(row);
        }
    }

    bool loadingTweaks;

    static bool Staged(TweakRowView row)=>row.Usable && row.Chosen!=row.On;

    Task? tweakLoad;
    Task LoadTweaks() => tweakLoad is { IsCompleted:false } running ? running : tweakLoad=ReadTweaks();
    async Task ReadTweaks()
    {
        bool ready=CanUseApps;
        // A read that cannot finish leaves its own row unavailable, never the page.
        string[] home=[];
        var plans=await Task.Run(()=>
        {
            try { home=[..PersonalSettings.HomeTweaks()]; } catch(Exception ex) when(ex is not OutOfMemoryException) { }
            return tweakRows.Select(r=>r.Tweak).ToDictionary(t=>t.Key,t=>
        {
            try { return (Known:true,Plan:PersonalSettings.InspectTweak(t),Other:""); }
            catch(TweakClashException ex) { return (Known:true,Plan:null,ex.Other); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { return (Known:false,Plan:null,Other:""); }
        });
        });
        loadingTweaks=true;
        foreach(var row in tweakRows)
        {
            var (known,plan,other)=plans[row.Tweak.Key];
            bool locked=row.Admin && !AdminTweaks.Enabled;
            row.Plan=plan;
            row.On=plan is { Undo:true } or { Already:true } || known && plan==null && PersonalSettings.TweakSaved(row.Tweak);
            row.Usable=ready && known && !locked && plan is not { Already:true };
            (row.State,row.Note)=other.Length>0 ? ("Off",$"Turning this on turns off \"{other}\".") :
                !known ? ("Not available","Not on this PC, or changed in a way the app cannot undo.") :
                plan==null ? row.On ? ("On","Undo is saved.") : ("Off","May be set elsewhere. Checked again before any change.") :
                plan.Undo ? ("On",plan.Changed==plan.Rows.Length ? "Undo is saved." : $"{plan.Rows.Length-plan.Changed} of {plan.Rows.Length} values changed since. Undo leaves those alone.") :
                plan.Already ? ("Already on","Set before this app, so there is nothing to undo here.") : ("Off","");
            if(locked && known) row.State+=", locked";
            Choose(row,row.On);
            if(row.Switch!=null) row.Switch.IsEnabled=row.Usable;
            ShowState(row);
        }
        loadingTweaks=false;
        foreach(var (count,profile) in new[]{(LightCount,GameProfile.Light),(MediumCount,GameProfile.Medium),(HeavyCount,GameProfile.Heavy)})
        {
            var keys=TweakCatalog.Preset(profile);
            var set=tweakRows.Where(r=>keys.Contains(r.Tweak.Key)).ToArray();
            int size=LevelSize(profile,true),on=set.Count(r=>r.On && (!r.Admin || AdminTweaks.Enabled)),locked=set.Count(r=>r.Admin && !AdminTweaks.Enabled);
            count.Text=$"{size} tweaks"+(ready && on>0 ? $", {on} already on" : "");
            count.ToolTip=ready && locked>0 ? $"{locked} more need administrator permission and are locked in this preview" : null;
        }
        TweakNotice.Text=(ready ? "Turn on what you want, then review it. Every change saves the original first, and turning it off again puts the original back." :
            "You can read the list. Changes need the portable app, a finished scan and a supported personal PC.")+(AdminTweaks.Enabled ? "" : " Options marked Administrator are locked in this preview.");
        FilterTweaks();
        homeKeys=home;
        homeRead=ready;
        if(pickNext is { } level && Nav.SelectedItem==TweakPage) { pickNext=null; PickLevel(level); }
        ShowTweakCount();
        if(Nav.SelectedItem==OverviewPage && !runningPreset) { ShowPresetState(); ShowHomeTweaks(); }
    }

    void ShowGroupCount(TweakGroupView group)
    {
        var own=group.Rows.OfType<TweakRowView>().ToArray();
        int match=group.Rows.Count(r=>r.Match),total=group.Rows.Count,picked=own.Count(Staged);
        var all=$"{total} {(own.Length>0 ? "options" : group.Name==CleanupGroup ? "actions" : "pages")}";
        group.Count.Text=match<total ? $"{match} of {all}" : own.Length>0 ? $"{all}, {own.Count(r=>r.On)} on" : group.Name==CleanupGroup ? all+", no Undo" : all;
        group.Picked.Text=picked>0 ? picked+" selected" : "";
    }

    void ShowTweakCount()
    {
        int count=tweakRows.Count(Staged);
        bool show=count>0 && Nav.SelectedItem==TweakPage;
        TweakBar.Visibility=show ? Visibility.Visible : Visibility.Collapsed;
        // The list ends above the bar, so no switch is ever behind it.
        Scroll.Margin=new Thickness(0,0,0,show ? TweakBar.Height+12 : 0);
        TweakBar.IsEnabled=!runningPreset;
        TweakPicked.Text=count==1 ? "1 change selected" : $"{count} changes selected";
        TweakApply.Content=count==1 ? "Review 1 change" : $"Review {count} changes";
        TweakApply.IsEnabled=count>0 && CanUseApps;
        foreach(var group in tweakGroups) ShowGroupCount(group);
        FilterOn.Tag=tweakRows.Count(IsOn).ToString();
    }

    void PickTweaks(object sender,RoutedEventArgs e)
    {
        if(sender is not Button { Tag:string name } || !Enum.TryParse<GameProfile>(name,out var profile)) return;
        PickLevel(profile);
    }
    void PickLevel(GameProfile profile)
    {
        var keys=TweakCatalog.Preset(profile);
        // Adds the preset to what is already on. It never stages an Undo.
        foreach(var row in tweakRows.Where(r=>r.Usable)) Choose(row,row.On || keys.Contains(row.Tweak.Key));
        ShowTweakCount();
        TweakResult.Text=(tweakRows.Any(Staged) ? $"{profile} selected. Nothing changes until you review it." : $"{profile} has nothing new to select right now.")+(AdminTweaks.Enabled ? "" : " Administrator options are locked in this preview.");
    }

    void ResetTweaks(object sender,RoutedEventArgs e)
    {
        foreach(var row in tweakRows) Choose(row,row.On);
        TweakResult.Text="";
        ShowTweakCount();
    }

    void SearchTweaks(object sender,TextChangedEventArgs e)=>FilterTweaks();
    void FilterClick(object sender,RoutedEventArgs e)=>FilterTweaks();
    void ClearSearch(object sender,RoutedEventArgs e) { TweakQuery.Clear(); TweakQuery.Focus(); }
    void ShowAllTweaks(object sender,RoutedEventArgs e)
    {
        FilterAll.IsChecked=true;
        TweakQuery.Clear();
        TweakQuery.Focus();
    }

    // A broad search would open hundreds of rows at once. Past this many the groups stay closed and show how many fit.
    const int OpenLimit=80;
    static bool IsOn(OptionRow row)=>row is TweakRowView { On:true } or TweakRowView { Chosen:true };
    void FilterTweaks()
    {
        if(tweakSections.Count<TweakTopics.Length) return;
        var kinds=new (RadioButton Chip,Func<OptionRow,bool> Test)[]{(FilterAll,_=>true),(FilterOn,IsOn),(FilterSafe,r=>r is TweakRowView { Risk:"Low" }),(FilterAdmin,r=>r.Admin),(FilterHigh,r=>r.Risk=="High")};
        foreach(var (chip,test) in kinds) chip.Tag=tweakGroups.Sum(g=>g.Rows.Count(test)).ToString();
        var kind=kinds.First(k=>k.Chip.IsChecked==true).Test;
        var words=TweakQuery.Text.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        bool narrowed=words.Length>0 || FilterAll.IsChecked!=true;
        int total=0;
        foreach(var row in tweakGroups.SelectMany(g=>g.Rows))
        {
            row.Match=kind(row) && words.All(w=>row.Text.Contains(w,StringComparison.CurrentCultureIgnoreCase));
            if(row.Match) total++;
        }
        bool open=narrowed && total<=OpenLimit;
        foreach(var group in tweakGroups)
        {
            bool any=group.Rows.Any(r=>r.Match);
            group.Shell.Visibility=any ? Visibility.Visible : Visibility.Collapsed;
            if(open && any) { group.Found|=!group.Box.IsExpanded; FillGroup(group); group.Box.IsExpanded=true; }
            // Only what the search opened closes again.
            else if(group.Found) { group.Found=false; group.Box.IsExpanded=false; }
            if(group.Box.IsExpanded) FillGroup(group);
            ShowGroupCount(group);
        }
        foreach(var (heading,groups) in tweakSections) heading.Visibility=groups.Any(g=>g.Shell.Visibility==Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
        ClearQuery.Visibility=TweakQuery.Text.Length>0 ? Visibility.Visible : Visibility.Collapsed;
        FoundLine.Text=!narrowed || total==0 ? "" : total==1 ? "1 option found." : total>OpenLimit ? $"{total} options found. Open a group to see them, or type more to narrow it down." : $"{total} options found.";
        NothingFound.Visibility=total==0 ? Visibility.Visible : Visibility.Collapsed;
        NothingTitle.Text=words.Length>0 ? $"Nothing found for \"{TweakQuery.Text.Trim()}\"" : "None of these options is on";
        NothingHint.Text=words.Length==0 ? "Show all options and pick the ones you want." :
            FilterAll.IsChecked==true ? "Try one short word, such as Edge, sleep or taskbar." : "A filter is on too. Show all options, or try one short word, such as Edge, sleep or taskbar.";
    }

    async void ApplyTweaks(object sender,RoutedEventArgs e)
    {
        var chosen=tweakRows.Where(Staged).ToArray();
        if(chosen.Length==0 || !CanUseApps || Nav.SelectedItem!=TweakPage) return;
        var lines=TweakLines(chosen);
        if(!ReviewChanges("Review changes",chosen.Any(r=>r.Tweak.Admin) ? "Windows will ask for administrator permission for some of these." :
            "Only your account changes. Originals are saved first.",lines,"Continue")) return;
        if(!AcceptRisk(chosen)) return;

        var job=NewJob(chosen);
        SetWorking(true);
        try { await CommitTweaks(job,false); }
        finally { SetWorking(false); }
        TweakResult.Text=await FinishTweaks(job);
        model.Record(TweakResult.Text);
        TweakResult.BringIntoView();
    }
}
