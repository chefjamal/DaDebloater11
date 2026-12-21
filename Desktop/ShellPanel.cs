using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    void ShellShortcut(object sender,RoutedEventArgs e)
    {
        Nav.SelectedItem=DebloatPage;
        InventoryPanel.SelectedItem=ShellTab;
    }

    bool ShellReady()
    {
        if (CanUseApps && Nav.SelectedItem==DebloatPage && ShellTab.IsSelected) return true;
        ShellStatus.Text="Use the portable build after scanning a supported, unmanaged Windows account.";
        return false;
    }

    void RefreshStartup(object sender,RoutedEventArgs e) => LoadStartup();
    void LoadStartup()
    {
        StartupRows.Children.Clear();
        RuleButtons.Children.Clear();
        if (!ShellReady()) return;
        try
        {
            foreach (var rule in Enum.GetValues<StartRule>())
            {
                if (rule==StartRule.SearchHistory) continue;
                var info=StartRules.Describe(rule);
                StartAction? action=null;
                try { action=PersonalSettings.ReviewStart(rule); }
                catch(Exception ex) when (ex is not OutOfMemoryException) { }
                bool clear=action==StartAction.ClearBackup;
                bool undo=action==StartAction.Restore;
                var button=new Button { Content=(clear ? "Clear backup · " : undo ? "Undo · " : "")+info.Title,ToolTip=info.Effect,IsEnabled=action.HasValue,
                    Margin=new Thickness(0,0,6,6) };
                button.Click += async (_,_) =>
                {
                    if (action==null || !ShellReady() || !ReviewChanges(info.Title,"Current account only. This is the same switch as in Windows Settings.",
                        [clear ? "The original value is already in place. Only the saved backup will be cleared." : undo ? "Restore your previous Windows Settings value." : info.Effect],clear ? "Clear backup" : undo ? "Restore" : "Apply")) return;
                    await ShellWork(()=> { PersonalSettings.ToggleStartRule(rule,action.Value); return clear ? "Backup cleared. Start was unchanged." : "Windows Settings value verified. Open Start to see it."; });
                };
                RuleButtons.Children.Add(button);
            }
            foreach (var review in PersonalSettings.StartupList())
            {
                var row=new DockPanel { Margin=new Thickness(0,6,0,6) };
                var button=new Button { Content=review.Undo ? "Undo" : "Disable",IsEnabled=review.Available,MinWidth=84 };
                button.Click += async (_,_) =>
                {
                    if (!ShellReady() || !ReviewChanges(review.Undo ? "Restore startup" : "Disable startup",
                        "Only this account changes. Running programs stay open. This may stop sync, password autofill or a media server at sign-in. Verify the publisher in Task Manager first.",[review.Item.Name,review.Item.Key],
                        review.Undo ? "Restore" : "Disable")) return;
                    await ShellWork(()=> { PersonalSettings.ToggleStartup(review); return "Startup flag verified. Applies at next sign-in."; });
                };
                DockPanel.SetDock(button,Dock.Right);
                row.Children.Add(button);
                row.Children.Add(new StateDot { State=review.State });
                row.Children.Add(AppMark.WithIcon(review.Item.Name,new TextBlock { Text=review.Item.Name+"  ·  "+review.State,
                    VerticalAlignment=VerticalAlignment.Center },""));
                StartupRows.Children.Add(row);
            }
            if (StartupRows.Children.Count==0)
                StartupRows.Children.Add(new TextBlock { Text="No supported current-user Run entries found." });
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { ShellStatus.Text="Could not verify startup settings. Refresh after scanning."; }
    }

    async Task ShellWork(Func<string> action)
    {
        if (!ShellReady()) return;
        SetWorking(true);
        ShellStatus.Text="Checking Windows…";
        try { ShellStatus.Text=await Task.Run(action); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShellStatus.Text=ex is InvalidOperationException && !string.IsNullOrEmpty(ex.Message) ? ex.Message :
                "Unable to verify this action. Existing settings or a saved recovery entry may need review.";
        }
        finally { SetWorking(false); LoadStartup(); }
    }

    // Pins can only change through an admin policy. Send people to the Windows page instead.
    void OpenStartSettings(object sender,RoutedEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:personalization-start") { UseShellExecute=true })?.Dispose(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { ShellStatus.Text="Windows Settings could not be opened."; }
    }
}
