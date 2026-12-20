using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class ActionsPanel : UserControl
{
    sealed record Row(Option Option, Change? Plan)
    {
        public string Title => Option.Title;
        public string Detail => Option.Detail;
        public string AutomationId => $"{Option.Id}{(Plan?.Undo == true ? "Undo" : "Change")}";
        public bool Enabled => Plan != null;
        public string State => Plan == null ? "Unavailable or conflicting backup" : $"Current · {Plan.From}";
        public string Verb => Plan == null ? "Unavailable" : Plan.AlreadyRestored ? "Clear backup" :
            Plan.Undo ? "Undo…" : Plan.To == Choice.Off ? "Turn off…" : "Turn on…";
    }

    Change? change;
    Software? installer;
    bool busy;
    bool installing;
    Dashboard Model => (Dashboard)DataContext;
    bool Allowed => DataContext is Dashboard m && m.Ready && m.Tools.Personal && m.Tools.Ready && m.Lab.Ready;
    public ActionsPanel()
    {
        InitializeComponent();
        Category.ItemsSource = new[] { "All categories" }.Concat(SoftwareCatalog.Categories);
        Category.SelectedIndex = 0;
    }

    public void ShowPage(bool install)
    {
        installing = install;
        ContentScroll.Visibility = install ? Visibility.Collapsed : Visibility.Visible;
        Installers.Visibility = install ? Visibility.Visible : Visibility.Collapsed;
        PreferencesPage.Visibility = install ? Visibility.Collapsed : Visibility.Visible;
        ContentScroll.ScrollToTop();
        if (!busy) Reset();
    }

    static Row Read(Option option)
    {
        try { return new(option, PersonalSettings.Inspect(option.Id)); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return new(option,null); }
    }

    void Reset(string? status = null)
    {
        installer = null;
        change = null;
        Confirmation.Visibility = Visibility.Collapsed;
        Body.IsEnabled = true;
        Message.Text = status ?? (Allowed ? "Review a choice before confirming. Nothing runs automatically." :
            "Wait for a supported, unmanaged scan. Use a regular Windows session.");
        if (!installing && !PersonalSettings.IsPortable) Message.Text = "Open the portable ZIP build to change preferences or use Undo.";
        if (installing) FilterApps();
        else Options.ItemsSource = Preferences.Options.Select(Read).ToArray();
    }

    void FilterApps()
    {
        var matches = SoftwareCatalog.Find(Search.Text, Category.SelectedIndex > 0 ? Category.SelectedItem as string : null);
        Catalog.ItemsSource = matches;
        if (matches.Length > 0) Catalog.ScrollIntoView(matches[0]);
        ResultCount.Text = matches.Length == 0 ? "No matches. Clear filters to see all apps." :
            $"{matches.Length} of {SoftwareCatalog.Items.Length} apps · Search by name, category or package ID";
    }
    void CategoryChanged(object sender, SelectionChangedEventArgs e) { if (Catalog != null) FilterApps(); }
    void ClearFilter(object sender,RoutedEventArgs e) { Category.SelectedIndex = 0; Search.Clear(); Search.Focus(); }
    void Filter(object sender, TextChangedEventArgs e) { if (Catalog != null) FilterApps(); }
    void RefreshClick(object sender, RoutedEventArgs e) => Reset();
    void Cancel(object sender, RoutedEventArgs e) => Reset("Canceled. Nothing changed.");
    void Preview(object sender, RoutedEventArgs e)
    {
        if (busy || !Allowed || sender is not Button button) { if (!busy) Reset(); return; }
        if (!installing && button.DataContext is Row { Plan: { } plan } row && Options.Items.Contains(row))
        {
            change = plan;
            Message.Text = plan.AlreadyRestored ? $"{row.Title} is back at {plan.From}. Discard its saved undo record?" :
                $"{row.Title} · {plan.From} → {plan.To} for your Windows account. " +
                (plan.Undo ? "This restores the saved preference." : "The prior preference will be saved locally for Undo.");
            ConfirmAction.Content = plan.AlreadyRestored ? "Clear backup" : plan.Undo ? "Confirm undo" : "Apply change";
        }
        else if (installing && button.DataContext is Software app && Catalog.Items.Contains(app))
        {
            installer = app;
            Message.Text = $"Install {app.Name} ({app.Id}) for your account? WinGet contacts Microsoft and the publisher. " +
                $"Expected download host · {app.DownloadHost}. Hosts and redirects may change. Decline any administrator prompt. " +
                "The installer may start the app or add startup entries. Uninstall separately in Settings.";
            ConfirmAction.Content = "Download and install";
        }
        else return;
        Body.IsEnabled = false;
        Confirmation.Visibility = Visibility.Visible;
    }
    async void Confirm(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        if (!Allowed || (installer == null && change == null)) { Reset(); return; }
        busy = true;
        Confirmation.Visibility = Visibility.Collapsed;
        var plan = change;
        var package = installer;
        string status;
        try
        {
            if (plan != null)
            {
                Message.Text = "Checking the current preference…";
                await Task.Run(() => PersonalSettings.Apply(plan));
                status = $"{plan.Id} · verified {plan.To}. " + (plan.Undo ? "Undo record cleared." : "Undo is available.");
            }
            else
            {
                Message.Text = $"Waiting for WinGet · {package!.Name}. Check any installer window.";
                status = await Task.Run(() => SoftwareInstaller.Install(package));
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            status = plan != null ? "Change could not be verified. Refresh and check Undo. Review device management and administrator status."
                : "WinGet unavailable or installation unverified. Check Microsoft App Installer and your installed apps.";
        }
        busy = false;
        Reset(status);
        Model.Record(status);
    }
    void Captures(object sender,RoutedEventArgs e) => Review("ms-settings:gaming-gamedvr");
    void Features(object sender,RoutedEventArgs e) => Review("ms-settings:optionalfeatures");
    void Review(string uri)
    {
        if (!Allowed || !Model.Expert || busy) return;
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute=true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Reset("Could not open Windows Settings."); }
    }
}
