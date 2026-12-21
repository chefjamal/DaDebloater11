using System.Text.Json;

namespace DaDebloater11;

// Settings only. Imported files cannot contain removals, installers, paths or executable instructions.
public sealed record SetupProfile(GameProfile Preset,ulong Selection,bool Appearance)
{
    public byte[] Encode()
    {
        var ids=PresetSelection.Resolve(Preset,Selection);
        return JsonSerializer.SerializeToUtf8Bytes(new { version=1,preset=Preset.ToString(),appearance=Appearance,
            settings=ids.Select(id=>id.ToString()) },new JsonSerializerOptions { WriteIndented=true });
    }

    public static SetupProfile Decode(byte[] bytes)
    {
        if(bytes.Length is 0 or >16384) throw new InvalidDataException();
        using var doc=JsonDocument.Parse(bytes,new JsonDocumentOptions { MaxDepth=3,AllowDuplicateProperties=false });
        var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object || root.EnumerateObject().Count()!=4 || root.GetProperty("version").GetInt32()!=1)
            throw new InvalidDataException();
        var preset=root.GetProperty("preset").GetString() switch
        {
            "Light"=>GameProfile.Light,"Medium"=>GameProfile.Medium,"Heavy"=>GameProfile.Heavy,
            _=>throw new InvalidDataException()
        };
        bool appearance=root.GetProperty("appearance").GetBoolean();
        ulong mask=0;
        foreach(var value in root.GetProperty("settings").EnumerateArray())
        {
            var id=Preferences.Options.SingleOrDefault(x=>x.Id.ToString()==value.GetString())?.Id ?? throw new InvalidDataException();
            ulong bit=PresetSelection.Bit(id);
            if((mask&bit)!=0) throw new InvalidDataException();
            mask|=bit;
        }
        return new(preset,mask,appearance);
    }
}
