using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Cryptography;

namespace DaDebloater11;

public static class MachineReviewLauncher
{
    // Pin the reviewed client release as well as the publisher. No external configuration.
    const string ClientSha256="";
    public static bool Enrolled=>MaintenanceInstallation.Enrolled && ClientSha256.Length==64;

    public static async Task OpenReview(MachineId id,bool undo)
    {
        string argument=MachineCatalog.ReviewArgument(id,undo);
        if(!Enrolled || !PersonalSettings.IsPortable || !WindowsScanner.PersonalSession() ||
            !MachineCatalog.Supported(WindowsScanner.PersonalSnapshot(),DateOnly.FromDateTime(DateTime.Today)))
            throw new SecurityException();
        var image=MaintenanceInstallation.Image;
        MaintenanceInstallation.Verify();
        using var locked=File.Open(image,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(Convert.ToHexString(SHA256.HashData(locked))!=ClientSha256) throw new SecurityException();
        MaintenanceInstallation.Verify();
        var start=new ProcessStartInfo(image) { UseShellExecute=false,WorkingDirectory=MaintenanceInstallation.Folder };
        start.ArgumentList.Add(argument);
        using var client=Process.Start(start) ?? throw new IOException();
        await client.WaitForExitAsync();
        if(client.ExitCode!=0) throw new InvalidOperationException();
    }
}
