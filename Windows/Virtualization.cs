using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace DaDebloater11;

// Windows Sandbox and Hyper-V need virtualization that is switched on in the firmware. Without it Windows can wait
// for minutes during the restart that installs Sandbox, because its container service cannot start.
public static class Virtualization
{
    // The firmware flag means nothing under a hypervisor. There, only the system that owns the hypervisor may start
    // machines, or a guest that is given the processor feature.
    public static bool Usable(bool hypervisor,bool owner,bool processor,bool firmware) => hypervisor ? owner || processor : firmware;
    public static bool Needed(string feature) => feature is "Containers-DisposableClientVM" or "Microsoft-Hyper-V-All";

    static (bool Hypervisor,bool Owner,bool Processor,bool Firmware) Flags()
    {
        bool hypervisor=false,owner=false,processor=false;
        if(X86Base.IsSupported)
        {
            var basic=X86Base.CpuId(1,0);
            hypervisor=basic.Ecx<0;
            processor=(basic.Ecx&1<<5)!=0 || X86Base.CpuId(unchecked((int)0x80000001),0) is var more && (more.Ecx&1<<2)!=0; // Intel VMX or AMD SVM.
            if(hypervisor && X86Base.CpuId(0x40000000,0) is { Ebx:0x7263694D,Ecx:0x666F736F,Edx:0x76482074 }) // "Microsoft Hv"
                owner=(X86Base.CpuId(0x40000003,0).Ebx&1)!=0; // May create partitions.
        }
        return (hypervisor,owner,processor,IsProcessorFeaturePresent(21)); // PF_VIRT_FIRMWARE_ENABLED
    }
    public static bool Present => Flags() is var f && Usable(f.Hypervisor,f.Owner,f.Processor,f.Firmware);
    public static string Report => Flags() is var f ? $"hypervisor {f.Hypervisor}, owner {f.Owner}, processor {f.Processor}, firmware {f.Firmware}" : "";

    [DllImport("kernel32.dll",ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool IsProcessorFeaturePresent(uint feature);
}
