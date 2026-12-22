using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace DaDebloater11;

// Things plugged into this PC. Reads names only, from Windows itself. Serial numbers and addresses are never read out.
public static class PeripheralScan
{
    [StructLayout(LayoutKind.Sequential)] struct PropertyKey { internal Guid Set; internal uint Id; }
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node,string id,uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent,uint node,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint node,StringBuilder id,int length,uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_DevNode_PropertyW(uint node,in PropertyKey key,out uint type,[Out] byte[] data,ref uint size,uint flags);
    // The name the product itself reports, and the name Windows shows for it.
    static readonly PropertyKey Reported=new() { Set=new("540b947e-8b40-45bc-a8a2-6a0b894cbda2"),Id=4 },Friendly=new() { Set=new("a45c254e-df1c-4efd-8020-67d146a850e0"),Id=14 };

    static string? Text(uint node,PropertyKey key)
    {
        var data=new byte[1024];
        uint size=(uint)data.Length;
        return CM_Get_DevNode_PropertyW(node,key,out var type,data,ref size,0)==0 && type==18 && size is >2 and <=1024
            ? AppInventory.Clean(Encoding.Unicode.GetString(data,0,(int)size).TrimEnd('\0')) : null;
    }

    // Goes from one function of a device up to the product, and stops before the hub or radio it hangs on.
    static (string Product,string Name)? Product(string id)
    {
        if(CM_Locate_DevNodeW(out var node,id,0)!=0) return null;
        (string,string)? best=null;
        for(int step=0;step<6;step++)
        {
            var text=new StringBuilder(400);
            if(CM_Get_Device_IDW(node,text,text.Capacity,0)!=0) break;
            string own=text.ToString();
            bool usb=own.StartsWith(@"USB\VID_",StringComparison.OrdinalIgnoreCase),blue=own.StartsWith(@"BTHENUM\DEV_",StringComparison.OrdinalIgnoreCase) || own.StartsWith(@"BTHLE\DEV_",StringComparison.OrdinalIgnoreCase);
            if(usb || blue)
            {
                string? name=blue ? Text(node,Friendly) ?? Text(node,Reported) : Text(node,Reported);
                if(Peripherals.Named(name)) best=(own,name!);
                // An interface of a USB product has &MI_ in its id. Its parent is the product itself.
                if(blue || !own.Contains("&MI_",StringComparison.OrdinalIgnoreCase)) break;
            }
            if(CM_Get_Parent(out node,node,0)!=0) break;
        }
        return best;
    }

    static void Try(Action read) { try { read(); } catch(Exception ex) when(ex is not OutOfMemoryException) { } }

    static string Text(object row,string name) => ((object?)((dynamic)row).Properties_.Item(name).Value)?.ToString() ?? "";

