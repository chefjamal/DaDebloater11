using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    readonly ActivityHistory history=new(new PersonalSettings.ActivityStore());
    CancellationTokenSource? sampleRequest;
    bool historyAvailable;
    void LoadHistory()
    {
        try
        {
            history.Load();
            historyAvailable=true;
            DisplayPair();
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            historyAvailable=false;
            ActivityMessage.Text="Saved comparison unreadable. No data will be overwritten.";
            BeforeButton.IsEnabled=AfterButton.IsEnabled=ClearPair.IsEnabled=false;
        }
    }

    void DisplayPair()
    {
        var pair=history.Current;
        Metrics.Children.Clear();
        ChangedList.Visibility=Visibility.Collapsed;
        ChangedNames.Text="";
        AfterButton.IsEnabled=ClearPair.IsEnabled=pair!=null;
        BeforeButton.Content=pair==null ? "Save before" : "New baseline";
        Results.Header=pair==null ? "Compare before and after" : pair.After==null ? "Baseline saved · measure after debloating" : "Before and after · saved comparison";
        ResultHint.Text="Save a 10-second baseline or choose comparison when confirming a debloat.";
        if(pair==null) return;
        var before=pair.Before;
        var after=pair.After;
        ResultHint.Text=$"Before {before.At.LocalDateTime:g}"+(after==null ? "" : $"   ·   After {after.At.LocalDateTime:g}")+
            "\n10 s averages for CPU and RAM · process counts at the end of each sample";
        void Row(params string[] cells)
        {
            var row=new System.Windows.Controls.Primitives.UniformGrid { Columns=4 };
            foreach(var text in cells) row.Children.Add(new TextBlock { Text=text, Margin=new Thickness(0,2,0,2) });
            Metrics.Children.Add(row);
        }
        Row("Metric","Before","After","Change");
        Row("Processes",before.Processes.ToString(),after?.Processes.ToString()??"—",after==null ? "—" : $"{after.Processes-before.Processes:+0;-0;0}");
        Row("CPU",before.Cpu.HasValue ? $"{before.Cpu:F1}%" : "Unavailable",after?.Cpu==null ? "—" : $"{after.Cpu:F1}%",
            after?.Cpu==null || before.Cpu==null ? "—" : $"{after.Cpu-before.Cpu:+0.0;-0.0;0.0} percentage points");
        Row("RAM used",$"{GiB(before.Used):F2} GiB",after==null ? "—" : $"{GiB(after.Used):F2} GiB",
            after==null ? "—" : $"{(after.Used-before.Used)/1048576d:+0;-0;0} MiB");
        if(after==null) return;
        var changes=pair.Changes().ToArray();
        ChangedList.Header=$"Process counts changed · {changes.Length} names";
        ChangedNames.Text=string.Join("\n",changes.Select(c=>$"{c.Delta:+0;-0;0}    {c.Name}"));
        ChangedList.Visibility=changes.Length>0 ? Visibility.Visible : Visibility.Collapsed;
    }

    const string Disclosure="Saves process names and counts, CPU, RAM and timestamps on this PC, encrypted for your Windows account.";
    CheckBox ComparisonOption() => new()
    {
        Content=new TextBlock { Text="Compare before and after (10 s each). "+Disclosure+
            (history.Current==null ? "" : " Replaces your previous comparison."),TextWrapping=TextWrapping.Wrap,MaxWidth=500 },
        IsEnabled=historyAvailable,IsChecked=false,Margin=new Thickness(0,10,0,4)
    };

    void StopSnapshot(object sender,RoutedEventArgs e) => sampleRequest?.Cancel();

    async Task<bool> CaptureSnapshot(bool after)
    {
        using var cancel=new CancellationTokenSource();
        sampleRequest=cancel;
        SampleBar.Visibility=Visibility.Visible;
        ActivityMessage.Text="";
        string stage=after ? "After" : "Before";
        try
        {
            var meter=new WindowsScanner.LiveMeter();
            var sample=await WorkloadSampler.Run(()=>Task.Run(meter.Read),Task.Delay,
                seconds=>SampleLabel.Text=$"{stage} · measuring {seconds} / 10 s",cancel.Token);
            SampleLabel.Text=stage+" · saving";
            StopSample.IsEnabled=false;
            await Task.Run(()=>history.Record(sample,after));
            DisplayPair();
            Results.IsExpanded=true;
            ActivityMessage.Text=stage+" saved locally.";
            return true;
        }
        catch(OperationCanceledException) { ActivityMessage.Text=stage+" canceled. No sample saved."; }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            ActivityMessage.Text="Cannot save comparison. Check personal session access and reopen the app.";
        }
        finally
        {
            StopSample.IsEnabled=true;
            sampleRequest=null;
            SampleBar.Visibility=Visibility.Collapsed;
        }
        return false;
    }

    async void ManualSample(object sender,RoutedEventArgs e)
    {
        if(!CanRun || !historyAvailable) { ActivityMessage.Text="Wait for a supported personal scan in the portable app."; return; }
        bool after=sender==AfterButton;
        if(!ReviewChanges(after ? "Measure after" : "Measure before",Disclosure,
            ["Leave the PC idle for 10 seconds.",after ? "Replaces the After reading only." :
            "Starts a new comparison and replaces any previous pair."],"Measure")) return;
        MeasurementBusy(true);
        try { await CaptureSnapshot(after); }
        finally { MeasurementBusy(false); }
    }

    void MeasurementBusy(bool busy)
    {
        runningPreset=busy;
        ActivityPanel.IsEnabled=PresetBody.IsEnabled=Nav.IsEnabled=!busy;
        if(busy) ScanButtons.IsEnabled=false;
        else ScanButtons.SetBinding(IsEnabledProperty,"Lab.Ready");
    }

    async void ClearComparison(object sender,RoutedEventArgs e)
    {
        if(!CanRun || !historyAvailable || history.Current==null) { ActivityMessage.Text="Wait for a supported personal scan in the portable app."; return; }
        if(!ReviewChanges("Clear comparison","Delete the saved measurements and process names?",
            ["Your settings, apps and Undo history will stay unchanged."],"Clear")) return;
        MeasurementBusy(true);
        try { await Task.Run(history.Clear); DisplayPair(); ActivityMessage.Text="Comparison cleared."; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { ActivityMessage.Text="Could not clear the comparison. Reopen the app."; }
        finally { MeasurementBusy(false); }
    }
}
