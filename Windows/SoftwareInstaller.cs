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

    public static async Task<int> Install(Software item, bool machineApproved, PackageOperation operation = PackageOperation.Install, bool uninstallApproved=false)
    {
        if (operation != PackageOperation.Detect && item.Machine && !machineApproved) throw new InvalidOperationException("Machine installation requires confirmation.");
        var arguments = SoftwareCatalog.InstallArguments(item,operation);
        if(operation==PackageOperation.Remove && (!uninstallApproved || machineApproved))
            throw new InvalidOperationException("Separate current-user confirmation required.");
        if(operation==PackageOperation.Remove && await Install(item,false,PackageOperation.Detect)!=0)
            throw new InvalidOperationException("Current user installation not verified.");
        if (!WindowsScanner.PersonalSession()) throw new InvalidOperationException("Unsupported session.");
        var file = Resolve();
        if (!await CheckSource(file) || Resolve() != file || !WindowsScanner.PersonalSession())
            throw new InvalidOperationException("Could not verify WinGet or the current session.");
        var start = StartInfo(file,arguments);
        if (operation == PackageOperation.Detect) start.CreateNoWindow = true;
        using var process = Process.Start(start) ?? throw new IOException();
        if (operation == PackageOperation.Detect)
        {
            try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(45)); }
            catch (TimeoutException) { if (!process.HasExited) process.Kill(); throw; }
            return process.ExitCode;
        }
        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}
