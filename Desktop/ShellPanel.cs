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
                bool undo=PersonalSettings.RuleUndo(rule);
                var button=new Button { Content=(undo ? "Undo · " : "")+info.Title,ToolTip=info.Effect,
                    Margin=new Thickness(0,0,6,6) };
                button.Click += async (_,_) =>
                {
                    if (!ShellReady() || !ReviewChanges(info.Title,"Current account only. Windows may require sign-out.",
                        [undo ? "Restore the previous policy." : info.Effect],undo ? "Restore" : "Apply")) return;
                    await ShellWork(()=> { PersonalSettings.ToggleStartRule(rule,undo); return "Policy verified. Check after signing in again."; });
                };
                RuleButtons.Children.Add(button);
            }
            foreach (var review in PersonalSettings.StartupList())
            {
                var row=new DockPanel { Margin=new Thickness(0,6,0,6) };
                var button=new Button { Content=review.Undo ? "Undo" : "Disable",IsEnabled=review.Available };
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

    async void ReviewPins(object sender,RoutedEventArgs e)
    {
        if (!ShellReady()) return;
        string? original=null;
        await ShellWork(() =>
        {
            if (PersonalSettings.PendingLayout!=null) return "A saved layout exists. Verify or undo it before another change.";
            original=PersonalSettings.ExportPins();
            return "Layout read. No changes applied.";
        });
        if (original==null || !ShellReady()) return;
        var pins=StartPins.Parse(original);
        if (pins.IsEmpty) { ShellStatus.Text="Windows reported no exported pins."; return; }
        var rows=new StackPanel();
        var boxes=pins.Select(pin=>new CheckBox { Content=new TextBlock { Text=pin.KnownApp ?? pin.Value, TextWrapping=TextWrapping.Wrap },
            ToolTip=pin.Value, Tag=pin, IsChecked=true,Margin=new Thickness(0,5,0,5) }).ToArray();
        foreach (var box in boxes) rows.Children.Add(box);
        if (!ReviewChanges("Keep Start pins","Checked pins stay. Untick pins to remove. Windows exports a flat list. Folders and items omitted from the export may be lost.",
            [],"Review removal",rows)) return;
        var remove=boxes.Where(b=>b.IsChecked==false).Select(b=>(StartPin)b.Tag).ToArray();
        if (remove.Length==0 || !ReviewChanges("Remove selected pins","Windows will replace the pinned layout once at sign-in. Apps stay installed. Only the exported layout can be restored.",
            remove.Select(p=>p.Value),"Schedule removal")) return;
        await ShellWork(()=> { PersonalSettings.RemovePins(original,remove); return "Scheduled. Sign out and back in, then choose Verify layout."; });
    }

    async void ReleasePins(object sender,RoutedEventArgs e)
    {
        if (!ShellReady() || !ReviewChanges("Keep current layout and forget backup",
            "Use only if you want to keep your current pins. This removes the saved layout and cancels any pending policy. You will lose the option to restore the previous pins.",
            [],"Forget backup")) return;
        await ShellWork(() =>
        {
            if (PersonalSettings.PendingLayout is not { } expected) return "No saved pin layout.";
            PersonalSettings.ReleaseLayout(expected);
            return "Saved pin layout and pending policy removed.";
        });
    }

    async void VerifyPins(object sender,RoutedEventArgs e) => await FinishPins(false);
    async void UndoPins(object sender,RoutedEventArgs e) => await FinishPins(true);
    async Task FinishPins(bool undo)
    {
        if (!ShellReady() || !ReviewChanges(undo ? "Restore pins" : "Verify pins",
            undo ? "Cancel a pending change or schedule the original exported layout for your next sign-in." :
            "Check the exported layout and retire this app’s one-time policy if it matches.",[],undo ? "Undo" : "Verify")) return;
        await ShellWork(() =>
        {
            var pending=PersonalSettings.PendingLayout;
            if (pending==null) return "No saved pin layout.";
            PersonalSettings.FinishLayout(pending,undo);
            return PersonalSettings.PendingLayout?.Restoring==true ? "Restore scheduled. Sign out and back in, then verify." :
                "Layout verified. One-time policy cleared.";
        });
    }
}
