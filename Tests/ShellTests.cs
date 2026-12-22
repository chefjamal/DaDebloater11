using DaDebloater11;
using DaDebloater11.Maintenance;
using System.IO;
using System.Security;

internal static class ShellTests
{
    sealed class Host : IMachineHost,IDisposable
    {
        internal byte State=2;
        internal bool Allow=true,Fail;
        internal int Writes;
        internal Action? OnWrite;
        public Task Check()=>Task.CompletedTask;
        public bool Confirm(string message)=>Allow;
        public byte Read(MachineOption option)=>State;
        public IDisposable RestorePoint()=>this;
        public void Dispose() { }
        public void Write(MachineOption option,byte state)
        {
            Writes++;
            if (Fail) throw new IOException();
            State=state;
            OnWrite?.Invoke();
        }
    }

    sealed class PowerHost : IPlanHost
    {
        internal Guid Active=Guid.NewGuid();
        internal PlanChange? Record;
        internal bool Refuse,Missing;
        public Guid Current()=>Active;
        public bool Exists(Guid id)=>!Missing;
        public PlanChange? Saved()=>Record;
        public void Save(PlanChange? change)=>Record=change;
        public void Activate(Guid id) { if (!Refuse) Active=id; }
    }

    internal static async Task Run(Action<string,bool> check)
    {
        static bool Invalid(Action action)
        {
            try { action(); return false; }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException) { return true; }
        }
        var power=new PowerHost();
        var plan=new PlanChange(power.Active,Guid.NewGuid());
        PerformancePlans.Commit(power,plan,false);
        check("Verified plan switch",power.Active==plan.Target && power.Record==plan);
        power.Active=Guid.NewGuid();
        check("Protect external plan change",Invalid(()=>PerformancePlans.Commit(power,plan,true)));
        power.Active=plan.Target;
        PerformancePlans.Commit(power,plan,true);
        check("Restore prior plan",power.Active==plan.Original && power.Record==null);
        power.Missing=true;
        check("Missing plan rejected",Invalid(()=>PerformancePlans.Commit(power,plan,false)));
        power.Missing=false;
        power.Refuse=true;
        bool refused=false;
        try { PerformancePlans.Commit(power,plan,false); } catch(IOException) { refused=true; }
        check("Denied change verified",refused && power.Active==plan.Original && power.Record==plan);
        PerformancePlans.Commit(power,plan,true);
        check("Reconcile unchanged plan",power.Record==null);
        for (int mask=0;mask<32;mask++)
            check("Ultimate eligibility "+mask,PerformancePlans.CanCreate((mask&1)>0,(mask&2)>0,(mask&4)>0,(mask&8)>0,(mask&16)>0)==(mask==7));
        check("Preserve Num Lock flags",PersonalSettings.NextFeature(PersonalFeature.NumLock,2147483648)==2147483650 &&
            PersonalSettings.NextFeature(PersonalFeature.NumLock,2147483651)==2147483649);
        check("Search icon conversions",PersonalSettings.NextFeature(PersonalFeature.SearchIcon,3)==1 &&
            PersonalSettings.NextFeature(PersonalFeature.SearchIcon,1)==0);
        foreach (int? original in new int?[]{null,1,2})
        {
            byte[] receipt=[(byte)(original.HasValue ? 1 : 0),..BitConverter.GetBytes(original ?? 0)];
            check("Start apply without backup",StartRules.Review(original,null,out _)==StartAction.Disable);
            check("Interrupted apply or completed Undo clears only receipt",StartRules.Review(original,receipt,out _)==StartAction.ClearBackup);
            check("Start Undo preserves exact original",StartRules.Review(0,receipt,out var saved)==StartAction.Restore && saved==original);
            bool drift=false;
            try { StartRules.Review(3,receipt,out _); } catch(InvalidOperationException) { drift=true; }
            check("Start drift blocked",drift);
        }
        foreach (byte[] invalid in new byte[][]{[],[1],[1,0,0,0,0],[0,1,0,0,0],[2,1,0,0,0]})
        {
            bool invalidReceipt=false;
            try { StartRules.Review(0,invalid,out _); } catch(InvalidDataException) { invalidReceipt=true; }
            check("Start rejects corrupt backup",invalidReceipt);
        }
        var startSettings=Enum.GetValues<StartRule>().Select(StartRules.Describe).ToArray();
        check("Start switches have unique per-user targets",startSettings.Select(s=>s.Key+"\\"+s.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==3 &&
            startSettings.All(s=>!s.Key.Contains("Policies",StringComparison.OrdinalIgnoreCase) && s.Key.StartsWith(@"Software\Microsoft\Windows\CurrentVersion\",StringComparison.Ordinal) &&
                s.Page.StartsWith("ms-settings:",StringComparison.Ordinal) && s.SettingsId.StartsWith("SystemSettings_",StringComparison.Ordinal)));
        check("Startup catalog unique",StartupCatalog.Items.DistinctBy(x=>x.Key,StringComparer.OrdinalIgnoreCase).Count()==StartupCatalog.Items.Length);
        check("Startup names and states for showing",StartupCatalog.Title("MicrosoftEdgeAutoLaunch_ABC")=="Microsoft Edge" && StartupCatalog.Title("My tool.lnk")=="My tool" &&
            StartupCatalog.Title("GalaxyClient")=="GOG Galaxy" && StartupCatalog.Title("OpenHeadset")=="OpenHeadset" &&
            StartupCatalog.Shown(null) && StartupCatalog.Shown([6,0]) && !StartupCatalog.Shown([3,0]) && !StartupCatalog.Shown([7]));
        LoggedChange Startup(string key)=>new(DateTimeOffset.UtcNow,ChangeArea.Startup,key,false);
        bool Kept(string key) { try { return LoggedChange.Decode(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[]{ Startup(key) })).Single().Label()==StartupCatalog.Title(key); } catch(InvalidDataException) { return false; } }
        check("History keeps any startup name within its limit",Kept("Steam") && Kept("My own tool") && !Kept(new string('a',61)) && !Kept("a\nb") &&
            LoggedChange.Decode(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(Enumerable.Repeat(Startup(new string('\u00e9',60)),100))).Length==100);
        check("Startup approval flags", StartupCatalog.Enabled(null) && StartupCatalog.Enabled([2,0,0,0,0,0,0,0,0,0,0,0]) &&
            !StartupCatalog.Enabled(StartupCatalog.Disable(100)) && !StartupCatalog.Enabled([2]));
        foreach (var option in MachineTweaks.Options)
        {
            var host=new Host();
            var store=new MaintenanceTests.Storage();
            Task<bool> Send(bool undo,Guid nonce)=>MachineTweaks.Run(host,store,MachineTweaks.Frame(option.Id,undo,nonce),nonce,"synthetic");
            async Task<bool> Refused(Task<bool> attempt)
            {
                try { await attempt; return false; }
                catch (Exception ex) when (ex is SecurityException or IOException) { return true; }
            }
            host.Allow=false;
            check("Explicit refusal "+option.Id,!await Send(false,Guid.NewGuid()) && host.Writes==0);
            host.Allow=true;
            var id=Guid.NewGuid();
            check("Simulated machine apply "+option.Id,await Send(false,id) && host.State==option.Target);
            check("Replay blocked "+option.Id,await Refused(Send(false,id)));
            host.State=(byte)(1-option.Target);
            check("External change protected "+option.Id,await Refused(Send(true,Guid.NewGuid())));
            host.State=option.Target;
            check("Restore absence "+option.Id,await Send(true,Guid.NewGuid()) && host.State==2);
            host.Fail=true;
            check("Interrupted machine action "+option.Id,await Refused(Send(false,Guid.NewGuid())) &&
                await Send(true,Guid.NewGuid()) && host.State==2);
            host.Fail=false;
            host.State=(byte)(1-option.Target);
            check("Existing DWORD round trip "+option.Id,await Send(false,Guid.NewGuid()) &&
                await Send(true,Guid.NewGuid()) && host.State==1-option.Target);
            host.OnWrite=()=>store.History["Machine.v1."+option.Id][2]^=1;
            check("Receipt changed during write "+option.Id,await Refused(Send(false,Guid.NewGuid())));
            check("Modified receipt rejected "+option.Id,await Refused(Send(false,Guid.NewGuid())));
        }
    }
}
