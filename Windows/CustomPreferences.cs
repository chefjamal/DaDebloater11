using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace DaDebloater11;

public enum PersonalFeature { SearchIcon, Battery, NumLock, StickyKeys, NewOutlook }
public sealed record FeatureChange(PersonalFeature Feature,long? From,long? Target,bool Undo);

public static partial class PersonalSettings
{
    [StructLayout(LayoutKind.Sequential)]
    struct Sticky { internal uint Size,Flags; }
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]
    static extern bool StickyInfo(uint action,uint size,ref Sticky value,uint flags);
    static Sticky StickyState()
    {
        Sticky status=new() { Size=8 };
        if (!StickyInfo(0x003A,8,ref status,0) || (status.Flags&2)==0) throw new IOException();
        return status;
    }

    static (string Path,string Name) Location(PersonalFeature id) => id switch
    {
        PersonalFeature.SearchIcon => (@"Software\Microsoft\Windows\CurrentVersion\Search","SearchboxTaskbarMode"),
        PersonalFeature.Battery => (@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced","IsBatteryPercentageEnabled"),
        PersonalFeature.NumLock => (@"Control Panel\Keyboard","InitialKeyboardIndicators"),
        PersonalFeature.NewOutlook => (@"Software\Microsoft\Office\16.0\Outlook\Options\General","HideNewOutlookToggle"),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    static long? ReadFeature(PersonalFeature id)
    {
        if (id==PersonalFeature.StickyKeys) return StickyState().Flags & 1;
        var (path,name)=Location(id);
        if (id==PersonalFeature.Battery && !WindowsScanner.HasBattery()) throw new InvalidOperationException();
        if (id==PersonalFeature.NewOutlook)
        {
            using var office=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Office\16.0\Outlook");
            if (office==null) throw new InvalidOperationException();
        }
        using var key=Registry.CurrentUser.OpenSubKey(path);
        if (key?.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) is not { } raw) return null;
        if (id==PersonalFeature.NumLock && key.GetValueKind(name)==RegistryValueKind.String &&
            raw is string value && uint.TryParse(value,out uint bits) && value==bits.ToString() &&
            (bits & ~0x80000007u)==0) return bits;
        if (id!=PersonalFeature.NumLock && raw is int number && number>=0 && number<=(id==PersonalFeature.SearchIcon ? 3 : 1)) return number;
        throw new InvalidDataException();
    }

    public static long NextFeature(PersonalFeature id,long? state) => id switch
    {
        PersonalFeature.NumLock => (state??0)^2,
        PersonalFeature.SearchIcon => state==1 ? 0 : 1,
        PersonalFeature.NewOutlook => state==1 ? 0 : 1,
        PersonalFeature.StickyKeys or PersonalFeature.Battery => state==1 ? 0 : 1,
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    public static FeatureChange InspectFeature(PersonalFeature id)
    {
        var current=ReadFeature(id);
        if (ShellReceipt("Feature."+id) is not byte[] data) return new(id,current,NextFeature(id,current),false);
        var saved=JsonSerializer.Deserialize<FeatureChange>(data) ?? throw new InvalidDataException();
        if (saved.Feature!=id || saved.Undo || saved.Target!=NextFeature(id,saved.From) ||
            current!=saved.Target && current!=saved.From) throw new InvalidOperationException();
        return new(id,current,saved.From,true);
    }

    public static void ApplyFeature(FeatureChange plan) => Locked(_=>
    {
        var id=plan.Feature;
        if (InspectFeature(id)!=plan) throw new InvalidOperationException();
        if (!plan.Undo) SaveShell("Feature."+id,JsonSerializer.SerializeToUtf8Bytes(plan));
        if (ReadFeature(id)!=plan.From) throw new InvalidOperationException();
        if (plan.From!=plan.Target)
        {
            if (id==PersonalFeature.StickyKeys)
            {
                var old=StickyState();
                old.Flags=(old.Flags & ~1u) | checked((uint)plan.Target!.Value);
                if (!StickyInfo(0x003B,8,ref old,3)) throw new IOException();
            }
            else
            {
                var (path,name)=Location(id);
                using var key=Registry.CurrentUser.CreateSubKey(path);
                if (plan.Target==null) key.DeleteValue(name);
                else if (id==PersonalFeature.NumLock) key.SetValue(name,plan.Target.Value.ToString(),RegistryValueKind.String);
                else key.SetValue(name,checked((int)plan.Target.Value),RegistryValueKind.DWord);
                key.Flush();
            }
        }
        if (ReadFeature(id)!=plan.Target) throw new IOException();
        if (plan.Undo) SaveShell("Feature."+id,null);
    });
}
