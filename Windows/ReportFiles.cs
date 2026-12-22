using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace DaDebloater11;

public static class ReportFiles
{
    internal static void Validate(string path, string extension)
    {
        var stem = Path.GetFileName(path).Split('.')[0].TrimEnd().ToUpperInvariant();
        if (stem is "CON" or "NUL" or "PRN" or "AUX" or "CONIN$" or "CONOUT$" ||
            (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
                "0123456789¹²³".Contains(stem[^1])))
            throw new InvalidDataException("Choose a regular file name.");
        if (!Path.IsPathFullyQualified(path) || path.Length > 1024 || path.StartsWith(@"\\") ||
            path.Contains('/') || path.AsSpan(2).Contains(':') ||
            !Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase) ||
            Path.GetFullPath(path) != path || new DriveInfo(Path.GetPathRoot(path)!).DriveType != DriveType.Fixed)
            throw new InvalidDataException("Choose a local file on a fixed drive.");
        for (var dir = new FileInfo(path).Directory; dir != null; dir = dir.Parent)
            if (!dir.Exists || dir.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidDataException("Choose a local folder without links.");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder path, uint size, uint flags);
    static void CheckHandle(FileStream file, string path)
    {
        var final = new StringBuilder(2048);
        var length = GetFinalPathNameByHandle(file.SafeFileHandle, final, (uint)final.Capacity, 0);
        if (!file.CanSeek || length == 0 || length >= final.Capacity ||
            !string.Equals(final.ToString(), @"\\?\" + path, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unexpected file location.");
    }

    public static byte[] ReadCapture(string path, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        Validate(path, ".csv");
        var attributes = File.GetAttributes(path);
        if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.Directory)) != 0)
            throw new InvalidDataException("Choose a local CSV without links.");
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        CheckHandle(file, path);
        if (file.Length is 0 or > FrameAnalysis.Limit) throw new InvalidDataException("Choose a CSV up to 32 MiB.");
        byte[] bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }

    public static byte[] ReadAppList(string path)
    {
        Validate(path,".json");
        if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.Directory))!=0)
            throw new InvalidDataException();
        using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        CheckHandle(file,path);
        if(file.Length is 0 or >65536) throw new InvalidDataException();
        byte[] data=new byte[file.Length];
        file.ReadExactly(data);
        return data;
    }

    public static void Export(string path, byte[] json)
    {
        Validate(path, ".json");
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        CheckHandle(file, path);
        file.Write(json);
        file.Flush(true);
    }
}
