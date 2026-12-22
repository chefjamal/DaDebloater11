using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DaDebloater11;

// The last Windows Update answer. It only counts for exactly the same hardware and driver versions, and for a week.
public sealed record DriverAnswer(string Hardware,DateTime When,ImmutableArray<OfferedDriver> Offers)
{
    public static readonly TimeSpan Life=TimeSpan.FromDays(7);
    public static string Mark(IEnumerable<HardwareDevice> devices)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Join('\n',devices.Select(d=>JsonSerializer.Serialize(d)).Order(StringComparer.Ordinal)))));
    public string Pack()=>JsonSerializer.Serialize(this);
    // Anything unreadable, old, from the future or for other hardware counts as not checked.
    public static DriverAnswer? Read(string? text,IEnumerable<HardwareDevice> devices,DateTime now)
    {
        if(text is not { Length: >0 and <200_000 }) return null;
        try
        {
            var saved=JsonSerializer.Deserialize<DriverAnswer>(text);
            return saved is { Offers.IsDefault:false } && saved.Offers.Length<=256 && saved.Hardware==Mark(devices) && saved.When<=now && now-saved.When<=Life &&
                saved.Offers.All(o=>o is { Title:not null,HardwareId:not null,Model:not null,Manufacturer:not null }) ? saved : null;
        }
        catch(JsonException) { return null; }
    }
}
