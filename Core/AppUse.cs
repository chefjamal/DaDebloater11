using System.Collections.Immutable;
using System.Globalization;

namespace DaDebloater11;

// One app in the Windows list of apps that asked for the camera, microphone, location or account details.
public sealed record AppUse(string Name,bool? Allowed,DateTime? Last,bool Now)
{
    // Every version of a desktop program has its own entry, so equal names become one. The newest use comes first.
    public static ImmutableArray<AppUse> Merge(IEnumerable<AppUse> uses) => [..uses.GroupBy(u=>u.Name,StringComparer.OrdinalIgnoreCase)
        .Select(g=>new AppUse(g.First().Name,g.Any(u=>u.Allowed==true) ? true : g.Any(u=>u.Allowed==false) ? false : null,g.Max(u=>u.Last),g.Any(u=>u.Now)))
        .OrderByDescending(u=>u.Now).ThenByDescending(u=>u.Last ?? DateTime.MinValue).ThenBy(u=>u.Name,StringComparer.CurrentCultureIgnoreCase)];

    public string When(DateTime now)
    {
        if(Now) return "in use now";
        if(Last is not { } last) return "";
        int days=(now.Date-last.ToLocalTime().Date).Days;
        return days<=0 ? "today at "+last.ToLocalTime().ToString("t",CultureInfo.CurrentCulture) : days==1 ? "yesterday" : days<31 ? $"{days} days ago" : last.ToLocalTime().ToString("d",CultureInfo.CurrentCulture);
    }

    public static string Summary(IReadOnlyList<AppUse> uses,DateTime now)
    {
        if(uses.Count==0) return "No app asked for this yet.";
        var used=uses.Where(u=>u.Now || u.Last!=null).Take(2).Select(u=>$"{u.Name} ({u.When(now)})").ToArray();
        if(used.Length>0) return "Last used by "+string.Join(" and ",used)+".";
        // Newer Windows versions keep the dates in a protected file, so only the names are known.
        var allowed=uses.Where(u=>u.Allowed==true).Select(u=>u.Name).ToArray();
        if(allowed.Length==0) return uses.All(u=>u.Allowed==false) ? "Blocked for every app that asked." : "No app has access yet.";
        return "Allowed for "+(allowed.Length>3 ? $"{string.Join(", ",allowed[..2])} and {allowed.Length-2} more." : allowed.Length==1 ? allowed[0]+"." : $"{string.Join(", ",allowed[..^1])} and {allowed[^1]}.");
    }
}
