using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

// One place for everything this app can put back, and the Windows pages for what it cannot.
public partial class MainWindow
{
    async void RefreshRestore(object sender,RoutedEventArgs e)
    {
        if(runningPreset || !model.Ready) return;
        RestoreResult.Text="";
        await LoadPage();
    }

    void LoadRestore()
    {
        RestoreRows.Children.Clear();
        BuildRestoreRoutes();
        LoadMissingApps();
        if(!CanUseApps)
        {
            RestoreHint.Text="This needs a finished scan on a supported PC that is not managed by work or school, in the portable version of this app.";
            return;
        }
        int found=0;
        bool partial=false;
        void Try(Action read)
        {
            try { read(); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { partial=true; }
        }
        // Each section shows only when it has something to undo.
        void Section(string title,string about,string glyph,string tone,List<(string Name,string Line,string Verb,RoutedEventHandler Undo)> rows,string all="",RoutedEventHandler? everything=null)
        {
            if(rows.Count==0) return;
            found+=rows.Count;
            var list=new StackPanel();
            var lines=new ColumnStack { Gap=28 };
            var heading=new DockPanel { Margin=new Thickness(0,0,0,10) };
            if(everything!=null)
            {
                var button=new Button { Content=all,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0) }.With(Icons.Undo);
                button.Click+=everything;
                DockPanel.SetDock(button,Dock.Right);
                heading.Children.Add(button);
            }
            heading.Children.Add(Heading(title,about,glyph,tone));
            list.Children.Add(heading);
            foreach(var (name,line,verb,undo) in rows)
            {
                var button=new Button { Content=verb,Style=(Style)FindResource("Quiet"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0) }.With(Icons.Undo);
                AutomationProperties.SetName(button,$"{verb}: {name}");
                button.Click+=undo;
                DockPanel.SetDock(button,Dock.Right);
                lines.Children.Add(new Border { Style=(Style)FindResource("Line"),BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(2,4,0,4),
                    Child=new DockPanel { Children={ button,new StackPanel { VerticalAlignment=VerticalAlignment.Center,Children={ Words(name,"Body"),Words(line,"Small") } } } } });
            }
            list.Children.Add(lines);
            RestoreRows.Children.Add(new Border { Style=(Style)FindResource("Card"),Child=list });
        }

        if(approvedPreset is { Undo:true } plan)
            Section($"{plan.Backup.Profile} is active","The settings that Home changed.",Icons.Broom,"Accent",
                [("All settings of this level",$"{Many(plan.Changes.Length,"setting")} saved, together with the tweaks from Home.","Undo",UndoSettings)]);

        var tweaks=tweakRows.Where(r=>r.Usable && r.On).OrderBy(r=>r.Tweak.Title,StringComparer.CurrentCultureIgnoreCase).ToArray();
        Section("Tweaks that are on","Turned on from Home or All tweaks.",Icons.Sliders,"Violet",[..tweaks.Select(r=>(r.Tweak.Title,r.Tweak.Group,"Undo",(RoutedEventHandler)((_,_)=>UndoTweakRows([r]))))],
            "Undo all",(_,_)=>UndoTweakRows(tweaks));

        var settings=new List<(string,string,string,RoutedEventHandler)>();
        Try(()=>
        {
            var changed=PersonalSettings.ChangedAlone();
            foreach(var option in Preferences.Options.Where(o=>(changed & PresetSelection.Bit(o.Id))!=0))
                Try(()=>
                {
                    var change=PersonalSettings.Inspect(option.Id);
                    if(change.Undo) settings.Add((option.Title,$"{ValueName(change.From)} → {ValueName(change.To)}","Undo",(_,_)=>UndoOne(option.Title,$"{option.Title}: {ValueName(change.From)} → {ValueName(change.To)}",()=>PersonalSettings.Apply(change))));
                });
        });
        foreach(var id in Enum.GetValues<PersonalFeature>())
            Try(()=>
            {
                // Most of these need something this PC may not have, such as a battery. That is not a missing result.
                FeatureChange change;
                try { change=PersonalSettings.InspectFeature(id); }
                catch(Exception ex) when(ex is not OutOfMemoryException) { return; }
                var title=id switch { PersonalFeature.SearchIcon=>"Taskbar search icon",PersonalFeature.Battery=>"Battery percentage",PersonalFeature.NumLock=>"Num Lock at sign-in",PersonalFeature.StickyKeys=>"Sticky Keys",_=>"New Outlook switch" };
                if(change.Undo) settings.Add((title,"Changed on Look & feel","Undo",(_,_)=>UndoOne(title,"Puts your original value back.",()=>PersonalSettings.ApplyFeature(change))));
            });
        Try(()=>
        {
            if(PersonalSettings.SavedPower is not { } power) return;
            var name=WindowsScanner.Plans().FirstOrDefault(p=>p.Id==power.Original)?.Name ?? "your earlier plan";
            settings.Add(("Power plan",$"Goes back to {name}","Undo",(_,_)=>UndoOne("Power plan",$"Go back to {name}. This applies to everyone on this PC.",()=>PersonalSettings.ChangePlan(power,true))));
        });
        Section("Settings you changed","From Basic settings, Look & feel and PC info.",Icons.Settings,"Info",settings);

        var startup=new List<(string,string,string,RoutedEventHandler)>();
        Try(()=>
        {
            foreach(var review in PersonalSettings.StartupList().Where(r=>r.Undo && r.Available))
                startup.Add((review.Item.Name,"Does not start when you sign in","Turn on",(_,_)=>UndoOne(review.Item.Name,"Lets it start when you sign in.",()=>PersonalSettings.ToggleStartup(review))));
        });
        Try(()=>
        {
            foreach(var entry in PersonalSettings.OtherStartup().Entries.Where(e=>e.Undo))
                startup.Add((entry.Name,"Does not start when you sign in","Turn on",(_,_)=>UndoOne(entry.Name,"Lets it start when you sign in.",()=>PersonalSettings.ToggleAppStartup(entry))));
        });
        foreach(var rule in Enum.GetValues<StartRule>())
        {
            // A setting that Windows or a policy controls has nothing to undo here.
            try { if(PersonalSettings.ReviewStart(rule)!=StartAction.Restore) continue; }
            catch(Exception ex) when(ex is not OutOfMemoryException) { continue; }
            var title=StartRules.Describe(rule).Title;
            startup.Add((title,"Hidden or turned off here","Undo",(_,_)=>UndoOne(title,"Puts your previous Windows setting back.",()=>PersonalSettings.ToggleStartRule(rule,StartAction.Restore))));
        }
        Section("Startup and Start menu","Turned off on Apps & startup.",Icons.Power,"Orange",startup);

        RestoreHint.Text=(found==0 ? "Nothing to undo right now. Changes you make in this app show up here." : "Each one goes back to the value it had before.")+(partial ? " Some saved changes could not be read." : "");
    }

