using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DaDebloater11;

// Everything from Machine on needs the administrator step.
public enum EditKind { User, Graphics, Bit, Machine, Service, Task, Boot, Hibernate, Power, KeyOff, Folder, Tcp, Nvidia, Feature, UserPolicy, SignIn, Amd }

// Values travel as text so an original can be saved and compared exactly: d: DWORD, q: QWORD, s: string, e: expandable string, b: binary.
// A null target means the value is removed.
public sealed record TweakEdit(EditKind Kind,string Path,string Name,string? Target);

// Level is the lightest preset that selects this tweak: 1 Light, 2 Medium, 3 Heavy, 0 never.
public sealed record Tweak(string Key,string Group,string Title,string Detail,string Risk,int Level,ImmutableArray<TweakEdit> Edits)
{
    public bool Admin => Edits.Any(e=>e.Kind>=EditKind.Machine);
    // Two tweaks that set the same value to different things, such as two DNS providers. Only one can be on.
    public bool Clashes(Tweak other) => Key!=other.Key && Edits.Any(e=>other.Edits.Any(o=>o.Kind==e.Kind &&
        o.Path.Equals(e.Path,StringComparison.OrdinalIgnoreCase) && o.Name.Equals(e.Name,StringComparison.OrdinalIgnoreCase)));
    // PCI maker number of the graphics card an option is for. Null means every PC.
    public string? CardMaker => Key.StartsWith("Nvidia",StringComparison.Ordinal) ? "10DE" : Key.StartsWith("Amd",StringComparison.Ordinal) ? "1002" : null;
    // Changes what the desktop looks like. Home leaves these out when look changes are off.
    public bool Look => Group is "Taskbar" or "Start and windows" or "File Explorer" or "Folders in File Explorer" or "Right-click menu" or "Visual effects" or "Wallpaper" ||
        Key is "WindowAnimation" or "IconShadows" or "Selection" or "Peek";
    public bool Protection => Group==TweakCatalog.ProtectionGroup;
    public string When => Admin ? "Restart to finish" : "Sign out and back in to finish";
}

// Created is the topmost registry key that did not exist, so Undo can remove the keys an apply added.
public sealed record TweakRow(EditKind Kind,string Path,string Name,string? From,string? To,string? Created);
public sealed record TweakPlan(Tweak Tweak,ImmutableArray<TweakRow> Rows,bool Undo,int Changed)
{
    public bool Already => !Undo && Changed==0;
    // Another option applied in the same step may have made a shared registry key since the review. The values decide.
    public bool Matches(TweakPlan other) => Tweak.Key==other.Tweak.Key && Undo==other.Undo && Changed==other.Changed &&
        Rows.Select(r=>r with { Created=null }).SequenceEqual(other.Rows.Select(r=>r with { Created=null }));
    // Turning on the same values, only the original moved since the review. Windows picks its default printer by itself on a new PC, for example.
    // The administrator step reads the original right before it changes something as well.
    public bool SameChange(TweakPlan other) => Tweak.Key==other.Tweak.Key && !Undo && !other.Undo && !other.Already &&
        Rows.Select(r=>r with { Created=null,From=null }).SequenceEqual(other.Rows.Select(r=>r with { Created=null,From=null }));
}

public interface ITweakHost
{
    IEnumerable<string> Expand(string path);
    bool Available(EditKind kind,string path,string name);
    string? Read(EditKind kind,string path,string name);
    string? FirstMissing(EditKind kind,string path);
    void Write(EditKind kind,string path,string name,string? value);
    void Prune(EditKind kind,string path,string top);
    byte[]? Receipt(string key);
    void SaveReceipt(string key,byte[]? data);
    // Returns only when changes of these kinds are on the disk.
    void SaveToDisk(IEnumerable<EditKind> kinds);
}

public sealed class TweakClashException(string other) : InvalidOperationException($"Undo \"{other}\" first. Both change the same setting.")
{
    public string Other { get; }=other;
}

// A few Windows values can be changed in Basic settings and by a tweak. Two saved originals for one value could put back the wrong one,
// so while one side has it changed, the other side asks to undo that first. The shared value is always the first edit of the tweak.
public static class SharedValues
{
    public static ImmutableArray<(Preference Setting,string Tweak)> Pairs { get; }=
    [
        (Preference.MenuAnimation,"FxMenus"),(Preference.ComboAnimation,"FxCombo"),(Preference.SmoothLists,"FxLists"),(Preference.Tooltips,"FxTips"),
        (Preference.DragContents,"DragOutline"),(Preference.WindowSnap,"NoSnap"),(Preference.PointerAcceleration,"MouseAcceleration")
    ];
    public static Tweak? TweakFor(Preference id)=>Pairs.FirstOrDefault(p=>p.Setting==id).Tweak is { } key ? TweakCatalog.Items.Single(t=>t.Key==key) : null;
    // Changing only the other values of the tweak, or undoing it, is always fine.
    public static void Check(TweakPlan plan,Func<Preference,bool> changedAlone)
    {
        if(plan.Undo || plan.Already) return;
        foreach(var (setting,key) in Pairs)
            if(key==plan.Tweak.Key && plan.Tweak.Edits[0] is var edit && plan.Rows.Any(r=>r.Kind==edit.Kind && r.Path==edit.Path && r.Name==edit.Name) && changedAlone(setting))
                throw new TweakClashException(Preferences.Options.Single(o=>o.Id==setting).Title);
    }
}

