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
    // Deliberately unenrolled until signing, installation review and a disposable Windows 11 run.
    // No CLI, registry, environment or configuration override.
    const string ApprovedCertificateSha256 = "";
    internal static bool Enrolled => ApprovedCertificateSha256.Length == 64;
    internal static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "DaDebloater11");
    internal static readonly string Image = Path.Combine(Folder, "DaDebloater11.Maintenance.exe");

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
        Require(!File.GetAttributes(Path.GetDirectoryName(Folder)!).HasFlag(FileAttributes.ReparsePoint));
        CheckInstallation(new DirectoryInfo(Folder));
        CheckInstallation(new FileInfo(Image));
        CheckInstallation(new FileInfo(Path.Combine(Folder, "maintenance.lock")));
        // The signed distribution must bundle its managed code in the authenticated image.
        Require(!Directory.EnumerateFiles(Folder).Any(p => p != Image && p != Path.Combine(Folder, "maintenance.lock")));
        Require(!Directory.EnumerateDirectories(Folder).Any());
        VerifySignature(Image);
    }

    internal static void CheckInstallation(FileSystemInfo node)
    {
        Require(node.Exists && !node.Attributes.HasFlag(FileAttributes.ReparsePoint));
        FileSystemSecurity acl = node is DirectoryInfo dir ? dir.GetAccessControl() : ((FileInfo)node).GetAccessControl();
        ValidateAcl(acl);
    }

    internal static void ValidateAcl(FileSystemSecurity acl)
    {
        static bool Trusted(IdentityReference? id) => id is SecurityIdentifier sid &&
            (sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid));
        Require(Trusted(acl.GetOwner(typeof(SecurityIdentifier))) && acl.AreAccessRulesProtected);
        const FileSystemRights readOnly = FileSystemRights.ReadAndExecute | FileSystemRights.Synchronize;
        foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            if (rule.AccessControlType == AccessControlType.Allow && !Trusted(rule.IdentityReference))
                Require((rule.FileSystemRights & ~readOnly) == 0);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileSpec
    {
        public uint Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string Path;
        public IntPtr Handle, Subject;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TrustData
    {
        public uint Size;
        public IntPtr Policy, Sip;
        public uint UI, Revocation, Choice;
        public IntPtr File;
        public uint Action;
        public IntPtr State, Url;
        public uint Flags, Context;
        public IntPtr Settings;
    }
    [DllImport("wintrust.dll", ExactSpelling = true)]
    static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);
    [DllImport("wintrust.dll")] static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
    [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr provider, uint index, bool counter, uint counterIndex);
    [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer, uint index);

    [StructLayout(LayoutKind.Sequential)]
    struct ProviderCertHeader { public uint Size; public IntPtr Certificate; }
    [StructLayout(LayoutKind.Sequential)]
    struct CertificateHeader { public uint Encoding; public IntPtr Bytes; public int Size; }

    static string VerifiedSigner(IntPtr state)
    {
        Require(state != IntPtr.Zero);
        var provider = WTHelperProvDataFromStateData(state);
        Require(provider != IntPtr.Zero);
        var signer = WTHelperGetProvSignerFromChain(provider, 0, false, 0);
        Require(signer != IntPtr.Zero);
        var ptr = WTHelperGetProvCertFromChain(signer, 0);
        Require(ptr != IntPtr.Zero);
        var providerCert = Marshal.PtrToStructure<ProviderCertHeader>(ptr);
        Require(providerCert.Size >= Marshal.SizeOf<ProviderCertHeader>() && providerCert.Certificate != IntPtr.Zero);
        var cert = Marshal.PtrToStructure<CertificateHeader>(providerCert.Certificate);
        Require(cert.Size is > 0 and <= 65536 && cert.Bytes != IntPtr.Zero);
        var bytes = new byte[cert.Size];
        Marshal.Copy(cert.Bytes, bytes, 0, bytes.Length);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    internal static void VerifySignature(string path)
    {
        using var locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var spec = new FileSpec { Size = (uint)Marshal.SizeOf<FileSpec>(), Path = path, Handle = locked.SafeFileHandle.DangerousGetHandle() };
        var ptr = Marshal.AllocHGlobal((int)spec.Size);
        try
        {
            Marshal.StructureToPtr(spec, ptr, false);
            var policy = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            var data = new TrustData
            {
                Size = (uint)Marshal.SizeOf<TrustData>(),
                UI = 2,
                Revocation = 1,
                Choice = 1,
                File = ptr,
                Action = 1,
                Flags = 0x1000 | 0x80 | 0x2000
            };
            try
            {
                Require(WinVerifyTrust(new IntPtr(-1), ref policy, ref data) == 0);
                Require(VerifiedSigner(data.State) == ApprovedCertificateSha256);
            }
            finally
            {
                data.Action = 2;
                WinVerifyTrust(new IntPtr(-1), ref policy, ref data);
            }
        }
        finally
        {
            Marshal.DestroyStructure<FileSpec>(ptr);
            Marshal.FreeHGlobal(ptr);
        }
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
