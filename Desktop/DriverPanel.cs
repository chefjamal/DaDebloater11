using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace DaDebloater11;

// Picture and plain words for a driver row. The rows stay Core records.
public sealed class DriverLook : IValueConverter
{
    public static readonly DriverLook Of=new();
    static (string Glyph,string Tone,string Name) Part(HardwarePart part) => part switch
    {
        HardwarePart.Graphics=>(Icons.Game,"Violet","Graphics"), HardwarePart.Processor=>(Icons.Chip,"Info","Processor"),
        HardwarePart.Storage=>(Icons.Storage,"Info","Storage"), HardwarePart.Network=>(Icons.Network,"Cyan","Network"),
        HardwarePart.Audio=>(Icons.Sound,"Rose","Sound"), HardwarePart.Bluetooth=>(Icons.Bluetooth,"Cyan","Bluetooth"),
        HardwarePart.Firmware=>(Icons.Settings,"Orange","BIOS"), _=>(Icons.Layers,"Info","Chipset")
    };
    static (string Text,string Glyph,string Tone) State(DriverRow row) => row.State switch
    {
        DriverState.Missing=>("Driver problem",Icons.Error,"Error"), DriverState.Generic=>("Basic driver",Icons.Warning,"Warning"),
        DriverState.UpdateOffered=>("Update offered",Icons.Download,"Accent"),
        // Windows Update cannot answer for these two, so a check must not look missing.
        DriverState.NotChecked or DriverState.Current when row.Part==HardwarePart.Processor=>(row.HasSource ? "See the maker" : "Windows does this",Icons.Info,"Neutral"),
        DriverState.NotChecked or DriverState.Current when row.Part==HardwarePart.Storage && row.Current.Contains("firmware ") && row.HasSource=>("See the maker",Icons.Info,"Neutral"),
        DriverState.Aging when row.Part==HardwarePart.Firmware=>("See the maker",Icons.Info,"Neutral"),
        DriverState.Aging=>("Older driver",Icons.Clock,"Warning"),
        DriverState.Current=>("Latest",Icons.Check,"Good"), _ when row.Advice.StartsWith("Hardware scan incomplete",StringComparison.Ordinal)=>("Unknown",Icons.Help,"Neutral"),
        // Only Windows Update can tell, so the row offers the check itself.
        _=>(Ask,Icons.Sync,"Neutral")
    };
    const string Ask="Check if latest";
    public object? Convert(object value,Type type,object parameter,CultureInfo culture) => value is not DriverRow row ? null : parameter switch
    {
        "Glyph"=>Part(row.Part).Glyph, "Tone"=>Part(row.Part).Tone, "Detail"=>$"{Part(row.Part).Name}  ·  {row.Current.Replace(" · ","  ·  ")}",
        "State"=>State(row).Text, "StateGlyph"=>State(row).Glyph, "StateTone"=>State(row).Tone, "Ask"=>State(row).Text==Ask,
        "Site"=>row.Source is {} s ? $"{s.Tool}. Opens the official page in your browser." : null, _=>null
    };
    public object ConvertBack(object value,Type type,object parameter,CultureInfo culture) => throw new NotSupportedException();
}
public sealed record DriverGroup(string Title,string Tone,bool Open);

public partial class MainWindow
{
    const string OptionalUpdates="ms-settings:windowsupdate-optionalupdates";
    DriverInventory? driverInventory;
    ImmutableArray<OfferedDriver>? driverOffers;
    bool readingDrivers;
    bool searchFailed;
    DateTime driverChecked;

    async void RescanDrivers(object sender,RoutedEventArgs e)
    {
        if (readingDrivers) return;
        var before=driverInventory;
        driverInventory=null;
        await LoadDrivers();
        // The Windows Update answer still counts while the hardware is the same.
        if (before==null || driverInventory==null || !before.Devices.ToHashSet().SetEquals(driverInventory.Devices))
        {
            searchFailed=false;
            driverOffers=null;
            ShowDriverRows();
        }
    }

