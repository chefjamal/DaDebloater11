using DaDebloater11;
using System.IO;

internal static class GameTests
{
    sealed class Fake : IGameStore
    {
        internal readonly Dictionary<Preference, Choice> Values = [];
        internal GameBackup? Journal;
        internal bool Lose, Conflict, Ignore, PowerLoss;
        internal sealed class PowerCut : OutOfMemoryException; // Bypasses compensation, like a process that is simply gone.
        internal int Writes, FailAt;
        public Choice Read(Preference id) => Values.GetValueOrDefault(id, Preferences.SupportsDefault(id) ? Choice.Default : Choice.On);
        public SavedChoice? Backup(Preference id) => Conflict ? new(Choice.On, Choice.Off) : null;
        public void Save(Preference id, SavedChoice? value) => throw new Exception("Manual record modified");
        public GameBackup? LoadProfile() => Journal;
        public void SaveProfile(GameBackup? backup) { if (!Lose) Journal = backup; }
        public void Write(Preference id, Choice value)
        {
            if (PowerLoss && Writes + 1 == FailAt) throw new PowerCut();
            if (Journal == null) throw new Exception("Missing journal");
            if (!Ignore) Values[id] = value;
            if (++Writes == FailAt) throw new IOException();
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
        foreach (var profile in Enum.GetValues<GameProfile>())
        {
            GamePlan Read(Fake store) => GameProfiles.Preview(store, profile);
            void Toggle(Fake store) => GameProfiles.Commit(store, Read(store));
            var keys = GameProfiles.Keys(profile);
            foreach (var original in Enum.GetValues<Choice>())
            {
                var store = new Fake();
                var first = keys[0];
                store.Values[first] = original;
                var start = Read(store);
                Toggle(store);
                check($"Targets {profile} from {original}", keys.All(k => store.Read(k) ==
                    (k == Preference.GameMode ? Choice.On : Choice.Off)));
                check($"Stale {profile} refused", Blocked(() => GameProfiles.Commit(store, start)));
                check($"Only owned settings {profile}", Read(store).Changes.Length == keys.Length - (original == (first == Preference.GameMode ? Choice.On : Choice.Off) ? 1 : 0));
                Toggle(store);
                check($"Exact restore {profile} to {original}", start.Matches(Read(store)) && store.Journal == null);
            }

            for (int i = 1; i <= keys.Length; i++)
            {
                var store = new Fake { FailAt = i };
                var start = Read(store);
                check($"Compensate {profile} write {i}", Blocked(() => Toggle(store)) && start.Matches(Read(store)));
                Toggle(store);
                store.FailAt = store.Writes + i;
                check($"Interrupted undo {profile} {i}", Blocked(() => Toggle(store)) && Read(store).Undo);
                Toggle(store);
                check($"Retry undo {profile} {i}", start.Matches(Read(store)));

                // Sudden stop before write i, while applying and again while undoing. No cleanup code runs.
                static bool Cut(Action action) { try { action(); return false; } catch (Fake.PowerCut) { return true; } }
                store = new Fake { PowerLoss=true, FailAt=i };
                start = Read(store);
                bool applying = Cut(() => Toggle(store)) && Read(store).Undo;
                store.FailAt = 0;
                Toggle(store);
                check($"Power loss applying {profile} {i}", applying && start.Matches(Read(store)) && store.Journal == null);
                Toggle(store);
                store.FailAt = store.Writes + i;
                bool undoing = Cut(() => Toggle(store)) && Read(store).Undo;
                store.FailAt = 0;
                Toggle(store);
                check($"Power loss undoing {profile} {i}", undoing && start.Matches(Read(store)) && store.Journal == null);
            }

            var f = new Fake { Lose = true };
            check("Lost profile backup", Blocked(() => Toggle(f)) && f.Writes == 0);
            f.Lose = false;
            f.Conflict = true;
            check("Respect manual backup", Blocked(() => Toggle(f)) && f.Writes == 0);
            f.Conflict = false;
            f.Ignore = true;
            check("Readback required", Blocked(() => Toggle(f)) && f.Journal == null);
            f.Ignore = false;
            var plan = Read(f);
            check("Reject forged plan", Blocked(() => GameProfiles.Commit(f, plan with { Changes = [] })));
            f.Journal = new(profile, [Choice.On]);
            check("Truncated record", Blocked(() => Toggle(f)));
            f.Journal = new(profile, plan.Backup.Originals.SetItem(0,(Choice)99));
            check("Invalid original", Blocked(() => Toggle(f)));
            f.Journal = null;
            Toggle(f);
            f.Values[keys[0]] = keys[0] == Preference.GameMode ? Choice.Off : Choice.On;
            check("External change blocks undo", Blocked(() => Toggle(f)) && f.Journal != null);
            f.Values[keys[0]] = keys[0] == Preference.GameMode ? Choice.On : Choice.Off;
            f.Journal = null;
            check("Already configured", !Read(f).CanCommit && Blocked(() => Toggle(f)));
        }

        foreach (var (id,total,plain) in new[] { (GameProfile.Light,11,11),(GameProfile.Medium,24,22),(GameProfile.Heavy,50,28) })
        {
            var mask = PresetSelection.Defaults(id);
            var filtered = PresetSelection.WithoutAppearance(mask);
            check($"Preset expansion {id}",PresetSelection.Resolve(id,mask).Length==total &&
                PresetSelection.Resolve(id,filtered).Length==plain && PresetSelection.Resolve(id,filtered).All(p=>!PresetSelection.Appearance(p)));
            foreach (var choices in new ulong?[] { null,mask,filtered,PresetSelection.Promotions,PresetSelection.Bit(Preference.LightApps),
                PresetSelection.Bit(Preference.HideEndTask) | PresetSelection.Bit(Preference.AutoHideScrollbars),
                Preferences.Options.Aggregate(0UL,(bits,o)=>bits | PresetSelection.Bit(o.Id)) })
            {
                var store = new Fake();
                var start = GameProfiles.Preview(store,id,choices);
                GameProfiles.Commit(store,start);
                store.Journal = PresetSelection.Decode(PresetSelection.Encode(store.Journal!));
                var undo = GameProfiles.Preview(store,GameProfile.Focus);
                check($"Persist exact selection {id} {choices}",undo.Undo && undo.Backup.Selection==choices &&
                    store.Values.Keys.Order().SequenceEqual(PresetSelection.Resolve(id,choices).Order()));
                GameProfiles.Commit(store,undo);
                check($"Custom undo {id} {choices}",store.Journal==null && start.Matches(GameProfiles.Preview(store,id,choices)));
            }
        }
        check("No settings selected",!GameProfiles.Preview(new Fake(),GameProfile.Heavy,0).CanCommit);
        check("No noncatalog bits",Blocked(()=>PresetSelection.Resolve(GameProfile.Heavy,1UL<<63)));
        check("Gaming masks rejected",Blocked(()=>PresetSelection.Resolve(GameProfile.Focus,1)));
        check("Corrupt mask rejected",Blocked(()=>PresetSelection.Decode([255,2,1])));
        check("Setup restore point route",ToolDirectory.RestorePoint is { Settings:null,Panel:WindowsPanel.RestorePoints });
        check("All tool routes fixed",ToolDirectory.Items.All(x=>x.Settings==null ||
            x.Settings.All(c=>char.IsAsciiLetterOrDigit(c) || c=='-')));
        check("Direct Game Mode enables absent preference", Preferences.Preview(new Fake(),Preference.GameMode).To==Choice.On);
        var groups = WorkloadDetection.Detect([new("Chrome",2),new("chrome",4.5),new("OBS64",3),
            new("steam",0),new("discord",double.NaN),new("chrome-copy",10),new("game",70)]);
        check("Group only active exact matches", groups.Length == 2 && groups[0] == new WorkloadGroup("Browsers",2,6.5));
        var trial = new GameTrial();
        var fake = new Fake();
        GamePlan ReadFocus() => GameProfiles.Preview(fake, GameProfile.Focus);
        var before = ReadFocus();
        var sample = new SystemRun([.. Enumerable.Range(1,10).Select(i => new Reading(i,20,2,3,4,5,6,7))], [], "plan","AC",false,0);
        GameProfiles.Commit(fake,before);
        var after = ReadFocus();
        check("Require paired baseline", Blocked(() => trial.Check(after)));
        check("Reject interrupted sample", Blocked(() => trial.Record(before,after,sample)));
        check("Reject short sample", Blocked(() => trial.Record(before,before,sample with { Readings=[] })));
        for (int i=0; i<3; i++)
        {
            trial.Record(before,before,sample);
            trial.Record(after,after,sample with { Readings=[.. sample.Readings.Select(r=>r with { Cpu=15 })] });
        }
        check("Paired median delta and percent", trial.Results[0] is { Delta:-5, RelativePercent:-25, BeforeMad:0 });
        check("Never mix profiles", Blocked(() => trial.Check(GameProfiles.Preview(new Fake(),GameProfile.LowMotion))));
        trial.Record(after,after,sample with { Plan="other" });
        check("Mixed plans block comparison", trial.Results[0].Delta == null);
        trial.Clear();
        check("Reset trial", trial.Profile == null && trial.Latest == null && trial.Before + trial.After == 0);
        check("Zero baseline", new Metric("CPU","%",0,1,1,null,null,"").RelativePercent == null);
    }
}
