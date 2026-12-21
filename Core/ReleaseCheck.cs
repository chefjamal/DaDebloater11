using System.Text.Json;

namespace DaDebloater11;

public static class ReleaseCheck
{
    public const string Endpoint="https://api.github.com/repos/chefjamal/DaDebloater11/releases/latest";
    public const string Releases="https://github.com/chefjamal/DaDebloater11/releases";
    public const int Limit=65536;

    public static Version Parse(byte[] bytes)
    {
        if(bytes.Length is 0 or >Limit) throw new InvalidDataException();
        using var doc=JsonDocument.Parse(bytes,new JsonDocumentOptions { MaxDepth=16,AllowDuplicateProperties=false });
        var root=doc.RootElement;
        var tag=root.GetProperty("tag_name").GetString();
        if(tag is not {Length:>1 and <=40} || tag[0]!='v' || root.GetProperty("draft").GetBoolean() ||
            root.GetProperty("html_url").GetString()!=Releases+"/tag/"+tag) throw new InvalidDataException();
        var number=tag.EndsWith("-preview",StringComparison.Ordinal) ? tag[1..^8] : tag[1..];
        if(!Version.TryParse(number,out var version) || version.Build<0 || version.Revision>=0 ||
            version.ToString()!=number) throw new InvalidDataException();
        return version;
    }
}
