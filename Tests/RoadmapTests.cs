using System.IO;
using DaDebloater11;

internal static class RoadmapTests
{
    static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch(Exception ex) when(ex is ArgumentException or InvalidDataException or System.Text.Json.JsonException or InvalidOperationException) { return true; }
    }

    public static void Run(Action<string,bool> check)
    {
        foreach(var bundle in Enum.GetValues<AppBundle>())
        {
            var apps=AppLists.Bundle(bundle);
            check($"bundle {bundle}",apps.Length==5 && AppLists.Import(AppLists.Export(apps)).SequenceEqual(apps));
        }
        foreach(var plan in SetupPlan.Choices)
            check(plan.Name+" setup",PresetSelection.Resolve(plan.Level,PresetSelection.WithoutAppearance(plan.Selection(plan.Level))).Length>0);
        check("memory suggestion",SetupPlan.Suggest(0)==0 && SetupPlan.Suggest(8589934592UL)==3 && SetupPlan.Suggest(17179869184UL)==0);
        var context=new ActivitySnapshot(DateTimeOffset.UtcNow,2.1,100,200,new(){{"App",1}})
            { BootSeconds=25.5,BootApps=8,OptionalApps=20 };
        var pair=new ActivityPair(Guid.NewGuid(),context,context with { OptionalApps=18 });
        var read=ActivityPair.Decode(pair.Encode());
        check("comparison persists counts",read.Before.BootSeconds==25.5 && read.Before.BootApps==8 && read.After?.OptionalApps==18);
        check("reject corrupt context",Rejected(()=>(context with { BootApps=-1 }).Validate()) &&
            Rejected(()=>(context with { BootSeconds=double.NaN }).Validate()));
        var app=ProfileApps.Catalog.First();
        var inventory=new Inventory([new(Source.Desktop,"Some Trial","","a","1","user"),
            new(Source.Package,"Example","","b","1","user",app.Family),
            new(Source.Desktop,"MyASUS","","c","1","user"),new(Source.Desktop,"Example","","d","1","user")],true,[]);
        check("review hints and exact package return",CleanupHints.Review(inventory,[new(app.Family,"b")]).Count()==3);
        check("unknown inventory cannot claim return",!CleanupHints.Review(inventory with {PackagesComplete=false},[new(app.Family,"b")])
            .Any(s=>s.StartsWith("Registered again",StringComparison.Ordinal)));
        check("change review states",CleanupHints.Drift(Choice.On,Choice.Off,Choice.Default)=="Changed elsewhere" &&
            CleanupHints.Drift(Choice.On,Choice.Off,Choice.On)=="Back to original" && CleanupHints.Drift(Choice.On,Choice.Off,Choice.Off)=="As requested");
        var row=new LoggedChange(DateTimeOffset.UtcNow,ChangeArea.Preference,"GameMode",false);
        check("all logged preference labels",Preferences.Options.Select(x=>x.Id).Append(Preference.GameMode)
            .All(id=>(row with { Key=id.ToString() }).Label().Length>0));
        var log=LoggedChange.Append([row],Enumerable.Repeat(row with { Undo=true },100));
        check("bounded history",log.Length==100 && log.All(x=>x.Undo) &&
            LoggedChange.Decode(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(log)).SequenceEqual(log));
        check("reject unknown history keys",Rejected(()=>LoggedChange.Decode(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[]{row with { Key="unknown" }}))));
        check("reject unbounded history",Rejected(()=>LoggedChange.Decode(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(Enumerable.Repeat(row,101)))));
        foreach(var option in MachineCatalog.Options)
            foreach(bool undo in new[]{true,false})
                check("machine review "+option.Id+" "+undo,MachineCatalog.ParseReview([MachineCatalog.ReviewArgument(option.Id,undo)])==(option,undo));
        check("no arbitrary machine requests",MachineCatalog.ParseReview(["--broker"])==null &&
            MachineCatalog.ParseReview(["--review-apply-1"])==null && MachineCatalog.ParseReview(["--review-apply-LongPaths","extra"])==null);
        check("unenrolled launcher",!MachineReviewLauncher.Enrolled);
        if(!MachineReviewLauncher.Enrolled)
        {
            bool refused=false;
            try { MachineReviewLauncher.OpenReview(MachineId.LongPaths,false).GetAwaiter().GetResult(); }
            catch(System.Security.SecurityException) { refused=true; }
            check("no unenrolled launch",refused);
        }
        var all=SoftwareCatalog.Items;
        check("uninstall needs separate consent",Rejected(()=>SoftwareInstaller.Install(all.First(a=>a.CanRemove),false,PackageOperation.Remove).GetAwaiter().GetResult()));
        check("whole catalog list",AppLists.Import(AppLists.Export(all)).SequenceEqual(all));
        foreach(var input in new[]{"{}", "bad", """{"version":1,"apps":["x"]}""",
            """{"version":1,"apps":["Git.Git"],"args":"--force"}""",
            """{"version":1,"apps":["Git.Git","Git.Git"]}""",
            """{"version":1,"apps":[],"apps":["Git.Git"]}""",
            """{"version":2,"apps":["Git.Git"]}"""})
            check("reject unsafe list "+input,Rejected(()=>AppLists.Import(System.Text.Encoding.UTF8.GetBytes(input))));
        check("bounded list",Rejected(()=>AppLists.Import(new byte[65537])));
        check("retry incomplete only",AppLists.Retry([new(all[0],QueueItemState.Completed),new(all[1],QueueItemState.Failed),
            new(all[2],QueueItemState.Skipped)]).SequenceEqual([all[1],all[2]]));
        check("uninstall allowlist",all.Count(a=>a.CanRemove)==356 && all.Where(a=>a.CanRemove).All(a=>a.Format is "user" or "portable") && all.All(a=>a.CanRemove
            ? SoftwareCatalog.InstallArguments(a,PackageOperation.Remove).SequenceEqual(["uninstall","--id",a.Id,"--exact","--source","winget","--scope","user","--interactive"])
            : Rejected(()=>SoftwareCatalog.InstallArguments(a,PackageOperation.Remove))));
        check("popular removals",new[]{"VideoLAN.VLC","Microsoft.Teams","Google.Chrome.EXE","Spotify.Spotify"}.All(id=>all.Any(a=>a.Id==id && a.CanRemove)));
        check("exclude shared dependencies",all.Where(a=>a.Machine || a.Id.StartsWith("Python.Python.",StringComparison.Ordinal)).All(a=>!a.CanRemove));
        check("no forged uninstaller",Rejected(()=>SoftwareCatalog.InstallArguments(all[0] with {Id="Discord.Discord",Format="user"},PackageOperation.Remove)));
    }
}
