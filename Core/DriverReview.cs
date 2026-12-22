using System.Collections.Immutable;

namespace DaDebloater11;

// Read-only driver review. Device strings are untrusted display data: they choose a row from the
// fixed source table below and never become a URL, path or command.
public enum HardwarePart { Graphics, Processor, Chipset, Storage, Network, Audio, Bluetooth, Firmware }
public enum DriverState { Missing, Generic, UpdateOffered, Aging, NotChecked, Current }

public sealed record HardwareDevice(HardwarePart Part,string Name,string Manufacturer,string Provider,string Version,
    DateOnly? Date,int Problem=0,string DeviceId="",string Firmware="");
public sealed record OfferedDriver(string Title,string HardwareId,string Model,string Manufacturer,DateOnly? Date);
public sealed record DriverSource(string Vendor,string Tool,string Url);
public sealed record DriverRow(HardwarePart Part,string Name,string Current,DriverState State,string Advice,DriverSource? Source)
{
    public string PartLabel => DriverReview.Label(Part);
    public string StateLabel => DriverReview.Label(State);
    public bool HasSource => Source!=null;
}

public static class DriverReview
{
    // Official vendor pages only. Append entries after review; never build a URL from device data.
    static readonly ImmutableDictionary<string,DriverSource> Sources=new Dictionary<string,DriverSource>
    {
        ["NVIDIA"]=new("NVIDIA","NVIDIA app","https://www.nvidia.com/en-us/software/nvidia-app/"),
        ["AMD"]=new("AMD","AMD Software","https://www.amd.com/en/support/download/drivers.html"),
        ["Intel"]=new("Intel","Intel Driver & Support Assistant","https://www.intel.com/content/www/us/en/support/detect.html"),
        ["Samsung"]=new("Samsung","Samsung Magician","https://semiconductor.samsung.com/consumer-storage/support/tools/"),
        ["WD"]=new("Western Digital","WD Dashboard","https://www.westerndigital.com/support"),
        ["Crucial"]=new("Crucial","Crucial Storage Executive","https://www.crucial.com/support/storage-executive"),
        ["Kingston"]=new("Kingston","Kingston SSD Manager","https://www.kingston.com/en/support/technical/ssdmanager"),
        ["Seagate"]=new("Seagate","Seagate support downloads","https://www.seagate.com/support/downloads/"),
        ["ASUS"]=new("ASUS","ASUS Download Center","https://www.asus.com/support/download-center/"),
        ["MSI"]=new("MSI","MSI support downloads","https://www.msi.com/support/download"),
        ["Gigabyte"]=new("Gigabyte","Gigabyte support","https://www.gigabyte.com/Support"),
        ["ASRock"]=new("ASRock","ASRock support","https://www.asrock.com/support/index.asp"),
        ["Dell"]=new("Dell","Dell Support","https://www.dell.com/support/home/"),
        ["HP"]=new("HP","HP drivers","https://support.hp.com/drivers"),
        ["Lenovo"]=new("Lenovo","Lenovo Support","https://support.lenovo.com/"),
    }.ToImmutableDictionary();

    public static IEnumerable<DriverSource> AllSources => Sources.Values;

    public static string? Vendor(string text)
    {
        static bool Has(string s,string word)=>s.Contains(word,StringComparison.OrdinalIgnoreCase);
        static bool Starts(string s,string word)=>s.StartsWith(word,StringComparison.OrdinalIgnoreCase);
        var s=text.Trim();
        if (Has(s,"NVIDIA")) return "NVIDIA";
        if (Has(s,"Advanced Micro Devices") || Has(s,"AMD ") || Starts(s,"AMD") || Has(s,"Radeon") || Has(s,"ATI Technologies")) return "AMD";
        if (Has(s,"Intel")) return "Intel";
        if (Has(s,"Samsung")) return "Samsung";
        if (Has(s,"Western Digital") || Starts(s,"WDC ") || Starts(s,"WD ") || Has(s,"SanDisk")) return "WD";
        if (Has(s,"Crucial") || Has(s,"Micron") || Starts(s,"CT") && s.Length>2 && char.IsDigit(s[2])) return "Crucial";
        if (Has(s,"Kingston")) return "Kingston";
        if (Has(s,"Seagate") || Starts(s,"ST") && s.Length>2 && char.IsDigit(s[2])) return "Seagate";
        if (Has(s,"ASUS")) return "ASUS";
        if (Has(s,"Micro-Star") || Starts(s,"MSI")) return "MSI";
        if (Has(s,"Gigabyte")) return "Gigabyte";
        if (Has(s,"ASRock")) return "ASRock";
        if (Starts(s,"Dell")) return "Dell";
        if (Has(s,"Hewlett") || Starts(s,"HP ") || s.Equals("HP",StringComparison.OrdinalIgnoreCase)) return "HP";
        if (Has(s,"Lenovo")) return "Lenovo";
        return null;
    }

