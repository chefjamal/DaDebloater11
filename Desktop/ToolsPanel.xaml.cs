using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class ToolsPanel : UserControl
{
    SystemTools Model => (SystemTools)DataContext;
    ToolPage page;
    public ToolsPanel() => InitializeComponent();

    void QuickPrivacy(object sender, RoutedEventArgs e)
    {
        if (page == ToolPage.Privacy && Model.Personal && Window.GetWindow(this) is MainWindow shell)
            shell.ReviewPrivacy();
    }

    public void ShowPage(ToolPage selected)
    {
        page = selected;
        RefreshButton.Content = selected == ToolPage.Repairs ? "Check health" : "Refresh";
        Privacy.Visibility = selected == ToolPage.Privacy ? Visibility.Visible : Visibility.Collapsed;
        Network.Visibility = selected == ToolPage.Network ? Visibility.Visible : Visibility.Collapsed;
        Health.Visibility = selected == ToolPage.Health ? Visibility.Visible : Visibility.Collapsed;
        Repairs.Visibility = selected == ToolPage.Repairs ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
    }
    void Stop(object sender, RoutedEventArgs e) => Model.Cancel();
    async void Refresh(object sender, RoutedEventArgs e) => await Model.Load(page);
    async void Updates(object sender, RoutedEventArgs e) => await Model.CachedUpdates();
    async void TestClick(object sender, RoutedEventArgs e) => await Model.Probe(plan =>
        MessageBox.Show(Window.GetWindow(this),
            $"{plan.Target.Disclosure}\n\nSend {plan.Count} ICMP echo requests to {plan.Target.Address} now?",
            "Confirm network test", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes);
    void OpenPreference(object sender, RoutedEventArgs e)
    {
        if (!Model.Personal || !Model.Ready || sender is not Button { DataContext: PrivacyControl { CanReview: true } item } ||
            !Model.Controls.Contains(item)) return;
        try { Process.Start(new ProcessStartInfo(item.Destination) { UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Model.Notice("Windows could not open this settings page."); }
    }
}
