using System.Collections.Immutable;
using System.Text;

namespace DaDebloater11;

public static partial class PersonalSettings
{
    const string HomeList="HomeTweaks";
    // Names of the tweaks Home turned on. Only compiled names that still have their own saved original count.
    public static ImmutableArray<string> HomeTweaks()
    {
        if(ShellReceipt(HomeList) is not { } data) return [];
        var names=Encoding.UTF8.GetString(data).Split(',');
        return [..TweakCatalog.Items.Where(t=>names.Contains(t.Key,StringComparer.Ordinal) && TweakSaved(t)).Select(t=>t.Key)];
    }
    public static void SaveHomeTweaks(IEnumerable<string> keys) => Locked(_=>
    {
        var list=string.Join(',',keys.Distinct(StringComparer.Ordinal));
        if(list.Length>0) SaveShell(HomeList,Encoding.UTF8.GetBytes(list));
        else if(ShellReceipt(HomeList)!=null) SaveShell(HomeList,null);
    });
}
