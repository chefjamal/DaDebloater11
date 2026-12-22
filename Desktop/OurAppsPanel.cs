using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    void ShowOurApps(object sender,RoutedEventArgs e) => Nav.SelectedItem=OurAppsPage;

    void BuildOurApps()
    {
        foreach(var app in OurApps.Items)
        {
            TextBlock Line(string text,bool muted,double top)
            {
                var line=new TextBlock { Text=text, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,top,0,0) };
                return muted ? Theme.Muted(line) : line;
            }
            var open=new Button { Content=app.Button, Margin=new Thickness(0,0,8,6), Style=(Style)Resources["Primary"], Padding=new Thickness(16,8,16,8),
                ToolTip="Opens in your browser" };
            AutomationProperties.SetAutomationId(open,"Get"+app.Id);
            AutomationProperties.SetName(open,$"{app.Name}: {app.Button}");
            open.Click += (_,_) => OpenOurApp(app.Url);
            var page=new Button { Content="Project page ↗", Margin=new Thickness(0,0,0,6), VerticalAlignment=VerticalAlignment.Center, ToolTip=app.Page };
            AutomationProperties.SetAutomationId(page,"Page"+app.Id);
            AutomationProperties.SetName(page,$"{app.Name}: project page");
            page.Click += (_,_) => OpenOurApp(app.Page);

            var details=new StackPanel { Margin=new Thickness(8,2,8,6) };
            details.Children.Add(Line(app.Summary,false,0));
            details.Children.Add(Line(app.BeforeYouStart,true,8));
            details.Children.Add(new WrapPanel { Margin=new Thickness(0,12,0,0), Children={ open,page } });
            if(app.Version.Length>0)
            {
                details.Children.Add(Line($"Version {app.Version}  ·  {app.Size}  ·  Published by {app.Publisher} on GitHub",true,4));
                var digest=Line("SHA-256  "+app.Digest,true,2);
                digest.FontSize=12;
                details.Children.Add(digest);
            }
            else details.Children.Add(Line($"Published by {app.Publisher} on GitHub",true,4));

            var heading=new StackPanel { Margin=new Thickness(2,4,0,4) };
            heading.Children.Add(new TextBlock { Text=app.Name, FontWeight=FontWeights.SemiBold, FontSize=15 });
            heading.Children.Add(Line(app.Tagline,true,1));
            var row=new Expander { Header=heading, Content=details, Background=Brushes.Transparent, BorderBrush=Brushes.Transparent };
            AutomationProperties.SetAutomationId(row,app.Id);
            AutomationProperties.SetName(row,$"{app.Name}, {app.Tagline}");
            OurAppRows.Children.Add(new Border { Style=(Style)Resources["Card"], Padding=new Thickness(6,2,6,2), Child=row });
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
