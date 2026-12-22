using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    static IEnumerable<string> SafeRows(Func<IEnumerable<string>> read,string name)
    {
        try { return read().ToArray(); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { return [name+" unavailable."]; }
    }

    async void AllUsersReview(object sender,RoutedEventArgs args)
    {
        bool supported=CanUseApps && MachineCatalog.Supported(model.CurrentScan,DateOnly.FromDateTime(DateTime.Today));
        string? blocked=!MachineReviewLauncher.Enrolled ? "Administrator changes locked. A signed, enrolled Maintenance installation is required." :
            !supported ? "Requires a supported unmanaged Pro or Enterprise-class PC and a non-elevated session." : null;
        var panel=new StackPanel();
        var selection=new ComboBox { ItemsSource=MachineCatalog.Options,DisplayMemberPath="Title",SelectedIndex=0,Margin=new Thickness(0,6,0,10) };
        if(sender is Button {Tag:MachineId id}) selection.SelectedItem=MachineCatalog.Options.Single(o=>o.Id==id);
        var undo=new CheckBox { Content="Undo this change using its saved original",Margin=new Thickness(0,0,0,10) };
        var detail=new TextBlock { TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12) };
        void Describe()
        {
            if(selection.SelectedItem is not MachineOption option) return;
            detail.Text=$"HKLM\\{option.Path}\\{option.Value}\n"+(undo.IsChecked==true ?
                "Restore the recorded value or its original absence." : $"Requested DWORD value · {option.Target}");
        }
        selection.SelectionChanged+=(_,_)=>Describe();
        undo.Click+=(_,_)=>Describe();
        Describe();
        panel.Children.Add(selection);
        panel.Children.Add(undo);
        panel.Children.Add(detail);
        if(!ReviewChanges("Administrator · all users",blocked ??
            "Maintenance will request confirmation and Windows elevation separately. A restore point is required before writing. Restart may be needed.",
            PersonalSettings.MachineReview(),blocked==null ? "Open Maintenance review" : "Done",panel) ||
            blocked!=null || !CanUseApps || selection.SelectedItem is not MachineOption chosen) return;
        var revert=undo.IsChecked==true;
        SetWorking(true);
        try
        {
            await Task.Run(()=>MachineReviewLauncher.OpenReview(chosen.Id,revert));
            UpdateStatus.Text="Maintenance closed. Review the current values before continuing.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { UpdateStatus.Text="Maintenance unavailable or unverified. Review the installation and current values."; }
        finally { SetWorking(false); }
    }

    async void LocalHistory(object sender,RoutedEventArgs args)
    {
        bool enabled;
        string[] lines;
        try
        {
            var rows=PersonalSettings.ReadChanges();
            enabled=rows!=null;
            lines=(rows??[]).Reverse().Select(r=>$"{r.At.LocalDateTime:g} · {r.Area} · {r.Label()} · {(r.Undo ? "Undo" : "Applied")}").ToArray();
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            enabled=true;
            lines=["History unreadable. You can turn it off and clear this record."];
        }
        if(!ReviewChanges(enabled ? "Change history · on" : "Change history · off",
            "Optional encrypted history on this PC. Keeps the latest 100 preference, Start, startup and optional package actions for your account. Clearing history preserves Undo records."+
            (PersonalSettings.HistoryIncomplete ? " Some actions could not be recorded." : ""),
            lines,enabled ? "Turn off and clear…" : "Enable local history")) return;
        if(enabled && MessageBox.Show(this,"Delete local change history and stop recording?","Clear history",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        try
        {
            await Task.Run(()=>PersonalSettings.SetChangeHistory(!enabled));
            UpdateStatus.Text=enabled ? "History turned off and cleared." : "Local history enabled.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { UpdateStatus.Text="Could not update history. Check your portable session and permissions."; }
    }

    void ReviewDrift(object sender,RoutedEventArgs args)
    {
        var rows=SafeRows(PersonalSettings.CheckChanges,"Change review").ToList();
        if(rows.Count==0) rows.Add("No active preference or startup changes found.");
        ReviewChanges("Saved changes","Current values compared with active Undo records. A difference may come from Windows, an app or a manual change. Review conflicts before using Undo.",
            rows,"Done");
    }

    async void CleanupReview(object sender,RoutedEventArgs args)
    {
        if(sender is not FrameworkElement trigger || !trigger.IsEnabled) return;
        var inventory=model.CurrentScan?.Apps;
        trigger.IsEnabled=false;
        try
        {
            var rows=await Task.Run(()=>SafeRows(()=>CleanupHints.Review(inventory,PersonalSettings.RecoveryList()),"App review")
                .Concat(SafeRows(PersonalSettings.AppDataHints,"Data folder review"))
                .Concat(SafeRows(PersonalSettings.LogonTasks,"Task review")).ToArray());
            if(IsVisible) ReviewChanges("Cleanup review","Read only. Names are clues, and vendor apps may manage drivers or device functions. Data folders may hold personal files. Microsoft task folders and hidden tasks are excluded.",
                rows,"Done");
        }
        finally { trigger.ClearValue(IsEnabledProperty); }
    }
}
