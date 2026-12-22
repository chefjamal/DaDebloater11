using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Management.Deployment;

namespace DaDebloater11;

// Presentation only. Never resolve a path or action from untrusted inventory text.
public sealed class AppMark : Border
{
    static readonly Dictionary<string,Geometry> Marks = Load();
    // Local, original line illustrations for catalog items without a bundled publisher mark.
    static readonly Dictionary<string,(Brush Color,Geometry Shape)> Illustrations = ReadIllustrations();
    static Dictionary<string,(Brush,Geometry)> ReadIllustrations()
    {
        using var reader=new StreamReader(typeof(AppMark).Assembly.GetManifestResourceStream("AppIllustrations")!);
        var icons=new Dictionary<string,(Brush,Geometry)>(StringComparer.OrdinalIgnoreCase);
        while(reader.ReadLine() is { } line)
        {
            var fields=line.Split('|');
            var color=(Brush)new BrushConverter().ConvertFromInvariantString(fields[1])!;
            var shape=Geometry.Parse(fields[2]);
            color.Freeze();
            shape.Freeze();
            icons.Add(fields[0],(color,shape));
        }
        return icons;
    }

    public static readonly DependencyProperty PackageProperty = DependencyProperty.Register(nameof(Package),typeof(Entry),typeof(AppMark),
        new PropertyMetadata(null,Changed));
    public Entry? Package { get => (Entry?)GetValue(PackageProperty); set => SetValue(PackageProperty,value); }
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label),typeof(string),typeof(AppMark),
        new PropertyMetadata("",Changed));
    public static readonly DependencyProperty FamilyProperty = DependencyProperty.Register(nameof(Family),typeof(string),typeof(AppMark),
        new PropertyMetadata("",Changed));
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty,value); }
    public string Family { get => (string)GetValue(FamilyProperty); set => SetValue(FamilyProperty,value); }

    static Dictionary<string,Geometry> Load()
    {
        using var reader = new StreamReader(typeof(AppMark).Assembly.GetManifestResourceStream("BrandMarks")!);
        var result = new Dictionary<string,Geometry>(StringComparer.OrdinalIgnoreCase);
        while(reader.ReadLine() is { } line)
        {
            var fields = line.Split('|');
            var geometry = Geometry.Parse(fields[1]);
            geometry.Freeze();
            result.Add(fields[0],geometry);
        }
        return result;
    }

    public AppMark()
    {
        Width = Height = 25;
        CornerRadius = new(6);
        Margin = new(0,0,10,0);
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
        Loaded += (_,_) => LoadLogo();
    }

    public static DockPanel WithIcon(string name, FrameworkElement content, string family)
    {
        var row = new DockPanel();
        row.Children.Add(new AppMark { Label=name, Family=family });
        row.Children.Add(content);
        return row;
    }

    static readonly System.Threading.SemaphoreSlim LogoSlots = new(3);
    int revision;

    async void LoadLogo()
    {
        int request = ++revision;
        if (!IsLoaded || Package is not { Source:Source.Package, StoreMain:true } entry) return;
        try
        {
            await LogoSlots.WaitAsync();
            try
            {
                if (!IsLoaded || request != revision) return;
                var image = await Task.Run(async () =>
                {
                    var app = new PackageManager().FindPackageForUser("",entry.Identity);
                    if (app == null || app.Id.FullName != entry.Identity || app.Id.FamilyName != entry.Family ||
                        app.SignatureKind != Windows.ApplicationModel.PackageSignatureKind.Store) return null;
                    using var stream = await app.GetLogoAsRandomAccessStreamReference(new Windows.Foundation.Size(64,64)).OpenReadAsync();
                    if (stream.Size is 0 or > 524288) return null;
                    using var data = stream.AsStreamForRead();
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 64;
                    bitmap.StreamSource = data;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                });
                if (image != null && request == revision && IsLoaded)
                {
                    Background = Brushes.Transparent;
                    Child = new Image { Source=image };
                }
            }
            finally { LogoSlots.Release(); }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { /* The offline mark stays visible. */ }
    }

    static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var mark = (AppMark)sender;
        var name = mark.Family switch
        {
            "Microsoft.WindowsStore_8wekyb3d8bbwe" => "Microsoft Store",
            "Microsoft.BingNews_8wekyb3d8bbwe" => "Microsoft News",
            "Microsoft.Todos_8wekyb3d8bbwe" => "To Do",
            "Microsoft.MicrosoftSolitaireCollection_8wekyb3d8bbwe" => "Solitaire",
            "Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe" => "Feedback Hub",
            "Clipchamp.Clipchamp_yxz26nhyzhsrt" => "Clipchamp",
            _ => mark.Label ?? ""
        };
        string? symbol = name switch { "To Do" => "\uE73E", "Solitaire" => "♠", "Feedback Hub" => "\uE939",
            "Clipchamp" => "\uE8B2", _ => null };
        if (Illustrations.TryGetValue(name,out var icon))
        {
            mark.Background=icon.Color;
            mark.Child=new Viewbox { Margin=new(2), Child=new System.Windows.Shapes.Path {
                Width=24,Height=24,Data=icon.Shape,Stroke=Brushes.White,StrokeThickness=2,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round
            }};
            mark.LoadLogo();
            return;
        }
        Brush[] colors = [Brushes.MidnightBlue, Brushes.Teal, Brushes.Indigo, Brushes.DarkSlateBlue,
            Brushes.RoyalBlue, Brushes.DarkSlateGray, Brushes.DarkMagenta];
        mark.Background = name switch { "Steam"=>Brushes.MidnightBlue, "VLC media player"=>Brushes.DarkOrange,
            "Spotify"=>Brushes.SeaGreen, "Firefox"=>Brushes.OrangeRed, "Discord"=>Brushes.SlateBlue,
            "To Do"=>Brushes.RoyalBlue,"Clipchamp"=>Brushes.DarkViolet,
            _=>colors[name.Take(32).Sum(c=>(int)c)%colors.Length] };
        // Fine outlines can disappear when a 24-unit brand mark is reduced to a catalog tile.
        bool fine=name is "Wireshark" or
            "Arc" or
            "Bruno" or
            "delta" or
            "Notepad++" or
            "pgAdmin 4" or
            "Podman Desktop" or
            "Zoom Workplace" or
            "Synology Drive Client" or
            "Miniforge3" or
            "MySQL" or
            "MySQL Workbench 8.0 CE" or
            "PostgreSQL 16" or
            "PostgreSQL 17" or
            "PostgreSQL 18" or
            "Jitsi Meet" or
            "Wacom Tablet" or
            ".NET 10 SDK" or
            "OBS Studio" or
            "Microsoft .NET Windows Desktop Runtime 10.0" or
            "Microsoft .NET Windows Desktop Runtime 8.0" or
            "Microsoft ASP.NET Core Runtime 8.0" or
            "Microsoft .NET Runtime 8.0";
        mark.Child = Marks.TryGetValue(name,out var shape)
            ? new Viewbox { Margin=new(fine ? 2 : 4), Child=new System.Windows.Shapes.Path {
                Width=24,Height=24,Stretch=Stretch.Uniform,Data=shape,Fill=Brushes.White,
                Stroke=fine ? Brushes.White : null,StrokeThickness=.45,StrokeLineJoin=PenLineJoin.Round } }
            : new TextBlock { Text=symbol ?? (name.Length==0 ? "?" : System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant()),
                FontFamily=new FontFamily(symbol==null || symbol=="♠" ? "Segoe UI" : "Segoe Fluent Icons"),
                FontWeight=FontWeights.SemiBold, FontSize=14, Foreground=Brushes.White, TextWrapping=TextWrapping.NoWrap,
                HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
        mark.LoadLogo();
    }
}
