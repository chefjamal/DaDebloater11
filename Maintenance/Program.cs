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
            if (args.Length != 0) return 11;
            Trust.Self(false);
            var app = new Application();
            var panel = new StackPanel { Margin = new Thickness(22) };
            panel.Children.Add(new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text =
                "Current user only. Choose a package family, then review the exact version. Administrator approval is required for recovery records. Local data cannot be restored."
            });
            var families = new ComboBox { ItemsSource = Debloat.ReviewedFamilies, Margin = new Thickness(0, 14, 0, 14) };
            panel.Children.Add(families);
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
            var window = new Window { Title = "DaDebloater11 maintenance", Content = panel, Width = 510, Height = 330 };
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
            panel.Children.Add(status);
            return app.Run(window);
        }
        catch (Exception) { return 12; }
    }
}
