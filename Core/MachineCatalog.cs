namespace DaDebloater11;

public enum MachineId : byte { LongPaths=1, VerboseStatus, NoBlur, NoActivityFeed, NoPeerDownloads }
public sealed record MachineOption(MachineId Id,string Title,string Path,string Value,byte Target);

public static class MachineCatalog
{
    // These arguments only select a review in the non-elevated client. They never authorize an operation.
    public static string ReviewArgument(MachineId id,bool undo)
    {
        if(!Enum.IsDefined(id)) throw new ArgumentOutOfRangeException(nameof(id));
        return (undo ? "--review-undo-" : "--review-apply-")+id;
    }

    public static (MachineOption Option,bool Undo)? ParseReview(string[] args)
    {
        if(args.Length!=1) return null;
        foreach(var option in Options)
            foreach(bool undo in new[]{false,true})
                if(args[0]==ReviewArgument(option.Id,undo)) return (option,undo);
        return null;
    }

    public static bool Supported(Snapshot? pc,DateOnly today)=>pc is { Managed:false,Edition.Length:>0 } &&
        Planner.Supported(pc,today) && !pc.Edition.StartsWith("Core",StringComparison.OrdinalIgnoreCase);

    const string SystemPolicy=@"SOFTWARE\Policies\Microsoft\Windows\System";
    public static readonly System.Collections.Immutable.ImmutableArray<MachineOption> Options =
    [
        new(MachineId.LongPaths,"Enable long paths for compatible apps",@"SYSTEM\CurrentControlSet\Control\FileSystem","LongPathsEnabled",1),
        new(MachineId.VerboseStatus,"Show detailed sign-in and shutdown messages",@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System","VerboseStatus",1),
        new(MachineId.NoBlur,"Disable sign-in background blur",SystemPolicy,"DisableAcrylicBackgroundOnLogon",1),
        new(MachineId.NoActivityFeed,"Turn off the Windows activity feed",SystemPolicy,"EnableActivityFeed",0),
        new(MachineId.NoPeerDownloads,"Disable peer downloads for Delivery Optimization",@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization","DODownloadMode",0)
    ];
}
