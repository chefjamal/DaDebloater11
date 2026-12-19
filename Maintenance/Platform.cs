using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Windows.Management.Deployment;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal static class Platform
{
    internal static async Task<Snapshot> Scan()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        return await new WindowsScanner().ScanAsync(limit.Token).WaitAsync(limit.Token);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(IntPtr window, string text, string title, uint flags);

    internal static bool Ask(Ticket ticket, bool broker)
    {
        var verb = ticket.Request.Action == ActionKind.Remove ? "Remove registration" : "Restore registration";
        string notice = broker ? "Administrator approval for protected journal and System Restore. " :
            "Only this account will change. ";
        return MessageBoxW(IntPtr.Zero,
            $"{notice}\n\n{verb} for this user?\n{ticket.Original.Identity}\n\n" +
            "Removing an app can permanently delete local data and settings. Windows may remove unused dependencies. " +
            "Restoration can only re-register an available copy of the exact version. It cannot restore app data.\n\n" +
            $"Review code {Convert.ToHexString(Digest(ticket))[..12]}",
            "DaDebloater11 maintenance", 0x4 | 0x30 | 0x100) == 6;
    }

    // Windows exposes the NonRemovable flag through Get-AppxPackage. No caller text is interpolated.
    internal static async Task<string[]> Removable(CancellationToken token)
    {
        Require(!Trust.Admin());
        var folder = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0");
        var start = new ProcessStartInfo(Path.Combine(folder, "powershell.exe"))
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment["PSModulePath"] = Path.Combine(folder, "Modules");
        foreach (var arg in new[] {"-NoLogo","-NoProfile","-NonInteractive","-Command",
            @"$ErrorActionPreference='Stop'; Import-Module ($PSHOME+'\Modules\Appx\Appx.psd1'); "+
            "foreach ($app in Appx\\Get-AppxPackage) { if ($app.NonRemovable -is [bool] -and !$app.NonRemovable) { $app.PackageFullName } }"})
            start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new IOException();
        var output = child.StandardOutput.ReadToEndAsync(token);
        var errors = child.StandardError.ReadToEndAsync(token);
        await child.WaitForExitAsync(token);
        Require(child.ExitCode == 0 && string.IsNullOrWhiteSpace(await errors));
        return (await output).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    }

    internal static async Task Preflight(Ticket ticket, CancellationToken stop)
    {
        Trust.Self(false);
        var remove = ticket.Request.Action == ActionKind.Remove;
        if (remove) Require((await Removable(stop)).Count(id => id == ticket.Original.Identity) == 1);
        Policy.CheckState(ticket.Original, await Scan(), remove, DateOnly.FromDateTime(DateTime.UtcNow));
        Fresh(ticket, DateTimeOffset.UtcNow);
        stop.ThrowIfCancellationRequested();
    }

    // A user-scoped API call is not cancellable once started.
    internal static async Task Deploy(Ticket ticket)
    {
        Trust.Self(false);
        Fresh(ticket, DateTimeOffset.UtcNow);
        var manager = new PackageManager();
        var original = ticket.Original;
        bool remove = ticket.Request.Action == ActionKind.Remove;
        var result = remove ? await manager.RemovePackageAsync(original.Identity, RemovalOptions.None) :
            await manager.RegisterPackageByFullNameAsync(original.Identity, original.Dependencies, DeploymentOptions.None);
        Require(result.ExtendedErrorCode == null);
        Policy.CheckState(original, await Scan(), !remove, DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
