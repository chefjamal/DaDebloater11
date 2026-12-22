using System.Text.Json;

namespace DaDebloater11;

public sealed record ProcessGroup(string Name,int Count,long WorkingBytes,double? Cpu=null)
{
    // Unknown numbers stay at the end in both directions.
    public static IEnumerable<ProcessGroup> Sorted(IEnumerable<ProcessGroup> groups,string by,bool down)
    {
        if(by=="Name") return down ? groups.OrderByDescending(g=>g.Name,StringComparer.OrdinalIgnoreCase) : groups.OrderBy(g=>g.Name,StringComparer.OrdinalIgnoreCase);
        double? Number(ProcessGroup g)=>by switch { "Cpu"=>g.Cpu,"Count"=>g.Count,_=>g.WorkingBytes>0 ? g.WorkingBytes : null };
        var known=groups.OrderBy(g=>Number(g)==null);
        return (down ? known.ThenByDescending(Number) : known.ThenBy(Number)).ThenBy(g=>g.Name,StringComparer.OrdinalIgnoreCase);
    }
}
public sealed record LiveReading(double? Cpu,long Used,long Total,ProcessGroup[] Groups)
{
    public int Processes => Groups.Sum(g=>g.Count);
    // One process number for each name, so the page can look up the icon.
    public IReadOnlyDictionary<string,int> Samples { get; init; }=new Dictionary<string,int>();
}

public sealed record ActivitySnapshot(DateTimeOffset At,double? Cpu,long Used,long Total,Dictionary<string,int> Names)
{
    public double? BootSeconds { get; init; }
    public int? BootApps { get; init; }
    public int? OptionalApps { get; init; }
    public int Processes => Names.Values.Sum();
    public void Validate()
    {
        if (BootSeconds is <0 or >86400 || BootSeconds.HasValue && !double.IsFinite(BootSeconds.Value) ||
            BootApps is <0 or >100000 || OptionalApps is <0 or >10000 ||
            At==default || Cpu is <0 or >100 || (Cpu.HasValue && !double.IsFinite(Cpu.Value)) ||
            Total<=0 || Used<0 || Used>Total || Names is not { Count:>0 and <=4096 } ||
            Names.Any(p=>string.IsNullOrWhiteSpace(p.Key) || p.Key.Length>256 || p.Key.Any(char.IsControl) ||
                p.Value is <=0 or >1000000) || Names.Values.Sum(v=>(long)v)>1000000)
            throw new InvalidDataException();
    }

    public static ActivitySnapshot Measure(IReadOnlyList<LiveReading> readings,DateTimeOffset at)
    {
        // Total RAM can change between readings under VM dynamic memory or memory hot-add.
        // Report the largest total seen; the averaged use never exceeds it.
        if (readings.Count!=5 || readings.Any(r=>r.Total<=0 || r.Used<0 || r.Used>r.Total
            || r.Cpu is <0 or >100 || r.Groups.Length==0)) throw new InvalidDataException();
        var result=new ActivitySnapshot(at,readings.All(r=>r.Cpu.HasValue) ? readings.Average(r=>r.Cpu) : null,
            (long)readings.Average(r=>(double)r.Used),readings.Max(r=>r.Total),
            readings[^1].Groups.ToDictionary(g=>g.Name,g=>g.Count));
        result.Validate();
        return result;
    }
}

public sealed record ActivityPair(Guid Revision,ActivitySnapshot Before,ActivitySnapshot? After)
{
    public ActivityPair Compare(ActivitySnapshot after)
    {
        after.Validate();
        if (after.At<Before.At) throw new InvalidDataException();
        return new(Guid.NewGuid(),Before,after);
    }

    public IEnumerable<(string Name,int Delta)> Changes()
    {
        if (After==null) yield break;
        foreach(var name in Before.Names.Keys.Union(After.Names.Keys).Order(StringComparer.OrdinalIgnoreCase))
        {
            int delta=After.Names.GetValueOrDefault(name)-Before.Names.GetValueOrDefault(name);
            if (delta!=0) yield return (name,delta);
        }
    }

    public byte[] Encode()
    {
        Validate();
        var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
        return bytes.Length<=524288 ? bytes : throw new InvalidDataException();
    }

    void Validate()
    {
        if(Revision==Guid.Empty || Before==null || After?.At<Before.At) throw new InvalidDataException();
        Before.Validate();
        After?.Validate();
    }

    public static ActivityPair Decode(byte[] bytes)
    {
        if(bytes.Length>524288) throw new InvalidDataException();
        var result=JsonSerializer.Deserialize<ActivityPair>(bytes) ?? throw new InvalidDataException();
        result.Validate();
        return result;
    }
}

public interface IActivityStore
{
    ActivityPair? Read();
    void Replace(Guid? expected,ActivityPair? next);
}

public sealed class ActivityHistory(IActivityStore store)
{
    public ActivityPair? Current { get; private set; }
    public void Load() => Current=store.Read();
    public void Record(ActivitySnapshot sample,bool after)
    {
        sample.Validate();
        var next=after ? (Current ?? throw new InvalidOperationException()).Compare(sample)
            : new ActivityPair(Guid.NewGuid(),sample,null);
        store.Replace(Current?.Revision,next);
        Current=next;
    }
    public void Clear()
    {
        store.Replace(Current?.Revision,null);
        Current=null;
    }
}

public static class WorkloadSampler
{
    public static async Task<ActivitySnapshot> Run(Func<Task<LiveReading>> read,
        Func<int,CancellationToken,Task> wait,Action<int> progress,CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        progress(0);
        await read();
        List<LiveReading> readings=[];
        for(int i=1;i<=5;i++)
        {
            await wait(2000,stop);
            stop.ThrowIfCancellationRequested();
            readings.Add(await read());
            progress(i*2);
        }
        stop.ThrowIfCancellationRequested();
        return ActivitySnapshot.Measure(readings,DateTimeOffset.UtcNow);
    }
}
