using System.Security;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal static class Policy
{
    internal static Entry? Current(Snapshot sample, string family, DateOnly today)
    {
        Require(Planner.Supported(sample, today) && sample.Managed == false &&
            sample.Apps is { PackagesComplete: true } && Debloat.MaintenanceFamilies.Contains(family));
        var all = sample.Apps!.Entries.Where(e => e.Source == Source.Package).ToArray();
        Require(all.Length > 0 && all.All(e => !e.Dependencies.IsDefault) &&
            all.Select(e => e.Identity).Distinct(StringComparer.OrdinalIgnoreCase).Count() == all.Length);
        return all.SingleOrDefault(e => e.Family.Equals(family, StringComparison.OrdinalIgnoreCase));
    }

    internal static Backup Capture(Snapshot sample, string family, string sid, DateOnly today)
    {
        var entry = Current(sample, family, today) ?? throw new SecurityException("Package unavailable");
        Debloat.Preview(sample, [entry.Identity], today);
        // Windows may remove orphan dependencies with the app. Decline any uncertain graph.
        var others = sample.Apps!.Entries.Where(e => e.Source == Source.Package && e.Identity != entry.Identity).ToArray();
        Require(entry.Dependencies.All(id => others.Any(p => p.Identity == id) &&
            others.Any(p => p.Dependencies.Contains(id))));
        return new(sid, family, entry.Identity, [.. entry.Dependencies.Order(StringComparer.Ordinal)]);
    }

    internal static bool Matches(Backup a, Backup b) =>
        a.Sid == b.Sid && a.Family == b.Family && a.Identity == b.Identity && a.Dependencies.SequenceEqual(b.Dependencies);

    internal static void CheckState(Backup original, Snapshot sample, bool installed, DateOnly today)
    {
        var current = Current(sample, original.Family, today);
        if (installed)
            Require(current != null && Matches(original, Capture(sample, original.Family, original.Sid, today)));
        else
        {
            Require(current == null);
            var all = sample.Apps!.Entries.Where(e => e.Source == Source.Package).ToArray();
            Require(original.Dependencies.All(id => all.Any(e => e.Identity == id)) &&
                !all.Any(e => e.Dependencies.Contains(original.Identity, StringComparer.OrdinalIgnoreCase)));
        }
    }

    internal static Ticket Plan(Request request, string sid, Snapshot sample, Receipt? last, DateTimeOffset now)
    {
        Encode(request);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (last != null)
        {
            Validate(last.Ticket, last.Ticket.Request, sid);
            Require(last.Ticket.Original.Family == request.Family && last.Ticket.Request.Nonce != request.Nonce);
        }
        Backup original;
        if (request.Action == ActionKind.Remove)
        {
            Require(last == null || last.Stage == Stage.Restored);
            original = Capture(sample, request.Family, sid, today);
        }
        else
        {
            Require(last is { Stage: Stage.Removed or Stage.Removing or Stage.Restoring });
            original = last!.Ticket.Original;
            CheckState(original, sample, false, today);
        }
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var ticket = new Ticket(request, original, now, process.SessionId);
        Validate(ticket, request, sid);
        return ticket;
    }
}

internal interface IAuthority
{
    DateTimeOffset Now { get; }
    Task<Snapshot> Inspect();
    bool Retained(Backup original);
    bool Approve(Ticket ticket);
    void Persist(Receipt receipt);
    Receipt? Read();
    IDisposable BeginRestorePoint();
}

internal static class Coordinator
{
    // One session per elevated process. No retries of a deployment whose result is unknown.
    internal static async Task Run(IAuthority host, Request request, string sid,
        Func<Ticket, Task<bool>> consent, Func<Task> dispatch)
    {
        var last = host.Read();
        var sample = await host.Inspect();
        var today = DateOnly.FromDateTime(host.Now.UtcDateTime);
        if (last is { Stage: Stage.Removing or Stage.Restoring })
        {
            Validate(last.Ticket, last.Ticket.Request, sid);
            Require(last.Ticket.Original.Family == request.Family);
            bool installed = Policy.Current(sample, request.Family, today) != null;
            Policy.CheckState(last.Ticket.Original, sample, installed, today);
            last = last with { Stage = installed ? Stage.Restored : Stage.Removed };
            Save(host, last);
            // Recovery is observational. Require a new request to mutate anything.
            throw new InvalidOperationException("Interrupted operation reconciled. Review again.");
        }

        var ticket = Policy.Plan(request, sid, sample, last, host.Now);
        Require(host.Retained(ticket.Original) && await consent(ticket) && host.Approve(ticket));
        Fresh(ticket, host.Now);
        bool removing = request.Action == ActionKind.Remove;
        Save(host, new(ticket, removing ? Stage.Removing : Stage.Restoring));
        using (host.BeginRestorePoint())
        {
            Policy.CheckState(ticket.Original, await host.Inspect(), removing, DateOnly.FromDateTime(host.Now.UtcDateTime));
            Require(host.Retained(ticket.Original));
            Fresh(ticket, host.Now);
            await dispatch();
        }
        // A failed System Restore end call must leave the intent pending.
        Policy.CheckState(ticket.Original, await host.Inspect(), !removing, DateOnly.FromDateTime(host.Now.UtcDateTime));
        if (removing) Require(host.Retained(ticket.Original));
        Save(host, new(ticket, removing ? Stage.Removed : Stage.Restored));
    }

    static void Save(IAuthority host, Receipt expected)
    {
        host.Persist(expected);
        var actual = host.Read();
        Require(actual?.Stage == expected.Stage &&
            System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Digest(actual.Ticket), Digest(expected.Ticket)));
    }
}
