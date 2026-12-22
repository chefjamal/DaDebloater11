using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

// Glyphs from Segoe Fluent Icons, which every Windows 11 includes.
public static class Icons
{
    public const string
        Home="\uE80F", Settings="\uE713", Sliders="\uE9E9", Apps="\uE71D", Power="\uE7E8", Running="\uE9D9", Colors="\uE790", Personalize="\uE771",
        Lock="\uE72E", Shield="\uEA18", Admin="\uE7EF", Pc="\uE977", Laptop="\uE7F8", Chip="\uE950", Tools="\uE90F", Download="\uE896", Package="\uE7B8", Store="\uE719",
        Undo="\uE7A7", Redo="\uE7A6", Refresh="\uE72C", Sync="\uE895", Restart="\uE777", History="\uE81C", Clock="\uE823",
        Search="\uE721", Filter="\uE71C", More="\uE712", Clear="\uE711", Add="\uE710", Delete="\uE74D", Broom="\uEA99", Edit="\uE70F", List="\uEA37", CheckList="\uE9D5",
        Check="\uE73E", Done="\uE930", Info="\uE946", Help="\uE897", Tip="\uEA80", Warning="\uE7BA", Print="\uE749", Error="\uE783", Blocked="\uE733", Flag="\uE7C1", Star="\uE734", Medal="\uE8E1",
        Open="\uE8A7", Link="\uE71B", Folder="\uE8B7", Document="\uE8A5", Save="\uE74E", Import="\uE8B5", Export="\uEDE1", Copy="\uE8C8",
        Play="\uE768", Stop="\uE71A", Pause="\uE769", Speed="\uEC4A", Bolt="\uE945", Chart="\uE9D2", Compare="\uE8AB", Layers="\uE81E", Puzzle="\uEA86",
        Game="\uE7FC", Mouse="\uE962", Keyboard="\uE765", Display="\uE7F4", Sound="\uE767", Microphone="\uE720", Camera="\uE722", Location="\uE81D", Bell="\uEA8F",
        Network="\uE774", Wifi="\uE701", Cable="\uE839", Cloud="\uE753", Bluetooth="\uE702", Storage="\uEDA2", Memory="\uE964", Battery="\uE83F", Printer="\uE749", Usb="\uE88E",
        View="\uE890", Hide="\uED1A", Picture="\uE8B9", Video="\uE714", Music="\uE8D6", Font="\uE8D2", Window="\uE737", TaskView="\uE7C4", Taskbar="\uE90E", Start="\uE8FC", Pin="\uE718",
        People="\uE716", Person="\uE77B", Mail="\uE715", Chat="\uE8BD", Phone="\uE8EA", Health="\uE95E", Robot="\uE99A", Code="\uE943", Terminal="\uE756", Calendar="\uE787", Language="\uE774",
        Accessibility="\uE776", Sun="\uE706", Moon="\uE708", Right="\uE76C", Down="\uE70D", Up="\uE70E";
}

public static class Look
{
    public static readonly FontFamily Font=new("Segoe Fluent Icons");

    // An icon before the text of a button, tab or section header. The content stays plain text for tests and screen readers.
    public static readonly DependencyProperty IconProperty=DependencyProperty.RegisterAttached("Icon",typeof(string),typeof(Look),new(null,(target,_)=>
    {
        if(target is HeaderedContentControl header) header.SetResourceReference(HeaderedContentControl.HeaderTemplateProperty,"IconHeader");
        else if(target is ContentControl content) content.SetResourceReference(ContentControl.ContentTemplateProperty,"IconContent");
    }));
    public static string? GetIcon(DependencyObject target)=>(string?)target.GetValue(IconProperty);
    public static void SetIcon(DependencyObject target,string? glyph)=>target.SetValue(IconProperty,glyph);
    // Tone of a page, shown on the icon in the header.
    public static readonly DependencyProperty TintProperty=DependencyProperty.RegisterAttached("Tint",typeof(string),typeof(Look),new("Accent"));
    public static string GetTint(DependencyObject target)=>(string)target.GetValue(TintProperty);
    public static void SetTint(DependencyObject target,string tone)=>target.SetValue(TintProperty,tone);
    // A yellow mark behind the name of a page. The text says why.
    public static readonly DependencyProperty AlertProperty=DependencyProperty.RegisterAttached("Alert",typeof(string),typeof(Look),new(null));
    public static string? GetAlert(DependencyObject target)=>(string?)target.GetValue(AlertProperty);
    public static void SetAlert(DependencyObject target,string? reason)=>target.SetValue(AlertProperty,reason);
    public static T With<T>(this T target,string glyph) where T:DependencyObject { SetIcon(target,glyph); return target; }

    public static TextBlock Glyph(string glyph,double size=18,string brush="Ink")
    {
        var icon=new IconText { Text=glyph,FontSize=size };
        icon.SetResourceReference(TextBlock.ForegroundProperty,brush);
        return icon;
    }
    public static MenuItem Item(string text,string glyph)=>new() { Header=text,Icon=Glyph(glyph,16) };

