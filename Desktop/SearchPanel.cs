using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DaDebloater11;

// One search for every page. A result only opens the right place, it never changes anything.
public partial class MainWindow
{
    sealed record Hit(string Title,string Detail,string Place,string Glyph,string Tone,Action Open) : Findable(Title,Detail,Place);

    static readonly (string Name,string Words)[] PrivacyPlaces=
    [
        ("Advertising ID and suggestions","ads tracking"),("Diagnostics and personalized experiences","telemetry data"),("Start recommendations","tips promotions"),
        ("Tips and notifications","messages"),("Activity history","timeline"),("Camera","webcam apps"),("Microphone","voice apps"),("Location","maps apps"),
        ("Account information","name picture apps"),("Online speech recognition","voice dictation"),("Typing personalization","keyboard dictionary")
    ];
    Hit[]? fixedHits;

    Hit[] FixedHits()
    {
        var hits=new List<Hit>();
        foreach(var page in Nav.Items.OfType<ListBoxItem>().Where(p=>p.Tag is string))
            hits.Add(new((string)page.Content,page.ToolTip as string ?? "","Page",(string)page.Tag,Look.GetTint(page),()=>Nav.SelectedItem=page));
        void Go(string title,string detail,string place,string glyph,string tone,ListBoxItem page,Func<FrameworkElement?> target)=>
            hits.Add(new(title,detail,place,glyph,tone,()=> { Nav.SelectedItem=page; Reveal(target); }));
        Go("Analyze all drives","Checks every drive. Defragment, trim, SSD.","Tools",Icons.Storage,"Cyan",ToolkitPage,()=>AnalyzeDrives);
        Go("Optimize all drives","Trims SSDs and defragments hard drives.","Tools",Icons.Storage,"Cyan",ToolkitPage,()=>OptimizeDrives);
        foreach(var tile in ToolChecks.Children.OfType<Button>().Concat(ToolSetup.Children.OfType<Button>()))
            Go(AutomationProperties.GetName(tile),AutomationProperties.GetHelpText(tile),"Tools",Icons.Tools,"Info",ToolkitPage,()=>tile);
        Go("Power plan","Choose between saving power and full speed.","PC info",Icons.Chip,"Info",InfoPage,()=>null);
        hits.Add(new("Startup apps","Choose what starts when you sign in.","Apps & startup",Icons.Power,"Orange",()=> { Nav.SelectedItem=DebloatPage; InventoryPanel.SelectedItem=ShellTab; }));
        hits.Add(new("Cleanup check","Counts what is left to clean on this PC.","Apps & startup",Icons.Broom,"Accent",()=> { Nav.SelectedItem=DebloatPage; InventoryPanel.SelectedItem=GuideTab; }));
        hits.Add(new("Theme","Dark and light colors for this app.","This app",Icons.Colors,"Violet",()=>Dispatcher.BeginInvoke(DispatcherPriority.Background,()=> { FillThemes(); ThemePopup.IsOpen=true; })));

        foreach(var (title,detail,topic,glyph,tone) in ActionsPanel.Searchable())
            hits.Add(new(title,detail,"Basic settings · "+topic,glyph,tone,()=> { Nav.SelectedItem=OptimizePage; Actions.FindSetting(title); }));
        if(lookRows.Count==0) LoadCustom();
        foreach(var (title,detail,_) in lookRows)
            Go(title,detail,"Look & feel",Icons.Colors,"Violet",CustomPage,()=>lookRows.FirstOrDefault(r=>r.Title==title).Card);
        foreach(var (name,words) in PrivacyPlaces) Go(name,words,"Privacy",Icons.Lock,"Info",PrivacyPage,()=>null);

        var looks=TweakTopics.SelectMany(t=>t.Groups).ToDictionary(g=>g.Group);
        void Tweak(string title,string detail,string group)
        {
            var (glyph,tone)=looks.TryGetValue(group,out var look) ? (look.Glyph,look.Tone) : (Icons.Sliders,"Info");
            hits.Add(new(title,detail,"All tweaks · "+group,glyph,tone,()=>
            {
                Nav.SelectedItem=TweakPage;
                FilterAll.IsChecked=true;
                TweakQuery.Text=title;
                Reveal(()=>TweakQuery,true);
            }));
        }
        // Interruptions are listed under Basic settings, so they show up once.
        foreach(var row in tweakRows.Where(r=>!Annoyance.Items.Any(a=>a.Key==r.Tweak.Key))) Tweak(row.Tweak.Title,row.Tweak.Detail,row.Tweak.Group);
        foreach(var action in OneWay.Items) Tweak(action.Title,action.Detail,CleanupGroup);
        foreach(var pick in Pickers) Tweak(pick.Title,pick.Detail,PickerGroup);

        foreach(var tool in ToolDirectory.Items)
            Go(tool.Title,tool.Detail,"Windows shortcuts",Icons.Open,"Info",ToolkitPage,()=> { ToolQuery.Text=tool.Title; return ToolQuery; });
        foreach(var app in SoftwareCatalog.Items)
            hits.Add(new(app.Name,app.Category,"Install apps",Icons.Download,"Rose",()=> { Nav.SelectedItem=InstallPage; Actions.FindApp(app.Name); }));
        return [..hits];
    }

