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
            ActivityMessage.Text="The saved comparison cannot be read. The app will not overwrite it.";
            BeforeButton.IsEnabled=AfterButton.IsEnabled=ClearPair.IsEnabled=ExportPair.IsEnabled=CompareMore.IsEnabled=false;
            ResultsState.Text="Unavailable";
        }
    }

    void DisplayPair()
    {
        var pair=history.Current;
        Metrics.Children.Clear();
        ChangedList.Visibility=Visibility.Collapsed;
        ChangedNames.Text="";
        AfterButton.IsEnabled=ClearPair.IsEnabled=ExportPair.IsEnabled=CompareMore.IsEnabled=pair!=null;
        BeforeButton.Content=pair==null ? "Save before" : "Start a new comparison";
        ResultsState.Text=pair==null ? "" : pair.After==null ? "Before saved" : "Both saved";
        ResultsState.Tone=pair?.After==null ? "Neutral" : "Accent";
        ResultHint.Text="Press Save before and leave the PC alone for 10 seconds. You can also tick the comparison when you confirm a cleanup.";
        if(pair==null) return;
        var before=pair.Before;
        var after=pair.After;
        ResultHint.Text=$"Before {before.At.LocalDateTime:g}"+(after==null ? "" : $". After {after.At.LocalDateTime:g}")+
            ".\nCPU and memory are averages over 10 seconds. Processes are counted at the end.";
        bool heading=true;
        void Row(params string[] cells)
        {
            var row=new System.Windows.Controls.Primitives.UniformGrid { Columns=4 };
            foreach(var text in cells) row.Children.Add(new TextBlock { Text=text,Style=(Style)FindResource(heading ? "Small" : row.Children.Count==0 ? "Hint" : "Body"),Margin=new Thickness(0,0,8,0) });
            Metrics.Children.Add(new Border { Style=(Style)FindResource("Line"),Padding=new Thickness(0,8,0,8),Child=row });
            heading=false;
        }
        Row("What","Before","After","Change");
        Row("Processes",before.Processes.ToString(),after?.Processes.ToString()??"—",after==null ? "—" : $"{after.Processes-before.Processes:+0;-0;0}");
        Row("CPU",before.Cpu.HasValue ? $"{before.Cpu:F1}%" : "Unavailable",after?.Cpu==null ? "—" : $"{after.Cpu:F1}%",
            after?.Cpu==null || before.Cpu==null ? "—" : $"{after.Cpu-before.Cpu:+0.0;-0.0;0.0} points");
        Row("Memory used",$"{GiB(before.Used):F2} GiB",after==null ? "—" : $"{GiB(after.Used):F2} GiB",
            after==null ? "—" : $"{(after.Used-before.Used)/1048576d:+0;-0;0} MiB");
        void Context(string label,double? start,double? end,string unit="")
        {
            string Format(double? n)=>n.HasValue ? $"{n:0.#}{unit}" : "—";
            Row(label,Format(start),Format(end),Format(end-start));
        }
        Context("Last boot",before.BootSeconds,after?.BootSeconds," s");
        Context("Apps at boot",before.BootApps,after?.BootApps);
        Context("Optional apps",before.OptionalApps,after?.OptionalApps);
        ResultHint.Text+=" Boot numbers come from the last start that Windows recorded. Optional apps are the ones this app knows how to remove.";
        if(after==null) return;
        var changes=pair.Changes().ToArray();
        ChangedTitle.Text=$"What is running changed for {changes.Length} name{(changes.Length==1 ? "" : "s")}";
        ChangedNames.Text=string.Join("\n",changes.Select(c=>$"{c.Delta:+0;-0;0}    {c.Name}"));
        ChangedList.Visibility=changes.Length>0 ? Visibility.Visible : Visibility.Collapsed;
    }

    const string Disclosure="Saves process names and counts, CPU, RAM, boot time, startup and optional app counts and timestamps on this PC, encrypted for your Windows account.";
    CheckBox ComparisonOption()
    {
        var text=new StackPanel();
        text.Children.Add(new TextBlock { Text="Compare before and after (10 seconds each)",Style=(Style)FindResource("CardTitle") });
        text.Children.Add(new TextBlock { Text=(historyAvailable ? "" : "Not available, because the saved comparison cannot be read. ")+Disclosure+
            (history.Current==null ? "" : " Replaces your previous comparison."),Style=(Style)FindResource("Small") });
        var option=new CheckBox { Content=text,IsEnabled=historyAvailable,IsChecked=false,HorizontalContentAlignment=HorizontalAlignment.Stretch };
        System.Windows.Automation.AutomationProperties.SetName(option,"Compare before and after (10 seconds each)");
        System.Windows.Automation.AutomationProperties.SetHelpText(option,Disclosure);
        return option;
    }

    void CompareMenu(object sender,RoutedEventArgs args)
    {
        CompareMore.ContextMenu.PlacementTarget=CompareMore;
        CompareMore.ContextMenu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        CompareMore.ContextMenu.IsOpen=true;
    }

    void ExportSummary(object sender,RoutedEventArgs args)
    {
        if(history.Current is not {} pair) return;
        var dialog=new Microsoft.Win32.SaveFileDialog { Filter="JSON report|*.json",FileName="debloat-summary.json" };
        if(dialog.ShowDialog(this)!=true) return;
        try
        {
            static object? Stats(ActivitySnapshot? s)=>s==null ? null :
                new { s.At,s.Processes,s.Cpu,s.Used,s.Total,s.BootSeconds,s.BootApps,s.OptionalApps };
            ReportFiles.Export(dialog.FileName,System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
                new { Schema=1,Before=Stats(pair.Before),After=Stats(pair.After) }));
            ActivityMessage.Text="Totals saved. The file holds no program names.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { ActivityMessage.Text="Choose a new file name ending in .json on a drive inside this PC."; }
    }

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
                seconds=>SampleLabel.Text=$"{stage}: measuring, {seconds} of 10 seconds. Leave the PC alone.",cancel.Token);
            sample=await Task.Run(()=>WindowsScanner.WithContext(sample),cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            SampleLabel.Text=stage+": saving";
            StopSample.IsEnabled=false;
            await Task.Run(()=>history.Record(sample,after));
            DisplayPair();
            Results.IsExpanded=true;
            ActivityMessage.Text=stage+" is saved on this PC.";
            return true;
        }
        catch(OperationCanceledException) { ActivityMessage.Text=stage+" was canceled. Nothing was saved."; }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            ActivityMessage.Text="The comparison could not be saved. Close the app, open it again and retry.";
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
        if(!CanRun || !historyAvailable) { ActivityMessage.Text="This needs a finished scan on a supported PC that is not managed by work or school, in the portable version of this app."; return; }
        bool after=sender==AfterButton;
        if(!ReviewChanges(after ? "Measure after" : "Measure before",Disclosure,
            ["Leave the PC idle for 10 seconds.",after ? "This replaces only the After measurement." :
            "This starts a new comparison and replaces the one you have."],"Measure")) return;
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
        if(!CanRun || !historyAvailable || history.Current==null) { ActivityMessage.Text="This needs a finished scan on a supported PC that is not managed by work or school, in the portable version of this app."; return; }
        if(!ReviewChanges("Clear comparison","Delete the saved measurements and process names?",
            ["Your settings, your apps and Undo stay as they are."],"Clear")) return;
        MeasurementBusy(true);
        try { await Task.Run(history.Clear); DisplayPair(); ActivityMessage.Text="Comparison cleared."; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { ActivityMessage.Text="The comparison could not be deleted. Close the app, open it again and retry."; }
        finally { MeasurementBusy(false); }
    }
}
