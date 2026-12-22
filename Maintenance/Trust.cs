using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;
using static DaDebloater11.Maintenance.Protocol;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace DaDebloater11.Maintenance;

internal static class Trust
{
    internal static bool Enrolled => MaintenanceInstallation.Enrolled;
    internal static string Folder => MaintenanceInstallation.Folder;
    internal static string Image => MaintenanceInstallation.Image;
    internal static void ValidateAcl(FileSystemSecurity acl)=>MaintenanceInstallation.ValidateAcl(acl);
    internal static void VerifySignature(string path)=>MaintenanceInstallation.VerifySignature(path);

    internal static string Sid()
    {
        using var id = WindowsIdentity.GetCurrent();
        return id.User?.Value ?? throw new UnauthorizedAccessException();
    }

    internal static bool Admin()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    internal static void Self(bool broker)
    {
        Require(Enrolled && Admin() == broker && Environment.Is64BitProcess &&
            OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) && Environment.UserInteractive &&
            Path.IsPathFullyQualified(Folder) && string.Equals(Image, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), Folder, StringComparison.OrdinalIgnoreCase));
        MaintenanceInstallation.Verify();
    }

    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint id);
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(
        SafeProcessHandle process, uint flags, StringBuilder name, ref int length);
    [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, uint pid);
    [DllImport("advapi32.dll")] static extern bool OpenProcessToken(SafeProcessHandle process, uint rights, out SafeAccessTokenHandle token);

    internal static void CheckServer(NamedPipeClientStream pipe, Process launched)
    {
        Require(GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var pid) && pid == launched.Id && !launched.HasExited);
    }

    internal static SafeProcessHandle CheckClient(NamedPipeServerStream pipe)
    {
        Require(GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var pid));
        var process = OpenProcess(0x1000, false, pid);
        try
        {
            var name = new StringBuilder(32768);
            var length = name.Capacity;
            Require(!process.IsInvalid && QueryFullProcessImageName(process, 0, name, ref length) &&
                name.ToString().Equals(Image, StringComparison.OrdinalIgnoreCase));
            using var peer = Process.GetProcessById(checked((int)pid));
            using var self = Process.GetCurrentProcess();
            Require(peer.SessionId == self.SessionId && !peer.HasExited);
            var sid = Sid();
            Require(OpenProcessToken(process, 8, out var token));
            using (token)
            using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
                Require(owner.User?.Value == sid && !new WindowsPrincipal(owner).IsInRole(WindowsBuiltInRole.Administrator));
            bool authorized = false;
            pipe.RunAsClient(() =>
            {
                using var caller = WindowsIdentity.GetCurrent(true);
                authorized = caller?.User?.Value == sid && caller.IsAuthenticated;
            });
            Require(authorized);
            VerifySignature(Image);
            return process;
        }
        catch { process.Dispose(); throw; }
    }
}
