using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11.Transactions;

// Synthetic settings only. No path, command, package name or target data comes from a request.
internal enum Operation { Layout = 1, CompactLabels, SpaciousLabels }
internal enum Kind { Missing, DWord, Text }
internal sealed record Value(Kind Kind, string Data)
{
    internal static readonly Value Missing = new(Kind.Missing, "");
    internal void Validate()
    {
        if (Data is null || Data.Length > 1024 || Data.Contains('\0') || Kind switch
        {
            Kind.Missing => Data.Length != 0,
            Kind.Text => !System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(Data)).Equals(Data),
            Kind.DWord => !uint.TryParse(Data, out var n) || n.ToString() != Data,
            _ => true
        }) throw new InvalidDataException("Invalid simulated value");
    }
}

internal enum Phase { Prepared, Applying, Applied, Restoring, Restored, Unchanged }
internal sealed record Step(Operation Id, Value Original, Value Target, Phase Phase);
internal sealed record Checkpoint(Guid Session, string Principal, int Sequence, DateTimeOffset At, ImmutableArray<Step> Steps);
internal sealed record Change(Operation Id, Value From, Value To);
internal sealed record Review(Guid Session, int Revision, bool Restore, ImmutableArray<Change> Changes);
internal sealed record Access(string Principal, int LogonSession, bool Local, bool Authenticated,
    bool Supported, bool? Managed, bool Elevated);

// Implementations must obtain identity from trusted platform state, never request fields.
internal interface ISimulation
{
    Access Inspect();
    Value Read(Operation id);
    bool CompareExchange(Operation id, Value expected, Value replacement);
}

internal interface IJournal
{
    Guid Session { get; }
    ImmutableArray<Checkpoint> History();
    void Append(Checkpoint next);
}

internal static class Policy
{
    internal static Value Target(Operation id) => id switch
    {
        Operation.Layout => new(Kind.DWord, "1"),
        Operation.CompactLabels => new(Kind.Text, "compact"),
        Operation.SpaciousLabels => new(Kind.Text, "spacious"),
        _ => throw new SecurityException("Operation not allowed")
    };

    internal static void Authorize(Access current, Access owner)
    {
        if (current != owner || !current.Local || !current.Authenticated || current.Elevated ||
            string.IsNullOrWhiteSpace(current.Principal) || current.Principal.Length > 256 || current.LogonSession < 0 ||
            !current.Supported || current.Managed != false)
            throw new SecurityException("Simulation denied");
    }

    internal static void ValidateIds(ImmutableArray<Operation> ids)
    {
        if (ids.IsDefaultOrEmpty || ids.Length > 2 || ids[0] != Operation.Layout ||
            ids.Distinct().Count() != ids.Length)
            throw new SecurityException("Expected layout first and at most one label mode");
        foreach (var id in ids) Target(id);
    }

    internal static void Validate(Checkpoint next, Checkpoint? previous, Guid session)
    {
        if (next.Session != session || next.Sequence != (previous?.Sequence ?? -1) + 1 ||
            string.IsNullOrWhiteSpace(next.Principal) || next.Principal.Length > 256 ||
            (previous != null && previous.Principal != next.Principal) ||
            next.Steps.IsDefaultOrEmpty || next.Steps.Any(s => s is null || s.Original is null || s.Target is null))
            throw new InvalidDataException("Invalid journal identity or sequence");
        ValidateIds([.. next.Steps.Select(s => s.Id)]);
        if (previous != null && previous.Steps.Length != next.Steps.Length)
            throw new InvalidDataException("Changed transaction size");
        int changes = 0;
        for (int i = 0; i < next.Steps.Length; i++)
        {
            var step = next.Steps[i];
            step.Original.Validate();
            if (step.Target != Target(step.Id)) throw new InvalidDataException("Unapproved target");
            if (previous == null)
            {
                if (step.Phase != (step.Target == step.Original ? Phase.Unchanged : Phase.Prepared))
                    throw new InvalidDataException("Invalid backup");
                continue;
            }
            var old = previous.Steps[i];
            if (old == step) continue;
            changes++;
            if (old with { Phase = step.Phase } != step)
                throw new InvalidDataException("Backup changed");
            bool allowed = (old.Phase, step.Phase) switch
            {
                (Phase.Prepared, Phase.Applying) => previous.Steps.Take(i).All(s =>
                    s.Phase is Phase.Applied or Phase.Unchanged) &&
                    previous.Steps.All(s => s.Phase is not (Phase.Restoring or Phase.Restored)),
                (Phase.Applying, Phase.Applied) => true,
                (Phase.Prepared or Phase.Applying or Phase.Applied, Phase.Restoring) =>
                    previous.Steps.Skip(i + 1).All(s => s.Phase is Phase.Restored or Phase.Unchanged),
                (Phase.Restoring, Phase.Restored) => true,
                (Phase.Prepared or Phase.Applying or Phase.Applied, Phase.Restored) =>
                    previous.Steps.Skip(i + 1).All(s => s.Phase is Phase.Restored or Phase.Unchanged),
                _ => false
            };
            if (!allowed) throw new InvalidDataException("Illegal journal transition");
        }
        if (previous != null && changes != 1) throw new InvalidDataException("Expected one transition");
    }
}
