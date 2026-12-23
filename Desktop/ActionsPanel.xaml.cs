using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace DaDebloater11;

public partial class ActionsPanel : UserControl
{
    sealed record Topic(string Name,string About,string Glyph,string Tone,params Preference[] Items);
    // Filled from Annoyance.Items. Must stay above Topics, which lists it.
    static readonly Topic Nags=new("Interruptions","Pop-ups, questions and sounds that get in the way.",Icons.Blocked,"Orange");
    // A selection across the topics, not a topic of its own.
    static readonly Topic Starred=new("Recommended","The settings most people are happier without.",Icons.Star,"Good");
    static readonly Topic[] Topics=
    [
        new("Ads and tips","Offers and suggestions that Windows shows you.",Icons.Tip,"Accent",
            Preference.Tips,Preference.SuggestedToasts,Preference.IntroTips,Preference.SettingsOffers,Preference.SettingsTips,Preference.MoreOffers,
            Preference.LockScreenTips,Preference.LockScreenFacts,Preference.SpotlightIcon,Preference.ShareSuggestions,Preference.PhoneSuggestions),
        new("Reminders","Setup, account and backup messages.",Icons.Bell,"Info",
            Preference.FinishSetup,Preference.Welcome,Preference.StartAccountNotices,Preference.SettingsAccountNotices,Preference.BackupReminders),
        Nags,
        new("Apps that Windows adds","Apps that can arrive without you asking for them.",Icons.Package,"Rose",
            Preference.SuggestedApps,Preference.PromotedInstalls,Preference.ManufacturerApps),
        new("Taskbar and Start","The bar at the bottom, the Start menu and search.",Icons.Taskbar,"Violet",
            Preference.StartSuggestions,Preference.SystemSuggestions,Preference.PhoneInStart,Preference.SearchHighlights,
            Preference.AskCopilot,Preference.TaskbarFlash,Preference.ShowDesktop,Preference.HideEndTask),
        new("File Explorer","What you see when you open your files.",Icons.Folder,"Info",
            Preference.RecentFiles,Preference.FrequentFolders,Preference.CloudFiles,Preference.ExplorerPromos,Preference.ExplorerPreload),
        new("Privacy","What Windows remembers and uses for suggestions.",Icons.Lock,"Info",
            Preference.AdvertisingId,Preference.TailoredOffers,Preference.TrackLaunches,Preference.TrackDocuments),
        new("Effects and motion","Animations, see-through surfaces and moving windows.",Icons.Colors,"Violet",
            Preference.Transparency,Preference.TaskbarAnimations,Preference.ClientAnimations,Preference.MenuAnimation,Preference.ComboAnimation,
            Preference.Tooltips,Preference.SmoothLists,Preference.DragContents,Preference.SnapSuggestions),
        new("Gaming","Recording and the Xbox button.",Icons.Game,"Orange",Preference.ReplayCapture,Preference.GameBarController),
        new("Storage","Automatic cleanup of your drive.",Icons.Storage,"Info",Preference.StorageAutomation)
    ];
    static readonly Topic Other=new("More settings","Everything else.",Icons.Settings,"Info");

    // Option for a setting of Basic settings, Nag for an interruption that is stored as a tweak or as Sticky Keys.
    sealed record Row(Option? Option,Topic Topic,Change? Plan,string? Problem=null)
    {
        public Nag? Nag { get; init; }
        public bool First { get; init; }
        public bool Last { get; init; }
        public bool Headless { get; init; }
        public string Title => Nag?.Title ?? Option!.Title;
        public string Detail => Nag?.Detail ?? Option!.Detail;
        public string Rating => Nag!=null ? "Light impact · Low risk" : Preferences.Rating(Option!.Id);
        public string Risk => Nag!=null ? "Low risk" : Preferences.Risk(Option!.Id);
        public string AutomationId => $"{Nag?.Key ?? Option!.Id.ToString()}{(CanUndo ? "Undo" : "Change")}";
        public bool Enabled => Nag!=null ? Nag.Apply!=null : Plan!=null;
        public bool On => Nag!=null ? Nag.Active : Plan is { } p && (p.From==Choice.On || p.From==Choice.Default && p.To==Choice.Off);
        public bool Waits => Nag!=null ? Nag is { Apply:not null,Undo:false,Active:true } : Plan is { Undo:false,To:Choice.Off };
        public bool CanUndo => Nag!=null ? Nag is { Apply:not null,Undo:true } : Plan is { Undo:true };
        public string Word => On ? "On" : "Off";
        public bool Restored => Plan is { AlreadyRestored:true };
        public string Tally { get; init; } = "";
        public string State => !Enabled ? Nag is { Problem:"" } ? "Already off" : "Not available" : CanUndo && !Restored ? "Changed by this app" : "";
        public bool Plain => State.Length==0 && Risk=="Low risk";
        public string Hint => CanUndo ? "Puts the original setting back" : On ? "Turn this off" : "Turn this on";
        public string Note => Nag?.Problem ?? Problem ?? (Restored ? "The original setting is already back. You can clear the saved copy." : "");
    }
    sealed record Nag(string Key,string Title,string Detail,bool Active,bool Undo,Action? Apply,string Problem="");

