using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    PcDetails? pcDetails;
    bool readingPc;
    Guid displayedPower;
    PlanChange? savedPower;

    async void RefreshPc(object sender,RoutedEventArgs e)
    {
        if (readingPc || runningPreset || !model.Ready) return;
        pcDetails=null;
        Drivers.ItemsSource=null;
        DriverIssues.Text="";
        await model.Scan();
        await LoadPage();
    }

    async Task LoadPc()
    {
        if (readingPc) return;
        readingPc=true;
        try
        {
            RefreshPlans();
            Specs.ItemsSource=PcDisplay.Specs(model.Facts);
            if (pcDetails==null)
            {
                DriverCount.Text="Reading hardware and drivers…";
                pcDetails=await Task.Run(WindowsScanner.DeviceInfo).WaitAsync(TimeSpan.FromSeconds(35));
            }
            Specs.ItemsSource=PcDisplay.Specs(model.Facts.Concat(pcDetails.Specs)).Distinct();
            var missing=pcDetails.Specs.FirstOrDefault(x=>x.Label=="Missing drivers")?.Value;
            DriverIssues.Text=missing is null or "Unavailable" ? "" : "Windows reports missing drivers · "+missing;
            ShowDrivers();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverCount.Text="Driver scan unavailable. Refresh to retry."; }
        finally { readingPc=false; }
    }

    void FindDrivers(object sender,TextChangedEventArgs e) => ShowDrivers();
    void ShowDrivers()
    {
        if (pcDetails==null || Drivers==null) return;
        string query=DriverSearch.Text.Trim();
        var named=PcDisplay.Drivers(pcDetails.Drivers).ToArray();
        var rows=named.Where(d=>$"{d.Device} {d.Manufacturer} {d.Provider} {d.Version} {d.Class}"
            .Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();
        DriverCount.Text=$"Named drivers · {rows.Length} of {named.Length}"+(pcDetails.Partial ? " · partial" : "");
        Drivers.ItemsSource=rows;
    }

    void RefreshPlans()
    {
        ActivatePower.IsEnabled=UndoPower.IsEnabled=CreatePower.IsEnabled=false;
        try
        {
            var list=WindowsScanner.Plans();
            displayedPower=WindowsScanner.CurrentPlan();
            savedPower=PersonalSettings.SavedPower;
            var active=list.Single(x=>x.Id==displayedPower);
            Plans.ItemsSource=list;
            Plans.SelectedItem=active;
            bool available=CanUseApps && Nav.SelectedItem==InfoPage;
            ActivatePower.IsEnabled=available && savedPower==null;
            UndoPower.IsEnabled=available && savedPower!=null;
            var copy=PersonalSettings.UltimateCopy;
            CreatePower.IsEnabled=available && !list.Any(p=>p.Id==copy) && WindowsScanner.CanCreateUltimate();
            PowerNote.Text="Active · "+active.Name+(CreatePower.IsEnabled ? "   ·   Ultimate Performance may increase heat and power use." :
                "   ·   Ultimate creation requires a compatible AC desktop without Modern Standby or an existing copy.");
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { PowerNote.Text="Power plan information unavailable."; }
    }

    async void PowerClick(object sender,RoutedEventArgs e)
    {
        if (!CanUseApps || Nav.SelectedItem!=InfoPage || sender is not Button { IsEnabled:true } || Plans.SelectedItem is not PlanInfo plan) return;
        bool create=sender==CreatePower,undo=sender==UndoPower;
        var change=undo ? savedPower : new PlanChange(displayedPower,plan.Id);
        if (!create && (change==null || change.Original==change.Target)) { PowerResult.Text="Choose another plan first."; return; }
        if (!ReviewChanges("Performance plans · all users",create ?
            "Create a separate Ultimate Performance plan. It will stay inactive until you activate it. Undo restores the previous active plan and keeps the new plan." :
            "Switch the active plan for this PC. Power use, noise and temperatures may rise. No gaming gain is guaranteed.",
            create ? [] : [undo ? $"Restore {change!.Original}" : $"{plan.Name} · {plan.Id}"],
            create ? "Create plan" : undo ? "Restore plan" : "Activate plan")) return;
        SetWorking(true);
        try
        {
            await Task.Run(()=> { if (create) PersonalSettings.CreateUltimatePlan(); else PersonalSettings.ChangePlan(change!,undo); });
            PowerResult.Text=create ? "Ultimate Performance created. Select it to activate." : "Active plan verified.";
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { PowerResult.Text="Windows could not verify the request. Check the active plan and any pending Undo."; }
        finally { SetWorking(false); RefreshPlans(); }
    }
}
