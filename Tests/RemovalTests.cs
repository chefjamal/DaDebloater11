using DaDebloater11;
using System.Collections.Immutable;
using System.Security;
using System.IO;

internal static class RemovalTests
{
    static Entry App(ProfileApp app)
    {
        var name = app.Family.Split('_');
        return new(Source.Package, "Untrusted display name", "Example", $"{name[0]}_1.2.3.4_x64__{name[1]}",
            "1.2.3.4", "Current user", app.Family, true, [], InstallState.Installed);
    }

    sealed class Fake(Snapshot host) : IProfileDeployment
    {
        readonly Snapshot original = host;
        internal Snapshot State = host;
        internal Dictionary<string,string> Records = [];
        internal int Removed, Registered;
        internal bool Lose, Block, Interrupted, Missing, Ignore, Changed;
        public Snapshot Inspect() => State;
        public bool Removable(string identity) => !Block;
        public string? Read(string family) => Records.GetValueOrDefault(family);
        public void Save(string family, string? identity)
        {
            if (Lose) return;
            if (identity == null) Records.Remove(family);
            else Records.Add(family,identity);
            if (Changed) State = State with { Managed=true };
        }
        public void Uninstall(string identity)
        {
            if (!Records.ContainsValue(identity)) throw new Exception("Unjournaled removal");
            Removed++;
            if (!Ignore) State = State with { Apps = State.Apps! with
                { Entries = [.. State.Apps.Entries.Where(x => x.Identity != identity)] } };
            if (Interrupted) throw new IOException();
        }
        public void Register(string identity)
        {
            Registered++;
            if (Missing) throw new IOException();
            var app = original.Apps!.Entries.Single(x => x.Identity == identity);
            State = State with { Apps = State.Apps! with { Entries = State.Apps.Entries.Add(app) } };
        }
    }

    static bool Blocked(Action action)
    {
        try { action(); return false; }
        catch (Exception e) when (e is IOException or SecurityException or InvalidOperationException) { return true; }
    }

