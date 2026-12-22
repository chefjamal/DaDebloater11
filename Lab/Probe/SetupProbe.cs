using DaDebloater11;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Windows.Automation;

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
        if(!string.Equals(app!.MainModule?.FileName,App,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Another copy started");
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
        {
            var item=TweakProbe.Wait(app,toggle,60);
            if(item.TryGetCurrentPattern(ScrollItemPattern.Pattern,out var scroll)) ((ScrollItemPattern)scroll).ScrollIntoView();
            item.SetFocus();
            Thread.Sleep(400);
            if(!item.Current.HasKeyboardFocus) continue;
            TweakProbe.Tap(0x20);
            if(Until(()=>TweakProbe.Find(app.Id,Named(ControlType.Button,confirm))!=null,8)) { Click(TweakProbe.Find(app.Id,Named(ControlType.Button,confirm))!); return true; }
        }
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
                Click(TweakProbe.Wait(app,TweakProbe.Id("ConfirmAction"),10));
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
            Click(TweakProbe.Wait(again,Named(ControlType.Button,"Turn on: "+Seed),120));
            Click(TweakProbe.Wait(again,Named(ControlType.Button,"Undo"),20));
            record("StartupBack",Until(()=>Approval()==null,30) ? 1 : 0);
            Click(TweakProbe.Wait(again,Named(ControlType.Button,"Undo: "+clock.Title),60));
            Click(TweakProbe.Wait(again,Named(ControlType.Button,"Undo tweak"),20));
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
            // A wrong answer can happen. Ask once more before it counts.
            foreach(bool yes in new[]{false,true})
                for(int attempt=0;attempt<2;attempt++)
                {
                    var button=TweakProbe.Wait(app,TweakProbe.Id("AnalyzeDrives"),120);
                    Tell(yes ? "Now choose YES when Windows asks about the drive tool." : "Windows will ask for permission seven times during this test. A note like this one comes before each question.\n\nFor the first one, about the drive tool, choose NO.");
                    Click(button);
                    var want=yes ? "analyzed" : "Permission was not given";
                    bool done=Until(()=>Text(app,"DriveNote") is var note && (note.Contains("analyzed",StringComparison.Ordinal) || note.Contains("not given",StringComparison.Ordinal) || note.Contains("stopped",StringComparison.Ordinal)),900);
                    bool right=done && Text(app,"DriveNote").Contains(want,StringComparison.Ordinal);
                    record(yes ? "DriveYes" : "DriveNo",right ? 1 : 0);
                    if(right) break;
                }

            foreach(var level in Levels) Level(app,level,record,why);

            var tweak=Item(MachineTweak);
            saved.SetValue("Kept",TweakProbe.Snapshot(tweak));
            if(!Unlocked(app)) return;
            ((TogglePattern)TweakProbe.Wait(app,TweakProbe.Id("Tweak"+tweak.Key),20).GetCurrentPattern(TogglePattern.Pattern)).Toggle();
            Click(TweakProbe.Wait(app,TweakProbe.Id("TweakApply"),20));
            var next=TweakProbe.Wait(app,Named(ControlType.Button,"Continue"),20);
            Tell("Last question. Choose YES.");
            Click(next);
            Until(()=>Text(app,"TweakResult").Contains(" changed.",StringComparison.Ordinal),600);
            record("TweakYes",TweakProbe.On(tweak) ? 1 : 0);
            Close(app);
        }
        finally { if(!app.HasExited) app.Kill(); }
    }

    // One level on Home with all apps kept, then Undo. Light and Medium get a No for the administrator part, Heavy a Yes.
    static void Level(Process app,GameProfile level,Action<string,int> record,Action<Tweak,string,string?> why)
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
        // This test is about settings and tweaks. App removal has its own.
        Select(TweakProbe.Wait(app,TweakProbe.Id("AppsPart"),20));
        if(Until(()=>TweakProbe.Find(app.Id,TweakProbe.Id("KeepAll"))!=null,10) && TweakProbe.Find(app.Id,TweakProbe.Id("KeepAll")) is { Current.IsEnabled:true } keep) Click(keep);
        var apply=TweakProbe.Wait(app,TweakProbe.Id("ApplyPreset"),30);
        if(apply.Current.Name!="Apply "+level) throw new InvalidOperationException("Unexpected choice: "+apply.Current.Name);
        Click(apply);
        var accept=TweakProbe.Wait(app,Named(ControlType.Button,"Apply settings"),30);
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

        if(yes) Tell("Now the Undo of this level. Choose YES again.");
        Click(TweakProbe.Wait(app,new AndCondition(TweakProbe.Id("ApplyPreset"),new PropertyCondition(AutomationElement.NameProperty,"Undo settings")),60));
        Until(()=>set.All(t=>!TweakProbe.On(t)) && !PersonalSettings.ReviewPreset(level,mask).Undo,1200);
        Until(()=>Text(app,"PresetResult").Contains(" changed.",StringComparison.Ordinal),120);
        var (back,_)=TweakProbe.Returned(set,before,(t,b)=>why(t,"Not back from Home after "+level,b),(_,_)=>{ });
        record("Home"+level+"Back",back==set.Length && Settings(PersonalSettings.ReviewPreset(level,mask))==Settings(plan) ? 1 : 0);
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
                    using(var open=Open()) { Page(open,"TweakPage"); Record("LeftOpen",open.HasExited ? 0 : 1); }
                    return 8040;
                case "SetupAfter":
                    using(var app=Open())
                        try
                        {
                            Record("AfterUnlocked",Until(()=>TweakProbe.Find(app.Id,TweakProbe.Id("RestorePage"))!=null,60) && Unlocked(app) ? 1 : 0);
                            Record("AfterKept",TweakProbe.On(Item(MachineTweak)) ? 1 : 0);
                            Record("AfterClosed",Close(app) ? 1 : 0);
                        }
                        finally { if(!app.HasExited) app.Kill(); }
                    return 8040;
                case "AdminSetupEnd":
                    var kept=Item(MachineTweak);
                    Through([kept],true);
                    var before=(string)saved.GetValue("Kept")!;
                    Record("AfterBack",!TweakProbe.On(kept) && TweakProbe.Same(kept,TweakProbe.Loose(before),TweakProbe.Loose(TweakProbe.Snapshot(kept))) ? 1 : 0);
                    Record("AfterHealth",TweakProbe.Healthy() ? 1 : 0);
                    return 8040;
                default: return 921;
            }
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { Note($"{mode} stopped: {ex.GetType().Name} {ex.Message}"); Record("Error",ex.HResult); return 922; }
    }
}
