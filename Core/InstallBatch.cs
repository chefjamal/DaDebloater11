using System.Collections.Immutable;

namespace DaDebloater11;

public enum QueueItemState { Completed, Failed, Blocked, Skipped }
public sealed record InstallResult(Software App, QueueItemState State, int? ExitCode = null)
{
    public string Summary => $"{App.Name} · {State}" + (ExitCode is int code and not 0 ? $" (0x{code:X8})" : "");
}

public sealed class InstallBatch
{
    public ImmutableArray<Software> Items { get; }
    int started;

    public InstallBatch(IEnumerable<Software> selected)
    {
        var items = selected.Take(SoftwareCatalog.Items.Length + 1).ToImmutableArray();
        if (items.IsEmpty || items.Length > SoftwareCatalog.Items.Length ||
            items.Any(app => !SoftwareCatalog.Items.Contains(app)) ||
            items.Select(app => app.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new ArgumentException("Choose distinct catalog entries.", nameof(selected));
        Items = items;
    }

    // One reviewed snapshot, one execution. Never interrupt an active vendor installer.
    public async Task<ImmutableArray<InstallResult>> RunAsync(Func<Software,Task<int>> install,
        Action<int,Software> starting, CancellationToken stop)
    {
        if (Interlocked.Exchange(ref started,1) != 0) throw new InvalidOperationException("Review the selection again.");
        var results = ImmutableArray.CreateBuilder<InstallResult>(Items.Length);
        bool blocked = false;
        foreach (var app in Items)
        {
            if (blocked || stop.IsCancellationRequested)
            {
                results.Add(new(app,QueueItemState.Skipped));
                continue;
            }
            starting(results.Count+1,app);
            try
            {
                int code = await install(app);
                results.Add(new(app,code == 0 ? QueueItemState.Completed : QueueItemState.Failed,code));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                results.Add(new(app,QueueItemState.Blocked));
                blocked = true;
            }
        }
        return results.MoveToImmutable();
    }
}
