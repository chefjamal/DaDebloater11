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
        UpdateButton.Content=$"v{version.Major}.{version.Minor:00}";
        System.Windows.Automation.AutomationProperties.SetName(UpdateButton,$"Version {UpdateButton.Content}. Look for a new version");
        DataContext = model;
        BuildTools();
        BuildOurApps();
        BuildTweaks();
        LoadHistory();
        StateChanged += (_,_)=>RefreshLive();
        InventoryPanel.SelectionChanged += (_,e) => { if (e.Source!=InventoryPanel) return; if (ShellTab.IsSelected) LoadStartup(); else if (GuideTab.IsSelected) _=LoadCleanup(); };
        ShowPreset();
        UseTheme(SavedTheme.Load());
        // The look switch shares the last line of its card with the risk. A narrow card gives it a line of its own.
        Presets.SizeChanged += (_,e)=> { foreach(var risk in new[]{LightRisk,MediumRisk,HeavyRisk}) risk.Margin=new Thickness(0,0,0,e.NewSize.Width<800 ? 30 : 0); };
        foreach(var source in new System.ComponentModel.INotifyPropertyChanged[] { model, model.Tools, model.Lab })
            source.PropertyChanged += (_,_) => Actions.UpdateNotice();
        model.Lab.Logged+=model.Record;
        model.Tools.Logged+=model.Record;
        Loaded += async (_,_) => { await model.Scan(); await LoadPage(); MarkDrivers(); };
        Closing += (_,e) => { if (runningPreset) e.Cancel = true; };
        Closed += (_,_) => { liveRequest?.Cancel(); driveWatch.Cancel(); model.Cancel(); model.Lab.Cancel(); model.Tools.Cancel(); };
    }

    ToolPage? SelectedTool=>Nav.SelectedItem==PrivacyPage?ToolPage.Privacy:
        Nav.SelectedItem==NetworkPage?ToolPage.Network:Nav.SelectedItem==HealthPage?ToolPage.Health:
        Nav.SelectedItem==RepairsPage?ToolPage.Repairs:null;

    async Task LoadPage()
    {
        if(!IsLoaded || !model.Ready || model.Tools.Busy || model.Lab.Busy) return;
        if(Nav.SelectedItem==OverviewPage) { ShowPreset(); await LoadTweaks(); }
        if(Nav.SelectedItem==RestorePage) { ShowPreset(); await LoadTweaks(); LoadRestore(); }
        if(Nav.SelectedItem==DebloatPage && ShellTab.IsSelected) LoadStartup();
        if(Nav.SelectedItem==DebloatPage && GuideTab.IsSelected) await LoadCleanup();
        if(Nav.SelectedItem==ToolkitPage && !drivesBusy) await LoadDriveCare();
        if(Nav.SelectedItem==CustomPage) LoadCustom();
        if(Nav.SelectedItem==TweakPage) await LoadTweaks();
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
        LiveCard.Visibility=background ? Visibility.Visible : Visibility.Collapsed;
        int pageIndex = Nav.SelectedItem == OverviewPage || background ? 0 : Nav.SelectedItem == ReviewPage ? 1 :
            Nav.SelectedItem == DiagnosticsPage ? 2 : Nav.SelectedItem == HistoryPage ? 3 :
            Nav.SelectedItem == ToolkitPage ? 4 : Nav.SelectedItem==CustomPage ? 5 : Nav.SelectedItem==InfoPage ? 6 : Nav.SelectedItem==DriverPage ? 7 : Nav.SelectedItem==OurAppsPage ? 8 : Nav.SelectedItem==TweakPage ? 9 : Nav.SelectedItem==RestorePage ? 10 : -1;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == pageIndex ? Visibility.Visible : Visibility.Collapsed;
        ShowTweakCount();
        RefreshLive();
        Scroll.ScrollToTop();
        await LoadPage();
    }

    void ReviewClick(object sender, RoutedEventArgs e) => Nav.SelectedItem = ReviewPage;
    void ClearClick(object sender, RoutedEventArgs e) => model.Apps.Clear();
    async void ScanClick(object sender, RoutedEventArgs e) { await model.Scan(); await LoadPage(); MarkDrivers(); }
    void CancelClick(object sender, RoutedEventArgs e) => model.Cancel();
}
