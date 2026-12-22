using System.IO;

namespace DaDebloater11;

// What the administrator step may start with. Nothing here comes from the account's own environment.
public static class CleanStart
{
    public const string Starter="DaDebloater11.Admin.exe",App="DaDebloater11.exe";

    // The app checks the names against its compiled list. This only keeps the shape fixed.
    public static bool Accepts(string[] args) => args.Length==2 && (args[0] is "--admin-apply" or "--admin-undo" or "--admin-once") &&
        args[1].Length is >0 and <=30000 && args[1].All(c=>char.IsAsciiLetterOrDigit(c) || c==',');

    // A short fixed list with values asked from Windows itself. DOTNET_, CORECLR_, COMPlus_, PATH and TEMP of the account never pass.
    public static Dictionary<string,string> Variables()
    {
        static string Folder(Environment.SpecialFolder id)=>Environment.GetFolderPath(id);
        string windows=Folder(Environment.SpecialFolder.Windows),system=Environment.SystemDirectory,profile=Folder(Environment.SpecialFolder.UserProfile);
        // SystemTemp is closed to standard users. Windows tools such as DISM unpack libraries into the temporary folder.
        string temp=Path.Combine(windows,"SystemTemp");
        if(!Directory.Exists(temp)) temp=Path.Combine(windows,"Temp");
        return new(StringComparer.OrdinalIgnoreCase)
        {
            ["SystemRoot"]=windows,["windir"]=windows,["SystemDrive"]=Path.GetPathRoot(windows)!.TrimEnd('\\'),["ComSpec"]=Path.Combine(system,"cmd.exe"),
            ["PATH"]=$"{system};{windows};{Path.Combine(system,"Wbem")}",["PATHEXT"]=".COM;.EXE;.BAT;.CMD",["TEMP"]=temp,["TMP"]=temp,
            ["ProgramFiles"]=Folder(Environment.SpecialFolder.ProgramFiles),["ProgramW6432"]=Folder(Environment.SpecialFolder.ProgramFiles),
            ["ProgramFiles(x86)"]=Folder(Environment.SpecialFolder.ProgramFilesX86),["CommonProgramFiles"]=Folder(Environment.SpecialFolder.CommonProgramFiles),
            ["ProgramData"]=Folder(Environment.SpecialFolder.CommonApplicationData),["ALLUSERSPROFILE"]=Folder(Environment.SpecialFolder.CommonApplicationData),
            ["USERPROFILE"]=profile,["APPDATA"]=Folder(Environment.SpecialFolder.ApplicationData),["LOCALAPPDATA"]=Folder(Environment.SpecialFolder.LocalApplicationData),
            ["USERNAME"]=Environment.UserName,["COMPUTERNAME"]=Environment.MachineName,["OS"]="Windows_NT",["PROCESSOR_ARCHITECTURE"]="AMD64",
            ["NUMBER_OF_PROCESSORS"]=Environment.ProcessorCount.ToString()
        };
    }
}
