using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;

namespace DaDebloater11;

public partial class MainWindow
{
    async void CheckRelease(object sender,RoutedEventArgs args)
    {
        if(Nav.SelectedItem!=ToolkitPage || !ReviewChanges("Check DaDebloater11 for updates",
            "Contact api.github.com once for public release information? GitHub receives your IP address and the app name. Windows may contact certificate status services.",
            ["No scan data is sent. No update is installed automatically."],"Check now")) return;
        UpdateButton.IsEnabled=false;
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
            UpdateStatus.Text=latest>installed ? $"Version {latest} available" : $"No newer build · GitHub {latest}";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { UpdateStatus.Text="Could not verify the latest release."; }
        finally { UpdateButton.IsEnabled=true; }
    }

    void ViewRelease(object sender,RoutedEventArgs args)
    {
        if(Nav.SelectedItem!=ToolkitPage) return;
        try { Process.Start(new ProcessStartInfo(ReleaseCheck.Releases){UseShellExecute=true}); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { UpdateStatus.Text="Could not open the browser."; }
    }
}
