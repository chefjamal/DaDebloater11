using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;

namespace DaDebloater11;

// Shared read-only checks. Only the standalone Maintenance client may request elevation.
public static class MaintenanceInstallation
{
    static void Require(bool ok)
    {
        if(!ok) throw new SecurityException("Maintenance installation verification failed.");
    }

    // Deliberately unenrolled until signing, installation review and a disposable Windows 11 run.
    // No CLI, registry, environment or configuration override.
    const string ApprovedCertificateSha256 = "";
    public static bool Enrolled => ApprovedCertificateSha256.Length == 64;
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "DaDebloater11");
    public static readonly string Image = Path.Combine(Folder, "DaDebloater11.Maintenance.exe");

    public static void Verify()
    {
        Require(Enrolled && Path.IsPathFullyQualified(Folder));
        Require(!File.GetAttributes(Path.GetDirectoryName(Folder)!).HasFlag(FileAttributes.ReparsePoint));
        CheckInstallation(new DirectoryInfo(Folder));
        CheckInstallation(new FileInfo(Image));
        CheckInstallation(new FileInfo(Path.Combine(Folder, "maintenance.lock")));
        // The signed distribution must bundle its managed code in the authenticated image.
        Require(!Directory.EnumerateFiles(Folder).Any(p => p != Image && p != Path.Combine(Folder, "maintenance.lock")));
        Require(!Directory.EnumerateDirectories(Folder).Any());
        VerifySignature(Image);
    }

    public static void CheckInstallation(FileSystemInfo node)
    {
        Require(node.Exists && !node.Attributes.HasFlag(FileAttributes.ReparsePoint));
        FileSystemSecurity acl = node is DirectoryInfo dir ? dir.GetAccessControl() : ((FileInfo)node).GetAccessControl();
        ValidateAcl(acl);
    }

    public static void ValidateAcl(FileSystemSecurity acl)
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

    public static void VerifySignature(string path)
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

}
