using Microsoft.Win32;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DaDebloater11;

public static partial class PersonalSettings
{
    const string LogPath=@"Software\DaDebloater11\Measurements";
    const string LogName="LocalChangesV1";
    static readonly byte[] LogEntropy=Encoding.UTF8.GetBytes("DaDebloater11/Changes/v1/"+Environment.MachineName);
    public static bool HistoryIncomplete { get; private set; }

    public static LoggedChange[]? ReadChanges()
    {
        using var key=Registry.CurrentUser.OpenSubKey(LogPath);
        var value=key?.GetValue(LogName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        if(value==null) return null;
        if(value is not byte[] { Length:>0 and <=52000 } data) throw new InvalidDataException();
        return LoggedChange.Decode(ProtectedData.Unprotect(data,LogEntropy,DataProtectionScope.CurrentUser));
    }

    static void WriteChanges(LoggedChange[] rows)
    {
        var data=JsonSerializer.SerializeToUtf8Bytes(rows);
        _=LoggedChange.Decode(data);
        using var key=Registry.CurrentUser.CreateSubKey(LogPath);
        key.SetValue(LogName,ProtectedData.Protect(data,LogEntropy,DataProtectionScope.CurrentUser),RegistryValueKind.Binary);
        key.Flush();
        if(ReadChanges()?.SequenceEqual(rows)!=true) throw new IOException();
    }

    public static void SetChangeHistory(bool enable)=>Locked(_=>
    {
        if(enable)
        {
            if(ReadChanges()==null) WriteChanges([]);
        }
        else
        {
            using var key=Registry.CurrentUser.OpenSubKey(LogPath,true);
            key?.DeleteValue(LogName,false);
            if(ReadChanges()!=null) throw new IOException();
        }
        HistoryIncomplete=false;
    });

    // Called inside Locked after verification. A reporting error must never trigger another write to Windows settings.
    static void RecordChanges(IEnumerable<LoggedChange> rows)
    {
        try
        {
            if(ReadChanges() is {} prior) WriteChanges(LoggedChange.Append(prior,rows));
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { HistoryIncomplete=true; }
    }

    static void RecordPreferences(IEnumerable<Change> changes)=>RecordChanges(changes.Where(x=>x.From!=x.To)
        .Select(x=>new LoggedChange(DateTimeOffset.UtcNow,ChangeArea.Preference,x.Id.ToString(),x.Undo)));
}
