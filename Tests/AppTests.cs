using System.Security;
using DaDebloater11;

static class AppTests
{
    static Entry Package(string name, string publisher = "8wekyb3d8bbwe") =>
        new(Source.Package, name, "Publisher", $"{name}_1.2.3.4_x64__{publisher}", "1.2.3.4",
            "Current user", $"{name}_{publisher}", true, [], InstallState.Installed);

    internal static void Run(Action<string, bool> check, Snapshot host)
    {
        var date = new DateOnly(2026, 12, 19);
        check("Cleanup states follow the count",Cleanup.Targets.All(t => new CleanupPoint(t,0).Done && !new CleanupPoint(t,null).Done && new CleanupPoint(t,null).Found.Contains("not be checked",StringComparison.Ordinal)
            && !new CleanupPoint(t,CleanupPoint.EnoughSpace).Done) && new CleanupPoint(CleanupTarget.Space,CleanupPoint.EnoughSpace-1).Done && !new CleanupPoint(CleanupTarget.Apps,1).Done
            && new CleanupPoint(CleanupTarget.Startup,1).Found.StartsWith("1 app starts",StringComparison.Ordinal) && Cleanup.Targets.Select(t => new CleanupPoint(t,3).Title).Distinct().Count() == Cleanup.Targets.Length);
        check("Cleanup management gate", Cleanup.Available(host,date) && !Cleanup.Available(null,date)
            && !Cleanup.Available(host with { Managed = true }, date) && !Cleanup.Available(host with { Managed = null },date));
        check("The app list is alphabetical",new AppReview(host).Visible.Select(r => r.Result.App.Name).ToArray() is var names && names.SequenceEqual(names.Order(StringComparer.CurrentCultureIgnoreCase)));
        RemovalTests.Run(check, host, date);
        var news = Package("Microsoft.BingNews");
        var clip = Package("Clipchamp.Clipchamp", "yxz26nhyzhsrt");
        var store = Package("Microsoft.WindowsStore");
        Snapshot With(params Entry[] items) => host with { Apps = new([.. items], true, []) };
        bool Denied(Snapshot system, params string[] ids)
        {
            try { Debloat.Preview(system, ids, date); return false; }
            catch (SecurityException) { return true; }
        }
        Entry Classic(Source source,string name) => new(source,name,"Publisher",$"{source} {name}","1","Current user");
        var joined = new AppReview(With(Classic(Source.Desktop,"Discord"),Classic(Source.Startup,"Discord"),Classic(Source.Startup,"Lonely")));
        check("An app with a startup entry is listed once",joined.Visible.Select(r => (r.Result.App.Name,r.Result.App.Source,r.Starts)).SequenceEqual([("Discord",Source.Desktop,true),("Lonely",Source.Startup,false)]));
        joined.Group = "Startup";
        check("The startup filter still finds it",joined.Visible.Count() == 2 && joined.Summary.Contains("2 startup entries",StringComparison.Ordinal));
        Findable[] things = [new("Taskbar search","Icon","All tweaks · Taskbar"),new("Search","Page","Page"),new("Privacy","Look at search history","Privacy"),new("Edge","Browser","Install apps")];
        check("Search ranks titles first",Finder.Find(things,"search").Shown.Select(x => x.Title).SequenceEqual(["Search","Taskbar search","Privacy"]) && Finder.Find(things,"s").Total == 0 &&
            Finder.Find(things,"search taskbar").Total == 1 && Finder.Find(things,"zzz").Total == 0);
        var many = Enumerable.Range(0,50).Select(i => new Findable($"Edge {i}","","All tweaks · A")).Append(new Findable("Remove Edge","","Install apps")).ToArray();
        check("One place never fills the search",Finder.Find(many,"edge") is { Total:51,Shown.Length:12 } mixed && mixed.Shown.Any(x => x.Place == "Install apps"));
        check("Absent inventory", Debloat.Analyze(host, date).IsEmpty && Denied(host, news.Identity));
        check("Empty review", Debloat.Preview(With(news), [], date).IsEmpty);
        foreach (var item in new[] { news,clip,Package("Microsoft.MicrosoftSolitaireCollection"),
            Package("Microsoft.Todos"),Package("Microsoft.WindowsFeedbackHub") })
        {
            var review = Debloat.Preview(With(item), [item.Identity], date).Single();
            check("Exact review " + item.Name, review.Identity == item.Identity &&
                review.Scope == "Current user only" && review.Recovery.Contains("lost"));
        }
        foreach (var name in new[] {"Microsoft.WindowsStore","Microsoft.DesktopAppInstaller","Microsoft.Windows.Search",
            "Microsoft.Windows.ShellExperienceHost","Microsoft.GamingServices","Microsoft.SecHealthUI",
            "Microsoft.VCLibs.140.00","Microsoft.NET.Native.Runtime","Microsoft.AAD.BrokerPlugin",
            "Microsoft.EdgeWebView2","MSTeams.Fake","Microsoft.BingNews.Fake","Microsoft.XboxGamingOverlay"})
        {
            var item = Package(name) with { Name = news.Name };
            check("Protected " + name, Denied(With(item), item.Identity));
        }
        foreach (var item in new[] { news with {Source=Source.Provisioned},news with {Source=Source.Desktop},
            news with {Source=Source.Startup},news with {StoreMain=false},news with {Family=store.Family},
            news with {Identity=store.Identity},news with {Version="5.6.7.8"},news with {Dependencies=default},
            news with {Identity=news.Identity+";cmd"},Package("Microsoft.BingNews","different") })
            check("Reject unverified " + item.Source, Denied(With(item), item.Identity));
        foreach (var state in Enum.GetValues<InstallState>().Where(s => s != InstallState.Installed))
            check("Exclude " + state, Denied(With(news with { State = state }), news.Identity));
        var system = With(news, clip, store);
        check("Blocked managed", Denied(system with { Managed = true }, news.Identity));
        check("Blocked unknown management", Denied(system with { Managed = null }, news.Identity));
        check("Blocked unsupported", Denied(system with { Architecture = "Arm64" }, news.Identity));
        check("Incomplete inventory", Denied(system with { Apps = new([news], false, []) }, news.Identity));
        check("Missing dependency read", Denied(With(news, store with { Dependencies = default }), news.Identity));
        check("Duplicate registration", Denied(With(news, news), news.Identity));
        check("Multiple versions", Denied(With(news, news with { Identity = news.Identity.Replace("1.2", "1.3") }), news.Identity));
        var consumer = store with { Dependencies = [news.Identity.ToUpperInvariant()] };
        var blocked = Debloat.Analyze(With(news, consumer), date).Single(x => x.App == news);
        check("Reverse dependencies", blocked.Status == Assessment.Blocked &&
            blocked.RequiredBy.Single() == consumer.Identity && Denied(With(news, consumer), news.Identity));
        check("Dependency direction", !Denied(With(news with { Dependencies = [store.Identity] }, store), news.Identity));
        check("Scope separation", !Denied(With(news, news with { Source = Source.Provisioned }), news.Identity));
        check("Reject duplicates", Denied(system, news.Identity, news.Identity));
        check("Reject wildcard", Denied(system, "Microsoft.*"));
        check("Reject partial ID", Denied(system, news.Family));
        check("Reject noncanonical case", Denied(system, news.Identity.ToUpperInvariant()));
        check("Reject mixed plan", Denied(system, news.Identity, store.Identity));
        check("Reject stale selection", Denied(With(clip), news.Identity));
        check("Display text controls", AppInventory.Clean(" \u202eab\ncd\0 ") == "abcd");
        check("Display text limit", AppInventory.Clean(new string('X', 500)).Length == 256);
        check("No default selection", new AppReview(system).Plan.IsEmpty);
        var vm = new AppReview(system);
        var rows = vm.Visible.ToArray();
        rows.Single(x => x.Result.App == store).Selected = true;
        check("Protected UI", vm.Plan.IsEmpty);
        rows.Single(x => x.Result.App == news).Selected = true;
        vm.Group = "Selected";
        check("Only selected", vm.Visible.Single().Result.App == news && vm.Plan.Single().Identity == news.Identity);
        vm.Query = "no matching packages";
        check("Hidden selection retained", !vm.Visible.Any() && vm.Plan.Length == 1);
        vm.Clear();
        check("Clear hidden selections", vm.Plan.IsEmpty && rows.All(x => !x.Selected));
        vm.Group = "All entries";
        vm.Query = "yxz26nhyzhsrt";
        check("Family search", vm.Visible.Single().Result.App == clip);
        var dashboard = new Dashboard(new Sim(system));
        dashboard.Scan().GetAwaiter().GetResult();
        dashboard.Apps.Visible.First(r => r.Result.Selectable).Selected = true;
        dashboard.ShowClear = true;
        check("Review filter preserves selection", dashboard.Apps.Plan.Length == 1);
        dashboard.Scan().GetAwaiter().GetResult();
        check("Rescan clears plan", dashboard.Apps.Plan.IsEmpty);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        try { AppInventory.Scan(cancelled.Token); throw new Exception("Expected cancellation"); }
        catch (OperationCanceledException) { check("App cancellation", true); }
    }

    sealed class Sim(Snapshot sample) : IScanner
    {
        public Task<Snapshot> ScanAsync(CancellationToken token) => Task.FromResult(sample);
    }
}
