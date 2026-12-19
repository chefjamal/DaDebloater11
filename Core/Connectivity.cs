using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11;

public enum Destination { Local, Cloudflare, Google }
public sealed record Endpoint(Destination Id, string Name, string Address)
{
    public string Label => $"{Name}  ·  {Address}";
    public string Disclosure => Id == Destination.Local
        ? "Loopback stays on this PC. It does not measure internet performance."
        : $"External connection to {Name} ({Address}). The destination and network provider can see your source IP and timing.";
}

public enum EchoState { Success, Timeout, Unreachable, LocalError }
public sealed record Echo(EchoState State, long? Milliseconds = null);
public sealed record PingReport(Endpoint Target, ImmutableArray<Echo> Replies)
{
    public int Received => Replies.Count(x => x.State == EchoState.Success);
    public int Errors => Replies.Count(x => x.State == EchoState.LocalError);
    public int Sent => Replies.Length - Errors;
    public double? Loss => Sent == 0 ? null : (Sent - Received) * 100d / Sent;
    public double? Median => Received == 0 ? null : Compare.Median(Replies.Where(x => x.State == EchoState.Success).Select(x => (double)x.Milliseconds!.Value));
    public double? Jitter => Replies.Zip(Replies.Skip(1), (a, b) => a.Milliseconds is long x && b.Milliseconds is long y ?
        (double?)Math.Abs(x - y) : null).Average();
    public string Guidance => Errors > 0 ? "Local errors excluded from the loss calculation. Check the adapter, permissions and route." :
        Target.Id == Destination.Local ? "Loopback tests the local IP stack only." :
        Received == 0 ? "No echo replies. ICMP may be blocked or rate-limited. Check connectivity separately." :
        Received < Sent ? "Some echoes went unanswered. Repeat on a wired connection before attributing loss to a game server." :
        "This measures the path to the selected endpoint. Game servers can use different routes.";
}

public interface IEchoTransport
{
    Task<Echo> SendAsync(Destination target, CancellationToken stop);
}
public sealed record ProbeReview(Endpoint Target, int Count, TimeSpan Timeout);

public sealed class Connectivity(IEchoTransport transport, TimeProvider clock)
{
    public static readonly ImmutableArray<Endpoint> Targets = [
        new(Destination.Local,"This PC","127.0.0.1"),
        new(Destination.Cloudflare,"Cloudflare","1.1.1.1"),
        new(Destination.Google,"Google Public DNS","8.8.8.8")];
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(1500);
    readonly object gate = new();
    ProbeReview? pending;
    long issued;
    bool running;
    public void Decline() { lock (gate) pending = null; }
    public ProbeReview Review(Destination target)
    {
        lock (gate)
        {
            pending = null;
            if (running || !Enum.IsDefined(target)) throw new InvalidOperationException();
            issued = clock.GetTimestamp();
            return pending = new(Targets.Single(x => x.Id == target), 10, Timeout);
        }
    }

    public async Task<PingReport> RunAsync(ProbeReview review, bool approved, IProgress<int>? progress, CancellationToken stop)
    {
        lock (gate)
        {
            var expected = pending;
            pending = null;
            if (!approved || running || expected == null || !ReferenceEquals(expected, review) ||
                clock.GetElapsedTime(issued) >= TimeSpan.FromMinutes(1)) throw new SecurityException("Confirm this destination again.");
            running = true;
        }
        try
        {
            var replies = ImmutableArray.CreateBuilder<Echo>();
            for (int i = 0; i < review.Count; i++)
            {
                stop.ThrowIfCancellationRequested();
                if (i != 0) await Task.Delay(TimeSpan.FromMilliseconds(400), clock, stop);
                var echo = await transport.SendAsync(review.Target.Id, stop);
                stop.ThrowIfCancellationRequested();
                if (!Enum.IsDefined(echo.State) || (echo.State == EchoState.Success ?
                    echo.Milliseconds is null or < 0 or > 60000 : echo.Milliseconds != null))
                    throw new InvalidOperationException("Invalid echo response.");
                replies.Add(echo);
                progress?.Report(replies.Count);
            }
            return new(review.Target, replies.ToImmutable());
        }
        finally { lock (gate) running = false; }
    }
}

public sealed record Adapter(string Name, string Type, string State, long? Megabits,
    ImmutableArray<string> Gateways, ImmutableArray<string> Dns, bool HasAddress)
{
    public string Link => $"{Type}  ·  {State}  ·  " + (Megabits is > 0 ? $"{Megabits} Mb/s link" : "Link speed unavailable");
    public string GatewayText => Gateways.Length == 0 ? "None reported" : string.Join(", ", Gateways);
    public string DnsText => Dns.Length == 0 ? "None reported" : string.Join(", ", Dns);
    public string Hint => State != "Up" ? "Inactive interface." : !HasAddress ? "No usable address reported. Check DHCP or connection settings." :
        Gateways.IsEmpty ? "No default gateway reported. Local and virtual links may not need one." :
        Dns.IsEmpty ? "No DNS servers reported. Check name resolution if sites fail to load." :
        "Link speed is independent of internet throughput.";
}