    async Task LoadDrivers()
    {
        if (readingDrivers) return;
        readingDrivers=true;
        SetDriverBusy(true);
        try
        {
            if (driverInventory==null)
            {
                DriverStatus.Text="Reading hardware and drivers…";
                DriverSummary.Text="Looking at your hardware";
                NoDriverRows.Visibility=Visibility.Collapsed;
                DriverRows.ItemsSource=null;
                var read=await Task.Run(WindowsScanner.DriverDevices).WaitAsync(TimeSpan.FromSeconds(45));
                driverInventory=read;
                if(driverOffers==null && await Task.Run(()=>SavedDriverAnswer.Load(read)) is {} saved)
                    (driverOffers,driverChecked)=(saved.Offers,saved.When.ToLocalTime());
            }
            ShowDriverRows();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverSummary.Text="Your hardware could not be read"; DriverStatus.Text="Press Scan again to retry."; }
        finally { readingDrivers=false; SetDriverBusy(false); }
    }

    void SetDriverBusy(bool busy)
    {
        CheckDriverUpdates.IsEnabled=!busy;
        DriverBusy.Visibility=busy ? Visibility.Visible : Visibility.Collapsed;
    }
    void FitDriverRows(object sender,SizeChangedEventArgs e) => DriverRows.Tag=e.NewSize.Width<700 ? "Narrow" : "Wide";
    void ShowAllDrivers(object sender,RoutedEventArgs e)
    {
        AttentionOnly.IsChecked=false;
        DeviceQuery.Clear();
        if (!readingDrivers) ShowDriverRows();
    }

    void FilterDriverRows(object sender,RoutedEventArgs e)
    {
        if (DriverRows!=null && !readingDrivers) ShowDriverRows();
    }

    static bool NeedsAttention(DriverRow row)=>row.State is DriverState.Missing or DriverState.Generic or DriverState.UpdateOffered;
    // Old drivers are worth a look too. A BIOS always names its maker, so its age says nothing.
    static bool Old(DriverRow row)=>row.State==DriverState.Aging && row.Part!=HardwarePart.Firmware;

    // The yellow mark next to the page name. Reads this PC and the last saved answer, never the internet.
    async void MarkDrivers()
    {
        if(driverInventory==null && !readingDrivers && CanUseApps) await LoadDrivers();
    }
    void ShowDriverMark(DriverRow[] rows)
    {
        int attention=rows.Count(NeedsAttention),old=rows.Count(Old);
        string? reason=attention>0 ? $"{attention} driver{(attention==1 ? " needs" : "s need")} attention." : old>0 ? $"{old} older driver{(old==1 ? "" : "s")}. A newer one may exist." : null;
        Look.SetAlert(DriverPage,reason);
        AutomationProperties.SetHelpText(DriverPage,reason ?? "");
    }

