using System.Collections.Immutable;
using System.Security;

namespace DaDebloater11.Transactions;

internal sealed class Coordinator(ISimulation device, IJournal journal, TimeProvider clock)
{
    readonly Access owner = device.Inspect();
    readonly object gate = new();
    Review? pending;
    long issued;

    void CheckAccess() => Policy.Authorize(device.Inspect(), owner);

    Value Read(Operation id)
    {
        CheckAccess();
        var value = device.Read(id);
        value.Validate();
        return value;
    }

    Checkpoint? Latest()
    {
        CheckAccess();
        var current = journal.History().LastOrDefault();
        if (current != null && current.Principal != owner.Principal)
            throw new SecurityException("Backup belongs to a different principal");
        return current;
    }

    Review Issue(bool restore, int revision, ImmutableArray<Change> changes)
    {
        issued = clock.GetTimestamp();
        return pending = new(journal.Session, revision, restore, changes);
    }

    internal Review Preview(params Operation[] operations)
    {
        lock (gate)
        {
            pending = null;
            if (Latest() != null) throw new InvalidOperationException("Use a new session");
            ImmutableArray<Operation> ids = [.. operations];
            Policy.ValidateIds(ids);
            return Issue(false, -1, [.. ids.Select(id => new Change(id, Read(id), Policy.Target(id)))]);
        }
    }

    // Recovery never resumes an uncompleted apply. Review the actual live diff before restoring.
    internal Review PreviewRestore(Operation? only = null)
    {
        lock (gate)
        {
            pending = null;
            var saved = Latest() ?? throw new InvalidOperationException("No backup");
            if (only != null && !saved.Steps.Any(s => s.Id == only))
                throw new SecurityException("Unknown rollback request");
            var remaining = saved.Steps.Reverse()
                .Where(s => s.Phase is not (Phase.Restored or Phase.Unchanged)).ToArray();
            if (only != null && remaining.Any(s => s.Id == only) && remaining[0].Id != only)
                throw new InvalidOperationException("Restore dependent first");
            var changes = ImmutableArray.CreateBuilder<Change>();
            foreach (var s in remaining.Where(s => only == null || s.Id == only))
            {
                if (s.Id == Operation.Layout) CheckDependents(saved);
                var live = Read(s.Id);
                if (live != s.Original && (s.Phase == Phase.Prepared || live != s.Target))
                    throw new InvalidOperationException("Rollback drift");
                changes.Add(new(s.Id, live, s.Original));
            }
            return Issue(true, saved.Sequence, changes.ToImmutable());
        }
    }

    void CheckDependents(Checkpoint state)
    {
        foreach (var s in state.Steps.Skip(1))
            if (s.Phase is Phase.Restored or Phase.Unchanged && Read(s.Id) != s.Original)
                throw new InvalidOperationException("Dependent changed since restoration");
    }

    Checkpoint Save(Checkpoint? previous, ImmutableArray<Step> steps)
    {
        CheckAccess();
        var next = new Checkpoint(journal.Session, owner.Principal, (previous?.Sequence ?? -1) + 1, clock.GetUtcNow(), steps);
        Policy.Validate(next, previous, journal.Session);
        journal.Append(next);
        var persisted = Latest();
        if (persisted == null || persisted.Sequence != next.Sequence || persisted.Session != next.Session ||
            persisted.At != next.At || !persisted.Steps.SequenceEqual(next.Steps))
            throw new InvalidDataException("Journal readback mismatch");
        return next;
    }

    // Confirmation is consumed even on failure. Never accept a reconstructed or superseded plan.
    internal void Confirm(Review review, bool approved, CancellationToken token = default)
    {
        lock (gate)
        {
            var expected = pending;
            pending = null;
            if (!approved || expected == null || !ReferenceEquals(review, expected) ||
                clock.GetElapsedTime(issued) >= TimeSpan.FromMinutes(2))
                throw new SecurityException("Fresh approval required");
            token.ThrowIfCancellationRequested();
            var state = Latest();
            if ((state?.Sequence ?? -1) != review.Revision || review.Session != journal.Session)
                throw new InvalidOperationException("Stale journal");
            foreach (var change in review.Changes)
                if (Read(change.Id) != change.From) throw new InvalidOperationException("Preview drift");

            state ??= Save(null, [.. review.Changes.Select(c => new Step(c.Id,c.From,c.To,
                c.From == c.To ? Phase.Unchanged : Phase.Prepared))]);

            foreach (var change in review.Changes)
            {
                token.ThrowIfCancellationRequested();
                var step = state.Steps.Single(s => s.Id == change.Id);
                if (step.Phase == Phase.Unchanged)
                {
                    if (Read(change.Id) != step.Original) throw new InvalidOperationException("Unchanged value drift");
                    continue;
                }
                var index = state.Steps.IndexOf(step);
                if (!review.Restore && index > 0 && Read(Operation.Layout) != Policy.Target(Operation.Layout))
                    throw new InvalidOperationException("Prerequisite drift");
                if (change.From != change.To)
                {
                    var intent = review.Restore ? Phase.Restoring : Phase.Applying;
                    if (step.Phase != intent)
                        state = Save(state, state.Steps.SetItem(index, step with { Phase = intent }));
                    if (review.Restore && index == 0) CheckDependents(state);
                    if (!review.Restore && index > 0 && Read(Operation.Layout) != Policy.Target(Operation.Layout))
                        throw new InvalidOperationException("Prerequisite changed during intent");
                    CheckAccess();
                    if (!device.CompareExchange(change.Id, change.From, change.To))
                        throw new InvalidOperationException("Concurrent modification");
                }
                if (Read(change.Id) != change.To) throw new InvalidOperationException("Verification failed");
                var done = review.Restore ? Phase.Restored : Phase.Applied;
                state = Save(state, state.Steps.SetItem(index, step with { Phase = done }));
            }
        }
    }
}
