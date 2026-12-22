namespace DaDebloater11;

public static class PcDisplay
{
    static readonly string[] Anonymous = [
        "Generic ", "(Generic ", "USB Audio Device", "Standard ", "(Standard ", "HID-compliant ", "USB Composite Device",
        "USB Root Hub", "USB Input Device", "USB Mass Storage Device", "WAN Miniport",
        "Microsoft Basic ", "Microsoft ACPI", "Microsoft Kernel", "Microsoft Bluetooth Enumerator",
        "Microsoft Virtual ", "Microsoft Hyper-V ", "Microsoft Wi-Fi Direct Virtual Adapter",
        "PCI Express Root", "PCI standard ", "ACPI ", "Remote Desktop ", "System timer",
        "High Definition Audio Device", "To be filled by", "Default string", "Unknown ",
        "Standard-System", "System Product Name", "System Manufacturer", "Base Board Product Name"
    ];

    static bool Named(string text) => text.Trim().ToUpperInvariant() is not
        ("" or "?" or "N/A" or "NONE" or "UNKNOWN" or "UNAVAILABLE" or "GENERIC" or "DEFAULT" or
        "OEM" or "O.E.M." or "MONITOR" or "DISK DRIVE" or "COMPUTER" or "KEYBOARD" or "MOUSE" or
        "PROCESSOR" or "FIRMWARE" or "VOLUME" or "SYSTEM BOARD" or "USB DEVICE" or "PCI BUS" or "ROOT PRINT QUEUE")
        && !Anonymous.Any(prefix => text.TrimStart().StartsWith(prefix,StringComparison.OrdinalIgnoreCase));

    public static IEnumerable<DriverInfo> Drivers(IEnumerable<DriverInfo> source) =>
        source.Where(d => Named(d.Device)).Distinct().OrderBy(d=>d.Device,StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<Fact> Specs(IEnumerable<Fact> facts)
    {
        var data=facts.ToArray();
        foreach (var fact in data)
        {
            // Already checked for a real product name by Core/Peripherals.cs.
            if (Enum.GetValues<PeripheralKind>().Any(k=>Peripherals.Label(k)==fact.Label)) { yield return fact; continue; }
            string? label = fact.Label switch
            {
                "Processor · cores · threads" => "CPU · cores / threads",
                "Graphics · resolution / Hz" => "Display · pixels / Hz",
                "Memory · maker / module / MT/s" => "RAM · module / MT/s",
                "Physical network adapters" => "Network",
                "Memory capacity" => "RAM capacity",
                "Windows" or "Graphics · driver" or "Device" or "Motherboard" or "BIOS" or "Audio" or "Drive" => fact.Label,
                _ => null
            };
            // The speakers and microphones themselves say more than the chip behind them.
            if (label==null || label=="Audio" && data.Any(f=>f.Label==Peripherals.Label(PeripheralKind.Speaker))) continue;
            var rows=new List<string>();
            foreach (var line in fact.Value.Split('\n'))
            {
                var fields=line.Split('·',StringSplitOptions.TrimEntries);
                int nameIndex = fact.Label switch
                {
                    "Device" or "Physical network adapters" or "Audio" or "Motherboard" when fields.Length>1 => 1,
                    _ => 0
                };
                if (!Named(fields[nameIndex]) && !(label=="RAM · module / MT/s" && fields.Length>1 && Named(fields[1]))) continue;
                rows.Add(string.Join(" · ",fields.Where(Named).Distinct(StringComparer.OrdinalIgnoreCase)));
            }
            if (label=="Device" && rows.Count==1 && data.Any(f=>f.Label=="Motherboard" &&
                f.Value.Split('·',StringSplitOptions.TrimEntries).Contains(rows[0],StringComparer.OrdinalIgnoreCase))) continue;
            if (rows.Count>0) yield return new(label,string.Join(Environment.NewLine,rows.Distinct(StringComparer.OrdinalIgnoreCase)));
        }
    }
}