    async void UndoTweakRows(TweakRowView[] rows)
    {
        if(!CanUseApps || Nav.SelectedItem!=RestorePage || rows.Length==0) return;
        if(!ReviewChanges(rows.Length==1 ? "Undo this tweak" : "Undo tweaks","This puts the saved original values back."+(rows.Any(r=>r.Tweak.Admin) ? " Windows will ask for administrator permission." : ""),TweakLines(rows),rows.Length==1 ? "Undo tweak" : "Undo tweaks")) return;
        var job=NewJob(rows);
        SetWorking(true);
        RestoreResult.Text="Working…";
        try { await CommitTweaks(job,false); }
        finally { SetWorking(false); }
        RestoreResult.Text=await FinishTweaks(job);
        model.Record(RestoreResult.Text);
        ShowPreset();
        LoadRestore();
    }

    async void UndoOne(string title,string detail,Action undo)
    {
        if(!CanUseApps || Nav.SelectedItem!=RestorePage || !ReviewChanges("Undo: "+title,"Only this one changes.",[detail],"Undo")) return;
        SetWorking(true);
        string said;
        try { await Task.Run(undo); said=$"{title} is back. Some changes show after you sign out and in."; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { said=$"{title} could not be confirmed. Something else may have changed it. Press Refresh to look again."; }
        finally { SetWorking(false); }
        RestoreResult.Text=said;
        model.Record(said);
        LoadRestore();
    }

    // Reviewed Microsoft apps that the last scan did not find. Someone else may have removed them, so there is no copy to restore.
    void LoadMissingApps()
    {
        MissingRows.Children.Clear();
        if(model.CurrentScan is not { Apps: { } apps } scan) { MissingApps.Visibility=Visibility.Collapsed; return; }
        var here=Debloat.Analyze(scan,DateOnly.FromDateTime(DateTime.Today)).Where(f=>f.App.Source==Source.Package).Select(f=>f.App.Family).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var saved=recoveryAvailable ? savedApps.Select(a=>a.Family).ToArray() : [];
        foreach(var app in ProfileApps.Catalog.Where(a=>(a.Family.EndsWith("_8wekyb3d8bbwe",StringComparison.Ordinal) || a.Family.EndsWith("_cw5n1h2txyewy",StringComparison.Ordinal)) && !here.Contains(a.Family) && !saved.Contains(a.Family))
            .DistinctBy(a=>a.Name).OrderBy(a=>a.Name,StringComparer.CurrentCultureIgnoreCase))
        {
            var mark=Look.Glyph(Icons.Store,14,"Muted");
            DockPanel.SetDock(mark,Dock.Right);
            var name=Words(app.Name,"Body");
            name.VerticalAlignment=VerticalAlignment.Center;
            var row=new DockPanel { Children={ mark,AppMark.WithIcon(app.Name,name,app.Family) } };
            var button=new Button { Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(10,6,14,6),ToolTip="Opens this app in Microsoft Store. "+app.Impact };
            AutomationProperties.SetName(button,$"Open {app.Name} in Microsoft Store");
            button.Click+=(_,_)=>OpenRoute(app.StoreUri);
            MissingRows.Children.Add(button);
        }
        MissingHint.Text="Removed earlier, or never installed. Press one to get it from Microsoft Store. Microsoft no longer offers some of them.";
        MissingApps.Visibility=MissingRows.Children.Count==0 ? Visibility.Collapsed : Visibility.Visible;
    }

    void BuildRestoreRoutes()
    {
        if(RestoreRoutes.Children.Count>0) return;
        foreach(var (title,detail,glyph,tone,target) in new (string,string,string,string,string)[]
        {
            ("System Restore","Go back to an earlier restore point.",Icons.History,"Info","restore"),
            ("Recycle Bin","Get deleted files back.",Icons.Delete,"Rose","bin"),
            ("Edge, OneDrive, Terminal","Install them again with WinGet.",Icons.Download,"Rose","install"),
            ("Optional features","Add removed Windows parts again.",Icons.Puzzle,"Violet","ms-settings:optionalfeatures"),
            ("Installed updates","Remove an update that causes trouble.",Icons.Sync,"Info","ms-settings:windowsupdate-history"),
            ("Reset or repair Windows","The last step, when nothing else helps.",Icons.Restart,"Orange","ms-settings:recovery")
        })
            RestoreRoutes.Children.Add(Tile(title,detail,glyph,tone,(_,_)=>
            {
                if(target=="install") Nav.SelectedItem=InstallPage;
                else OpenRoute(target);
            }));
    }

    // Fixed Windows pages and reviewed Store addresses only.
    void OpenRoute(string target)
    {
        try
        {
            var start=target switch
            {
                "restore" => new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"rstrui.exe")),
                "bin" => new ProcessStartInfo(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"shell:RecycleBinFolder"),
                _ => new ProcessStartInfo(target)
            };
            start.UseShellExecute=true;
            Process.Start(start)?.Dispose();
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { RestoreResult.Text="Windows could not open this page."; RestoreResult.BringIntoView(); }
    }
}
