using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

// Surfaces, text and accent of one palette. The tones for risk and topics are shared by all dark or all light ones.
public sealed record Palette(string Name,bool Light,string Canvas,string Rail,string Panel,string Raised,string Hover,string Edge,string Ink,string Muted,string Accent,string AccentInk)
{
    // The first one is the default and matches Look.xaml.
    public static readonly Palette[] All=
    [
        new("OLED black",false,"#000000","#000000","#0F1013","#1A1C20","#25282E","#25272D","#ECEEF1","#AAB1BB","#5FDCC0","#03201A"),
        new("Midnight",false,"#0B1220","#080E1A","#121B2D","#1B2740","#25344F","#26344E","#E8EEF9","#A7B4CC","#6CB2FF","#03182F"),
        new("Graphite",false,"#17181A","#121314","#202224","#2A2D30","#36393D","#36393D","#F0F0F0","#B4B7BC","#FFB454","#2A1800"),
        new("Violet night",false,"#14101F","#0F0B18","#1D172C","#2A2140","#372C52","#362C50","#EFEAFB","#B8AED0","#C29BFF","#1E0A3C"),
        new("Forest",false,"#0C1511","#08100C","#13201A","#1C2D25","#283D33","#273B31","#E7F2EC","#A5B9AE","#8ADB7C","#0B2407"),
        new("Ember",false,"#170F0E","#110A09","#221716","#31211F","#412C29","#3F2B28","#F7ECE9","#C6B0AB","#FF8F73","#330D03"),
        new("Rose night",false,"#170D14","#11090F","#22141D","#321E2B","#43293A","#402838","#F9EAF2","#C9AEBD","#FF8FC0","#38061E"),
        new("Daylight",true,"#F3F6F9","#EAEFF4","#FFFFFF","#EFF3F6","#E1E8EE","#D3DBE2","#1A222B","#4F5A66","#006952","#FFFFFF"),
        new("Paper",true,"#F8F4EC","#F0EADF","#FFFDF8","#F3EEE3","#E8E0D0","#DED5C3","#2A241B","#625849","#8A4B08","#FFFFFF"),
        new("Sky",true,"#EEF5FC","#E2EDF8","#FFFFFF","#EAF2FA","#D8E6F4","#CBDCEC","#14233A","#48597A","#0A57B5","#FFFFFF"),
        new("Lavender",true,"#F5F2FB","#ECE7F7","#FFFFFF","#F1EDF9","#E3DBF3","#D8CFEA","#241B38","#5B5075","#6436B5","#FFFFFF"),
        new("Mint",true,"#EFF8F3","#E3F1EA","#FFFFFF","#EAF5EF","#D7EADF","#C9DFD3","#15281E","#48604F","#17693A","#FFFFFF"),
        new("Blossom",true,"#FCF3F6","#F6E7ED","#FFFFFF","#F9EEF2","#F0DCE4","#E8D0DA","#331A25","#6E4F5C","#A8235F","#FFFFFF")
    ];

    static Color Parse(string text)=>(Color)ColorConverter.ConvertFromString(text);
    public static double Contrast(string a,string b)
    {
        static double Light(Color c)
        {
            static double Part(byte v) { double x=v/255d; return x<=.04045 ? x/12.92 : Math.Pow((x+.055)/1.055,2.4); }
            return .2126*Part(c.R)+.7152*Part(c.G)+.0722*Part(c.B);
        }
        double x=Light(Parse(a)),y=Light(Parse(b));
        return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
    static readonly (string Name,string Day,string Night)[] Tones=
    [
        ("Info","0A57B5","8AB8FF"),("Violet","6436B5","C4A9FF"),("Rose","A8235F","FF9FC0"),("Cyan","00677F","7AD3F0"),("Orange","9A4200","FFB787"),
        ("Good","17693A","7FDD9E"),("Warning","7D5200","F2C867"),("Error","AE2029","FF9A9D")
    ];
    public IEnumerable<(string Key,string Color)> Colors()
    {
        foreach(var pair in new[]{("Canvas",Canvas),("Rail",Rail),("Panel",Panel),("Raised",Raised),("Hover",Hover),("Edge",Edge),("Ink",Ink),("Muted",Muted),("Accent",Accent),("AccentInk",AccentInk)}) yield return pair;
        // The soft background of a tone is made from its own color.
        string soft=Light ? "#17" : "#24";
        yield return ("AccentSoft",soft+Accent[1..]);
        foreach(var (name,day,night) in Tones) { yield return (name+"Ink","#"+(Light ? day : night)); yield return (name+"Soft",soft+(Light ? day : night)); }
    }
}

public partial class MainWindow
{
    public string ThemeName { get; private set; }=Palette.All[0].Name;