    public static DriverSource? Source(string? vendor)=>vendor!=null && Sources.TryGetValue(vendor,out var s) ? s : null;

    // Device classes from Win32_PnPSignedDriver. Unknown classes are not reviewed.
    public static HardwarePart? Classify(string deviceClass) => deviceClass.ToUpperInvariant() switch
    {
        "DISPLAY" => HardwarePart.Graphics,
        "DISKDRIVE" or "SCSIADAPTER" or "HDC" => HardwarePart.Storage,
        "NET" => HardwarePart.Network,
        "MEDIA" => HardwarePart.Audio,
        "BLUETOOTH" => HardwarePart.Bluetooth,
        "SYSTEM" => HardwarePart.Chipset,
        _ => null // CPU and BIOS rows come from their own queries.
    };

    // Only collapse exact duplicate inventory records. Similar chipset names can hide distinct hardware IDs.
    public static IEnumerable<HardwareDevice> Condense(IEnumerable<HardwareDevice> devices) => devices.Distinct();

    public static void ValidateSearch(int result, int count)
    {
        if (result!=2 || count is <0 or >256)
            throw new InvalidDataException("Windows Update returned an incomplete driver search.");
    }

    public static bool Generic(HardwareDevice d) =>
        d.Part==HardwarePart.Graphics && (d.Provider.Equals("Microsoft",StringComparison.OrdinalIgnoreCase) ||
            d.Name.Contains("Basic Display",StringComparison.OrdinalIgnoreCase));

    // A Windows Update driver applies to a device when its hardware ID is a prefix of the device instance.
    public static bool Applies(OfferedDriver offer,HardwareDevice device)
    {
        if (offer.HardwareId.Length>3 && device.DeviceId.StartsWith(offer.HardwareId,StringComparison.OrdinalIgnoreCase))
        {
            if (device.DeviceId.Length==offer.HardwareId.Length) return true;
            char next=device.DeviceId[offer.HardwareId.Length];
            if (next is '\\' or '&') return true;
        }
        return offer.HardwareId.Length==0 && offer.Model.Length>0 && offer.Model.Equals(device.Name,StringComparison.OrdinalIgnoreCase);
    }

    public static string Label(HardwarePart part) => part switch
    {
        HardwarePart.Graphics=>"GPU", HardwarePart.Processor=>"CPU", HardwarePart.Chipset=>"Chipset",
        HardwarePart.Storage=>"Storage", HardwarePart.Network=>"Network", HardwarePart.Audio=>"Audio",
        HardwarePart.Bluetooth=>"Bluetooth", _=>"BIOS"
    };

    public static string Label(DriverState state) => state switch
    {
        DriverState.Missing=>"Driver problem", DriverState.Generic=>"Generic driver", DriverState.UpdateOffered=>"Update available",
        DriverState.Aging=>"Check vendor", DriverState.NotChecked=>"Not checked", _=>"No offer found"
    };

    static string Version(HardwareDevice d)
    {
        var parts=new List<string>();
        if (d.Version.Length>0 && d.Version!="Unavailable") parts.Add(d.Version);
        if (d.Date is DateOnly date) parts.Add(date.ToString("yyyy-MM-dd"));
        if (d.Firmware.Length>0) parts.Add("firmware "+d.Firmware);
        return parts.Count==0 ? "Version unavailable" : string.Join(" · ",parts);
    }

