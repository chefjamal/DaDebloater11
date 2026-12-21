using System.Collections.Immutable;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    const string OptionalUpdates="ms-settings:windowsupdate-optionalupdates";
    DriverInventory? driverInventory;
    ImmutableArray<OfferedDriver>? driverOffers;
    bool readingDrivers;

    async void RescanDrivers(object sender,RoutedEventArgs e)
    {
        if (readingDrivers) return;
        driverInventory=null;
        await LoadDrivers();
    }

    async Task LoadDrivers()
    {
        if (readingDrivers) return;
        readingDrivers=true;
        CheckDriverUpdates.IsEnabled=false;
        try
        {
            if (driverInventory==null)
            {
                DriverStatus.Text="Reading hardware and drivers…";
                DriverRows.ItemsSource=null;
                driverInventory=await Task.Run(WindowsScanner.DriverDevices).WaitAsync(TimeSpan.FromSeconds(45));
            }
            ShowDriverRows();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverStatus.Text="Hardware scan unavailable. Rescan to retry."; }
        finally { readingDrivers=false; CheckDriverUpdates.IsEnabled=true; }
    }

    void ShowDriverRows()
    {
        if (driverInventory==null) return;
        var rows=DriverReview.Build(driverInventory.Devices,driverOffers,driverInventory.Board,DateOnly.FromDateTime(DateTime.Today));
        DriverRows.ItemsSource=rows;
        int attention=rows.Count(r=>r.State is DriverState.Missing or DriverState.Generic or DriverState.UpdateOffered);
        string check=driverOffers==null ? "Windows Update not checked yet" :
            $"Windows Update offers {driverOffers.Value.Length} driver update{(driverOffers.Value.Length==1 ? "" : "s")}";
        DriverStatus.Text=$"{rows.Length} components · {attention} need attention · {check}"+(driverInventory.Partial ? " · partial scan" : "");
    }

    async void CheckDriverOffers(object sender,RoutedEventArgs e)
    {
        if (Nav.SelectedItem!=DriverPage || readingDrivers || !ReviewChanges("Check Windows Update for drivers",
            "Ask Windows Update which driver updates apply to this PC? Windows sends your hardware IDs to Microsoft, or to your organization's update server.",
            ["Nothing is downloaded or installed. Review installs in Windows Update afterwards."],"Check now")) return;
        readingDrivers=true;
        CheckDriverUpdates.IsEnabled=false;
        DriverStatus.Text="Checking Windows Update… this can take a minute.";
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
            driverOffers=await Task.Run(()=>WindowsScanner.DriverOffers(timeout.Token),timeout.Token).WaitAsync(timeout.Token);
            driverInventory??=await Task.Run(WindowsScanner.DriverDevices);
            ShowDriverRows();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverStatus.Text="Windows Update could not be checked. Try again later or open Windows Update."; }
        finally { readingDrivers=false; CheckDriverUpdates.IsEnabled=true; }
    }

    void OpenOptionalUpdates(object sender,RoutedEventArgs e)
    {
        if (Nav.SelectedItem!=DriverPage) return;
        try { Process.Start(new ProcessStartInfo(OptionalUpdates){UseShellExecute=true})?.Dispose(); }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverStatus.Text="Open Settings → Windows Update → Advanced options → Optional updates."; }
    }

    void OpenDriverSource(object sender,RoutedEventArgs e)
    {
        // Only URLs from the compiled source table are opened.
        if (Nav.SelectedItem!=DriverPage || sender is not Button { DataContext: DriverRow { Source: { } source } } ||
            !DriverReview.AllSources.Contains(source) || !source.Url.StartsWith("https://",StringComparison.Ordinal)) return;
        try { Process.Start(new ProcessStartInfo(source.Url){UseShellExecute=true})?.Dispose(); }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverStatus.Text="Could not open the browser."; }
    }
}
