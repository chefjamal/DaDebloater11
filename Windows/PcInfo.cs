using System.Collections.Immutable;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    public static PcDetails DeviceInfo()
    {
        List<Fact> specs=[];
        var drivers=ImmutableArray.CreateBuilder<DriverInfo>();
        bool partial=false;
        void Add(string name,string? value)=>specs.Add(new(name,value??"Unavailable"));
        Add("Motherboard",Query("Win32_BaseBoard","Manufacturer,Product"));
        Add("BIOS",Query("Win32_BIOS","Manufacturer,SMBIOSBIOSVersion"));
        Add("Memory · maker / module / MT/s",Query("Win32_PhysicalMemory","Manufacturer,PartNumber,ConfiguredClockSpeed"));
        Add("Graphics · resolution / Hz",Query("Win32_VideoController","Name,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate"));
        Add("Audio",Query("Win32_SoundDevice","Manufacturer,Name"));
        Add("Physical network adapters",Query("Win32_NetworkAdapter WHERE PhysicalAdapter=True","Manufacturer,Name"));
        try
        {
            dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
            dynamic service=locator.ConnectServer(".",@"root\cimv2");
            foreach (dynamic row in service.ExecQuery("SELECT DeviceName,Manufacturer,DriverProviderName,DriverVersion,DeviceClass FROM Win32_PnPSignedDriver"))
            {
                if (drivers.Count>=4096) { partial=true; break; }
                string Field(string name)
                {
                    object? value=Try<object?>(()=>row.Properties_.Item(name).Value);
                    return AppInventory.Clean(value?.ToString(),"Unavailable");
                }
                drivers.Add(new(Field("DeviceName"),Field("Manufacturer"),Field("DriverProviderName"),Field("DriverVersion"),Field("DeviceClass")));
            }
            foreach (dynamic row in service.ExecQuery("SELECT Model,Size FROM Win32_DiskDrive"))
            {
                string model=AppInventory.Clean(((object?)row.Properties_.Item("Model").Value)?.ToString());
                Add("Drive",ulong.TryParse(((object?)row.Properties_.Item("Size").Value)?.ToString(),out var size) ? $"{model}  ·  {size/1073741824d:F1} GiB" : model);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { partial=true; }
        foreach (var thing in PeripheralScan.Read()) Add(Peripherals.Label(thing.Kind),thing.Note.Length>0 ? thing.Name+" · "+thing.Note : thing.Name);
        Add("Missing drivers",Query("Win32_PnPEntity WHERE ConfigManagerErrorCode=28","Name"));
        return new([..specs],[..drivers.OrderBy(d=>d.Class).ThenBy(d=>d.Device)],partial || drivers.Count==0);
    }

    [DllImport("powrprof.dll")] static extern uint PowerEnumerate(nint root,nint scheme,nint subgroup,uint access,uint index,out Guid id,ref uint length);
    [DllImport("powrprof.dll")] static extern uint PowerReadFriendlyName(nint root,in Guid scheme,nint subgroup,nint setting,[Out] byte[] name,ref uint length);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(nint root,in Guid scheme);
    [DllImport("powrprof.dll")] static extern uint PowerDuplicateScheme(nint root,in Guid source,ref nint target);
    [DllImport("powrprof.dll")] static extern byte GetPwrCapabilities([Out] byte[] capabilities);
    public static Guid CurrentPlan()
    {
        if (PowerGetActiveScheme(0,out var ptr)!=0 || ptr==0) throw new IOException();
        try { return Marshal.PtrToStructure<Guid>(ptr); }
        finally { LocalFree(ptr); }
    }
    public static List<PlanInfo> Plans()
    {
        List<PlanInfo> plans=[];
        for (uint index=0;index<256;index++)
        {
            uint length=16;
            var status=PowerEnumerate(0,0,0,16,index,out var id,ref length);
            if (status==259) return plans;
            if (status!=0 || length!=16 || id==Guid.Empty) throw new IOException();
            byte[] data=new byte[2048];
            length=(uint)data.Length;
            var name=PowerReadFriendlyName(0,id,0,0,data,ref length)==0 && length<=data.Length
                ? AppInventory.Clean(Encoding.Unicode.GetString(data,0,(int)length),id.ToString()) : id.ToString();
            plans.Add(new(id,name));
        }
        throw new IOException();
    }
    internal static void ActivatePlan(Guid id)
    {
        if (PowerSetActiveScheme(0,id)!=0) throw new IOException();
    }
    public static bool HasBattery()=>GetSystemPowerStatus(out var state) && state.Flags is not (128 or 255);
    public static bool CanCreateUltimate()
    {
        var caps=new byte[128];
        if (!GetSystemPowerStatus(out var power) || GetPwrCapabilities(caps)==0) return false;
        return PerformancePlans.CanCreate(Query("Win32_ComputerSystem","PCSystemType")=="1",power.Ac==1,
            power.Flags==128,caps[20]!=0,Plans().Any(p=>p.Id==PerformancePlans.Ultimate ||
            p.Name.Equals("Ultimate Performance",StringComparison.OrdinalIgnoreCase)));
    }
    internal static Guid CreateUltimate()
    {
        if (!CanCreateUltimate()) throw new InvalidOperationException();
        nint ptr=0;
        if (PowerDuplicateScheme(0,PerformancePlans.Ultimate,ref ptr)!=0 || ptr==0) throw new IOException();
        try { return Marshal.PtrToStructure<Guid>(ptr); }
        finally { LocalFree(ptr); }
    }
}

public static partial class PersonalSettings
{
    sealed class PlanHost : IPlanHost
    {
        public Guid Current()=>WindowsScanner.CurrentPlan();
        public bool Exists(Guid id)=>WindowsScanner.Plans().Any(p=>p.Id==id);
        public PlanChange? Saved()=>SavedPower;
        public void Save(PlanChange? change)=>SaveShell("Power",change==null ? null : JsonSerializer.SerializeToUtf8Bytes(change));
        public void Activate(Guid id)=>WindowsScanner.ActivatePlan(id);
    }
    public static PlanChange? SavedPower=>ShellReceipt("Power") is byte[] data ?
        JsonSerializer.Deserialize<PlanChange>(data) ?? throw new InvalidDataException() : null;
    public static void ChangePlan(PlanChange change,bool undo)=>Locked(_=>PerformancePlans.Commit(new PlanHost(),change,undo));
    public static Guid? UltimateCopy=>ShellReceipt("Ultimate") is byte[] data ? new Guid(data) : null;
    public static void CreateUltimatePlan()=>Locked(_=>
    {
        if (UltimateCopy is Guid id && WindowsScanner.Plans().Any(p=>p.Id==id)) throw new InvalidOperationException();
        var copy=WindowsScanner.CreateUltimate();
        if (copy==Guid.Empty || !WindowsScanner.Plans().Any(p=>p.Id==copy)) throw new IOException();
        SaveShell("Ultimate",copy.ToByteArray());
    });
}
