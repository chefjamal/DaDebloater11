using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DaDebloater11;

// A Logitech receiver only calls itself "USB Receiver". This asks what is paired with it for its name and kind, over
// HID++ (features 0x0000 and 0x0005). These are questions only. No setting of the device is read or changed.
static class LogitechNames
{
    [StructLayout(LayoutKind.Sequential)] struct Caps
    {
        internal ushort Usage,UsagePage,Input,Output,Feature;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] internal ushort[] Reserved;
        internal ushort A,B,C,D,E,F,G,H,I,J;
    }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid id);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle file,out nint data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(nint data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(nint data,out Caps caps);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint length,in Guid type,string? device,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(in Guid type,string? device,[Out] char[] list,uint length,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFileW(string name,uint access,uint share,nint security,uint creation,uint flags,nint template);

    const byte Long=0x11,Mine=0x0D;
    const int Size=20;

    internal static List<Peripheral> Read()
    {
        List<Peripheral> found=[];
        HidD_GetHidGuid(out var type);
        if(CM_Get_Device_Interface_List_SizeW(out var length,type,null,0)!=0 || length<2) return found;
        var letters=new char[length];
        if(CM_Get_Device_Interface_ListW(type,null,letters,length,0)!=0) return found;
        var paths=new string(letters).Split('\0',StringSplitOptions.RemoveEmptyEntries).Where(p=>p.Contains("vid_046d&pid_c5",StringComparison.OrdinalIgnoreCase));
        // Each receiver is asked at the same time, for a moment only.
        foreach(var names in Task.WhenAll(paths.Take(16).Select(p=>Task.Run(()=>Ask(p)))).GetAwaiter().GetResult()) found.AddRange(names);
        return found;
    }

    static async Task<List<Peripheral>> Ask(string path)
    {
        List<Peripheral> found=[];
        try
        {
            using var file=CreateFileW(path,0xC0000000,3,0,3,0x40000000,0);
            if(file.IsInvalid || !HidD_GetPreparsedData(file,out var data)) return found;
            Caps caps;
            try { if(HidP_GetCaps(data,out caps)!=0x110000) return found; } finally { HidD_FreePreparsedData(data); }
            if(caps.UsagePage<0xFF00 || caps.Output!=Size || caps.Input!=Size) return found;
            using var stream=new FileStream(file,FileAccess.ReadWrite,1,true);
            for(byte slot=1;slot<=2;slot++)
            {
                if(await Query(stream,slot,0,0,0x00,0x05) is not { } root || root[4]==0) continue;
                byte feature=root[4];
                if(await Query(stream,slot,feature,0) is not { } count || count[4] is 0 or >64) continue;
                var name=new StringBuilder();
                while(name.Length<count[4] && await Query(stream,slot,feature,1,(byte)name.Length) is { } part)
                    name.Append(Encoding.ASCII.GetString(part,4,Math.Min(16,count[4]-name.Length)));
                PeripheralKind? kind=(await Query(stream,slot,feature,2))?[4] switch { 0 or 2=>PeripheralKind.Keyboard, 3 or 4 or 5=>PeripheralKind.Mouse, 8=>PeripheralKind.Speaker, 11 or 12=>PeripheralKind.Controller, _=>null };
                if(kind is { } known) found.Add(new(known,AppInventory.Clean(name.ToString().TrimEnd('\0'))));
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ObjectDisposedException or OperationCanceledException) { }
        return found;
    }

    static async Task<byte[]?> Query(FileStream stream,byte slot,byte feature,byte function,params byte[] values)
    {
        byte call=(byte)(function<<4|Mine);
        var ask=new byte[Size];
        (ask[0],ask[1],ask[2],ask[3])=(Long,slot,feature,call);
        values.CopyTo(ask,4);
        using var limit=new CancellationTokenSource(400);
        try
        {
            await stream.WriteAsync(ask,limit.Token);
            var answer=new byte[Size];
            // Movements and answers to other programs arrive here too, so only the matching one counts.
            while(await stream.ReadAsync(answer,limit.Token)>0)
                if(answer[1]==slot && answer[2]==feature && answer[3]==call) return answer;
                else if(answer[1]==slot && answer[2]==0xFF && answer[3]==feature) return null;
        }
        catch(Exception ex) when(ex is IOException or OperationCanceledException) { }
        return null;
    }
}
