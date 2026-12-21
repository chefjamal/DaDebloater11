using System.Collections.Immutable;

namespace DaDebloater11;

public sealed record DriverInfo(string Device,string Manufacturer,string Provider,string Version,string Class);
public sealed record PcDetails(ImmutableArray<Fact> Specs,ImmutableArray<DriverInfo> Drivers,bool Partial);
public sealed record PlanInfo(Guid Id,string Name);
public sealed record PlanChange(Guid Original,Guid Target);
public interface IPlanHost
{
    Guid Current();
    bool Exists(Guid id);
    PlanChange? Saved();
    void Save(PlanChange? change);
    void Activate(Guid id);
}

public static class PerformancePlans
{
    public static readonly Guid Ultimate = new("e9a42b02-d5df-448d-aa00-03f14749eb61");
    public static bool CanCreate(bool desktop,bool ac,bool batteryAbsent,bool modernStandby,bool existing) =>
        desktop && ac && batteryAbsent && !modernStandby && !existing;
    public static void Commit(IPlanHost host,PlanChange change,bool undo)
    {
        if (change.Original==Guid.Empty || change.Target==Guid.Empty || change.Original==change.Target ||
            host.Saved()!=(undo ? change : null) || !host.Exists(change.Original) || !host.Exists(change.Target))
            throw new InvalidOperationException("The selected plans or backup changed.");
        var current=host.Current();
        if (current!=(undo ? change.Target : change.Original) && !(undo && current==change.Original))
            throw new InvalidOperationException("The active plan changed outside this app.");
        if (!undo) host.Save(change);
        if (host.Saved()!=change || host.Current()!=current) throw new InvalidOperationException("Review the plan again.");
        var destination=undo ? change.Original : change.Target;
        if (current!=destination) host.Activate(destination);
        if (host.Current()!=destination) throw new IOException("Windows did not activate this plan.");
        if (undo)
        {
            host.Save(null);
            if (host.Saved()!=null) throw new IOException();
        }
    }
}
