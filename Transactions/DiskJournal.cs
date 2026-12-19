using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32.SafeHandles;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace DaDebloater11.Transactions;

// Test-only store under the trusted test binary directory. No caller-supplied paths.
internal sealed class DiskJournal : IJournal, IDisposable
{
    static readonly JsonSerializerOptions Options = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };
    static readonly string Root = Path.Combine(AppContext.BaseDirectory, "SimulationData");
    readonly FileStream lease;
    readonly string folder;
    readonly string scope;
    readonly object gate = new();
    public Guid Session { get; }
    internal static string Folder(Guid id) => Path.Combine(Root, id.ToString("N"));

    // Discovery is an untrusted index. Open each session and verify its history before use.
    internal static IEnumerable<Guid> Discover()
    {
        if (!Directory.Exists(Root)) yield break;
        CheckDirectory(Root);
        foreach (var dir in Directory.EnumerateDirectories(Root))
            if (Guid.TryParseExact(Path.GetFileName(dir), "N", out var id) && id != Guid.Empty &&
                (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0)
                yield return id;
    }

    static void CheckDirectory(string path)
    {
        if (Path.IsPathRooted(path) && path.StartsWith(@"\\", StringComparison.Ordinal))
            throw new SecurityException("Local storage required");
        for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new SecurityException("Redirected directory");
    }

    [StructLayout(LayoutKind.Sequential)]
    struct FileInfoNative
    {
        public uint Attributes, CreatedLow, CreatedHigh, AccessLow, AccessHigh, ModifiedLow,
            ModifiedHigh, Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInfoNative info);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder path, uint size, uint flags);

    static FileStream Open(string path, FileMode mode, FileAccess access)
    {
        if (mode == FileMode.Open && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new SecurityException("Redirected file");
        var stream = new FileStream(path, mode, access, FileShare.None);
        try
        {
            var final = new StringBuilder(32768);
            var length = GetFinalPathNameByHandle(stream.SafeFileHandle, final, (uint)final.Capacity, 0);
            if (length == 0 || length >= final.Capacity ||
                !string.Equals(final.ToString(), @"\\?\" + path, StringComparison.OrdinalIgnoreCase) ||
                !GetFileInformationByHandle(stream.SafeFileHandle, out var info) || info.Links != 1)
                throw new SecurityException("Unexpected file identity");
            return stream;
        }
        catch { stream.Dispose(); throw; }
    }

    internal DiskJournal(Guid? existing = null)
    {
        Session = existing ?? Guid.NewGuid();
        if (Session == Guid.Empty) throw new ArgumentException("Empty session");
        using var identity = WindowsIdentity.GetCurrent();
        var sid = identity.User ?? throw new SecurityException("No user SID");
        scope = $"DaDebloater11/simulation/v1/{Environment.MachineName}/{sid.Value}/{Session:N}";
        folder = Folder(Session);
        CheckDirectory(AppContext.BaseDirectory);
        if (existing == null)
        {
            var acl = new DirectorySecurity();
            acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None, AccessControlType.Allow));
            if (!Directory.Exists(Root)) new DirectoryInfo(Root).Create(acl);
            CheckDirectory(Root);
            if (Directory.Exists(folder)) throw new IOException("Session already exists");
            new DirectoryInfo(folder).Create(acl);
        }
        CheckDirectory(folder);
        var permissions = new DirectoryInfo(folder).GetAccessControl();
        if (!permissions.AreAccessRulesProtected || permissions.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>().Any(r => !sid.Equals(r.IdentityReference)))
            throw new SecurityException("Unexpected journal permissions");
        lease = Open(Path.Combine(folder, "session.lock"), existing == null ? FileMode.CreateNew : FileMode.Open,
            FileAccess.ReadWrite);
    }

    byte[] Entropy(int index, byte[] prior) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{scope}/{index}/{Convert.ToHexString(prior)}"));

    ImmutableArray<Checkpoint> Load(out byte[] prior)
    {
        ObjectDisposedException.ThrowIf(lease.SafeFileHandle.IsClosed, this);
        CheckDirectory(folder);
        var entries = ImmutableArray.CreateBuilder<Checkpoint>();
        if (lease.Length > 9 * 32 || lease.Length % 32 != 0)
            throw new InvalidDataException("Invalid commit log");
        lease.Position = 0;
        var digest = new byte[32];
        prior = [];
        foreach (var path in Directory.EnumerateFiles(folder, "*.record").Take(11).Order(StringComparer.Ordinal))
        {
            int index = entries.Count;
            if (index >= 9 || path != Path.Combine(folder, $"{index:D2}.record"))
                throw new InvalidDataException("Sequence gap or unexpected file");
            using var file = Open(path, FileMode.Open, FileAccess.Read);
            if (file.Length is < 1 or > 65536) throw new InvalidDataException("Invalid checkpoint length");
            byte[] data = new byte[file.Length];
            file.ReadExactly(data);
            var plaintext = ProtectedData.Unprotect(data, Entropy(index, prior), DataProtectionScope.CurrentUser);
            try
            {
                var item = JsonSerializer.Deserialize<Checkpoint>(plaintext, Options) ?? throw new InvalidDataException();
                Policy.Validate(item, entries.LastOrDefault(), Session);
                entries.Add(item);
            }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
            prior = SHA256.HashData(data);
            if (lease.Position < lease.Length)
            {
                lease.ReadExactly(digest);
                if (!CryptographicOperations.FixedTimeEquals(digest, prior))
                    throw new InvalidDataException("Commit mismatch");
            }
        }
        if (entries.Count * 32 < lease.Length || entries.Count * 32 > lease.Length + 32)
            throw new InvalidDataException("Missing checkpoint");
        // A crash after rename can leave one valid record awaiting its commit marker.
        if (entries.Count * 32 > lease.Length)
        {
            lease.Write(prior);
            lease.Flush(true);
        }
        return entries.ToImmutable();
    }

    public ImmutableArray<Checkpoint> History()
    {
        lock (gate) return Load(out _);
    }

    public void Append(Checkpoint next)
    {
        lock (gate)
        {
            var history = Load(out var prior);
            Policy.Validate(next, history.LastOrDefault(), Session);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(next, Options);
            byte[] data;
            try { data = ProtectedData.Protect(bytes, Entropy(next.Sequence, prior), DataProtectionScope.CurrentUser); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
            var staging = Path.Combine(folder, $"{Guid.NewGuid():N}.pending");
            using (var stream = Open(staging, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(data);
                stream.Flush(true);
            }
            File.Move(staging, Path.Combine(folder, $"{next.Sequence:D2}.record"), false);
            lease.Write(SHA256.HashData(data));
            lease.Flush(true);
        }
    }

    public void Dispose()
    {
        lock (gate) lease.Dispose();
    }
}
