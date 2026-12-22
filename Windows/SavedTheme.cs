using Microsoft.Win32;

namespace DaDebloater11;

// The chosen colors of this app. Nothing of Windows itself.
public static class SavedTheme
{
    const string Path=@"Software\DaDebloater11";
    public static string? Load()
    {
        try { using var key=Registry.CurrentUser.OpenSubKey(Path); return key?.GetValue("Theme") as string; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { return null; }
    }
    public static void Save(string name)
    {
        try { using var key=Registry.CurrentUser.CreateSubKey(Path); key.SetValue("Theme",name,RegistryValueKind.String); key.Save(); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { } // The colors still change for this run.
    }
}
