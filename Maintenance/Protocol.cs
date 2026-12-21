using System.Collections.Immutable;
using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DaDebloater11.Maintenance;

internal enum ActionKind : byte { Remove = 1, Restore = 2 }
internal enum Stage { Removing, Removed, Restoring, Restored }
internal sealed record Request(ActionKind Action, string Family, Guid Nonce);
internal sealed record Backup(string Sid, string Family, string Identity, ImmutableArray<string> Dependencies);
internal sealed record Ticket(Request Request, Backup Original, DateTimeOffset Issued, int Session);
internal sealed record Receipt(Ticket Ticket, Stage Stage);

internal static class Protocol
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        MaxDepth = 5
    };

    internal static void Require(bool ok)
    {
        if (!ok) throw new SecurityException("Maintenance safety check failed.");
    }

    // Only fixed binary fields travel from a lower integrity process to the broker.
    internal static byte[] Encode(Request request)
    {
        var index = Debloat.MaintenanceFamilies.IndexOf(request.Family);
        Require(index >= 0 && Enum.IsDefined(request.Action) && request.Nonce != Guid.Empty);
        return [1, (byte)request.Action, (byte)index, .. request.Nonce.ToByteArray()];
    }

    internal static Request Decode(ReadOnlySpan<byte> data, Guid challenge)
    {
        Require(data.Length == 19 && data[0] == 1 && Enum.IsDefined((ActionKind)data[1]) &&
            data[2] < Debloat.MaintenanceFamilies.Length && challenge != Guid.Empty && new Guid(data[3..]) == challenge);
        return new((ActionKind)data[1], Debloat.MaintenanceFamilies[data[2]], challenge);
    }

    internal static void Validate(Ticket ticket, Request request, string sid)
    {
        Encode(request);
        var original = ticket.Original;
        Require(request == ticket.Request && original.Sid == sid && original.Family == request.Family &&
            Debloat.ReviewedIdentity(original.Family, original.Identity) &&
            !original.Dependencies.IsDefault && original.Dependencies.Length <= 64 &&
            original.Dependencies.All(d => !string.IsNullOrEmpty(d) && d.Length <= 256 &&
                d.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')) &&
            original.Dependencies.Distinct(StringComparer.OrdinalIgnoreCase).Count() == original.Dependencies.Length);
    }

    internal static byte[] Digest(Ticket ticket) => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(ticket, Options));

    internal static void Fresh(Ticket ticket, DateTimeOffset now)
    {
        var age = now - ticket.Issued;
        Require(age >= TimeSpan.Zero && age < TimeSpan.FromMinutes(2));
    }

    internal static async Task<byte[]> Read(Stream stream, int count, CancellationToken stop)
    {
        Require(count is > 0 and <= 32768);
        var buffer = new byte[count];
        await stream.ReadExactlyAsync(buffer, stop);
        return buffer;
    }
}