    public static IEnumerable<Peripheral> Read()
    {
        List<Peripheral> found=[];
        Try(()=>
        {
            dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true)!)!;
            Try(()=>
            {
                foreach(dynamic row in locator.ConnectServer(".",@"root\wmi").ExecQuery("SELECT UserFriendlyName FROM WmiMonitorID WHERE Active=True"))
                    if(row.Properties_.Item("UserFriendlyName").Value is Array letters)
                        found.Add(new(PeripheralKind.Monitor,AppInventory.Clean(new string([..letters.Cast<object>().Select(x=>(char)Convert.ToInt32(x,System.Globalization.CultureInfo.InvariantCulture)).TakeWhile(c=>c!=0)]))));
            });
            dynamic service=locator.ConnectServer(".",@"root\cimv2");
            Try(()=>
            {
                var parts=new List<(string Id,string Name,string Class)>();
                foreach(dynamic row in service.ExecQuery("SELECT DeviceID,Name,PNPClass FROM Win32_PnPEntity WHERE Present=True AND (PNPClass='Mouse' OR PNPClass='Keyboard' OR PNPClass='Camera' OR PNPClass='Image' OR PNPClass='HIDClass' OR PNPClass='XnaComposite' OR PNPClass='XboxComposite')"))
                    parts.Add((Text(row,"DeviceID"),Text(row,"Name"),Text(row,"PNPClass")));
                var products=new Dictionary<string,(string Name,PeripheralKind Kind,string Id)>(StringComparer.OrdinalIgnoreCase);
                foreach(var (id,name,kind) in parts)
                {
                    PeripheralKind? wanted=kind switch
                    {
                        "Mouse"=>PeripheralKind.Mouse, "Keyboard"=>PeripheralKind.Keyboard, "Camera"=>PeripheralKind.Camera, "XnaComposite" or "XboxComposite"=>PeripheralKind.Controller,
                        "Image" when id.StartsWith(@"USB\",StringComparison.OrdinalIgnoreCase)=>PeripheralKind.Camera,
                        "HIDClass" when name.Contains("game controller",StringComparison.OrdinalIgnoreCase)=>PeripheralKind.Controller, _=>null
                    };
                    if(wanted is not { } use) continue;
                    var product=Product(id);
                    if(product==null) { if(use is PeripheralKind.Camera or PeripheralKind.Controller) found.Add(new(use,AppInventory.Clean(name))); continue; }
                    // The first interface (MI_00) tells what the product mainly is.
                    if(!products.TryGetValue(product.Value.Product,out var old) || string.CompareOrdinal(id[(id.IndexOf('\\')+1)..],old.Id)<0)
                        products[product.Value.Product]=(product.Value.Name,use,id[(id.IndexOf('\\')+1)..]);
                }
                found.AddRange(products.Values.Select(p=>new Peripheral(Peripherals.Decide(p.Name,p.Kind),p.Name)));
            });
            Try(()=>
            {
                foreach(dynamic row in service.ExecQuery("SELECT Name,PortName FROM Win32_Printer"))
                    if(Text(row,"PortName") is not ("PORTPROMPT:" or "nul:" or "NUL:" or "SHRFAX:" or "FILE:"))
                        found.Add(new(PeripheralKind.Printer,AppInventory.Clean(Text(row,"Name"))));
            });
            Try(()=>
            {
                foreach(dynamic row in service.ExecQuery(@"SELECT DeviceID,Name FROM Win32_PnPEntity WHERE Present=True AND PNPClass='Bluetooth' AND (DeviceID LIKE 'BTHENUM\\DEV[_]%' OR DeviceID LIKE 'BTHLE\\DEV[_]%')"))
                    if(Connected(Text(row,"DeviceID"))) found.Add(new(PeripheralKind.Bluetooth,AppInventory.Clean(Text(row,"Name"))));
            });
        });
        Try(()=>found.AddRange(LogitechNames.Read()));
        foreach(var (folder,kind) in new[]{("Render",PeripheralKind.Speaker),("Capture",PeripheralKind.Microphone)})
            Try(()=>
            {
                using var list=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\"+folder);
                foreach(var id in list?.GetSubKeyNames() ?? [])
                {
                    using var point=list!.OpenSubKey(id);
                    if(point?.GetValue("DeviceState") is not 1) continue;
                    using var words=point.OpenSubKey("Properties");
                    // "Speakers" and the device behind it, such as "Realtek(R) Audio".
                    string end=AppInventory.Clean(words?.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2")?.ToString()),device=AppInventory.Clean(words?.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6")?.ToString());
                    found.Add(Peripherals.Named(end) ? new(kind,end,Peripherals.Named(device) ? device : "") : new(kind,device,kind==PeripheralKind.Microphone && end=="Microphone" ? "" : end));
                }
            });
        return Peripherals.Shown(found);
    }

    // DEVPKEY_Device_IsConnected. Paired but absent devices stay out.
    static bool Connected(string id)
    {
        if(CM_Locate_DevNodeW(out var node,id,0)!=0) return false;
        var data=new byte[4];
        uint size=4;
        return CM_Get_DevNode_PropertyW(node,new PropertyKey { Set=new("83da6326-97a6-4088-9453-a1923f573b29"),Id=15 },out _,data,ref size,0)==0 && data[0]!=0;
    }
}
