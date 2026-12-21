using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace DaDebloater11;

public sealed record LayoutReview(string Original,string Target,Guid Token,bool Restoring);

public static partial class PersonalSettings
{
    const string PinFlag="ConfigureStartPins", PinFile="ConfigureStartPinsJSON";
    static string LayoutFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DaDebloater11","Layouts");
    static string LayoutPath(Guid token) => Path.Combine(LayoutFolder,token.ToString("N")+".json");
    public static LayoutReview? PendingLayout => ShellReceipt("Layout") is byte[] data ?
        JsonSerializer.Deserialize<LayoutReview>(data) ?? throw new InvalidDataException() : null;

    static void CheckLayout()
    {
        CheckStartPolicy(PinFlag);
        CheckStartPolicy(PinFile);
        using var key = Registry.CurrentUser.OpenSubKey(StartPolicy);
        if (key?.GetValue("LockedStartLayout")!=null || key?.GetValue("StartLayoutFile")!=null)
            throw new InvalidOperationException("Existing Start layout is managed.");
        if (LayoutFolder.Contains('%') || !Path.IsPathFullyQualified(LayoutFolder) || LayoutFolder.StartsWith(@"\\",StringComparison.Ordinal))
            throw new InvalidOperationException();
        foreach (var dir in new[] { Directory.GetParent(LayoutFolder)!.FullName, LayoutFolder })
            if (Directory.CreateDirectory(dir).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
    }

    public static string ExportPins()
    {
        CheckLayout();
        var folder = Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0");
        var path = LayoutPath(Guid.NewGuid());
        var start = new ProcessStartInfo(Path.Combine(folder,"powershell.exe"))
            { UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder };
        start.Environment["PSModulePath"]=Path.Combine(folder,"Modules");
        start.Environment["DDB_EXPORT_LAYOUT"]=path;
        foreach (var arg in new[] { "-NoLogo","-NoProfile","-NonInteractive","-Command",
            "$ErrorActionPreference='Stop'; Import-Module ($PSHOME+'\\Modules\\StartLayout\\StartLayout.psd1'); StartLayout\\Export-StartLayout -Path $env:DDB_EXPORT_LAYOUT" })
            start.ArgumentList.Add(arg);
        using var process=Process.Start(start) ?? throw new IOException();
        if (!process.WaitForExit(20000)) { process.Kill(); throw new TimeoutException(); }
        if (process.ExitCode!=0) throw new InvalidOperationException("Windows could not export the Start layout.");
        try
        {
            if (new FileInfo(path) is not { Length: >0 and <=131072 } file || file.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidDataException();
            return StartPins.Encode(StartPins.Parse(File.ReadAllText(path)));
        }
        finally { File.Delete(path); }
    }

    static void QueueLayout(RegistryKey key,LayoutReview plan)
    {
        if (key.GetValue(PinFlag)!=null || key.GetValue(PinFile)!=null) throw new InvalidOperationException("Existing Start policy preserved.");
        var file=LayoutPath(plan.Token);
        var json=plan.Restoring ? plan.Original : plan.Target;
        using (var stream = new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            stream.Write(Encoding.UTF8.GetBytes(json));
            stream.Flush(true);
        }
        SaveShell("Layout",JsonSerializer.SerializeToUtf8Bytes(plan));
        if (PendingLayout!=plan || File.ReadAllText(file)!=json || key.GetValue(PinFlag)!=null || key.GetValue(PinFile)!=null)
            throw new InvalidOperationException();
        key.SetValue(PinFile,file,RegistryValueKind.ExpandString);
        key.SetValue(PinFlag,1,RegistryValueKind.DWord);
        key.Flush();
        if (key.GetValue(PinFlag) is not 1 || !Equals(key.GetValue(PinFile),file)) throw new IOException();
    }

    public static void RemovePins(string original,StartPin[] remove) => Locked(_ =>
    {
        var target = StartPins.Filter(original,remove);
        if (PendingLayout!=null || ExportPins()!=original) throw new InvalidOperationException("Layout changed. Review again.");
        using var key=Registry.CurrentUser.CreateSubKey(StartPolicy);
        QueueLayout(key,new(original,target,Guid.NewGuid(),false));
    });

    // Retire only policy values that still point at the file created for this receipt.
    static void ClearLayoutPolicy(RegistryKey key,LayoutReview expected)
    {
        var file = LayoutPath(expected.Token);
        var path = key.GetValue(PinFile,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        var flag = key.GetValue(PinFlag);
        if ((path!=null && !Equals(path,file)) || (flag!=null && (flag is not 1 || path==null)))
            throw new InvalidOperationException("The Start policy changed outside the app.");
        if (flag!=null) key.DeleteValue(PinFlag);
        if (path!=null) key.DeleteValue(PinFile);
        key.Flush();
        if (key.GetValue(PinFlag)!=null || key.GetValue(PinFile)!=null) throw new IOException();
        if (File.Exists(file) && !File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) File.Delete(file);
    }

    public static void ReleaseLayout(LayoutReview expected) => Locked(_ =>
    {
        CheckLayout();
        if (PendingLayout!=expected) throw new InvalidOperationException();
        using var key=Registry.CurrentUser.OpenSubKey(StartPolicy,true) ?? throw new IOException();
        ClearLayoutPolicy(key,expected);
        SaveShell("Layout",null);
    });

    public static void FinishLayout(LayoutReview expected,bool undo) => Locked(_ =>
    {
        var current = ExportPins();
        if (PendingLayout!=expected || (current!=expected.Target && current!=expected.Original))
            throw new InvalidOperationException("Start changed elsewhere. No pins overwritten.");
        using var key=Registry.CurrentUser.OpenSubKey(StartPolicy,true) ?? throw new IOException();
        if (!undo && current!=(expected.Restoring ? expected.Original : expected.Target))
            throw new InvalidOperationException("Sign out and back in first, then verify the layout.");
        ClearLayoutPolicy(key,expected);
        if (undo && current!=expected.Original)
            QueueLayout(key,expected with { Restoring=true,Token=Guid.NewGuid() });
        else if (current==expected.Original) SaveShell("Layout",null);
    });
}
