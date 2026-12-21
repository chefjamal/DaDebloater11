using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    void BuildTools()
    {
        foreach (var target in new[] { HealthPage, NetworkPage, RepairsPage, ReviewPage, DiagnosticsPage, HistoryPage })
        {
            var description = target.Name switch
            {
                nameof(HealthPage) => "Disks, protection and updates",
                nameof(NetworkPage) => "Adapters and opt-in ping",
                nameof(RepairsPage) => "Preview repair steps",
                nameof(ReviewPage) => "Findings from your scan",
                nameof(DiagnosticsPage) => "System checks and details",
                _ => "Activity in this session"
            };
            var body=new StackPanel();
            body.Children.Add(new TextBlock { Text=target.Content.ToString(), FontWeight=FontWeights.SemiBold });
            body.Children.Add(Theme.Muted(new TextBlock { Text=description, FontSize=12.5, Margin=new Thickness(0,2,0,0), TextWrapping=TextWrapping.Wrap }));
            var button = new Button { Content=body, Style=(Style)Resources["TileButton"], Padding=new Thickness(14,11,14,11),
                HorizontalContentAlignment=HorizontalAlignment.Left, Margin=new Thickness(0,0,8,8) };
            button.Click += (_,_) => Nav.SelectedItem = target;
            ToolRoutes.Children.Add(button);
        }
        foreach (var group in ToolDirectory.Items.GroupBy(tool => tool.Group))
        {
            var list = new StackPanel { Margin=new Thickness(0,0,10,8) };
            ManualRows.Children.Add(list);
            list.Children.Add(new TextBlock { Text=group.Key, FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,8,0,6) });
            foreach(var item in group)
            {
                bool direct = item.Panel != null || item.Settings != null;
                var button = new Button { Content=new TextBlock { Text=(direct ? "↗  " : "ⓘ  ") + item.Title, FontSize=13,
                    TextWrapping=TextWrapping.Wrap }, HorizontalContentAlignment=HorizontalAlignment.Left,
                    ToolTip=item.Detail, Padding=new Thickness(8,4,8,4), Margin=new Thickness(0,0,0,3) };
                if (direct)
                {
                    button.SetBinding(IsEnabledProperty,"Tools.Personal");
                    button.Click += (_,_) => OpenTool(item);
                }
                else button.Click += (_,_) => MessageBox.Show(this,item.Detail,item.Title,MessageBoxButton.OK,MessageBoxImage.Information);
                list.Children.Add(button);
            }
        }
        PopulateTools();
    }

    void SearchTools(object sender, TextChangedEventArgs e)
    {
        if (ToolSections != null) PopulateTools();
    }

    void PopulateTools()
    {
        ToolSections.Children.Clear();
        var query = ToolQuery.Text.Trim();
        foreach (var group in ToolDirectory.Find(query).GroupBy(x => x.Group))
        {
            var list = new StackPanel();
            var section = new Expander { Header=$"{group.Key}  ·  {group.Count()}", ToolTip=string.Join(", ",group.Select(t=>t.Title)), Content=list, IsExpanded=query.Length>0,
                Background=System.Windows.Media.Brushes.Transparent, BorderBrush=System.Windows.Media.Brushes.Transparent };
            ToolSections.Children.Add(new Border { Style=(Style)Resources["Card"], Padding=new Thickness(6,2,6,2), Margin=new Thickness(0,0,0,6), Child=section });
            foreach (var item in group)
            {
                var row = new DockPanel { Margin=new Thickness(0,6,0,6) };
                if (item.Settings != null || item.Panel != null)
                {
                    var open = new Button { Content=item.Panel == null ? "Settings  ↗" : "Open  ↗", Margin=new Thickness(16,0,0,0),
                        Padding=new Thickness(7,3,7,3), MinWidth=88, VerticalAlignment=VerticalAlignment.Center, ToolTip=item.Title };
                    open.SetBinding(IsEnabledProperty,"Tools.Personal");
                    open.Click += (_,_) => OpenTool(item);
                    DockPanel.SetDock(open,Dock.Right);
                    row.Children.Add(open);
                }
                var text = new StackPanel();
                text.Children.Add(new TextBlock { Text=(item.Panel==null && item.Settings==null ? "Guide · " : "")+item.Title, FontWeight=FontWeights.SemiBold });
                text.Children.Add(new TextBlock { Text=item.Detail, Style=(Style)Resources["Hint"],
                    Margin=new Thickness(0,3,0,0) });
                row.Children.Add(text);
                list.Children.Add(row);
            }
        }
        if (ToolSections.Children.Count == 0) ToolSections.Children.Add(new TextBlock { Text="No matching tools." });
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
