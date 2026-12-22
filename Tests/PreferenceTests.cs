using DaDebloater11;
using System.IO;

internal static class PreferenceTests
{
    sealed class Fake(Choice value) : IPreferenceStore
    {
        internal Choice Current = value;
        internal SavedChoice? Saved;
        internal int Writes;
        internal bool LoseBackup, IgnoreWrite, FailWrite;
        public Choice Read(Preference id) => Current;
        public SavedChoice? Backup(Preference id) => Saved;
        public void Save(Preference id,SavedChoice? data) { if (!LoseBackup) Saved = data; }
        public void Write(Preference id,Choice data)
        {
            if (Saved == null) throw new Exception("Write before backup");
            Writes++;
            if (!IgnoreWrite) Current = data;
            if (FailWrite) throw new IOException();
        }
    }

    static bool Blocked(Action action)
    {
        try { action(); return false; }
        catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or InvalidDataException)
        { return true; }
    }

    internal static void Run(Action<string,bool> check)
    {
        var requested = PresetSelection.Defaults(GameProfile.Medium);
        var available = PresetSelection.Readable(GameProfile.Medium,requested,
            id => id==Preference.TrackLaunches ? throw new InvalidDataException() : Choice.Default);
        check("Recommended settings are low risk and only turn things off",PresetSelection.Recommended.Distinct().Count()==19 &&
            PresetSelection.Recommended.All(id=>Preferences.Risk(id)=="Low risk" && !Preferences.Personalization(id) && Preferences.Options.Any(o=>o.Id==id)));
        var alone=new Fake(Choice.Default);
        bool noneAlone=PresetSelection.ChangedAlone(alone)==0;
        Preferences.Commit(alone,Preferences.Preview(alone,Preference.Welcome));
        check("Presets know which settings have their own Undo",noneAlone && (PresetSelection.ChangedAlone(alone) & PresetSelection.Bit(Preference.Welcome))!=0);
        check("Exclude only unsupported preview values", available==(requested & ~PresetSelection.Bit(Preference.TrackLaunches)));
        check("Do not skip managed settings", Blocked(()=>PresetSelection.Readable(GameProfile.Medium,requested,
            _=>throw new InvalidOperationException())));
        check("Do not skip read failures", Blocked(()=>PresetSelection.Readable(GameProfile.Medium,requested,
            _=>throw new IOException())));
        BatchChecks(check).GetAwaiter().GetResult();
        check("Exactly one row per preference", Preferences.Options.Select(o=>o.Id).Order().SequenceEqual(Enum.GetValues<Preference>().Where(id => id != Preference.GameMode)));
        check("Unique WinGet identities", SoftwareCatalog.Items.Select(i=>i.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()==SoftwareCatalog.Items.Length);
        GameTests.Run(check);
        foreach(var palette in Palette.All)
        {
            var colors=palette.Colors().ToDictionary(c=>c.Key,c=>c.Color);
            var weak=(from back in new[]{"Canvas","Rail","Panel","Raised"} from text in colors.Keys.Where(k=>k is "Ink" or "Muted" or "Accent" || k.EndsWith("Ink",StringComparison.Ordinal) && k!="AccentInk")
                where Palette.Contrast(colors[text],colors[back])<4.5 select $"{text} on {back} {Palette.Contrast(colors[text],colors[back]):F1}").ToArray();
            check($"Readable colors in {palette.Name}: {string.Join(", ",weak)}",weak.Length==0 && Palette.Contrast(palette.AccentInk,palette.Accent)>=4.5);
        }
        check("Palettes for dark and light",Palette.All.Select(p=>p.Name).Distinct().Count()==Palette.All.Length && Palette.All.Count(p=>p.Light)>=5 && Palette.All.Count(p=>!p.Light)>=5 && !Palette.All[0].Light);
        check("Every setting states its risk",Preferences.Options.All(o=>Preferences.Risk(o.Id) is "Low risk" or "Moderate risk"));
        check("Reminders with a downside stay out of Light and Medium",new[]{Preference.StartAccountNotices,Preference.SettingsAccountNotices,Preference.BackupReminders}
            .All(id=>Preferences.Risk(id)=="Moderate risk" && ((PresetSelection.Defaults(GameProfile.Light)|PresetSelection.Defaults(GameProfile.Medium)) & PresetSelection.Bit(id))==0));
        check("Backup and account settings are never preselected",((PresetSelection.Defaults(GameProfile.Heavy) | PresetSelection.Promotions) &
            (PresetSelection.Bit(Preference.BackupReminders) | PresetSelection.Bit(Preference.SettingsAccountNotices)))==0);
        check("Preset levels only add settings",(PresetSelection.Defaults(GameProfile.Light) & ~PresetSelection.Defaults(GameProfile.Medium))==0 &&
            (PresetSelection.Defaults(GameProfile.Medium) & ~PresetSelection.Defaults(GameProfile.Heavy))==0);
        check("Saved preference numbers are unchanged",(int)Preference.FrequentFolders==40 && (int)Preference.LockScreenFacts==41 && (int)Preference.SpotlightIcon==58);
        foreach (var id in Preferences.Options.Select(x => x.Id))
        {
            foreach (var original in Enum.GetValues<Choice>())
            {
                var fake = new Fake(original);
                if (original == Choice.Default && !Preferences.SupportsDefault(id))
                {
                    check($"Refuse missing {id}",Blocked(() => Preferences.Preview(fake,id)));
                    continue;
                }
                var change = Preferences.Preview(fake,id);
                check($"Preview only {id} {original}", fake.Writes == 0 && fake.Saved == null && !change.Undo);
                Preferences.Commit(fake,change);
                check($"Verified change {id} {original}", fake.Current != original && fake.Saved?.Original == original &&
                    Blocked(() => Preferences.Commit(fake,change)));
                Preferences.Commit(fake,Preferences.Preview(fake,id));
                check($"Exact undo {id} {original}",fake.Current == original && fake.Saved == null && fake.Writes == 2);
            }
            var sample = new Fake(Choice.On) { LoseBackup=true };
            var plan = Preferences.Preview(sample,id);
            check($"Refuse lost backup {id}", Blocked(() => Preferences.Commit(sample,plan)) && sample.Writes == 0);
            sample.LoseBackup=false;
            sample.IgnoreWrite=true;
            check($"Readback failure {id}", Blocked(() => Preferences.Commit(sample,plan)) && sample.Saved != null);
            var clear = Preferences.Preview(sample,id);
            Preferences.Commit(sample,clear);
            check($"Stale intent cleanup {id}",clear.AlreadyRestored && sample.Writes == 1 && sample.Saved == null);
            sample.IgnoreWrite=false;
            sample.FailWrite=true;
            check($"Interrupted write {id}",Blocked(() => Preferences.Commit(sample,plan)) && Preferences.Preview(sample,id).Undo);
            sample.FailWrite=false;
            Preferences.Commit(sample,Preferences.Preview(sample,id));
            check($"Recovered after failure {id}",sample.Current == Choice.On && sample.Saved == null);
            sample.Saved=new(Choice.On,Choice.On);
            check($"Corrupt backup refused {id}",Blocked(() => Preferences.Preview(sample,id)));
        }
        var drift = new Fake(Choice.On) { Saved=new(Choice.Default,Choice.Off) };
        check("Task View drift refusal",Blocked(() => Preferences.Preview(drift,Preference.TaskView)));
        check("Unknown action refused",Blocked(() => Preferences.Preview(drift,(Preference)999)));
        const string official = """{"Name":"winget","Type":"Microsoft.PreIndexed.Package","Arg":"https://cdn.winget.microsoft.com/cache","Data":"Microsoft.Winget.Source_8wekyb3d8bbwe","Identifier":"Microsoft.Winget.Source_8wekyb3d8bbwe"}""";
        check("Microsoft WinGet source",SoftwareCatalog.OfficialSource(official));
        foreach (string invalid in new[]{ "{}", "[]", "x", official.Replace("https:","http:"), official.Replace("cdn.","other."),
            official.Replace("PreIndexed","Rest"), official.Replace("Identifier","missing"), official.Replace("8weky","other"),
            official.Replace("{","{\"Name\":\"winget\",") })
            check("Reject untrusted source",!SoftwareCatalog.OfficialSource(invalid));
        var open=SoftwareCatalog.Find("",SoftwareCatalog.OpenSourceCategory);
        check("Open Source filter",open.Length==622 && open.All(a=>a.OpenSource) && open.Any(a=>a.Id=="VideoLAN.VLC") &&
            open.All(a=>a.Id!="Valve.Steam"));
        check("Excluded commercial installers",SoftwareCatalog.Items.All(a=>a.Id is not ("Adobe.Acrobat.Pro" or "RARLab.WinRAR" or "NordSecurity.NordVPN")));
        check("All categories represented",SoftwareCatalog.Categories.Length==12 &&
            SoftwareCatalog.Categories.Sum(c=>SoftwareCatalog.Find("",c).Length)==800);
        check("Combined category and word search",SoftwareCatalog.Find(" chrome GOOGLE ","Browsers").Single().Id=="Google.Chrome.EXE" &&
            SoftwareCatalog.Find("chrome","Gaming").Length==0 && SoftwareCatalog.Find("","unknown").Length==0);
        check("Steam and portable VLC are easy to find", SoftwareCatalog.Find("",null).Take(2).Select(a=>a.Id)
            .SequenceEqual(["Valve.Steam","VideoLAN.VLC"]) && SoftwareCatalog.Find("Steam",null)[0].Machine);
        check("Machine setup stays opt-in", SoftwareCatalog.Items.Count(a=>a.Machine)==277);
        foreach (var app in SoftwareCatalog.Items)
        {
            string[] expected = ["install","--id",app.Id,"--exact","--source","winget","--scope",app.Machine ? "machine" : "user","--no-upgrade"];
            if (app.Format=="portable") expected=[..expected,"--installer-type","portable"];
            check($"Scope exact {app.Id}",SoftwareCatalog.InstallArguments(app).SequenceEqual(expected));
            var upgrade = SoftwareCatalog.InstallArguments(app,PackageOperation.Update);
            var detect = SoftwareCatalog.InstallArguments(app,PackageOperation.Detect);
            check($"Scoped update {app.Id}",upgrade[0]=="upgrade" && upgrade.Skip(1).SequenceEqual(expected.Skip(1).Where(x=>x!="--no-upgrade")));
            check($"Read-only detection {app.Id}",detect[0]=="list" && detect[^1]=="--disable-interactivity" &&
                detect.Skip(1).Take(7).SequenceEqual(expected.Skip(1).Take(7)) && detect.Length==9);
            check($"Metadata {app.Id}",Uri.CheckHostName(app.DownloadHost)==UriHostNameType.Dns &&
                app.Format is "portable" or "user" or "appx" or "msix" or "machine" && SoftwareCatalog.Find(app.Id,app.Category).Contains(app));
            check($"Reject forged format {app.Id}",Blocked(()=>SoftwareCatalog.InstallArguments(app with { Format="--override" })));
            check($"Reject forged {app.Id}",Blocked(() => SoftwareCatalog.InstallArguments(app with { Id = app.Id + " --force" })));
        }
    }

    static async Task BatchChecks(Action<string,bool> check)
    {
        var all = SoftwareCatalog.Items.ToList();
        var first = all[0];
        check("Reject empty selection",Blocked(()=>new InstallBatch([])));
        check("Reject duplicates",Blocked(()=>new InstallBatch([first,first])));
        check("Reject forged selection",Blocked(()=>new InstallBatch([first,first with { DownloadHost="other.test" }])));
        var batch = new InstallBatch(all);
        all.Clear();
        var progress = new List<Software>();
        int running = 0;
        var results = await batch.RunAsync(async item => {
            if (++running > 1) throw new InvalidOperationException();
            await Task.Yield();
            running--;
            return item == first ? 19 : 0;
        }, (n,item)=>progress.Add(item), CancellationToken.None);
        check("Snapshot preserves reviewed order",progress.SequenceEqual(SoftwareCatalog.Items));
        check("Ordinary failure is reported and queue continues",results.Length==800 && results[0].ExitCode==19 &&
            results[0].State==QueueItemState.Failed && results.Skip(1).All(r=>r.State==QueueItemState.Completed));
        check("Cannot replay confirmation",Blocked(()=>batch.RunAsync(_=>Task.FromResult(0),(_,_)=>{},default).GetAwaiter().GetResult()));
        using var stop = new CancellationTokenSource();
        int calls = 0;
        var stopped = await new InstallBatch(batch.Items).RunAsync(_=>{
            calls++;
            stop.Cancel();
            return Task.FromResult(0);
        },(_,_)=>{},stop.Token);
        check("Stop finishes current only",calls==1 && stopped[0].State==QueueItemState.Completed &&
            stopped.Skip(1).All(r=>r.State==QueueItemState.Skipped));
        var refused = await new InstallBatch(batch.Items).RunAsync(_=>throw new InvalidOperationException(),(_,_)=>{},default);
        check("Guard failure blocks remaining items",refused[0].State==QueueItemState.Blocked &&
            refused.Skip(1).All(r=>r.State==QueueItemState.Skipped));
        var canceled = await new InstallBatch(batch.Items).RunAsync(_=>Task.FromResult(0),(_,_)=>{},stop.Token);
        check("Canceled before start",canceled.All(r=>r.State==QueueItemState.Skipped));
    }
}
