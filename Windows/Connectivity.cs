using System.Collections.Immutable;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    public static Connectivity NetworkTest() => new(new Transport(), TimeProvider.System);
    sealed class Transport : IEchoTransport
    {
        public async Task<Echo> SendAsync(Destination target, CancellationToken stop)
        {
            var endpoint = Connectivity.Targets.Single(t => t.Id == target);
            var address = IPAddress.Parse(endpoint.Address);
            using var ping = new Ping();
            try
            {
                var response = await ping.SendPingAsync(address, Connectivity.Timeout, new byte[16], new PingOptions(), stop);
                return response.Status switch
                {
                    IPStatus.Success when address.Equals(response.Address) => new(EchoState.Success, response.RoundtripTime),
                    IPStatus.TimedOut => new(EchoState.Timeout),
                    IPStatus.DestinationHostUnreachable or IPStatus.DestinationNetworkUnreachable or IPStatus.TtlExpired => new(EchoState.Unreachable),
                    _ => new(EchoState.LocalError)
                };
            }
            catch (Exception e) when (e is PingException or SocketException or UnauthorizedAccessException)
            { return new(EchoState.LocalError); }
        }
    }

    public Task<ImmutableArray<Adapter>> AdaptersAsync(CancellationToken stop) => Task.Run(() =>
    {
        var list = ImmutableArray.CreateBuilder<Adapter>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback))
        {
            stop.ThrowIfCancellationRequested();
            var ip = Try(nic.GetIPProperties);
            var speed = Try<long?>(() => nic.Speed);
            var addresses = Try(() => ip?.UnicastAddresses.Select(a => a.Address).ToArray());
            list.Add(new(AppInventory.Clean(nic.Name), nic.NetworkInterfaceType.ToString(), nic.OperationalStatus.ToString(),
                speed > 0 ? speed / 1000000 : null,
                [.. Try(() => ip?.GatewayAddresses.Select(g => g.Address.ToString()).ToArray()) ?? []],
                [.. Try(() => ip?.DnsAddresses.Select(d => d.ToString()).ToArray()) ?? []],
                addresses?.Any(a => !IPAddress.IsLoopback(a) && !a.IsIPv6LinkLocal &&
                    !a.ToString().StartsWith("169.254.", StringComparison.Ordinal)) == true));
        }
        return list.OrderByDescending(x => x.State == "Up").ToImmutableArray();
    }, stop);
}
