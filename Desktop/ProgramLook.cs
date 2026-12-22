using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DaDebloater11;

// Icon and readable name of a running program, taken from its own file.
sealed record ProgramLook(string Title,ImageSource? Icon,bool Windows)
{
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern uint ExtractIconExW(string file,int index,out nint large,nint small,uint count);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);

    static readonly Dictionary<string,string> Known=new(StringComparer.OrdinalIgnoreCase)
    {
        ["System"]="Windows core",["Registry"]="Windows registry",["Memory Compression"]="Compressed memory",["svchost"]="Windows services",["dwm"]="Desktop and window effects",
        ["csrss"]="Windows session",["explorer"]="File Explorer and taskbar",["MsMpEng"]="Microsoft Defender",["Secure System"]="Protected Windows memory"
    };

    public static ProgramLook Read(string name,int id)
    {
        var file=ProgramFile.Of(id);
        bool windows=file==null || file.Path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows),StringComparison.OrdinalIgnoreCase);
        string title=Known.TryGetValue(name,out var known) ? known : file is { Title.Length: >0 and <=80 } ? file.Title : name;
        ImageSource? icon=null;
        if(file!=null && ExtractIconExW(file.Path,0,out var handle,0,1)!=0 && handle!=0)
            try { icon=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions()); icon.Freeze(); }
            catch(Exception ex) when(ex is COMException or ArgumentException) { }
            finally { DestroyIcon(handle); }
        return new(title,icon,windows);
    }
}