    internal static (string Ink,string Soft) Tone(string tone)=>tone switch { "Accent"=>("Accent","AccentSoft"),"Neutral"=>("Muted","Raised"),_=>(tone+"Ink",tone+"Soft") };
    internal static DependencyProperty Property<T>(string name,Type owner,string fallback="") where T:FrameworkElement,IToned =>
        DependencyProperty.Register(name,typeof(string),owner,new(fallback,(target,_)=>((T)target).Show()));
}

interface IToned { void Show(); }

// Decoration only, so screen readers skip it.
public sealed class IconText : TextBlock
{
    public IconText()
    {
        FontFamily=Look.Font;
        TextWrapping=TextWrapping.NoWrap;
        HorizontalAlignment=HorizontalAlignment.Center;
        VerticalAlignment=VerticalAlignment.Center;
    }
    protected override AutomationPeer? OnCreateAutomationPeer()=>null;
}

public sealed class IconTile : Border,IToned
{
    public static readonly DependencyProperty GlyphProperty=Look.Property<IconTile>(nameof(Glyph),typeof(IconTile));
    public static readonly DependencyProperty ToneProperty=Look.Property<IconTile>(nameof(Tone),typeof(IconTile),"Accent");
    readonly IconText icon=new();

    public string Glyph { get=>(string)GetValue(GlyphProperty); set=>SetValue(GlyphProperty,value); }
    public string Tone { get=>(string)GetValue(ToneProperty); set=>SetValue(ToneProperty,value); }
    public double Size { get=>Width; set { Width=Height=value; CornerRadius=new(value*.29); icon.FontSize=Math.Round(value*.47); } }

    public IconTile()
    {
        Child=icon;
        Size=38;
        VerticalAlignment=VerticalAlignment.Center;
        ((IToned)this).Show();
    }
    void IToned.Show()
    {
        var (ink,soft)=Look.Tone(Tone);
        icon.Text=Glyph;
        icon.SetResourceReference(TextBlock.ForegroundProperty,ink);
        SetResourceReference(BackgroundProperty,soft);
    }
}

public class Pill : Border,IToned
{
    public static readonly DependencyProperty TextProperty=Look.Property<Pill>(nameof(Text),typeof(Pill));
    public static readonly DependencyProperty GlyphProperty=Look.Property<Pill>(nameof(Glyph),typeof(Pill));
    public static readonly DependencyProperty ToneProperty=Look.Property<Pill>(nameof(Tone),typeof(Pill),"Neutral");
    readonly IconText icon=new() { FontSize=12,Margin=new(0,0,6,0) };
    readonly TextBlock label=new() { FontSize=12.5,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.NoWrap };

    public string Text { get=>(string)GetValue(TextProperty); set=>SetValue(TextProperty,value); }
    public string Glyph { get=>(string)GetValue(GlyphProperty); set=>SetValue(GlyphProperty,value); }
    public string Tone { get=>(string)GetValue(ToneProperty); set=>SetValue(ToneProperty,value); }

    public Pill()
    {
        Child=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Children={ icon,label } };
        CornerRadius=new(11);
        Padding=new(10,3,10,3);
        HorizontalAlignment=HorizontalAlignment.Left;
        VerticalAlignment=VerticalAlignment.Center;
        ((IToned)this).Show();
    }
    void IToned.Show()
    {
        var (ink,soft)=Look.Tone(Tone);
        label.Text=Text;
        icon.Text=Glyph;
        icon.Visibility=string.IsNullOrEmpty(Glyph) ? Visibility.Collapsed : Visibility.Visible;
        Visibility=string.IsNullOrEmpty(Text) ? Visibility.Collapsed : Visibility.Visible;
        foreach(var part in new[]{icon,label}) part.SetResourceReference(TextBlock.ForegroundProperty,ink);
        SetResourceReference(BackgroundProperty,soft);
    }
}

// The risk is always written out. Color and icon are extra cues.
public sealed class RiskPill : Pill
{
    public static readonly DependencyProperty RiskProperty=DependencyProperty.Register(nameof(Risk),typeof(string),typeof(RiskPill),new("",(target,change)=>
    {
        var pill=(RiskPill)target;
        var risk=(string?)change.NewValue ?? "";
        (pill.Text,pill.Glyph,pill.Tone)=risk.StartsWith("Low",StringComparison.Ordinal) ? ("Low risk",Icons.Check,"Good") :
            risk.StartsWith("High",StringComparison.Ordinal) ? ("High risk",Icons.Warning,"Error") :
            risk.StartsWith("Med",StringComparison.Ordinal) || risk.StartsWith("Mod",StringComparison.Ordinal) ? ("Medium risk",Icons.Info,"Warning") : (risk,"","Neutral");
    }));
    public string Risk { get=>(string)GetValue(RiskProperty); set=>SetValue(RiskProperty,value); }
}
