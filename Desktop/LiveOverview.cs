using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DaDebloater11;

public partial class MainWindow
{
    readonly Queue<LiveReading> trend=new();
    CancellationTokenSource? liveRequest;
    void LiveClick(object sender,RoutedEventArgs args) => RefreshLive();

    async void RefreshLive()
    {
        liveRequest?.Cancel();
        var enabled=LiveSwitch.IsChecked==true;
        LiveArea.Visibility=enabled ? Visibility.Visible : Visibility.Collapsed;
        void Reset()
        {
            trend.Clear();
            ProcessRows.ItemsSource=null;
            ProcessValue.Text=CpuValue.Text=RamValue.Text="—";
            foreach(var trace in new[]{ ProcessTrace,CpuTrace,RamTrace }) trace.Points=new PointCollection();
        }
        Reset();
        LiveStatus.Text=enabled ? "Reading activity…" : "System activity";
        if(!enabled || (Nav.SelectedItem!=OverviewPage && Nav.SelectedItem!=BackgroundPage) || WindowState==WindowState.Minimized) return;
        using var request=new CancellationTokenSource();
        liveRequest=request;
        var meter=new WindowsScanner.LiveMeter(RunningList.IsExpanded);
        try
        {
            while(!request.IsCancellationRequested)
            {
                try
                {
                    var r=await Task.Run(meter.Read,request.Token);
                    if(request.IsCancellationRequested) return;
                    if(trend.Count==30) trend.Dequeue();
                    trend.Enqueue(r);
                    LiveStatus.Text="Live  ·  2 s refresh  ·  1 min trends";
                    ProcessValue.Text=r.Processes.ToString("N0");
                    CpuValue.Text=r.Cpu.HasValue ? $"{r.Cpu:F1}%" : trend.Count==1 ? "Measuring…" : "Unavailable";
                    RamValue.Text=$"{GiB(r.Used):F1} GiB · {100d*r.Used/r.Total:F0}%";
                    Plot(ProcessTrace,v=>v.Processes);
                    Plot(CpuTrace,v=>v.Cpu);
                    Plot(RamTrace,v=>GiB(v.Used));
                    ShowProcesses();
                }
                catch(Exception ex) when(ex is not OperationCanceledException and not OutOfMemoryException)
                {
                    if(request.IsCancellationRequested) return;
                    LiveStatus.Text="Read failed · retrying";
                    Reset();
                    meter=new WindowsScanner.LiveMeter(true);
                }
                await Task.Delay(2000,request.Token);
            }
        }
        catch(OperationCanceledException) when(request.IsCancellationRequested) {}
        finally { if(liveRequest==request) liveRequest=null; }
    }

    void Plot(Polyline line,Func<LiveReading,double?> value)
    {
        var values=trend.Select(value).Reverse().TakeWhile(v=>v.HasValue).Reverse().Select(v=>v.GetValueOrDefault()).ToArray();
        line.Points=new PointCollection(values.Select((v,i)=>new Point(i,-v)));
        line.ToolTip=values.Length>0 ? $"Trend range {values.Min():0.##} – {values.Max():0.##}" : "Waiting for samples";
    }

    void FilterProcesses(object sender,TextChangedEventArgs e) => ShowProcesses();
    void ShowProcesses()
    {
        if(trend.Count==0 || !RunningList.IsExpanded) return;
        var query=ProcessFilter.Text.Trim();
        ProcessRows.ItemsSource=trend.Last().Groups.Where(g=>g.Name.Contains(query,StringComparison.OrdinalIgnoreCase))
            .Select(g=>new { g.Name,g.Count,Cpu=g.Cpu.HasValue ? $"{g.Cpu:F1}%" : "—",Memory=g.WorkingBytes>0 ? $"{g.WorkingBytes/1048576d:N1} MiB" : "—" }).ToList();
    }

    void FindRunning(object sender,RoutedEventArgs args)
    {
        if(Nav.SelectedItem!=BackgroundPage || !model.Ready) return;
        InventoryPanel.SelectedIndex=0;
        model.Apps.Group="All entries";
        model.Apps.Query=ProcessFilter.Text.Trim();
        Nav.SelectedItem=DebloatPage;
    }
    void BackgroundInstalled(object sender,RoutedEventArgs args)
    {
        if(Nav.SelectedItem!=BackgroundPage || !CanUseApps) return;
        Nav.SelectedItem=DebloatPage;
        InstalledApps(sender,args);
    }

    static double GiB(long bytes)=>bytes/1073741824d;
}
