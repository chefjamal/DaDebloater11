using Microsoft.Win32;
using System.Collections.Immutable;
using System.IO;

namespace DaDebloater11;

// Health findings the user no longer wants to see. Only names and readings the app itself showed are kept, for this account.
public static class DismissedFindings
{
    const string Place=@"Software\DaDebloater11\Dismissed";
    public static ImmutableDictionary<string,string> Load()
    {
        using var key=Registry.CurrentUser.OpenSubKey(Place);
        return key==null ? ImmutableDictionary<string,string>.Empty : key.GetValueNames().Take(64).Where(n=>key.GetValue(n) is string)
            .ToImmutableDictionary(n=>n,n=>(string)key.GetValue(n)!);
    }
    public static void Save(string label,string? mark)
    {
        using var key=Registry.CurrentUser.CreateSubKey(Place);
        if(mark==null) key.DeleteValue(label,false); else key.SetValue(label,mark,RegistryValueKind.String);
        key.Save();
        if(key.GetValue(label) as string!=mark) throw new IOException();
    }
}
