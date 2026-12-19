using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Microsoft.Win32;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace DaDebloater11;

public sealed partial class WindowsScanner : IScanner, IMeter
{
    [StructLayout(LayoutKind.Sequential)]
    struct Memory
    {
        public uint Size, Load;
        public ulong Total, Available, Page, AvailablePage, Virtual, AvailableVirtual, Extended;
    }

    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memory value);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] static extern ushort GetActiveProcessorGroupCount();
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power power);
    [StructLayout(LayoutKind.Sequential)]
    struct Power
    {
        public byte Ac, Flags, Percent, Saver;
        public uint Remaining, Full;
    }
    [DllImport("mdmregistration.dll")] static extern int IsDeviceRegisteredWithManagement(out bool registered, uint length, IntPtr name);
    [DllImport("netapi32.dll")] static extern int NetGetAadJoinInformation(IntPtr tenant, out IntPtr info);
    [DllImport("netapi32.dll")] static extern void NetFreeAadJoinInformation(IntPtr info);
    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr guid);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr pointer);

    static string? Scheme()
    {
        if (PowerGetActiveScheme(IntPtr.Zero, out var guid) != 0) return null;
        try
        {
            return Marshal.PtrToStructure<Guid>(guid).ToString() switch
            {
                "381b4222-f694-41f0-9685-ff5bb260df2e" => "Balanced",
                "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" => "High performance",
                "a1841308-3541-4fab-bc81-f71556f20b4a" => "Power saver",
                var other => other
            };
        }
        finally { LocalFree(guid); }
    }

    static T? Try<T>(Func<T> read)
    {
        try { return read(); }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException) { return default; }
    }

    // Only fixed internal classes and columns reach the local WMI provider.
    static string? Query(string source, string fields, string scope = @"root\cimv2") => Try(() =>
    {
        dynamic locator = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
        dynamic service = locator.ConnectServer(".", scope);
        var lines = new List<string>();
        foreach (dynamic row in service.ExecQuery($"SELECT {fields} FROM {source}"))
        {
            var values = new List<string>();
            foreach (var field in fields.Split(','))
            {
                object? value = row.Properties_.Item(field).Value;
                values.Add(value?.ToString()?.Trim() ?? "Unavailable");
            }
            lines.Add(string.Join(" · ",values));
        }
        return lines.Count == 0 ? null : string.Join(Environment.NewLine,lines);
    });

    internal static bool? Enrollment(string? domain, int aad, bool hasJoin, int mdm, bool enrolled)
    {
        if (domain == "True" || (aad >= 0 && hasJoin) || (mdm == 0 && enrolled)) return true;
        return domain == "False" && aad is 0 or 1 && mdm == 0 ? false : null;
    }

    static bool? Management(string? domain) => Try<bool?>(() =>
    {
        if (domain == "True") return true;
        var aad = NetGetAadJoinInformation(IntPtr.Zero, out var info);
        if (aad >= 0 && info != IntPtr.Zero) NetFreeAadJoinInformation(info);
        var mdm = IsDeviceRegisteredWithManagement(out var enrolled,0,IntPtr.Zero);
        return Enrollment(domain,aad,info != IntPtr.Zero,mdm,enrolled);
    });

    static string? Value(string path,string key) =>
        Try(() => Registry.GetValue(@"HKEY_LOCAL_MACHINE\" + path,key,null)?.ToString());

    static int? RunCount(RegistryKey root) => Try<int?>(() =>
    {
        using var key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.ValueCount;
    });

    public Task<Snapshot> ScanAsync(CancellationToken cancellation) =>
        Task.Run(() => Capture(cancellation), cancellation);

    static Snapshot Capture(CancellationToken token)
    {
        var facts = ImmutableArray.CreateBuilder<Fact>();
        void Add(string label,string? value)
        {
            token.ThrowIfCancellationRequested();
            facts.Add(new(label,string.IsNullOrWhiteSpace(value) ? "Unavailable" : value));
        }
        const string version = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var edition = Value(version,"EditionID") ?? "Unknown";
        var release = Value(version,"DisplayVersion") ?? "Unknown";
        var client = Value(version,"InstallationType") == "Client";
        int build = Environment.OSVersion.Version.Build;
        string arch = RuntimeInformation.OSArchitecture.ToString();
        Add("Windows",$"{edition}  {release}  ·  {build}.{Value(version,"UBR") ?? "?"}  ·  {arch}");
        Add("Processor · cores · threads", Query("Win32_Processor","Name,NumberOfCores,NumberOfLogicalProcessors"));
        Add("Graphics · driver",Query("Win32_VideoController","Name,DriverVersion"));
        Add("Device", Query("Win32_ComputerSystem","Manufacturer,Model"));
        Add("Physical disks · media · bus",Query("MSFT_PhysicalDisk","FriendlyName,MediaType,BusType",
            @"root\Microsoft\Windows\Storage")?.Replace(" · 4 · "," · SSD · ").Replace(" · 3 · "," · HDD · ")
            .Replace(" · 17"," · NVMe").Replace(" · 11"," · SATA"));
        var managed = Management(Query("Win32_ComputerSystem","PartOfDomain"));
        Add("Domain, Entra or MDM", managed switch { true => "Detected", false => "No enrollment detected", _ => null });
        Add("Defender real-time protection",Query("MSFT_MpComputerStatus","RealTimeProtectionEnabled",
            @"root\Microsoft\Windows\Defender") switch { "True" => "Enabled", "False" => "Disabled", _ => null });
        Add("Virtualization-based security",Query("Win32_DeviceGuard","VirtualizationBasedSecurityStatus",
            @"root\Microsoft\Windows\DeviceGuard") switch { "2" => "Running", "1" => "Configured", "0" => "Off", _ => null });
        Add("Power plan",Try(Scheme));
        Add("Power source",GetSystemPowerStatus(out var power) ? power.Ac switch
            { 1 => "Plugged in", 0 => "Battery", _ => null } : null);
        const string servicing = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing";
        const string update = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";
        Add("Reboot · servicing and updates",Try(() =>
        {
            using var a = Registry.LocalMachine.OpenSubKey(servicing);
            using var b = Registry.LocalMachine.OpenSubKey(update);
            return a?.GetSubKeyNames().Contains("RebootPending",StringComparer.OrdinalIgnoreCase) == true ||
                b?.GetSubKeyNames().Contains("RebootRequired",StringComparer.OrdinalIgnoreCase) == true
                ? "Pending" : a != null && b != null ? "No flag found" : null;
        }));
        int? startup = RunCount(Registry.CurrentUser) + RunCount(Registry.LocalMachine);
        Add("Startup · 64-bit Run keys",startup?.ToString());
        var free = Try<double?>(() =>
        {
            var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            var available = drive.AvailableFreeSpace;
            var total = drive.TotalSize;
            Add("System drive",$"{available / 1073741824d:F1} of {total / 1073741824d:F1} GiB available");
            return available * 100d / total;
        });
        if (free == null) Add("System drive",null);
        double? cpu = null;
        if (GetActiveProcessorGroupCount() == 1 && GetSystemTimes(out var idle,out var kernel,out var user))
        {
            Task.Delay(750,token).GetAwaiter().GetResult();
            if (GetSystemTimes(out var i,out var k,out var u))
            {
                var total = k-kernel + u-user;
                if (total > 0 && i >= idle && i-idle <= total) cpu = 100d * (total-(i-idle))/total;
            }
        }
        Add("CPU · 750 ms sample",cpu.HasValue ? $"{cpu:F1}% busy" : null);
        Memory mem = new() { Size = (uint)Marshal.SizeOf<Memory>() };
        int? used = GlobalMemoryStatusEx(ref mem) ? (int)mem.Load : null;
        Add("Physical memory",used.HasValue ?
            $"{used}% used  ·  {mem.Available / 1073741824d:F1} of {mem.Total / 1073741824d:F1} GiB available" : null);
        var apps = Try(() => AppInventory.Scan(token));
        return new(build,release,edition,client,arch,managed,cpu,used,free,startup,facts.ToImmutable(),apps);
    }
}