    Change? change;
    // Several settings at once, or one interruption. Every one keeps its own Undo.
    Row[]? group;
    bool Advised(Row row)=>row.Nag!=null || PresetSelection.Recommended.Contains(row.Option!.Id);
    Row[] Waiting()=>settings.Where(r=>Advised(r) && r.Waits).ToArray();
    Row[] Undoable()=>settings.Where(r=>Advised(r) && r.CanUndo).ToArray();
    void FitColumns() => Narrow=ActualWidth<720;
    void ShowRecommended()
    {
        var all=settings.Where(Advised).ToArray();
        int waiting=Waiting().Length,undo=Undoable().Length,off=all.Count(r=>!r.On && (r.Enabled || r.State=="Already off"));
        RecommendedCount.Text=$"{off} of {all.Length} are off. Most people miss nothing without these ads, offers and small interruptions.";
        RecommendedAction.Content=waiting>0 ? waiting==all.Length ? $"Turn off all {waiting}" : $"Turn off {waiting} more" : undo>0 ? $"Undo {undo}" : "All done";
        Look.SetIcon(RecommendedAction,waiting>0 ? Icons.Power : undo>0 ? Icons.Undo : Icons.Check);
        RecommendedAction.IsEnabled=waiting+undo>0;
        RecommendedAction.SetResourceReference(StyleProperty,waiting>0 ? "Primary" : typeof(Button));
    }
    void PreviewRecommended(object sender,RoutedEventArgs e)
    {
        if(busy || installing || !Allowed) { if(!busy) Reset(); return; }
        bool undo=Waiting().Length==0;
        var rows=undo ? Undoable() : Waiting();
        if(rows.Length==0) return;
        change=null;
        group=rows;
        Show(Step.Confirm,undo ? "This puts back the settings you had before, for your Windows account only." :
            "This changes your Windows account only. The app saves each current setting first, so you can undo them here, together or one at a time.",
            undo ? $"Undo {rows.Length} recommended settings?" : $"Turn off {rows.Length} recommended settings?");
        Display(string.Join(Environment.NewLine,rows.Select(r=>r.Title)));
        ConfirmAction.Content=undo ? "Confirm undo" : "Turn off";
        Look.SetIcon(ConfirmAction,undo ? Icons.Undo : Icons.Check);
        Ask();
    }
    static Row[] ReadNags()
    {
        var rows=new List<Row>();
        void Add(string key,string title,string detail,Func<Nag,Nag> read)
        {
            var nag=new Nag(key,title,detail,false,false,null);
            try { nag=read(nag); }
            catch(TweakClashException ex) { nag=nag with { Problem=$"Another option, \"{ex.Other}\", controls this. Change it on All tweaks." }; }
            catch(Exception ex) when(ex is not OutOfMemoryException) { nag=nag with { Problem="The app cannot read this setting or its saved copy on this PC." }; }
            rows.Add(new(null,Nags,null) { Nag=nag });
        }
        Add("StickyKeys","Sticky Keys question","Off stops the question after pressing Shift five times.",nag=>
        {
            var plan=PersonalSettings.InspectFeature(PersonalFeature.StickyKeys);
            // Off without a saved copy was the user's own choice, so it is left alone.
            return nag with { Active=plan.From==1,Undo=plan.Undo,Apply=plan.Undo || plan.From==1 ? ()=>PersonalSettings.ApplyFeature(plan) : null };
        });
        foreach(var item in Annoyance.Items)
            Add(item.Key,item.Title,item.Detail,nag=>PersonalSettings.InspectTweak(item.Tweak)! is var plan && plan.Already ? nag :
                nag with { Active=!plan.Undo,Undo=plan.Undo,Apply=()=>PersonalSettings.ApplyTweak(plan) });
        return [..rows];
    }
    static int ApplyGroup(Row[] rows)
    {
        int done=0;
        foreach(var row in rows)
            try { if(row.Nag is { } nag) nag.Apply!(); else PersonalSettings.Apply(row.Plan!); done++; }
            catch(Exception ex) when(ex is not OutOfMemoryException) { }
        var keys=rows.Where(r=>r.Nag!=null).Select(r=>r.Nag!.Key).ToArray();
        if(keys.Length==0) return done;
        // Changed by hand, so it no longer belongs to the level that Home can undo.
        try { if(PersonalSettings.HomeTweaks() is var home && home.Intersect(keys).Any()) PersonalSettings.SaveHomeTweaks(home.Except(keys)); }
        catch(Exception ex) when(ex is not OutOfMemoryException) { }
        PersonalSettings.AnnounceSettings();
        return done;
    }
    sealed class Entry(Software app, ActionsPanel owner)
    {
        public Software App => app;
        public Visibility QueueVisibility=>owner.Operation.SelectedIndex==3 ? Visibility.Collapsed : Visibility.Visible;
        public string Verb => owner.Operation.SelectedIndex switch { 1 => "Check…", 2 => "Update…", 3 => "Remove…", _ => "Install…" };
        public string VerbGlyph => owner.Operation.SelectedIndex switch { 1 => Icons.Search, 2 => Icons.Sync, 3 => Icons.Delete, _ => Icons.Download };
        public string Kind => app.Format switch
        {
            "machine" => "For everyone on this PC. Needs administrator permission.",
            "portable" => "For your account. Portable app.", "user" => "For your account.", _ => "For your account. Windows app package."
        };
        public string Glyph => app.Id switch
        {
            "Valve.Steam" => "\uE7FC", "VideoLAN.VLC" => "\uE768", "OBSProject.OBSStudio" => "\uE714",
            _ => ChoiceIcon.Of(app.Category)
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
    public static readonly DependencyProperty NarrowProperty=DependencyProperty.Register(nameof(Narrow),typeof(bool),typeof(ActionsPanel));
    // Too little room for every column, so pills move below the text.
    public bool Narrow { get=>(bool)GetValue(NarrowProperty); set=>SetValue(NarrowProperty,value); }
    Row[] settings=[];
    Topic? topic;
    bool In(Row row,Topic? chosen)=>chosen==null || (chosen==Starred ? Advised(row) : row.Topic==chosen);
    void ShowTopics()
    {
        TopicChips.Children.Clear();
        foreach(var item in settings.Select(r=>r.Topic).Distinct().Prepend(Starred).Prepend(null))
        {
            var chip=new RadioButton { Style=(Style)FindResource("FilterChip"),GroupName="SettingTopic",Content=item?.Name ?? "All topics",Tag=settings.Count(r=>In(r,item)).ToString(),IsChecked=item==topic,ToolTip=item?.About };
            Look.SetIcon(chip,item?.Glyph ?? Icons.List);
            chip.Checked+=(_,_)=> { topic=item; ShowSettings(); ContentScroll.ScrollToTop(); };
            TopicChips.Children.Add(chip);
        }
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
        SizeChanged+=(_,_)=>FitColumns();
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
        FitColumns();
        ContentScroll.ScrollToTop();
        if (!busy) Reset();
    }

    static Row Read(Option option)
    {
        var topic=Topics.FirstOrDefault(t=>t.Items.Contains(option.Id)) ?? Other;
        try { return new(option,topic,PersonalSettings.Inspect(option.Id)); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return new(option,topic,null,ex is TweakClashException clash ? $"Another option, \"{clash.Other}\", controls this. Change it on All tweaks." : ex.Message switch
            {
                "Undo the active profile first." => "Part of the preset you applied. Undo that preset on Home first.",
                "The setting changed elsewhere. Undo is blocked." => "Something else changed this, so the app cannot undo it safely.",
                "Use the portable build for settings." => "Needs the portable version of this app.",
                _ => "The app cannot read this setting or its saved copy on this PC."
            });
        }
    }

    const string ReadyNotice = "Review a choice first. Nothing changes until you confirm it.";
    const string WaitNotice = "Wait for the scan to finish. If this message stays, this page needs a personal PC with a supported Windows 11, and the app must run without administrator rights.";

    enum Step { Ready, Wait, Confirm, Remove, Busy, Done, Problem }
    void Show(Step step,string text,string title="")
    {
        bool asks=step is Step.Confirm or Step.Remove,calm=step is Step.Ready or Step.Wait;
        (StepIcon.Glyph,StepIcon.Tone)=step switch
        {
            Step.Ready=>(Icons.Info,"Neutral"),Step.Wait=>(Icons.Clock,"Warning"),Step.Confirm=>(Icons.CheckList,"Accent"),
            Step.Remove=>(Icons.Warning,"Error"),Step.Busy=>(Icons.Sync,"Info"),Step.Done=>(Icons.Done,"Good"),_=>(Icons.Warning,"Warning")
        };
        StepIcon.Size=asks ? 44 : calm ? 26 : 34;
        StepCard.Padding=asks ? new(18,16,18,18) : calm ? new(step==Step.Ready ? 2 : 14,4,12,4) : new(14,10,8,10);
        StepCard.SetResourceReference(Border.BackgroundProperty,step switch { Step.Ready=>"Canvas",Step.Wait or Step.Problem=>"WarningSoft",Step.Busy=>"InfoSoft",Step.Done=>"GoodSoft",_=>"Panel" });
        StepCard.SetResourceReference(Border.BorderBrushProperty,step==Step.Remove ? "ErrorInk" : "Accent");
        StepCard.BorderThickness=new(asks ? 1.5 : 0);
        Message.SetResourceReference(TextBlock.ForegroundProperty,step==Step.Ready ? "Muted" : "Ink");
        StepTitle.Text=title;
        StepTitle.Visibility=title.Length>0 ? Visibility.Visible : Visibility.Collapsed;
        Message.Text=text;
        StepApps.Visibility=Visibility.Collapsed;
        CloseStep.Visibility=step is Step.Done or Step.Problem ? Visibility.Visible : Visibility.Collapsed;
        ConfirmAction.Style=(Style)FindResource(step==Step.Remove ? "Danger" : "Primary");
        ShowSelection();
    }
    void Dismiss(object sender,RoutedEventArgs e) { if(!busy) Reset(); }

    // The page can be opened while a scan or another page is still loading. Replace only the wait message.
    internal void UpdateNotice()
    {
        if (!busy && Message.Text == WaitNotice && Allowed) Show(Step.Ready,ReadyNotice);
    }

    void Reset(string? status = null,Step step=Step.Ready)
    {
        batch = null;
        change = null;
        group = null;
        Details.Visibility = Visibility.Collapsed;
        Confirmation.Visibility = Visibility.Collapsed;
        Body.IsEnabled = true;
        if (!installing && !PersonalSettings.IsPortable) Show(Step.Wait,"Open the portable ZIP version of the app to change settings or use Undo.");
        else if (status != null) Show(step,status);
        else if (Allowed) Show(Step.Ready,ReadyNotice);
        else Show(Step.Wait,WaitNotice);
        if (installing) FilterApps();
        else
        {
            settings=Preferences.Options.Where(o => !Preferences.Personalization(o.Id)).Select(Read).Concat(ReadNags())
                .OrderBy(r=>r.Topic==Other ? Topics.Length : Array.IndexOf(Topics,r.Topic)).ThenBy(r=>r.Option==null ? 0 : Array.IndexOf(r.Topic.Items,r.Option.Id)).ToArray();
            ShowTopics();
            ShowSettings();
            ShowRecommended();
        }
    }

    void FilterDetected(object sender,RoutedEventArgs args)=>FilterApps();

    void FilterApps()
    {
        var matches = SoftwareCatalog.Find(Search.Text, Category.SelectedIndex > 0 ? Category.SelectedItem as string : null);
        bool removing=Operation.SelectedIndex==(int)PackageOperation.Remove;
        AppListsButton.Visibility=removing ? Visibility.Collapsed : Visibility.Visible;
        RemoveNote.Visibility=removing ? Visibility.Visible : Visibility.Collapsed;
        ShowSelection();
        QueueUpdates.Visibility=!removing && detected.Length>0 ? Visibility.Visible : Visibility.Collapsed;
        RetryBatch.Visibility=!removing && retry.Length>0 && retryOperation!=PackageOperation.Remove ? Visibility.Visible : Visibility.Collapsed;
        DetectedOnly.Visibility=removing && detected.Any(a=>a.CanRemove) ? Visibility.Visible : Visibility.Collapsed;
        if(removing) matches=matches.Where(a=>a.CanRemove && (DetectedOnly.IsChecked!=true || detected.Contains(a))).ToArray();
        var entries = matches.Select(app => new Entry(app,this)).ToArray();
        Catalog.ItemsSource = entries;
        if (entries.Length > 0) Catalog.ScrollIntoView(entries[0]);
        ResultCount.Text = removing ? $"{matches.Length} apps can be removed here" :
            matches.Length == SoftwareCatalog.Items.Length ? $"{matches.Length} apps" : $"{matches.Length} of {SoftwareCatalog.Items.Length} apps";
        CatalogCard.Visibility=entries.Length>0 ? Visibility.Visible : Visibility.Hidden;
        NoApps.Visibility=entries.Length>0 ? Visibility.Collapsed : Visibility.Visible;
    }
    void FilterSettings(object sender, SelectionChangedEventArgs e)
    {
        if (Options != null && !busy) ShowSettings();
    }
    void SearchSettings(object sender,TextChangedEventArgs e)
    {
        if (Options != null && !busy) ShowSettings();
    }
    // For the search at the top of the menu.
    internal static IEnumerable<(string Title,string Detail,string Topic,string Glyph,string Tone)> Searchable()=>
        Preferences.Options.Where(o=>!Preferences.Personalization(o.Id)).Select(o=> { var t=Topics.FirstOrDefault(x=>x.Items.Contains(o.Id)) ?? Other; return (o.Title,o.Detail,t.Name,t.Glyph,t.Tone); })
        .Append(("Sticky Keys question","Off stops the question after pressing Shift five times.",Nags.Name,Nags.Glyph,Nags.Tone))
        .Concat(Annoyance.Items.Select(a=>(a.Title,a.Detail,Nags.Name,Nags.Glyph,Nags.Tone)));
    internal void FindSetting(string title)
    {
        if(busy) return;
        Impact.SelectedIndex=Risk.SelectedIndex=0;
        topic=null;
        ShowTopics();
        SettingQuery.Text=title;
        ShowSettings();
    }
    internal void FindApp(string name)
    {
        if(busy || batch!=null) return;
        Operation.SelectedIndex=0;
        Category.SelectedIndex=0;
        Search.Text=name;
    }
    void ClearSettingFilter(object sender,RoutedEventArgs e)
    {
        Impact.SelectedIndex=Risk.SelectedIndex=0;
        SettingQuery.Clear();
        topic=null;
        ShowTopics();
        ShowSettings();
        SettingQuery.Focus();
    }
    void ShowSettings()
    {
        static bool Match(ComboBox box, string rating) => box.SelectedIndex <= 0 || box.SelectedItem is ComboBoxItem item &&
            rating.Contains((string)(item.Tag ?? item.Content), StringComparison.Ordinal);
        var words=SettingQuery.Text.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        var found=settings.Where(r => In(r,topic) && Match(Impact,r.Rating) && Match(Risk,r.Rating) &&
            words.All(w=>$"{r.Title} {r.Detail} {r.Topic.Name}".Contains(w,StringComparison.CurrentCultureIgnoreCase))).ToArray();
        // Recommended is one list with the card above it as its heading. Everything else is grouped by topic.
        bool one=topic==Starred;
        Body.Margin=new(0,one ? 6 : -8,8,12); // A heading brings its own space above.
        Options.ItemsSource = found.Select((r,i)=>r with { Headless=one,Tally=$"{settings.Count(s=>s.Topic==r.Topic && s.On)} of {settings.Count(s=>s.Topic==r.Topic)} on",
            First=i==0 || !one && found[i-1].Topic!=r.Topic,Last=i==found.Length-1 || !one && found[i+1].Topic!=r.Topic }).ToArray();
        Recommended.Visibility=topic==Starred ? Visibility.Visible : Visibility.Collapsed;
        bool all=found.Length==settings.Length;
        SettingCount.Text = all ? $"{found.Length} settings" : $"{found.Length} of {settings.Length} settings";
        ResetFilters.Visibility=all ? Visibility.Collapsed : Visibility.Visible;
        NoSettings.Visibility=found.Length==0 && !all ? Visibility.Visible : Visibility.Collapsed;
    }
    void UpdateCount()
    {
        ReviewBatch.IsEnabled = ClearBatch.IsEnabled = selection.Count > 0;
        SelectedCount.Text = selection.Count == 1 ? "1 app selected" : $"{selection.Count} apps selected";
        ShowSelection();
    }
    void ShowSelection() => SelectionBar.Visibility=selection.Count>0 && batch==null && !busy && Operation.SelectedIndex!=(int)PackageOperation.Remove
        ? Visibility.Visible : Visibility.Collapsed;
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
        if(selection.Count>0 && MessageBox.Show(Window.GetWindow(this),"Replace your selection with the apps that the last check found?",
            "Update found apps",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        if(!StageQueue(detected)) return;
        Operation.SelectedIndex=2;
        Show(Step.Ready,"Review the selected apps. WinGet looks for updates after you confirm.");
    }

    void ShowResults(object sender,RoutedEventArgs e)
    {
        if (busy || batch != null) return;
        Show(Step.Done,"This is what WinGet reported for each app.","Last results");
        Display(lastResults);
    }
    void Stop(object sender,RoutedEventArgs e)
    {
        stopping?.Cancel();
        StopQueue.IsEnabled = false;
        Message.Text = "Finishing the current app. The other apps will be skipped.";
    }
    void CategoryChanged(object sender, SelectionChangedEventArgs e) { if (Catalog != null) FilterApps(); }
    void ClearFilter(object sender,RoutedEventArgs e) { Category.SelectedIndex = 0; Search.Clear(); Search.Focus(); }
    void Filter(object sender, TextChangedEventArgs e) { if (Catalog != null) FilterApps(); }
    void RefreshClick(object sender, RoutedEventArgs e) => Reset();
    void Cancel(object sender, RoutedEventArgs e) => Reset("Canceled. Nothing changed.");
    void Preview(object sender, RoutedEventArgs e)
    {
        if (busy || !Allowed || sender is not System.Windows.Controls.Primitives.ButtonBase button) { if (!busy) Reset(); return; }
        // A switch only moves after the change is confirmed and read back.
        if (button is CheckBox { DataContext: Row shown } flip) flip.SetCurrentValue(CheckBox.IsCheckedProperty,shown.On);
        if (!installing && button.DataContext is Row { Nag: { Apply: not null } nag } own && Options.Items.Contains(own))
        {
            change = null;
            group = [own];
            Show(Step.Confirm,nag.Undo ? "This puts back the setting you had before, for your Windows account only." :
                $"{nag.Detail} This changes your Windows account only. The app saves the current setting first, so you can undo this here.",nag.Undo ? $"Undo \"{nag.Title}\"?" : $"Turn off \"{nag.Title}\"?");
            ConfirmAction.Content = nag.Undo ? "Confirm undo" : "Apply change";
            Look.SetIcon(ConfirmAction,nag.Undo ? Icons.Undo : Icons.Check);
        }
        else if (!installing && button.DataContext is Row { Plan: { } plan } row && Options.Items.Contains(row))
        {
            change = plan;
            string Say(Choice value)=>value switch { Choice.On=>"on",Choice.Off=>"off",_=>"the Windows default" };
            if(plan.AlreadyRestored) Show(Step.Confirm,$"This setting is already back to {Say(plan.From)}. Clearing removes only the copy that the app saved for Undo.","Clear the saved copy?");
            else if(plan.Undo) Show(Step.Confirm,$"This puts back the setting you had before. It changes from {Say(plan.From)} to {Say(plan.To)}, for your Windows account only.",$"Undo \"{row.Title}\"?");
            else Show(Step.Confirm,$"{row.Detail}\nIt changes from {Say(plan.From)} to {Say(plan.To)}, for your Windows account only. The app saves the current setting first, so you can undo this here.",
                $"Turn {Say(plan.To)} \"{row.Title}\"?");
            ConfirmAction.Content = plan.AlreadyRestored ? "Clear backup" : plan.Undo ? "Confirm undo" : "Apply change";
            Look.SetIcon(ConfirmAction,plan.AlreadyRestored ? Icons.Broom : plan.Undo ? Icons.Undo : Icons.Check);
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
                { Reset("Choose one app that can be removed here. Use Windows Settings for the others.",Step.Problem); return; }
                var item=batch.Items[0];
                Show(Step.Remove,"There is no Undo, and the app's data on this PC may be deleted. Back up what you need first. It is removed for your account only. If Windows asks for administrator permission, choose No.",$"Uninstall {item.Name}?");
                ShowApps();
                Look.SetIcon(ConfirmAction,Icons.Delete);
                Display($"{item.Name} · {item.Id} · {item.InstallKind}\nWinGet checks that this exact app is installed before it removes it.");
                ConfirmAction.Content="Review uninstall…";
                Ask();
                return;
            }
            string what=batch.Items.Length==1 ? batch.Items[0].Name : $"{batch.Items.Length} apps";
            if(reviewedOperation==PackageOperation.Detect)
                Show(Step.Confirm,"WinGet, the installer from Microsoft, looks for these exact apps on this PC. It may contact Microsoft. Nothing is installed.",$"Check for {what}?");
            else Show(Step.Confirm,"WinGet contacts Microsoft and the publishers below, one app at a time. Downloads can come from other addresses that they use. Installers can add programs that start with Windows. " +
                (batch.Items.Any(x=>x.Machine) ? "Apps for everyone on this PC need a second confirmation. " : "If Windows asks for administrator permission, choose No. ") +
                "There is no Undo here. You can remove apps later in Windows Settings.",$"{(reviewedOperation==PackageOperation.Update ? "Update" : "Install")} {what}?");
            ShowApps();
            Look.SetIcon(ConfirmAction,reviewedOperation switch { PackageOperation.Detect=>Icons.Search,PackageOperation.Update=>Icons.Sync,_=>Icons.Download });
            Display(string.Join(Environment.NewLine,batch.Items.Select((app,i)=>
                $"{i+1}. {app.Name} · {app.Id} · {app.InstallKind} · {app.DownloadHost}")));
            ConfirmAction.Content = reviewedOperation == PackageOperation.Detect ? "Check installed apps" :
                reviewedOperation == PackageOperation.Update ? "Update selected apps" : batch.Items.Length == 1 ? "Download and install" : $"Install {batch.Items.Length} apps";
        }
        else return;
        Ask();
    }
    void ShowApps()
    {
        StepApps.ItemsSource=batch!.Items.Take(12).Select(a=>a.Name).ToArray();
        StepApps.Visibility=Visibility.Visible;
    }
    void Ask()
    {
        Body.IsEnabled=false;
        Confirmation.Visibility=Visibility.Visible;
        // The pressed row is disabled now, so a keyboard user would lose their place.
        if(InputManager.Current.MostRecentInputDevice is KeyboardDevice) Dispatcher.InvokeAsync(()=>CancelAction.Focus());
    }
    async void Confirm(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        if (!Allowed || (batch == null && change == null && group == null)) { Reset(); return; }
        if(batch!=null && reviewedOperation==PackageOperation.Remove &&
            MessageBox.Show(Window.GetWindow(this),$"Remove {batch.Items.Single().Name} for this user? WinGet may contact Microsoft. The uninstaller can erase data and changes cannot be undone.",
                "Confirm uninstall",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)
        { Reset("Uninstall canceled. Nothing changed."); return; }
        var machine = batch?.Items.Where(x=>x.Machine).ToArray() ?? [];
        bool machineApproved = false;
        if (machine.Length > 0 && reviewedOperation != PackageOperation.Detect)
        {
            machineApproved = MessageBox.Show(Window.GetWindow(this),
                "These installs affect all users and may add services or drivers. Check each Windows administrator prompt. " +
                "Only approve the publishers you expect.\n\n" +
                string.Join(", ",machine.Select(x=>x.Name)) + "\n\nAllow these machine-wide installations?",
                "Confirm administrator installs",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No) == MessageBoxResult.Yes;
            if (!machineApproved) { Reset("Canceled. No installer started."); return; }
        }
        busy = true;
        Confirmation.Visibility = Visibility.Collapsed;
        var plan = change;
        var several = group;
        var approved = batch;
        Details.Visibility = Visibility.Collapsed;
        string status;
        var outcome=Step.Done;
        try
        {
            if (several != null)
            {
                Show(Step.Busy,"Changing the settings and checking each one…");
                int done=await Task.Run(()=>ApplyGroup(several));
                if(done<several.Length) outcome=Step.Problem;
                bool undone=several[0].CanUndo;
                status=(several.Length==1 && done==1 ? $"\"{several[0].Title}\" {(undone ? "is back to what it was" : "is now off")}. " :
                    $"{done} of {several.Length} settings {(undone ? "are back to what they were" : "are now off")}. ")+
                    (done<several.Length ? "The others could not be confirmed. Look for them in the list." : undone ? "The saved copies are cleared." : "You can undo this here.")+
                    (done>0 && several.Any(r=>r.Nag!=null) ? " Sign out and back in to finish." : "");
            }
            else if (plan != null)
            {
                Show(Step.Busy,"Changing the setting and checking it…");
                await Task.Run(() => PersonalSettings.Apply(plan));
                status = $"\"{Preferences.Options.Single(o=>o.Id==plan.Id).Title}\" is now {(plan.To==Choice.Default ? "at the Windows default" : plan.To==Choice.On ? "on" : "off")}. " +
                    (plan.Undo ? "The saved copy is cleared." : "You can undo it here.");
            }
            else
            {
                Show(Step.Busy,"Starting…");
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
                    (index,app) => { QueueProgress.Value=index-1; Message.Text = $"{index} of {approved.Items.Length} · {app.Name}. Read every window that opens before you agree."; },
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
                if(completed<results.Length && reviewedOperation!=PackageOperation.Detect || results.Any(r=>r.State==QueueItemState.Blocked)) outcome=Step.Problem;
                status = $"WinGet finished {completed} of {results.Length} installs. Check Installed apps in Windows Settings.";
                lastResults = string.Join(Environment.NewLine,results.Select(r=>r.Summary));
                if (reviewedOperation == PackageOperation.Detect)
                {
                    status = $"WinGet found {completed} of {results.Length} apps on this PC.";
                    lastResults = string.Join(Environment.NewLine,results.Select(r=>r.State == QueueItemState.Completed
                        ? $"{r.App.Name} · Installed" : $"{r.Summary} · Not confirmed on this PC"));
                }
                else if(reviewedOperation==PackageOperation.Remove)
                    status=completed==1 ? "WinGet reports that the app was removed. Check Installed apps in Windows Settings to be sure." :
                        "The app was not confirmed as removed. Check that it is installed for your account.";
                else if (reviewedOperation == PackageOperation.Update)
                    status = $"WinGet updated {completed} of {results.Length} apps. The others may have no update. See the results below.";
                if (results.Any(r=>r.State == QueueItemState.Blocked))
                    lastResults += Environment.NewLine + "Stopped. Check that you are signed in normally and that Microsoft App Installer works.";
                LastBatch.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            outcome=Step.Problem;
            status = plan != null || several != null ? "The app could not confirm this change. Refresh the page and check the setting and its Undo. A work policy or administrator rights can block it."
                : "WinGet did not start or did not report back. Check Microsoft App Installer and your installed apps.";
        }
        QueueProgress.Visibility=Visibility.Collapsed;
        stopping = null;
        StopQueue.Visibility = Visibility.Collapsed;
        busy = false;
        Reset(status,outcome);
        if (approved != null && installing && lastResults.Length > 0) Display(lastResults);
        Model.Record(status);
    }
}

sealed class ChoiceIcon : IValueConverter
{
    internal static string Of(string? name) => name switch
    {
        "AI tools" => Icons.Robot, "Browsers" => Icons.Network, "Communication" => Icons.Chat,
        "Design & photos" => Icons.Picture, "Desktop tools" => Icons.Settings, "Development" => Icons.Code,
        "Files" => Icons.Folder, "Gaming" => Icons.Game, "Music & video" => Icons.Music,
        "Passwords" => Icons.Lock, "Productivity" => Icons.Document,
        "All categories" => Icons.Apps, SoftwareCatalog.OpenSourceCategory => Icons.People,
        "Install" => Icons.Download, "Check installed" => Icons.Search, "Update" => Icons.Sync, "Uninstall" => Icons.Delete,
        _ => Icons.Terminal
    };
    public object Convert(object value,Type target,object parameter,System.Globalization.CultureInfo culture) => Of(value as string);
    public object ConvertBack(object value,Type target,object parameter,System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}
