using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow : Window
{
    private readonly Dashboard model = new(new WindowsScanner());

    public MainWindow()
    {
        InitializeComponent();
        DataContext = model;
        model.Lab.Logged+=model.Record;
        model.Tools.Logged+=model.Record;
        Loaded += async (_,_) => { await model.Scan(); await LoadPage(); };
        Closing += (_,e) => { if (runningPreset) e.Cancel = true; };
        Closed += (_,_) => { model.Cancel(); model.Lab.Cancel(); model.Tools.Cancel(); };
    }

    ToolPage? SelectedTool=>Nav.SelectedItem==PrivacyPage?ToolPage.Privacy:
        Nav.SelectedItem==NetworkPage?ToolPage.Network:Nav.SelectedItem==HealthPage?ToolPage.Health:
        Nav.SelectedItem==RepairsPage?ToolPage.Repairs:null;

    async Task LoadPage()
    {
        if(!IsLoaded || !model.Ready || model.Tools.Busy || model.Lab.Busy) return;
        if(Nav.SelectedItem==OverviewPage) ShowPreset();
        if(Nav.SelectedItem==GamingPage && model.Lab.Hardware==null) await model.Lab.Inspect();
        if(SelectedTool is {} page && page!=ToolPage.Repairs)
        {
            await model.Tools.Load(page);
            if(SelectedTool!=page) await LoadPage();
        }
    }

    async void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (Pages is null) return;
        bool apps = Nav.SelectedItem == DebloatPage;
        bool actions = Nav.SelectedItem == OptimizePage || Nav.SelectedItem == InstallPage;
        Actions.Visibility = actions ? Visibility.Visible : Visibility.Collapsed;
        if (actions) Actions.ShowPage(Nav.SelectedItem == InstallPage);
        bool lab = Nav.SelectedItem==GamingPage || Nav.SelectedItem==PerformancePage || Nav.SelectedItem==BenchmarksPage;
        LabHost.Visibility=lab ? Visibility.Visible : Visibility.Collapsed;
        bool tools=SelectedTool!=null;
        ToolsHost.Visibility=tools ? Visibility.Visible:Visibility.Collapsed;
        if(SelectedTool is {} page) ToolsPanel.ShowPage(page);
        ReviewBanner.Visibility=apps ? Visibility.Visible : Visibility.Collapsed;
        ScanButtons.Visibility=lab || tools || actions ? Visibility.Collapsed : Visibility.Visible;
        if(lab) LabPanel.ShowPage(Nav.SelectedItem==GamingPage,Nav.SelectedItem==BenchmarksPage);
        InventoryPanel.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Scroll.Visibility = apps || lab || tools || actions ? Visibility.Collapsed : Visibility.Visible;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Nav.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        await LoadPage();
    }

    // ThemeMode is a preview API in WPF 10. Keep its use confined to presentation.
#pragma warning disable WPF0001
    void ThemeClick(object sender, RoutedEventArgs e) =>
        Application.Current.ThemeMode = ((CheckBox)sender).IsChecked == true ? ThemeMode.Light : ThemeMode.Dark;
#pragma warning restore WPF0001
    void ReviewClick(object sender, RoutedEventArgs e) => Nav.SelectedIndex = 1;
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
