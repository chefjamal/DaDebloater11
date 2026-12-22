using Microsoft.Win32;
using System.IO;

namespace DaDebloater11;

// Kept on this PC for this account, so the page does not forget a check when the app closes.
public static class SavedDriverAnswer
{
    const string Place=@"Software\DaDebloater11\Drivers";
    public static DriverAnswer? Load(DriverInventory hardware)
    {
        if(hardware.Partial) return null;
        try
        {
            using var key=Registry.CurrentUser.OpenSubKey(Place);
            return DriverAnswer.Read(key?.GetValue("Answer") as string,hardware.Devices,DateTime.UtcNow);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }
    public static void Save(DriverAnswer answer)
    {
        try
        {
            using var key=Registry.CurrentUser.CreateSubKey(Place);
            key.SetValue("Answer",answer.Pack(),RegistryValueKind.String);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { } // Only the memory is lost.
    }
}