    // offers==null means Windows Update has not been searched this session.
    public static ImmutableArray<DriverRow> Build(IEnumerable<HardwareDevice> devices,IReadOnlyList<OfferedDriver>? offers,
        string board,DateOnly today,bool partial=false)
    {
        bool checkedAll=offers!=null && !partial;
        var boardSource=Source(Vendor(board));
        var rows=ImmutableArray.CreateBuilder<DriverRow>();
        var matched=new HashSet<OfferedDriver>();
        foreach (var d in devices.OrderBy(d=>d.Part).ThenBy(d=>d.Name,StringComparer.OrdinalIgnoreCase))
        {
            var vendor=Source(Vendor(d.Manufacturer)) ?? Source(Vendor(d.Name));
            var source=d.Part switch
            {
                HardwarePart.Firmware => boardSource ?? vendor,
                HardwarePart.Network or HardwarePart.Audio or HardwarePart.Bluetooth => vendor is { Vendor: "Intel" or "AMD" } ? vendor : boardSource ?? vendor,
                HardwarePart.Storage => vendor, // Drive firmware only comes from the drive maker.
                _ => vendor ?? boardSource
            };
            var offer=offers?.FirstOrDefault(o=>Applies(o,d));
            if (offer!=null) matched.Add(offer);
            // Inbox Microsoft drivers carry a fixed 2006 date, so age only applies to maker drivers.
            bool inbox=d.Provider.Equals("Microsoft",StringComparison.OrdinalIgnoreCase);
            int age=!inbox && d.Date is DateOnly date ? today.DayNumber-date.DayNumber : 0;
            (DriverState state,string advice)=d switch
            {
                { Problem: 28 } => (DriverState.Missing,"Windows has no driver for this device. Check Windows Update or the maker."),
                { Problem: >0 } => (DriverState.Missing,$"Windows reports problem code {d.Problem}. Reinstall the driver from the maker."),
                _ when offer!=null => (DriverState.UpdateOffered,$"Windows Update offers {offer.Title}."),
                _ when Generic(d) => (DriverState.Generic,"Using a basic Microsoft display driver. Install the GPU maker's driver."),
                { Part: HardwarePart.Firmware } => (DriverState.Aging,"BIOS updates come from the board or PC maker. Update only to fix a known issue and never interrupt one."),
                { Part: HardwarePart.Processor } => (checkedAll ? DriverState.Current : DriverState.NotChecked,source?.Vendor switch
                {
                    "AMD" => "Windows only brings a basic processor driver. AMD's Auto-Detect tool finds the Ryzen chipset drivers too, next to the graphics driver. Fixes for the processor itself come with BIOS updates.",
                    "Intel" => "Windows only brings a basic processor driver. Intel's assistant also finds newer chipset and graphics drivers. Fixes for the processor itself come with BIOS updates.",
                    _ => "Windows brings a basic processor driver. The PC maker may have newer chipset drivers."
                }),
                { Part: HardwarePart.Storage } when d.Firmware.Length>0 && source!=null =>
                    (checkedAll ? DriverState.Current : DriverState.NotChecked,$"SSD firmware updates come from {source.Tool}."),
                { Part: HardwarePart.Graphics } when age>365 => (DriverState.Aging,"This GPU driver is over a year old. The maker's app usually has newer drivers."),
                _ when age>3*365 => (DriverState.Aging,"This driver is over three years old. The maker may have a newer one."),
                _ when partial => (DriverState.NotChecked,"Hardware scan incomplete. Rescan to verify this device."),
                _ when offers==null => (DriverState.NotChecked,"Check Windows Update to compare."),
                _ => (DriverState.Current,"Windows Update has nothing newer.")
            };
            rows.Add(new(d.Part,d.Name,Version(d),state,advice,source));
        }
        foreach (var offer in offers ?? [])
            if (!matched.Contains(offer))
                rows.Add(new(HardwarePart.Chipset,offer.Model.Length>0 ? offer.Model : offer.Title,"Not matched to a listed device",
                    DriverState.UpdateOffered,$"Windows Update offers {offer.Title}.",Source(Vendor(offer.Manufacturer))));
        return [..rows.OrderBy(r=>r.State).ThenBy(r=>r.Part)];
    }

    // Win32_PnPSignedDriver rows worth reviewing: physical devices with a maker driver or a problem.
    public static bool Relevant(HardwareDevice d)
    {
        if (d.Problem!=0 || d.Part is HardwarePart.Graphics or HardwarePart.Firmware) return true;
        if (d.Part==HardwarePart.Processor) return false;
        string[] virtualNames=["WAN Miniport","Virtual","Hyper-V","Microsoft Kernel Debug","Remote","Loopback","Teredo","6to4","IP-HTTPS","Wi-Fi Direct"];
        if (virtualNames.Any(v=>d.Name.Contains(v,StringComparison.OrdinalIgnoreCase))) return false;
        bool microsoft=d.Provider.Equals("Microsoft",StringComparison.OrdinalIgnoreCase) ||
            d.Manufacturer.StartsWith("(Standard",StringComparison.OrdinalIgnoreCase) || d.Manufacturer.Equals("Microsoft",StringComparison.OrdinalIgnoreCase);
        return d.Part==HardwarePart.Storage && d.Firmware.Length>0 || !microsoft;
    }
}
