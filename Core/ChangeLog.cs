using System.Text.Json;

namespace DaDebloater11;

public enum ChangeArea { Preference, Startup, Package, Start, Tweak }
public sealed record LoggedChange(DateTimeOffset At,ChangeArea Area,string Key,bool Undo)
{
    public string Label()=>Area switch
    {
        ChangeArea.Preference=>GameProfiles.Label(Enum.GetValues<Preference>().Single(x=>x.ToString()==Key)),
        ChangeArea.Startup=>Key.Length<=StartupCatalog.LogLength && !Key.Any(char.IsControl) ? StartupCatalog.Title(Key) : throw new InvalidDataException(),
        ChangeArea.Package=>ProfileApps.Catalog.Single(x=>x.Family==Key).Name,
        ChangeArea.Tweak=>TweakCatalog.Items.Single(x=>x.Key==Key).Title,
        ChangeArea.Start=>Enum.GetValues<StartRule>().Single(x=>x.ToString()==Key).ToString(),
        _=>throw new InvalidDataException()
    };

    public static LoggedChange[] Append(IEnumerable<LoggedChange> prior,IEnumerable<LoggedChange> updates)=>
        prior.Concat(updates).TakeLast(100).ToArray();

    public static LoggedChange[] Decode(byte[] data)
    {
        if(data.Length is 0 or >48000) throw new InvalidDataException();
        var rows=JsonSerializer.Deserialize<LoggedChange[]>(data,new JsonSerializerOptions
            { MaxDepth=3,AllowDuplicateProperties=false,UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow });
        if(rows==null || rows.Length>100) throw new InvalidDataException();
        foreach(var row in rows)
        {
            if(row==null || row.At==default || string.IsNullOrEmpty(row.Key)) throw new InvalidDataException();
            _=row.Label();
        }
        return rows;
    }
}
