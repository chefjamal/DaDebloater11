using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    // DEVMODEW offsets for dmSize, dmPelsWidth, dmPelsHeight and dmDisplayFrequency.
    [StructLayout(LayoutKind.Explicit, Size = 220)]
    struct Mode
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(172)] public uint Width;
        [FieldOffset(176)] public uint Height;
        [FieldOffset(184)] public uint Hz;
    }
    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool EnumDisplaySettingsW(IntPtr device, int mode, ref Mode value);
    [DllImport("kernel32.dll")]
    static extern bool GetSystemCpuSetInformation([Out] byte[]? data, uint capacity, out uint length, IntPtr process, uint flags);

    internal static int? Classes(ReadOnlySpan<byte> data)
    {
        HashSet<byte> levels = [];
        while (!data.IsEmpty)
        {
            if (data.Length < 8) return null;
            int size = BitConverter.ToInt32(data);
            if (size < 8 || size > data.Length) return null;
            if (BitConverter.ToInt32(data[4..]) == 0)
            {
                if (size < 19) return null;
                levels.Add(data[18]);
            }
            data = data[size..];
        }
        return levels.Count > 0 ? levels.Count : null;
    }

    static int? Efficiency()
    {
        GetSystemCpuSetInformation(null, 0, out var length, IntPtr.Zero, 0);
        if (length is 0 or > 1048576) return null;
        byte[] buffer = new byte[length];
        return GetSystemCpuSetInformation(buffer, length, out var used, IntPtr.Zero, 0) ?
            Classes(buffer.AsSpan(0, (int)used)) : null;
    }

    public static ActivitySnapshot WithContext(ActivitySnapshot sample)
    {
        var (seconds,_,apps)=Try(Boot);
        var installed=Try<int?>(()=>
        {
            var families=ProfileApps.Catalog.Select(x=>x.Family).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return new global::Windows.Management.Deployment.PackageManager().FindPackagesForUser("")
                .Where(x=>!x.IsFramework && !x.IsResourcePackage && !x.IsBundle)
                .Select(x=>x.Id.FamilyName).Distinct(StringComparer.OrdinalIgnoreCase).Count(families.Contains);
        });
        return sample with { BootSeconds=seconds is >=0 and <=86400 ? seconds : null,
            BootApps=apps is >=0 and <=100000 ? apps : null,OptionalApps=installed };
    }

    static (double? Boot, double? Post, int? Apps) Boot()
    {
        var query = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName,
            "*[System[(EventID=100)]]")
        { ReverseDirection = true };
        using var reader = new EventLogReader(query);
        using var record = reader.ReadEvent(TimeSpan.FromSeconds(2));
        if (record == null) return default;
        var doc = XElement.Parse(record.ToXml());
        int? Field(string key) => int.TryParse(doc.Descendants().FirstOrDefault(x => x.Attribute("Name")?.Value == key)?.Value,
            out var n) && n >= 0 ? n : null;
        return (Field("BootTime") / 1000d, Field("BootPostBootTime") / 1000d, Field("BootNumStartupApps"));
    }

    internal static (string App, int Delay)? StartupEvent(string xml)
    {
        var doc = XElement.Parse(xml);
        string? Field(string key) => doc.Descendants().FirstOrDefault(x => x.Attribute("Name")?.Value == key)?.Value;
        var app = Field("Name");
        if (string.IsNullOrWhiteSpace(app) || !int.TryParse(Field("DegradationTime"), out int ms) || ms <= 0)
            return null;
        return (AppInventory.Clean(Path.GetFileName(app)), ms);
    }

    static System.Collections.Immutable.ImmutableArray<Fact>? StartupEvents(CancellationToken token)
    {
        var query = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName,
            "*[System[(EventID=101) and TimeCreated[timediff(@SystemTime) <= 604800000]]]")
        { ReverseDirection = true };
        using var reader = new EventLogReader(query);
        List<(string App, int Delay)> records = [];
        for (int i = 0; i < 64; i++)
        {
            token.ThrowIfCancellationRequested();
            using var record = reader.ReadEvent(TimeSpan.FromSeconds(1));
            if (record == null) break;
            if (StartupEvent(record.ToXml()) is { } result) records.Add(result);
        }
        return [..records.GroupBy(x=>x.App,StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g=>g.Max(x=>x.Delay)).Take(5)
            .Select(g=>new Fact(g.Key,$"{g.Max(x=>x.Delay):N0} ms worst reported delay · {g.Count()} events"))];
    }

    static string? CacheSummary(CancellationToken stop)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!Path.IsPathFullyQualified(root) || root.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(root)!).DriveType != DriveType.Fixed)
            return null;
        List<string> found = [];
        foreach (var path in new[] { "D3DSCache", @"NVIDIA\DXCache", @"NVIDIA\GLCache", @"AMD\DxCache", @"AMD\GLCache", @"Intel\ShaderCache" })
        {
            stop.ThrowIfCancellationRequested();
            var folder = new DirectoryInfo(Path.Combine(root, path));
            if (!folder.Exists) continue;
            bool skip = false;
            for (var parent = folder; parent != null; parent = parent.Parent)
                if (parent.Attributes.HasFlag(FileAttributes.ReparsePoint)) { skip = true; break; }
            if (skip) continue;
            long bytes = 0;
            int count = 0;
            foreach (var file in folder.EnumerateFiles("*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint }))
            {
                stop.ThrowIfCancellationRequested();
                if (count >= 2000) break;
                bytes += file.Length;
                count++;
            }
            found.Add($"{path} · {bytes / 1048576d:F1} MiB{(count >= 2000 ? " or more" : "")}");
        }
        return found.Count == 0 ? null : string.Join(Environment.NewLine, found);
    }

    static string[] OverlayProcesses()
    {
        string[] tools = ["GameBar", "Discord", "obs64", "RTSS", "NVIDIA Overlay", "Overwolf", "GameOverlayUI", "RadeonSoftware"];
        HashSet<string> hits = new(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
            using (process)
            {
                var name = Try(() => process.ProcessName);
                if (name != null && tools.Contains(name, StringComparer.OrdinalIgnoreCase)) hits.Add(name);
            }
        return hits.Order().ToArray();
    }

    public Task<GamingInfo> InspectAsync(CancellationToken stop) => Task.Run(() =>
    {
        stop.ThrowIfCancellationRequested();
        Mode mode = new() { Size = 220 };
        bool valid = EnumDisplaySettingsW(IntPtr.Zero, -1, ref mode);
        var (boot, post, apps) = Try(Boot);
        var drivers = Query("Win32_VideoController", "Name,DriverVersion");
        stop.ThrowIfCancellationRequested();
        var errors = Query("Win32_VideoController", "Name,ConfigManagerErrorCode");
        var caches = Try(() => CacheSummary(stop));
        return new GamingInfo(valid ? $"{mode.Width} × {mode.Height}" : null, valid && mode.Hz > 1 ? (int)mode.Hz : null,
            Try(Efficiency), drivers, errors, Try(Scheme), Supply(), caches, boot, post, apps, [.. Try(OverlayProcesses) ?? []],
            Try(() => StartupEvents(stop)));
    }, stop);
}