    void ShowDriverRows()
    {
        if (driverInventory==null) return;
        var rows=DriverReview.Build(driverInventory.Devices,driverOffers,driverInventory.Board,DateOnly.FromDateTime(DateTime.Today),driverInventory.Partial);
        ShowDriverMark([..rows]);
        var query=DeviceQuery.Text.Trim();
        bool filtered=query.Length>0 || AttentionOnly.IsChecked==true;
        var visible=rows.Where(r=>(AttentionOnly.IsChecked!=true || NeedsAttention(r) || Old(r)) &&
            (query.Length==0 || $"{r.PartLabel} {DriverLook.Of.Convert(r,typeof(string),"Detail",CultureInfo.InvariantCulture)} {DriverLook.Of.Convert(r,typeof(string),"State",CultureInfo.InvariantCulture)} {r.Name} {r.Current} {r.Source?.Vendor} {r.StateLabel}".Contains(query,StringComparison.OrdinalIgnoreCase))).ToArray();
        // Problems first, then the parts people know. Chipset devices are many and technical, so they start closed.
        int chipset=visible.Count(r=>!NeedsAttention(r) && !Old(r) && r.Part==HardwarePart.Chipset);
        DriverGroup Group(DriverRow row)=>NeedsAttention(row) ? new("Needs attention","Warning",true) : Old(row) ? new("Older drivers, a newer one may exist","Warning",true) :
            row.Part!=HardwarePart.Chipset ? new("Main parts","Neutral",true) : new("Chipset and system devices","Neutral",filtered || chipset<=4);
        var view=new ListCollectionView(visible.OrderBy(r=>NeedsAttention(r) ? -1 : Old(r) ? 0 : r.Part switch { HardwarePart.Chipset=>3,HardwarePart.Firmware=>2,_=>1 }).ToList());
        view.GroupDescriptions!.Add(new PropertyGroupDescription(null,new DriverGrouping(Group)));
        DriverRows.ItemsSource=view;
        NoDriverRows.Visibility=visible.Length==0 ? Visibility.Visible : Visibility.Collapsed;
        NoDriverText.Text=rows.Length==0 ? "Windows did not list any hardware. Press Scan again." :
            query.Length>0 ? "No hardware matches this search." : "Nothing here needs attention right now.";
        int attention=rows.Count(NeedsAttention),old=rows.Count(Old);
        string check=searchFailed ? "The Windows Update check did not finish. Try it again" : driverOffers==null ? "To look for newer drivers, press Check Windows Update" :
            $"Windows Update offers {driverOffers.Value.Length} driver update{(driverOffers.Value.Length==1 ? "" : "s")}, checked {(driverChecked.Date==DateTime.Today ? $"today at {driverChecked:t}" : $"{driverChecked:d}")}";
        DriverStatus.Text=$"{check}  ·  "+(filtered ? $"showing {visible.Length} of {rows.Length} parts" : $"{rows.Length} part{(rows.Length==1 ? "" : "s")} listed")+(driverInventory.Partial ? "  ·  some hardware could not be read" : "");
        bool settled=attention==0 && driverOffers!=null && !driverInventory.Partial;
        DriverSummary.Text=attention>0 ? $"{attention} need{(attention==1 ? "s" : "")} attention" : old>0 ? $"{old} older driver{(old==1 ? "" : "s")} to look at" : settled ? "No driver problems found" : "No problems found so far";
        (DriverMark.Glyph,DriverMark.Tone)=attention>0 ? (Icons.Warning,rows.Any(r=>r.State==DriverState.Missing) ? "Error" : "Warning") : old>0 ? (Icons.Clock,"Warning") : settled ? (Icons.Done,"Good") : (Icons.Chip,"Info");
    }

    async void CheckDriverOffers(object sender,RoutedEventArgs e)
    {
        if (Nav.SelectedItem!=DriverPage || readingDrivers || !ReviewChanges("Check Windows Update for drivers",
            "Ask Windows Update which driver updates apply to this PC? Windows sends your hardware IDs to Microsoft, or to your organization's update server.",
            ["Nothing is downloaded or installed. Review installs in Windows Update afterwards."],"Check now")) return;
        readingDrivers=true;
        SetDriverBusy(true);
        searchFailed=false;
        driverOffers=null;
        ShowDriverRows();
        DriverSummary.Text="Asking Windows Update";
        DriverStatus.Text="This can take a few minutes.";
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(4));
            var offers=await Task.Run(()=>WindowsScanner.DriverOffers(timeout.Token),timeout.Token).WaitAsync(timeout.Token);
            driverInventory??=await Task.Run(WindowsScanner.DriverDevices).WaitAsync(timeout.Token);
            driverOffers=offers;
            driverChecked=DateTime.Now;
            var answer=new DriverAnswer(DriverAnswer.Mark(driverInventory.Devices),DateTime.UtcNow,offers);
            if(!driverInventory.Partial) await Task.Run(()=>SavedDriverAnswer.Save(answer));
            ShowDriverRows();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { searchFailed=true; driverOffers=null; DriverSummary.Text="The check did not finish"; DriverStatus.Text="Try again, or look for drivers in Windows Update yourself."; }
        finally { readingDrivers=false; SetDriverBusy(false); }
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

    sealed class DriverGrouping(Func<DriverRow,DriverGroup> group) : IValueConverter
    {
        public object Convert(object value,Type type,object parameter,CultureInfo culture) => group((DriverRow)value);
        public object ConvertBack(object value,Type type,object parameter,CultureInfo culture) => throw new NotSupportedException();
    }
}