    IEnumerable<Hit> InstalledHits()=>model.Apps.All.DistinctBy(r=>r.Result.App.Name).Select(row=>new Hit(row.Result.App.Name,row.Result.App.Publisher,"On this PC",Icons.Apps,"Accent",()=>
    {
        Nav.SelectedItem=DebloatPage;
        InventoryPanel.SelectedIndex=0;
        model.Apps.Group="All entries";
        model.Apps.Query=row.Result.App.Name;
    }));

    // Runs after the page is laid out.
    void Reveal(Func<FrameworkElement?> target,bool top=false)=>Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,()=>
    {
        if(target() is not { } item) return;
        UpdateLayout();
        if(!item.IsVisible) return;
        if(top) Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset+item.TransformToAncestor(Scroll).Transform(default).Y-8);
        else item.BringIntoView();
        if(item is Button button) button.Focus();
        else if(item is Border card) card.SetResourceReference(Border.BorderBrushProperty,"Accent");
    });

    void SearchAll(object sender,TextChangedEventArgs e)
    {
        SearchRows.Children.Clear();
        ClearFind.Visibility=FindBox.Text.Length>0 ? Visibility.Visible : Visibility.Collapsed;
        if(FindBox.Text.Trim().Length<2) { FindPopup.IsOpen=false; return; }
        var (shown,total)=Finder.Find((fixedHits??=FixedHits()).Concat(InstalledHits()),FindBox.Text);
        foreach(var hit in shown)
        {
            var row=new Button { Content=SearchLine(hit),Style=(Style)FindResource("Quiet"),HorizontalContentAlignment=HorizontalAlignment.Stretch,HorizontalAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(10,6,12,6),ToolTip=hit.Detail.Length>0 ? hit.Detail : null };
            AutomationProperties.SetName(row,$"{hit.Title}, {hit.Place}");
            row.Click += (_,_)=>OpenHit(hit);
            SearchRows.Children.Add(row);
        }
        FindNote.Text=total==0 ? "Nothing found. Try one short word, such as ads, taskbar or Edge." : total>shown.Length ? $"{total-shown.Length} more. Add a word to narrow it down." : "";
        FindPopup.IsOpen=IsVisible && FindBox.IsKeyboardFocusWithin;
    }

    DockPanel SearchLine(Hit hit)
    {
        var line=new DockPanel();
        line.Children.Add(new IconTile { Glyph=hit.Glyph,Tone=hit.Tone,Size=30,Margin=new Thickness(0,0,12,0) });
        TextBlock Text(string text,string style)=>new() { Text=text,Style=(Style)Resources[style],TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis };
        line.Children.Add(new StackPanel { VerticalAlignment=VerticalAlignment.Center,Children={ Text(hit.Title,"CardTitle"),Text(hit.Place,"Small") } });
        return line;
    }

    void OpenHit(Hit hit)
    {
        FindPopup.IsOpen=false;
        if(!Nav.IsEnabled) return;
        FindBox.Clear();
        hit.Open();
    }

    void FindKey(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape) { FindBox.Clear(); FindBox.Focus(); }
        else if(e.Key==Key.Enter && sender==FindBox && SearchRows.Children.OfType<Button>().FirstOrDefault() is { } first) first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else if(e.Key==Key.Down && sender==FindBox && SearchRows.Children.Count>0) { FindPopup.IsOpen=true; SearchRows.Children[0].Focus(); }
        else return;
        e.Handled=true;
    }
    void ClearFindClick(object sender,RoutedEventArgs e) { FindBox.Clear(); FindBox.Focus(); }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control && FindBox.IsEnabled) { FindBox.Focus(); FindBox.SelectAll(); e.Handled=true; }
        base.OnPreviewKeyDown(e);
    }
}
