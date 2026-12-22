using DaDebloater11;

internal static class DriverTests
{
    public static void Run(Action<string,bool> check)
    {
        var today=new DateOnly(2026,12,21);
        HardwareDevice Gpu(string provider="NVIDIA",DateOnly? date=null)=>new(HardwarePart.Graphics,"NVIDIA GeForce RTX 4070","NVIDIA",provider,
            "32.0.15.6094",date ?? new(2026,10,1),0,@"PCI\VEN_10DE&DEV_2786&SUBSYS_51111462&REV_A1\4&1C2B3D4E&0&0008");

        check("Driver vendor from manufacturer names",DriverReview.Vendor("Advanced Micro Devices, Inc.")=="AMD" &&
            DriverReview.Vendor("NVIDIA")=="NVIDIA" && DriverReview.Vendor("Intel Corporation")=="Intel" &&
            DriverReview.Vendor("Micro-Star International Co., Ltd.")=="MSI" && DriverReview.Vendor("ASUSTeK COMPUTER INC.")=="ASUS");
        check("Driver vendor from drive models",DriverReview.Vendor("Samsung SSD 980 PRO 1TB")=="Samsung" &&
            DriverReview.Vendor("WDC WDS100T2B0C")=="WD" && DriverReview.Vendor("CT1000P3SSD8")=="Crucial" &&
            DriverReview.Vendor("KINGSTON SNV2S1000G")=="Kingston" && DriverReview.Vendor("ST2000DM008-2FR102")=="Seagate");
        check("Unknown vendor gets no link",DriverReview.Vendor("Contoso Widget")==null && DriverReview.Vendor("Strontium")==null);
        check("Only fixed HTTPS vendor pages",DriverReview.AllSources.All(s=>s.Url.StartsWith("https://",StringComparison.Ordinal) &&
            Uri.TryCreate(s.Url,UriKind.Absolute,out var u) && u.Query.Length==0));
        check("Driver classes map to hardware parts",DriverReview.Classify("Display")==HardwarePart.Graphics &&
            DriverReview.Classify("SCSIAdapter")==HardwarePart.Storage && DriverReview.Classify("Net")==HardwarePart.Network &&
            DriverReview.Classify("Printer")==null && DriverReview.Classify("Processor")==null);

        var offer=new OfferedDriver("NVIDIA - Display - 32.0.15.6600",@"PCI\VEN_10DE&DEV_2786&SUBSYS_51111462","","NVIDIA",new(2026,12,1));
        check("Windows Update offer matches hardware ID prefix",DriverReview.Applies(offer,Gpu()));
        check("Partial hardware ID does not match",!DriverReview.Applies(offer with { HardwareId=@"PCI\VEN_10DE&DEV_27" },Gpu()));

        var board="Micro-Star International Co., Ltd. MAG B650";
        var offered=DriverReview.Build([Gpu()],[offer],board,today).Single();
        check("Offered driver needs attention",offered.State==DriverState.UpdateOffered && offered.Source?.Vendor=="NVIDIA");
        check("Unchecked current driver",DriverReview.Build([Gpu()],null,board,today).Single().State==DriverState.NotChecked);
        check("Checked current driver",DriverReview.Build([Gpu()],[],board,today).Single().State==DriverState.Current);
        check("Old GPU driver points to the maker",DriverReview.Build([Gpu(date:new(2025,6,1))],[],board,today).Single().State==DriverState.Aging);
        check("Basic display driver is generic",DriverReview.Build([Gpu("Microsoft") with { Name="Microsoft Basic Display Adapter",Manufacturer="(Standard display types)" }],
            [],board,today).Single() is { State: DriverState.Generic, Source.Vendor: "MSI" });
        var missing=new HardwareDevice(HardwarePart.Network,"Ethernet Controller","","","",null,28,@"PCI\VEN_8086&DEV_15F3\1");
        var rows=DriverReview.Build([Gpu(),missing],[],board,today);
        check("Missing driver sorts first",rows[0].State==DriverState.Missing && rows[0].Advice.Contains("no driver"));
        var orphan=DriverReview.Build([],[offer with { HardwareId=@"USB\VID_1234",Model="Widget",Manufacturer="Contoso" }],board,today).Single();
        check("Unmatched offer still listed",orphan.State==DriverState.UpdateOffered && orphan.Source==null);
        var bios=new HardwareDevice(HardwarePart.Firmware,board,"American Megatrends","","7E26v1A",new(2024,3,1));
        check("BIOS uses the board maker",DriverReview.Build([bios],[],board,today).Single().Source?.Vendor=="MSI");
        check("Our apps are three fixed GitHub entries",OurApps.Items.Select(a=>a.Page).SequenceEqual(new[]{
            "https://github.com/idahas/clearscan","https://github.com/idahas/claude-usage-widget","https://github.com/chefjamal/game-focus-dimmer"}));
        check("Our app links stay inside their own repository",OurApps.Items.All(a=>a.Url.StartsWith(a.Page,StringComparison.Ordinal) &&
            Uri.TryCreate(a.Url,UriKind.Absolute,out var link) && link.Scheme=="https" && link.Host=="github.com" && link.IsDefaultPort &&
            link.UserInfo.Length==0 && link.Query.Length==0 && OurApps.Allows(a.Url) && OurApps.Allows(a.Page)));
        check("Our app downloads are pinned with a digest",OurApps.Items.Where(a=>a.Version.Length>0).All(a=>a.Url.Contains(a.Version,StringComparison.Ordinal) &&
            a.Digest.Length==64 && a.Digest.All(char.IsAsciiHexDigitLower) && !a.Url.Contains("/main/",StringComparison.Ordinal) && !a.Url.Contains("latest",StringComparison.Ordinal)) &&
            OurApps.Items.Count(a=>a.Version.Length>0)==2);
        foreach(var bad in new[]{null,"","https://github.com/idahas/clearscan/","https://github.com/idahas/other","http://github.com/idahas/clearscan","file:///C:/ClearScan.exe"})
            check($"Unknown app link refused {bad}",!OurApps.Allows(bad));
        var ssd=new HardwareDevice(HardwarePart.Storage,"Samsung SSD 990 PRO 2TB","(Standard disk drives)","Microsoft","10.0.26300.1",
            new(2006,6,21),0,@"SCSI\DISK&VEN_NVME\5",Firmware:"4B2QJXD7");
        check("SSD firmware points to the drive tool",DriverReview.Relevant(ssd) &&
            DriverReview.Build([ssd],[],board,today).Single() is { Source.Tool: "Samsung Magician" } row && row.Current.Contains("4B2QJXD7"));

        check("Inbox driver date is not aging",DriverReview.Build([ssd with { Firmware="" }],[],board,today).Single().State==DriverState.Current);
        check("Drive without a known maker gets no board link",DriverReview.Build([ssd with { Name="Generic NVMe" }],[],board,today).Single().Source==null);
        HardwareDevice Chip(string name,string id)=>new(HardwarePart.Chipset,name,"Intel Corporation","Intel","10.1.1.44",new(2023,1,1),0,id);
        var chips=DriverReview.Condense([Chip("PCI Express Root Port","1"),Chip("SMBus","2"),Chip("SPI","3")]).ToArray();
        check("Chipset devices keep their own hardware IDs",chips.Length==3 && DriverReview.Condense([..chips,chips[0]]).Count()==3);
        check("Distinct chipset versions retained",DriverReview.Condense([chips[0],chips[0] with {Version="11"}]).Count()==2);
        check("Partial inventory cannot prove current",DriverReview.Build([Gpu()],[],board,today,true).Single().State==DriverState.NotChecked);
        check("Model cannot override a conflicting ID",!DriverReview.Applies(offer with {HardwareId="OTHER",Model=Gpu().Name},Gpu()));
        foreach (var (result,count,valid) in new[]{(2,0,true),(2,256,true),(2,257,false),(2,-1,false),(3,2,false),(4,0,false)})
        {
            bool accepted=true;
            try { DriverReview.ValidateSearch(result,count); } catch(System.IO.InvalidDataException) { accepted=false; }
            check($"Driver search status {result} and count {count}",valid==accepted);
        }
        check("Virtual adapters are hidden",!DriverReview.Relevant(new(HardwarePart.Network,"WAN Miniport (IP)","Microsoft","Microsoft","",null)) &&
            !DriverReview.Relevant(new(HardwarePart.Audio,"High Definition Audio Device","Microsoft","Microsoft","",null)) &&
            DriverReview.Relevant(new(HardwarePart.Audio,"Realtek USB Audio","Realtek","Realtek","",null)));
    }
}
