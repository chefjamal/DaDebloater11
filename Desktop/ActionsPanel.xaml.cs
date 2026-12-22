using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class ActionsPanel : UserControl
{
    sealed record Row(Option Option, Change? Plan)
    {
        public string Title => Option.Title;
        public string Detail => Option.Detail;
        public string Rating => Preferences.Rating(Option.Id);
        public string AutomationId => $"{Option.Id}{(Plan?.Undo == true ? "Undo" : "Change")}";
        public bool Enabled => Plan != null;
        public string? Current => Plan?.From.ToString();
        public string State => Plan == null ? "Unavailable or conflicting backup" : $"Current · {Plan.From}";
        public string Verb => Plan == null ? "Unavailable" : Plan.AlreadyRestored ? "Clear backup" :
            Plan.Undo ? "Undo…" : Plan.To == Choice.Off ? "Turn off…" : "Turn on…";
    }

    Change? change;
    sealed class Entry(Software app, ActionsPanel owner)
    {
        public Software App => app;
        public Visibility QueueVisibility=>owner.Operation.SelectedIndex==3 ? Visibility.Collapsed : Visibility.Visible;
        public string Verb => owner.Operation.SelectedIndex switch { 1 => "Check…", 2 => "Update…", 3 => "Remove…", _ => "↓  Install…" };
        public string Glyph => app.Id switch
        {
            "Valve.Steam" => "\uE7FC", "VideoLAN.VLC" => "\uE768", "OBSProject.OBSStudio" => "\uE714",
            _ => app.Category switch
            {
                "AI tools" => "\uE945", "Browsers" => "\uE774", "Communication" => "\uE8BD",
                "Design & photos" => "\uE91B", "Desktop tools" => "\uE713", "Development" => "\uE943",
                "Files" => "\uE8B7", "Gaming" => "\uE7FC", "Music & video" => "\uE8D6",
                "Passwords" => "\uE72E", "Productivity" => "\uE8A5", _ => "\uE756"
            }
        };
        public string PickId => "Pick"+app.Id;
        public bool Selected
        {
            get => owner.selection.Contains(app);
            set
            {
                if (owner.busy || owner.batch != null || value == Selected) return;
                if (value) owner.selection.Add(app);
                else owner.selection.Remove(app);
                owner.UpdateCount();
            }
        }
    }
    readonly List<Software> selection = [];
    InstallBatch? batch;
    PackageOperation reviewedOperation;
    void OperationChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Catalog == null || busy || batch != null) return;
        if(Operation.SelectedIndex==3 || Operation.Items.Count>3 && e.RemovedItems.Contains(Operation.Items[3]))
        {
            selection.Clear();
            DetectedOnly.IsChecked=false;
            UpdateCount();
        }
        FilterApps();
    }
    CancellationTokenSource? stopping;
    string lastResults = "";
    bool busy;
    bool installing;
    Dashboard Model => (Dashboard)DataContext;
    bool Allowed => DataContext is Dashboard m && m.Ready && m.Tools.Personal && m.Tools.Ready && m.Lab.Ready;
    public ActionsPanel()
    {
        InitializeComponent();
        Category.ItemsSource = new[] { "All categories", SoftwareCatalog.OpenSourceCategory }.Concat(SoftwareCatalog.Categories);
        Category.SelectedIndex = 0;
    }

    internal bool StageQueue(Software[] apps)
    {
        if(busy || apps.Any(a=>!SoftwareCatalog.Items.Contains(a))) return false;
        batch=null;
        selection.Clear();
        Operation.SelectedIndex=0;
        selection.AddRange(apps);
        Category.SelectedIndex=0;
        Search.Clear();
        FilterApps();
        UpdateCount();
        return true;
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

    const string ReadyNotice = "Review a choice before confirming. Nothing runs automatically.";
    const string WaitNotice = "Wait for a supported, unmanaged scan. Use a regular Windows session.";

    // The page can be opened while a scan or another page is still loading. Replace only the wait message.
    internal void UpdateNotice()
    {
        if (!busy && Message.Text == WaitNotice && Allowed) Message.Text = ReadyNotice;
    }

    void Reset(string? status = null)
    {
        batch = null;
        change = null;
        Details.Visibility = Visibility.Collapsed;
        Confirmation.Visibility = Visibility.Collapsed;
        Body.IsEnabled = true;
        Message.Text = status ?? (Allowed ? ReadyNotice : WaitNotice);
        if (!installing && !PersonalSettings.IsPortable) Message.Text = "Open the portable ZIP build to change preferences or use Undo.";
        if (installing) FilterApps();
        else ShowSettings();
    }

    void FilterDetected(object sender,RoutedEventArgs args)=>FilterApps();

    void FilterApps()
    {
        var matches = SoftwareCatalog.Find(Search.Text, Category.SelectedIndex > 0 ? Category.SelectedItem as string : null);
        bool removing=Operation.SelectedIndex==(int)PackageOperation.Remove;
        AppListsButton.Visibility=ReviewBatch.Visibility=ClearBatch.Visibility=SelectedCount.Visibility=
            removing ? Visibility.Collapsed : Visibility.Visible;
        QueueUpdates.Visibility=!removing && detected.Length>0 ? Visibility.Visible : Visibility.Collapsed;
        RetryBatch.Visibility=!removing && retry.Length>0 && retryOperation!=PackageOperation.Remove ? Visibility.Visible : Visibility.Collapsed;
        DetectedOnly.Visibility=removing && detected.Any(a=>a.CanRemove) ? Visibility.Visible : Visibility.Collapsed;
        if(removing) matches=matches.Where(a=>a.CanRemove && (DetectedOnly.IsChecked!=true || detected.Contains(a))).ToArray();
        var entries = matches.Select(app => new Entry(app,this)).ToArray();
        Catalog.ItemsSource = entries;
        if (entries.Length > 0) Catalog.ScrollIntoView(entries[0]);
        ResultCount.Text = matches.Length == 0 ? "No matches. Clear filters to see all apps." :
            Operation.SelectedIndex==3 ? $"{matches.Length} supported · installation checked before removal · no Undo" :
            $"{matches.Length} of {SoftwareCatalog.Items.Length} apps";
    }
    void FilterSettings(object sender, SelectionChangedEventArgs e)
    {
        if (Options != null && !busy) ShowSettings();
    }
    void ShowSettings()
    {
        bool Match(ComboBox box, string rating) => box.SelectedIndex <= 0 ||
            rating.Contains((string)((ComboBoxItem)box.SelectedItem).Content, StringComparison.Ordinal);
        var rows = Preferences.Options.Where(o => !Preferences.Personalization(o.Id)).Where(o => Match(Impact,Preferences.Rating(o.Id)) && Match(Risk,Preferences.Rating(o.Id)))
            .Select(Read).ToArray();
        Options.ItemsSource = rows;
        SettingCount.Text = rows.Length == 0 ? "No matches" : $"{rows.Length} settings";
    }
    void UpdateCount()
    {
        ReviewBatch.IsEnabled = ClearBatch.IsEnabled = selection.Count > 0;
        SelectedCount.Text = selection.Count == 0 ? "Check apps to build a queue" : $"{selection.Count} selected across all categories";
    }
    void ClearSelection(object sender,RoutedEventArgs e)
    {
        if (busy || batch != null) return;
        selection.Clear();
        UpdateCount();
        FilterApps();
    }
    void Display(string text)
    {
        DetailsText.Text = text;
        Details.Visibility = Visibility.Visible;
        Details.ScrollToTop();
    }
    Software[] detected=[];
    void UpdateDetected(object sender,RoutedEventArgs args)
    {
        if(!installing || !Allowed || busy || batch!=null || detected.Length==0) return;
        if(selection.Count>0 && MessageBox.Show(Window.GetWindow(this),"Replace your selection with the last detected apps?",
            "Queue updates",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        if(!StageQueue(detected)) return;
        Operation.SelectedIndex=2;
        Message.Text="Review selected IDs. WinGet checks update availability on confirmation.";
    }

    void ShowResults(object sender,RoutedEventArgs e)
    {
        if (!busy && batch == null) Display(lastResults);
    }
    void Stop(object sender,RoutedEventArgs e)
    {
        stopping?.Cancel();
        StopQueue.IsEnabled = false;
        Message.Text = "Finishing the current app. Remaining apps will be skipped.";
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
        else if (installing)
        {
            if (button == ReviewBatch && selection.Count > 0) batch = new InstallBatch(selection);
            else if (button.DataContext is Entry entry && Catalog.Items.Contains(entry)) batch = new InstallBatch([entry.App]);
            else return;
            reviewedOperation = (PackageOperation)Operation.SelectedIndex;
            if(reviewedOperation==PackageOperation.Remove)
            {
                if(batch.Items.Length!=1 || !batch.Items[0].CanRemove)
                { Reset("Choose one supported user app. Use Windows Settings for other installations."); return; }
                var item=batch.Items[0];
                Message.Text="Uninstall from the current account? Local data may be deleted. No Undo. Decline elevation.";
                Display($"{item.Name} · {item.Id} · {item.InstallKind}\nWinGet will check this exact ID before removal. Back up your data first.");
                ConfirmAction.Content="Review uninstall…";
                Body.IsEnabled=false;
                Confirmation.Visibility=Visibility.Visible;
                return;
            }
            Message.Text = reviewedOperation == PackageOperation.Detect ?
                "Check these exact IDs and scopes using Microsoft WinGet. This may contact Microsoft. Nothing will be installed." :
                "WinGet will contact Microsoft and these publishers in order. Hosts may redirect. " +
                "Installers may add startup items. Remove apps separately in Settings. " +
                (batch.Items.Any(x=>x.Machine) ? "Admin installs require a separate confirmation." : "Decline elevation.");
            Display(string.Join(Environment.NewLine,batch.Items.Select((app,i)=>
                $"{i+1}. {app.Name} · {app.Id} · {app.InstallKind} · {app.DownloadHost}")));
            ConfirmAction.Content = reviewedOperation == PackageOperation.Detect ? "Check installed apps" :
                reviewedOperation == PackageOperation.Update ? "Update selected apps" : batch.Items.Length == 1 ? "Download and install" : $"Install {batch.Items.Length} apps";
        }
        else return;
        Body.IsEnabled = false;
        Confirmation.Visibility = Visibility.Visible;
    }
    async void Confirm(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        if (!Allowed || (batch == null && change == null)) { Reset(); return; }
        if(batch!=null && reviewedOperation==PackageOperation.Remove &&
            MessageBox.Show(Window.GetWindow(this),$"Remove {batch.Items.Single().Name} for this user? WinGet may contact Microsoft. The uninstaller can erase data and changes cannot be undone.",
                "Confirm uninstall",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)
        { Reset("Uninstall canceled."); return; }
        var machine = batch?.Items.Where(x=>x.Machine).ToArray() ?? [];
        bool machineApproved = false;
        if (machine.Length > 0 && reviewedOperation != PackageOperation.Detect)
        {
            machineApproved = MessageBox.Show(Window.GetWindow(this),
                "These installs affect all users and may add services or drivers. Check each Windows administrator prompt. " +
                "Only approve the publishers you expect.\n\n" +
                string.Join(", ",machine.Select(x=>x.Name)) + "\n\nAllow these machine-wide installations?",
                "Confirm administrator installs",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No) == MessageBoxResult.Yes;
            if (!machineApproved) { Reset("Queue canceled. No installers started."); return; }
        }
        busy = true;
        Confirmation.Visibility = Visibility.Collapsed;
        var plan = change;
        var approved = batch;
        Details.Visibility = Visibility.Collapsed;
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
                using var stop = new CancellationTokenSource();
                stopping = stop;
                StopQueue.IsEnabled = true;
                StopQueue.Visibility = Visibility.Visible;
                QueueProgress.Maximum=approved!.Items.Length;
                QueueProgress.Value=0;
                QueueProgress.Visibility=Visibility.Visible;
                retry=[];
                RetryBatch.Visibility=Visibility.Collapsed;
                var results = await approved.RunAsync(
                    app => Allowed ? Task.Run(() => SoftwareInstaller.Install(app,machineApproved,reviewedOperation,uninstallApproved:reviewedOperation==PackageOperation.Remove)) : throw new InvalidOperationException(),
                    (index,app) => { QueueProgress.Value=index-1; Message.Text = $"{index} of {approved.Items.Length} · {app.Name} · Review any prompts."; },
                    stop.Token);
                QueueProgress.Value=results.Length;
                retry=AppLists.Retry(results);
                retryOperation=reviewedOperation;
                RetryBatch.Visibility=retry.Length>0 && reviewedOperation!=PackageOperation.Remove ? Visibility.Visible : Visibility.Collapsed;
                if(reviewedOperation!=PackageOperation.Remove) detected=[];
                else if(results[0].State==QueueItemState.Completed) detected=detected.Except(approved.Items).ToArray();
                if(!detected.Any(a=>a.CanRemove)) DetectedOnly.IsChecked=false;
                QueueUpdates.Visibility=Visibility.Collapsed;
                if(reviewedOperation==PackageOperation.Detect)
                {
                    detected=results.Where(r=>r.State==QueueItemState.Completed).Select(r=>r.App).ToArray();
                    QueueUpdates.Visibility=detected.Length>0 ? Visibility.Visible : Visibility.Collapsed;
                }
                int completed = results.Count(r=>r.State == QueueItemState.Completed);
                foreach (var r in results.Where(r=>r.State == QueueItemState.Completed)) selection.Remove(r.App);
                UpdateCount();
                status = $"WinGet completed {completed} of {results.Length}. Check Installed apps.";
                lastResults = string.Join(Environment.NewLine,results.Select(r=>r.Summary));
                if (reviewedOperation == PackageOperation.Detect)
                {
                    status = $"WinGet found {completed} of {results.Length} in the requested scope.";
                    lastResults = string.Join(Environment.NewLine,results.Select(r=>r.State == QueueItemState.Completed
                        ? $"{r.App.Name} · Installed" : $"{r.Summary} · Presence unverified"));
                }
                else if(reviewedOperation==PackageOperation.Remove)
                    status=completed==1 ? "WinGet reported successful removal. Check Installed apps to confirm." :
                        "Removal unconfirmed. Verify that this exact app is installed for your account.";
                else if (reviewedOperation == PackageOperation.Update)
                    status = $"WinGet reported {completed} successful updates of {results.Length}. Check results for unavailable updates.";
                if (results.Any(r=>r.State == QueueItemState.Blocked))
                    lastResults += Environment.NewLine + "Stopped. Check the user session, Microsoft App Installer and WinGet source.";
                LastBatch.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            status = plan != null ? "Change could not be verified. Refresh and check Undo. Review device management and administrator status."
                : "WinGet unavailable or installation unverified. Check Microsoft App Installer and your installed apps.";
        }
        QueueProgress.Visibility=Visibility.Collapsed;
        stopping = null;
        StopQueue.Visibility = Visibility.Collapsed;
        busy = false;
        Reset(status);
        if (approved != null && installing && lastResults.Length > 0) Display(lastResults);
        Model.Record(status);
    }
}
