using DaDebloater11;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Automation;

namespace LabProbe;

// Runs every compiled tweak for real, only inside the disposable guest. Values are read back with separate code, not through the app.
internal static class TweakProbe
{
    static string? Raw(TweakEdit edit,string path)
    {
        using var key=(edit.Kind is EditKind.User or EditKind.Graphics or EditKind.Bit or EditKind.UserPolicy ? Registry.CurrentUser : edit.Kind==EditKind.SignIn ? Registry.Users : Registry.LocalMachine)
            .OpenSubKey(edit.Kind==EditKind.Service ? @"SYSTEM\CurrentControlSet\Services\"+path : path);
        if(key==null) return "no key";
        var name=edit.Kind==EditKind.Graphics ? "DirectXUserGlobalSettings" : edit.Kind==EditKind.Bit ? edit.Name.Split(':')[0] : edit.Name;
        return key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) switch
            { null=>null, byte[] data when edit.Kind==EditKind.Bit && edit.Name.Split(':') is [_,var index,var mask]=>(data[int.Parse(index)]&byte.Parse(mask))!=0 ? "Bit/1" : "Bit/0", // Explorer keeps the rest of these bytes itself.
                string text when edit.Kind==EditKind.Graphics=>text.Split(';').FirstOrDefault(p=>p.StartsWith(edit.Name+"=",StringComparison.Ordinal)), // Options share this one value.
                byte[] data=>Convert.ToHexString(data), var value=>key.GetValueKind(name)+"/"+value };
    }
    static bool Plain(TweakEdit edit)=>edit.Kind is EditKind.User or EditKind.Graphics or EditKind.Bit or EditKind.Machine or EditKind.Service or EditKind.UserPolicy or EditKind.SignIn;
    static IEnumerable<string> Paths(TweakEdit edit)
    {
        if(!edit.Path.EndsWith('*')) return [edit.Path];
        using var key=(edit.Kind==EditKind.User ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(edit.Path[..^2]);
        return key==null ? [] : [..key.GetSubKeyNames().Select(n=>edit.Path[..^1]+n)];
    }
    internal static string Snapshot(Tweak tweak)=>JsonSerializer.Serialize(tweak.Edits.Where(Plain)
        .SelectMany(e=>Paths(e).Select(p=>$"{p}|{e.Name}|{Raw(e,p)}")).ToArray());

    // Boot options, scheduled tasks, power plans and network settings are no plain registry values. These are read the way the app reads them, while the option is off.
    internal static string Others(Tweak tweak)
    {
        if(tweak.Edits.All(Plain) || Optional(tweak)) return "";
        try
        {
            var plan=Inspect(tweak)!;
            return plan.Undo ? "still on" : plan.Already ? "on without Undo" : string.Join(" ; ",plan.Rows.Where(r=>!Plain(new(r.Kind,r.Path,r.Name,r.To))).Select(r=>$"{r.Kind}|{r.Path}|{r.Name}|{r.From}"));
        }
        catch(InvalidOperationException) { return "not on this PC"; }
    }

    // Windows writes "hidden" for a tray icon as soon as our value is gone. That is how a new icon starts.
    static bool Tray(Tweak tweak)=>tweak.Edits.Any(e=>e.Path==TweakCatalog.TrayIcons);
    internal static bool Same(Tweak tweak,string before,string now)=>before==now || PrinterDecided(tweak,before,now) || SharingWaits(tweak,before,now) || Tray(tweak) && before.Replace("|DWord/0","|")==now.Replace("|DWord/0","|");
    static bool Optional(Tweak tweak)=>tweak.Edits.Any(e=>e.Kind==EditKind.Feature);
    internal static TweakPlan? Inspect(Tweak tweak)=>tweak.Admin ? AdminTweaks.Inspect(tweak) : PersonalSettings.InspectTweak(tweak);
    static void Commit(Tweak tweak,bool undo)
    {
        if(tweak.Admin)
        {
            var result=AdminTweaks.Run([tweak],undo).Single();
            if(!result.Done) throw new IOException(result.Problem);
        }
        else
        {
            var plan=PersonalSettings.InspectTweak(tweak)!;
            if(plan.Undo!=undo) throw new InvalidOperationException();
            PersonalSettings.ApplyTweak(plan);
        }
    }

    internal static AutomationElement? Find(int process,Condition condition)
    {
        foreach(AutomationElement window in AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ProcessIdProperty,process)))
            try
            {
                if(window.FindFirst(TreeScope.Descendants,condition) is { } found) return found;
            }
            catch(ElementNotAvailableException) { }
        return null;
    }
    internal static AutomationElement Wait(Process app,Condition condition,int seconds)
    {
        AutomationElement? found=null;
        // The page may redraw while it is being read.
        bool Ready() { try { return (found=Find(app.Id,condition))?.Current.IsEnabled==true; } catch(ElementNotAvailableException) { found=null; return false; } }
        if(!SpinWait.SpinUntil(()=>app.HasExited || Ready(),seconds*1000) || found==null) throw new TimeoutException();
        return found;
    }
    internal static Condition Id(string id)=>new PropertyCondition(AutomationElement.AutomationIdProperty,id);
    static Process App(params string[] arguments)
    {
        var file=Path.Combine(AppContext.BaseDirectory,"Portable","DaDebloater11.exe");
        var start=new ProcessStartInfo(file) { UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file)! };
        foreach(var argument in arguments) start.ArgumentList.Add(argument);
        return Process.Start(start) ?? throw new IOException();
    }

    // The administrator step itself, with its own confirmation. Button 6 is Yes on every language.
    static bool AdminStep(Tweak tweak)
    {
        foreach(var verb in new[]{TweakEngine.ApplyArgument,TweakEngine.UndoArgument})
        {
            using var app=App(verb,tweak.Key);
            var limit=DateTime.UtcNow.AddMinutes(3);
            while(!app.HasExited && DateTime.UtcNow<limit)
            {
                try { if(Find(app.Id,Id("6")) is { } yes) ((InvokePattern)yes.GetCurrentPattern(InvokePattern.Pattern)).Invoke(); }
                catch(Exception ex) when(ex is ElementNotAvailableException or ElementNotEnabledException or InvalidOperationException) { }
                app.WaitForExit(500);
            }
            if(!app.HasExited) { app.Kill(); return false; }
            if(app.ExitCode!=0 || Inspect(tweak)!.Undo!=(verb==TweakEngine.ApplyArgument)) return false;
        }
        return true;
    }

    // One switch through the real page: on, review, continue, verify, then back off.
    static bool Page(Tweak tweak)
    {
        using var app=App();
        try
        {
            var item=Wait(app,Id("TweakPage"),60);
            ((SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            var group=Wait(app,Id("Tweaks"+string.Concat(tweak.Group.Where(char.IsLetter))),60);
            ((ExpandCollapsePattern)group.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
            foreach(bool on in new[]{true,false})
            {
                var toggle=Wait(app,Id("Tweak"+tweak.Key),60);
                ((TogglePattern)toggle.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
                ((InvokePattern)Wait(app,Id("TweakApply"),20).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                var next=Wait(app,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.NameProperty,"Continue")),20);
                ((InvokePattern)next.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                if(!SpinWait.SpinUntil(()=>Inspect(tweak)!.Undo==on,20000)) return false;
                Thread.Sleep(3000);
            }
            app.CloseMainWindow();
            return app.WaitForExit(15000);
        }
        finally { if(!app.HasExited) app.Kill(); }
    }

    // The sets people really apply in one go. Only options this guest has and that are still off.
    internal static IEnumerable<(string Name,Tweak[] Set)> Bulks(bool admin)
    {
        var free=new List<Tweak>();
        foreach(var tweak in TweakCatalog.Items)
            try { if(Inspect(tweak) is { Undo:false,Already:false }) free.Add(tweak); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { }
        var mine=free.Where(t=>t.Admin==admin).ToArray();
        yield return ("Twelve",[..mine.Where(t=>t.Level>0).GroupBy(t=>t.Group).SelectMany(g=>g.Select((t,i)=>(t,i))).OrderBy(x=>x.i).Select(x=>x.t).Take(12)]);
        foreach(var (name,level) in new[]{("Light",1),("Medium",2),("Heavy",3)}) yield return (name,[..mine.Where(t=>t.Level>0 && t.Level<=level)]);
        var all=new List<Tweak>();
        // Optional features have their own step. Windows finishes them during a restart, which would disturb the settings checked there.
        foreach(var tweak in mine.Where(t=>!Optional(t))) if(!all.Any(tweak.Clashes)) all.Add(tweak);
        yield return ("All",[..all]);
    }
    internal static bool On(Tweak tweak)
    {
        try { return Inspect(tweak)?.Undo==true; }
        catch(InvalidOperationException) { return false; } // Not on this PC, or a competing choice is on.
    }
    static void Press(Process app,params string[] ids)
    {
        try
        {
            foreach(var id in ids)
                if(Find(app.Id,new AndCondition(Id(id),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button))) is { } button)
                { ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke(); return; }
        }
        catch(Exception ex) when(ex is ElementNotAvailableException or ElementNotEnabledException or InvalidOperationException) { }
    }

    // One administrator step for the whole set. Button 6 is Yes, 2 closes the list of refused options.
    static void AdminBulk(Tweak[] set,bool undo)
    {
        using var app=App(undo ? TweakEngine.UndoArgument : TweakEngine.ApplyArgument,string.Join(',',set.Select(t=>t.Key)));
        var limit=DateTime.UtcNow.AddMinutes(35);
        while(!app.HasExited && DateTime.UtcNow<limit) { Press(app,"6","2"); app.WaitForExit(500); }
        if(!app.HasExited) { app.Kill(); throw new TimeoutException(); }
        if(app.ExitCode is not (0 or 4)) throw new IOException("Exit "+app.ExitCode);
    }

    // The whole set through the real page: choose, review once, continue. Administrator options are covered by AdminBulk.
    static bool PageBulk(string name,Tweak[] set,bool undo)
    {
        using var app=App();
        try
        {
            ((SelectionItemPattern)Wait(app,Id("TweakPage"),60).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            var window=AutomationElement.FromHandle(app.MainWindowHandle);
            foreach(var group in TweakCatalog.Items.Select(t=>t.Group).Distinct())
                ((ExpandCollapsePattern)Wait(app,Id("Tweaks"+string.Concat(group.Where(char.IsLetter))),60).GetCurrentPattern(ExpandCollapsePattern.Pattern)).Expand();
            Wait(app,Id("Tweak"+set[0].Key),60);
            Dictionary<string,AutomationElement> Switches()=>window.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty,true))
                .Cast<AutomationElement>().Where(e=>e.Current.AutomationId.StartsWith("Tweak",StringComparison.Ordinal)).ToDictionary(e=>e.Current.AutomationId[5..]);
            static TogglePattern Toggle(AutomationElement e)=>(TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern);
            // What an earlier level turned on stays on, and administrator options have their own step.
            var already=Switches().Where(s=>Toggle(s.Value).Current.ToggleState==ToggleState.On).Select(s=>s.Key).ToArray();
            var others=TweakCatalog.Items.Where(t=>t.Admin).Select(t=>t.Key).ToHashSet(StringComparer.Ordinal);
            bool picked=true;
            if(!undo && name is "Light" or "Medium" or "Heavy")
            {
                var preset=Wait(app,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.NameProperty,name)),20);
                ((InvokePattern)preset.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Thread.Sleep(1500);
                var now=Switches();
                picked=set.All(t=>Toggle(now[t.Key]).Current.ToggleState==ToggleState.On);
            }
            var wanted=(undo ? already.Where(others.Contains) : [..set.Select(t=>t.Key),..already]).ToHashSet(StringComparer.Ordinal);
            // Off first, so a choice that shares a value with a wanted one cannot switch it off again.
            foreach(bool on in new[]{false,true})
                foreach(var (key,element) in Switches())
                    if(element.Current.IsEnabled && wanted.Contains(key)==on && Toggle(element).Current.ToggleState==ToggleState.On!=on) Toggle(element).Toggle();
            ((InvokePattern)Wait(app,Id("TweakApply"),20).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            var next=Wait(app,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.NameProperty,"Continue")),30);
            ((InvokePattern)next.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            var limit=DateTime.UtcNow.AddMinutes(8);
            while(DateTime.UtcNow<limit)
            {
                if(Find(app.Id,Id("TweakResult"))?.Current.Name.Contains(" changed.",StringComparison.Ordinal)==true)
                {
                    app.CloseMainWindow();
                    return app.WaitForExit(15000) && picked;
                }
                Press(app,"6");
                Thread.Sleep(500);
            }
            return false;
        }
        finally { if(!app.HasExited) app.Kill(); }
    }

    // What Explorer itself says about the taskbar, next to the saved bytes. For the private log.
    [StructLayout(LayoutKind.Sequential)] struct AppBar { public uint Size; public nint Window; public uint Callback,Edge; public int Left,Top,Right,Bottom; public nint State; }
    [DllImport("shell32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern nuint SHAppBarMessage(uint message,ref AppBar data);
    static string Taskbar()
    {
        var bar=new AppBar { Size=(uint)Marshal.SizeOf<AppBar>() };
        using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StuckRects3");
        return $"explorer {SHAppBarMessage(4,ref bar)} saved {(key?.GetValue("Settings") is byte[] data ? Convert.ToHexString(data) : "none")}";
    }
    // Options the full set did not keep, or that change another one. On their own through a restart they show whether the app or another option is the cause.
    // With OneDrive turned off, Windows removes its side panel entry, so HideOneDrive cannot come back in the same run.
    static readonly string[] AloneKeys=["TaskbarHide","OneDriveSync","UnusedServices","NoSmartAppControl"];
    // Does Windows switch the user's own recording value off when only the policy is on?
    const string Recording="GameBarPolicy";
    static string Capture()
    {
        using var key=Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore");
        return $"GameDVR_Enabled {key?.GetValue("GameDVR_Enabled") ?? "none"}";
    }

    internal static bool Healthy()
    {
        foreach(var name in new[]{"RpcSs","EventLog","Winmgmt","Dhcp","mpssvc","BFE","ProfSvc","Schedule","Dnscache"})
        {
            var query=SoftwareProbe.Execute(Path.Combine(Environment.SystemDirectory,"sc.exe"),["query",name],20,true);
            if(query.Exit!=0 || !System.Text.RegularExpressions.Regex.IsMatch(query.Output,@":\s4\s")) return false;
        }
        using var self=Process.GetCurrentProcess();
        return Process.GetProcessesByName("explorer").Any(p=>p.SessionId==self.SessionId && p.Responding);
    }

    internal static string Loose(string text)=>text.Replace("|no key\"","|\"");
    // Everything the set changed is back. An empty key left behind is harmless, but it is counted and explained.
    internal static (int Back,int Empty) Returned(Tweak[] set,string[] before,Action<Tweak,string> left,Action<Tweak,string> hollow)
    {
        int back=0,empty=0;
        for(int i=0;i<set.Length;i++)
        {
            var now=Snapshot(set[i]);
            if(On(set[i]) || !Same(set[i],Loose(before[i]),Loose(now))) { left(set[i],before[i]); continue; }
            back++;
            if(!Same(set[i],before[i],now) || HasPlayer(set[i]) && before[i]!=now) { empty++; hollow(set[i],before[i]); }
        }
        return (back,empty);
    }

    [DllImport("user32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern void keybd_event(byte key,byte scan,uint flags,nuint extra);
    [DllImport("user32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern nint GetForegroundWindow();
    [DllImport("user32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern uint GetWindowThreadProcessId(nint window,out int process);
    internal static void Tap(params byte[] keys)
    {
        foreach(var key in keys) keybd_event(key,0,0,0);
        foreach(var key in keys.Reverse()) keybd_event(key,0,2,0);
    }
    static bool Front(params string[] names)
    {
        if(GetWindowThreadProcessId(GetForegroundWindow(),out int id)==0) return false;
        try { using var process=Process.GetProcessById(id); return names.Contains(process.ProcessName,StringComparer.OrdinalIgnoreCase); }
        catch(ArgumentException) { return false; }
    }
    static bool Surface(string link,Func<bool> shown,Action close)
    {
        for(int attempt=0;attempt<2;attempt++)
            try
            {
                using(Process.Start(new ProcessStartInfo(link) { UseShellExecute=true })) { }
                if(SpinWait.SpinUntil(shown,20000)) { Thread.Sleep(500); close(); return true; }
            }
            catch(Exception ex) when(ex is ElementNotAvailableException or InvalidOperationException or System.ComponentModel.Win32Exception) { Thread.Sleep(2000); }
        return false;
    }
    static AutomationElement[] Windows(string type)=>[..AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ClassNameProperty,type)).Cast<AutomationElement>()];

    // What a person would notice first. 1 File Explorer, 2 Settings, 4 Start, 8 Search.
    static int Shell()
    {
        int works=0;
        var open=Windows("CabinetWClass").Select(w=>w.Current.NativeWindowHandle).ToHashSet();
        AutomationElement? folder=null;
        if(Surface(Environment.SystemDirectory,()=>(folder=Windows("CabinetWClass").FirstOrDefault(w=>!open.Contains(w.Current.NativeWindowHandle)))!=null,
            ()=>((WindowPattern)folder!.GetCurrentPattern(WindowPattern.Pattern)).Close())) works|=1;
        if(Surface("ms-settings:display",()=>Process.GetProcessesByName("SystemSettings") is [var settings,..] &&
            Windows("ApplicationFrameWindow").Any(w=>w.FindFirst(TreeScope.Children,new PropertyCondition(AutomationElement.ProcessIdProperty,settings.Id))!=null),
            ()=>{ foreach(var p in Process.GetProcessesByName("SystemSettings")) using(p) try { p.Kill(); p.WaitForExit(5000); } catch(InvalidOperationException) { } })) works|=2;
        // The Windows key, then Windows+S. Escape closes both again.
        foreach(var (bit,keys,names) in new[]{(4,new byte[]{0x5B},new[]{"StartMenuExperienceHost","SearchHost"}),(8,new byte[]{0x5B,0x53},new[]{"SearchHost","SearchApp"})})
            for(int attempt=0;attempt<3 && (works&bit)==0;attempt++)
            {
                Thread.Sleep(1500);
                Tap(keys);
                if(SpinWait.SpinUntil(()=>Front(names),6000)) works|=bit;
                Tap(0x1B);
                Thread.Sleep(500);
                if(Front(names)) Tap(0x1B);
            }
        return works;
    }

    // Reviewed together and then applied, the way the app does it.
    static void Together(Tweak[] set,bool undo)
    {
        if(set.Length==0) return;
        if(set[0].Admin) { AdminTweaks.Run([..set],undo); return; }
        var plans=set.Select(t=>PersonalSettings.InspectTweak(t)!).ToArray();
        foreach(var plan in plans) if(plan.Undo==undo) PersonalSettings.ApplyTweak(plan);
    }
    static Tweak[] Free(bool admin,int level,bool every=false)
    {
        var free=new List<Tweak>();
        using var self=Process.GetCurrentProcess();
        bool desktop=self.SessionId!=0; // Account policies need the person signed in.
        foreach(var tweak in TweakCatalog.Items.Where(t=>t.Admin==admin && (every || t.Level>0 && t.Level<=level) && (desktop || t.Edits.All(e=>e.Kind!=EditKind.UserPolicy))))
            try { if(Inspect(tweak) is { Undo:false,Already:false }) free.Add(tweak); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { }
        return [..free];
    }

    static string FeatureState(Tweak tweak)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"dism.exe")) { UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true };
        foreach(var argument in new[] { "/English","/Online","/Get-FeatureInfo","/FeatureName:"+tweak.Edits.First(e=>e.Kind==EditKind.Feature).Name }) info.ArgumentList.Add(argument);
        using var process=Process.Start(info)!;
        var text=process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return text.Split('\n').FirstOrDefault(l=>l.StartsWith("State : ",StringComparison.Ordinal))?.Trim() ?? "no state, exit "+process.ExitCode;
    }
    const string PlayerService="WMPNetworkSvc";
    // A new account holds -1 here until Windows picks its own default, 0. Undo wrote -1 back and read it again, then Windows filled in the 0.
    // Windows turns recording off for the account while the policy for everyone is on, and the app says so there. Only accepted when this run used that policy.
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool LiveFlag(uint action,uint number,out int value,uint flags);
    static bool RecordingDecided(Tweak tweak,string before,string now,RegistryKey saved)=>tweak.Key=="GameRecording" && saved.GetValue("ChaosPolicy") is 1 && before.Replace("GameDVR_Enabled|DWord/1","GameDVR_Enabled|DWord/0")==now;
    static bool PrinterDecided(Tweak tweak,string before,string now)=>tweak.Key=="DefaultPrinter" && before.EndsWith("|DWord/-1\"]",StringComparison.Ordinal) && before.Replace("DWord/-1","DWord/0")==now;
    static Tweak Player=>TweakCatalog.Items.Single(t=>t.Key=="OldMedia");
    static bool HasPlayer(Tweak tweak)=>tweak.Edits.Any(e=>e.Kind==EditKind.Service && e.Path==PlayerService);
    // The old Media Player brings its sharing service. Turned back on, Windows can add that service only during the next restart.
    // Missing is accepted only while Windows itself says it waits for one. Without administrator rights Windows does not say,
    // so there AdminSetupEnd asks PlayerBack after the restart. The service coming back between two looks is its original state.
    static bool SharingWaits(Tweak tweak,string before,string now)
    {
        if(!HasPlayer(tweak)) return false;
        static string Without(string text)=>Loose(text).Replace(PlayerService+"|Start|DWord/3",PlayerService+"|Start|");
        if(Without(before)!=Without(now)) return false;
        if(now.Contains(PlayerService+"|Start|DWord/3",StringComparison.Ordinal)) return true;
        return !On(Player) && (!Environment.IsPrivilegedProcess || FeatureState(Player)=="State : Enable Pending");
    }
    internal static string PlayerState()
    {
        using var service=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+PlayerService);
        return FeatureState(Player)+", start "+(service?.GetValue("Start") ?? "none");
    }
    internal const string PlayerBack="State : Enabled, start 3";
    // Turning the old player off removes the service that another option of the same level had set.
    static bool Held(Tweak tweak,TweakPlan plan)
    {
        if(plan.Changed==plan.Rows.Length) return true;
        using var service=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+PlayerService);
        return HasPlayer(tweak) && service==null && On(Player) && plan.Changed==plan.Rows.Length-1;
    }
    static bool Receipt(Tweak tweak)
    {
        using var journal=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\DaDebloater11\AdminUndo");
        return journal?.GetValue(tweak.Key)!=null;
    }
    static bool Servicing()=>Process.GetProcessesByName("dism").Length>0;
    // Idle use before and after each level. Levels build on each other, like pressing the next one on Home. The last round undoes everything.
    static readonly string[] States=["Before","Light","Medium","Heavy","After"];
    static int Level(bool admin,bool clicks,RegistryKey saved,Action<string,int> record,Action<Tweak,string,string?> why)
    {
        int round=saved.GetValue("Round") is int r ? r : 0;
        if(round is <1 or >4) return 913;
        bool undo=round==4;
        if(!admin)
        {
            // A new level needs the settings of the previous one undone first. The app does the same.
            if(PersonalSettings.ReviewPreset(GameProfile.Light,PresetSelection.Defaults(GameProfile.Light)) is { Undo:true } active) PersonalSettings.ApplyGame(active);
            if(!undo)
            {
                var level=new[]{GameProfile.Light,GameProfile.Medium,GameProfile.Heavy}[round-1];
                var plan=PersonalSettings.ReviewPreset(level,PresetSelection.Defaults(level));
                PersonalSettings.ApplyGame(plan);
                record("Level"+States[round]+"Settings",PersonalSettings.ReviewPreset(level,PresetSelection.Defaults(level)) is { Undo:true } now && now.Backup.Profile==level ? plan.Changes.Length : 0);
            }
        }
        var set=undo ? [..TweakCatalog.Items.Where(t=>t.Admin==admin && On(t))] : Free(admin,round);
        // The normal user clicks. If a click is missed, the run goes on without it, but it does not count as passed.
        if(!clicks) Together(set,undo);
        else
        {
            bool page=false;
            try { if(admin) { AdminBulk(set,undo); page=true; } else page=PageBulk(States[round],set,undo); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { saved.SetValue("WhyClicks"+round+(admin ? "Admin" : "User"),$"{States[round]} by clicking: {ex.GetType().Name} {ex.Message}"); }
            if(!page) Together(set,undo);
            record("Level"+States[round]+"Page",page ? 1 : 0);
        }
        record("Level"+States[round]+"Count",set.Length);
        record("Level"+States[round]+"On",set.Count(t=>On(t)!=undo));
        foreach(var tweak in set.Where(t=>On(t)==undo)) why(tweak,(undo ? "Still on after " : "Not on for ")+States[round],saved.GetValue("Chaos"+tweak.Key) as string);
        if(!admin) PersonalSettings.AnnounceSettings();
        return 8040;
    }
    [StructLayout(LayoutKind.Sequential)] struct MemoryState { public uint Length,Load; public ulong Total,Free,PageTotal,PageFree,VirtualTotal,VirtualFree,Extended; }
    [DllImport("kernel32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GlobalMemoryStatusEx(ref MemoryState state);
    [DllImport("kernel32.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    // Kernel time already includes idle time.
    static (long All,long Idle) Times()=>GetSystemTimes(out long idle,out long kernel,out long user) ? (kernel+user,idle) : throw new InvalidDataException("No CPU times");
    // Four minutes to calm down after the sign-in, then fifteen samples of ten seconds. The middle value is kept, with the lowest and highest CPU.
    static int Idle(RegistryKey saved,Action<string,int> record)
    {
        int round=saved.GetValue("Round") is int r ? r : 0;
        if(round is <0 or >4) return 914;
        Thread.Sleep(TimeSpan.FromMinutes(4));
        // Only system totals while the CPU is timed. Reading every program would show up in the result itself.
        var samples=Enumerable.Range(0,15).Select(_=>
        {
            var from=Times();
            Thread.Sleep(10000);
            var to=Times();
            var memory=new MemoryState { Length=(uint)Marshal.SizeOf<MemoryState>() };
            if(to.All<=from.All || !GlobalMemoryStatusEx(ref memory)) throw new InvalidDataException("No reading");
            return (Cpu:100d*(to.All-from.All-(to.Idle-from.Idle))/(to.All-from.All),Used:(long)(memory.Total-memory.Free),Total:(long)memory.Total);
        }).ToArray();
        var programs=ReleaseProbe.Sample();
        static T Middle<T>(IEnumerable<T> values)=>values.Order().ElementAt(7);
        var cpu=samples.Select(s=>s.Cpu).ToArray();
        string state="Idle"+States[round];
        record(state+"Count",programs.Processes);
        record(state+"MiB",(int)(Middle(samples.Select(s=>s.Used))/1048576));
        record(state+"TotalMiB",(int)(samples.Max(s=>s.Total)/1048576));
        record(state+"Cpu",(int)Math.Round(Middle(cpu)*100));
        record(state+"CpuLow",(int)Math.Round(cpu.Min()*100));
        record(state+"CpuHigh",(int)Math.Round(cpu.Max()*100));
        record(state+"Health",Healthy() ? 1 : 0);
        var names=programs.Names;
        string List(IEnumerable<string> lines)=>string.Join(", ",lines.Order(StringComparer.OrdinalIgnoreCase));
        if(round==0) saved.SetValue("IdleNames",names.Select(n=>$"{n.Key}|{n.Value}").ToArray(),RegistryValueKind.MultiString);
        else
        {
            var first=((string[])saved.GetValue("IdleNames")!).Select(l=>l.Split('|')).ToDictionary(l=>l[0],l=>int.Parse(l[1]));
            var changed=first.Keys.Union(names.Keys).Select(n=>(Name:n,By:names.GetValueOrDefault(n)-first.GetValueOrDefault(n))).Where(x=>x.By!=0).ToArray();
            void Note(string what,string text)=>saved.SetValue("WhyIdle"+what+round,(States[round]+" "+what+" · "+text) is { Length:>1500 } full ? full[..1500] : States[round]+" "+what+" · "+text);
            Note("fewer",List(changed.Where(x=>x.By<0).Select(x=>$"{x.Name} {x.By}")));
            Note("more",List(changed.Where(x=>x.By>0).Select(x=>$"{x.Name} +{x.By}")));
        }
        saved.SetValue("Round",round+1,RegistryValueKind.DWord);
        return 8040;
    }
    // Random use, the way nobody plans it. After every step Home must be readable and an active level must offer Undo.
    static string RawStart(StartRule rule)
    {
        var at=StartRules.Describe(rule);
        using var key=Registry.CurrentUser.OpenSubKey(at.Key);
        return key?.GetValue(at.Name)?.ToString() ?? "none";
    }
    static string[] Choices()=>[..Preferences.Options.Select(o=>
        {
            try { return $"{o.Id}={PersonalSettings.Inspect(o.Id).From}"; }
            catch(Exception ex) when(ex is not OutOfMemoryException) { return $"{o.Id}={ex.GetType().Name}"; }
        }),..Enum.GetValues<StartRule>().Select(r=>$"{r}={RawStart(r)}")];
    static GamePlan Home(GameProfile level=GameProfile.Light)=>PersonalSettings.ReviewPreset(level,PresetSelection.Defaults(level));
#pragma warning disable CA5394 // A seeded sequence on purpose, so a failure can be repeated. Not used for security.
    static int Chaos(string step,bool admin,RegistryKey saved,Action<string,int> record,Action<Tweak,string,string?> why)
    {
        string side=admin ? "Admin" : "User";
        int Number(string name)=>saved.GetValue(name+side) is int value ? value : 0;
        // The loop that gets cut off turns the policy for everyone on as well, and then Windows starts with it.
        if(saved.GetValue("ChaosPolicy") is not 1 && PersonalSettings.TweakSaved(TweakCatalog.Items.Single(t=>t.Key==Recording)))
        {
            saved.SetValue("ChaosPolicy",1,RegistryValueKind.DWord);
            why(TweakCatalog.Items.Single(t=>t.Key==Recording),"Was on at the start of a chaos step",null);
        }
        if(step=="Done") { record("ChaosHealth",Healthy() ? 1 : 0); record("ShellEnd",Shell()); return 8040; }
        // The wide run also takes the high-risk options and those outside every preset.
        if(step.StartsWith("Wide",StringComparison.Ordinal)) saved.SetValue("ChaosWide"+side,1,RegistryValueKind.DWord);
        bool wide=Number("ChaosWide")==1;
        if(saved.GetValue("Chaos"+side)==null)
        {
            if(!admin) { record("ShellBase",Shell()); saved.SetValue("ChaosChoices",Choices(),RegistryValueKind.MultiString); saved.SetValue("ChaosSeed",RandomNumberGenerator.GetInt32(1,int.MaxValue),RegistryValueKind.DWord); }
            var free=Free(admin,3,wide).Where(t=>!Optional(t) && !(wide && AloneKeys.Contains(t.Key))).ToArray();
            foreach(var tweak in free) { saved.SetValue("Chaos"+tweak.Key,Snapshot(tweak)); if(Others(tweak) is { Length:>0 } others) saved.SetValue("Others"+tweak.Key,others); }
            saved.SetValue("Chaos"+side,free.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString);
            // The loop that gets cut off uses this list. Two choices that share a value cannot be on together.
            var apart=new List<Tweak>();
            foreach(var tweak in free) if(!apart.Any(tweak.Clashes)) apart.Add(tweak);
            saved.SetValue("Hard"+side,apart.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString);
            saved.Flush();
        }
        var set=((string[])saved.GetValue("Chaos"+side)!).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k)).ToArray();
        if(step.EndsWith("Base",StringComparison.Ordinal)) return 8040; // Only the originals, for a run that changes things in its own way first.
        if(step=="End")
        {
            if(!admin)
            {
                if(Home() is { Undo:true } active) PersonalSettings.ApplyGame(active);
                foreach(var option in Preferences.Options)
                    try { if(PersonalSettings.Inspect(option.Id) is { Undo:true } plan) PersonalSettings.Apply(plan); } catch(Exception ex) when(ex is InvalidDataException or TweakClashException) { }
                foreach(var rule in Enum.GetValues<StartRule>()) if(PersonalSettings.RuleUndo(rule)) PersonalSettings.ToggleStartRule(rule,PersonalSettings.ReviewStart(rule));
                foreach(var tweak in set.Where(On)) Commit(tweak,true);
                var before=(string[])saved.GetValue("ChaosChoices")!;
                var lost=Choices().Except(before).ToArray();
                if(lost.Length>0) saved.SetValue("WhyChaosChoices","Not back: "+string.Join(", ",lost));
                record("ChaosSettings",lost.Length==0 ? 1 : 0);
            }
            foreach(var tweak in set.Where(On)) Commit(tweak,true);
            foreach(var tweak in set) if(RecordingDecided(tweak,(string)saved.GetValue("Chaos"+tweak.Key)!,Snapshot(tweak),saved)) { saved.SetValue("Chaos"+tweak.Key,Snapshot(tweak)); why(tweak,"Turned off by Windows because of the policy for everyone",null); }
            foreach(var tweak in set) if(WentWithApp(tweak,(string)saved.GetValue("Chaos"+tweak.Key)!,Snapshot(tweak),saved)) { why(tweak,"Gone with a removed app",(string)saved.GetValue("Chaos"+tweak.Key)!); saved.SetValue("Chaos"+tweak.Key,Snapshot(tweak)); }
            var (back,empty)=Returned(set,[..set.Select(t=>(string)saved.GetValue("Chaos"+t.Key)!)],(t,b)=>why(t,"Not back after chaos",b),(t,b)=>why(t,"Empty key after chaos",b));
            foreach(var tweak in set)
                if(saved.GetValue("Others"+tweak.Key) is string first && Others(tweak) is var last && first!=last)
                {
                    back--;
                    saved.SetValue("WhyOthers"+tweak.Key,$"{side} {tweak.Key} is not back: before {(first.Length>400 ? first[..400] : first)} || now {(last.Length>400 ? last[..400] : last)}");
                }
            record("ChaosCount",set.Length); record("ChaosBack",Math.Max(0,back)); record("ChaosEmpty",empty);
            return 8040;
        }
        int round=Number("ChaosRound"),steps=Number("ChaosTotal"),refused=Number("ChaosRefused"),failed=0;
        saved.SetValue("ChaosRound"+side,round+1,RegistryValueKind.DWord);
        // The seed is kept, so a failure can be repeated step by step.
        int seed=(int)saved.GetValue("ChaosSeed")!;
        var random=new Random(unchecked(seed+round*2+(admin ? 1 : 0)));
        var trace=new List<string>();
        var risky=wide ? set.Where(t=>t.Risk=="High").ToArray() : [];
        var tried=new HashSet<string>(saved.GetValue("ChaosTried"+side) as string[] ?? []);
        try
        {
            for(int i=0;i<60;i++)
            {
                int pick=admin ? 9 : random.Next(10);
                if(pick<2)
                {
                    var level=(GameProfile[])[GameProfile.Light,GameProfile.Medium,GameProfile.Heavy];
                    var plan=Home(level[random.Next(3)]);
                    trace.Add($"{(plan.Undo ? "undo " : "")}level {plan.Backup.Profile}");
                    if(!plan.CanCommit) continue;
                    PersonalSettings.ApplyGame(plan);
                    if(Home().Undo==plan.Undo) throw new InvalidDataException("Level did not switch");
                }
                else if(pick<4)
                {
                    var id=Preferences.Options.ElementAt(random.Next(Preferences.Options.Count())).Id;
                    trace.Add("setting "+id);
                    // Part of an active level: the app must refuse it. Everything else must work.
                    if(Home() is { Undo:true } active && PresetSelection.Resolve(active.Backup.Profile,active.Backup.Selection).Contains(id))
                    {
                        try { PersonalSettings.Inspect(id); } catch(InvalidOperationException) { continue; }
                        throw new InvalidDataException("A setting of the active level was offered alone");
                    }
                    Change change;
                    try { change=PersonalSettings.Inspect(id); } catch(Exception ex) when(ex is InvalidDataException or TweakClashException) { continue; }
                    PersonalSettings.Apply(change);
                }
                else if(pick==4)
                {
                    var rule=Enum.GetValues<StartRule>()[random.Next(Enum.GetValues<StartRule>().Length)];
                    trace.Add("start "+rule);
                    StartAction action;
                    try { action=PersonalSettings.ReviewStart(rule); } catch(InvalidOperationException ex) when(ex.Message.StartsWith("Already off",StringComparison.Ordinal)) { continue; }
                    PersonalSettings.ToggleStartRule(rule,action);
                }
                else
                {
                    // Every second pick is a high-risk one, so all of them get their turn.
                    var from=risky.Length>0 && random.Next(2)==0 ? risky : set;
                    var tweak=from[random.Next(from.Length)];
                    trace.Add(tweak.Key);
                    TweakPlan plan;
                    try { plan=Inspect(tweak)!; } catch(TweakClashException) { continue; }
                    if(plan.Already) continue;
                    var before=Snapshot(tweak);
                    try { Commit(tweak,plan.Undo); }
                    catch(Exception ex) when(!plan.Undo && ex is IOException or UnauthorizedAccessException)
                    {
                        // Windows guards a few places. A refusal has to leave everything as it was.
                        if(On(tweak) || !Same(tweak,Loose(before),Loose(Snapshot(tweak)))) throw;
                        why(tweak,"Refused in the chaos: "+ex.Message,null);
                        refused++; continue;
                    }
                    if(On(tweak)==plan.Undo) throw new InvalidDataException("Tweak did not switch");
                    if(tweak.Risk=="High") tried.Add(tweak.Key);
                    if(tweak.Key==Recording) saved.SetValue("ChaosPolicy",1,RegistryValueKind.DWord);
                }
                if(Home() is { Undo:true,CanCommit:false }) throw new InvalidDataException("The level cannot be undone");
                steps++;
            }
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            failed=1;
            saved.SetValue("WhyChaos"+side,$"seed {seed} round {round}: {ex.GetType().Name} {ex.Message} after {string.Join(" > ",trace.TakeLast(25))}");
        }
        saved.SetValue("ChaosTotal"+side,steps,RegistryValueKind.DWord); saved.SetValue("ChaosRefused"+side,refused,RegistryValueKind.DWord);
        if(wide)
        {
            saved.SetValue("ChaosTried"+side,tried.ToArray(),RegistryValueKind.MultiString);
            record("ChaosHigh",risky.Length); record("ChaosTried",tried.Count);
        }
        record("ChaosSteps",steps); record("ChaosRefused",refused); record("ChaosRounds",round+1);
        saved.Flush(); // The power cut follows within seconds.
        return failed==0 ? 8040 : 920;
    }

    // Everything that can be on together, high-risk options first, next to the whole of Heavy. Called again after every crash to put back what it cost.
    static int Everything(bool admin,RegistryKey saved,Action<string,int> record,Action<Tweak,string,string?> why)
    {
        string side=admin ? "Admin" : "User";
        int Number(string name)=>saved.GetValue(name+side) is int value ? value : 0;
        if(!admin && Home(GameProfile.Heavy) is { Undo:false,CanCommit:true } level) PersonalSettings.ApplyGame(level);
        if(Number("AllRounds")==0)
        {
            var mixed=((string[])saved.GetValue("Chaos"+side)!).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k)).ToArray();
            RandomNumberGenerator.Shuffle(mixed.AsSpan());
            var apart=new List<Tweak>();
            foreach(var tweak in mixed.OrderByDescending(t=>t.Risk=="High")) if(!apart.Any(tweak.Clashes)) apart.Add(tweak);
            saved.SetValue("Hard"+side,apart.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString); // The loop that gets cut off uses the same list.
        }
        // A setting of Heavy can already hold the value of a tweak. The app refuses that tweak then.
        var set=((string[])saved.GetValue("Hard"+side)!).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k))
            .Where(t=>{ try { return Inspect(t) is { Already:false }; } catch(InvalidOperationException) { return false; } }).ToArray();
        // On, but the app no longer knows the original: the one thing a crash must never leave behind.
        int lost=0;
        if(saved.GetValue("Known"+side) is string[] known)
            foreach(var tweak in known.Except(set.Select(t=>t.Key)).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k)))
                try { if(Inspect(tweak) is { Already:true }) { lost++; why(tweak,"On without Undo after a crash",null); } } catch(InvalidOperationException) { }
        if(Number("AllRounds")==0) saved.SetValue("Known"+side,set.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString);
        // What a crash left half done is undone first, the way a person would.
        var half=set.Where(t=>Inspect(t) is { Undo:true } plan && plan.Changed<plan.Rows.Length).ToArray();
        foreach(var tweak in half) saved.SetValue("WhyHalf"+tweak.Key,$"{side} {tweak.Key} was half done: {string.Join(" ; ",Inspect(tweak)!.Rows.Select(r=>$"{r.Path}|{r.Name} is {r.From}, before it was {r.To}"))}" is { Length:>900 } full ? full[..900] : $"{side} {tweak.Key} was half done: {string.Join(" ; ",Inspect(tweak)!.Rows.Select(r=>$"{r.Path}|{r.Name} is {r.From}, before it was {r.To}"))}");
        Together(half,true);
        var off=set.Where(t=>!On(t)).ToArray();
        var before=off.Select(Snapshot).ToArray();
        if(set.Any(t=>t.Key==Recording)) saved.SetValue("ChaosPolicy",1,RegistryValueKind.DWord);
        saved.Flush();
        Together(off,false);
        int refused=0,wrong=Math.Max(lost,Number("AllWrong"));
        for(int i=0;i<off.Length;i++)
            if(!On(off[i]))
            {
                if(Same(off[i],Loose(before[i]),Loose(Snapshot(off[i])))) { refused++; why(off[i],"Refused with everything on",null); }
                else { wrong++; why(off[i],"Half done with everything on",before[i]); }
            }
        int round=Number("AllRounds")+1;
        saved.SetValue("AllRounds"+side,round,RegistryValueKind.DWord); saved.SetValue("AllWrong"+side,wrong,RegistryValueKind.DWord);
        saved.SetValue("WhyAll"+side,$"{side} round {round}: {set.Count(On)} of {set.Length} on, {off.Length} had to be turned on, {half.Length} were half done");
        record("AllRounds",round); record("AllCount",set.Length); record("AllOn",set.Count(On)); record("AllRefused",refused); record("AllWrong",wrong); record("AllHigh",set.Count(t=>t.Risk=="High" && On(t)));
        saved.Flush();
        return 8040;
    }
    // Six options describe something of OneDrive, Game Bar, the classic Notepad or the SSH tools. After the removals it can be gone, but never changed to something else.
    internal static bool WentWithApp(Tweak tweak,string before,string now,RegistryKey saved)
    {
        if(saved.GetValue("StripDone")==null || before==now || On(tweak)) return false;
        string[] Rows(string text)=>System.Text.Json.JsonSerializer.Deserialize<string[]>(text)!;
        const string icons=@"Control Panel\NotifyIconSettings\";
        return tweak.Key switch
        {
            "HideOneDrive" or "GameBarLinks"=>Rows(now).All(r=>r.EndsWith("|no key",StringComparison.Ordinal)),
            "ClassicNotepad"=>Rows(now).All(r=>Rows(before).Contains(r) || r.EndsWith(@"\notepad.exe|UseFilter|no key",StringComparison.Ordinal)),
            "BusinessServices"=>Rows(now).All(r=>Rows(before).Contains(r) || r=="ssh-agent|Start|no key"),
            // An icon that was there before may be missing now. One that is still there has to be as it was.
            "TrayShowAll" or "TrayHideAll"=>Rows(before).Where(r=>!r.StartsWith(icons,StringComparison.Ordinal)).SequenceEqual(Rows(now).Where(r=>!r.StartsWith(icons,StringComparison.Ordinal))) &&
                Rows(now).Where(r=>r.StartsWith(icons,StringComparison.Ordinal)).All(r=>Rows(before).Contains(r) || !Rows(before).Any(b=>b.Split('|')[0]==r.Split('|')[0])),
            _=>false
        };
    }
    // Every removal without Undo, one after the other, until the power goes. What was cut off is tried again the next time.
    static int Strip(RegistryKey key,RegistryKey saved)
    {
        var done=new HashSet<string>(saved.GetValue("StripDone") as string[] ?? []);
        saved.SetValue("StripDone",done.ToArray(),RegistryValueKind.MultiString);
        var left=OneWay.Items.Where(a=>a.Admin && !done.Contains(a.Key)).ToArray();
        RandomNumberGenerator.Shuffle(left.AsSpan());
        key.SetValue("LoopRounds",1,RegistryValueKind.DWord);
        foreach(var action in left)
        {
            saved.SetValue("WhyStrip",$"Cut off during {action.Key}, {done.Count} finished before"); saved.Flush();
            try { OneWayActions.Run(action); } catch(Exception ex) when(ex is not OutOfMemoryException) { }
            done.Add(action.Key);
            saved.SetValue("StripDone",done.ToArray(),RegistryValueKind.MultiString); saved.Flush();
        }
        saved.SetValue("WhyStrip",$"Cut off after all {done.Count} had finished"); saved.Flush();
        return 912;
    }
    // Selections a person could come up with. Each goes through a restart and is undone in random order.
    static readonly string[] Themes=["a few of everything","one from each group","two whole groups","five high-risk ones","services and tasks","Light and eight extras","forty at once",
        "mostly settings","every preset option","half of everything","every high-risk option","changed my mind"];
    static Tweak[] Choose(int theme,Tweak[] free,Random random)
    {
        var mixed=free.ToArray();
        random.Shuffle(mixed);
        var picked=theme switch
        {
            0=>mixed.Take(6),
            1=>mixed.GroupBy(t=>t.Group).Select(g=>g.First()),
            2=>mixed.GroupBy(t=>t.Group).Take(2).SelectMany(g=>g),
            3=>mixed.Where(t=>t.Risk=="High").Take(5),
            4=>mixed.Where(t=>t.Edits.Any(e=>e.Kind is EditKind.Service or EditKind.Task)),
            5=>mixed.Where(t=>t.Level==1).Concat(mixed.Where(t=>t.Level!=1).Take(8)),
            6=>mixed.Take(40),
            7=>mixed.Take(3),
            8=>mixed.Where(t=>t.Level>0),
            9=>mixed.Take(mixed.Length/2),
            10=>mixed.Where(t=>t.Risk=="High"),
            _=>mixed.Take(20)
        };
        var apart=new List<Tweak>();
        foreach(var tweak in picked) if(!apart.Any(tweak.Clashes)) apart.Add(tweak);
        if(apart.Count==0) apart.AddRange(mixed.Take(1));
        return [..apart];
    }
    static int Mix(string step,bool admin,RegistryKey saved,Action<string,int> record,Action<Tweak,string,string?> why)
    {
        string side=admin ? "Admin" : "User";
        int Number(string name)=>saved.GetValue(name+side) is int value ? value : 0;
        void Add(string name,int by) { int total=Number(name)+by; saved.SetValue(name+side,total,RegistryValueKind.DWord); record(name,total); }
        if(!admin && saved.GetValue("MixSeed")==null)
        {
            saved.SetValue("MixSeed",RandomNumberGenerator.GetInt32(1,int.MaxValue),RegistryValueKind.DWord);
            int shell=Shell();
            saved.SetValue("MixShell",shell,RegistryValueKind.DWord); record("ShellBase",shell);
        }
        // The run that combines everything has two mixes only, so it takes the two largest.
        int round=Number("MixRounds"),theme=(round+(Number("ChaosWide")==1 ? 9 : 0))%Themes.Length,seed=(int)saved.GetValue("MixSeed")!;
        var random=new Random(unchecked(seed+round*4+(admin ? 1 : 0)+(step=="Keep" ? 2 : 0)));
        int Gone(Tweak[] set)
        {
            var (back,_)=Returned(set,[..set.Select(t=>(string)saved.GetValue("MixWas"+t.Key)!)],(t,b)=>why(t,"Not back after "+Themes[theme],b),(_,_)=>{ });
            return back;
        }
        if(step=="Keep")
        {
            if(!admin)
            {
                // The desktop is looked at while the administrator part is still on.
                int basis=(int)saved.GetValue("MixShell")!,now=Shell();
                if((now&basis)!=basis) saved.SetValue("WhyMixShell",$"Desktop {now} instead of {basis} with {Themes[theme]}");
                Add("MixShellLost",(now&basis)==basis ? 0 : 1);
            }
            Add("MixHealthLost",Healthy() ? 0 : 1);
            var set=((string[])saved.GetValue("MixSet"+side)!).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k)).ToArray();
            int kept=0;
            foreach(var tweak in set)
                if(On(tweak) && Inspect(tweak) is { Undo:true } plan && Held(tweak,plan)) kept++;
                else why(tweak,"Not kept through the restart with "+Themes[theme],(string)saved.GetValue("MixWas"+tweak.Key)!);
            Add("MixKept",kept);
            if(!admin)
            {
                int back=0;
                foreach(var line in (string[])saved.GetValue("MixChoices")!)
                {
                    var part=line.Split('|'); var id=Enum.Parse<Preference>(part[0]);
                    var plan=PersonalSettings.Inspect(id);
                    if(plan.Undo) PersonalSettings.Apply(plan);
                    if(plan.Undo && PersonalSettings.Inspect(id).From.ToString()==part[1]) back++; else saved.SetValue("WhyMixChoice"+part[0],$"{part[0]} not back to {part[1]}");
                }
                if(saved.GetValue("MixRule") is int number && number>=0)
                {
                    var rule=(StartRule)number;
                    if(PersonalSettings.RuleUndo(rule)) PersonalSettings.ToggleStartRule(rule,PersonalSettings.ReviewStart(rule));
                    if(RawStart(rule)==(string)saved.GetValue("MixRuleWas")!) back++; else saved.SetValue("WhyMixRule",$"{rule} not back");
                }
                Add("MixSettingsBack",back);
            }
            var order=set.Where(On).ToArray();
            random.Shuffle(order);
            // Sometimes all at once, sometimes one after the other.
            if(round%2==0) Together(order,true); else foreach(var tweak in order) Commit(tweak,true);
            Add("MixBack",Gone(set));
            Add("MixRounds",1);
            saved.Flush();
            return 8040;
        }
        if(!admin)
        {
            var choices=new List<string>();
            var options=Preferences.Options.Select(o=>o.Id).ToArray();
            random.Shuffle(options);
            int wanted=theme==7 ? 10 : 3;
            foreach(var id in options)
            {
                if(choices.Count==wanted) break;
                try
                {
                    var plan=PersonalSettings.Inspect(id);
                    if(plan.Undo) continue;
                    PersonalSettings.Apply(plan);
                    choices.Add(id+"|"+plan.From);
                }
                catch(Exception ex) when(ex is InvalidOperationException or InvalidDataException) { } // Not on this Windows, part of a level, or a tweak has it.
            }
            saved.SetValue("MixChoices",choices.ToArray(),RegistryValueKind.MultiString);
            var rule=Enum.GetValues<StartRule>()[random.Next(Enum.GetValues<StartRule>().Length)];
            bool changed=false;
            if(!PersonalSettings.RuleUndo(rule))
                try
                {
                    var action=PersonalSettings.ReviewStart(rule);
                    saved.SetValue("MixRuleWas",RawStart(rule));
                    PersonalSettings.ToggleStartRule(rule,action); changed=true;
                }
                catch(InvalidOperationException) { }
            saved.SetValue("MixRule",changed ? (int)rule : -1,RegistryValueKind.DWord);
            Add("MixSettings",choices.Count+(changed ? 1 : 0));
        }
        var free=Free(admin,3,true).Where(t=>!Optional(t) && !AloneKeys.Contains(t.Key)).ToArray();
        var chosen=Choose(theme,free,random);
        foreach(var tweak in chosen) saved.SetValue("MixWas"+tweak.Key,Snapshot(tweak));
        saved.Flush();
        Together(chosen,false);
        if(chosen.Any(t=>t.Key==Recording)) saved.SetValue("ChaosPolicy",1,RegistryValueKind.DWord);
        var on=chosen.Where(On).ToArray();
        int refused=0,wrong=0;
        foreach(var tweak in chosen.Except(on))
            // Windows guards a few places. A refusal has to leave everything as it was.
            if(Same(tweak,Loose((string)saved.GetValue("MixWas"+tweak.Key)!),Loose(Snapshot(tweak)))) { refused++; why(tweak,"Refused by Windows",null); }
            else { wrong++; why(tweak,"Half done with "+Themes[theme],(string)saved.GetValue("MixWas"+tweak.Key)!); }
        if(theme==11)
        {
            var half=on.Take(on.Length/2).ToArray();
            Together(half,true);
            wrong+=half.Length-Gone(half);
            on=[..on.Skip(half.Length)]; // Those taken back at once are done. The rest goes through the restart.
            Add("MixTaken",half.Length);
        }
        saved.SetValue("MixSet"+side,on.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString);
        saved.SetValue("WhyMix"+side,$"{side} mix {round+1}, {Themes[theme]}, seed {seed}: {string.Join(' ',chosen.Select(t=>t.Key))}" is { Length:>1500 } full ? full[..1500] : $"{side} mix {round+1}, {Themes[theme]}, seed {seed}: {string.Join(' ',chosen.Select(t=>t.Key))}");
        Add("MixCount",chosen.Length); Add("MixOn",on.Length); Add("MixRefused",refused); Add("MixWrong",wrong);
        saved.Flush();
        return 8040;
    }

    // A normal day at the PC. The first day is the comparison, and nothing that worked then may stop working.
    static bool Runs(string file,string argument,string program,string title)
    {
        static HashSet<int> Ids(string name) { var all=Process.GetProcessesByName(name); var ids=all.Select(p=>p.Id).ToHashSet(); foreach(var p in all) p.Dispose(); return ids; }
        for(int attempt=0;attempt<2;attempt++)
            try
            {
                var type=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Window);
                AutomationElement[] All()=>[..AutomationElement.RootElement.FindAll(TreeScope.Children,type).Cast<AutomationElement>()];
                var before=All().Select(w=>w.Current.NativeWindowHandle).ToHashSet();
                var running=Ids(program);
                AutomationElement? window=null;
                using(Process.Start(new ProcessStartInfo(file) { UseShellExecute=true,Arguments=argument })) { }
                bool shown=SpinWait.SpinUntil(()=>
                {
                    var ids=Ids(program);
                    window=All().FirstOrDefault(w=>!before.Contains(w.Current.NativeWindowHandle) && (ids.Contains(w.Current.ProcessId) || w.Current.Name.Contains(title,StringComparison.OrdinalIgnoreCase)));
                    Thread.Sleep(300);
                    return window!=null;
                },45000);
                if(shown)
                {
                    Thread.Sleep(2000);
                    try { ((WindowPattern)window!.GetCurrentPattern(WindowPattern.Pattern)).Close(); } catch(Exception ex) when(ex is ElementNotAvailableException or InvalidOperationException) { }
                    Thread.Sleep(1500);
                }
                foreach(var p in Process.GetProcessesByName(program)) using(p) if(!running.Contains(p.Id)) try { p.Kill(); } catch(Exception ex) when(ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                if(shown) return true;
            }
            catch(Exception ex) when(ex is ElementNotAvailableException or InvalidOperationException or System.ComponentModel.Win32Exception) { Thread.Sleep(2000); }
        return false;
    }
    static readonly string[] Chores=["File Explorer","Settings","Start","Search","Notepad","Calculator","Paint","Edge","PowerShell","saving a file","this app"];
    static int Day(RegistryKey saved,Action<string,int> record)
    {
        int round=saved.GetValue("Round") is int r ? r : 0,works=Works();
        _=Home(); // Home must be readable every day.
        if(round==0) { saved.SetValue("DayBase",works,RegistryValueKind.DWord); record("DayBase",works); }
        // Edge is gone for good after the removals.
        int start=(int)saved.GetValue("DayBase")! & (saved.GetValue("StripDone")==null ? 2047 : 2047-128),gone=start & (works^2047);
        if(gone!=0)
        {
            // Slow or broken? A crash that Windows noted counts as broken. Without one the same things get a second chance after a minute.
            var log=SoftwareProbe.Execute(Path.Combine(Environment.SystemDirectory,"wevtutil.exe"),["qe","Application","/q:*[System[(EventID=1000 or EventID=1001 or EventID=1002) and TimeCreated[timediff(@SystemTime) <= 900000]]]","/f:text","/c:12","/rd:true"],60,true);
            var crash=System.Text.RegularExpressions.Regex.Match(log.Output,@"(SystemSettings|explorer|StartMenuExperienceHost|SearchHost|ApplicationFrameHost|Notepad|CalculatorApp|mspaint|msedge|DaDebloater11)\.exe",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            Thread.Sleep(60000);
            int again=start & (Works()^2047);
            string Names(int bits)=>bits==0 ? "nothing" : string.Join(", ",Chores.Where((_,i)=>(bits&(1<<i))!=0));
            saved.SetValue("WhyRetry"+round,$"Day {round}, not working at first: {Names(gone)} || a minute later: {Names(again)} || crash noted by Windows: {(log.Exit!=0 ? "log not readable" : crash.Success ? crash.Value : "none")}");
            if(log.Exit==0 && !crash.Success) gone=again;
        }
        int lost=(saved.GetValue("DayLost") is int l ? l : 0)+(gone==0 ? 0 : 1),sick=(saved.GetValue("DaySick") is int s ? s : 0)+(Healthy() ? 0 : 1);
        if(gone!=0) saved.SetValue("WhyDay"+round,$"Day {round}: stopped working: {string.Join(", ",Chores.Where((_,i)=>(gone&(1<<i))!=0))}");
        else if(round==0) saved.SetValue("WhyDay0","First day, not there to begin with: "+(string.Join(", ",Chores.Where((_,i)=>(works&(1<<i))==0)) is { Length:>0 } none ? none : "nothing"));
        saved.SetValue("DayLost",lost,RegistryValueKind.DWord); saved.SetValue("DaySick",sick,RegistryValueKind.DWord);
        record("DayLost",lost); record("DaySick",sick); record("DayRounds",round+1);
        saved.SetValue("Round",round+1,RegistryValueKind.DWord);
        saved.Flush();
        return 8040;
    }
    static int Works()
    {
        int works=Shell();
        if(Runs("notepad.exe","","Notepad","Notepad")) works|=16;
        if(Runs("calc.exe","","CalculatorApp","Calculator")) works|=32;
        if(Runs("mspaint.exe","","mspaint","Paint")) works|=64;
        if(Runs("msedge.exe","about:blank","msedge","Microsoft Edge")) works|=128;
        if(SoftwareProbe.Execute(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),["-NoProfile","-Command","exit 0"],60,true).Exit==0) works|=256;
        var file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"DaDebloater11 lab day.txt");
        try { File.WriteAllText(file,"A normal day"); if(File.ReadAllText(file)=="A normal day") works|=512; File.Delete(file); } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
        if(Shows([])==null) works|=1024;
        return works;
    }
    // Opens the app, visits the pages and closes it. Null means fine, otherwise what went wrong.
    static string? Shows(string[] pages)
    {
        using var app=App();
        string at="start";
        try
        {
            Wait(app,Id("TweakPage"),90);
            foreach(var page in pages)
            {
                at=page;
                ((SelectionItemPattern)Wait(app,Id(page),30).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                Thread.Sleep(700);
                if(app.HasExited) return $"{at}, ended with {app.ExitCode}";
            }
            at="closing";
            app.CloseMainWindow();
            return app.WaitForExit(20000) ? app.ExitCode==0 ? null : $"{at}, ended with {app.ExitCode}" : "did not close";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            bool ended=app.WaitForExit(2000);
            return $"{at}, {ex.GetType().Name}, "+(ended ? $"ended with {app.ExitCode}" : "still running");
        }
        finally { if(!app.HasExited) app.Kill(); }
    }
    // An opening check failed in three of four starts on 23 December 2026 and nobody knows why yet.
    static int Openings(RegistryKey saved,Action<string,int> record)
    {
        int failed=0;
        for(int turn=1;turn<=50;turn++)
        {
            if(Shows(["BackgroundPage","InstallPage","OverviewPage"]) is { } problem) { failed++; saved.SetValue("WhyOpen"+turn,$"Opening {turn}: {problem}"); }
            record("OpenCount",turn); record("OpenFailed",failed);
        }
        return 8040;
    }

#pragma warning restore CA5394
    // Somebody else breaks things on purpose. The app has to refuse or finish cleanly, never lose an original and never crash.
    static int Harm(bool admin,RegistryKey saved,Action<string,int> record)
    {
        const string userJournal=@"Software\DaDebloater11\ShellUndo",levelJournal=@"Software\DaDebloater11\UserUndo",adminJournal=@"SOFTWARE\DaDebloater11\AdminUndo";
        var hive=admin ? Registry.LocalMachine : Registry.CurrentUser;
        string journal=admin ? adminJournal : userJournal,prefix=admin ? "" : "Tweak.";
        var set=Free(admin,3).Where(t=>!Optional(t)).ToArray();
        int done=0,broken=0;
        void Need(bool good,string what) { if(!good) throw new InvalidDataException(what); }
        bool Throws(Action action) { try { action(); return false; } catch(Exception ex) when(ex is not OutOfMemoryException) { return true; } }
        int Undo(Tweak tweak)
        {
            if(!admin) return PersonalSettings.ApplyTweak(PersonalSettings.InspectTweak(tweak)!);
            var result=AdminTweaks.Run([tweak],true).Single();
            return result.Done ? result.Left : throw new IOException(result.Problem);
        }
        void Case(string name,Action action)
        {
            try { action(); record("Harm",++done); }
            catch(Exception ex) when(ex is not OutOfMemoryException)
            {
                record("HarmFail",++broken);
                saved.SetValue("WhyHarm"+(admin ? "Admin" : "User")+broken,$"{name}: {ex.GetType().Name} {ex.Message}");
            }
        }
        // One plain value that is not there yet, so putting it back means removing it.
        Tweak Simple(bool made)=>set.First(t=>t.Edits is [{ Kind:EditKind.User or EditKind.Machine,Target:['d',..] } e] && !e.Path.EndsWith('*') && !Tray(t) && Raw(e,e.Path)==null &&
            Inspect(t)!.Rows[0].Created!=null==made);
        void Damage(string name,Action whileDamaged,string? place=null)
        {
            using var key=hive.OpenSubKey(place ?? journal,true)!;
            var good=(byte[])key.GetValue(name)!;
            key.SetValue(name,new byte[]{1,2,3},RegistryValueKind.Binary);
            try { whileDamaged(); } finally { key.SetValue(name,good,RegistryValueKind.Binary); }
        }
        bool Opens()
        {
            using var app=App();
            try { Wait(app,Id("TweakPage"),60); Thread.Sleep(4000); app.CloseMainWindow(); return app.WaitForExit(15000) && app.ExitCode==0; }
            finally { if(!app.HasExited) app.Kill(); }
        }

        Case("changed by another program",()=>
        {
            var t=Simple(false); var e=t.Edits[0];
            Commit(t,false);
            using(var key=hive.OpenSubKey(e.Path,true)!) key.SetValue(e.Name,77,RegistryValueKind.DWord);
            Need(Undo(t)==1 && !On(t),"Undo did not report the foreign value");
            using(var key=hive.OpenSubKey(e.Path,true)!) { Need(key.GetValue(e.Name) is 77,"The foreign value was replaced"); key.DeleteValue(e.Name); }
        });
        Case("key deleted by another program",()=>
        {
            // Few options have a place that is missing on a fresh Windows, so all of them are asked.
            var t=Free(admin,3,true).First(x=>!Tray(x) && x.Edits.All(e=>e is { Kind:EditKind.User or EditKind.Machine,Target:['d',..] } && !e.Path.EndsWith('*')) && Inspect(x)!.Rows is var rows && rows.All(r=>r.From==null) && rows[0].Created!=null);
            var before=Snapshot(t); var made=Inspect(t)!.Rows[0].Created!;
            Commit(t,false);
            hive.DeleteSubKeyTree(made);
            Undo(t);
            Need(!On(t) && Snapshot(t)==before,"Not back after the key was gone");
        });
        Case("damaged Undo record",()=>
        {
            var t=Simple(false); var other=set.First(x=>x.Key!=t.Key && !x.Clashes(t) && x.Edits.Length==1); var before=Snapshot(t);
            Commit(t,false);
            Damage(prefix+t.Key,()=>
            {
                Need(Throws(()=>Inspect(t)),"A damaged record was accepted");
                Commit(other,false); Commit(other,true);
                Need(!Home().Undo,"Home is confused");
                if(!admin) Need(Opens(),"The app does not open");
            });
            Undo(t);
            Need(Snapshot(t)==before,"Not back after the record was repaired");
        });
        Case("lost Undo record",()=>
        {
            var t=Simple(false);
            Commit(t,false);
            using var key=hive.OpenSubKey(journal,true)!;
            var good=(byte[])key.GetValue(prefix+t.Key)!;
            key.DeleteValue(prefix+t.Key);
            Need(Inspect(t) is { Undo:false,Already:true },"A lost record is not seen as already set");
            key.SetValue(prefix+t.Key,good,RegistryValueKind.Binary);
            Undo(t);
        });
        if(!admin)
        {
            Case("basic switch after an animation tweak",()=>
            {
                // Flipping one animation switch makes Windows save all of them from memory. A tweak from the same minute has to survive that, and so does its Undo.
                var t=TweakCatalog.Items.Single(x=>x.Key=="FxShadows"); var before=Snapshot(t);
                // Windows leaves some of these off by itself, the pointer shadow for one. Such a tweak changes nothing and proves nothing.
                Need(Inspect(t) is { Undo:false,Already:false },"The tweak has nothing to change, so this case proves nothing");
                var steps=new List<string>();
                void Look(string at)
                {
                    using var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
                    steps.Add($"{at}: saved {(key?.GetValue("UserPreferencesMask") is byte[] mask ? Convert.ToHexString(mask) : "none")}, shadow in use {(LiveFlag(0x1024,0,out int shadow,0) ? shadow : -1)}, lists in use {(LiveFlag(0x1004,0,out int lists,0) ? lists : -1)}");
                }
                void Flip() { for(int i=0;i<2;i++) { PersonalSettings.Apply(PersonalSettings.Inspect(Preference.ComboAnimation)); Look("switch "+(i+1)); } }
                Look("start"); Commit(t,false); Look("tweak"); Flip();
                Need(Inspect(t) is { Undo:true } plan && plan.Changed==plan.Rows.Length,"The tweak was taken back by a basic switch. "+string.Join(" · ",steps));
                Undo(t); Flip();
                Need(Snapshot(t)==before,"Undo was taken back by a basic switch. "+string.Join(" · ",steps));
                var pointer=TweakCatalog.Items.Single(x=>x.Key=="MouseAcceleration"); var was=PersonalSettings.Inspect(Preference.PointerAcceleration).From;
                Commit(pointer,false); Undo(pointer);
                Need(PersonalSettings.Inspect(Preference.PointerAcceleration).From==was,"The pointer in use is not back after Undo");
            });
            Case("damaged level record",()=>
            {
                PersonalSettings.ApplyGame(Home());
                Damage("Gaming.v1",()=>{ Need(Throws(()=>Home()),"A damaged level record was accepted"); Need(Opens(),"The app does not open"); },levelJournal);
                Need(Home().Undo,"Level lost"); PersonalSettings.ApplyGame(Home()); Need(!Home().Undo,"Level still on");
            });
            Case("two changes at once",()=>
            {
                var two=new[]{Simple(false),set.First(x=>x.Key!=Simple(false).Key && !x.Clashes(Simple(false)) && x.Edits.Length==1)};
                var before=two.Select(Snapshot).ToArray();
                for(int i=0;i<12;i++)
                    Task.WaitAll([..two.Select(t=>Task.Run(()=>{ try { PersonalSettings.ApplyTweak(PersonalSettings.InspectTweak(t)!); } catch(InvalidOperationException) { } }))]);
                foreach(var t in two) if(On(t)) Undo(t);
                Need(two.Select(Snapshot).SequenceEqual(before),"Not back after two changes at once");
            });
            Case("Explorer ended during a level",()=>
            {
                var before=Choices();
                using var self=Process.GetCurrentProcess();
                foreach(bool undo in new[]{false,true})
                {
                    foreach(var shell in Process.GetProcessesByName("explorer").Where(p=>p.SessionId==self.SessionId)) shell.Kill();
                    var plan=Home(GameProfile.Heavy);
                    Need(plan.Undo==undo,"Unexpected level state");
                    PersonalSettings.ApplyGame(plan);
                    if(!SpinWait.SpinUntil(()=>Process.GetProcessesByName("explorer").Any(p=>p.SessionId==self.SessionId),15000)) using(Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"))) { }
                    Thread.Sleep(8000);
                }
                Need(Choices().SequenceEqual(before),"Settings not back");
            });
        }
        else
        {
            var advertising=TweakCatalog.Items.Single(t=>t.Key=="AdvertisingPolicy"); var policy=advertising.Edits[0];
            Case("own and company policies",()=>
            {
                // Medium is the first level with the advertising ID. Light never asks about it and would prove nothing.
                Home(GameProfile.Medium);
                Commit(advertising,false);
                Home(GameProfile.Medium); // The fault of 23 December 2026: this used to be refused.
                Damage(advertising.Key,()=>Need(Throws(()=>Home(GameProfile.Medium)),"A policy without a valid record was taken for our own"));
                Undo(advertising);
                bool there; using(var key=Registry.LocalMachine.OpenSubKey(policy.Path)) there=key!=null;
                using(var key=Registry.LocalMachine.CreateSubKey(policy.Path)) key.SetValue(policy.Name,1,RegistryValueKind.DWord);
                Need(Throws(()=>Home(GameProfile.Medium)),"A company policy was ignored");
                using(var key=Registry.LocalMachine.OpenSubKey(policy.Path,true)!) key.DeleteValue(policy.Name);
                if(!there) Registry.LocalMachine.DeleteSubKey(policy.Path);
                Home(GameProfile.Medium);
            });
            Case("access denied",()=>
            {
                // The policy key is made here, so its rights are ours to change.
                var t=advertising; if(On(t)) Undo(t); // The case before may have stopped halfway.
                var before=Snapshot(t);
                using(Registry.LocalMachine.CreateSubKey(policy.Path)) { }
                using var key=Registry.LocalMachine.OpenSubKey(policy.Path,RegistryKeyPermissionCheck.ReadWriteSubTree,System.Security.AccessControl.RegistryRights.FullControl)!;
                var rule=new System.Security.AccessControl.RegistryAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User!,System.Security.AccessControl.RegistryRights.SetValue,System.Security.AccessControl.AccessControlType.Deny);
                var acl=key.GetAccessControl(); acl.AddAccessRule(rule); key.SetAccessControl(acl);
                try { Need(Throws(()=>Commit(t,false)) && !Receipt(t) && Same(t,Loose(before),Loose(Snapshot(t))),"A refused change left something behind"); }
                finally { acl.RemoveAccessRule(rule); key.SetAccessControl(acl); }
                Commit(t,false); Undo(t);
                Need(Same(t,Loose(before),Loose(Snapshot(t))),"Not back after access returned");
            });
            Case("full disk",()=>
            {
                var some=set.Where(t=>t.Edits.All(e=>e.Kind==EditKind.Machine)).Take(12).ToArray(); var before=some.Select(Snapshot).ToArray();
                var file=Path.Combine(AppContext.BaseDirectory,"full.bin");
                var drive=new DriveInfo(Path.GetPathRoot(file)!);
                using(var fill=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose))
                {
                    fill.SetLength(drive.AvailableFreeSpace-65536);
                    record("DiskLeftKiB",(int)(drive.AvailableFreeSpace/1024));
                    foreach(bool undo in new[]{false,true})
                        foreach(var t in some.Where(t=>On(t)==undo)) try { Commit(t,undo); } catch(IOException) { }
                }
                foreach(var t in some.Where(On)) Undo(t);
                Need(some.Select((t,i)=>Same(t,Loose(before[i]),Loose(Snapshot(t)))).All(x=>x),"Not back after a full disk");
            });
            // These two stay broken in the guest. Windows still has to start afterwards.
            Case("service deleted",()=>
            {
                foreach(var t in set.Where(t=>t.Edits is [{ Kind:EditKind.Service }]))
                {
                    Commit(t,false);
                    if(SoftwareProbe.Execute(Path.Combine(Environment.SystemDirectory,"sc.exe"),["delete",t.Edits[0].Path],20,true).Exit!=0) { Undo(t); continue; }
                    SpinWait.SpinUntil(()=>Raw(t.Edits[0],t.Edits[0].Path)==null,10000);
                    Undo(t);
                    Need(!Receipt(t),"Undo stays open for a service that is gone");
                    return;
                }
                throw new InvalidDataException("No service could be deleted");
            });
            Case("scheduled task deleted",()=>
            {
                foreach(var t in set.Where(t=>t.Edits.Any(e=>e.Kind==EditKind.Task)))
                {
                    Commit(t,false);
                    var task=Inspect(t)!.Rows.FirstOrDefault(r=>r.Kind==EditKind.Task);
                    bool gone=task!=null && SoftwareProbe.Execute(Path.Combine(Environment.SystemDirectory,"schtasks.exe"),["/delete","/f","/tn",task.Path],20,true).Exit==0;
                    int left=Undo(t);
                    if(!gone) continue;
                    Need(!Receipt(t) && left>0,"A missing task was not reported");
                    return;
                }
                throw new InvalidDataException("No task could be deleted");
            });
        }
        record("HarmFail",broken);
        return broken==0 ? 8040 : 921;
    }
    static readonly string[] HardModes=["Hold","Keep","Hard","Loop","Recover"];
    const int KillCount=8;
    // Presets kept through a restart and undone in another order, then the change killed and cut off halfway.
    static int Hard(string step,string tag,bool admin,RegistryKey key,RegistryKey saved,Action<string,int> record,Action<Tweak,string,string?> why)
    {
        string side=admin ? "Admin" : "User";
        int Number(Tweak tweak)=>TweakCatalog.Items.IndexOf(tweak);
        int Count(string name)=>key.GetValue(side+name) is int value ? value : 0;
        Tweak[] Kept(string name)=>[..((string[])saved.GetValue(name+side)!).Select(k=>TweakCatalog.Items.Single(t=>t.Key==k))];
        void Keep(string name,Tweak[] set)
        {
            saved.SetValue(name+side,set.Select(t=>t.Key).ToArray(),RegistryValueKind.MultiString);
            foreach(var tweak in set) saved.SetValue(name+tweak.Key,Snapshot(tweak));
            saved.Flush();
        }
        (int Back,int Empty) Compare(string name,Tweak[] set)
        {
            int lost=0;
            var (back,empty)=Returned(set,[..set.Select(t=>(string)saved.GetValue(name+t.Key)!)],(t,b)=>
            {
                record("Left"+Number(t),4); why(t,"Not back after "+name,b);
            },(t,b)=>why(t,"Empty key left after "+name,b));
            // Snapshots hold registry values only, so a lost Windows feature is asked for separately. Only features that were on are in a set.
            foreach(var tweak in set.Where(t=>Optional(t) && !On(t)))
                if(Inspect(tweak) is not { Already:false }) { lost++; record("Left"+Number(tweak),6); why(tweak,"Feature lost after "+name+", "+FeatureState(tweak),null); }
            return (back-lost,empty);
        }
        Tweak[] Mixed(Tweak[] set)
        {
            var copy=set.ToArray();
            RandomNumberGenerator.Shuffle(copy.AsSpan());
            saved.SetValue("WhyOrder"+side,$"{side} order {string.Join(' ',copy.Select(Number))}");
            return copy;
        }
        (int Pending,int Partial) Restore(Tweak[] set)
        {
            int pending=0,partial=0;
            foreach(var tweak in set)
                if(Inspect(tweak) is { Undo:true } plan)
                {
                    pending++;
                    if(plan.Changed<plan.Rows.Length) partial++;
                    Commit(tweak,true);
                }
            return (pending,partial);
        }
        int round=saved.GetValue("Round") is int r ? r : 0;
        string preset=new[]{"Light","Medium","Heavy"}[Math.Min(round,2)];
        if(step=="Hold")
        {
            if(round>2) return 910;
            if(!admin && round==0) record("ShellBase",Shell());
            var set=Free(admin,round+1);
            if(set.Length==0) return 911;
            Keep("Hold",set);
            Together(set,false);
            record("Hold"+preset+"Count",set.Length);
            record("Hold"+preset+"On",set.Count(On));
            foreach(var tweak in set.Where(t=>!On(t))) { record("Missed"+Number(tweak),2); why(tweak,"Not on for "+preset,null); }
            return 8040;
        }
        if(step=="Keep")
        {
            // The standard part looks at the desktop while the administrator part is still on.
            if(!admin) record("Shell"+preset,Shell());
            record("Hold"+preset+"Health",Healthy() ? 1 : 0);
            var set=Kept("Hold");
            int kept=0;
            foreach(var tweak in set)
                if(Inspect(tweak) is { Undo:true } plan && Held(tweak,plan)) kept++;
                else { record("Drift"+Number(tweak),1); why(tweak,"Not kept through the restart for "+preset,(string)saved.GetValue("Hold"+tweak.Key)!); }
            record("Hold"+preset+"Kept",kept);
            Together(Mixed([..set.Where(On)]),true);
            var (back,empty)=Compare("Hold",set);
            record("Hold"+preset+"Back",back);
            record("Hold"+preset+"Empty",empty);
            if(admin) saved.SetValue("Round",round+1,RegistryValueKind.DWord);
            return 8040;
        }
        if(step=="Loop")
        {
            var set=saved.GetValue("LoopFeature") is string only ? [TweakCatalog.Items.Single(t=>t.Key==only)] :
                // During the chaos run another choice for the same value can already be on.
                Kept("Hard").Where(t=>{ try { Inspect(t); return true; } catch(InvalidOperationException) { return false; } }).ToArray();
            var limit=DateTime.UtcNow.AddMinutes(6);
            for(int turn=1;DateTime.UtcNow<limit;turn++)
            {
                key.SetValue("LoopRounds",turn,RegistryValueKind.DWord);
                Together(Mixed(set),false);
                Together(Mixed(set),true);
            }
            return 912;
        }
        if(step=="Hard")
        {
            var set=Free(admin,3);
            if(set.Length==0) return 911;
            Keep("Hard",set);
            int pending=0,partial=0;
            using var user=System.Security.Principal.WindowsIdentity.GetCurrent();
            // The app is ended while Windows itself is still turning a feature off. Undo right after that must bring it back for good.
            if(admin && set.FirstOrDefault(t=>t.Key=="OldMedia") is { } feature)
            {
                int running=0,ended=0;
                saved.SetValue("LoopFeature",feature.Key);
                foreach(int delay in new[] { 100,1000,2500 })
                {
                    using(var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
                        { UseShellExecute=false,WorkingDirectory=AppContext.BaseDirectory,ArgumentList={"AdminLoop",user.User!.Value,tag} })!)
                    try
                    {
                        if(!SpinWait.SpinUntil(()=>child.HasExited || Receipt(feature),120000) || child.HasExited) return 915;
                        Thread.Sleep(delay);
                    }
                    finally { if(!child.HasExited) child.Kill(); child.WaitForExit(); }
                    bool busy=Servicing();
                    if(busy) running++;
                    if(Receipt(feature)) Commit(feature,true);
                    Thread.Sleep(3000);
                    if(Servicing()) return 916; // Undo reported success while Windows was still changing the feature.
                    var state=PlayerState();
                    saved.SetValue("WhyFeature"+delay,$"Ended {delay} ms into {feature.Key}: Windows still busy {busy}, then {state}");
                    if(Receipt(feature) || !state.StartsWith("State : Enable",StringComparison.Ordinal)) { record("Left"+Number(feature),7); return 917; }
                    record("FeatureKills",++ended);
                    record("FeatureRunning",running);
                }
                saved.DeleteValue("LoopFeature");
            }
            for(int kill=1;kill<=KillCount;kill++)
            {
                key.SetValue("LoopRounds",0,RegistryValueKind.DWord);
                using var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
                    { UseShellExecute=false,WorkingDirectory=AppContext.BaseDirectory,ArgumentList={(admin ? "Admin" : "Tweak")+"Loop",user.User!.Value,tag} })!;
                try
                {
                    if(!SpinWait.SpinUntil(()=>child.HasExited || (int)key.GetValue("LoopRounds")!>0,20000) || child.HasExited) return 913;
                    Thread.Sleep(RandomNumberGenerator.GetInt32(admin ? 5000 : 1500));
                    if(child.HasExited) return 913;
                }
                finally { if(!child.HasExited) child.Kill(); child.WaitForExit(); }
                var state=Restore(set);
                pending+=Math.Min(1,state.Pending);
                partial+=Math.Min(1,state.Partial);
                if(Compare("Hard",set).Back!=set.Length) return 914;
                record("Kills",kill);
                record("KillPending",pending);
                record("KillPartial",partial);
            }
            record("Cuts",0);
            return 8040;
        }
        // After a power cut: only the app's own Undo brings the originals back.
        {
            var set=Kept("Hard");
            var state=Restore(set);
            why(set[0],$"After the cut: {state.Pending} on, {state.Partial} half done, {Capture()}"+(admin ? ", player "+PlayerState() : ""),null);
            Compare("Hard",set); // A difference is recorded as Left and fails the run, after the administrator part has reported too.
            record("Cuts",Count("Cuts")+1);
            record("CutPending",Count("CutPending")+Math.Min(1,state.Pending));
            record("CutPartial",Count("CutPartial")+Math.Min(1,state.Partial));
            record("CutHealth",Healthy() ? 1 : 0);
            if(!admin) record("ShellEnd",Shell());
            return 8040;
        }
    }

    internal static int Run(string mode,string tag)
    {
        bool admin=mode.StartsWith("Admin",StringComparison.Ordinal);
        string side=admin ? "Admin" : "User";
        using var key=Registry.CurrentUser.CreateSubKey(@"Software\"+tag+@"\Activity");
        using var saved=Registry.CurrentUser.CreateSubKey(@"Software\"+tag+@"\Tweaks");
        void Record(string name,int value) { key.SetValue(side+name,value,RegistryValueKind.DWord); key.Flush(); }
        var items=TweakCatalog.Items.Where(t=>t.Admin==admin).ToArray();
        int Number(Tweak tweak)=>TweakCatalog.Items.IndexOf(tweak);
        // The reason in words, for the private run log only.
        void Why(Tweak tweak,string reason,string? before=null)
        {
            string now;
            try { now=Snapshot(tweak); } catch(Exception ex) when(ex is not OutOfMemoryException) { now=ex.Message; }
            var text=$"{mode} {tweak.Key}: {reason}"+(before==null || before==now ? "" : $" || before {before} || now {now}");
            saved.SetValue("Why"+mode+Number(tweak),text.Length>1500 ? text[..1500] : text);
        }
        try
        {
            if(!AdminTweaks.Enabled) return 901;
            if(mode.EndsWith("Apply",StringComparison.Ordinal))
            {
                Record("Total",items.Length);
                int passed=0,already=0,applied=0;
                var usable=new List<Tweak>();
                foreach(var tweak in items)
                {
                    var before=Snapshot(tweak);
                    saved.SetValue(tweak.Key,before);
                    try
                    {
                        TweakPlan plan;
                        try { plan=Inspect(tweak)!; }
                        catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Skipped"+Number(tweak),ex.HResult); Why(tweak,ex.Message); continue; }
                        if(plan.Undo) return 902;
                        if(plan.Already) { Record("Already",++already); continue; }
                        Commit(tweak,false);
                        if(plan.Rows.All(r=>Plain(new(r.Kind,r.Path,r.Name,r.To))) && Snapshot(tweak)==before) throw new InvalidDataException("Nothing changed");
                        Commit(tweak,true);
                        if(!Same(tweak,before,Snapshot(tweak)) || !Tray(tweak) && !Inspect(tweak)!.Matches(plan)) throw new InvalidDataException("Different after Undo");
                        usable.Add(tweak);
                        Record("Passed",++passed);
                    }
                    catch(Exception ex) when(ex is not OutOfMemoryException)
                    {
                        // Windows protects some places. A refusal that left everything as it was is not a fault, but it is reported.
                        bool intact=false;
                        try { intact=Snapshot(tweak)==before.Replace("|no key\"","|\"") && Inspect(tweak)!.Undo==false; }
                        catch(Exception again) when(again is not OutOfMemoryException) { }
                        Why(tweak,ex.Message,before);
                        Record((intact ? "Denied" : "Fail")+Number(tweak),ex.HResult);
                    }
                }
                Record("Page",(admin ? AdminStep(items.Single(t=>t.Key=="LongPaths")) : Page(items.Single(t=>t.Key=="ClockSeconds"))) ? 1 : 0);
                // All together, with one choice out of each set that shares a value. The bulk run checks AloneKeys through a restart instead.
                var together=new List<Tweak>();
                foreach(var tweak in usable.Where(t=>!Optional(t) && !AloneKeys.Contains(t.Key))) if(!together.Any(tweak.Clashes)) together.Add(tweak);
                Record("Shared",usable.Count-together.Count);
                foreach(var tweak in together)
                    try { Commit(tweak,false); Record("Applied",++applied); }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Again"+Number(tweak),ex.HResult); Why(tweak,ex.Message); }
                return 8040;
            }
            if(mode=="AdminFeatures")
            {
                // On their own, because Windows finishes them during the restart.
                int on=0;
                saved.SetValue("WhyVirtual","virtualization: "+Virtualization.Report);
                foreach(var tweak in items.Where(Optional))
                    try
                    {
                        if(Inspect(tweak) is not { Undo:false,Already:false }) continue;
                        saved.SetValue(tweak.Key,Snapshot(tweak));
                        Commit(tweak,false);
                        Record("Features",++on);
                    }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Denied"+Number(tweak),ex.HResult); Why(tweak,ex.Message); }
                return on>0 ? 8040 : 906;
            }
            if(mode.EndsWith("Bulk",StringComparison.Ordinal))
            {
                foreach(var (name,set) in Bulks(admin))
                {
                    if(set.Length==0) return 904;
                    var before=set.Select(Snapshot).ToArray();
                    bool page=true;
                    if(admin) AdminBulk(set,false); else page=PageBulk(name,set,false);
                    var on=set.Where(On).ToArray();
                    Record("Bulk"+name+"Count",set.Length);
                    Record("Bulk"+name+"On",on.Length);
                    foreach(var missed in set.Except(on)) { Record("Missed"+Number(missed),1); Why(missed,"Not on after "+name); }
                    Record("Bulk"+name+"Health",Healthy() ? 1 : 0);
                    if(on.Length==0) return 905;
                    if(admin) AdminBulk(on,true); else page&=PageBulk(name,on,true);
                    Record("Bulk"+name+"Page",page ? 1 : 0);
                    var (back,empty)=Returned(set,before,(t,b)=>{ Record("Left"+Number(t),3); Why(t,"Not back after "+name,b); },(t,b)=>Why(t,"Empty key left after "+name,b));
                    Record("Bulk"+name+"Back",back);
                    Record("Bulk"+name+"Empty",empty);
                }
                int alone=0;
                foreach(var tweak in items.Where(t=>AloneKeys.Contains(t.Key) || t.Key==Recording))
                {
                    if(tweak.Key==Recording) saved.SetValue("WhyCapture0","recording before the policy: "+Capture());
                    if(Inspect(tweak) is not { Undo:false,Already:false }) continue;
                    saved.SetValue("Alone"+tweak.Key,Snapshot(tweak));
                    if(tweak.Key=="TaskbarHide") saved.SetValue("WhyTaskbar0","taskbar before: "+Taskbar());
                    Commit(tweak,false);
                    if(tweak.Key=="TaskbarHide") { Thread.Sleep(3000); saved.SetValue("WhyTaskbar1","taskbar with option on: "+Taskbar()); }
                    Record("AloneCount",++alone);
                }
                return 8040;
            }
            if(mode[5..].StartsWith("Chaos",StringComparison.Ordinal)) return Chaos(mode[10..],admin,saved,Record,Why);
            if(mode[5..]=="All") return Everything(admin,saved,Record,Why);
            if(mode=="AdminStrip") return Strip(key,saved);
            if(mode[5..]=="Harm") return Harm(admin,saved,Record);
            if(mode[5..] is "Level" or "Use") return Level(admin,mode[5..]=="Use",saved,Record,Why);
            if(mode[5..].StartsWith("Mix",StringComparison.Ordinal)) return Mix(mode[8..],admin,saved,Record,Why);
            if(mode=="TweakDay") return Day(saved,Record);
            if(mode=="TweakOpen") return Openings(saved,Record);
            if(mode=="TweakIdle") return Idle(saved,Record);
            if(HardModes.Contains(mode[5..])) return Hard(mode[5..],tag,admin,key,saved,Record,Why);
            if(mode.EndsWith("Once",StringComparison.Ordinal))
            {
                int finished=0;
                foreach(var action in OneWay.Items.Where(a=>a.Admin==admin))
                    try { OneWayActions.Run(action); Record("OnceDone",++finished); }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Refused"+OneWay.Items.IndexOf(action),ex.HResult); saved.SetValue("WhyOnce"+action.Key,$"{action.Key}: {ex.Message}"); }
                Record("AfterOnce",Healthy() ? 1 : 0);
                return 8040;
            }
            if(mode.EndsWith("Final",StringComparison.Ordinal))
            {
                int kept=0;
                foreach(var tweak in items.Where(t=>saved.GetValue("Alone"+t.Key)!=null))
                {
                    if(tweak.Key==Recording) saved.SetValue("WhyCapture1","recording after a restart with only the policy: "+Capture());
                    if(tweak.Key=="TaskbarHide") saved.SetValue("WhyTaskbar2","taskbar after restart: "+Taskbar());
                    var before=(string)saved.GetValue("Alone"+tweak.Key)!;
                    if(Inspect(tweak) is { Undo:true } plan && plan.Changed==plan.Rows.Length) Record("AloneKept",++kept); else Why(tweak,"Alone, not kept through the restart",before);
                    if(On(tweak)) Commit(tweak,true);
                    if(!Same(tweak,Loose(before),Loose(Snapshot(tweak)))) { Record("Left"+Number(tweak),5); Why(tweak,"Alone, not back",before); }
                }
                Record("AfterRestart",Healthy() ? 1 : 0);
                return 8040;
            }
            if(mode.EndsWith("Check",StringComparison.Ordinal))
            {
                Record("Health",Healthy() ? 1 : 0);
                int held=0,restored=0;
                foreach(var tweak in items)
                    try
                    {
                        if(!On(tweak)) continue;
                        var plan=Inspect(tweak)!;
                        if(plan.Changed==plan.Rows.Length) Record("Held",++held); else { Record("Drift"+Number(tweak),plan.Rows.Length-plan.Changed); Why(tweak,"Changed by something else",(string)saved.GetValue(tweak.Key)!); }
                        Commit(tweak,true);
                        // Keys shared with options that are still on go away with the last one. The Done stage looks at those.
                        if(!Same(tweak,Loose((string)saved.GetValue(tweak.Key)!),Loose(Snapshot(tweak)))) { Record("Left"+Number(tweak),1); Why(tweak,"Not back",(string)saved.GetValue(tweak.Key)!); } else Record("Restored",++restored);
                    }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Fail"+Number(tweak),ex.HResult); Why(tweak,ex.Message); }
                return 8040;
            }
            bool clean=Healthy();
            int hollow=0;
            foreach(var tweak in items)
            {
                bool same;
                try
                {
                    var before=(string)saved.GetValue(tweak.Key)!;
                    var now=Snapshot(tweak);
                    same=Same(tweak,Loose(before),Loose(now)) && Inspect(tweak)?.Undo!=true;
                    if(same && !Same(tweak,before,now)) { Record("Empty",++hollow); Why(tweak,"Empty key left",before); }
                }
                catch(InvalidOperationException) { same=true; } // Not present in this guest.
                if(!same) { Record("Left"+Number(tweak),2); Why(tweak,"Not clean",(string)saved.GetValue(tweak.Key)!); clean=false; }
            }
            Record("Clean",clean ? 1 : 0);
            return 8040;
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Error",ex.HResult); return 903; }
    }
}
