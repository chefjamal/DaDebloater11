using System.IO;
using System.Runtime.InteropServices;

namespace DaDebloater11;

// Counts only. Nothing is opened, moved or deleted.
public static class FreeSpace
{
    [StructLayout(LayoutKind.Sequential)]
    struct BinInfo { internal int Size; internal long Bytes,Items; }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHQueryRecycleBinW(string? root,ref BinInfo info);

    public static long? Bytes(TimeSpan limit)
    {
        var info=new BinInfo { Size=Marshal.SizeOf<BinInfo>() };
        long? total=SHQueryRecycleBinW(null,ref info)==0 ? info.Bytes : null;
        var until=DateTime.UtcNow+limit;
        try
        {
            var options=new EnumerationOptions { RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint };
            long sum=0;
            foreach(var file in new DirectoryInfo(Path.GetTempPath()).EnumerateFiles("*",options))
            {
                try { sum+=file.Length; } catch(IOException) { }
                if(DateTime.UtcNow>until) break; // A very full folder. The part counted so far is enough to act on.
            }
            total=(total ?? 0)+sum;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
        return total;
    }
}
