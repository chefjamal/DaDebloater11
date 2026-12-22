using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Windows.ApplicationModel;
using Windows.Management.Deployment;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

// Registry keys are provisioned by the trusted installer, never created from user input.
// The broker alone holds the installation-wide lock until verification finishes.
internal sealed class Authority(string sid, Request request) : IAuthority
{
    readonly Ledger ledger = new(sid, request);
    public DateTimeOffset Now => DateTimeOffset.UtcNow;

    public Receipt? Read()
    {
        using var store = new RegistryStore();
        Require(new RepairJournal(store).Inspect()?.Pending != true);
        return ledger.Load(store).Item;
    }

    public void Persist(Receipt receipt)
    {
        using var store = new RegistryStore();
        ledger.Persist(store, receipt);
    }

    public Task<Snapshot> Inspect() => Platform.Scan();
    public bool Approve(Ticket ticket) => Platform.Ask(ticket, true);
    public IDisposable BeginRestorePoint() => new RestorePoint(request.Action);

    public bool Retained(Backup original)
    {
        var manager = new PackageManager();
        var package = manager.FindPackage(original.Identity);
        return package != null && package.Id.FullName == original.Identity && package.Id.FamilyName == original.Family &&
            package.SignatureKind == PackageSignatureKind.Store && !package.IsDevelopmentMode && !package.IsStub &&
            !package.IsFramework && !package.IsResourcePackage && !package.IsOptional && !package.IsBundle &&
            package.Status.VerifyIsOK() && manager.FindUsers(original.Identity).Any(u =>
                u.InstallState == PackageInstallState.Installed && u.UserSecurityId != sid &&
                !string.IsNullOrWhiteSpace(u.UserSecurityId));
    }
}

internal interface IStore
{
    byte[]? Get(bool vault, string name);
    void Put(bool vault, string name, byte[] data);
    bool HasHistory(string prefix);
}

internal sealed class RegistryStore : IStore, IDisposable
{
    readonly RegistryKey vault = ProtectedKey("Vault");
    readonly RegistryKey history = ProtectedKey("History");
    public void Dispose() { vault.Dispose(); history.Dispose(); }

    public byte[]? Get(bool secret, string name)
    {
        var result = (secret ? vault : history).GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        Require(result is null or byte[]);
        return (byte[]?)result;
    }
    public void Put(bool secret, string name, byte[] data)
    {
        var key = secret ? vault : history;
        key.SetValue(name, data, RegistryValueKind.Binary);
        Require(RegFlushKey(key.Handle) == 0 && Get(secret, name) is { } saved && saved.SequenceEqual(data));
    }
    public bool HasHistory(string prefix) => history.GetValueNames().Any(n => n.StartsWith(prefix, StringComparison.Ordinal));

    static RegistryKey ProtectedKey(string leaf)
    {
        var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\DaDebloater11\" + leaf,
            RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ReadKey | RegistryRights.SetValue)
            ?? throw new InvalidOperationException("Missing protected store.");
        try
        {
            var acl = key.GetAccessControl();
            static bool Trusted(IdentityReference? owner) => owner is SecurityIdentifier s &&
                (s.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || s.IsWellKnown(WellKnownSidType.LocalSystemSid));
            Require(acl.AreAccessRulesProtected && Trusted(acl.GetOwner(typeof(SecurityIdentifier))) &&
                acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<RegistryAccessRule>()
                    .All(rule => Trusted(rule.IdentityReference)));
            return key;
        }
        catch { key.Dispose(); throw; }
    }

    [DllImport("advapi32.dll")]
    static extern int RegFlushKey(Microsoft.Win32.SafeHandles.SafeRegistryHandle handle);

}

