namespace DaDebloater11;

public enum PeripheralKind { Monitor, Mouse, Keyboard, Speaker, Microphone, Camera, Controller, Printer, Bluetooth }
public sealed record Peripheral(PeripheralKind Kind,string Name,string Note="");

// Keeps only things with a product name of their own. "USB Receiver" or "HID-compliant mouse" say nothing, so they are left out.
public static class Peripherals
{
    static readonly HashSet<string> Plain=new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","for","the","and","with","of","usb","usb2.0","usb3.0","2.0","3.0","3.1","hid","hidclass","pnp","ps","ps/2","2.4g","2.4ghz","2.4","g","ghz","rf","bt","ble","le","bluetooth","wireless","wired",
        "receiver","dongle","adapter","device","devices","composite","compliant","hid-compliant","input","output","generic","standard","default","system","interface","hub","virtual","unknown","product",
        "keyboard","mouse","optical","gaming","game","controller","gamepad","joystick","touchpad","consumer","control","combo","kb",
        "audio","headset","headphone","headphones","earphone","speaker","speakers","microphone","mic","line","digital","sound","high","definition","hands-free","stereo",
        "camera","webcam","web","cam","video","hd","fhd","uhd","1080p","720p","4k","integrated","monitor","display","non-pnp","printer","print","fax","windows","microsoft"
    };
    static readonly string[] Software=["Microsoft Print to PDF","Microsoft XPS","OneNote","Fax","Send to","Adobe PDF","Virtual","Steam Streaming","Remote Audio","Remote Desktop"];

    public static bool Named(string? name)
    {
        if(string.IsNullOrWhiteSpace(name) || Software.Any(s=>name.Contains(s,StringComparison.OrdinalIgnoreCase))) return false;
        var words=name.Split([' ','(',')','-','_',',','/','®','™'],StringSplitOptions.RemoveEmptyEntries);
        // A bare number or a hardware code such as 046D:C539 is no name either.
        return words.Any(w=>w.Any(char.IsLetter) && w.Length>1 && !Plain.Contains(w) && !w.StartsWith("VID",StringComparison.OrdinalIgnoreCase)
            && !(w.Contains(':',StringComparison.Ordinal) && w.All(c=>c==':' || char.IsAsciiHexDigit(c))));
    }

    // One product can report itself as mouse and keyboard at once. Its own words decide, then its first part.
    public static PeripheralKind Decide(string name,PeripheralKind first) =>
        name.Contains("keyboard",StringComparison.OrdinalIgnoreCase) ? PeripheralKind.Keyboard :
        name.Contains("mouse",StringComparison.OrdinalIgnoreCase) ? PeripheralKind.Mouse :
        name.Contains("headset",StringComparison.OrdinalIgnoreCase) || name.Contains("headphone",StringComparison.OrdinalIgnoreCase) ? PeripheralKind.Speaker : first;

    public static string Label(PeripheralKind kind) => kind switch
    {
        PeripheralKind.Speaker=>"Speakers and headsets", PeripheralKind.Camera=>"Webcam", PeripheralKind.Controller=>"Game controller", PeripheralKind.Bluetooth=>"Bluetooth device", _=>kind.ToString()
    };

    // Named, once each, and a Bluetooth device only when it is not listed as something better already.
    public static IEnumerable<Peripheral> Shown(IEnumerable<Peripheral> found)
    {
        // Windows numbers sound devices of the same kind: "2 - Contoso Ultra".
        var all=found.Select(p=>p with { Name=System.Text.RegularExpressions.Regex.Replace(p.Name,@"^\d{1,2}\s?-\s+","").Trim() }).Where(p=>Named(p.Name)).DistinctBy(p=>(p.Kind,p.Name.ToUpperInvariant())).ToArray();
        // The speakers inside a monitor carry its name.
        return all.Where(p=>p.Kind!=PeripheralKind.Speaker || !all.Any(o=>o.Kind==PeripheralKind.Monitor && o.Name.Equals(p.Name,StringComparison.OrdinalIgnoreCase))).Where(p=>p.Kind!=PeripheralKind.Bluetooth || !all.Any(o=>o.Kind!=p.Kind && (o.Name.Contains(p.Name,StringComparison.OrdinalIgnoreCase) || o.Note.Contains(p.Name,StringComparison.OrdinalIgnoreCase))))
            .OrderBy(p=>p.Kind).ThenBy(p=>p.Name,StringComparer.OrdinalIgnoreCase);
    }
}
