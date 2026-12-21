using DaDebloater11;
using System.Collections.Immutable;
using Microsoft.Win32;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace LabProbe;

// Fixed, offline exercise except for the separately authorized Network30 task.
// Called only after guest marker, location, user, session and token checks.
internal static class ReleaseProbe
{
    static ActivitySnapshot Sample()
    {
        var meter=new WindowsScanner.LiveMeter();
        return WorkloadSampler.Run(()=>Task.Run(meter.Read),Task.Delay,_=>{},default).GetAwaiter().GetResult();
    }

    static GamePlan Plan(GameProfile id)=>PersonalSettings.ReviewPreset(id,PresetSelection.Defaults(id));
    static int Tip()=>Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
        "SubscribedContent-338389Enabled",null) switch {null=>-1,int n=>n,_=>throw new InvalidDataException()};

    // Fixed, reviewed families only. Low-impact inbox apps first so a clean guest always has a target.
    static readonly string[] RemovalTargets = [
        "Microsoft.BingNews_8wekyb3d8bbwe", "Microsoft.BingWeather_8wekyb3d8bbwe", "Microsoft.Getstarted_8wekyb3d8bbwe",
        "Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", "Microsoft.WindowsAlarms_8wekyb3d8bbwe",
        "Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe", "Microsoft.ZuneVideo_8wekyb3d8bbwe"];
    const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovedPath=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    // Both names are StartupCatalog keys. The seeded commands only create an empty marker file.
    const string Blocked="Everything", Control="ZoomIt";
    static string Markers(string tag)=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),tag,"Startup");
    static string Marker(string tag,string name)=>Path.Combine(Markers(tag),name+".ran");
    static byte[]? Approval(string name)
    {
        using var key=Registry.CurrentUser.OpenSubKey(ApprovedPath);
        return key?.GetValue(name) switch { null=>null, byte[] b=>b, _=>throw new InvalidDataException() };
    }
    static StartupReview Startup(string name)=>PersonalSettings.StartupList().Single(r=>r.Item.Key==name);
    static HashSet<string> Packages()
    {
        var pc=new WindowsScanner().ScanAsync(default).GetAwaiter().GetResult();
        if(pc.Apps==null) throw new InvalidDataException();
        return pc.Apps.Entries.Where(e=>e.Source==Source.Package).Select(e=>e.Family).ToHashSet(StringComparer.OrdinalIgnoreCase);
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
            var history=new ActivityHistory(new PersonalSettings.ActivityStore());
            history.Load();
            if(mode=="Before30")
            {
                if(history.Current!=null || !PersonalSettings.RecoveryList().IsEmpty || Plan(GameProfile.Light).Undo) return 802;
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
                    if(run.GetValue(Blocked)!=null || run.GetValue(Control)!=null || Approval(Blocked)!=null || Approval(Control)!=null) return 818;
                    Directory.CreateDirectory(Markers(tag));
                    foreach(var name in new[]{Control,Blocked})
                        run.SetValue(name,$"\"{Path.Combine(Environment.SystemDirectory,"cmd.exe")}\" /d /c type nul > \"{Marker(tag,name)}\"",RegistryValueKind.String);
                }
                Record("StartupSeeded",1);
                var first=Startup(Blocked);
                if(first.Undo || !first.Available || first.State!="Enabled at sign-in") return 819;
                PersonalSettings.ToggleStartup(first);
                var off=Startup(Blocked);
                if(!off.Undo || off.State!="Disabled here" || Approval(Blocked) is not [3,..]) return 820;
                PersonalSettings.ToggleStartup(off);
                if(Startup(Blocked)!=first || Approval(Blocked)!=null) return 821;
                Record("StartupRoundTrip",1);
                PersonalSettings.ToggleStartup(first);
                var control=Startup(Control);
                if(!Startup(Blocked).Undo || control.Undo || !control.Available || Approval(Control)!=null) return 822;
                Record("StartupDisabled",1);
                Record("Step",6);
                return 8030;
            }
            if(mode!="After30") return 810;
            var pair=history.Current;
            if(pair?.After==null || !pair.Revision.ToByteArray().SequenceEqual((byte[])key.GetValue("Pair")!) ||
                pair.Before.Processes!=(int)key.GetValue("BeforeCount")! || pair.After.Processes!=(int)key.GetValue("ImmediateCount")!) return 811;
            Record("Persistence",1);
            Thread.Sleep(20000);
            var rebooted=Sample();
            history.Record(rebooted,true);
            Metric("Reboot",rebooted);
            // The control entry proves Explorer processed Run at this sign-in. The disabled one must not have run.
            if(!SpinWait.SpinUntil(()=>File.Exists(Marker(tag,Control)),120000)) return 823;
            Record("StartupControlRan",1);
            Thread.Sleep(10000);
            if(File.Exists(Marker(tag,Blocked))) return 824;
            Record("StartupBlocked",1);
            var kept=Startup(Blocked);
            if(!kept.Undo || kept.State!="Disabled here") return 825;
            PersonalSettings.ToggleStartup(kept);
            if(Approval(Blocked)!=null || Startup(Blocked).Undo) return 826;
            using(var run=Registry.CurrentUser.CreateSubKey(RunPath)) { run.DeleteValue(Blocked); run.DeleteValue(Control); }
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
