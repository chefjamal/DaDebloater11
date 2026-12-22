using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

// Your drives on Tools. Windows does the work, this shows what it saved about each drive.
public partial class MainWindow
{
    readonly CancellationTokenSource driveWatch=new();
    bool drivesBusy;

    async Task LoadDriveCare()
    {
        var drives=await Task.Run(DriveOptimizer.Read);
        if(!drivesBusy) ShowDriveCare(drives,null);
    }

    void ShowDriveCare(DriveCare[] drives,DateTime? started)
    {
        var now=DateTime.Now;
        DriveRows.Children.Clear();
        foreach(var drive in drives)
        {
            // Windows writes the time when it finishes a drive.
            bool done=started is { } from && drive.LastRun>=from;
            string state=started==null ? drive.State(now) : done ? "Done" : "Waiting";
            var pill=state switch
            {
                "OK" or "Done" => new Pill { Text=state,Glyph=Icons.Check,Tone="Good" },
                "Waiting" => new Pill { Text="Working on it",Glyph=Icons.Sync,Tone="Info" },
                _ => new Pill { Text=state,Glyph=Icons.Info,Tone="Warning" }
            };
            pill.VerticalAlignment=VerticalAlignment.Center;
            var row=new DockPanel();
            DockPanel.SetDock(pill,Dock.Right);
            row.Children.Add(pill);
            row.Children.Add(Heading(drive.Title,drive.Detail(now),Icons.Storage,drive.Spinning==false ? "Cyan" : "Violet"));
            DriveRows.Children.Add(new Border { Style=(Style)FindResource("Card"),Padding=new Thickness(16,10,16,10),Margin=new Thickness(0,0,0,8),Child=row });
        }
        AnalyzeDrives.IsEnabled=OptimizeDrives.IsEnabled=!drivesBusy && drives.Length>0 && model.Tools.Personal;
        const string locked="The buttons work after a finished scan on a supported personal PC.";
        if(drives.Length==0) DriveNote.Text="Windows did not list any drives.";
        else if(!model.Tools.Personal) DriveNote.Text=locked;
        else if(DriveNote.Text==locked) DriveNote.Text="";
    }

    async void AnalyzeAll(object sender,RoutedEventArgs e) => await RunDrives(false);
    async void OptimizeAll(object sender,RoutedEventArgs e) => await RunDrives(true);

    async Task RunDrives(bool optimize)
    {
        if(drivesBusy || !model.Tools.Personal) return;
        var drives=await Task.Run(DriveOptimizer.Read);
        if(drivesBusy || drives.Length==0 || !model.Tools.Personal) return;
        if(optimize && !ReviewChanges("Optimize all drives","Windows does this with its own tool and asks for permission. Your files stay. A hard drive can take an hour or more, and you can keep using the PC.",
            drives.Select(d=>$"{d.Title}  ·  {d.Kind}\n{d.Plan}"),"Optimize all")) return;
        drivesBusy=true;
        // Whole seconds, because Windows saves the time that way for some drives.
        var started=DateTime.Now.AddSeconds(-1);
        ShowDriveCare(drives,started);
        DriveNote.Text="Windows asks for permission first. After that you can watch the progress in the small window on the taskbar.";
        string said;
        try
        {
            var run=DriveOptimizer.Run(optimize,driveWatch.Token);
            while(await Task.WhenAny(run,Task.Delay(2000,driveWatch.Token))!=run)
            {
                if(driveWatch.IsCancellationRequested) return;
                if(Nav.SelectedItem==ToolkitPage) ShowDriveCare(await Task.Run(DriveOptimizer.Read),started);
            }
            int? code=await run;
            drives=await Task.Run(DriveOptimizer.Read);
            int done=drives.Count(d=>d.LastRun>=started);
            string verb=optimize ? "optimized" : "analyzed";
            said=code==null ? "Permission was not given, so nothing was started." :
                code!=0 ? $"Windows stopped before it finished ({done} of {drives.Length} drives {verb}). A drive can be busy or not support this. Open Windows' own tool to see why." :
                done==drives.Length ? $"All {done} drives were {verb}." : $"Windows finished. {done} of {drives.Length} drives saved a new result. It skips drives that cannot be {verb}.";
            if(code==0 && !optimize && drives.Any(d=>d.Scattered)) said+=" At least one hard drive is fragmented, so Optimize all is worth it.";
        }
        catch(OperationCanceledException) { return; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { said="Windows could not start its drive tool."; }
        drivesBusy=false;
        ShowDriveCare(drives,null);
        DriveNote.Text=said;
        model.Record(said);
    }

    void OpenDriveTool(object sender,RoutedEventArgs e)
    {
        try { DriveOptimizer.OpenWindowsTool(); }
        catch(Exception ex) when(ex is System.ComponentModel.Win32Exception or System.IO.IOException) { DriveNote.Text="Windows could not open its drive tool."; }
    }
}
