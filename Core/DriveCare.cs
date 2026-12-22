using System.Buffers.Binary;

namespace DaDebloater11;

// One drive with a letter. LastRun and Fragmented are what Windows saved after its last analysis or optimization.
public sealed record DriveCare(string Letter,string Name,long Size,long Free,bool? Spinning,DateTime? LastRun,int? Fragmented)
{
    // Windows optimizes once a week by itself. A month without it means that something stopped it.
    public const int StaleDays=30,FragmentedPercent=10;
    public string Title => Name.Length>0 ? $"{Name} ({Letter})" : $"Drive {Letter}";
    public string Kind => Spinning switch { true=>"Hard drive",false=>"SSD",_=>"Drive" };
    // Fragmentation only slows down drives with moving parts.
    public bool Scattered => Spinning==true && Fragmented>=FragmentedPercent;
    public bool Stale(DateTime now) => LastRun==null || (now-LastRun.Value).TotalDays>StaleDays;
    public string State(DateTime now) => Scattered ? "Needs optimizing" : LastRun==null ? "Not done yet" : Stale(now) ? "Due" : "OK";
    public string Detail(DateTime now)
    {
        string when=LastRun is not { } t ? "Never analyzed or optimized" : "Last checked or optimized "+(t.Date==now.Date ? $"today at {t:t}" : t.Date==now.Date.AddDays(-1) ? $"yesterday at {t:t}" : $"{t:d}");
        return $"{Kind} · {Free/1073741824d:N0} GB free of {Size/1073741824d:N0} GB · {when}"+(Spinning==true && LastRun!=null && Fragmented is { } part ? $" · {part}% fragmented" : "");
    }
    public string Plan => Spinning switch { true=>"Defragments it if that helps",false=>"Tells the SSD which space is free (trim)",_=>"Windows picks the right method" };

    // A SYSTEMTIME in local time. All zero means never.
    public static DateTime? Time(byte[]? data)
    {
        if(data is not { Length:16 }) return null;
        int At(int i)=>BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i*2));
        try { return At(0)==0 ? null : new DateTime(At(0),At(1),At(3),At(4),At(5),At(6)); }
        catch(ArgumentOutOfRangeException) { return null; }
    }
}
