using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace DaDebloater11;

// The maker of the graphics card in this PC, never of the processor. Only one maker's options are shown.
// Many Ryzen processors have small Radeon graphics built in, so an NVIDIA card always wins over AMD.
public static class GraphicsCards
{
    const string DisplayClass="{4d36e968-e325-11ce-bfc1-08002be10318}";
    const uint ByClass=0x200,Present=0x100;
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int CM_Get_Device_ID_List_SizeW(out uint length,string filter,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int CM_Get_Device_ID_ListW(string filter,[Out] char[] buffer,uint length,uint flags);

    static readonly Lazy<string[]> Ids=new(()=>
    {
        if(CM_Get_Device_ID_List_SizeW(out var length,DisplayClass,ByClass|Present)!=0 || length is 0 or >65536) return [];
        var buffer=new char[length];
        return CM_Get_Device_ID_ListW(DisplayClass,buffer,length,ByClass|Present)==0 ? new string(buffer).Split('\0',StringSplitOptions.RemoveEmptyEntries) : [];
    });
    public static bool Match(IEnumerable<string> ids,string vendor) => ids.Any(id=>id.StartsWith(@"PCI\VEN_"+vendor+"&",StringComparison.OrdinalIgnoreCase));
    public static bool Shows(IReadOnlyCollection<string> ids,string maker) => Match(ids,maker) && (maker=="10DE" || !Match(ids,"10DE"));
    // An option for another maker's card is hidden, unless the app still holds its Undo.
    public static bool Fits(Tweak tweak) => tweak.CardMaker==null || Shows(Ids.Value,tweak.CardMaker) || PersonalSettings.TweakSaved(tweak);
    internal static bool Has(string vendor) => Match(Ids.Value,vendor);
}

// AMD's own driver interface, ADLX, with the calls and values AMD publishes. A separate card is preferred over graphics inside the processor.
internal static class RadeonDriver
{
    [DllImport("amdadlx64.dll",CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int ADLXQueryFullVersion(out ulong version);
    [DllImport("amdadlx64.dll",CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int ADLXInitialize(ulong version,out nint system);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Self(nint self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Out(nint self,out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Item(nint self,uint index,out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int ForCard(nint self,nint card,out nint result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetFlag(nint self,out byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetFlag(nint self,byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetNumber(nint self,out int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetNumber(nint self,int value);

    static T Slot<T>(nint self,int index) where T:Delegate => Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),index*nint.Size));
    static void Check(int status) { if(status is not (0 or 1 or 2)) throw new IOException($"The AMD driver refused ({status})."); }
    static void Free(nint self) { if(self!=0) Slot<Self>(self,1)(self); }
    static readonly Lock Gate=new();
    // Opened once and left open until the process ends. Closing and opening it again crashes inside the driver.
    static readonly Lazy<nint> Driver=new(()=>
    {
        Check(ADLXQueryFullVersion(out var version));
        Check(ADLXInitialize(version,out var system));
        return system!=0 ? system : throw new IOException("The AMD driver did not answer.");
    });

    // Getter on the 3D settings service, whether it takes the card, then the slots that read and write it.
    sealed record Switch(int Getter,bool PerCard,int Read,int Write,bool Number=false);
    static readonly Dictionary<string,Switch> Switches=new(StringComparer.Ordinal)
    {
        ["AntiLag"]=new(3,true,4,5), ["Chill"]=new(4,true,4,8), ["Boost"]=new(5,true,4,7), ["Sharpening"]=new(6,true,4,7),
        ["EnhancedSync"]=new(7,true,4,5), ["VSync"]=new(8,true,5,6,true), ["FrameLimit"]=new(9,true,4,7),
        ["Smoothing"]=new(11,true,4,5), ["Anisotropic"]=new(12,true,4,6), ["SuperResolution"]=new(14,false,4,5)
    };

    static T Use<T>(string name,Func<nint,T> work,T missing)
    {
        lock(Gate)
        {
            var system=Driver.Value;
            nint list=0,card=0,services=0,setting=0;
            try
            {
                Check(Slot<Out>(system,1)(system,out list));
                uint count=(uint)Slot<Self>(list,3)(list);
                for(uint i=0;i<count && i<16;i++)
                {
                    Check(Slot<Item>(list,11)(list,i,out var next));
                    bool separate=Slot<GetNumber>(next,5)(next,out var type)==0 && type==2;
                    if(card==0 || separate) { Free(card); card=next; } else Free(next);
                    if(separate) break;
                }
                if(card==0) return missing;
                Check(Slot<Out>(system,7)(system,out services));
                var (getter,perCard)=name=="Tessellation" ? (13,true) : (Switches[name].Getter,Switches[name].PerCard);
                int status=perCard ? Slot<ForCard>(services,getter)(services,card,out setting) : Slot<Out>(services,getter)(services,out setting);
                if(status!=0 || setting==0 || Slot<GetFlag>(setting,3)(setting,out var supported)!=0 || supported==0) return missing;
                return work(setting);
            }
            finally
            {
                Free(setting); Free(services); Free(card); Free(list);
            }
        }
    }

    // The driver key of the first AMD card. Only this one value is ever touched there.
    static RegistryKey? UlpsKey(bool write)
    {
        using var all=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        foreach(var name in all?.GetSubKeyNames().Where(n=>n.Length==4 && n.All(char.IsAsciiDigit)).Order() ?? Enumerable.Empty<string>())
        {
            using var key=all!.OpenSubKey(name);
            if(key?.GetValue("MatchingDeviceId") is string id && id.StartsWith(@"PCI\VEN_1002",StringComparison.OrdinalIgnoreCase) && key.GetValue("EnableUlps") is int)
                return all.OpenSubKey(name,write);
        }
        return null;
    }

    // Null when this card or driver does not have the setting.
    internal static string? Read(string name)
    {
        if(!GraphicsCards.Has("1002")) return null;
        if(name=="Ulps") { using var key=UlpsKey(false); return key?.GetValue("EnableUlps") is int on ? "d:"+on.ToString(CultureInfo.InvariantCulture) : null; }
        try
        {
            return Use<string?>(name,setting=>
            {
                if(name=="Tessellation")
                {
                    Check(Slot<GetNumber>(setting,4)(setting,out var mode));
                    if(mode!=2) return "s:"+mode.ToString(CultureInfo.InvariantCulture);
                    Check(Slot<GetNumber>(setting,5)(setting,out var level));
                    return string.Create(CultureInfo.InvariantCulture,$"s:2/{level}");
                }
                var about=Switches[name];
                int value;
                if(about.Number) Check(Slot<GetNumber>(setting,about.Read)(setting,out value));
                else { Check(Slot<GetFlag>(setting,about.Read)(setting,out var flag)); value=flag==0 ? 0 : 1; }
                return "d:"+value.ToString(CultureInfo.InvariantCulture);
            },null);
        }
        catch(Exception ex) when(ex is DllNotFoundException or EntryPointNotFoundException) { return null; }
    }

    internal static void Write(string name,string? value)
    {
        if(value==null) throw new InvalidDataException();
        if(name=="Ulps")
        {
            using var key=UlpsKey(true) ?? throw new IOException();
            key.SetValue("EnableUlps",int.Parse(value.AsSpan(2),CultureInfo.InvariantCulture),RegistryValueKind.DWord);
            return;
        }
        if(!Use(name,setting=>
        {
            if(name=="Tessellation")
            {
                var parts=value[2..].Split('/').Select(p=>int.Parse(p,CultureInfo.InvariantCulture)).ToArray();
                if(parts[0] is <0 or >2 || parts.Length!=(parts[0]==2 ? 2 : 1)) throw new InvalidDataException();
                Check(Slot<SetNumber>(setting,6)(setting,parts[0]));
                if(parts[0]==2) Check(Slot<SetNumber>(setting,7)(setting,parts[1]));
                return true;
            }
            var about=Switches[name];
            int number=int.Parse(value.AsSpan(2),CultureInfo.InvariantCulture);
            Check(about.Number ? Slot<SetNumber>(setting,about.Write)(setting,number) : Slot<SetFlag>(setting,about.Write)(setting,(byte)(number==0 ? 0 : 1)));
            return true;
        },false)) throw new IOException("This card does not have that setting.");
    }
}
