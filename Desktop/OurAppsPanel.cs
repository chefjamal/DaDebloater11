using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    void ShowOurApps(object sender,RoutedEventArgs e) => Nav.SelectedItem=OurAppsPage;

    static (string Glyph,string Tone) OurAppLook(string id) => id switch
    {
        "ClearScan"=>(Icons.Shield,"Info"), "UsageWidget"=>(Icons.Speed,"Orange"), "FocusDimmer"=>(Icons.Display,"Violet"), "OpenPeripherals"=>(Icons.Sound,"Rose"), _=>(Icons.Apps,"Rose")
    };

    void BuildOurApps()
    {
        foreach(var app in OurApps.Items)
        {
            var open=new Button { Content=app.Button.Replace("↗","").TrimEnd(), Margin=new Thickness(0,0,8,8), Style=(Style)FindResource("Primary"),
                ToolTip="Opens in your browser" }.With(app.Version.Length>0 ? Icons.Download : Icons.Document);
            AutomationProperties.SetAutomationId(open,"Get"+app.Id);
            AutomationProperties.SetName(open,$"{app.Name}: {app.Button}");
            open.Click += (_,_) => OpenOurApp(app.Url);
            var page=new Button { Content="Project page", Margin=new Thickness(0,0,0,8), MinHeight=40, ToolTip=app.Page }.With(Icons.Open);
            AutomationProperties.SetAutomationId(page,"Page"+app.Id);
            AutomationProperties.SetName(page,$"{app.Name}: project page");
            page.Click += (_,_) => OpenOurApp(app.Page);

            var note=Look.Glyph(Icons.Info,16,"InfoInk");
            note.Margin=new Thickness(0,0,12,0);
            var before=new Border { Style=(Style)FindResource("Banner"), Margin=new Thickness(0,12,0,0), Child=new DockPanel { Children={ note,Words(app.BeforeYouStart) } } };
            before.SetResourceReference(BackgroundProperty,"InfoSoft");
            var details=new StackPanel { Margin=new Thickness(10,4,10,8) };
            details.Children.Add(Words(app.Summary,"Body"));
            details.Children.Add(before);
            details.Children.Add(new WrapPanel { Margin=new Thickness(0,16,0,0), Children={ open,page } });
            details.Children.Add(Words((app.Version.Length>0 ? $"Version {app.Version}  ·  {app.Size}  ·  " : "")+$"Published by {app.Publisher} on GitHub","Small",4));
            if(app.Digest.Length>0)
            {
                var digest=Words("SHA-256  "+app.Digest,"Small",2);
                digest.ToolTip="Compare this with the downloaded file to be sure it is the same one.";
                details.Children.Add(digest);
            }

            var (glyph,tone)=OurAppLook(app.Id);
            var heading=Heading(app.Name,app.Tagline,glyph,tone,44);
            heading.Margin=new Thickness(2,6,0,6);
            var row=new Expander { Header=heading, Content=details, Background=Brushes.Transparent, BorderBrush=Brushes.Transparent };
            AutomationProperties.SetAutomationId(row,app.Id);
            AutomationProperties.SetName(row,$"{app.Name}, {app.Tagline}");
            // One open card at a time keeps one main button on the page.
            row.Expanded += (_,_) =>
            {
                foreach(var other in OurAppRows.Children.OfType<Border>().Select(b=>b.Child).OfType<Expander>()) if(other!=row) other.IsExpanded=false;
            };
            OurAppRows.Children.Add(new Border { Style=(Style)FindResource("Card"), Padding=new Thickness(6,2,6,2), Child=row });
        }
    }

    // The browser downloads the file, so Windows keeps its own download and SmartScreen checks. Nothing is run from here.
    void OpenOurApp(string url)
    {
        if(Nav.SelectedItem!=OurAppsPage || !OurApps.Allows(url)) return;
        try { Process.Start(new ProcessStartInfo(url){UseShellExecute=true})?.Dispose(); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { OurAppsStatus.Text="Could not open the browser. Search GitHub for the app name."; }
    }
}
