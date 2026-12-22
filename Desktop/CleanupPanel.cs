using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DaDebloater11;

// Checks a few places itself and shows what it found. A tick means the check found nothing, not that someone pressed it.
public partial class MainWindow
{
    bool checkingCleanup;

    static (string Glyph,string Tone) CleanupLook(CleanupTarget target) => target switch
    {
        CleanupTarget.Apps => (Icons.Apps,"Accent"), CleanupTarget.Startup => (Icons.Power,"Orange"), CleanupTarget.Offers => (Icons.Bell,"Info"),
        CleanupTarget.Tracking => (Icons.Lock,"Violet"), CleanupTarget.Leftovers => (Icons.Broom,"Rose"), _ => (Icons.Storage,"Cyan")
    };

    static string[] Leftovers(Inventory? inventory) => [..SafeRows(()=>CleanupHints.Review(inventory,PersonalSettings.RecoveryList()),"App review")
        .Concat(SafeRows(PersonalSettings.AppDataHints,"Data folder review")).Concat(SafeRows(PersonalSettings.LogonTasks,"Task review"))];

    static long? CountCleanup(CleanupTarget target,Snapshot pc)
    {
        // How many of these settings are not off yet. One that cannot be read is not counted.
        static long? NotOff(ulong mask)
        {
            int read=0,on=0;
            foreach(var id in Enum.GetValues<Preference>().Where(id=>(mask & PresetSelection.Bit(id))!=0))
                try { var change=PersonalSettings.Inspect(id); read++; if(!change.Undo && change.From!=Choice.Off) on++; }
                catch(Exception ex) when(ex is not OutOfMemoryException) { }
            return read==0 ? null : on;
        }
        try
        {
            return target switch
            {
                CleanupTarget.Apps => ProfileApps.Candidates(pc,GameProfile.Heavy,DateOnly.FromDateTime(DateTime.Today)).Length,
                CleanupTarget.Startup => PersonalSettings.StartupList().Count(r=>r.On)+PersonalSettings.OtherStartup().Entries.Count(e=>e.On),
                CleanupTarget.Offers => NotOff(PresetSelection.Promotions),
                CleanupTarget.Tracking => NotOff(PresetSelection.Tracking),
                CleanupTarget.Leftovers => Leftovers(pc.Apps).Count(r=>r.Contains(" · ",StringComparison.Ordinal) && !r.StartsWith("Logon task",StringComparison.Ordinal)),
                _ => FreeSpace.Bytes(TimeSpan.FromSeconds(5))
            };
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { return null; }
    }

    async void RefreshCleanup(object sender,RoutedEventArgs e) => await LoadCleanup();
    async Task LoadCleanup()
    {
        if(checkingCleanup) return;
        if(!CanUseApps || model.CurrentScan is not { } pc)
        {
            CleanupTitle.Text="Nothing checked yet";
            CleanupHint.Text="This needs a finished scan on a supported PC that is not managed by work or school, in the portable version of this app.";
            GuideSteps.Children.Clear();
            return;
        }
        checkingCleanup=true;
        CleanupRefresh.IsEnabled=false;
        CleanupTitle.Text="Checking this PC…";
        CleanupHint.Text="This only reads. It takes a few seconds.";
        try
        {
            var points=await Task.WhenAll(Cleanup.Targets.Select(t=>Task.Run(()=>new CleanupPoint(t,CountCleanup(t,pc)))));
            int clean=points.Count(p=>p.Done);
            CleanupTitle.Text=clean==points.Length ? "Everything looks clean" : $"{clean} of {points.Length} are clean";
            CleanupHint.Text="Each button takes you to the choice. Nothing changes until you confirm it there.";
            GuideSteps.Children.Clear();
            foreach(var point in points.OrderBy(p=>p.Done)) GuideSteps.Children.Add(CleanupCard(point));
        }
        finally { checkingCleanup=false; CleanupRefresh.IsEnabled=true; }
    }

    Border CleanupCard(CleanupPoint point)
    {
        var (glyph,tone)=CleanupLook(point.Target);
        var row=new Grid { ColumnDefinitions={ new(),new() { Width=new(104) },new() { Width=new(156) } } };
        row.Children.Add(Heading(point.Title,point.Found,glyph,tone));
        var state=point.Amount==null ? new Pill { Text="Unknown",Glyph=Icons.Help } : point.Done ? new Pill { Text="Clean",Glyph=Icons.Check,Tone="Good" } : new Pill { Text="To do",Glyph=Icons.Info,Tone="Warning" };
        state.VerticalAlignment=VerticalAlignment.Center;
        state.HorizontalAlignment=HorizontalAlignment.Left;
        Grid.SetColumn(state,1);
        row.Children.Add(state);
        if(!point.Done)
        {
            var button=new Button { Content=point.Button,VerticalAlignment=VerticalAlignment.Center }.With(point.Target==CleanupTarget.Space ? Icons.Open : Icons.Right);
            AutomationProperties.SetName(button,$"{point.Button}: {point.Title}");
            button.Click += (sender,_)=>OpenCleanup(point.Target,(Button)sender);
            Grid.SetColumn(button,2);
            row.Children.Add(button);
        }
        return new Border { Style=(Style)FindResource("Card"),Padding=new Thickness(18,11,18,11),Child=row };
    }

    void OpenCleanup(CleanupTarget target,Button button)
    {
        if(!CanUseApps || !GuideTab.IsSelected || Nav.SelectedItem!=DebloatPage) return;
        switch(target)
        {
            case CleanupTarget.Apps:
                model.Apps.Query="";
                model.Apps.Group="Optional";
                InventoryPanel.SelectedIndex=0;
                break;
            case CleanupTarget.Startup: InventoryPanel.SelectedItem=ShellTab; break;
            case CleanupTarget.Offers: ReviewCustom(PresetSelection.Promotions); break;
            case CleanupTarget.Tracking: ReviewCustom(PresetSelection.Tracking); break;
            case CleanupTarget.Leftovers: CleanupReview(button,new()); break;
            default: OpenRoute(Cleanup.StoragePage); break;
        }
    }
}
