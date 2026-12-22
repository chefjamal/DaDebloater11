using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace DaDebloater11;

// Where a running program is stored and what it calls itself. Reads only, and the path is never shown or saved.
public sealed record ProgramFile(string Path,string Title)
{
    [DllImport("kernel32.dll")] static extern nint OpenProcess(uint access,bool inherit,int id);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint process,uint flags,StringBuilder name,ref uint length);

    public static ProgramFile? Of(int id)
    {
        nint process=OpenProcess(0x1000,false,id); // Limited information only.
        if(process==0) return null;
        string path;
        try
        {
            var name=new StringBuilder(1024);
            uint length=1024;
            if(!QueryFullProcessImageNameW(process,0,name,ref length)) return null;
            path=name.ToString();
        }
        finally { CloseHandle(process); }
        try { return new(path,AppInventory.Clean(FileVersionInfo.GetVersionInfo(path).FileDescription)); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) { return new(path,""); }
    }
}