    // ThemeMode is a preview API in WPF 10. Keep its use confined to presentation.
#pragma warning disable WPF0001
    public void UseTheme(string? name)
    {
        var palette=Palette.All.FirstOrDefault(p=>p.Name==name) ?? Palette.All[0];
        ThemeName=palette.Name;
        var mode=palette.Light ? ThemeMode.Light : ThemeMode.Dark;
        if(Application.Current.ThemeMode!=mode) Application.Current.ThemeMode=mode;
        foreach(var (key,color) in palette.Colors()) Resources[key]=new BrushConverter().ConvertFromString(color)!;
        HighlightPreset();
        if(ThemeRows.Children.Count>0) FillThemes();
    }
#pragma warning restore WPF0001

    void ThemeClick(object sender,RoutedEventArgs e)
    {
        FillThemes();
        ThemePopup.IsOpen=!ThemePopup.IsOpen;
    }

    void FillThemes()
    {
        ThemeRows.Children.Clear();
        foreach(bool light in new[]{false,true})
        {
            ThemeRows.Children.Add(PickHeading(light ? "Light" : "Dark",light ? Icons.Sun : Icons.Moon,light ? "Warning" : "Violet"));
            var tiles=new WrapPanel { Margin=new Thickness(0,0,0,light ? 0 : 10) };
            foreach(var palette in Palette.All.Where(p=>p.Light==light)) tiles.Children.Add(ThemeTile(palette));
            ThemeRows.Children.Add(tiles);
        }
    }

    Button ThemeTile(Palette palette)
    {
        static Brush Paint(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
        static Border Bar(string color,double width,double height=5)=>new() { Background=Paint(color),Width=width,Height=height,CornerRadius=new(2.5),HorizontalAlignment=HorizontalAlignment.Left,Margin=new(0,0,0,5) };
        // A tiny window in the colors of the palette.
        var card=new Border { Background=Paint(palette.Panel),BorderBrush=Paint(palette.Edge),BorderThickness=new(1),CornerRadius=new(5),Margin=new(6,8,8,8),Padding=new(8,8,8,3),
            Child=new StackPanel { Children={ Bar(palette.Ink,38),Bar(palette.Muted,58,4),Bar(palette.Accent,28,9) } } };
        var side=new Border { Background=Paint(palette.Rail),BorderBrush=Paint(palette.Edge),BorderThickness=new(0,0,1,0),Width=24,CornerRadius=new(8,0,0,8),
            Child=new StackPanel { Margin=new(6,9,0,0),Children={ Bar(palette.Accent,11),Bar(palette.Muted,11,3),Bar(palette.Muted,11,3) } } };
        var picture=new DockPanel();
        DockPanel.SetDock(side,Dock.Left);
        picture.Children.Add(side);
        picture.Children.Add(card);
        bool used=palette.Name==ThemeName;
        var name=new TextBlock { Text=palette.Name,FontSize=13,HorizontalAlignment=HorizontalAlignment.Center,Margin=new(0,6,0,0),FontWeight=used ? FontWeights.SemiBold : FontWeights.Normal };
        name.SetResourceReference(TextBlock.ForegroundProperty,used ? "Accent" : "Ink");
        var tile=new Button { Style=(Style)FindResource("TileButton"),Padding=new(7),Margin=new(0,0,8,8),Width=136,Tag=palette.Name,
            Content=new StackPanel { Children={ new Border { Background=Paint(palette.Canvas),BorderBrush=Paint(palette.Edge),BorderThickness=new(1),CornerRadius=new(9),Height=68,Child=picture },name } } };
        if(used) tile.SetResourceReference(BorderBrushProperty,"Accent");
        AutomationProperties.SetName(tile,$"{palette.Name}, {(palette.Light ? "light" : "dark")}");
        AutomationProperties.SetItemStatus(tile,used ? "In use" : "");
        tile.Click += (_,_) => { UseTheme(palette.Name); SavedTheme.Save(palette.Name); };
        return tile;
    }
}
