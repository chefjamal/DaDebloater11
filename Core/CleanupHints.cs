namespace DaDebloater11;

public static class CleanupHints
{
    // Display hints only. These names are never supplied to an installation or removal operation.
    public static IEnumerable<string> Review(Inventory? inventory,IEnumerable<Removal> saved)
    {
        if(inventory==null) { yield return "Inventory unavailable. Scan again."; yield break; }
        if(!inventory.PackagesComplete) yield return "Package inventory incomplete. Returned apps cannot be verified.";
        else
            foreach(var item in saved)
                if(inventory.Entries.Any(e=>e.Source==Source.Package && e.Family==item.Family))
                    yield return "Registered again · "+ProfileApps.Lookup(item.Family).Name;
        string[] names=["Dell SupportAssist","HP Support Assistant","Lenovo Vantage","MyASUS","Acer Care Center",
            "HP JumpStart","ASUS Giftbox","Dell Digital Delivery","Lenovo Welcome","Booking.com","TikTok","Candy Crush"];
        foreach(var app in inventory.Entries.Where(x=>x.Source is Source.Desktop or Source.Package)
            .Select(x=>x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Order().Take(5000))
        {
            if(app.Length is 0 or >120 || app.Any(char.IsControl)) continue;
            if(names.Any(n=>app.StartsWith(n,StringComparison.OrdinalIgnoreCase))) yield return "Vendor or promotion · "+app;
            else if(app.Contains(" Trial",StringComparison.OrdinalIgnoreCase) || app.StartsWith("Trial ",StringComparison.OrdinalIgnoreCase))
                yield return "Possible trial · "+app;
        }
    }

    public static string Drift(Choice original,Choice target,Choice actual)=>actual==target ? "As requested" :
        actual==original ? "Back to original" : "Changed elsewhere";
}
