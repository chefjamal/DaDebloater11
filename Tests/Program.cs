using System.IO;
using DaDebloater11;
using System.Text.Json;

if (args is ["--interrupt-simulation"])
{
    TransactionTests.Interrupt();
    return;
}

int count = 0;
void Check(string name, bool pass)
{
    if (!pass) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
    count++;
}

var namedDevice = new DriverInfo("Contoso Audio","Contoso","Microsoft","1","Audio");
Check("Named drivers survive generic filtering and deduplication",
    PcDisplay.Drivers([namedDevice,namedDevice,namedDevice with { Device="Generic Monitor" },
        namedDevice with { Device="USB Composite Device" }]).SequenceEqual([namedDevice]));
Check("Named models survive placeholder manufacturers",
    PcDisplay.Specs([new("Device","System Manufacturer · Model A"),new("Motherboard","To be filled by OEM · Default string"),
        new("Audio","(Generic USB Audio) · USB Audio Device"),new("Physical memory","33% used"),new("CPU · 750 ms sample","50% busy"),new("Memory capacity","32 GiB")])
        .Select(x=>x.Value).SequenceEqual(["Model A","32 GiB"]));

Check("Plugged-in things need a product name",
    new[]{"USB Receiver","HID-compliant mouse","2.4G Wireless Receiver","Generic PnP Monitor","USB Optical Mouse","Microsoft Print to PDF","OneNote (Desktop)","046D:C539","","USB Audio Device","HD Webcam"}.All(n=>!Peripherals.Named(n)) &&
    new[]{"Contoso G5 Mouse","Contoso Ultra 27","Realtek(R) Audio","Xbox 360 Controller for Windows"}.All(Peripherals.Named));
Check("Plugged-in things are listed once, under what they are",
    Peripherals.Shown([new(PeripheralKind.Bluetooth,"Contoso Buds"),new(PeripheralKind.Speaker,"Contoso Buds"),new(PeripheralKind.Mouse,"Contoso M1"),new(PeripheralKind.Mouse,"CONTOSO M1"),new(PeripheralKind.Keyboard,"USB Keyboard"),
        new(PeripheralKind.Monitor,"Contoso Ultra"),new(PeripheralKind.Speaker,"2 - Contoso Ultra")])
        .Select(p=>p.Kind).SequenceEqual([PeripheralKind.Monitor,PeripheralKind.Mouse,PeripheralKind.Speaker]) && Peripherals.Decide("Contoso Keyboard K2",PeripheralKind.Mouse)==PeripheralKind.Keyboard &&
    PcDisplay.Specs([new("Monitor","Contoso Ultra 27")]).Single().Label=="Monitor");

void Reject(string name, string json)
{
    try { Planner.Parse(json); }
    catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
    {
        Check(name,true);
        return;
    }
    throw new Exception(name);
}

var host = new Snapshot(26300,"26H2","Professional",true,"X64",false,85,91,5,4,[]);
PreferenceTests.Run(Check);
DriverTests.Run(Check);
RoadmapTests.Run(Check);
var date = new DateOnly(2026,12,19);
var catalog = Planner.Preview(host,true).Select(d => d.Rule).ToArray();
string Encode(params Rule[] rules) => JsonSerializer.Serialize(rules,
    new JsonSerializerOptions {Converters = {new System.Text.Json.Serialization.JsonStringEnumConverter()}});
var json = Encode(catalog);
var rules = Planner.Parse(json);
Decision[] Plan(Snapshot s,bool expert = true) => Planner.Evaluate(s,expert,rules,date);
var first = rules[0];
var second = rules[1];
Check("Catalog inventory",rules.Length == 4 && rules.Select(r => r.Id).Distinct().Count() == 4);
Check("Review thresholds", Plan(host).All(d => d.Status == Outcome.Review));
Check("Expert disabled",Plan(host,false).Length == 3 && Plan(host,false).All(d => d.Rule.Id != Probe.Cpu));
Check("Deterministic dry run",Plan(host).SequenceEqual(Plan(host)));
Check("No execution",rules.All(r => r.Apply == "Unavailable" && r.Privilege == "User" && !r.Reboot));
Check("Missing data",Plan(host with { Cpu=null, Startup=null, MemoryUsed=null, FreePercent=null }).All(d => d.Status == Outcome.Skipped));
Check("Invalid values",Plan(host with { Cpu=double.NaN, Startup=-1, MemoryUsed=104, FreePercent=-1 }).All(d => d.Status == Outcome.Skipped));
Check("Under thresholds",Plan(host with { Cpu=79, Startup=0, MemoryUsed=89, FreePercent=10 }).All(d => d.Status == Outcome.Clear));
foreach (var (name,s) in new[] {
    ("Unknown build",host with { Build=99999 }), ("Mismatched release",host with { Release="25H2" }),
    ("Server",host with { Client=false }), ("ARM",host with { Architecture="Arm64" }),
    ("Managed",host with { Managed=true }), ("Management unknown",host with { Managed=null }),
    ("Unsupported edition",host with { Edition="Unknown" }), ("Expired Pro",host with { Build=26100, Release="24H2" }) })
    Check(name, Plan(s).All(d => d.Status == Outcome.Skipped));
