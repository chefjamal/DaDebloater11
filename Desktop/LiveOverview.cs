using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    readonly Queue<LiveReading> trend=new();
    readonly System.Collections.Concurrent.ConcurrentDictionary<string,ProgramLook> looks=new(StringComparer.OrdinalIgnoreCase);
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
            RamShare.Text="of the memory in use";
            ProcessEmpty.Text="Reading the list…";
            ProgramTally.Text="";
            foreach(var trace in new[]{ ProcessTrace,CpuTrace,RamTrace }) trace.Show([],0,1);
            foreach(var range in new[]{ ProcessRange,CpuRange,RamRange }) range.Text="Waiting for readings";
        }
        Reset();
        LiveStatus.Text=enabled ? "Reading activity…" : "See how busy this PC is right now.";
        if(!enabled || Nav.SelectedItem!=BackgroundPage || WindowState==WindowState.Minimized) return;
        using var request=new CancellationTokenSource();
        liveRequest=request;
        var meter=new WindowsScanner.LiveMeter(true);
        try
        {
            while(!request.IsCancellationRequested)
            {
                try
                {
                    var r=await Task.Run(()=>
                    {
                        var now=meter.Read();
                        // Each program file is read once, the first time its name shows up.
                        foreach(var (name,id) in now.Samples) if(!looks.ContainsKey(name)) looks[name]=ProgramLook.Read(name,id);
                        return now;
                    },request.Token);
                    if(request.IsCancellationRequested) return;
                    if(trend.Count==30) trend.Dequeue();
                    trend.Enqueue(r);
                    LiveStatus.Text="Live. Updates every 2 seconds. The charts show the last minute.";
                    ProcessValue.Text=r.Processes.ToString("N0");
                    CpuValue.Text=r.Cpu.HasValue ? $"{r.Cpu:F1}%" : trend.Count==1 ? "Measuring…" : "Unavailable";
                    RamValue.Text=$"{GiB(r.Used):F1} GiB";
                    RamShare.Text=$"{100d*r.Used/r.Total:F0}% of {GiB(r.Total):F0} GiB in use";
                    // Whole scales for CPU and memory. The process count would be a flat line on one, so it uses its own range.
                    Plot(ProcessTrace,ProcessRange,v=>v.Processes,null,"N0","");
                    Plot(CpuTrace,CpuRange,v=>v.Cpu,100,"0.#","%");
                    Plot(RamTrace,RamRange,v=>GiB(v.Used),GiB(r.Total),"0.0"," GiB");
                    ShowProcesses();
                }
                catch(Exception ex) when(ex is not OperationCanceledException and not OutOfMemoryException)
                {
                    if(request.IsCancellationRequested) return;
                    LiveStatus.Text="Could not read the numbers. Trying again…";
                    Reset();
                    meter=new WindowsScanner.LiveMeter(true);
                }
                await Task.Delay(2000,request.Token);
            }
        }
        catch(OperationCanceledException) when(request.IsCancellationRequested) {}
        finally { if(liveRequest==request) liveRequest=null; }
    }

    void Plot(TrendChart chart,TextBlock range,Func<LiveReading,double?> value,double? full,string format,string unit)
    {
        var values=trend.Select(value).Reverse().TakeWhile(v=>v.HasValue).Reverse().Select(v=>v.GetValueOrDefault()).ToArray();
        if(values.Length==0) return;
        double low=values.Min(),high=values.Max(),room=Math.Max(4,(high-low)*.25);
        chart.Show(values,full.HasValue ? 0 : Math.Max(0,low-room),full ?? high+room);
        range.Text=$"Lowest {low.ToString(format)}{unit}  ·  highest {high.ToString(format)}{unit}";
    }

    void FilterProcesses(object sender,TextChangedEventArgs e) => ShowProcesses();
    void ShowProcesses()
    {
        if(trend.Count==0) return;
        var query=ProcessFilter.Text.Trim();
        var all=trend.Last().Groups;
        string Title(ProcessGroup g)=>looks.TryGetValue(g.Name,out var look) ? look.Title : g.Name;
        var found=all.Where(g=>g.Name.Contains(query,StringComparison.OrdinalIgnoreCase) || Title(g).Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();
        // Bars compare the programs with each other. The biggest one fills the bar, unless the processor is nearly idle.
        double busiest=Math.Max(5,all.Max(g=>g.Cpu ?? 0)),largest=Math.Max(1,all.Max(g=>g.WorkingBytes));
        // The list is rebuilt every two seconds, so the marked program is marked again.
        var marked=(ProcessRows.SelectedItem as RunningRow)?.Name;
        var ordered=sortBy=="Name" ? sortDown ? found.OrderByDescending(Title,StringComparer.CurrentCultureIgnoreCase) : found.OrderBy(Title,StringComparer.CurrentCultureIgnoreCase) : ProcessGroup.Sorted(found,sortBy,sortDown);
        ProcessRows.ItemsSource=ordered.Select(g=>
        {
            var look=looks.GetValueOrDefault(g.Name);
            string cpu=g.Cpu.HasValue ? $"{g.Cpu:F1}%" : "—",memory=g.WorkingBytes<=0 ? "—" : g.WorkingBytes>=1073741824 ? $"{GiB(g.WorkingBytes):F2} GiB" : $"{g.WorkingBytes/1048576d:N0} MiB";
            return new RunningRow(g.Name,Title(g),look?.Icon,look?.Windows!=false,g.Count,cpu,memory,100*(g.Cpu ?? 0)/busiest,124*g.WorkingBytes/largest,
                $"{Title(g)}, {g.Count} running, CPU {(g.Cpu.HasValue ? cpu : "unknown")}, memory {(g.WorkingBytes>0 ? memory : "unknown")}");
        }).ToList();
        if(marked!=null) ProcessRows.SelectedItem=ProcessRows.Items.OfType<RunningRow>().FirstOrDefault(r=>r.Name==marked);
        ProgramTally.Text=found.Length==all.Length ? Many(all.Length,"program") : $"{found.Length} of {all.Length} programs";
        ShowSort();
        ProcessEmpty.Text="Nothing matches. Clear the search box to see everything.";
    }

    sealed record RunningRow(string Name,string Title,System.Windows.Media.ImageSource? Icon,bool Windows,int Count,string Cpu,string Memory,double CpuBar,double MemoryBar,string Spoken)
    {
        public bool HasIcon => Icon!=null;
        public bool SameName => Name==Title;
        public string Glyph => Windows ? Icons.Settings : Icons.Window;
        public string Tone => Windows ? "Info" : "Neutral";
    }
    string sortBy="Memory";
    bool sortDown=true;
    void SortProcesses(object sender,RoutedEventArgs e)
    {
        var by=(string)((Button)sender).Tag;
        // Numbers start with the biggest, names with A. A second press turns the order around.
        sortDown=by==sortBy ? !sortDown : by!="Name";
        sortBy=by;
        ShowProcesses();
    }
    void ShowSort()
    {
        foreach(var header in new[]{ SortName,SortCount,SortCpu,SortMemory })
        {
            bool active=(string)header.Tag==sortBy;
            Look.SetIcon(header,active ? sortDown ? Icons.Down : Icons.Up : null);
            AutomationProperties.SetHelpText(header,!active ? "" : sortBy=="Name" ? sortDown ? "Sorted Z to A" : "Sorted A to Z" : sortDown ? "Sorted, biggest first" : "Sorted, smallest first");
        }
    }

    static double GiB(long bytes)=>bytes/1073741824d;
}
