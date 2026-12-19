using System.Security.Cryptography;
using System.Text;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal sealed record RepairCheckpoint(Guid Nonce, RepairKind Kind, RepairResult State)
{
    internal bool Pending => State is RepairResult.Started or RepairResult.Approved;
}

// The broker holds the installation lease. A partial write can leave the previous
// checkpoint in force. No system repair may start until Approved is read back.
internal sealed class RepairJournal(IStore store)
{
    internal const string Head = "Repair.Pending";
    static string Used(Guid nonce) => $"Used.{nonce:N}";
    static string Prefix(Guid nonce) => $"Repair.{nonce:N}.";
    byte[] Key()
    {
        var key = store.Get(true, "Authentication");
        Require(key?.Length == 32);
        return key!;
    }

    static byte[] Seal(byte[] key, byte[] header, byte[] encrypted)
    {
        byte[] material = [.. "DaDebloater11/Repair/1"u8, .. header, .. encrypted];
        return HMACSHA256.HashData(key, material);
    }

    internal RepairCheckpoint? Inspect()
    {
        var head = store.Get(true, Head);
        if (head == null)
        {
            Require(!store.HasHistory("Repair."));
            return null;
        }
        // Authenticate the last operation globally without decrypting another user's receipt.
        Require(head.Length == 52);
        var nonce = new Guid(head.AsSpan(3, 16));
        var kind = Servicing.Parse(head.AsSpan(0, 19), nonce);
        var state = (RepairResult)head[19];
        Require(Enum.IsDefined(state) && store.Get(true, Used(nonce)) is [1]);
        var receipt = store.Get(false, Prefix(nonce) + state);
        Require(receipt is { Length: > 32 and <= 4096 });
        var mac = Seal(Key(), head[..20], receipt![32..]);
        Require(CryptographicOperations.FixedTimeEquals(mac, head.AsSpan(20)) &&
            CryptographicOperations.FixedTimeEquals(mac, receipt.AsSpan(0, 32)));
        return new(nonce, kind, state);
    }

    internal void CheckNew(Guid nonce)
    {
        _ = Key();
        Require(nonce != Guid.Empty && Inspect()?.Pending != true &&
            !store.HasHistory(Prefix(nonce)) && store.Get(true, Used(nonce)) == null);
    }

    internal void Save(RepairKind kind, Guid nonce, string sid, RepairResult state, DateTimeOffset now)
    {
        var frame = Servicing.Frame(kind, nonce);
        Require(Enum.IsDefined(state) && !string.IsNullOrWhiteSpace(sid) && sid.Length <= 256);
        if (state == RepairResult.Started)
        {
            CheckNew(nonce);
            store.Put(true, Used(nonce), [1]);
            Require(store.Get(true, Used(nonce)) is [1]);
        }
        else
        {
            var previous = Inspect();
            Require(previous is { Pending: true } && previous.Kind == kind && previous.Nonce == nonce);
            byte[] entropy = [.. frame, (byte)previous!.State];
            var sealedPrevious = store.Get(false, Prefix(nonce) + previous.State)!;
            var original = ProtectedData.Unprotect(sealedPrevious[32..], entropy, DataProtectionScope.CurrentUser);
            try
            {
                Require(original.Length > 28 && original.AsSpan(0, 20).SequenceEqual(entropy) &&
                    original.AsSpan(28).SequenceEqual(Encoding.UTF8.GetBytes(sid)));
            }
            finally { CryptographicOperations.ZeroMemory(original); }
            Require(state switch
            {
                RepairResult.Approved => previous!.State == RepairResult.Started && RepairPolicy.Guide(kind).ChangesFiles,
                RepairResult.Restored or RepairResult.RestartRequired =>
                    previous!.State == RepairResult.Approved && kind == RepairKind.ImageRepair,
                RepairResult.ReviewCbs => kind == RepairKind.FileCheck ||
                    (kind == RepairKind.FileRepair && previous!.State == RepairResult.Approved),
                RepairResult.Healthy => previous!.State == RepairResult.Started && kind is RepairKind.ImageScan or RepairKind.ImageRepair,
                RepairResult.Declined => previous!.State == RepairResult.Started && RepairPolicy.Guide(kind).ChangesFiles,
                RepairResult.Repairable or RepairResult.NonRepairable =>
                    kind != RepairKind.FileCheck && (previous!.State == RepairResult.Started || kind == RepairKind.ImageRepair),
                _ => false
            });
        }
        byte[] header = [.. frame, (byte)state];
        byte[] data = [.. header, .. BitConverter.GetBytes(now.UtcTicks), .. Encoding.UTF8.GetBytes(sid)];
        var blob = ProtectedData.Protect(data, header, DataProtectionScope.CurrentUser);
        var mac = Seal(Key(), header, blob);
        var name = Prefix(nonce) + state;
        Require(store.Get(false, name) == null);
        store.Put(false, name, [.. mac, .. blob]);
        var saved = store.Get(false, name);
        Require(saved != null && saved.Length == blob.Length + 32 &&
            CryptographicOperations.FixedTimeEquals(saved.AsSpan(0, 32), mac) &&
            CryptographicOperations.FixedTimeEquals(saved.AsSpan(32), blob));
        var plain = ProtectedData.Unprotect(saved![32..], header, DataProtectionScope.CurrentUser);
        try { Require(CryptographicOperations.FixedTimeEquals(plain, data)); }
        finally { CryptographicOperations.ZeroMemory(plain); CryptographicOperations.ZeroMemory(data); }
        store.Put(true, Head, [.. header, .. mac]);
        Require(Inspect() == new RepairCheckpoint(nonce, kind, state));
    }
}
