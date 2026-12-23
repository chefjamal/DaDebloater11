using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace DaDebloater11;

// Shows the running desktop what was just saved, in both directions. Nothing is saved here, so a failure only means that it takes effect at the next sign-in.
static class LiveDesktop
{
    [StructLayout(LayoutKind.Sequential)] struct MouseValues { internal int First,Second,Speed; }
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool Tell(uint action,uint number,nint value,uint flags);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool TellMouse(uint action,uint number,ref MouseValues value,uint flags);

    internal static void Follow(ITweakHost host,IEnumerable<TweakRow> rows)
    {
        foreach(var group in rows.Select(r=>(Row:r,Call:LiveValues.Setter(r.Kind,r.Path,r.Name))).Where(x=>x.Call!=null).GroupBy(x=>x.Call!.Value))
        {
            if(group.Key==LiveValues.SetMouse)
            {
                using var key=Registry.CurrentUser.OpenSubKey(LiveValues.Mouse);
                int? Number(string name)=>int.TryParse(key?.GetValue(name) as string,out int value) && value is >=0 and <=100 ? value : null;
                if(Number("MouseThreshold1") is { } first && Number("MouseThreshold2") is { } second && Number("MouseSpeed") is { } speed)
                {
                    var mouse=new MouseValues { First=first,Second=second,Speed=speed };
                    TellMouse(LiveValues.SetMouse,0,ref mouse,0);
                }
                continue;
            }
            var row=group.First().Row;
            // Without a saved value Windows uses its own default, and that is known only at sign-in.
            if(host.Read(row.Kind,row.Path,row.Name) is not { } now) continue;
            uint on=now is "s:On" or "s:1" ? 1u : 0u;
            if(group.Key==LiveValues.SetDrag) Tell(group.Key,on,0,0);
            else if(group.Key==LiveValues.SetArrange) Tell(group.Key,on,(nint)on,0);
            else Tell(group.Key,0,(nint)on,0);
        }
    }
}
