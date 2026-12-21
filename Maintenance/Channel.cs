using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal static class Channel
{
    static string Name(int pid) => "DaDebloater11.Maintenance.v1." + pid;

    internal static NamedPipeServerStream Listen(string name)
    {
        var acl = new PipeSecurity();
        acl.SetAccessRuleProtection(true, false);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
            PipeAccessRights.FullControl, AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(Trust.Sid()), PipeAccessRights.ReadWrite,
            AccessControlType.Allow));
        return NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance, 4096, 4096, acl);
    }

    internal static async Task Serve()
    {
        Trust.Self(true);
        using var lease = File.Open(Path.Combine(Trust.Folder, "maintenance.lock"), FileMode.Open, FileAccess.Read, FileShare.None);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var stop = timeout.Token;
        using var pipe = Listen(Name(Environment.ProcessId));
        await pipe.WaitForConnectionAsync(stop);
        var nonce = Guid.NewGuid();
        await pipe.WriteAsync(nonce.ToByteArray(), stop);
        var wire = await Read(pipe, 19, stop);
        using var client = Trust.CheckClient(pipe);
        if (wire[0] == 3)
        {
            timeout.CancelAfter(TimeSpan.FromMinutes(4));
            using var store = new RegistryStore();
            var applied = await MachineTweaks.Run(new MachineHost(pipe),store,wire,nonce,Trust.Sid());
            await pipe.WriteAsync(new byte[] { (byte)(applied ? 1 : 0) },stop);
            return;
        }
        if (wire[0] == 2)
        {
            var kind = Servicing.Parse(wire, nonce);
            timeout.CancelAfter(Timeout.Infinite);
            using var store = new RegistryStore();
            var outcome = await Servicing.Run(new WindowsServiceHost(pipe), store, kind, nonce, Trust.Sid(), TimeProvider.System);
            await pipe.WriteAsync(new byte[] { (byte)outcome }, stop);
            return;
        }
        var request = Decode(wire, nonce);
        timeout.CancelAfter(TimeSpan.FromMinutes(4));
        var sid = Trust.Sid();
        var authority = new Authority(sid, request);
        await Coordinator.Run(authority, request, sid, async ticket =>
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(ticket, Options);
            Require(bytes.Length <= 32768);
            await pipe.WriteAsync(BitConverter.GetBytes(bytes.Length), stop);
            await pipe.WriteAsync(bytes, stop);
            return CryptographicOperations.FixedTimeEquals(await Read(pipe, 32, stop), Digest(ticket));
        }, async () =>
        {
            await pipe.WriteAsync(new byte[] { 1 }, stop);
            Require((await Read(pipe, 1, stop))[0] == 2);
        });
        await pipe.WriteAsync(new byte[] { 3 }, stop);
    }

    internal static Task Execute(ActionKind action, string family) => Connect(action, family, null);
    internal static async Task<RepairResult> Repair(RepairKind kind) =>
        await Connect(null, null, kind) ?? throw new InvalidDataException();

    internal static async Task<bool> ChangeMachine(MachineId id,bool undo) =>
        await Connect(null,null,null,id,undo)==RepairResult.Restored;

    static async Task<RepairResult?> Connect(ActionKind? action, string? family, RepairKind? kind,MachineId? machine=null,bool undo=false)
    {
        Trust.Self(false);
        using var broker = Process.Start(new ProcessStartInfo(Trust.Image)
        {
            UseShellExecute = true,
            Verb = "runas",
            Arguments = "--broker",
            WorkingDirectory = Trust.Folder
        }) ?? throw new IOException();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var stop = timeout.Token;
        using var pipe = new NamedPipeClientStream(".", Name(broker.Id), PipeDirection.InOut,
            PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        await pipe.ConnectAsync(stop);
        Trust.CheckServer(pipe, broker);
        var challenge = new Guid(await Read(pipe, 16, stop));
        if (machine.HasValue)
        {
            await pipe.WriteAsync(MachineTweaks.Frame(machine.Value,undo,challenge),stop);
            timeout.CancelAfter(TimeSpan.FromMinutes(4));
            var response=(await Read(pipe,1,stop))[0];
            Require(response<=1);
            return response==1 ? RepairResult.Restored : RepairResult.Declined;
        }
        if (kind.HasValue)
        {
            await pipe.WriteAsync(Servicing.Frame(kind.Value, challenge), stop);
            timeout.CancelAfter(Timeout.Infinite);
            var outcome = (RepairResult)(await Read(pipe, 1, stop))[0];
            Require(Enum.IsDefined(outcome) && outcome is not (RepairResult.Started or RepairResult.Approved));
            return outcome;
        }
        var request = new Request(action!.Value, family!, challenge);
        await pipe.WriteAsync(Encode(request), stop);
        timeout.CancelAfter(TimeSpan.FromMinutes(4));
        var length = BitConverter.ToInt32(await Read(pipe, 4, stop));
        var ticket = JsonSerializer.Deserialize<Ticket>(await Read(pipe, length, stop), Options) ?? throw new InvalidDataException();
        Validate(ticket, request, Trust.Sid());
        using var self = Process.GetCurrentProcess();
        Require(ticket.Session == self.SessionId);
        Fresh(ticket, DateTimeOffset.UtcNow);
        await Platform.Preflight(ticket, stop);
        Require(Platform.Ask(ticket, false));
        await pipe.WriteAsync(Digest(ticket), stop);
        Require((await Read(pipe, 1, stop))[0] == 1);
        await Platform.Preflight(ticket, stop);
        Trust.CheckServer(pipe, broker);
        await Platform.Deploy(ticket);
        await pipe.WriteAsync(new byte[] { 2 }, stop);
        Require((await Read(pipe, 1, stop))[0] == 3);
        return null;
    }
}
