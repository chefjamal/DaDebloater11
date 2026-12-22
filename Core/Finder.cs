namespace DaDebloater11;

// One thing the search at the top of the menu can open.
public record Findable(string Title,string Detail,string Place);

public static class Finder
{
    // Every word has to be there. A match in the title comes before one in the explanation, and one place never fills the whole list.
    public static (T[] Shown,int Total) Find<T>(IEnumerable<T> items,string query,int most=12,int each=4) where T:Findable
    {
        query=query.Trim();
        var words=query.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if(query.Length<2) return ([],0);
        const StringComparison any=StringComparison.CurrentCultureIgnoreCase;
        var found=items.Where(i=>words.All(w=>i.Title.Contains(w,any) || i.Detail.Contains(w,any) || i.Place.Contains(w,any)))
            .Select(i=>(Item:i,Rank:i.Title.Equals(query,any) ? 0 : i.Title.StartsWith(query,any) ? 1 : words.All(w=>i.Title.Contains(w,any)) ? 2 : 3))
            .OrderBy(x=>x.Rank).ToArray();
        var first=found.GroupBy(x=>x.Item.Place.Split(" · ")[0]).SelectMany(g=>g.Take(each)).ToHashSet();
        var shown=found.Where(first.Contains).Concat(found.Where(x=>!first.Contains(x))).Take(most).OrderBy(x=>x.Rank).Select(x=>x.Item).ToArray();
        return (shown,found.Length);
    }
}
