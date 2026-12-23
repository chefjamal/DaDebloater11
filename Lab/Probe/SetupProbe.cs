using DaDebloater11;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Windows.Automation;
using System.Xml.Linq;
using Windows.Management.Deployment;

namespace LabProbe;

// Drives the app that the public installer put into Program Files, only inside the disposable guest.
// Results are read back with the engine of the probe, not from what the app says.
internal static class SetupProbe
{
    static readonly string Folder=ProtectedInstall.Folder;
    static readonly string App=Path.Combine(Folder,"DaDebloater11.exe"),Starter=Path.Combine(Folder,ProtectedInstall.Starter);
    static readonly string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),"DaDebloater11.lnk");
    const string Seed="DaDebloater11LabStart",RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run",ApprovalPath=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string AskTitle="DaDebloater11 test",AdminTitle="DaDebloater11 · Administrator",PersonalTweak="ClockSeconds",MachineTweak="LongPaths";
    static readonly GameProfile[] Levels=[GameProfile.Light,GameProfile.Medium,GameProfile.Heavy];

    [DllImport("user32.dll",CharSet=CharSet.Unicode),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int MessageBoxW(nint owner,string text,string title,uint type);
    // Topmost and in front, so the person at the guest reads it before Windows asks.
    static void Tell(string text)=>_=MessageBoxW(0,text,AskTitle,0x00050040);

    static Tweak Item(string key)=>TweakCatalog.Items.Single(t=>t.Key==key);
    static AndCondition Named(ControlType type,string name)=>new(new PropertyCondition(AutomationElement.ControlTypeProperty,type),new PropertyCondition(AutomationElement.NameProperty,name));
    static void Click(AutomationElement button)=>((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    // A page may redraw between finding a button and pressing it. Then look again, a press that arrived never repeats.
    static void Press(Process app,Condition condition,int seconds)
    {
        if(!Until(()=>
        {
            if(TweakProbe.Find(app.Id,condition) is not { Current.IsEnabled:true } button) return false;
            Click(button);
            return true;
        },seconds)) throw new TimeoutException("Not ready: "+Describe(condition));
    }
    static string Describe(Condition condition)=>condition switch
    {
        PropertyCondition one=>one.Value?.ToString() ?? "",
        AndCondition all=>string.Join(' ',all.GetConditions().Select(Describe)),
        _=>"other"
    };
    static void Select(AutomationElement item)=>((SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    static string Text(Process app,string id)
    {
        try { return TweakProbe.Find(app.Id,TweakProbe.Id(id))?.Current.Name ?? ""; }
        catch(ElementNotAvailableException) { return ""; }
    }
    static bool Until(Func<bool> done,int seconds)
    {
        var limit=DateTime.UtcNow.AddSeconds(seconds);
        while(DateTime.UtcNow<limit)
        {
            try { if(done()) return true; }
            catch(Exception ex) when(ex is ElementNotAvailableException or ElementNotEnabledException or InvalidOperationException) { }
            Thread.Sleep(400);
        }
        return false;
    }

    // Through the Start menu entry and Explorer, the way a person opens it.
    static Process Open()
    {
        if(!File.Exists(Shortcut) || Process.GetProcessesByName("DaDebloater11").Length>0) throw new InvalidOperationException("Start menu entry missing or app already open");
        using(Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),$"\"{Shortcut}\"") { UseShellExecute=false })) { }
        Process? app=null;
        if(!SpinWait.SpinUntil(()=>(app=Process.GetProcessesByName("DaDebloater11").FirstOrDefault())!=null,30000)) throw new TimeoutException("The app did not start");
        // Explorer started it. Without a handle from its lifetime Windows would not tell how it ended.
        _=app!.SafeHandle;
        if(!string.Equals(app.MainModule?.FileName,App,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Another copy started");
        if(!SpinWait.SpinUntil(()=>{ app.Refresh(); return app.HasExited || app.MainWindowHandle!=0 && app.MainWindowTitle=="DaDebloater11" && app.Responding; },60000) || app.HasExited)
            throw new TimeoutException("The window did not open");
        return app;
    }
    static bool Close(Process app)
    {
        app.CloseMainWindow();
        return app.WaitForExit(20000) && app.ExitCode==0;
    }
    static void Page(Process app,string id)=>Select(TweakProbe.Wait(app,TweakProbe.Id(id),90));

    // A switch that listens to a real click cannot be toggled through automation, so press Space on it.
    static bool Flip(Process app,string name,string confirm)
    {
        var toggle=new AndCondition(new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty,true),new PropertyCondition(AutomationElement.NameProperty,name));
        for(int attempt=0;attempt<4;attempt++)
        try
        {
            var item=TweakProbe.Wait(app,toggle,60);
            if(item.TryGetCurrentPattern(ScrollItemPattern.Pattern,out var scroll)) ((ScrollItemPattern)scroll).ScrollIntoView();
            item.SetFocus();
            Thread.Sleep(400);
            if(!item.Current.HasKeyboardFocus) continue;
            TweakProbe.Tap(0x20);
            if(Until(()=>TweakProbe.Find(app.Id,Named(ControlType.Button,confirm))!=null,8)) { Click(TweakProbe.Find(app.Id,Named(ControlType.Button,confirm))!); return true; }
        }
        catch(ElementNotAvailableException) { Thread.Sleep(500); }
        return false;
    }

    // The toggle works only when the installed app accepts its own folder.
    static bool Unlocked(Process app)
    {
        var tweak=Item(MachineTweak);
        Page(app,"TweakPage");
        var group=TweakProbe.Wait(app,TweakProbe.Id("Tweaks"+string.Concat(tweak.Group.Where(char.IsLetter))),90);
        ((ExpandCollapsePattern)group.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
        return Until(()=>TweakProbe.Find(app.Id,TweakProbe.Id("Tweak"+tweak.Key))?.Current.IsEnabled==true,60);
    }

    // Recommended, the startup switches and the Restore page. Current account only, so Windows asks nothing.
    static void Pages(Action<string,int> record)
    {
        var options=PresetSelection.Recommended.ToArray();
        var nags=Annoyance.Items.Select(a=>a.Tweak).ToArray();
        string Values()=>string.Join('|',options.Select(o=>{ try { return PersonalSettings.Inspect(o).From.ToString(); } catch(Exception ex) when(ex is InvalidOperationException or InvalidDataException) { return "?"; } }))+
            "|"+PersonalSettings.InspectFeature(PersonalFeature.StickyKeys).From+string.Concat(nags.Select(TweakProbe.Snapshot).Select(TweakProbe.Loose));
        int Saved()=>options.Count(o=>{ try { return PersonalSettings.Inspect(o).Undo; } catch(Exception ex) when(ex is InvalidOperationException or InvalidDataException) { return false; } })+
            nags.Count(TweakProbe.On)+(PersonalSettings.InspectFeature(PersonalFeature.StickyKeys).Undo ? 1 : 0);
        var clock=Item(PersonalTweak);
        var clockBefore=TweakProbe.Snapshot(clock);
        using(var run=Registry.CurrentUser.CreateSubKey(RunPath)) run.SetValue(Seed,$"\"{Path.Combine(Environment.SystemDirectory,"cmd.exe")}\" /d /c exit",RegistryValueKind.String);
        byte[]? Approval() { using var key=Registry.CurrentUser.OpenSubKey(ApprovalPath); return key?.GetValue(Seed) as byte[]; }

        using var app=Open();
        try
        {
            record("Opened",1);
            record("Unlocked",Unlocked(app) ? 1 : 0);

            var before=Values();
            int none=Saved(),waiting=0;
            Page(app,"OptimizePage");
            Select(TweakProbe.Wait(app,Named(ControlType.RadioButton,"Recommended"),90));
            foreach(bool undo in new[]{false,true})
            {
                // The page answers the first press only after its scan is complete.
                if(!Until(()=>
                {
                    var button=TweakProbe.Find(app.Id,TweakProbe.Id("RecommendedAction"));
                    if(button?.Current is not { IsEnabled:true } now || now.Name.StartsWith("Undo",StringComparison.Ordinal)!=undo) return false;
                    if(!undo) waiting=int.Parse(new string([..now.Name.Where(char.IsDigit)]));
                    Click(button);
                    Thread.Sleep(1500);
                    return TweakProbe.Find(app.Id,TweakProbe.Id("ConfirmAction"))!=null;
                },90)) break;
                Press(app,TweakProbe.Id("ConfirmAction"),10);
                if(!undo) { record("RecommendedCount",waiting); record("RecommendedOn",Until(()=>Saved()==none+waiting,60) ? waiting : Saved()-none); }
                else record("RecommendedBack",Until(()=>Saved()==none && Values()==before,60) ? 1 : 0);
            }

            Page(app,"DebloatPage");
            Select(TweakProbe.Wait(app,TweakProbe.Id("ShellTab"),60));
            record("StartupOff",Flip(app,Seed,"Turn off") && Until(()=>Approval() is [3,..],20) ? 1 : 0);

            // Turned on outside the window, so the Restore page has to find it by itself.
            PersonalSettings.ApplyTweak(PersonalSettings.InspectTweak(clock)!);
            Page(app,"OverviewPage");
            Close(app);
        }
        finally { if(!app.HasExited) app.Kill(); }

        using var again=Open();
        try
        {
            Page(again,"RestorePage");
            Press(again,Named(ControlType.Button,"Turn on: "+Seed),120);
            Press(again,Named(ControlType.Button,"Undo"),20);
            record("StartupBack",Until(()=>Approval()==null,30) ? 1 : 0);
            Press(again,Named(ControlType.Button,"Undo: "+clock.Title),60);
            Press(again,Named(ControlType.Button,"Undo tweak"),20);
            record("RestoreBack",Until(()=>!TweakProbe.On(clock) && TweakProbe.Same(clock,TweakProbe.Loose(clockBefore),TweakProbe.Loose(TweakProbe.Snapshot(clock))),30) ? 1 : 0);
            Until(()=>Text(again,"RestoreResult").Contains("changed.",StringComparison.Ordinal),60);
            record("Closed",Close(again) ? 1 : 0);
        }
        finally { if(!again.HasExited) again.Kill(); }
        using(var run=Registry.CurrentUser.CreateSubKey(RunPath)) run.DeleteValue(Seed,false);
    }

    // .NET would load a library named in this variable. A pipe shows who tries, without giving anyone a library.
    static bool Bites(string program,string argument,string value)
    {
        var name="DaDebloater11Lab"+Guid.NewGuid().ToString("N")+".dll";
        using var pipe=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous);
        var touched=pipe.WaitForConnectionAsync();
        var start=new ProcessStartInfo(program) { UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory,ArgumentList={argument,value} };
        start.Environment["CORECLR_ENABLE_PROFILING"]="1";
        start.Environment["CORECLR_PROFILER"]="{11111111-2222-3333-4444-555555555555}";
        start.Environment["CORECLR_PROFILER_PATH"]=@"\\.\pipe\"+name;
        using var step=Process.Start(start) ?? throw new IOException();
        bool hit=touched.Wait(8000);
        pipe.Dispose();
        // The app's own question may be open. No is button 7.
        var limit=DateTime.UtcNow.AddSeconds(30);
        while(!step.HasExited && DateTime.UtcNow<limit) { foreach(var box in Questions()) Answer(box,"7"); step.WaitForExit(500); }
        if(!step.HasExited) { step.Kill(true); throw new TimeoutException("The administrator step stayed open"); }
        return hit;
    }
    static AutomationElement[] Questions()=>[..AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.NameProperty,AdminTitle)).Cast<AutomationElement>()];
    static void Answer(AutomationElement box,params string[] ids)
    {
        try
        {
            foreach(var id in ids)
                if(box.FindFirst(TreeScope.Descendants,new AndCondition(TweakProbe.Id(id),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button))) is { } button) { Click(button); return; }
        }
        catch(Exception ex) when(ex is ElementNotAvailableException or ElementNotEnabledException or InvalidOperationException) { }
    }

    static void Through(Tweak[] set,bool undo)
    {
        using var step=Process.Start(new ProcessStartInfo(Starter) { UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory,
            ArgumentList={undo ? TweakEngine.UndoArgument : TweakEngine.ApplyArgument,string.Join(',',set.Select(t=>t.Key))} }) ?? throw new IOException();
        var limit=DateTime.UtcNow.AddMinutes(20);
        while(!step.HasExited && DateTime.UtcNow<limit) { foreach(var box in Questions()) Answer(box,"6","2"); step.WaitForExit(500); }
        if(!step.HasExited) { step.Kill(true); throw new TimeoutException(); }
        if(step.ExitCode is not (0 or 4)) throw new IOException("Exit "+step.ExitCode);
    }

    // The native starter with the administrator part of every level, then its refusals.
    static void Starts(Action<string,int> record,Action<string,int> bulk,Action<Tweak,string,string?> why)
    {
        record("StarterRefuses",new[]{new[]{"--admin-apply"},["--admin-other",MachineTweak],["--admin-apply","..\\a"]}.All(arguments=>
        {
            using var step=Process.Start(new ProcessStartInfo(Starter,arguments) { UseShellExecute=false })!;
            return step.WaitForExit(15000) && step.ExitCode==2;
        }) ? 1 : 0);
        // The app itself must react to the planted value. Otherwise a quiet starter would prove nothing.
        record("PlantControl",Bites(App,"--admin-none","x") ? 1 : 0);
        record("PlantIgnored",Bites(Starter,TweakEngine.ApplyArgument,MachineTweak) || TweakProbe.On(Item(MachineTweak)) ? 0 : 1);
        foreach(var (name,set) in TweakProbe.Bulks(true).Where(b=>b.Name is "Light" or "Medium" or "Heavy"))
        {
            var before=set.Select(TweakProbe.Snapshot).ToArray();
            Through(set,false);
            var on=set.Where(TweakProbe.On).ToArray();
            bulk("Bulk"+name+"Count",set.Length);
            bulk("Bulk"+name+"On",on.Length);
            foreach(var missed in set.Except(on)) why(missed,"Installed app, not on after "+name,null);
            bulk("Bulk"+name+"Health",TweakProbe.Healthy() ? 1 : 0);
            if(on.Length>0) Through(on,true);
            var (back,_)=TweakProbe.Returned(set,before,(t,b)=>why(t,"Installed app, not back after "+name,b),(_,_)=>{ });
            bulk("Bulk"+name+"Back",back);
        }
    }

    // A person answers Windows' own questions, because a script cannot and must not. AdminHelp answers the app's own ones.
    static void Asks(Action<string,int> record,Action<Tweak,string,string?> why,RegistryKey saved)
    {
        using var app=Open();
        try
        {
            Page(app,"ToolkitPage");
            record("DriveNo",Drives(app,"AnalyzeDrives","not given","Windows will ask for permission eight times during this test. A note like this one comes before each question.\n\nFor the first one, about the drive tool, choose NO.") ? 1 : 0);
            record("DriveYes",Drives(app,"AnalyzeDrives","analyzed","Now choose YES when Windows asks about the drive tool.") ? 1 : 0);
            var began=DateTime.Now.AddSeconds(-2);
            record("OptimizeYes",Drives(app,"OptimizeDrives","optimized","Now the drives get optimized. Choose YES.") ? 1 : 0);
            // Windows itself notes when it finished a drive.
            var system=Path.GetPathRoot(Environment.SystemDirectory)![..2];
            record("OptimizeSaved",DriveOptimizer.Read().Any(d=>d.Letter==system && d.LastRun>=began) ? 1 : 0);

            foreach(var level in Levels) Level(app,level,record,why,saved);

            var tweak=Item(MachineTweak);
            saved.SetValue("Kept",TweakProbe.Snapshot(tweak));
            if(!Unlocked(app)) return;
            ((TogglePattern)TweakProbe.Wait(app,TweakProbe.Id("Tweak"+tweak.Key),20).GetCurrentPattern(TogglePattern.Pattern)).Toggle();
            Press(app,TweakProbe.Id("TweakApply"),20);
            var next=TweakProbe.Wait(app,Named(ControlType.Button,"Continue"),20);
            Tell("Last question. Choose YES.");
            Click(next);
            Until(()=>Text(app,"TweakResult").Contains(" changed.",StringComparison.Ordinal),600);
            record("TweakYes",TweakProbe.On(tweak) ? 1 : 0);
            Close(app);
        }
        finally { if(!app.HasExited) app.Kill(); }
    }

    // A wrong answer can happen. Ask once more before it counts.
    static bool Drives(Process app,string id,string want,string note)
    {
        const string asking="asks for permission first";
        for(int attempt=0;attempt<2;attempt++)
        {
            var button=TweakProbe.Wait(app,TweakProbe.Id(id),120);
            if(id=="OptimizeDrives") { Click(button); button=TweakProbe.Wait(app,new AndCondition(Named(ControlType.Button,"Optimize all"),new NotCondition(TweakProbe.Id(id))),20); }
            Tell(note);
            Click(button);
            // The text of the previous run stays until the app has read the drives again.
            if(!Until(()=>Text(app,"DriveNote").Contains(asking,StringComparison.Ordinal),20)) continue;
            string said="";
            if(Until(()=>(said=Text(app,"DriveNote")).Length>0 && !said.Contains(asking,StringComparison.Ordinal),1800) &&
                said.Contains(want,StringComparison.Ordinal) && !said.Contains("stopped",StringComparison.Ordinal)) return true;
        }
        return false;
    }

    // One level on Home, then Undo. Heavy also removes up to two apps, the others keep all. Light and Medium get a No for the administrator part, Heavy a Yes.
    static void Level(Process app,GameProfile level,Action<string,int> record,Action<Tweak,string,string?> why,RegistryKey saved)
    {
        bool yes=level==GameProfile.Heavy;
        var names=TweakCatalog.Preset(level);
        var set=TweakCatalog.Items.Where(t=>names.Contains(t.Key)).Where(t=>
            { try { return TweakProbe.Inspect(t) is { Undo:false,Already:false }; } catch(Exception ex) when(ex is not OutOfMemoryException) { return false; } }).ToArray();
        var before=set.Select(TweakProbe.Snapshot).ToArray();
        ulong mask=PresetSelection.Defaults(level);
        var plan=PersonalSettings.ReviewPreset(level,mask);
        string Settings(GamePlan p)=>string.Join('|',p.Changes.Select(c=>$"{c.Id}={c.From}"));

        Page(app,"OverviewPage");
        if(!Until(()=>
        {
            if(TweakProbe.Find(app.Id,TweakProbe.Id(level+"Preset")) is not { Current.IsEnabled:true } card) return false;
            Click(card);
            Thread.Sleep(1500);
            return Text(app,"PresetTitle").Contains(" tweak",StringComparison.Ordinal);
        },180)) throw new TimeoutException(level+" was not offered");
        // Every app stays, except for the ones picked below.
        Select(TweakProbe.Wait(app,TweakProbe.Id("AppsPart"),20));
        if(Until(()=>TweakProbe.Find(app.Id,TweakProbe.Id("KeepAll"))!=null,10) && TweakProbe.Find(app.Id,TweakProbe.Id("KeepAll")) is { Current.IsEnabled:true } keep) Click(keep);
        var gone=yes ? ReleaseProbe.RemovalTargets.Where(f=>TweakProbe.Find(app.Id,TweakProbe.Id("Keep"+f))!=null).Take(2).ToArray() : [];
        foreach(var family in gone) ((TogglePattern)TweakProbe.Wait(app,TweakProbe.Id("Keep"+family),20).GetCurrentPattern(TogglePattern.Pattern)).Toggle();
        var apply=TweakProbe.Wait(app,TweakProbe.Id("ApplyPreset"),30);
        if(apply.Current.Name!=(gone.Length>0 ? "Review and apply" : "Apply "+level)) throw new InvalidOperationException("Unexpected choice: "+apply.Current.Name);
        Click(apply);
        var accept=TweakProbe.Wait(app,Named(ControlType.Button,gone.Length>0 ? "Apply and remove" : "Apply settings"),30);
        Tell($"{level} level. Choose {(yes ? "YES" : "NO")} when Windows asks.");
        Click(accept);
        if(!Until(()=>Text(app,"PresetResult").Contains(" changed.",StringComparison.Ordinal),1200)) throw new TimeoutException(level+" did not finish");
        bool refused=Text(app,"PresetResult").Contains("permission was not given",StringComparison.Ordinal);
        var expected=set.Where(t=>yes || !t.Admin).ToArray();
        record("Home"+level+"Answer",refused!=yes ? 1 : 0);
        record("Home"+level+"Count",expected.Length);
        record("Home"+level+"On",expected.Count(TweakProbe.On));
        record("Home"+level+"Extra",set.Except(expected).Count(TweakProbe.On));
        record("Home"+level+"Settings",PersonalSettings.ReviewPreset(level,mask) is { Undo:true } now && now.Backup.Profile==level ? 1 : 0);
        record("Home"+level+"Health",TweakProbe.Healthy() ? 1 : 0);
        foreach(var missed in expected.Where(t=>!TweakProbe.On(t))) why(missed,"Not on from Home for "+level,null);
        if(yes)
        {
            record("AppsCount",gone.Length);
            record("AppsGone",gone.Count(f=>!Present(f) && Recorded(f)));
            saved.SetValue("Apps",string.Join('|',gone));
        }

        if(yes) Tell("Now the Undo of this level. Choose YES again.");
        Press(app,new AndCondition(TweakProbe.Id("ApplyPreset"),new PropertyCondition(AutomationElement.NameProperty,"Undo settings")),60);
        Until(()=>set.All(t=>!TweakProbe.On(t)) && !PersonalSettings.ReviewPreset(level,mask).Undo,1200);
        Until(()=>Text(app,"PresetResult").Contains(" changed.",StringComparison.Ordinal),120);
        var (back,_)=TweakProbe.Returned(set,before,(t,b)=>why(t,"Not back from Home after "+level,b),(_,_)=>{ });
        record("Home"+level+"Back",back==set.Length && Settings(PersonalSettings.ReviewPreset(level,mask))==Settings(plan) ? 1 : 0);
    }

    // What Windows says about an app of this account, and whether the app remembers it for Restore.
    static bool Present(string family)=>new PackageManager().FindPackagesForUser("",family).Any(p=>!p.IsResourcePackage && p.Status.VerifyIsOK());
    static bool Recorded(string family)=>PersonalSettings.RecoveryList().Any(r=>r.Family==family);
    // Windows finishes a removal by itself after the app is gone, so wait until nothing moves any more.
    static void Settle(string family)
    {
        bool last=Present(family);
        for(int calm=0,all=0;calm<6 && all<90;all++) { Thread.Sleep(1000); bool now=Present(family); calm=now==last ? calm+1 : 0; last=now; }
    }
    // Restore shows an app that is gone, or one that an interrupted removal left in place. Both end with the app present and the entry gone.
    static bool RestoreApp(Process app,string family)
    {
        bool present=Present(family);
        var name=ProfileApps.Lookup(family).Name;
        Page(app,"RestorePage");
        var button=TweakProbe.Wait(app,Named(ControlType.Button,"Restore "+name),120);
        bool told=TweakProbe.Find(app.Id,Named(ControlType.Text,present ? "Back on this PC. Confirm to clear it from this list." : "Removed with this app"))!=null;
        Click(button);
        return Until(()=>Present(family) && !Recorded(family),180) && told && Until(()=>Text(app,"RestoreResult").Contains(name+" is installed again",StringComparison.Ordinal),90);
    }

    // The switches on Look & feel that have their own Undo. A guest has no battery, so that one is never there.
    static readonly (PersonalFeature Id,string Title)[] Looks=[(PersonalFeature.SearchIcon,"Search icon"),(PersonalFeature.Battery,"Battery percentage"),
        (PersonalFeature.StickyKeys,"Sticky Keys"),(PersonalFeature.NumLock,"Num Lock at sign-in"),(PersonalFeature.NewOutlook,"Hide the new Outlook switch")];
    const string Outlook=@"Software\Microsoft\Office\16.0\Outlook";
    static FeatureChange? Feature(PersonalFeature id) { try { return PersonalSettings.InspectFeature(id); } catch(Exception ex) when(ex is not OutOfMemoryException) { return null; } }
    static string Number(long? value)=>value?.ToString() ?? "none";

    static void LooksOn(Process app,Action<string,int> record,Action<string> note,RegistryKey saved)
    {
        // Classic Outlook is not in the guest. Its empty key is enough for the switch, and shows only that the value is written and undone.
        using(Registry.CurrentUser.CreateSubKey(Outlook)) { }
        int count=0,on=0;
        Page(app,"CustomPage");
        foreach(var (id,title) in Looks)
        {
            if(Feature(id) is not { Undo:false } plan) { if(id!=PersonalFeature.Battery) note("Not offered: "+title); continue; }
            count++;
            saved.SetValue("Look"+id,Number(plan.From));
            if(Flip(app,title,"Apply") && Until(()=>Feature(id) is { Undo:true } now && now.From==plan.Target,30)) on++; else note($"Not changed: {title}, {Number(plan.From)} to {Number(plan.Target)}");
            Until(()=>Text(app,"CustomNotice").StartsWith(title,StringComparison.Ordinal),30);
        }
        record("LookBattery",Feature(PersonalFeature.Battery)==null ? 0 : 1);
        record("LookCount",count);
        record("LookOn",on);
    }
    static void LooksBack(Process app,Action<string,int> record,Action<string> note,RegistryKey saved)
    {
        int back=0;
        Page(app,"CustomPage");
        foreach(var (id,title) in Looks)
        {
            if(saved.GetValue("Look"+id) is not string before) continue;
            if(Feature(id) is { Undo:true } && Flip(app,title,"Undo") && Until(()=>Feature(id) is { Undo:false } now && Number(now.From)==before,30)) back++;
            else note($"Not back: {title}, was {before}, now {(Feature(id) is { } now ? Number(now.From) : "unreadable")}");
            Until(()=>Text(app,"CustomNotice").StartsWith(title,StringComparison.Ordinal),30);
        }
        record("LookBack",back);
    }

    // A real startup task of an installed app package. Terminal first, because its window shows whether Windows started it.
    const string Tasks=@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";
    static (string Family,string Task,string Folder)? StartTask()
    {
        var found=new List<(string Family,string Task,string Folder)>();
        foreach(var package in new PackageManager().FindPackagesForUser(""))
            try
            {
                var folder=package.InstalledLocation.Path;
                foreach(var item in XDocument.Load(Path.Combine(folder,"AppxManifest.xml")).Descendants().Where(e=>e.Name.LocalName=="StartupTask"))
                    if(item.Attribute("TaskId")?.Value is { } task && State(package.Id.FamilyName,task) is int) found.Add((package.Id.FamilyName,task,folder));
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Xml.XmlException or COMException) { }
        return found.Count==0 ? null : found.OrderBy(f=>f.Family.StartsWith("Microsoft.WindowsTerminal_",StringComparison.Ordinal) ? 0 : 1).First();
    }
    static int? State(string family,string task) { using var key=Registry.CurrentUser.OpenSubKey($@"{Tasks}\{family}\{task}"); return key?.GetValue("State") as int?; }
    static void SetState(string family,string task,int state) { using var key=Registry.CurrentUser.OpenSubKey($@"{Tasks}\{family}\{task}",true)!; key.SetValue("State",state,RegistryValueKind.DWord); key.Flush(); }
    static bool Runs(string folder)=>Process.GetProcesses().Any(p=>
    {
        using(p) try { return p.MainModule?.FileName.StartsWith(folder+@"\",StringComparison.OrdinalIgnoreCase)==true; }
            catch(Exception ex) when(ex is System.ComponentModel.Win32Exception or InvalidOperationException) { return false; }
    });

    // Takes away the app and puts it back until something stops it. The first round is reported when the app has saved its intent.
    static int Loop(string family,RegistryKey key)
    {
        using var watch=Task.Run(()=>
        {
            while(true)
            {
                try { if(Recorded(family)) { key.SetValue("LoopRounds",1,RegistryValueKind.DWord); return; } } catch(Exception ex) when(ex is not OutOfMemoryException) { }
                Thread.Sleep(50);
            }
        });
        for(var limit=DateTime.UtcNow.AddMinutes(4);DateTime.UtcNow<limit;)
        {
            var target=ProfileApps.Candidates(new WindowsScanner().ScanAsync(default).GetAwaiter().GetResult(),GameProfile.Heavy,DateOnly.FromDateTime(DateTime.Today)).Single(r=>r.Family==family);
            PersonalSettings.ApplyWithApps(GameProfile.Heavy,null,[target],_=>{});
            PersonalSettings.RestoreApp(target);
        }
        return 923;
    }
    // Never gone without an entry on Restore. That would be an app the person cannot get back.
    static void Kills(string family,string tag,Action<string,int> record,Action<string> note,RegistryKey key)
    {
        using var user=WindowsIdentity.GetCurrent();
        int pending=0,absent=0;
        var shown=new HashSet<bool>();
        record("RemovalShown",0);
        for(int kill=1;kill<=8;kill++)
        {
            key.SetValue("LoopRounds",0,RegistryValueKind.DWord);
            using var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute=false,WorkingDirectory=AppContext.BaseDirectory,ArgumentList={"SetupLoop",user.User!.Value,tag} })!;
            try
            {
                if(!SpinWait.SpinUntil(()=>child.HasExited || (int)key.GetValue("LoopRounds")!>0,90000) || child.HasExited) throw new InvalidOperationException($"Removal {kill} did not start");
                // Right after the start most of the time, because the removal itself is short.
                Thread.Sleep(RandomNumberGenerator.GetInt32(kill%2==0 ? 1500 : 9000));
                if(child.HasExited) throw new InvalidOperationException($"Removal {kill} ended by itself");
            }
            finally { if(!child.HasExited) child.Kill(); child.WaitForExit(); }
            Settle(family);
            bool present=Present(family),saved=Recorded(family);
            if(!present && !saved) { note($"Kill {kill}: the app is gone and Restore does not know it"); record("RemovalSafe",0); return; }
            if(saved)
            {
                pending++;
                if(!present) absent++;
                // The page once for each kind of leftover, the engine for the rest.
                if(shown.Add(present))
                {
                    using var app=Open();
                    try { if(RestoreApp(app,family)) record("RemovalShown",(int)key.GetValue("SetupRemovalShown")!+1); else note($"Kill {kill}: Restore did not bring it back, present {present}"); Close(app); }
                    finally { if(!app.HasExited) app.Kill(); }
                }
                else PersonalSettings.RestoreApp(PersonalSettings.RecoveryList().Single(r=>r.Family==family));
            }
            if(!Present(family) || Recorded(family)) { note($"Kill {kill}: not restored"); record("RemovalSafe",0); return; }
            record("RemovalKills",kill);
            record("RemovalPending",pending);
            record("RemovalAbsent",absent);
        }
        record("RemovalKinds",shown.Count);
        record("RemovalSafe",1);
    }

    // The published 0.39 and the installed app both ask the fake server. The digest is the one GitHub shows for the 0.39 download.
    const string PublishedDigest="2A51EC629B1531162AFB430437D769215809ECEDD068A5CCCF7E57F1CA255CF7";
    static bool Asks039(string file)
    {
        // Held open for reading, so nobody can swap the file between the check and the start.
        using var held=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(Convert.ToHexString(SHA256.HashData(held))!=PublishedDigest) throw new InvalidDataException("Not the published 0.39");
        using var app=Process.Start(new ProcessStartInfo(file) { UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory }) ?? throw new IOException();
        try
        {
            if(!SpinWait.SpinUntil(()=>{ app.Refresh(); return app.HasExited || app.MainWindowHandle!=0 && app.MainWindowTitle=="DaDebloater11" && app.Responding; },90000) || app.HasExited) throw new TimeoutException("0.39 did not open");
            Page(app,"ToolkitPage");
            bool told=Newer(app,$"Version {FakeRelease.Offered} available");
            Close(app);
            return told;
        }
        finally { if(!app.HasExited) app.Kill(); }
    }
    static bool Newer(Process app,string want)
    {
        Press(app,TweakProbe.Id("UpdateButton"),90);
        Press(app,Named(ControlType.Button,"Check now"),20);
        return Until(()=>Text(app,"UpdateStatus")==want,40);
    }
    static void Update(string tag,Action<string,int> record,Action<string> note)
    {
        record("UpdateOld",Asks039(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),tag,"published.exe")) ? 1 : 0);
        var version=FileVersionInfo.GetVersionInfo(App);
        bool older=new Version(version.FileMajorPart,version.FileMinorPart,version.FileBuildPart)<new Version(FakeRelease.Offered);
        using var app=Open();
        try
        {
            bool told=Newer(app,older ? $"Version {FakeRelease.Offered} is out." : "You have the newest version.");
            if(!told) note("Installed app said: "+Text(app,"UpdateStatus"));
            record("UpdateNow",told && (TweakProbe.Find(app.Id,TweakProbe.Id("UpdateGet"))!=null)==older ? 1 : 0);
            Close(app);
        }
        finally { if(!app.HasExited) app.Kill(); }
    }
    // Sends the name of the release server to this guest and trusts one certificate for it. Taken back at the end, and by the checkpoint.
    static void Serve(RegistryKey key,Action<string,int> record)
    {
        var hosts=Path.Combine(Environment.SystemDirectory,@"drivers\etc\hosts");
        var original=File.ReadAllBytes(hosts);
        using var certificate=FakeRelease.Certificate();
        using var trusted=X509CertificateLoader.LoadCertificate(certificate.RawData);
        using var store=new X509Store(StoreName.Root,StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadWrite);
        using var listener=new TcpListener(IPAddress.Loopback,443);
        listener.Start();
        try
        {
            // Meant for the disposable guest only. SoftwareProbe refuses every other machine before this runs.
#pragma warning disable CA5380
            store.Add(trusted);
#pragma warning restore CA5380
            File.AppendAllText(hosts,$"\r\n127.0.0.1 {FakeRelease.Host}\r\n");
            int served=0;
            record("UpdateServed",0);
            key.SetValue("LoopRounds",1,RegistryValueKind.DWord);
            var limit=DateTime.UtcNow.AddMinutes(20);
            FakeRelease.Serve(listener,certificate,()=>DateTime.UtcNow>limit || key.GetValue("SetupUpdateDone")!=null,()=>record("UpdateServed",++served));
        }
        finally { File.WriteAllBytes(hosts,original); store.Remove(trusted); }
    }

    internal static int Run(string mode,string tag)
    {
        using var key=Registry.CurrentUser.CreateSubKey(@"Software\"+tag+@"\Activity");
        using var saved=Registry.CurrentUser.CreateSubKey(@"Software\"+tag+@"\Tweaks");
        void Record(string name,int value) { key.SetValue("Setup"+name,value,RegistryValueKind.DWord); key.Flush(); }
        void Bulk(string name,int value) { key.SetValue("Admin"+name,value,RegistryValueKind.DWord); key.Flush(); }
        int notes=0;
        void Note(string text) => saved.SetValue($"Why{mode}{++notes}",text.Length>1500 ? text[..1500] : text);
        void Why(Tweak tweak,string reason,string? before)
        {
            string now;
            try { now=TweakProbe.Snapshot(tweak); } catch(Exception ex) when(ex is not OutOfMemoryException) { now=ex.Message; }
            Note($"{mode} {tweak.Key}: {reason}"+(before==null ? "" : $" || before {before} || now {now}"));
        }
        try
        {
            if(!Directory.Exists(Folder)) return 920;
            switch(mode)
            {
                case "SetupPages": Pages(Record); return 8040;
                case "SetupAsk":
                    try { Asks(Record,Why,saved); } finally { Record("AskDone",1); }
                    return 8040;
                case "AdminHelp":
                    // Only the app's own questions. The ones from Windows are on a desktop no program can reach.
                    key.SetValue("LoopRounds",1,RegistryValueKind.DWord);
                    for(var limit=DateTime.UtcNow.AddMinutes(85);DateTime.UtcNow<limit && key.GetValue("SetupAskDone")==null;Thread.Sleep(700))
                        foreach(var box in Questions()) Answer(box,"6","2");
                    return 8040;
                case "AdminSetup": Starts(Record,Bulk,Why); return 8040;
                case "SetupLeave":
                    // Stays open on purpose. The host updates the app next.
                    using(var open=Open())
                    {
                        LooksOn(open,Record,Note,saved);
                        if(StartTask() is { } start)
                        {
                            // On, as if the person had allowed it in Windows Settings. The app then turns it off.
                            saved.SetValue("Task",string.Join('|',start.Family,start.Task,start.Folder,State(start.Family,start.Task)));
                            SetState(start.Family,start.Task,2);
                            var name=PersonalSettings.OtherStartup().Entries.Single(e=>e.Family==start.Family && e.Task==start.Task).Name;
                            saved.SetValue("TaskName",name);
                            Page(open,"DebloatPage");
                            Select(TweakProbe.Wait(open,TweakProbe.Id("ShellTab"),60));
                            Record("TaskOff",Flip(open,name,"Turn off") && Until(()=>State(start.Family,start.Task)==1,20) ? 1 : 0);
                        }
                        else Note("No installed app package has a startup task");
                        Page(open,"TweakPage");
                        Record("LeftOpen",open.HasExited ? 0 : 1);
                    }
                    return 8040;
                case "SetupAfter":
                    var gone=((string)saved.GetValue("Apps","")!).Split('|',StringSplitOptions.RemoveEmptyEntries);
                    var task=((string)saved.GetValue("Task","")!).Split('|');
                    if(task.Length==4)
                    {
                        Record("TaskKept",State(task[0],task[1])==1 ? 1 : 0);
                        Record("TaskQuiet",Until(()=>Runs(task[2]),60) ? 0 : 1);
                    }
                    Record("AppsStayed",gone.Count(f=>!Present(f) && Recorded(f)));
                    Record("LookKept",Looks.Count(l=>saved.GetValue("Look"+l.Id)!=null && Feature(l.Id) is { Undo:true } now && now.From==PersonalSettings.NextFeature(l.Id,now.Target)));
                    using(var app=Open())
                        try
                        {
                            Record("AfterUnlocked",Until(()=>TweakProbe.Find(app.Id,TweakProbe.Id("RestorePage"))!=null,60) && Unlocked(app) ? 1 : 0);
                            Record("AfterKept",TweakProbe.On(Item(MachineTweak)) ? 1 : 0);
                            LooksBack(app,Record,Note,saved);
                            Record("AppsBack",gone.Count(f=>RestoreApp(app,f)));
                            if(task.Length==4)
                            {
                                Press(app,Named(ControlType.Button,"Turn on: "+(string)saved.GetValue("TaskName")!),120);
                                Press(app,Named(ControlType.Button,"Undo"),20);
                                Record("TaskBack",Until(()=>State(task[0],task[1])==2,30) ? 1 : 0);
                                Until(()=>Text(app,"RestoreResult").Contains("is back",StringComparison.Ordinal),60);
                            }
                            Record("AfterClosed",Close(app) ? 1 : 0);
                        }
                        finally { if(!app.HasExited) app.Kill(); }
                    return 8040;
                case "AdminSetupEnd":
                    var kept=Item(MachineTweak);
                    Through([kept],true);
                    var before=(string)saved.GetValue("Kept")!;
                    var player=TweakProbe.PlayerState();
                    if(player!=TweakProbe.PlayerBack) Note("Old Media Player after the restart: "+player);
                    Record("AfterBack",player==TweakProbe.PlayerBack && !TweakProbe.On(kept) && TweakProbe.Same(kept,TweakProbe.Loose(before),TweakProbe.Loose(TweakProbe.Snapshot(kept))) ? 1 : 0);
                    Record("AfterHealth",TweakProbe.Healthy() ? 1 : 0);
                    return 8040;
                case "SetupLoop": return Loop(((string)saved.GetValue("Apps")!).Split('|')[0],key);
                case "SetupKill": Kills(((string)saved.GetValue("Apps")!).Split('|')[0],tag,Record,Note,key); return 8040;
                case "SetupRecover":
                    // The same app that stayed quiet after the first restart must start now. Otherwise quiet would prove nothing.
                    var entry=((string)saved.GetValue("Task","")!).Split('|');
                    if(entry.Length==4) { Record("TaskStarts",Until(()=>Runs(entry[2]),150) ? 1 : 0); if(int.TryParse(entry[3],out int first)) SetState(entry[0],entry[1],first); }
                    var family=((string)saved.GetValue("Apps")!).Split('|')[0];
                    Settle(family);
                    bool known=Recorded(family);
                    Record("CutPending",known ? 1 : 0);
                    Record("CutSafe",known || Present(family) ? 1 : 0);
                    if(known)
                        using(var app=Open())
                            try { Record("CutShown",RestoreApp(app,family) ? 1 : 0); Close(app); }
                            finally { if(!app.HasExited) app.Kill(); }
                    Record("CutBack",Present(family) && !Recorded(family) ? 1 : 0);
                    Record("CutHealth",TweakProbe.Healthy() ? 1 : 0);
                    return 8040;
                case "AdminServe": Serve(key,Record); return 8040;
                case "SetupUpdate":
                    try { Update(tag,Record,Note); } finally { Record("UpdateDone",1); }
                    return 8040;
                default: return 921;
            }
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { Note($"{mode} stopped: {ex.GetType().Name} {ex.Message}"); Record("Error",ex.HResult); return 922; }
    }
}
