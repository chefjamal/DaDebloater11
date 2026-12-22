using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11.Maintenance;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (!Trust.Enrolled) return 10;
        try
        {
            if (args is ["--broker"])
            {
                Channel.Serve().GetAwaiter().GetResult();
                return 0;
            }
            var requested=MachineCatalog.ParseReview(args);
            if (args.Length != 0 && requested==null) return 11;
            Trust.Self(false);
            var app = new Application();
            var panel = new StackPanel { Margin = new Thickness(22) };
            panel.Children.Add(new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text =
                "Current user only. Choose a package family, then review the exact version. Administrator approval is required for recovery records. Local data cannot be restored."
            });
            var families = new ComboBox { ItemsSource = Debloat.MaintenanceFamilies, Margin = new Thickness(0, 14, 0, 14) };
            panel.Children.Add(families);
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
            var window = new Window { Title = "DaDebloater11 maintenance", Content = new ScrollViewer { Content=panel }, Width = 510, Height = 510 };
            window.Closing += (_, e) => e.Cancel = !panel.IsEnabled;
            foreach (var kind in new[] { ActionKind.Remove, ActionKind.Restore })
            {
                var button = new Button { Content = $"Review {kind.ToString().ToLowerInvariant()}…", Padding = new Thickness(8) };
                button.Click += async (_, _) =>
                {
                    if (families.SelectedItem is not string family) return;
                    panel.IsEnabled = false;
                    status.Text = "Checking the package and recovery source…";
                    try
                    {
                        await Task.Run(() => Channel.Execute(kind, family));
                        status.Text = "Package registration verified. Scan again in DaDebloater11.";
                    }
                    catch (Exception)
                    {
                        status.Text = "Operation stopped or unconfirmed. Rescan before retrying. An interrupted request may need reconciliation.";
                    }
                    finally { panel.IsEnabled = true; }
                };
                panel.Children.Add(button);
            }
            panel.Children.Add(new TextBlock { Text = "Windows servicing · entire PC", Margin = new Thickness(0, 20, 0, 8) });
            var options = new ComboBox { ItemsSource = RepairPolicy.Guides, DisplayMemberPath = "Title" };
            panel.Children.Add(options);
            var review = new Button { Content = "Review servicing…", Padding = new Thickness(8) };
            review.Click += async (_, _) =>
            {
                if (options.SelectedItem is not RepairGuide guide ||
                    MessageBox.Show(window, guide.Purpose + "\n\n" + guide.Limits + "\n\nRequest administrator review?", guide.Title,
                        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                panel.IsEnabled = false;
                status.Text = "Checking Windows. Keep this window open and stay connected to power.";
                try
                {
                    status.Text = (await Task.Run(() => Channel.Repair(guide.Kind))) switch
                    {
                        RepairResult.Healthy => "DISM reported a healthy component store. No repairs requested.",
                        RepairResult.Restored => "The component store passed the post-repair scan.",
                        RepairResult.Repairable => "Repairable component damage detected. Review DISM logs before proceeding.",
                        RepairResult.NonRepairable => "DISM reports unrepairable damage. Back up files and consult Windows recovery support.",
                        RepairResult.ReviewCbs => @"Review Windows\Logs\CBS\CBS.log for SFC results.",
                        RepairResult.RestartRequired => "Save your work, restart Windows and verify the image again.",
                        _ => "Declined. No repair requested."
                    };
                }
                catch (Exception) { status.Text = "Blocked or unconfirmed. Review prerequisites, servicing logs and pending records before retrying."; }
                finally { panel.IsEnabled = true; }
            };
            panel.Children.Add(review);
            if(requested!=null) panel.Children.Clear();
            panel.Children.Add(new TextBlock { Text="Windows preferences · all users",Margin=new Thickness(0,16,0,6) });
            var tweaks=new ComboBox { ItemsSource=MachineTweaks.Options,DisplayMemberPath="Title" };
            if(requested is {} selected)
            {
                tweaks.SelectedItem=selected.Option;
                tweaks.IsEnabled=false;
                panel.Children.Add(new TextBlock { Text="This opens a review only. Check the requested change before approving elevation. A restore point is required before writing.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12) });
            }
            panel.Children.Add(tweaks);
            foreach (bool undo in new[] { false,true })
            {
                if(requested is {} selection && selection.Undo!=undo) continue;
                var change=new Button { Content=undo ? "Undo machine change…" : "Review machine change…",Padding=new Thickness(8) };
                change.Click += async (_,_) =>
                {
                    if (tweaks.SelectedItem is not MachineOption option ||
                        MessageBox.Show(window,$"{(undo?"Undo":"Apply")} for all users?\n\n{option.Title}\n\nWindows will ask for administrator permission. Review the exact values before continuing.",
                        "Machine change",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                    panel.IsEnabled=false;
                    try { status.Text=await Task.Run(()=>Channel.ChangeMachine(option.Id,undo)) ?
                        "Machine value verified. Restart may be needed." : "Declined."; }
                    catch (Exception) { status.Text="Blocked or unconfirmed. Verify the current value and any saved Undo before retrying."; }
                    finally { panel.IsEnabled=true; }
                };
                panel.Children.Add(change);
            }
            panel.Children.Add(status);
            return app.Run(window);
        }
        catch (Exception) { return 12; }
    }
}