Check("Enterprise lifecycle",Planner.Supported(host with { Build=26100, Release="24H2", Edition="Enterprise" },date));
Check("Support expiry",!Planner.Supported(host,new(2028,10,11)));
Reject("Unknown operation",json.Replace("\"Startup\"","\"Launch\""));
Reject("Privilege",Encode(first with {Privilege="Administrator"}));
Reject("Command strings",Encode(first with {Apply="cmd.exe /c anything"}));
Reject("Path injection",json.Replace("\"Id\":","\"Path\":\"../invalid\",\"Id\":"));
Reject("Duplicate property",json.Replace("\"Id\":","\"Id\":\"Cpu\",\"Id\":"));
Reject("Missing fields","[{}]");
Reject("Duplicate ids",Encode(first,first));
Reject("Untrusted link",Encode(first with {Evidence="file:///C:/bad"}));
Reject("Expert downgrade",Encode(rules.Single(r => r.Id==Probe.Cpu) with {Risk="Low"}));
Reject("Unknown prerequisite",Encode(first with {Dependencies=[second.Id]}));
Reject("Cycle",Encode(first with {Dependencies=[second.Id]},second with {Dependencies=[first.Id]}));
var dep = Planner.Parse(Encode(second with {Dependencies=[first.Id]},first));
Check("Prerequisite order and missing sample", Planner.Evaluate(host with {Startup=null},true,dep,date).Last().Reason=="Missing prerequisite");
var conflict = Planner.Parse(Encode(first with {Conflicts=[second.Id]},second));
Check("Symmetric conflict",Planner.Evaluate(host,true,conflict,date).Last().Reason=="Conflicting review");
Check("Empty Entra result",WindowsScanner.Enrollment("False",1,false,0,false)==false);
Check("Failed Entra probe",WindowsScanner.Enrollment("False",-1,false,0,false)==null);
Check("MDM enrolled",WindowsScanner.Enrollment("False",1,false,0,true)==true);
Check("Entra joined",WindowsScanner.Enrollment("False",0,true,0,false)==true);
if (args.Contains("--scan"))
{
    var scanner = new WindowsScanner();
    try { await scanner.ScanAsync(new(true)); throw new Exception("Cancellation"); }
    catch (OperationCanceledException) { Check("Cancellation", true); }
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
    var scan = await scanner.ScanAsync(timeout.Token).WaitAsync(timeout.Token);
    foreach (var fact in scan.Facts)
        Console.WriteLine($"{fact.Label} = {(fact.Value == "Unavailable" ? "Unavailable" : "Read")}");
    Check("Windows scan",scan.Build == Environment.OSVersion.Version.Build && scan.MemoryUsed is >= 0 and <= 100);
    Check("Windows dry run", Planner.Preview(scan,true).Length == 4);
    var apps = scan.Apps ?? throw new Exception("Unavailable application inventory");
    var findings = Debloat.Analyze(scan,DateOnly.FromDateTime(DateTime.Today));
    foreach (var group in findings.GroupBy(x => (x.App.Source,x.Status)))
        Console.WriteLine($"{group.Key} {group.Count()}");
    foreach (var group in findings.Where(f=>f.App.Source==Source.Package).GroupBy(x=>x.App.State))
        Console.WriteLine($"State {group.Key} {group.Count()}");
    foreach (var message in apps.Notices) Console.WriteLine(message);
    Check("Current-user inventory",apps.Entries.Any(x => x.Source == Source.Package));
    Check("Desktop inventory",apps.Entries.Any(x => x.Source == Source.Desktop));
    Check("Inventory projection",apps.Entries.Length == findings.Length);
    Check("Package dependencies",apps.Entries.Any(x => !x.Dependencies.IsDefaultOrEmpty));
    Check("Live app dry run",Debloat.Preview(scan,findings.Where(x => x.Selectable).Select(x => x.App.Identity),
        DateOnly.FromDateTime(DateTime.Today)).Length == findings.Count(x => x.Selectable));
    var removable=await DaDebloater11.Maintenance.Platform.Removable(timeout.Token);
    Check("Read-only Appx eligibility",removable.Length>0 && removable.All(id=>id.Contains('_')));
    using var measurements=new CancellationTokenSource(TimeSpan.FromSeconds(60));
    var gaming=await scanner.InspectAsync(measurements.Token);
    Console.WriteLine($"Gaming · display {gaming.Hertz} Hz · CPU classes {gaming.CoreClasses} · driver {gaming.Drivers!=null} · cache {gaming.Caches!=null} · boot {gaming.BootSeconds!=null}");
    Check("Graphics and CPU probes",gaming.Drivers!=null && gaming.CoreClasses>0);
    var sample=await scanner.MeasureAsync(3,null,measurements.Token);
    Console.WriteLine($"Sample · CPU {sample.Mean(x=>x.Cpu):F1} · disk {sample.Mean(x=>x.DiskMiBs):F2} · queue {sample.Mean(x=>x.Queue):F2} · commit {sample.Mean(x=>x.CommitPercent):F1}");
    Check("Live resource sample",sample.Readings.Length==3 && sample.Readings.All(x=>x.AvailableGiB>0 && x.ProcessCount>0));
    var hardware=await Task.Run(WindowsScanner.DriverDevices).WaitAsync(measurements.Token);
    var driverRows=DriverReview.Build(hardware.Devices,null,hardware.Board,DateOnly.FromDateTime(DateTime.Today));
    foreach (var group in driverRows.GroupBy(r=>(r.Part,r.State))) Console.WriteLine($"Drivers · {group.Key} {group.Count()}");
    if (args.Contains("--drivers"))
        foreach (var row in driverRows) Console.WriteLine($"  {row.PartLabel} · {row.StateLabel} · {row.Name} · {row.Current} · {row.Source?.Tool}");
    Check("Local driver inventory",!hardware.Partial && driverRows.Any(r=>r.Part==HardwarePart.Graphics) && driverRows.Any(r=>r.Part==HardwarePart.Processor));
    Check("Live counter validity",sample.Readings.All(x=>x.Cpu is null or >=0 and <=100 && x.CommitPercent is null or >=0 and <=100 && x.DiskMiBs is null or >=0));
}
var vm = new Dashboard(new Fake(host));
await vm.Scan();
Check("Hide clear checks by default",vm.Visible.All(d=>d.Status!=Outcome.Clear));
vm.ShowClear = true;
Check("Beginner default",vm.Visible.Count()==2 && vm.Visible.All(d=>d.Rule.Id!=Probe.Memory));
Check("Standard reviews only",vm.Plan.All(d=>d.Rule.Id!=Probe.Cpu));
vm.Filter="sign-in";
Check("Text search",vm.Visible.Single().Rule.Id==Probe.Startup);
vm.Category="Gaming";
Check("Category filter",!vm.Visible.Any());
var broken = new Dashboard(new Fake(null));
await broken.Scan();
Check("Scanner failure",broken.Ready && broken.Plan.Length==0 && broken.Status.Contains("failed"));
AppTests.Run(Check,host);
await CompatibilityTests.Run(Check,host);
await BenchmarkTests.Run(Check);
await WorkloadTests.Run(Check,args.Contains("--scan"));
if(args.Contains("--presentmon-fixtures"))
{
    foreach(var (suffix,rows,fps) in new[]{("",197,41.0072214549616),("_v1",199,40.8583614922385),("_v2",197,41.0075005840967)})
    {
        var data=ReportFiles.ReadCapture(Path.GetFullPath($"artifacts/pm0{suffix}.csv"),default);
        var streams=FrameAnalysis.Streams(data);
        var selection=streams.Single(s=>s.Stream.Pid=="1268");
        var stats=FrameAnalysis.Import(data,default,selection.Stream);
        Check($"PresentMon reference {suffix}",streams.Length>1 && stats.Count==rows && Math.Abs(stats.AverageFps-fps)<1e-8);
    }
}
await CheckupTests.Run(Check,host,args.Contains("--scan"));
TweakTests.Run(Check);
await MaintenanceTests.Run(Check,host);
TransactionTests.Run(Check);
if (args.Contains("--ui")) Check("WPF navigation and review",Smoke.Run());
Console.WriteLine($"{count} checks passed.");

sealed class Fake(Snapshot? sample) : IScanner
{
    public Task<Snapshot> ScanAsync(CancellationToken cancellation) =>
        Task.FromResult(sample ?? throw new IOException());
}
