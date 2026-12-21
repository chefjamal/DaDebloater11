using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class PerformancePanel : UserControl
{
    PerformanceLab Model => (PerformanceLab)DataContext;
    public PerformancePanel() => InitializeComponent();

    public void ShowPage()
    {
        LoadProfile();
        PageScroll.ScrollToTop();
    }
    void StopClick(object sender, RoutedEventArgs e) => Model.Cancel();
    async void InspectClick(object sender, RoutedEventArgs e) => await Model.Inspect();
    void SettingsClick(object sender, RoutedEventArgs e)
    {
        if (!Model.CanOpenSettings) return;
        var uri = ((Button)sender).Tag switch
        {
            "Mode" => "ms-settings:gaming-gamemode",
            "Capture" => "ms-settings:gaming-gamedvr",
            "Graphics" => "ms-settings:display-advancedgraphics",
            "Display" => "ms-settings:display-advanced",
            "Power" => "ms-settings:powersleep",
            _ => null
        };
        if (uri == null) return;
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Model.Message("Windows could not open this settings page."); }
    }
}
