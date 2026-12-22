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

    // Windows writes "hidden" for a tray icon as soon as our value is gone. That is how a new icon starts.
    static bool Tray(Tweak tweak)=>tweak.Edits.Any(e=>e.Path==TweakCatalog.TrayIcons);
    internal static bool Same(Tweak tweak,string before,string now)=>before==now || Tray(tweak) && before.Replace("|DWord/0","|")==now.Replace("|DWord/0","|");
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
        if(!SpinWait.SpinUntil(()=>app.HasExited || (found=Find(app.Id,condition))?.Current.IsEnabled==true,seconds*1000) || found==null) throw new TimeoutException();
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
            bool picked=true;
            if(!undo && name is "Light" or "Medium" or "Heavy")
            {
                var preset=Wait(app,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.NameProperty,name)),20);
                ((InvokePattern)preset.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Thread.Sleep(1500);
                var now=Switches();
                picked=set.All(t=>Toggle(now[t.Key]).Current.ToggleState==ToggleState.On);
            }
            var wanted=undo ? [] : set.Select(t=>t.Key).ToHashSet(StringComparer.Ordinal);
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
            if(!Same(set[i],before[i],now)) { empty++; hollow(set[i],before[i]); }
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
    static Tweak[] Free(bool admin,int level)
    {
        var free=new List<Tweak>();
        using var self=Process.GetCurrentProcess();
        bool desktop=self.SessionId!=0; // Account policies need the person signed in.
        foreach(var tweak in TweakCatalog.Items.Where(t=>t.Admin==admin && t.Level>0 && t.Level<=level && (desktop || t.Edits.All(e=>e.Kind!=EditKind.UserPolicy))))
            try { if(Inspect(tweak) is { Undo:false,Already:false }) free.Add(tweak); }
            catch(Exception ex) when(ex is not OutOfMemoryException) { }
        return [..free];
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
        (int Back,int Empty) Compare(string name,Tweak[] set)=>Returned(set,[..set.Select(t=>(string)saved.GetValue(name+t.Key)!)],
            (t,b)=>{ record("Left"+Number(t),4); why(t,"Not back after "+name,b); },(t,b)=>why(t,"Empty key left after "+name,b));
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
                if(Inspect(tweak) is { Undo:true } plan && plan.Changed==plan.Rows.Length) kept++;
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
            var set=Kept("Hard");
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
            why(set[0],$"After the cut: {state.Pending} on, {state.Partial} half done, {Capture()}",null);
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
