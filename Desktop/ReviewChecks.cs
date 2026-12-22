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

    void AddSection(StackPanel panel,string title,string glyph,string tone)
    {
        var heading=Heading(title,"",glyph,tone,30);
        heading.Margin=new Thickness(0,panel.Children.Count==0 ? 0 : 20,0,4);
        panel.Children.Add(heading);
    }

    void AddRow(StackPanel panel,string title,string detail="",string state="",string glyph="",string tone="Neutral")
    {
        var row=new DockPanel();
        if(state.Length>0)
        {
            var pill=new Pill { Text=state,Glyph=glyph,Tone=tone,Margin=new Thickness(12,0,0,0) };
            DockPanel.SetDock(pill,Dock.Right);
            row.Children.Add(pill);
        }
        var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center,Children={ Words(title,"Body") } };
        if(detail.Length>0) text.Children.Add(Words(detail));
        row.Children.Add(text);
        panel.Children.Add(new Border { Style=(Style)FindResource("Line"),Padding=new Thickness(0,8,8,8),Child=row });
    }

    async void AllUsersReview(object sender,RoutedEventArgs args)
    {
        bool supported=CanUseApps && MachineCatalog.Supported(model.CurrentScan,DateOnly.FromDateTime(DateTime.Today));
        string? blocked=!MachineReviewLauncher.Enrolled ? "You can look, but not change anything here. Changes for all users are locked until the signed Maintenance app is installed and set up." :
            !supported ? "You can look, but not change anything here. This needs a supported personal PC with Windows Pro or Enterprise, and the app must not run as administrator." : null;
        var panel=new StackPanel();
        var selection=new ComboBox { ItemsSource=MachineCatalog.Options,DisplayMemberPath="Title",SelectedIndex=0,Margin=new Thickness(0,8,0,12) };
        System.Windows.Automation.AutomationProperties.SetName(selection,"Setting to review");
        if(sender is Button {Tag:MachineId id}) selection.SelectedItem=MachineCatalog.Options.Single(o=>o.Id==id);
        var undo=new CheckBox { Content="Undo it and bring back the saved original",Margin=new Thickness(0,0,0,8) };
        var detail=Words("","Small");
        void Describe()
        {
            if(selection.SelectedItem is not MachineOption option) return;
            detail.Text=$"HKLM\\{option.Path}\\{option.Value}\n"+(undo.IsChecked==true ?
                "Puts back the saved value, or removes the value if there was none." : $"Sets this DWORD value to {option.Target}.");
        }
        selection.SelectionChanged+=(_,_)=>Describe();
        undo.Click+=(_,_)=>Describe();
        Describe();
        AddSection(panel,"Choose a setting",Icons.Admin,"Info");
        panel.Children.Add(selection);
        panel.Children.Add(undo);
        panel.Children.Add(detail);
        AddSection(panel,"How it is set now",Icons.List,"Info");
        foreach(var line in PersonalSettings.MachineReview())
        {
            int cut=line.LastIndexOf(" · ",StringComparison.Ordinal);
            var state=cut<0 ? "" : line[(cut+3)..];
            var (words,glyph,tone)=state switch { "Configured"=>("Already set",Icons.Check,"Accent"),"No explicit value found"=>("Not set","","Neutral"),
                "Opposite value"=>("Set the other way","","Neutral"),"Other configuration"=>("Set differently","","Neutral"),_=>(state,"","Neutral") };
            AddRow(panel,cut<0 ? line : line[..cut],"",words,glyph,tone);
        }
        if(!ReviewChanges("Changes for all users",blocked ??
            "The Maintenance app opens next. It asks you to confirm, and Windows asks for administrator permission. A restore point is needed first. You may have to restart.",
            [],blocked==null ? "Open Maintenance review" : "Done",panel) ||
            blocked!=null || !CanUseApps || selection.SelectedItem is not MachineOption chosen) return;
        var revert=undo.IsChecked==true;
        SetWorking(true);
        try
        {
            await Task.Run(()=>MachineReviewLauncher.OpenReview(chosen.Id,revert));
            ToolNote.Text="Maintenance closed. Open Changes for all users again to see the current values.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { ToolNote.Text="Maintenance could not be opened or confirmed. Check its installation and the current values."; }
        finally { SetWorking(false); }
    }

    async void LocalHistory(object sender,RoutedEventArgs args)
    {
        bool enabled;
        var panel=new StackPanel();
        try
        {
            var rows=PersonalSettings.ReadChanges();
            enabled=rows!=null;
            foreach(var r in (rows??[]).Reverse())
                AddRow(panel,r.Label(),$"{r.At.LocalDateTime:g}  ·  {r.Area switch { ChangeArea.Package=>"App",ChangeArea.Start=>"Start menu",ChangeArea.Preference=>"Setting",_=>r.Area.ToString() }}",
                    r.Undo ? "Undone" : "Changed",r.Undo ? Icons.Undo : Icons.Check,r.Undo ? "Neutral" : "Accent");
            if(panel.Children.Count==0) AddRow(panel,enabled ? "Nothing recorded yet" : "History is off",enabled ? "Your next change shows up here." : "Turn it on to keep a list from now on.");
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            enabled=true;
            panel.Children.Clear();
            AddRow(panel,"The history could not be read","You can turn it off and clear it.");
        }
        if(!ReviewChanges(enabled ? "Change history is on" : "Change history is off",
            "Keeps your last 100 changes in an encrypted list on this PC, for your account only. Clearing the list does not remove Undo."+
            (PersonalSettings.HistoryIncomplete ? " Some changes could not be recorded." : ""),
            [],enabled ? "Turn off and clear…" : "Turn on history",panel)) return;
        if(enabled && MessageBox.Show(this,"Delete local change history and stop recording?","Clear history",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        try
        {
            await Task.Run(()=>PersonalSettings.SetChangeHistory(!enabled));
            ToolNote.Text=enabled ? "Change history is off and the list is cleared." : "Change history is on.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { ToolNote.Text="The history could not be changed. It needs the portable app and write access."; }
    }

    void ReviewDrift(object sender,RoutedEventArgs args)
    {
        var rows=SafeRows(PersonalSettings.CheckChanges,"Change review").ToList();
        var panel=new StackPanel();
        if(rows.Count==0) AddRow(panel,"No saved changes found","Changes you make in this app show up here while they can be undone.");
        foreach(var line in rows)
        {
            var part=line.Split(" · ");
            var (state,glyph,tone)=part[0] switch { "As requested"=>("Still in place",Icons.Check,"Good"),"Back to original"=>("Back to the original",Icons.Undo,"Neutral"),"Changed elsewhere"=>("Changed elsewhere",Icons.Warning,"Warning"),_=>("","","") };
            if(part.Length==4 && state.Length>0) AddRow(panel,part[1],$"{part[2]}, {part[3]}",state,glyph,tone);
            else if(part.Length==3 && part[0]=="Startup") AddRow(panel,part[1],"Starts with Windows",part[2]);
            else AddRow(panel,line);
        }
        ReviewChanges("Check my changes","Compares Windows with what you changed in this app. A difference can come from Windows, another app or from you. Look at it before you use Undo.",
            [],"Done",panel);
    }

    async void CleanupReview(object sender,RoutedEventArgs args)
    {
        if(sender is not FrameworkElement trigger || !trigger.IsEnabled) return;
        var inventory=model.CurrentScan?.Apps;
        trigger.IsEnabled=false;
        try
        {
            var rows=await Task.Run(()=>Leftovers(inventory));
            var panel=new StackPanel();
            foreach(var (key,title,glyph,tone) in new[]
            {
                ("Registered again","Removed apps that came back",Icons.Undo,"Rose"),("Vendor or promotion","From the PC maker or an ad",Icons.Store,"Rose"),
                ("Possible trial","Possible trials",Icons.Clock,"Rose"),("Data folder without current registration","Data folders of apps that are not installed",Icons.Folder,"Info"),
                ("Logon task","Tasks that run when you sign in",Icons.Bolt,"Orange"),("","Notes",Icons.Info,"Info")
            })
            {
                var found=rows.Where(r=>key.Length>0 ? r.StartsWith(key+" · ",StringComparison.Ordinal) : !r.Contains(" · ",StringComparison.Ordinal)).ToArray();
                if(found.Length==0) continue;
                AddSection(panel,key.Length>0 ? $"{title}  ·  {found.Length}" : title,glyph,tone);
                foreach(var line in found) AddRow(panel,key.Length>0 ? line[(key.Length+3)..] : line);
            }
            if(panel.Children.Count==0) AddRow(panel,"Nothing found","No trials, returned apps or old folders were recognized.");
            if(IsVisible) ReviewChanges("Leftovers and extras","Nothing is removed here. The names are only hints: an app from the PC maker may control parts of your PC, and data folders may hold your files. Tasks from Microsoft and hidden tasks are not listed.",
                [],"Done",panel);
        }
        finally { trigger.ClearValue(IsEnabledProperty); }
    }
}
