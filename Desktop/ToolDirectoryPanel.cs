using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

// One to three equal columns, depending on the width. Every row is as tall as its tallest tile.
public sealed class TileFlow : Panel
{
    const double Gap=8,Narrowest=236;
    // Every row as tall as the tallest tile.
    public bool Even { get; set; }
    // With two columns at most, each one needs room for a picture and a switch.
    public int Most { get; set; }=3;
    double Narrow => Most==2 ? 350 : Narrowest;
    int Columns(double width)=>double.IsInfinity(width) ? Most : Math.Clamp((int)((width+Gap)/(Narrow+Gap)),1,Most);

    double Arrange(double width,Action<UIElement,Rect>? place)
    {
        int columns=Columns(width);
        double cell=(width-Gap*(columns-1))/columns,top=0;
        var shown=InternalChildren.Cast<UIElement>().Where(x=>x.Visibility!=Visibility.Collapsed).ToArray();
        double tallest=Even && shown.Length>0 ? shown.Max(x=>x.DesiredSize.Height) : 0;
        foreach(var row in shown.Chunk(columns))
        {
            double height=Math.Max(tallest,row.Max(x=>x.DesiredSize.Height));
            for(int i=0;i<row.Length;i++) place?.Invoke(row[i],new Rect(i*(cell+Gap),top,cell,height));
            top+=height+Gap;
        }
        return Math.Max(0,top-Gap);
    }
    protected override Size MeasureOverride(Size available)
    {
        double width=double.IsInfinity(available.Width) ? Narrowest*3+Gap*2 : available.Width;
        int columns=Columns(width);
        foreach(UIElement child in InternalChildren) child.Measure(new Size((width-Gap*(columns-1))/columns,double.PositiveInfinity));
        return new Size(width,Arrange(width,null));
    }
    protected override Size ArrangeOverride(Size final)
    {
        Arrange(final.Width,(child,area)=>child.Arrange(area));
        return final;
    }
}

public partial class MainWindow
{
    TextBlock Words(string text,string style="Hint",double top=0) => new() { Text=text, Style=(Style)FindResource(style), Margin=new Thickness(0,top,0,0) };

