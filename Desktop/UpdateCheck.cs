using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;

namespace DaDebloater11;

public partial class MainWindow
{
    async void CheckRelease(object sender,RoutedEventArgs args)
    {
        if(!ReviewChanges("Look for a new version",
            "Ask api.github.com once which version is the newest? GitHub sees your IP address and the name of this app. Windows may also contact certificate status services.",
            ["No scan data is sent. No update is installed automatically."],"Check now")) return;
        UpdateButton.IsEnabled=false;
        UpdateNote.Visibility=Visibility.Visible;
        UpdateGet.Visibility=Visibility.Collapsed;
        UpdateStatus.Text="Checking GitHub…";
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(12));
            using var client=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false,UseCookies=false,CheckCertificateRevocationList=true });
            client.DefaultRequestHeaders.UserAgent.ParseAdd("DaDebloater11");
            using var response=await client.GetAsync(ReleaseCheck.Endpoint,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var stream=await response.Content.ReadAsStreamAsync(timeout.Token);
            var buffer=new byte[ReleaseCheck.Limit+1];
            int count=await stream.ReadAtLeastAsync(buffer,buffer.Length,false,timeout.Token);
            var latest=ReleaseCheck.Parse(buffer[..count]);
            var local=typeof(MainWindow).Assembly.GetName().Version!;
            var installed=new Version(local.Major,local.Minor,local.Build);
            UpdateGet.Visibility=latest>installed ? Visibility.Visible : Visibility.Collapsed;
            UpdateStatus.Text=latest>installed ? $"Version {latest} is out." : "You have the newest version.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { UpdateStatus.Text="Could not check. Try again later."; }
        finally { UpdateButton.IsEnabled=true; }
    }

    void ViewRelease(object sender,RoutedEventArgs args)
    {
        try { Process.Start(new ProcessStartInfo(ReleaseCheck.Releases){UseShellExecute=true}); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { UpdateStatus.Text="Could not open the browser."; }
    }
}