public static class TweakEngine
{
    sealed record Saved(string Key,TweakRow[] Rows);
    static readonly JsonSerializerOptions Strict=new() { MaxDepth=4,AllowDuplicateProperties=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow };

    static bool Owns(Tweak tweak,TweakRow row) => tweak.Edits.Any(e=>e.Kind==row.Kind && e.Name==row.Name && e.Target==row.To &&
        (e.Path==row.Path || e.Path.EndsWith(@"\*",StringComparison.Ordinal) && row.Path.StartsWith(e.Path[..^1],StringComparison.Ordinal) &&
            Child(e.Path,row.Path[(e.Path.Length-1)..])));
    // Network adapters and power plans are identifiers. Monitors and tray icons have names Windows picks.
    public static bool Child(string pattern,string name) => Guid.TryParseExact(name,"B",out _) ||
        pattern is TweakCatalog.Monitors or TweakCatalog.TrayIcons && name.Length is >0 and <=255 && !name.Contains('\\');

    static TweakRow[]? Load(ITweakHost host,Tweak tweak)
    {
        if(host.Receipt(tweak.Key) is not { } data) return null;
        Saved? saved;
        try { saved=data.Length is >0 and <=65536 ? JsonSerializer.Deserialize<Saved>(data,Strict) : null; }
        catch(JsonException) { saved=null; }
        // A saved record may only name values this version compiled in, and only below the place it belongs to.
        if(saved?.Rows is not { Length:>0 } rows || saved.Key!=tweak.Key || rows.Any(r=>r==null || !Owns(tweak,r) ||
            r.Created!=null && r.Path!=r.Created && !r.Path.StartsWith(r.Created+@"\",StringComparison.Ordinal)) ||
            rows.DistinctBy(r=>(r.Kind,r.Path,r.Name)).Count()!=rows.Length)
            throw new InvalidDataException("The saved original could not be read.");
        return rows;
    }

    // True only for a policy that was absent before this app set it and that still holds our value. Anything unclear counts as somebody else's.
    public static bool OwnPolicy(ITweakHost host,string path,string name)
    {
        bool Same(EditKind kind,string at,string value)=>kind==EditKind.Machine && at.Equals(path,StringComparison.OrdinalIgnoreCase) && value.Equals(name,StringComparison.OrdinalIgnoreCase);
        foreach(var tweak in TweakCatalog.Items.Where(t=>t.Admin && t.Edits.Any(e=>Same(e.Kind,e.Path,e.Name))))
            try
            {
                if(Load(host,tweak)?.Any(r=>Same(r.Kind,r.Path,r.Name) && r.From==null && r.To!=null && host.Read(r.Kind,r.Path,r.Name)==r.To)==true) return true;
            }
            catch(InvalidDataException) { }
        return false;
    }

    static IEnumerable<string> Paths(ITweakHost host,string path) => path.EndsWith(@"\*",StringComparison.Ordinal) ?
        host.Expand(path[..^2]).Order(StringComparer.Ordinal) : [path];

    // Never turn a service back on: a service the user already set lower stays as it is.
    static bool Needed(TweakRow row) => row.From!=row.To && !(row.Kind==EditKind.Service && string.CompareOrdinal(row.From,row.To)>=0);

    public static TweakPlan Inspect(ITweakHost host,Tweak tweak)
    {
        if(Load(host,tweak) is { } saved)
            return new(tweak,[..saved],true,saved.Count(r=>host.Read(r.Kind,r.Path,r.Name)==r.To));
        if(TweakCatalog.Items.FirstOrDefault(t=>t.Clashes(tweak) && host.Receipt(t.Key)!=null) is { } other)
            throw new TweakClashException(other.Title);
        var rows=ImmutableArray.CreateBuilder<TweakRow>();
        foreach(var edit in tweak.Edits)
            foreach(var path in Paths(host,edit.Path))
                if(host.Available(edit.Kind,path,edit.Name))
                    rows.Add(new(edit.Kind,path,edit.Name,host.Read(edit.Kind,path,edit.Name),edit.Target,host.FirstMissing(edit.Kind,path)));
        if(rows.Count==0) throw new InvalidOperationException("Not present on this PC.");
        var needed=rows.Where(Needed).ToImmutableArray();
        return new(tweak,needed.IsEmpty ? rows.ToImmutable() : needed,false,needed.Length);
    }

    // Puts back only what still holds our value. A value changed since then belongs to whoever changed it.
    static int Restore(ITweakHost host,IEnumerable<TweakRow> rows)
    {
        int left=0;
        foreach(var row in rows.Reverse())
        {
            var now=host.Read(row.Kind,row.Path,row.Name);
            if(now==row.To)
            {
                host.Write(row.Kind,row.Path,row.Name,row.From);
                // Explorer writes its own default for a tray icon as soon as our value is gone. That is a finished Undo, not a failed one.
                var after=host.Read(row.Kind,row.Path,row.Name);
                if(after!=row.From && (row.From!=null || after==row.To)) throw new IOException("Windows did not accept the original value.");
            }
            else if(now!=row.From) { left++; continue; }
            if(row.Created!=null && row.From==null) host.Prune(row.Kind,row.Path,row.Created);
        }
        return left;
    }

    // A key this option made can still hold values of another active option. That one removes it with its own Undo.
    static void PassOn(ITweakHost host,TweakPlan plan)
    {
        foreach(var made in plan.Rows.Where(r=>r.Created!=null && r.From==null).DistinctBy(r=>(r.Kind,r.Created)))
            foreach(var other in TweakCatalog.Items.Where(t=>t.Key!=plan.Tweak.Key && t.Edits.Any(e=>e.Kind==made.Kind && Below(e.Path,made.Created!)) && host.Receipt(t.Key)!=null))
            {
                if(Load(host,other) is not { } rows || !rows.Any(r=>Inherits(r,made))) continue;
                host.SaveReceipt(other.Key,JsonSerializer.SerializeToUtf8Bytes(new Saved(other.Key,[..rows.Select(r=>Inherits(r,made) ? r with { Created=made.Created } : r)])));
            }
    }
    static bool Below(string path,string top) => path==top || path.StartsWith(top+@"\",StringComparison.Ordinal);
    static bool Inherits(TweakRow row,TweakRow made) => row.Kind==made.Kind && row.From==null && Below(row.Path,made.Created!) && (row.Created==null || row.Created.Length>made.Created!.Length);

    // Returns how many values were left alone because something else changed them after the apply.
    public static int Commit(ITweakHost host,TweakPlan plan)
    {
        var now=Inspect(host,plan.Tweak);
        if(!now.Matches(plan)) throw new InvalidOperationException("This setting changed. Refresh and review it again.");
        plan=now;
        if(plan.Undo)
        {
            int left=Restore(host,plan.Rows);
            PassOn(host,plan);
            // Without this a power cut could bring our value back after its saved original is gone.
            host.SaveToDisk(plan.Rows.Select(r=>r.Kind));
            host.SaveReceipt(plan.Tweak.Key,null);
            return left;
        }
        if(plan.Already) return 0;
        host.SaveReceipt(plan.Tweak.Key,JsonSerializer.SerializeToUtf8Bytes(new Saved(plan.Tweak.Key,[..plan.Rows])));
        try
        {
            foreach(var row in plan.Rows)
            {
                host.Write(row.Kind,row.Path,row.Name,row.To);
                if(host.Read(row.Kind,row.Path,row.Name)!=row.To) throw new IOException("Windows did not keep the new value.");
            }
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            // The record stays if this fails too, so Undo remains available.
            if(Restore(host,plan.Rows)==0)
            {
                host.SaveToDisk(plan.Rows.Select(r=>r.Kind));
                host.SaveReceipt(plan.Tweak.Key,null);
            }
            throw;
        }
        return 0;
    }

    public const string ApplyArgument="--admin-apply",UndoArgument="--admin-undo",OnceArgument="--admin-once";
    public static OneWayAction? ParseOnce(string[] args) => args.Length==2 && args[0]==OnceArgument ? OneWay.Items.SingleOrDefault(a=>a.Admin && a.Key==args[1]) : null;
    // Only compiled names cross into the administrator process. Never paths, values or commands.
    public static (ImmutableArray<Tweak> Items,bool Undo)? ParseArguments(string[] args)
    {
        if(args.Length!=2 || args[0] is not (ApplyArgument or UndoArgument)) return null;
        var keys=args[1].Split(',');
        var items=TweakCatalog.Items.Where(t=>t.Admin && keys.Contains(t.Key,StringComparer.Ordinal)).ToImmutableArray();
        return items.Length>0 && items.Length==keys.Length ? (items,args[0]==UndoArgument) : null;
    }
}
