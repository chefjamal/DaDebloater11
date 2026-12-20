using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;

namespace DaDebloater11;

public partial class PerformancePanel : UserControl
{
    PerformanceLab Model => (PerformanceLab)DataContext;
    bool benchmark;
    public PerformancePanel() => InitializeComponent();

    public void ShowPage(bool gaming, bool frames)
    {
        benchmark = frames;
        if (gaming) LoadProfile();
        Gaming.Visibility = gaming ? Visibility.Visible : Visibility.Collapsed;
        Lab.Visibility = gaming ? Visibility.Collapsed : Visibility.Visible;
        Import.Visibility = FrameDetail.Visibility = frames ? Visibility.Visible : Visibility.Collapsed;
        SampleActions.Visibility = PerformanceDetail.Visibility = frames ? Visibility.Collapsed : Visibility.Visible;
        Count.SetBinding(TextBlock.TextProperty, new Binding(frames ? "FrameCount" : "SystemCount"));
        Results.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(frames ? "FrameMetrics" : "SystemMetrics"));
        History.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(frames ? "FrameHistory" : "SystemHistory"));
        Instructions.Text = frames ?
            "Import a PresentMon CSV and choose your game stream. Use MsBetweenPresents or FrameTime in ms. Repeat the same route at least three times per set. Lows need 100 or 1,000 intervals." :
            "Sample idle or an identical workload at least three times per set. Keep duration, cache state, driver and power conditions consistent. CPU and disk totals include foreground work.";
        PageScroll.ScrollToTop();
    }
    void StopClick(object sender, RoutedEventArgs e) => Model.Cancel();
    async void MeasureClick(object sender, RoutedEventArgs e) => await Model.Measure();
    async void InspectClick(object sender, RoutedEventArgs e) => await Model.Inspect();
    void UndoClick(object sender, RoutedEventArgs e) => Model.RemoveLast(benchmark, false);
    void ClearClick(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this), "Clear before and after runs on this page? Exported files will stay on disk.",
            "Clear runs", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            Model.RemoveLast(benchmark, true);
    }
    async void ImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Frame intervals (*.csv)|*.csv", CheckFileExists = true, DereferenceLinks = false };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) await Model.Import(dialog.FileName, Choose);
    }
    StreamOption? Choose(StreamOption[] streams)
    {
        var panel = new DockPanel { Margin = new Thickness(18) };
        var dialog = new Window
        {
            Title = "Choose one game stream",
            Owner = Window.GetWindow(this),
            Width = 640,
            Height = 420,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        };
        var list = new ListBox { ItemsSource = streams, DisplayMemberPath = nameof(StreamOption.Label) };
        var accept = new Button
        {
            Content = "Analyze stream",
            IsDefault = true,
            IsEnabled = false,
            Margin = new Thickness(0, 12, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        list.SelectionChanged += (_, _) => accept.IsEnabled = list.SelectedItem != null;
        accept.Click += (_, _) => dialog.DialogResult = true;
        DockPanel.SetDock(accept, Dock.Bottom);
        panel.Children.Add(accept);
        panel.Children.Add(list);
        return dialog.ShowDialog() == true ? list.SelectedItem as StreamOption : null;
    }
    async void ProfileClick(object sender, RoutedEventArgs e) => await Model.SaveToProfile();
    async void ExportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON report (*.json)|*.json",
            DefaultExt = ".json",
            FileName = $"DaDebloater11-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            DereferenceLinks = false
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) await Model.Export(dialog.FileName);
    }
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

public sealed class TraceView : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(nameof(Values), typeof(double[]),
        typeof(TraceView), new FrameworkPropertyMetadata(Array.Empty<double>(), FrameworkPropertyMetadataOptions.AffectsRender));
    public double[] Values { get => (double[])GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public double Ceiling { get; set; }
    protected override void OnRender(DrawingContext dc)
    {
        var data = Values;
        if (data.Length == 0 || ActualWidth <= 1) return;
        var line = new Pen(new SolidColorBrush(Color.FromArgb(70, 132, 142, 148)), 1);
        for (int i = 0; i < 5; i++)
        {
            double y = i * ActualHeight / 4;
            dc.DrawLine(line, new(0, y), new(ActualWidth, y));
        }
        var max = Ceiling > 0 ? Ceiling : Math.Max(.001, data.Max());
        var brush = new SolidColorBrush(Color.FromRgb(28, 158, 147));
        double w = ActualWidth / data.Length;
        for (int i = 0; i < data.Length; i++)
        {
            double height = Math.Max(1, ActualHeight * Math.Clamp(data[i] / max, 0, 1));
            dc.DrawRectangle(brush, null, new Rect(i * w, ActualHeight - height, Math.Max(0.5, w * .86), height));
        }
    }
}