internal sealed class Ledger(string sid, Request request)
{
    readonly string prefix = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sid + "/" + request.Family)));

    static byte[] Key(IStore store)
    {
        var key = store.Get(true, "Authentication");
        Require(key?.Length == 32);
        return key!;
    }

    // One atomic head contains nonce, counter and digest of the immutable data value.
    internal (long Counter, Receipt? Item) Load(IStore store)
    {
        var head = store.Get(true, prefix);
        if (head == null)
        {
            Require(!store.HasHistory(prefix));
            return (0, null);
        }
        var pointer = head;
        Require(pointer.Length == 56);
        long seq = BitConverter.ToInt64(pointer);
        var nonce = new Guid(pointer.AsSpan(8, 16));
        Require(seq > 0 && nonce != Guid.Empty);
        var blob = store.Get(false, $"{prefix}.{seq}.{nonce:N}") ?? throw new InvalidDataException();
        Require(blob.Length is > 0 and <= 65536 && CryptographicOperations.FixedTimeEquals(
            HMACSHA256.HashData(Key(store), blob), pointer.AsSpan(24)));
        var plain = ProtectedData.Unprotect(blob, Encoding.UTF8.GetBytes($"{prefix}/{seq}"), DataProtectionScope.CurrentUser);
        try
        {
            var receipt = JsonSerializer.Deserialize<Receipt>(plain, Options) ?? throw new InvalidDataException();
            Validate(receipt.Ticket, receipt.Ticket.Request, sid);
            Require(receipt.Ticket.Request.Nonce == nonce && Enum.IsDefined(receipt.Stage) &&
                receipt.Ticket.Original.Family == request.Family);
            return (seq, receipt);
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    internal void Persist(IStore store, Receipt receipt)
    {
        var (counter, last) = Load(store);
        var key = Key(store);
        Transitions.Check(last, receipt, request, sid);
        var nonce = receipt.Ticket.Request.Nonce;
        if (receipt.Stage is Stage.Removing or Stage.Restoring)
        {
            string marker = $"Used.{nonce:N}";
            Require(store.Get(true, marker) == null);
            store.Put(true, marker, [1]);
        }
        long seq = checked(counter + 1);
        var name = $"{prefix}.{seq}.{nonce:N}";
        Require(store.Get(false, name) == null);
        var plain = JsonSerializer.SerializeToUtf8Bytes(receipt, Options);
        byte[] blob;
        try { blob = ProtectedData.Protect(plain, Encoding.UTF8.GetBytes($"{prefix}/{seq}"), DataProtectionScope.CurrentUser); }
        finally { CryptographicOperations.ZeroMemory(plain); }
        store.Put(false, name, blob);
        byte[] head = [.. BitConverter.GetBytes(seq), .. nonce.ToByteArray(), .. HMACSHA256.HashData(key, blob)];
        store.Put(true, prefix, head);
    }
}

internal static class Transitions
{
    internal static void Check(Receipt? last, Receipt next, Request request, string sid)
    {
        Validate(next.Ticket, next.Ticket.Request, sid);
        Require(next.Ticket.Original.Family == request.Family);
        if (next.Stage is Stage.Removing or Stage.Restoring)
        {
            Require(next.Ticket.Request == request && last?.Ticket.Request.Nonce != request.Nonce);
            if (next.Stage == Stage.Removing)
                Require(request.Action == ActionKind.Remove && (last == null || last.Stage == Stage.Restored));
            else
                Require(request.Action == ActionKind.Restore && last?.Stage == Stage.Removed &&
                    Policy.Matches(last.Ticket.Original, next.Ticket.Original));
        }
        else
            Require(next.Stage is Stage.Removed or Stage.Restored &&
                last?.Stage is Stage.Removing or Stage.Restoring &&
                CryptographicOperations.FixedTimeEquals(Digest(last.Ticket), Digest(next.Ticket)));
    }
}

internal sealed class RestorePoint : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    struct Info
    {
        public uint Event, Type;
        public long Sequence;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Description;
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Status { public uint Error; public long Sequence; }
    [DllImport("srclient.dll", ExactSpelling = true)]
    static extern bool SRSetRestorePointW(ref Info info, out Status status);
    Info info;
    internal RestorePoint(ActionKind? action=null,bool machine=false)
    {
        info = new() { Event = 100, Type = action switch {null=>12u,ActionKind.Remove=>1u,_=>0u},
            Description = machine ? "DaDebloater11 machine preference" : action==null?"DaDebloater11 Windows repair":"DaDebloater11 package registration" };
        Require(SRSetRestorePointW(ref info, out var status) && status.Error == 0 && status.Sequence > 0);
        info.Sequence = status.Sequence;
    }
    public void Dispose()
    {
        info.Event = 101;
        Require(SRSetRestorePointW(ref info, out var status) && status.Error == 0);
    }
}
