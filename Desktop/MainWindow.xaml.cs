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
        Loaded += async (_,_) => { await model.Scan(); await CheckGaming(); };
        Closed += (_,_) => { model.Cancel(); model.Lab.Cancel(); };
    }

    Task CheckGaming() => IsLoaded && Nav.SelectedItem==GamingPage && model.Lab.Hardware==null &&
        model.Ready ? model.Lab.Inspect() : Task.CompletedTask;

    async void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (Pages is null) return;
        bool apps = Nav.SelectedItem == DebloatPage;
        bool lab = Nav.SelectedItem==GamingPage || Nav.SelectedItem==PerformancePage || Nav.SelectedItem==BenchmarksPage;
        LabHost.Visibility=lab ? Visibility.Visible : Visibility.Collapsed;
        ReviewBanner.Visibility=lab ? Visibility.Collapsed : Visibility.Visible;
        ScanButtons.Visibility=lab ? Visibility.Collapsed : Visibility.Visible;
        if(lab) LabPanel.ShowPage(Nav.SelectedItem==GamingPage,Nav.SelectedItem==BenchmarksPage);
        InventoryPanel.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Scroll.Visibility = apps || lab ? Visibility.Collapsed : Visibility.Visible;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Nav.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        await CheckGaming();
    }

    // ThemeMode is a preview API in WPF 10. Keep its use confined to presentation.
#pragma warning disable WPF0001
    void ThemeClick(object sender, RoutedEventArgs e) =>
        Application.Current.ThemeMode = ((CheckBox)sender).IsChecked == true ? ThemeMode.Light : ThemeMode.Dark;
#pragma warning restore WPF0001
    void ReviewClick(object sender, RoutedEventArgs e) => Nav.SelectedIndex = 1;
    void ClearClick(object sender, RoutedEventArgs e) => model.Apps.Clear();
    async void ScanClick(object sender, RoutedEventArgs e) { await model.Scan(); await CheckGaming(); }
    void CancelClick(object sender, RoutedEventArgs e) => model.Cancel();
}
