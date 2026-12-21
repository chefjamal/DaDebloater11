using System.Collections.Immutable;
using System.Globalization;
using System.IO;

namespace DaDebloater11;

public sealed record DriverInventory(ImmutableArray<HardwareDevice> Devices,string Board,bool Partial);

public sealed partial class WindowsScanner
{
    static DateOnly? CimDate(object? value) =>
        value?.ToString() is { Length: >=8 } s && DateOnly.TryParseExact(s[..8],"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)
            ? d : null;

    // Local, read-only. Only fixed WMI classes and columns are queried.
    public static DriverInventory DriverDevices()
    {
        var devices=new List<HardwareDevice>();
        bool partial=false;
        string board="";
        try
        {
            dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
            dynamic service=locator.ConnectServer(".",@"root\cimv2");
            string Field(dynamic row,string name,string fallback="")
            {
                object? value=Try<object?>(()=>row.Properties_.Item(name).Value);
                return AppInventory.Clean(value?.ToString(),fallback);
            }
            var disks=new Dictionary<string,(string Model,string Firmware)>(StringComparer.OrdinalIgnoreCase);
            foreach (dynamic row in service.ExecQuery("SELECT PNPDeviceID,Model,FirmwareRevision FROM Win32_DiskDrive"))
            {
                string id=Field(row,"PNPDeviceID");
                if (id.Length>0) disks[id]=(Field(row,"Model"),Field(row,"FirmwareRevision"));
            }
            var problems=new Dictionary<string,(string Name,string Class,string Maker,int Code)>(StringComparer.OrdinalIgnoreCase);
            foreach (dynamic row in service.ExecQuery("SELECT DeviceID,Name,PNPClass,Manufacturer,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode<>0"))
            {
                if (problems.Count>=512) { partial=true; break; }
                int.TryParse(Field(row,"ConfigManagerErrorCode"),out int code);
                problems[Field(row,"DeviceID")]=(Field(row,"Name","Unknown device"),Field(row,"PNPClass"),Field(row,"Manufacturer"),code);
            }
            int count=0;
            foreach (dynamic row in service.ExecQuery("SELECT DeviceID,DeviceName,Manufacturer,DriverProviderName,DriverVersion,DriverDate,DeviceClass FROM Win32_PnPSignedDriver"))
            {
                if (++count>4096) { partial=true; break; }
                if (DriverReview.Classify(Field(row,"DeviceClass")) is not HardwarePart part) continue;
                string id=Field(row,"DeviceID");
                int problem=problems.Remove(id,out var issue) ? issue.Code : 0;
                var disk=disks.GetValueOrDefault(id);
                var device=new HardwareDevice(part,disk.Model is {Length:>0} model ? model : Field(row,"DeviceName","Unknown device"),Field(row,"Manufacturer"),
                    Field(row,"DriverProviderName"),Field(row,"DriverVersion"),CimDate(Try<object?>(()=>row.Properties_.Item("DriverDate").Value)),
                    problem,id,disk.Firmware ?? "");
                if (DriverReview.Relevant(device)) devices.Add(device);
            }
            foreach (var (id,issue) in problems)
                devices.Add(new(DriverReview.Classify(issue.Class) ?? HardwarePart.Chipset,issue.Name,issue.Maker,"","",null,issue.Code,id));
            foreach (dynamic row in service.ExecQuery("SELECT Name,Manufacturer FROM Win32_Processor"))
            {
                devices.Add(new(HardwarePart.Processor,Field(row,"Name","Processor"),Field(row,"Manufacturer"),"Microsoft","",null));
                break;
            }
            foreach (dynamic row in service.ExecQuery("SELECT Manufacturer,Product FROM Win32_BaseBoard"))
            { board=$"{Field(row,"Manufacturer")} {Field(row,"Product")}".Trim(); break; }
            string system="";
            foreach (dynamic row in service.ExecQuery("SELECT Manufacturer,Model FROM Win32_ComputerSystem"))
            { system=Field(row,"Manufacturer"); break; }
            // Prebuilt PCs get firmware and drivers from the PC maker rather than the board maker.
            if (DriverReview.Vendor(system) is "Dell" or "HP" or "Lenovo" or "ASUS" or "MSI") board=system+" "+board;
            foreach (dynamic row in service.ExecQuery("SELECT Manufacturer,SMBIOSBIOSVersion,ReleaseDate FROM Win32_BIOS"))
            {
                devices.Add(new(HardwarePart.Firmware,board.Length>0 ? board : "System firmware",Field(row,"Manufacturer"),"",
                    Field(row,"SMBIOSBIOSVersion"),CimDate(Try<object?>(()=>row.Properties_.Item("ReleaseDate").Value))));
                break;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { partial=true; }
        return new([..DriverReview.Condense(devices)],board,partial || devices.Count==0);
    }

    // Contacts Windows Update (Microsoft or the organization's update server). Call only after consent.
    public static ImmutableArray<OfferedDriver> DriverOffers(CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        dynamic session=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session",true)!)!;
        session.ClientApplicationID="DaDebloater11 driver review";
        dynamic search=session.CreateUpdateSearcher();
        search.CanAutomaticallyUpgradeService=false;
        if ((bool)search.CanAutomaticallyUpgradeService) throw new InvalidOperationException();
        dynamic found=search.Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
        stop.ThrowIfCancellationRequested();
        int total=(int)found.Updates.Count;
        DriverReview.ValidateSearch((int)found.ResultCode,total);
        var offers=ImmutableArray.CreateBuilder<OfferedDriver>();
        for (int i=0;i<total;i++)
        {
            stop.ThrowIfCancellationRequested();
            dynamic u=found.Updates.Item(i);
            string Text(Func<object?> read)=>AppInventory.Clean(Try(read)?.ToString(),"");
            DateOnly? date=Try<object?>(()=>u.DriverVerDate) is DateTime when ? DateOnly.FromDateTime(when) : null;
            var offer=new OfferedDriver(Text(()=>u.Title),Text(()=>u.DriverHardwareID),Text(()=>u.DriverModel),Text(()=>u.DriverManufacturer),date);
            if (offer.HardwareId.Length==0 && offer.Model.Length==0) throw new InvalidDataException("Unidentified driver offer.");
            offers.Add(offer);
        }
        return offers.ToImmutable();
    }
}
