using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace DaDebloater11;

public static class SoftwareInstaller
{
    internal static string Resolve()
    {
        using var user = WindowsIdentity.GetCurrent();
        const string family = "Microsoft.DesktopAppInstaller_8wekyb3d8bbwe";
        var package = new PackageManager().FindPackagesForUser(user.User!.Value, family)
            .SingleOrDefault(p => !p.IsResourcePackage && !p.IsFramework && !p.IsBundle && p.Id.FamilyName == family);
        if (package == null || package.SignatureKind is not (PackageSignatureKind.Store or PackageSignatureKind.System) ||
            package.IsDevelopmentMode || !package.Status.VerifyIsOK()) throw new IOException("App Installer unavailable.");
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps",package.Id.FullName);
        var file = Path.Combine(folder,"winget.exe");
        if (!string.Equals(folder,package.InstalledLocation.Path,StringComparison.OrdinalIgnoreCase) ||
            File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint) ||
            File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Unexpected WinGet location.");
        return file;
    }

    static ProcessStartInfo StartInfo(string file,string[] arguments)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute=false, WorkingDirectory=Path.GetDirectoryName(file)! };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    static async Task<bool> CheckSource(string file)
    {
        var info = StartInfo(file,["source","export","--name","winget"]);
        info.RedirectStandardOutput = true;
        info.CreateNoWindow = true;
        using var process = Process.Start(info) ?? throw new IOException();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var buffer = new char[16385];
        try
        {
            int count = await process.StandardOutput.ReadBlockAsync(buffer.AsMemory(),deadline.Token);
            if (count == buffer.Length) return false;
            await process.WaitForExitAsync(deadline.Token);
            return process.ExitCode == 0 && SoftwareCatalog.OfficialSource(new string(buffer,0,count));
        }
        finally { if (!process.HasExited) process.Kill(); }
    }

    public static async Task<string> Install(Software item)
    {
        var arguments = SoftwareCatalog.InstallArguments(item);
        if (!WindowsScanner.PersonalSession()) return "Installation requires a supported personal PC and a non-elevated session.";
        var file = Resolve();
        if (!await CheckSource(file) || Resolve() != file) return "Could not verify Microsoft’s WinGet source. No installation started.";
        using var process = Process.Start(StartInfo(file,arguments)) ?? throw new IOException();
        await process.WaitForExitAsync();
        return process.ExitCode == 0 ? $"WinGet completed for {item.Name}. Check Installed apps." :
            $"WinGet returned 0x{process.ExitCode:X8} for {item.Name}. Check whether it is already installed or a user installer is available.";
    }
}
