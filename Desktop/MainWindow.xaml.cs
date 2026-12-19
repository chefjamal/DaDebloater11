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
        Loaded += async (_,_) => await model.Scan();
        Closed += (_,_) => model.Cancel();
    }

    void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (Pages is null) return;
        bool apps = Nav.SelectedItem == DebloatPage;
        InventoryPanel.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Scroll.Visibility = apps ? Visibility.Collapsed : Visibility.Visible;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Nav.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
    }

    // ThemeMode is a preview API in WPF 10. Keep its use confined to presentation.
#pragma warning disable WPF0001
    void ThemeClick(object sender, RoutedEventArgs e) =>
        Application.Current.ThemeMode = ((CheckBox)sender).IsChecked == true ? ThemeMode.Light : ThemeMode.Dark;
#pragma warning restore WPF0001
    void ReviewClick(object sender, RoutedEventArgs e) => Nav.SelectedIndex = 1;
    void ClearClick(object sender, RoutedEventArgs e) => model.Apps.Clear();
    async void ScanClick(object sender, RoutedEventArgs e) => await model.Scan();
    void CancelClick(object sender, RoutedEventArgs e) => model.Cancel();
}