    // Icon on the left, name and one sentence next to it.
    DockPanel Heading(string title,string detail,string glyph,string tone,double size=38)
    {
        var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center, Children={ Words(title,"CardTitle") } };
        if(detail.Length>0) text.Children.Add(Words(detail));
        return new DockPanel { Children={ new IconTile { Glyph=glyph, Tone=tone, Size=size, Margin=new Thickness(0,0,14,0) },text } };
    }

    Button Tile(string title,string detail,string glyph,string tone,RoutedEventHandler click)
    {
        var button=new Button { Content=Heading(title,detail,glyph,tone), Style=(Style)FindResource("TileButton"), Padding=new Thickness(16,14,14,14), VerticalContentAlignment=VerticalAlignment.Center };
        AutomationProperties.SetName(button,title);
        AutomationProperties.SetHelpText(button,detail);
        button.Click += click;
        return button;
    }

    static (string Glyph,string Tone,string About) GroupLook(string group) => group switch
    {
        "Desktop & input" => (Icons.Display,"Violet","Start, taskbar, File Explorer and notifications"),
        "Apps & browsers" => (Icons.Apps,"Rose","Installed apps, startup and browsers"),
        "Gaming & power" => (Icons.Game,"Orange","Recording, sleep and power"),
        "Maintenance & updates" => (Icons.Tools,"Accent","Storage, updates, recovery and features"),
        "Privacy & AI" => (Icons.Lock,"Info","What Windows collects and suggests"),
        "Network & DNS" => (Icons.Network,"Cyan","Adapters, DNS addresses and reset"),
        _ => (Icons.Info,"Neutral","Things the presets leave alone")
    };

    static string ToolGlyph(ToolGuide item) => item switch
    {
        { Panel: WindowsPanel.RestorePoints } => Icons.History,
        { Panel: WindowsPanel.Features } => Icons.Puzzle,
        { Panel: WindowsPanel.ControlPanel } => Icons.Sliders,
        { Panel: WindowsPanel.Mouse } => Icons.Mouse,
        { Panel: WindowsPanel.Power } => Icons.Power,
        { Panel: WindowsPanel.Explorer } => Icons.Folder,
        { Panel: WindowsPanel.TaskManager } => Icons.Running,
        { Panel: WindowsPanel.Network } => Icons.Cable,
        { Panel: WindowsPanel.Effects } => Icons.Star,
        { Settings: "personalization-start" } => Icons.Start,
        { Settings: "powersleep" } => Icons.Moon,
        { Settings: "dateandtime" } => Icons.Clock,
        { Settings: "storagesense" or "storagepolicies" } => Icons.Storage,
        { Settings: "storagerecommendations" } => Icons.Broom,
        { Settings: "privacy-feedback" } => Icons.Chat,
        { Settings: "privacy-general" } => Icons.Person,
        { Settings: "privacy-activityhistory" } => Icons.History,
        { Settings: "privacy-location" } => Icons.Location,
        { Settings: "privacy" } => Icons.Camera,
        { Settings: "startupapps" } => Icons.Bolt,
        { Settings: "search-permissions" or "search" } => Icons.Search,
        { Settings: "taskbar" } => Icons.Taskbar,
        { Settings: "notifications" } => Icons.Bell,
        { Settings: "gaming-gamedvr" } => Icons.Video,
        { Settings: "display-advancedgraphics" } => Icons.Display,
        { Settings: "delivery-optimization" } => Icons.Download,
        { Settings: "windowsupdate-options" } => Icons.Sync,
        { Settings: "troubleshoot" } => Icons.Help,
        { Settings: "recovery" } => Icons.Restart,
        { Settings: "network" } => Icons.Network,
        { Settings: "appsfeatures" } when item.Title.Contains("Copilot",StringComparison.Ordinal) => Icons.Robot,
        { Settings: "appsfeatures" } when item.Title.Contains("OneDrive",StringComparison.Ordinal) => Icons.Cloud,
        { Settings: "appsfeatures" } when item.Title.Contains("Edge",StringComparison.Ordinal) => Icons.Window,
        { Settings: "appsfeatures" } when item.Title.Contains("Logitech",StringComparison.Ordinal) => Icons.Mouse,
        { Settings: { } } => Icons.Apps,
        _ => Icons.Document
    };

    static bool Direct(ToolGuide item) => item.Panel != null || item.Settings != null;
    static IEnumerable<IGrouping<string,ToolGuide>> ToolGroups(string query) =>
        ToolDirectory.Find(query).GroupBy(tool => tool.Group).OrderBy(group => GroupLook(group.Key).Tone=="Neutral");

    // Shortcuts stay locked until a scan shows that this is a supported personal PC. The tooltip says so.
    void LockTool(Button button,ToolGuide item)
    {
        button.SetBinding(IsEnabledProperty,"Tools.Personal");
        ToolTipService.SetShowOnDisabled(button,true);
        button.Click += (_,_) => OpenTool(item);
    }

    void BuildTools()
    {
        foreach(var (title,detail,glyph,tone,click,busy) in new (string,string,string,string,RoutedEventHandler,bool)[]
        {
            ("Gaming check","Looks at the display, graphics driver and overlays.",Icons.Game,"Orange",CheckGaming,true),
            ("Background CPU","Finds the busiest programs over 10 seconds.",Icons.Speed,"Orange",SampleGaming,true),
            ("Compare frame times","Shows if a game runs smoother than before.",Icons.Compare,"Orange",FrameReview,true),
            ("Check my changes","Shows if your changes are still in place.",Icons.CheckList,"Info",ReviewDrift,false),
            ("Change history","Turns on a list of what you changed.",Icons.History,"Info",LocalHistory,false),
            ("Leftovers and extras","Finds trials, returned apps and old folders.",Icons.Broom,"Accent",CleanupReview,false)
        })
        {
            var tile=Tile(title,detail,glyph,tone,click);
            if(busy) tile.SetBinding(IsEnabledProperty,"Lab.Ready");
            ToolChecks.Children.Add(tile);
        }
        ToolSetup.Children.Add(Tile("Changes for all users","Five settings that apply to everyone on this PC.",Icons.Admin,"Info",AllUsersReview));
        foreach (var target in new[] { HealthPage, NetworkPage, RepairsPage, ReviewPage, DiagnosticsPage, HistoryPage })
        {
            var description = target.Name switch
            {
                nameof(HealthPage) => "Disks, protection and updates at a glance.",
                nameof(NetworkPage) => "Your adapters and a short connection test.",
                nameof(RepairsPage) => "What each Windows repair step does.",
                nameof(ReviewPage) => "What the last scan found.",
                nameof(DiagnosticsPage) => "Everything the last scan read.",
                _ => "What the app did since you opened it."
            };
            ToolRoutes.Children.Add(Tile(target.Content.ToString()!,description,(string)target.Tag,Look.GetTint(target),(_,_) => Nav.SelectedItem = target));
        }
        PopulateTools();
    }

    // Shortcuts open the Windows page. Guides unfold their text below the row.
    void AddManual(StackPanel list,ToolGuide item,bool explain=false)
    {
        var mark=Look.Glyph(Direct(item) ? Icons.Open : Icons.Down,13,"Muted");
        mark.Margin=new Thickness(10,0,0,0);
        var picture=Look.Glyph(ToolGlyph(item),15,"Muted");
        picture.Width=30;
        var row=new DockPanel();
        DockPanel.SetDock(mark,Dock.Right);
        row.Children.Add(mark);
        row.Children.Add(picture);
        var name=new StackPanel { Margin=new Thickness(10,0,0,0), VerticalAlignment=VerticalAlignment.Center, Children={ new TextBlock { Text=item.Title, TextWrapping=TextWrapping.Wrap } } };
        if(explain && Direct(item)) name.Children.Add(Words(item.Detail,"Small"));
        row.Children.Add(name);
        var button=new Button { Content=row, Style=(Style)FindResource("Quiet"), HorizontalContentAlignment=HorizontalAlignment.Stretch, Padding=new Thickness(0,6,8,6), ToolTip=item.Detail };
        AutomationProperties.SetName(button,item.Title);
        AutomationProperties.SetHelpText(button,item.Detail);
        list.Children.Add(button);
        if(Direct(item)) { LockTool(button,item); return; }
        var detail=Words(item.Detail);
        detail.Margin=new Thickness(40,2,8,8);
        detail.Visibility=explain ? Visibility.Visible : Visibility.Collapsed;
        if(explain) mark.Text=Icons.Up;
        list.Children.Add(detail);
        button.Click += (_,_) =>
        {
            bool open=detail.Visibility!=Visibility.Visible;
            detail.Visibility=open ? Visibility.Visible : Visibility.Collapsed;
            mark.Text=open ? Icons.Up : Icons.Down;
        };
    }

    void SearchTools(object sender, TextChangedEventArgs e)
    {
        if (ToolSections != null) PopulateTools();
    }

    void PopulateTools()
    {
        ToolSections.Children.Clear();
        var query = ToolQuery.Text.Trim();
        foreach (var group in ToolGroups(query))
        {
            var (glyph,tone,about) = GroupLook(group.Key);
            var list = new StackPanel();
            var heading=Heading(group.Key,"",glyph,tone,30);
            heading.Margin=new Thickness(2,0,0,6);
            heading.ToolTip=about;
            list.Children.Add(heading);
            // A search shows the explanations too, because it also looks through them.
            foreach (var item in group) AddManual(list,item,query.Length>0);
            ToolSections.Children.Add(new Border { Style=(Style)FindResource("Card"), Padding=new Thickness(14,12,10,8), Child=list });
        }
        if (ToolSections.Children.Count > 0) return;
        var clear=new Button { Content="Clear search", HorizontalAlignment=HorizontalAlignment.Center }.With(Icons.Clear);
        clear.Click += (_,_) => { ToolQuery.Clear(); ToolQuery.Focus(); };
        var empty=Words("No shortcut matches this search. Try one word, such as mouse.","Body");
        empty.TextAlignment=TextAlignment.Center;
        empty.Margin=new Thickness(0,12,0,12);
        ToolSections.Children.Add(new Border { Style=(Style)FindResource("Card"), Padding=new Thickness(18,24,18,24),
            Child=new StackPanel { Children={ new IconTile { Glyph=Icons.Search, Tone="Neutral" },empty,clear } } });
    }

    void OpenTool(ToolGuide item)
    {
        if ((Nav.SelectedItem != ToolkitPage && Nav.SelectedItem != OverviewPage && Nav.SelectedItem != DebloatPage) || !model.Tools.Personal || !model.Tools.Ready || !model.Ready ||
            !model.Lab.Ready || !ToolDirectory.Items.Contains(item)) return;
        static ProcessStartInfo Panel(string path, string? page = null)
        {
            var start = new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,path))
                { UseShellExecute=true, WorkingDirectory=Environment.SystemDirectory };
            if (page != null) start.ArgumentList.Add(page);
            return start;
        }
        var target = item.Panel switch
        {
            WindowsPanel.Effects => Panel("SystemPropertiesPerformance.exe"),
            WindowsPanel.RestorePoints => Panel("SystemPropertiesProtection.exe"),
            WindowsPanel.Features => Panel("OptionalFeatures.exe"),
            WindowsPanel.ControlPanel => Panel("control.exe"),
            WindowsPanel.Mouse => Panel("control.exe","main.cpl"),
            WindowsPanel.Power => Panel("control.exe","powercfg.cpl"),
            WindowsPanel.Explorer => Panel("control.exe","folders"),
            WindowsPanel.Network => Panel("control.exe","ncpa.cpl"),
            WindowsPanel.TaskManager => Panel("Taskmgr.exe"),
            null when item.Settings != null => new ProcessStartInfo("ms-settings:" + item.Settings) { UseShellExecute=true },
            _ => null
        };
        if (target == null) return;
        try { Process.Start(target)?.Dispose(); }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode==1223) { } // Admin prompt declined.
        catch (System.ComponentModel.Win32Exception)
        { MessageBox.Show(this,"Windows could not open this page. Search Settings for the topic.",item.Title); }
    }
}
