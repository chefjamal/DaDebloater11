using DaDebloater11;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows.Automation;
using Microsoft.Win32;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace LabProbe;

// Fixed, offline exercise except for the separately authorized Network30 and Drivers34 tasks.
// Called only after guest marker, location, user, session and token checks.
internal static class ReleaseProbe
{
    internal static ActivitySnapshot Sample()
    {
        var meter=new WindowsScanner.LiveMeter();
        return WindowsScanner.WithContext(WorkloadSampler.Run(()=>Task.Run(meter.Read),Task.Delay,_=>{},default).GetAwaiter().GetResult());
    }

    static GamePlan Plan(GameProfile id)=>PersonalSettings.ReviewPreset(id,PresetSelection.Defaults(id));
    static int Tip()=>Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
        "SubscribedContent-338389Enabled",null) switch {null=>-1,int n=>n,_=>throw new InvalidDataException()};

    // Fixed, reviewed families only. Low-impact inbox apps first so a clean guest always has a target.
    internal static readonly string[] RemovalTargets = [
        "Microsoft.BingNews_8wekyb3d8bbwe", "Microsoft.BingWeather_8wekyb3d8bbwe", "Microsoft.Getstarted_8wekyb3d8bbwe",
        "Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", "Microsoft.WindowsAlarms_8wekyb3d8bbwe",
        "Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe", "Microsoft.ZuneVideo_8wekyb3d8bbwe"];
    const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovedPath=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string ApprovedFolder=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    // The first two are StartupCatalog keys, the others are names the app has never seen. The seeded commands only create an empty marker file.
    const string Blocked="Everything", Control="ZoomIt", Unknown="DaDebloater11 Lab Tool", Filed="DaDebloater11 Lab Off.cmd", FiledControl="DaDebloater11 Lab On.cmd";
    static readonly string[] Off=[Blocked,Unknown,Filed];
    static string StartupFile(string name)=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),name);
    static string Markers(string tag)=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),tag,"Startup");
    static string Marker(string tag,string name)=>Path.Combine(Markers(tag),name+".ran");
    static byte[]? Approval(string name)
    {
        using var key=Registry.CurrentUser.OpenSubKey(name.EndsWith(".cmd",StringComparison.Ordinal) ? ApprovedFolder : ApprovedPath);
        return key?.GetValue(name) switch { null=>null, byte[] b=>b, _=>throw new InvalidDataException() };
    }
    // High performance, Balanced, Power saver: built-in schemes, in fixed order.
    static readonly Guid[] PlanOrder = [new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"),
        new("381b4222-f694-41f0-9685-ff5bb260df2e"), new("a1841308-3541-4fab-bc81-f71556f20b4a")];
    // Reads the switch in the real Windows Settings page, so each value is proven to be that switch.
    static ToggleState SettingsState(StartRule rule)
    {
        var setting=StartRules.Describe(rule);
        void Close(){ foreach(var p in Process.GetProcessesByName("SystemSettings")) using(p){ try{ p.Kill(); p.WaitForExit(5000); } catch(InvalidOperationException){} } }
        Close();
        Thread.Sleep(1500);
        Process.Start(new ProcessStartInfo(setting.Page){UseShellExecute=true})?.Dispose();
        try
        {
            var id=new PropertyCondition(AutomationElement.AutomationIdProperty,setting.SettingsId);
            AutomationElement? found=null;
            if(!SpinWait.SpinUntil(()=>{
                try
                {
                    foreach(AutomationElement window in AutomationElement.RootElement.FindAll(TreeScope.Children,
                        new PropertyCondition(AutomationElement.ClassNameProperty,"ApplicationFrameWindow")))
                        if((found=window.FindFirst(TreeScope.Descendants,id))!=null) return true;
                }
                catch(ElementNotAvailableException){}
                return false;
            },30000)) throw new TimeoutException();
            return ((TogglePattern)found!.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState;
        }
        finally { Close(); }
    }
    static bool AllSettings(ToggleState state)=>Enum.GetValues<StartRule>().All(r=>SettingsState(r)==state);
    static StartupReview Startup(string name)=>PersonalSettings.StartupList().Single(r=>r.Item.Key==name);
    static HashSet<string> Packages()
    {
        var pc=new WindowsScanner().ScanAsync(default).GetAwaiter().GetResult();
        if(pc.Apps==null) throw new InvalidDataException();
        return pc.Apps.Entries.Where(e=>e.Source==Source.Package).Select(e=>e.Family).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // Interrupted presets. Loop30 applies and undoes Heavy until it is killed or the VM loses power.
    static byte[] Originals(GamePlan plan)=>[..plan.Backup.Originals.Select(c=>(byte)c)];
    static bool Untouched(RegistryKey key)
    {
        var plan=Plan(GameProfile.Heavy);
        return !plan.Undo && Originals(plan).SequenceEqual((byte[])key.GetValue("Originals")!) && Tip()==(int)key.GetValue("TipOriginal")!;
    }
    // Reads the state an interruption left behind, then recovers only through the app's own Undo.
    static (bool Pending,bool Partial) Recover()
    {
        var plan=Plan(GameProfile.Heavy);
        if(!plan.Undo) return (false,false);
        bool partial=plan.Changes.Any(c=>c.From==Choice.Off) && plan.Changes.Any(c=>c.From!=Choice.Off);
        PersonalSettings.ApplyGame(plan);
        return (true,partial);
    }

    public static int Run(string mode,string tag)
    {
        using var key=Registry.CurrentUser.CreateSubKey(@"Software\"+tag+@"\Activity");
        void Record(string name,int data)=>key.SetValue(name,data,RegistryValueKind.DWord);
        void Metric(string prefix,ActivitySnapshot sample)
        {
            Record(prefix+"Count",sample.Processes);
            Record(prefix+"CpuTenths",sample.Cpu==null ? -1 : (int)Math.Round(sample.Cpu.Value*10));
            Record(prefix+"MiB",(int)(sample.Used/1048576));
        }
        try
        {
            if(!PersonalSettings.IsPortable || !WindowsScanner.PersonalSession()) return 801;
            if(mode=="Drivers34")
            {
                using var policy=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate");
                if(policy!=null && (policy.ValueCount!=0 || policy.SubKeyCount!=0)) return 871;
                var hardware=WindowsScanner.DriverDevices();
                if(hardware.Devices.IsEmpty || hardware.Partial) return 872;
                Record("DeviceCount",hardware.Devices.Length);
                using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
                var offers=WindowsScanner.DriverOffers(timeout.Token);
                var rows=DriverReview.Build(hardware.Devices,offers,hardware.Board,DateOnly.FromDateTime(DateTime.Today));
                if(rows.Length<hardware.Devices.Length) return 873;
                Record("DriverOffers",offers.Length);
                Record("DriverRows",rows.Length);
                Record("SearchComplete",1);
                return 8034;
            }
            if(mode=="Network30")
            {
                foreach(var dest in new[]{Destination.Local,Destination.Cloudflare,Destination.Google})
                {
                    var test=WindowsScanner.NetworkTest();
                    var report=test.RunAsync(test.Review(dest),true,null,default).GetAwaiter().GetResult();
                    Record(dest.ToString(),report.Received);
                }
                using var client=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false,CheckCertificateRevocationList=true})
                    {Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=ReleaseCheck.Limit};
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DaDebloater11");
                var release=ReleaseCheck.Parse(client.GetByteArrayAsync(ReleaseCheck.Endpoint).GetAwaiter().GetResult());
                Record("LatestMinor",release.Minor);
                return 8030;
            }
            if(mode=="Loop30")
            {
                var limit=DateTime.UtcNow.AddMinutes(4);
                for(int round=1;DateTime.UtcNow<limit;round++)
                {
                    Record("LoopRounds",round);
                    PersonalSettings.ApplyGame(Plan(GameProfile.Heavy));
                    PersonalSettings.ApplyGame(Plan(GameProfile.Heavy));
                }
                return 864;
            }
            if(mode=="Crash30")
            {
                var start=Plan(GameProfile.Heavy);
                if(start.Undo || !start.CanCommit || PersonalSettings.SavedPower!=null) return 860;
                key.SetValue("Originals",Originals(start));
                int pending=0,partial=0;
                for(int kill=1;kill<=20;kill++)
                {
                    Record("LoopRounds",0);
                    using var user=System.Security.Principal.WindowsIdentity.GetCurrent();
                    using var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
                        { UseShellExecute=false,WorkingDirectory=AppContext.BaseDirectory,ArgumentList={"Loop30",user.User!.Value,tag} })!;
                    try
                    {
                        if(!SpinWait.SpinUntil(()=>child.HasExited || (int)key.GetValue("LoopRounds")!>0,20000) || child.HasExited) return 861;
                        Thread.Sleep(System.Security.Cryptography.RandomNumberGenerator.GetInt32(1500));
                        if(child.HasExited) return 861;
                    }
                    finally { if(!child.HasExited) child.Kill(); child.WaitForExit(); }
                    var state=Recover();
                    if(state.Pending) pending++;
                    if(state.Partial) partial++;
                    if(!Untouched(key)) return 862;
                    Record("KillRounds",kill);
                    Record("KillPending",pending);
                    Record("KillPartial",partial);
                }
                Record("KillsClean",1);
                Record("CutCount",0);
                Record("CutPending",0);
                Record("CutPartial",0);
                key.Flush();
                return 8030;
            }
            if(mode=="Recover30")
            {
                int Count(string name)=>(int)key.GetValue(name)!;
                var state=Recover();
                if(!Untouched(key)) return 865;
                Record("CutCount",Count("CutCount")+1);
                if(state.Pending) Record("CutPending",Count("CutPending")+1);
                if(state.Partial) Record("CutPartial",Count("CutPartial")+1);
                if(Enum.GetValues<StartRule>().Any(PersonalSettings.RuleUndo) || PersonalSettings.SavedPower!=null ||
                    !PersonalSettings.RecoveryList().IsEmpty) return 866;
                if(Count("CutCount")==2) Record("CutsClean",1);
                key.Flush();
                return 8030;
            }
            var history=new ActivityHistory(new PersonalSettings.ActivityStore());
            history.Load();
            if(mode=="Before30")
            {
                if(history.Current!=null || !PersonalSettings.RecoveryList().IsEmpty || Plan(GameProfile.Light).Undo) return 802;
                if(PersonalSettings.ReadChanges()!=null) return 867;
                PersonalSettings.SetChangeHistory(true);
                if(PersonalSettings.ReadChanges() is not {Length:0}) return 867;
                Record("TipOriginal",Tip());
                Record("Step",1);
                int passed=0,unavailable=0;
                foreach(var option in Preferences.Options)
                {
                    Change plan;
                    try { plan=PersonalSettings.Inspect(option.Id); }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { Record("Skipped"+(int)option.Id,ex.HResult); unavailable++; continue; }
                    if(plan.Undo) return 803;
                    Record("Checking",(int)option.Id);
                    Record("Action",1);
                    try { PersonalSettings.Apply(plan); }
                    catch(IOException)
                    {
                        var pending=PersonalSettings.Inspect(option.Id);
                        if(!pending.Undo || !pending.AlreadyRestored || pending.From!=plan.From) throw;
                        PersonalSettings.Apply(pending);
                        if(PersonalSettings.Inspect(option.Id)!=plan) throw;
                        Record("NoEffect"+(int)option.Id,1);
                        continue;
                    }
                    Record("Action",2);
                    var reverse=PersonalSettings.Inspect(option.Id);
                    if(!reverse.Undo || reverse.From!=plan.To || reverse.To!=plan.From) return 804;
                    Record("Action",3);
                    PersonalSettings.Apply(reverse);
                    if(PersonalSettings.Inspect(option.Id)!=plan) return 805;
                    Record("SettingsVerified",++passed);
                }
                Record("Unavailable",unavailable);
                Record("Step",2);
                foreach(var id in new[]{GameProfile.Light,GameProfile.Medium,GameProfile.Heavy})
                {
                    Record("Checking",(int)id);
                    var initial=Plan(id);
                    Record("Action",4);
                    if(initial.Undo || !initial.CanCommit) return 806;
                    PersonalSettings.ApplyGame(initial);
                    Record("Action",5);
                    var undo=Plan(id);
                    if(!undo.Undo || Tip()!=0 || undo.Changes.Any(c=>c.From!=Choice.Off)) return 807;
                    Record("Action",6);
                    PersonalSettings.ApplyGame(undo);
                    if(!initial.Matches(Plan(id)) || Tip()!=(int)key.GetValue("TipOriginal")!) return 808;
                    Record(id.ToString(),initial.Changes.Count(c=>c.From!=c.To));
                }
                Record("Step",3);
                var pc=new WindowsScanner().ScanAsync(default).GetAwaiter().GetResult();
                var apps=ProfileApps.Candidates(pc,GameProfile.Heavy,DateOnly.FromDateTime(DateTime.Today));
                Record("Eligible",apps.Length);
                // Up to two low-impact apps from a fixed list. Clean installs keep several of these inbox apps.
                var targets=RemovalTargets.Select(f=>apps.FirstOrDefault(a=>a.Family==f)).OfType<Removal>().Take(2).ToImmutableArray();
                if(targets.IsEmpty) return 816;
                Thread.Sleep(15000);
                var before=Sample();
                history.Record(before,false);
                Metric("Before",before);
                key.SetValue("Baseline",history.Current!.Revision.ToByteArray());
                Record("Step",4);
                var heavy=Plan(GameProfile.Heavy);
                PersonalSettings.ApplyGame(heavy);
                if(Tip()!=0 || !Plan(GameProfile.Heavy).Undo) return 809;
                Record("Applied",1);
                PersonalSettings.ApplyWithApps(GameProfile.Heavy,null,targets,_=>{});
                var recovery=PersonalSettings.RecoveryList();
                var left=Packages();
                if(targets.Any(t=>!recovery.Contains(t) || left.Contains(t.Family))) return 817;
                Record("RemovedCount",targets.Length);
                Record("Removed",1);
                Thread.Sleep(15000);
                var immediate=Sample();
                history.Record(immediate,true);
                Metric("Immediate",immediate);
                key.SetValue("Pair",history.Current!.Revision.ToByteArray());
                Record("Step",5);
                // Startup approval: one seeded entry is disabled, the other stays enabled as a sign-in control.
                if(Directory.Exists(Markers(tag))) return 818;
                using(var run=Registry.CurrentUser.CreateSubKey(RunPath))
                {
                    if(new[]{Blocked,Control,Unknown}.Any(n=>run.GetValue(n)!=null || Approval(n)!=null) || new[]{Filed,FiledControl}.Any(n=>File.Exists(StartupFile(n)) || Approval(n)!=null)) return 818;
                    Directory.CreateDirectory(Markers(tag));
                    foreach(var name in new[]{Control,Blocked,Unknown})
                        run.SetValue(name,$"\"{Path.Combine(Environment.SystemDirectory,"cmd.exe")}\" /d /c type nul > \"{Marker(tag,name)}\"",RegistryValueKind.String);
                    Directory.CreateDirectory(Path.GetDirectoryName(StartupFile(Filed))!);
                    foreach(var name in new[]{Filed,FiledControl}) File.WriteAllText(StartupFile(name),$"@type nul > \"{Marker(tag,name)}\"\r\n");
                }
                Record("StartupSeeded",1);
                foreach(var name in Off)
                {
                    var first=Startup(name);
                    if(first.Undo || !first.Available || first.State!="Enabled at sign-in") return 819;
                    PersonalSettings.ToggleStartup(first);
                    var off=Startup(name);
                    if(!off.Undo || off.State!="Disabled here" || Approval(name) is not [3,..]) return 820;
                    PersonalSettings.ToggleStartup(off);
                    if(Startup(name)!=first || Approval(name)!=null) return 821;
                    PersonalSettings.ToggleStartup(first);
                    if(!Startup(name).Undo) return 822;
                }
                Record("StartupRoundTrip",1);
                foreach(var name in new[]{Control,FiledControl}) if(Startup(name) is not { Undo:false,Available:true } || Approval(name)!=null) return 822;
                Record("StartupDisabled",1);
                Record("Step",6);
                // Power plans apply to every user. Round trip once, then leave the target active across the restart.
                if(PersonalSettings.SavedPower!=null) return 830;
                var plans=WindowsScanner.Plans();
                var original=WindowsScanner.CurrentPlan();
                var planTarget=PlanOrder.FirstOrDefault(id=>id!=original && plans.Any(p=>p.Id==id));
                if(planTarget==Guid.Empty) return 831;
                var change=new PlanChange(original,planTarget);
                PersonalSettings.ChangePlan(change,false);
                if(WindowsScanner.CurrentPlan()!=planTarget || PersonalSettings.SavedPower!=change) return 832;
                PersonalSettings.ChangePlan(change,true);
                if(WindowsScanner.CurrentPlan()!=original || PersonalSettings.SavedPower!=null) return 833;
                Record("PowerRoundTrip",1);
                PersonalSettings.ChangePlan(change,false);
                if(WindowsScanner.CurrentPlan()!=planTarget) return 832;
                Record("PowerSwitched",1);
                bool ultimate=WindowsScanner.CanCreateUltimate();
                Record("UltimateEligible",ultimate ? 1 : 0);
                if(ultimate)
                {
                    PersonalSettings.CreateUltimatePlan();
                    if(PersonalSettings.UltimateCopy is not Guid copy || !WindowsScanner.Plans().Any(p=>p.Id==copy) ||
                        WindowsScanner.CurrentPlan()!=planTarget) return 834;
                    Record("UltimateCreated",1);
                }
                // Start and search switches: the per-user values Settings writes, kept off across restart and sign-out.
                if(!AllSettings(ToggleState.On)) return 835;
                foreach(var rule in Enum.GetValues<StartRule>())
                {
                    if(PersonalSettings.CanReviewRule(rule)) return 835;
                    PersonalSettings.ToggleStartRule(rule,false);
                    if(!PersonalSettings.RuleUndo(rule)) return 836;
                }
                if(!AllSettings(ToggleState.Off)) return 837;
                Record("RulesApplied",Enum.GetValues<StartRule>().Length);
                Record("SettingsMatched",1);
                Record("Step",7);
                return 8030;
            }
            if(mode=="Final30")
            {
                // After a sign-out and sign-in the switches must still be off, then Undo turns them back on.
                if(Enum.GetValues<StartRule>().Any(r=>!PersonalSettings.RuleUndo(r)) || !AllSettings(ToggleState.Off)) return 850;
                Record("RulesSignOut",1);
                foreach(var rule in Enum.GetValues<StartRule>())
                {
                    if(!PersonalSettings.CanReviewRule(rule)) return 851;
                    using var journal=Registry.CurrentUser.OpenSubKey(@"Software\DaDebloater11\ShellUndo",true)!;
                    var name="Start2."+rule;
                    if(journal.GetValue(name) is not byte[] protectedReceipt) return 854;
                    PersonalSettings.ToggleStartRule(rule,true);
                    if(PersonalSettings.RuleUndo(rule)) return 852;
                    // Recreate the interrupted state using only this guest's genuine protected receipt.
                    var setting=StartRules.Describe(rule);
                    object? ReadOriginal()=>Registry.GetValue(@"HKEY_CURRENT_USER\"+setting.Key,setting.Name,null);
                    var original=ReadOriginal();
                    if(journal.GetValue(name)!=null) return 855;
                    journal.SetValue(name,protectedReceipt,RegistryValueKind.Binary);
                    journal.Flush();
                    if(PersonalSettings.ReviewStart(rule)!=StartAction.ClearBackup) return 856;
                    PersonalSettings.ToggleStartRule(rule,StartAction.ClearBackup);
                    if(PersonalSettings.RuleUndo(rule) || !Equals(original,ReadOriginal())) return 857;
                }
                if(!AllSettings(ToggleState.On)) return 852;
                Record("StartCleanup",1);
                Record("RulesRestored",1);
                if(Plan(GameProfile.Heavy).Undo || PersonalSettings.SavedPower!=null) return 853;
                Record("SignOutClean",1);
                return 8030;
            }
            if(mode!="After30") return 810;
            var pair=history.Current;
            if(pair?.After==null || !pair.Revision.ToByteArray().SequenceEqual((byte[])key.GetValue("Pair")!) ||
                pair.Before.Processes!=(int)key.GetValue("BeforeCount")! || pair.After.Processes!=(int)key.GetValue("ImmediateCount")!) return 811;
            var savedChanges=PersonalSettings.ReadChanges();
            if(savedChanges==null || !savedChanges.Any(x=>x.Area==ChangeArea.Package && !x.Undo) ||
                !savedChanges.Any(x=>x.Area==ChangeArea.Startup && !x.Undo) ||
                pair.Before.OptionalApps==null || pair.After.OptionalApps==null ||
                pair.Before.OptionalApps-pair.After.OptionalApps!=(int)key.GetValue("RemovedCount")!) return 868;
            Record("HistoryPersisted",1);
            Record("Persistence",1);
            Thread.Sleep(20000);
            var rebooted=Sample();
            history.Record(rebooted,true);
            Metric("Reboot",rebooted);
            // The control entry proves Explorer processed Run at this sign-in. The disabled one must not have run.
            if(!SpinWait.SpinUntil(()=>File.Exists(Marker(tag,Control)) && File.Exists(Marker(tag,FiledControl)),120000)) return 823;
            Record("StartupControlRan",1);
            Thread.Sleep(10000);
            if(Off.Any(n=>File.Exists(Marker(tag,n)))) return 824;
            Record("StartupBlocked",1);
            foreach(var name in Off)
            {
                var kept=Startup(name);
                if(!kept.Undo || kept.State!="Disabled here") return 825;
                PersonalSettings.ToggleStartup(kept);
                if(Approval(name)!=null || Startup(name).Undo) return 826;
            }
            using(var run=Registry.CurrentUser.CreateSubKey(RunPath)) { foreach(var name in new[]{Blocked,Control,Unknown}) run.DeleteValue(name); }
            foreach(var name in new[]{Filed,FiledControl}) File.Delete(StartupFile(name));
            Directory.Delete(Markers(tag),true);
            Record("StartupRestored",1);
            var removed=PersonalSettings.RecoveryList();
            if(removed.Length!=(int)key.GetValue("RemovedCount")! || removed.Length==0) return 827;
            if(removed.Any(r=>Packages().Contains(r.Family))) return 828;
            Record("StayedRemoved",1);
            var undoPlan=Plan(GameProfile.Heavy);
            if(!undoPlan.Undo || Tip()!=0) return 812;
            Record("Drift",undoPlan.Changes.Count(c=>c.From!=Choice.Off));
            PersonalSettings.ApplyGame(undoPlan);
            var restored=Plan(GameProfile.Heavy);
            if(restored.Undo || !restored.Backup.Originals.SequenceEqual(undoPlan.Backup.Originals) ||
                Tip()!=(int)key.GetValue("TipOriginal")!) return 813;
            Record("SettingsRestored",1);
            foreach(var item in removed)
            {
                try { PersonalSettings.RestoreApp(item); }
                catch(Exception ex) when(ex is not OutOfMemoryException) { Record("RestoreUnavailable",1); Record("ErrorCode",ex.HResult); return 829; }
            }
            var back=Packages();
            if(!PersonalSettings.RecoveryList().IsEmpty || removed.Any(r=>!back.Contains(r.Family))) return 829;
            Record("AppRestored",1);
            // Power plan survives the restart, then Undo restores the original active plan.
            if(PersonalSettings.SavedPower is not PlanChange saved || WindowsScanner.CurrentPlan()!=saved.Target) return 840;
            Record("PowerPersisted",1);
            PersonalSettings.ChangePlan(saved,true);
            if(WindowsScanner.CurrentPlan()!=saved.Original || PersonalSettings.SavedPower!=null) return 841;
            Record("PowerRestored",1);
            if(Enum.GetValues<StartRule>().Any(r=>!PersonalSettings.RuleUndo(r)) || !AllSettings(ToggleState.Off)) return 842;
            Record("RulesPersisted",1);
            if(PersonalSettings.ReadChanges()?.Any(x=>x.Area==ChangeArea.Package && x.Undo)!=true ||
                PersonalSettings.HistoryIncomplete) return 869;
            PersonalSettings.SetChangeHistory(false);
            if(PersonalSettings.ReadChanges()!=null) return 870;
            Record("HistoryCleared",1);
            history.Clear();
            if(new PersonalSettings.ActivityStore().Read()!=null) return 814;
            Record("Cleared",1);
            return 8030;
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            Record("ErrorCode",ex.HResult);
            return 815;
        }
    }
}
