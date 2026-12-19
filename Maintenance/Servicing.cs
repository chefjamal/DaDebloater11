using System.Security.Cryptography;
using System.Text;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal enum ImageCondition { Healthy, Repairable, NonRepairable }
internal enum RepairResult : byte { Started, Healthy, Repairable, NonRepairable, ReviewCbs, Declined, Restored, RestartRequired, Approved }

internal interface IServiceHost
{
    Task Check();
    bool Confirm(RepairGuide guide, bool write);
    IDisposable RestorePoint();
    ImageCondition Scan();
    bool Restore();
    void Files(bool repair);
}

internal static class Servicing
{
    internal static byte[] Frame(RepairKind kind, Guid nonce)
    {
        Require(Enum.IsDefined(kind) && nonce != Guid.Empty);
        return [2, (byte)kind, 0, .. nonce.ToByteArray()];
    }

    internal static RepairKind Parse(ReadOnlySpan<byte> data, Guid nonce)
    {
        Require(data.Length == 19 && data.SequenceEqual(Frame((RepairKind)data[1], nonce)));
        return (RepairKind)data[1];
    }

    internal static async Task<RepairResult> Run(IServiceHost host, IStore store, RepairKind kind, Guid nonce, string sid, TimeProvider clock)
    {
        var request = Frame(kind, nonce);
        var guide = RepairPolicy.Guide(kind);
        var key = store.Get(true, "Authentication");
        Require(key?.Length == 32);
        var name = $"Repair.{nonce:N}";
        const string pending = "Repair.Pending";
        var marker = store.Get(true, pending);
        Require(marker is [0] || (marker == null && !store.HasHistory("Repair.")));
        Require(!store.HasHistory(name) && store.Get(true, "Used." + nonce.ToString("N")) == null);

        void Record(RepairResult state)
        {
            var when = clock.GetUtcNow().UtcTicks;
            byte[] data = [.. request, (byte)state, .. BitConverter.GetBytes(when), .. Encoding.UTF8.GetBytes(sid)];
            var blob = ProtectedData.Protect(data, request, DataProtectionScope.CurrentUser);
            var id = name + "." + state;
            byte[] authenticated = [.. HMACSHA256.HashData(key!, blob), .. blob];
            store.Put(false, id, authenticated);
            Require(store.Get(false, id) is { } saved && CryptographicOperations.FixedTimeEquals(saved, authenticated));
        }

        await host.Check();
        if (!host.Confirm(guide, false)) return RepairResult.Declined;
        var approved = clock.GetTimestamp();
        await host.Check();
        Require(clock.GetElapsedTime(approved) < TimeSpan.FromMinutes(2));
        store.Put(true, "Used." + nonce.ToString("N"), [1]);
        store.Put(true, pending, request);
        Record(RepairResult.Started);
        var result = await Perform();
        Record(result);
        store.Put(true, pending, [0]);
        return result;

        async Task<RepairResult> Perform()
        {
            if (kind == RepairKind.FileCheck)
            {
                host.Files(false);
                return RepairResult.ReviewCbs;
            }
            var image = host.Scan();
            Require(Enum.IsDefined(image));
            if (image == ImageCondition.NonRepairable) return RepairResult.NonRepairable;
            if (image == ImageCondition.Repairable && kind != RepairKind.ImageRepair) return RepairResult.Repairable;
            if (image == ImageCondition.Healthy && kind != RepairKind.FileRepair) return RepairResult.Healthy;
            if (kind == RepairKind.FileRepair) host.Files(false);

            Require(guide.ChangesFiles);
            if (!host.Confirm(guide, true)) return RepairResult.Declined;
            approved = clock.GetTimestamp();
            await host.Check();
            Require(clock.GetElapsedTime(approved) < TimeSpan.FromMinutes(2));
            Record(RepairResult.Approved);
            using var point = host.RestorePoint();
            await host.Check();
            Require(clock.GetElapsedTime(approved) < TimeSpan.FromMinutes(2));
            if (kind == RepairKind.FileRepair)
            {
                host.Files(true);
                host.Files(false);
                return RepairResult.ReviewCbs;
            }
            if (host.Restore()) return RepairResult.RestartRequired;
            return host.Scan() switch
            {
                ImageCondition.Healthy => RepairResult.Restored,
                ImageCondition.Repairable => RepairResult.Repairable,
                ImageCondition.NonRepairable => RepairResult.NonRepairable,
                _ => throw new InvalidOperationException()
            };
        }
    }
}
