using System.IO;
using DaDebloater11;

internal static class TweakTests
{
    // In-memory Windows. Never touches the registry, services, tasks or startup settings of this PC.
    sealed class Host : ITweakHost
    {
        public Dictionary<(EditKind,string,string),string> Values=[];
        public HashSet<string> Keys=[];
        public Dictionary<string,byte[]> Receipts=[];
        public HashSet<string> Missing=[];
        public Host()
        {
            // Values some tweaks remove.
            foreach(var edit in TweakCatalog.Items.SelectMany(t=>t.Edits).Where(e=>e.Target==null)) { Values[(edit.Kind,edit.Path,edit.Name)]="s:original"; Keys.UnionWith(Parts(edit.Path)); }
            // A bit belongs to a value that is already there, so its key is too.
            foreach(var edit in TweakCatalog.Items.SelectMany(t=>t.Edits).Where(e=>e.Kind==EditKind.Bit)) Keys.UnionWith(Parts(edit.Path));
        }
        public int Writes,FailAt=-1,Forgotten;
        public bool Crash,Ignore,Refill,DiskFull;
        readonly HashSet<EditKind> unsaved=[];
        public void SaveToDisk(IEnumerable<EditKind> kinds) { if(DiskFull) throw new IOException(); unsaved.ExceptWith(kinds); }
        static bool Tree(EditKind kind)=>kind is EditKind.User or EditKind.Graphics or EditKind.Machine or EditKind.UserPolicy or EditKind.SignIn;
        static IEnumerable<string> Parts(string path) { var all=path.Split('\\'); for(int i=1;i<=all.Length;i++) yield return string.Join('\\',all.Take(i)); }
        public IEnumerable<string> Expand(string path)=>[path+@"\{22222222-2222-2222-2222-222222222222}",path+@"\{11111111-1111-1111-1111-111111111111}"];
        public bool Available(EditKind kind,string path,string name)=>kind is not (EditKind.Service or EditKind.Task) || !Missing.Contains(path);
        public string? Read(EditKind kind,string path,string name)=>Values.TryGetValue((kind,path,name),out var v) ? v :
            kind switch { EditKind.Service when !Missing.Contains(path)=>"d:2",EditKind.Task or EditKind.Hibernate or EditKind.KeyOff=>"s:On",EditKind.Feature or EditKind.Bit=>"s:Half",EditKind.Power or EditKind.Tcp or EditKind.Amd=>"d:77",_=>null };
        public string? FirstMissing(EditKind kind,string path)=>Tree(kind) ? Parts(path).FirstOrDefault(p=>!Keys.Contains(p)) : null;
        public void Write(EditKind kind,string path,string name,string? value)
        {
            if(Writes++==FailAt) { if(Crash) throw new OutOfMemoryException(); throw new UnauthorizedAccessException(); }
            if(Ignore) return;
            unsaved.Add(kind);
            if(Tree(kind)) Keys.UnionWith(Parts(path));
            if(value==null && Refill && name=="IsPromoted") Values[(kind,path,name)]="d:0";
            else if(value==null) Values.Remove((kind,path,name)); else Values[(kind,path,name)]=value;
        }
        public void Prune(EditKind kind,string path,string top)
        {
            foreach(var part in Parts(path).Reverse().TakeWhile(p=>p.Length>=top.Length))
            {
                if(Keys.Any(k=>k.StartsWith(part+@"\",StringComparison.Ordinal)) || Values.Keys.Any(v=>v.Item2==part)) return;
                Keys.Remove(part);
            }
        }
        public byte[]? Receipt(string key)=>Receipts.GetValueOrDefault(key);
        // Forgetting an original while its value may still be only in memory is what a power cut turns into a change without Undo.
        public void SaveReceipt(string key,byte[]? data) { if(data==null && unsaved.Count>0) Forgotten++; if(data==null) Receipts.Remove(key); else Receipts[key]=data; }
        public string State()=>string.Join('|',Values.Where(v=>v.Value!=(v.Key.Item1 switch { EditKind.Service=>"d:2",EditKind.Task or EditKind.Hibernate or EditKind.KeyOff=>"s:On",EditKind.Feature or EditKind.Bit=>"s:Half",EditKind.Power or EditKind.Tcp or EditKind.Amd=>"d:77",_=>null })).Select(v=>v.ToString()).Order())+"#"+string.Join('|',Keys.Order());
    }

    internal static void Run(Action<string,bool> check)
    {
        var items=TweakCatalog.Items;
        static bool Throws<T>(Action action) where T:Exception { try { action(); return false; } catch(T) { return true; } }
        check("Tweak names are unique",items.Select(t=>t.Key).Distinct().Count()==items.Length && items.Select(t=>t.Title).Distinct().Count()==items.Length &&
            items.All(t=>t.Key.All(char.IsAsciiLetterOrDigit)));
        check("Tweak risk labels",items.All(t=>t.Risk is "Low" or "Moderate" or "High" && t.Detail.Length>10 && t.Edits.Length>0));
        check("No preset selects a high-risk tweak",items.All(t=>t.Risk!="High" || t.Level==0));
        check("Light selects low-risk tweaks only",items.Where(t=>t.Level==1).All(t=>t.Risk=="Low"));
        check("Tweaks never mix account and machine values",items.All(t=>t.Edits.Select(e=>e.Kind>=EditKind.Machine).Distinct().Count()==1));
        var edits=items.SelectMany(t=>t.Edits).ToArray();
        static object Place(TweakEdit e)=>(e.Kind,e.Path.ToLowerInvariant(),e.Name.ToLowerInvariant());
        check("No tweak repeats a value",items.All(t=>t.Edits.DistinctBy(Place).Count()==t.Edits.Length));
        var twins=(from a in items from b in items where string.CompareOrdinal(a.Key,b.Key)<0 && a.Clashes(b) && a.Edits.All(e=>b.Edits.Contains(e)) select a.Key+"/"+b.Key).ToArray();
        check("Clashing tweaks offer different choices "+string.Join(',',twins),twins.Length==0);
        foreach(var profile in new[]{GameProfile.Light,GameProfile.Medium,GameProfile.Heavy})
        {
            var picked=items.Where(t=>TweakCatalog.Preset(profile).Contains(t.Key)).ToArray();
            check($"{profile} never selects clashing tweaks",!picked.Any(a=>picked.Any(a.Clashes)));
        }
        var first1=items.Single(t=>t.Key=="CloudflareDns"); var second1=items.Single(t=>t.Key=="GoogleDns");
        var both=new Host();
        TweakEngine.Commit(both,TweakEngine.Inspect(both,first1));
        int writes=both.Writes;
        check("A second DNS provider needs Undo first",Throws<InvalidOperationException>(()=>TweakEngine.Inspect(both,second1)) && both.Writes==writes);
        TweakEngine.Commit(both,TweakEngine.Inspect(both,first1));
        TweakEngine.Commit(both,TweakEngine.Inspect(both,second1));
        check("Switching DNS providers works after Undo",TweakEngine.Inspect(both,second1).Undo && both.Receipts.Count==1);
        check("Machine policies for the account stay in the policy area",edits.Where(e=>e.Kind==EditKind.UserPolicy).All(e=>e.Path.StartsWith(@"Software\Policies\",StringComparison.Ordinal)));
        // Everything reviewed first, then applied in one go, the way the page does it.
        var bulk=new Host();
        var mix=new List<Tweak>();
        foreach(var tweak in items.Where(t=>!t.Admin)) if(!mix.Any(tweak.Clashes)) mix.Add(tweak);
        var untouched=bulk.State();
        var reviewed=mix.Select(t=>TweakEngine.Inspect(bulk,t)).Where(p=>!p.Already).ToArray();
        foreach(var plan in reviewed) TweakEngine.Commit(bulk,plan);
        check("Settings reviewed together all apply",reviewed.Length>100 && reviewed.All(p=>TweakEngine.Inspect(bulk,p.Tweak) is { Undo:true } now && now.Changed==now.Rows.Length));
        var backwards=reviewed.Select(p=>TweakEngine.Inspect(bulk,p.Tweak)).Reverse().ToArray();
        foreach(var plan in backwards) TweakEngine.Commit(bulk,plan);
        check("Settings applied together all return",bulk.State()==untouched && bulk.Receipts.Count==0);
        foreach(bool elevated in new[]{false,true})
        {
            // Undone in the order they were applied, so the option that made a shared key goes first.
            var forward=new Host();
            var clean=forward.State();
            var active=new List<Tweak>();
            foreach(var tweak in items.Where(t=>t.Admin==elevated)) if(!active.Any(tweak.Clashes) && !TweakEngine.Inspect(forward,tweak).Already) { TweakEngine.Commit(forward,TweakEngine.Inspect(forward,tweak)); active.Add(tweak); }
            foreach(var tweak in active) TweakEngine.Commit(forward,TweakEngine.Inspect(forward,tweak));
            check($"Undo in any order leaves no empty keys {elevated}",active.Count>100 && forward.State()==clean && forward.Receipts.Count==0);
        }
        check("Sandbox and Hyper-V need usable virtualization",Virtualization.Usable(false,false,true,true) && Virtualization.Usable(true,true,false,true) && Virtualization.Usable(true,false,true,false)
            && !Virtualization.Usable(true,false,false,true) && !Virtualization.Usable(false,false,true,false)
            && items.Where(t=>t.Edits.Any(e=>e.Kind==EditKind.Feature && Virtualization.Needed(e.Name))).Select(t=>t.Key).Order(StringComparer.Ordinal).SequenceEqual(["HyperV","Sandbox"]));
        string radeon=@"PCI\VEN_1002&DEV_744C&SUBSYS_00000000&REV_C8\6&1&0&00000019",geforce=@"PCI\VEN_10DE&DEV_2684&SUBSYS_00000000&REV_A1\4&1&0&0008",intel=@"PCI\VEN_8086&DEV_4680&SUBSYS_00000000&REV_0C\3&1&0&10";
        check("Card options follow the graphics card",GraphicsCards.Match([radeon],"1002") && !GraphicsCards.Match([radeon],"10DE") && GraphicsCards.Match([geforce,intel],"10DE") &&
            !GraphicsCards.Match([geforce,intel],"1002") && GraphicsCards.Match([radeon,geforce],"1002") && GraphicsCards.Match([radeon,geforce],"10DE") && !GraphicsCards.Match([],"1002") && !GraphicsCards.Match([@"ACPI\AUTHENTICAMD_-_AMD64"],"1002"));
        check("One card maker at a time",GraphicsCards.Shows([radeon],"1002") && !GraphicsCards.Shows([radeon],"10DE") && GraphicsCards.Shows([geforce],"10DE") && !GraphicsCards.Shows([geforce],"1002") &&
            GraphicsCards.Shows([radeon,geforce],"10DE") && !GraphicsCards.Shows([radeon,geforce],"1002") && !GraphicsCards.Shows([intel],"10DE") && !GraphicsCards.Shows([intel],"1002"));
        check("Every driver option names its card maker",items.All(t=>(t.Edits.Any(e=>e.Kind==EditKind.Nvidia) ? t.CardMaker=="10DE" : t.Edits.Any(e=>e.Kind==EditKind.Amd) ? t.CardMaker=="1002" : true)
            && (t.CardMaker==null || t.Level is 0 or 3 && t.Admin && t.Title.StartsWith(t.CardMaker=="1002" ? "AMD: " : "NVIDIA: ",StringComparison.Ordinal))));
        check("Sign-in screen values stay in the default profile",edits.Where(e=>e.Kind==EditKind.SignIn).All(e=>e.Path.StartsWith(@".DEFAULT\Control Panel\",StringComparison.Ordinal)));
        check("Saved paths cannot leave their folder",TweakEngine.Child(TweakCatalog.TrayIcons,"1234") && !TweakEngine.Child(TweakCatalog.TrayIcons,@"a\b") && !TweakEngine.Child(TweakCatalog.TrayIcons,"") && !TweakEngine.Child(@"SOFTWARE\*","1234"));
        check("Power paths are fixed identifiers",edits.Where(e=>e.Kind==EditKind.Power).All(e=>e.Path.Split('\\') is [var g,var s,"*"] && Guid.TryParseExact(g,"B",out _) && Guid.TryParseExact(s,"B",out _) && (e.Name is "AC" or "DC")));
        // A clicked file name must never reach a shell that would run part of it.
        check("Menu commands keep file names quoted",edits.Where(e=>e.Target?.Contains("%1",StringComparison.Ordinal)==true).All(e=>!e.Target!.Contains("-Command",StringComparison.OrdinalIgnoreCase) &&
            System.Text.RegularExpressions.Regex.Matches(e.Target,"%1").Count==System.Text.RegularExpressions.Regex.Matches(e.Target,"\"%1\"").Count));
        var optional=TweakCatalog.Optional(GameProfile.Heavy);
        check("Optional tweaks are listed but never ticked",optional.Count==67 && optional.Keys.All(k=>items.Single(t=>t.Key==k) is { Level:0,Admin:true }) && !optional.Keys.Intersect(TweakCatalog.Preset(GameProfile.Heavy)).Any() &&
            TweakCatalog.Optional(GameProfile.Light).IsEmpty && TweakCatalog.Optional(GameProfile.Medium).IsEmpty);
        check("Protection and sign-in safety stay out of every level",new[]{"NoRealtime","NoSmartScreen","NoSmartAppControl","NoUpdateService","NoAutoUpdate","PauseUpdates","NoAdminPrompt","PromptNoDim","RdpWarnings","EdgeTypos","ScriptBypass","NoLock"}.All(k=>items.Any(t=>t.Key==k && t.Level==0) && !optional.ContainsKey(k)));
        check("Interruptions are low-risk tweaks of the account",Annoyance.Items.Select(a=>a.Key).Distinct().Count()==Annoyance.Items.Length && Annoyance.Items.All(a=>a.Tweak is { Risk:"Low",Admin:false,Level:>0 }));
        var once=OneWay.Items;
        check("No action takes System Restore away",once.Any(a=>a.Key=="RestoreOn") && new[]{"RestorePoints","RestoreOff"}.All(k=>!once.Any(a=>a.Key==k) && TweakEngine.ParseOnce([TweakEngine.OnceArgument,k])==null));
        check("One-way actions are labeled",once.Select(a=>a.Key).Distinct().Count()==once.Length && once.All(a=>(a.Risk is "Low" or "Moderate" or "High") && a.Detail.Length>10 && a.Key.All(char.IsAsciiLetterOrDigit)));
        check("One-way arguments accept administrator names only",TweakEngine.ParseOnce([TweakEngine.OnceArgument,"RemoveEdge"])?.Key=="RemoveEdge" && TweakEngine.ParseOnce([TweakEngine.OnceArgument,"UserTemp"])==null &&
            TweakEngine.ParseOnce([TweakEngine.OnceArgument,"RemoveEdge","x"])==null && TweakEngine.ParseOnce([TweakEngine.OnceArgument,"removeedge"])==null && TweakEngine.ParseOnce([])==null);
        // RegistryKey.Flush skips deletes, so an Undo could be lost in a power cut. Windows code uses RegistryDisk.Save.
        using(var code=new System.Reflection.PortableExecutable.PEReader(System.IO.File.OpenRead(typeof(OneWayActions).Assembly.Location)))
        {
            var names=System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(code);
            check("Registry deletes reach the disk",!names.MemberReferences.Select(names.GetMemberReference).Any(m=>names.GetString(m.Name)=="Flush" &&
                m.Parent.Kind==System.Reflection.Metadata.HandleKind.TypeReference && names.GetString(names.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)m.Parent).Name)=="RegistryKey") &&
                names.MemberReferences.Any(h=>names.GetString(names.GetMemberReference(h).Name)=="DeleteValue"));
        }
        check("Public builds keep one-way machine actions locked",Throws<System.Security.SecurityException>(()=>OneWayActions.Run(once.Single(a=>a.Key=="RemoveEdge"))) &&
            Throws<System.Security.SecurityException>(()=>OneWayActions.Run(new("UserTemp","","","Low",false,[]))));
        check("Disk Cleanup leaves downloads and shader caches",!OneWayActions.Cleans("DownloadsFolder") && !OneWayActions.Cleans("D3D Shader Cache") && !OneWayActions.Cleans("Recycle Bin") && OneWayActions.Cleans("Temporary Files"));
        var asphalt=once.Single(a=>a.Key=="RemoveSponsored");
        check("Package names match exactly",OneWay.Takes(asphalt,"GAMELOFTSA.Asphalt8Airborne") && !OneWay.Takes(asphalt,"X.Asphalt8AirborneTools") && !OneWay.Takes(once.Single(a=>a.Key=="RemoveStore"),"Microsoft.WindowsStoreHelper"));
        var area=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"sweep-"+Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var keep=Directory.CreateDirectory(Path.Combine(area,"keep")).FullName; var target=Directory.CreateDirectory(Path.Combine(area,"target","inner")).Parent!.FullName;
            File.WriteAllText(Path.Combine(keep,"safe.txt"),"x"); File.WriteAllText(Path.Combine(target,"a.tmp"),"x"); File.WriteAllText(Path.Combine(target,"inner","b.tmp"),"x");
            using(var link=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe") { ArgumentList={"/c","mklink","/J",Path.Combine(target,"link"),keep},CreateNoWindow=true,RedirectStandardOutput=true })!) link.WaitForExit();
            using(var busy=new FileStream(Path.Combine(target,"open.tmp"),FileMode.Create,FileAccess.Write,FileShare.None))
            {
                OneWayActions.Sweep(target);
                check("Cleanup skips links and open files",Directory.Exists(Path.Combine(target,"link")) && File.Exists(Path.Combine(keep,"safe.txt")) && File.Exists(Path.Combine(target,"open.tmp")) && !File.Exists(Path.Combine(target,"a.tmp")) && !Directory.Exists(Path.Combine(target,"inner")));
            }
            Directory.Delete(Path.Combine(target,"link"));
        }
        finally { Directory.Delete(area,true); }
        var owned=PersonalSettings.OwnedValues.Select(v=>(v.Path+"|"+v.Name).ToLowerInvariant()).ToHashSet();
        // The taskbar search style is the exception. Both sides put back only a value they wrote themselves.
        var shared=edits.Where(e=>e.Kind==EditKind.User && e.Name!="SearchboxTaskbarMode" && owned.Contains((e.Path+"|"+e.Name).ToLowerInvariant())).Select(e=>e.Name).ToArray();
        check("Tweaks do not reuse existing settings "+string.Join(',',shared),shared.Length==0);
        check("Account tweaks avoid the policy area",edits.Where(e=>e.Kind==EditKind.User).All(e=>!e.Path.Contains("Policies",StringComparison.OrdinalIgnoreCase)));
        check("Services are only turned down",edits.Where(e=>e.Kind==EditKind.Service).All(e=>e.Name=="Start" && e.Target is "d:3" or "d:4"));
        string[] vital=["RpcSs","RpcEptMapper","DcomLaunch","LSM","SamSs","EventLog","PlugPlay","Power","ProfSvc","Schedule","CryptSvc","BFE","mpssvc","WinDefend","gpsvc","UserManager","Winmgmt","Dhcp","Dnscache","nsi","AudioSrv","TrustedInstaller","AppXSvc","StateRepository","BrokerInfrastructure","SystemEventsBroker","CoreMessagingRegistrar","KeyIso","VaultSvc"];
        check("Vital services are never listed",!edits.Any(e=>e.Kind==EditKind.Service && vital.Contains(e.Path,StringComparer.OrdinalIgnoreCase) &&
            !(e.Target=="d:3" && (e.Path is "AppXSvc" or "StateRepository"))));
        {
            var pc=new Host(); var printer=TweakCatalog.Items.Single(t=>t.Key=="DefaultPrinter"); var edit=printer.Edits[0];
            pc.Write(edit.Kind,edit.Path,edit.Name,"d:-1");
            var seen=TweakEngine.Inspect(pc,printer);
            check("Same plan is the same change",seen.SameChange(TweakEngine.Inspect(pc,printer)));
            pc.Write(edit.Kind,edit.Path,edit.Name,"d:0"); // Windows chose its own default meanwhile.
            var now=TweakEngine.Inspect(pc,printer);
            bool refused=false; try { TweakEngine.Commit(pc,seen); } catch(InvalidOperationException) { refused=true; }
            check("A moved original is refused by the engine and offered as the same change",refused && !seen.Matches(now) && seen.SameChange(now));
            TweakEngine.Commit(pc,now);
            var on=TweakEngine.Inspect(pc,printer);
            check("A change that is already on is not the same change",on.Undo && !seen.SameChange(on) && !on.SameChange(seen));
            TweakEngine.Commit(pc,on);
            check("Undo brings back the value Windows chose",pc.Read(edit.Kind,edit.Path,edit.Name)=="d:0");
            pc.Write(edit.Kind,edit.Path,edit.Name,edit.Target);
            check("Somebody else setting it is not ours",!seen.SameChange(TweakEngine.Inspect(pc,printer)));
            check("Another tweak is not the same change",!seen.SameChange(TweakEngine.Inspect(new Host(),TweakCatalog.Items.First(t=>!t.Admin && t.Key!="DefaultPrinter"))));
        }
        {
            // Bit, and the documented Windows call that sets it.
            foreach(var (index,mask,call) in new[]{(0,2,0x1003u),(0,4,0x1005u),(0,8,0x1007u),(1,2,0x1013u),(1,4,0x1015u),(1,8,0x1017u),(1,16,0x1019u),(1,32,0x101Bu),(2,4,0x1025u)})
                check($"Animation bit {index}:{mask} reaches the running desktop",LiveValues.Setter(EditKind.Bit,LiveValues.Desk,$"UserPreferencesMask:{index}:{mask}")==call);
            var live=items.Where(t=>t.Edits.Any(e=>LiveValues.Setter(e.Kind,e.Path,e.Name)!=null)).ToArray();
            check("Every animation tweak reaches the running desktop",items.Where(t=>t.Key.StartsWith("Fx",StringComparison.Ordinal) && t.Edits.Any(e=>e.Name.StartsWith(LiveValues.Mask,StringComparison.Ordinal))).All(live.Contains) && live.Length>=10);
            check("Every shared value reaches the running desktop",SharedValues.Pairs.All(p=>LiveValues.Setter(items.Single(t=>t.Key==p.Tweak).Edits[0].Kind,items.Single(t=>t.Key==p.Tweak).Edits[0].Path,items.Single(t=>t.Key==p.Tweak).Edits[0].Name)!=null));
            check("Only values of the account reach the running desktop",live.All(t=>!t.Admin));
            check("Other places and broken names have no call",LiveValues.Setter(EditKind.Machine,LiveValues.Mouse,"MouseSpeed")==null && LiveValues.Setter(EditKind.User,LiveValues.Desk,"MouseSpeed")==null &&
                new[]{"UserPreferencesMask:0:3","UserPreferencesMask:4:1","UserPreferencesMask:0","Other:0:2","UserPreferencesMask:0:256","UserPreferencesMask:0:0"}.All(n=>LiveValues.Setter(EditKind.Bit,LiveValues.Desk,n)==null));
        }
        foreach(var (setting,key) in SharedValues.Pairs)
        {
            var twin=SharedValues.TweakFor(setting)!; var pc=new Host(); var twinEdit=twin.Edits[0];
            check("Shared value belongs to an account tweak "+key,twin.Key==key && !twin.Admin && Preferences.Options.Any(o=>o.Id==setting));
            var plan=TweakEngine.Inspect(pc,twin);
            bool Refused(TweakPlan p,bool alone) { try { SharedValues.Check(p,id=>alone && id==setting); return false; } catch(TweakClashException) { return true; } }
            check("A setting changed alone blocks its tweak "+key,Refused(plan,true) && !Refused(plan,false));
            check("Other values of the tweak stay free "+key,!Refused(plan with { Rows=[..plan.Rows.Where(r=>r.Name!=twinEdit.Name)] },true));
            TweakEngine.Commit(pc,plan);
            check("Undo of the tweak is never blocked "+key,!Refused(TweakEngine.Inspect(pc,twin),true));
        }
        check("Settings without a twin stay free",SharedValues.TweakFor(Preference.TaskView)==null && SharedValues.Pairs.Select(p=>p.Tweak).Distinct().Count()==7);
        foreach(var (key,path,name) in new[] { ("AdvertisingPolicy",@"Software\Policies\Microsoft\Windows\AdvertisingInfo","DisabledByGroupPolicy"),
            ("StartRecommended",@"Software\Policies\Microsoft\Windows\Explorer","HideRecommendedSection") })
        {
            var ours=TweakCatalog.Items.Single(t=>t.Key==key); var edit=ours.Edits.Single(e=>e.Name==name && e.Path.Equals(path,StringComparison.OrdinalIgnoreCase)); var at=(edit.Kind,edit.Path,edit.Name);
            var pc=new Host();
            bool Own()=>TweakEngine.OwnPolicy(pc,path,name);
            check("No policy is ours before a change "+key,!Own());
            TweakEngine.Commit(pc,TweakEngine.Inspect(pc,ours));
            check("Own policy does not lock settings "+key,Own());
            pc.Values[at]="d:7";
            check("A policy changed by others still locks "+key,!Own());
            pc.Values[at]=edit.Target!;
            var kept=pc.Receipts[key]; pc.Receipts[key]=[1,2,3];
            check("A damaged record still locks "+key,!Own());
            pc.Receipts[key]=kept;
            TweakEngine.Commit(pc,TweakEngine.Inspect(pc,ours));
            check("Nothing is ours after Undo "+key,!Own());
            foreach(var before in new[]{edit.Target!,"d:0"})
            {
                pc=new Host(); pc.Values[at]=before;
                TweakEngine.Commit(pc,TweakEngine.Inspect(pc,ours));
                check($"A company policy still locks {key} {before}",!Own());
            }
        }
        check("Public builds keep machine changes locked",!AdminTweaks.Enabled);
        {
            // The installed app may ask for administrator rights only from a folder that nobody else can write to.
            const string system="O:SYD:",rights="(A;;FA;;;SY)(A;;FA;;;BA)(A;;0x1200a9;;;BU)";
            static bool Safe(string sddl) { var acl=new System.Security.AccessControl.FileSecurity(); acl.SetSecurityDescriptorSddlForm(sddl); return ProtectedInstall.Safe(acl); }
            check("Program Files rights are protected",Safe(system+rights) && Safe("O:BAD:"+rights) && Safe(system+rights+"(A;;0x1200a9;;;AC)(A;OICIIO;GA;;;CO)"));
            foreach(var bad in new[]{"O:BUD:"+rights,system+rights+"(A;;FA;;;BU)",system+rights+"(A;;0x1301bf;;;AU)",system+rights+"(A;;WD;;;BU)",system+rights+"(A;;WO;;;WD)",system+rights+"(A;;SD;;;BU)",system+rights+"(A;;DC;;;BU)",system+rights+"(A;;GA;;;CO)"})
                check("Writable installation refused "+bad,!Safe(bad));
            var loose=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"DaDebloater11-"+Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(loose);
            try
            {
                foreach(var name in new[]{"DaDebloater11.exe","coreclr.dll","Windows.dll",ProtectedInstall.Starter}) System.IO.File.WriteAllText(System.IO.Path.Combine(loose,name),"");
                check("A folder of the account is not protected",!ProtectedInstall.Ready && !ProtectedInstall.Check(loose,System.IO.Path.Combine(loose,"DaDebloater11.exe"),loose));
            }
            finally { System.IO.Directory.Delete(loose,true); }
            Environment.SetEnvironmentVariable("CORECLR_ENABLE_PROFILING","1x");
            Environment.SetEnvironmentVariable("DOTNET_TEST_ONLY","1");
            try
            {
                var clean=CleanStart.Variables();
                string[] risky=["DOTNET","CORECLR","COR_","COMPLUS","__COMPAT","PSMODULE"];
                string temp=System.IO.Path.GetTempPath().TrimEnd('\\');
                check("The administrator step starts without the account's variables",!clean.Keys.Any(k=>risky.Any(r=>k.StartsWith(r,StringComparison.OrdinalIgnoreCase))) && clean.Count==22 && clean.Values.All(v=>v.Length>0) &&
                    clean["TEMP"]!=temp && clean["TEMP"].StartsWith(clean["SystemRoot"],StringComparison.OrdinalIgnoreCase) && clean["PATH"].Split(';').All(p=>p.StartsWith(clean["SystemRoot"],StringComparison.OrdinalIgnoreCase)));
            }
            finally { Environment.SetEnvironmentVariable("CORECLR_ENABLE_PROFILING",null); Environment.SetEnvironmentVariable("DOTNET_TEST_ONLY",null); }
            check("The starter knows the same names",CleanStart.Starter==ProtectedInstall.Starter && new[]{TweakEngine.ApplyArgument,TweakEngine.UndoArgument,TweakEngine.OnceArgument}.All(a=>CleanStart.Accepts([a,"SysMain"])) &&
                CleanStart.Accepts([TweakEngine.ApplyArgument,string.Join(',',items.Where(t=>t.Admin).Select(t=>t.Key))]));
            foreach(var bad in new string[][] { [],["--admin-apply"],["--admin-apply",""],["--admin-other","SysMain"],["--admin-apply","Sys Main"],["--admin-apply","a\"b"],["--admin-apply","..\\a"],["--admin-apply","a","b"] })
                check("The starter refuses "+string.Join(' ',bad),!CleanStart.Accepts(bad));
            check("The app keeps clear of the Maintenance folder",ProtectedInstall.Folder!=MaintenanceInstallation.Folder && System.IO.Path.GetDirectoryName(ProtectedInstall.Folder)==System.IO.Path.GetDirectoryName(MaintenanceInstallation.Folder));
        }
        int turns=3,waits=0;
        check("Undo waits for a running Windows feature change",WindowsTweakHost.Settled(()=>turns-->0,()=>waits++,5) && waits==3);
        waits=0;
        check("Waiting for Windows features ends",!WindowsTweakHost.Settled(()=>true,()=>waits++,5) && waits==5 && WindowsTweakHost.Settled(()=>false,()=>waits++,0) && waits==5);
        check("Administrator step refuses in public builds",Throws<System.Security.SecurityException>(()=>AdminTweaks.Run([items.First(t=>t.Admin)],false)));

        var admin=items.Where(t=>t.Admin).Take(2).Select(t=>t.Key).ToArray();
        check("Administrator arguments round trip",TweakEngine.ParseArguments([TweakEngine.UndoArgument,string.Join(',',admin)]) is { Undo:true } parsed && parsed.Items.Select(t=>t.Key).SequenceEqual(admin));
        foreach(var bad in new string[][] { [],[TweakEngine.ApplyArgument],[TweakEngine.ApplyArgument,""],[TweakEngine.ApplyArgument,"Nope"],["--other",admin[0]],[TweakEngine.ApplyArgument,admin[0]+",Nope"],
            [TweakEngine.ApplyArgument,admin[0]+","+admin[0]],[TweakEngine.ApplyArgument,items.First(t=>!t.Admin).Key],[TweakEngine.ApplyArgument,admin[0],"extra"],[TweakEngine.ApplyArgument,admin[0].ToLowerInvariant()] })
            check("Reject administrator arguments "+string.Join(' ',bad),TweakEngine.ParseArguments(bad)==null);

        foreach(var tweak in items)
        {
            var host=new Host();
            var clean=host.State();
            var plan=TweakEngine.Inspect(host,tweak);
            check("Preview "+tweak.Key,!plan.Undo && plan.Changed>0 && host.Writes==0 && host.State()==clean);
            TweakEngine.Commit(host,plan);
            var undo=TweakEngine.Inspect(host,tweak);
            check("Apply "+tweak.Key,undo.Undo && undo.Changed==undo.Rows.Length && host.State()!=clean);
            check("Undo "+tweak.Key,TweakEngine.Commit(host,undo)==0 && host.State()==clean && host.Receipts.Count==0 && host.Forgotten==0);
            int total=plan.Rows.Length;
            for(int i=0;i<total;i++)
            {
                var refused=new Host { FailAt=i };
                check($"Refused write {tweak.Key} {i}",Throws<UnauthorizedAccessException>(()=>TweakEngine.Commit(refused,TweakEngine.Inspect(refused,tweak))) && refused.State()==clean && refused.Receipts.Count==0);
                var killed=new Host { FailAt=i,Crash=true };
                try { TweakEngine.Commit(killed,TweakEngine.Inspect(killed,tweak)); } catch(OutOfMemoryException) { }
                var recover=TweakEngine.Inspect(killed,tweak);
                bool pending=recover.Undo && killed.Receipts.Count==1;
                TweakEngine.Commit(killed,recover);
                check($"Interrupted write {tweak.Key} {i}",pending && killed.State()==clean && killed.Receipts.Count==0);
            }
        }

        var sample=items.Single(t=>t.Key=="StartupDelay");
        check("Windows knows the drive that Undo saves to",RegistryDisk.DriveFound);
        // The disk refuses: the original stays known, and Undo works later.
        var full=new Host(); var boot=TweakCatalog.Items.First(t=>t.Edits.Any(e=>e.Kind==EditKind.Boot)); var beforeBoot=full.State();
        TweakEngine.Commit(full,TweakEngine.Inspect(full,boot)); full.DiskFull=true;
        bool stillKnown=false; try { TweakEngine.Commit(full,TweakEngine.Inspect(full,boot)); } catch(IOException) { stillKnown=full.Receipts.ContainsKey(boot.Key); }
        full.DiskFull=false;
        check("An Undo that is not on the disk yet keeps its record",stillKnown && TweakEngine.Commit(full,TweakEngine.Inspect(full,boot))==0 && full.State()==beforeBoot && full.Receipts.Count==0 && full.Forgotten==0);
        var drift=new Host();
        TweakEngine.Commit(drift,TweakEngine.Inspect(drift,sample));
        var first=sample.Edits[0];
        drift.Values[(first.Kind,first.Path,first.Name)]="d:7";
        var after=TweakEngine.Inspect(drift,sample);
        check("Undo keeps a value changed elsewhere",after.Changed==1 && TweakEngine.Commit(drift,after)==1 && drift.Read(first.Kind,first.Path,first.Name)=="d:7" &&
            drift.Read(sample.Edits[1].Kind,sample.Edits[1].Path,sample.Edits[1].Name)==null);
        var stale=new Host();
        var old=TweakEngine.Inspect(stale,sample);
        stale.Values[(first.Kind,first.Path,first.Name)]="d:9";
        check("Stale review refused",Throws<InvalidOperationException>(()=>TweakEngine.Commit(stale,old)) && stale.Writes==0);
        var silent=new Host { Ignore=true };
        var tray=new Host { Refill=true };
        var icons=items.Single(t=>t.Key=="TrayShowAll");
        TweakEngine.Commit(tray,TweakEngine.Inspect(tray,icons));
        check("Undo accepts the default Windows writes back",TweakEngine.Commit(tray,TweakEngine.Inspect(tray,icons))==0 && tray.Receipts.Count==0 &&
            tray.Values.Where(v=>v.Key.Item3=="IsPromoted").All(v=>v.Value=="d:0") && !tray.Values.Keys.Any(k=>k.Item3=="SystemTrayChevronVisibility"));
        check("Ignored write reported",Throws<IOException>(()=>TweakEngine.Commit(silent,TweakEngine.Inspect(silent,sample))) && silent.Receipts.Count==0);
        var set=new Host();
        foreach(var edit in sample.Edits) set.Values[(edit.Kind,edit.Path,edit.Name)]=edit.Target!;
        check("Already set stays untouched",TweakEngine.Inspect(set,sample).Already && TweakEngine.Commit(set,TweakEngine.Inspect(set,sample))==0 && set.Writes==0 && set.Receipts.Count==0);
        var manual=items.Single(t=>t.Key=="StorageService");
        var off=new Host();
        off.Values[(EditKind.Service,"StorSvc","Start")]="d:4";
        check("A disabled service is never turned on",TweakEngine.Inspect(off,manual).Already);
        var fax=items.Single(t=>t.Key=="UnusedServices");
        var partial=new Host { Missing=["Fax"] };
        check("Missing services are skipped",TweakEngine.Inspect(partial,fax).Rows.All(r=>r.Path!="Fax") &&
            Throws<InvalidOperationException>(()=>TweakEngine.Inspect(new Host { Missing=[..fax.Edits.Select(e=>e.Path)] },fax)));

        var good=new Host();
        TweakEngine.Commit(good,TweakEngine.Inspect(good,sample));
        var record=System.Text.Encoding.UTF8.GetString(good.Receipts[sample.Key]);
        foreach(var (name,text) in new[] { ("foreign key",record.Replace("StartupDelay\"","MenuDelay\"")),("other value",record.Replace("StartupDelayInMSec","Shell")),("other target",record.Replace("\"To\":\"d:0\"","\"To\":\"d:1\"")),
            ("wide cleanup",System.Text.RegularExpressions.Regex.Replace(record,"\"Created\":\"[^\"]+\"","\"Created\":\"Soft\"")),("truncated",record[..^5]),("extra field",record.Replace("{\"Key\"","{\"Extra\":1,\"Key\"")),("empty","") })
        {
            good.Receipts[sample.Key]=System.Text.Encoding.UTF8.GetBytes(text);
            int before=good.Writes;
            check("Reject altered record: "+name,text!=record && Throws<InvalidDataException>(()=>TweakEngine.Inspect(good,sample)) && good.Writes==before);
        }
        check("Home look switch covers tweaks",items.Where(t=>t.Look).All(t=>t.Group is not ("Telemetry and AI" or "Privacy and search" or "Protection and updates")) &&
            items.Single(t=>t.Key=="AccentTitle").Look && !items.Single(t=>t.Key=="TypingData").Look);
        var medium=TweakCatalog.Preset(GameProfile.Medium);
        check("No level ticks a setting that Undo cannot give back",!TweakCatalog.Preset(GameProfile.Heavy).Any(k=>items.Single(t=>t.Key==k).Detail.Contains("Undo does not",StringComparison.Ordinal)) && optional.ContainsKey("GameBarPolicy"));
        check("Medium leaves game recording on",!medium.Contains("GameRecording") && TweakCatalog.Preset(GameProfile.Heavy).Contains("GameRecording"));
        check("Both recording values belong to one option",items.Where(t=>!t.Admin && t.Edits.Any(e=>e.Name is "GameDVR_Enabled" or "AppCaptureEnabled")).ToArray() is [{ Key:"GameRecording",Edits.Length:2 }]);
        string[] tracking=["TypingData","TypingLearning","Feedback","Telemetry","TelemetryServices","TelemetryTasks","AppTelemetry","ActivityHistory","PowerShellData"];
        check("Medium includes the tracking options "+string.Join(',',tracking.Except(medium)),!tracking.Except(medium).Any());
        int[] sizes=[..new[]{GameProfile.Light,GameProfile.Medium,GameProfile.Heavy}.Select(p=>TweakCatalog.Preset(p).Length)];
        check($"Tweak presets grow {string.Join('/',sizes)} of {items.Length}",sizes[0]>0 && sizes[0]<sizes[1] && sizes[1]<sizes[2]);
        check("Tweak history label",new LoggedChange(DateTimeOffset.UtcNow,ChangeArea.Tweak,"Recall",false).Label()=="Turn off Recall and Click to Do");
    }
}
