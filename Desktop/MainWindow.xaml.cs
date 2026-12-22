using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow : Window
{
    private readonly Dashboard model = new(new WindowsScanner());

    public MainWindow()
    {
        InitializeComponent();
        var version=typeof(MainWindow).Assembly.GetName().Version!;
        VersionLabel.Text=$"{version.Major}.{version.Minor:00}   /   Preview";
        DataContext = model;
        BuildTools();
        BuildOurApps();
        LoadHistory();
        RunningList.Expanded += (_,_)=>RefreshLive();
        RunningList.Collapsed += (_,_)=>RefreshLive();
        StateChanged += (_,_)=>RefreshLive();
        InventoryPanel.SelectionChanged += (_,e) => { if (e.Source==InventoryPanel && ShellTab.IsSelected) LoadStartup(); };
        ShowPreset();
        foreach(var source in new System.ComponentModel.INotifyPropertyChanged[] { model, model.Tools, model.Lab })
            source.PropertyChanged += (_,_) => Actions.UpdateNotice();
        model.Lab.Logged+=model.Record;
        model.Tools.Logged+=model.Record;
        Loaded += async (_,_) => { await model.Scan(); await LoadPage(); };
        Closing += (_,e) => { if (runningPreset) e.Cancel = true; };
        Closed += (_,_) => { liveRequest?.Cancel(); model.Cancel(); model.Lab.Cancel(); model.Tools.Cancel(); };
    }

    ToolPage? SelectedTool=>Nav.SelectedItem==PrivacyPage?ToolPage.Privacy:
        Nav.SelectedItem==NetworkPage?ToolPage.Network:Nav.SelectedItem==HealthPage?ToolPage.Health:
        Nav.SelectedItem==RepairsPage?ToolPage.Repairs:null;

    async Task LoadPage()
    {
        if(!IsLoaded || !model.Ready || model.Tools.Busy || model.Lab.Busy) return;
        if(Nav.SelectedItem==OverviewPage) ShowPreset();
        if(Nav.SelectedItem==DebloatPage && ShellTab.IsSelected) LoadStartup();
        if(Nav.SelectedItem==CustomPage) LoadCustom();
        if(Nav.SelectedItem==InfoPage) await LoadPc();
        if(Nav.SelectedItem==DriverPage) await LoadDrivers();
        if(SelectedTool is {} page && page!=ToolPage.Repairs)
        {
            await model.Tools.Load(page);
            if(SelectedTool!=page) await LoadPage();
        }
    }

    async void Navigate(object sender, SelectionChangedEventArgs e) => await RenderPage();
    async Task RenderPage()
    {
        if (Pages is null) return;
        bool apps = Nav.SelectedItem == DebloatPage;
        bool actions = Nav.SelectedItem == OptimizePage || Nav.SelectedItem == InstallPage;
        Actions.Visibility = actions ? Visibility.Visible : Visibility.Collapsed;
        if (actions) Actions.ShowPage(Nav.SelectedItem == InstallPage);
        bool tools=SelectedTool!=null;
        ToolsHost.Visibility=tools ? Visibility.Visible:Visibility.Collapsed;
        if(SelectedTool is {} page) ToolsPanel.ShowPage(page);
        ScanButtons.Visibility=tools || actions || Nav.SelectedItem==InfoPage || Nav.SelectedItem==DriverPage || Nav.SelectedItem==OurAppsPage ? Visibility.Collapsed : Visibility.Visible;
        InventoryPanel.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Scroll.Visibility = apps || tools || actions ? Visibility.Collapsed : Visibility.Visible;
        bool background=Nav.SelectedItem==BackgroundPage;
        BackgroundTools.Visibility=background ? Visibility.Visible : Visibility.Collapsed;
        PresetBody.Visibility=background ? Visibility.Collapsed : Visibility.Visible;
        Results.Visibility=background ? Visibility.Collapsed : Visibility.Visible;
        ProcessRows.Height=background ? 275 : 184;
        if(background) RunningList.IsExpanded=true;
        int pageIndex = Nav.SelectedItem == OverviewPage || background ? 0 : Nav.SelectedItem == ReviewPage ? 1 :
            Nav.SelectedItem == DiagnosticsPage ? 2 : Nav.SelectedItem == HistoryPage ? 3 :
            Nav.SelectedItem == ToolkitPage ? 4 : Nav.SelectedItem==CustomPage ? 5 : Nav.SelectedItem==InfoPage ? 6 : Nav.SelectedItem==DriverPage ? 7 : Nav.SelectedItem==OurAppsPage ? 8 : -1;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == pageIndex ? Visibility.Visible : Visibility.Collapsed;
        RefreshLive();
        Scroll.ScrollToTop();
        await LoadPage();
    }

    // ThemeMode is a preview API in WPF 10. Keep its use confined to presentation.
#pragma warning disable WPF0001
    void ThemeClick(object sender, RoutedEventArgs e)
    {
        bool light = ((CheckBox)sender).IsChecked == true;
        Application.Current.ThemeMode = light ? ThemeMode.Light : ThemeMode.Dark;
        void Set(string key, string day, string night) => Resources[key] =
            new System.Windows.Media.BrushConverter().ConvertFromString(light ? day : night)!;
        // Keep these pairs in step with the tokens in MainWindow.xaml (light, dark).
        Set("ErrorInk","#AA2026","#FF8589");
        Set("WarningInk","#815000","#F6C755");
        Set("Canvas","#F3F6F9","#000000");
        Set("Rail","#E9EFF4","#000000");
        Set("Panel","#FFFFFF","#0A0A0B");
        Set("Raised","#FFFFFF","#141416");
        Set("Hover","#E6EDF2","#1D1D21");
        Set("Ink","#141C24","#F4F6F8");
        Set("Muted","#4D5965","#B3BAC4");
        Set("Accent","#006952","#5CE6C3");
        Set("AccentInk","#FFFFFF","#03201A");
        Set("AccentSoft","#1A006952","#1A5CE6C3");
        Set("Edge","#CBD6DF","#222226");
        HighlightPreset();
    }
#pragma warning restore WPF0001
    void ReviewClick(object sender, RoutedEventArgs e) => Nav.SelectedItem = ReviewPage;
    void ClearClick(object sender, RoutedEventArgs e) => model.Apps.Clear();
    void CleanupClick(object sender, RoutedEventArgs e)
    {
        if (!GuideTab.IsSelected || Nav.SelectedItem != DebloatPage || !model.Ready || !model.Tools.Ready ||
            !model.Lab.Ready || sender is not Button { DataContext: CleanupRow row } || !model.Apps.CanReview(row)) return;
        switch (row.Step.Target)
        {
            case CleanupTarget.Optional:
                model.Apps.Query = "";
                model.Apps.Group = "Optional";
                InventoryPanel.SelectedIndex = 0;
                break;
            case CleanupTarget.Privacy:
                Nav.SelectedItem = PrivacyPage;
                break;
            default:
                if (Cleanup.Destination(row.Step.Target) is not string uri) return;
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose(); }
                catch (System.ComponentModel.Win32Exception) { GuideNotice.Text = "Windows could not open this page. Open Settings manually."; }
                break;
        }
    }
    async void ScanClick(object sender, RoutedEventArgs e) { await model.Scan(); await LoadPage(); }
    void CancelClick(object sender, RoutedEventArgs e) => model.Cancel();
}