    internal static void Run(Action<string,bool> check, Snapshot pc, DateOnly date)
    {
        var catalog = ProfileApps.Catalog;
        check("Exactly the reviewed families", catalog.Select(x=>x.Family).Order(StringComparer.Ordinal)
            .SequenceEqual(Debloat.ReviewedFamilies));
        check("Maintenance wire indexes unchanged",Debloat.MaintenanceFamilies.Length==5 &&
            Debloat.MaintenanceFamilies.SequenceEqual(catalog.Take(5).Select(x=>x.Family).Order(StringComparer.Ordinal)));
        check("Unique fixed Store destinations", catalog.Select(x=>x.StoreUri).Distinct().Count()==catalog.Length &&
            catalog.All(x=>x.Product is { Length:12 } code ? code.All(char.IsAsciiLetterOrDigit) :
                x.Product == null && x.StoreUri.EndsWith("PFN="+x.Family,StringComparison.Ordinal) &&
                x.Family.All(c=>char.IsAsciiLetterOrDigit(c) || c is '.' or '_')));
        var entries = catalog.Select(App).ToImmutableArray();
        var host = pc with { Apps = new(entries,true,[]) };
        var heavy = GameProfile.Heavy;
        var items = ProfileApps.Candidates(host,heavy,date);
        check("Tier boundaries", ProfileApps.Candidates(host,GameProfile.Light,date).Length==34 &&
            ProfileApps.Candidates(host,GameProfile.Medium,date).Length==67 && items.Length==97 &&
            ProfileApps.Candidates(host,GameProfile.Focus,date).IsEmpty);
        check("Fresh Windows optional apps", new[] { "MicrosoftTeams_8wekyb3d8bbwe", "MSTeams_8wekyb3d8bbwe",
            "Microsoft.Getstarted_8wekyb3d8bbwe", "BytedancePte.Ltd.TikTok_6yccndn6064se" }
            .All(f=>items.Any(i=>i.Family==f)));
        check("Product recovery coverage", catalog.Count(x=>x.Product != null)==87);
        var item = items[0];
        void Remove(Fake f) => ProfileApps.Remove(f,heavy,item,date);
        void Restore(Fake f) => ProfileApps.Restore(f,item,date);
        foreach (var target in items)
        {
            var fake = new Fake(host);
            ProfileApps.Remove(fake,heavy,target,date);
            check($"Keep all other apps {target.Family}", fake.Removed==1 && fake.Read(target.Family)==target.Identity &&
                fake.State.Apps!.Entries.SequenceEqual(entries.Where(x=>x.Family!=target.Family)));
            check("Cannot replay removal",Blocked(()=>ProfileApps.Remove(fake,heavy,target,date)) && fake.Removed==1);
            ProfileApps.Restore(fake, target,date);
            check("Exact reinstall verified",fake.Registered==1 && fake.Records.Count==0 && fake.State.Apps!.Entries.Length==catalog.Length);
            check("No restore without record",Blocked(()=>ProfileApps.Restore(fake,target,date)) && fake.Registered==1);
        }
        var all = new Fake(host);
        ProfileApps.Check(all,heavy,items,date);
        foreach (var target in items) ProfileApps.Remove(all,heavy,target,date);
        check("All selected apps independently journaled", all.Records.Count==catalog.Length && all.State.Apps!.Entries.IsEmpty);
        foreach (var target in items.Reverse()) ProfileApps.Restore(all,target,date);
        check("Recovery in reverse order", all.Records.Count==0 && all.State.Apps!.Entries.Reverse().SequenceEqual(entries));
        var batch = new Fake(host);
        check("Wrong tier rejected",Blocked(()=>ProfileApps.Check(batch,GameProfile.Light,items,date)));
        check("Repeated selection rejected",Blocked(()=>ProfileApps.Check(batch,heavy,[item,item],date)));
        check("Empty selection rejected",Blocked(()=>ProfileApps.Check(batch,heavy,[],date)));
        check("Identity swap rejected",Blocked(()=>ProfileApps.Remove(batch,heavy,item with {Identity=items[1].Identity},date)));
        check("Unlisted family rejected",Blocked(()=>ProfileApps.Remove(batch,heavy,item with {Family="Microsoft.WindowsStore_8wekyb3d8bbwe"},date)));
        foreach (var invalid in new[] {
            new Fake(host) { Lose=true },new Fake(host) { Block=true },new Fake(host) { Changed=true },
            new Fake(host with { Managed=null }), new Fake(host with { Build=0 }),
            new Fake(host with { Apps=host.Apps! with { PackagesComplete=false } }),
            new Fake(host with { Apps=host.Apps! with { Entries=entries.Add(entries[0]) } }),
            new Fake(host with { Apps=host.Apps! with { Entries=entries.SetItem(1,entries[1] with { Dependencies=[item.Identity] }) } }) })
            check("Fail closed before removal",Blocked(()=>Remove(invalid)) && invalid.Removed==0);
        var pending = new Fake(host) { Interrupted=true, Missing=true };
        check("Retain interrupted intent",Blocked(()=>Remove(pending)) && pending.Read(item.Family)==item.Identity);
        check("Missing staged package retains recovery",Blocked(()=>Restore(pending)) && pending.Records.Count==1);
        pending.State = host;
        Restore(pending);
        check("Verify external reinstall without repeating it",pending.Registered==1 && pending.Records.Count==0);
        var unchanged = new Fake(host) { Ignore=true };
        check("Require removal postcondition",Blocked(()=>Remove(unchanged)) && unchanged.Records.Count==1);
        Restore(unchanged);
        check("Reconcile unexecuted intent",unchanged.Registered==0 && unchanged.Records.Count==0);
        var drift = new Fake(host);
        Remove(drift);
        drift.Records[item.Family] = items[1].Identity;
        check("Reject receipt substitution",Blocked(()=>Restore(drift)) && drift.Registered==0);
    }
}
