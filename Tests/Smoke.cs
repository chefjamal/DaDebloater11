using DaDebloater11;
using System.Windows;
using System.Windows.Controls;

static class Smoke
{
    public static bool Run()
    {
        bool success = false;
        int broken=0;
        // Says which check failed first.
        void Mark([System.Runtime.CompilerServices.CallerLineNumber] int line=0) { if(!success && broken==0) { broken=line; Console.WriteLine($"UI check failed near line {line}"); } }
        var thread = new Thread(() =>
        {
            var app = new App();
            app.InitializeComponent();
            EventManager.RegisterClassHandler(typeof(MainWindow), FrameworkElement.LoadedEvent, new RoutedEventHandler(async (sender, _) =>
            {
                var window = (MainWindow)sender;
                await Task.Yield();
                var vm = (Dashboard)window.DataContext;
                while (vm.Busy) await Task.Delay(50);
                var nav = (ListBox)window.FindName("Nav");
                var live=(CheckBox)window.FindName("LiveSwitch");
                bool liveOk=!live.IsVisible && window.FindName("VersionLabel")==null && ((Button)window.FindName("UpdateButton")).IsVisible;
                nav.SelectedItem=window.FindName("BackgroundPage");
                window.UpdateLayout();
                liveOk &= live.IsVisible && live.IsChecked==false && !((FrameworkElement)window.FindName("LiveArea")).IsVisible;
                live.IsChecked=true;
                live.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                liveOk &= ((FrameworkElement)window.FindName("RunningList")).IsVisible;
                await Task.Delay(2600);
                window.UpdateLayout();
                liveOk &= ((ItemsControl)window.FindName("ProcessRows")).Items.Count>0 &&
                    ((TextBlock)window.FindName("RamValue")).Text.Contains("GiB") &&
                    ((TextBlock)window.FindName("CpuValue")).Text!="Measuring…";
                var spread=new[]{ new ProcessGroup("b",1,30,null),new ProcessGroup("a",3,10,5),new ProcessGroup("c",2,0,9) };
                string Order(string by,bool down)=>string.Concat(ProcessGroup.Sorted(spread,by,down).Select(g=>g.Name));
                liveOk &= Order("Cpu",true)=="cab" && Order("Cpu",false)=="acb" && Order("Memory",true)=="bac" && Order("Memory",false)=="abc" && Order("Count",true)=="acb" && Order("Name",false)=="abc";
                var byCpu=(Button)window.FindName("SortCpu");
                byCpu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                liveOk &= Look.GetIcon(byCpu)==Icons.Down && Look.GetIcon((DependencyObject)window.FindName("SortMemory"))==null;
                byCpu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                liveOk &= Look.GetIcon(byCpu)==Icons.Up;
                liveOk &= ((FrameworkElement)window.FindName("BackgroundTools")).IsVisible &&
                    !((FrameworkElement)window.FindName("PresetBody")).IsVisible;
                live.IsChecked=false;
                live.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                liveOk &= ((ItemsControl)window.FindName("ProcessRows")).Items.Count==0;
                nav.SelectedItem=window.FindName("OverviewPage");
                window.UpdateLayout();
                liveOk &= !live.IsVisible && !((Button)window.FindName("SetupButton")).IsVisible;
                nav.SelectedItem=window.FindName("ToolkitPage");
                window.UpdateLayout();
                liveOk &= ((Button)window.FindName("SetupButton")).IsVisible;
                if(vm.Tools.Personal && ((Button)window.FindName("LightPreset")).IsEnabled && PersonalSettings.IsPortable)
                {
                    var start=(Button)window.FindName("SetupButton");
                    var priorCount=window.SelectedSettingCount;
                    var steps=new[]{"Choose a preset","Choose apps to keep","Choose software","Review setup","Load choices"};
                    int seen=0;
                    var timer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMilliseconds(120) };
                    timer.Tick+=(_,_)=>{
                        var dialog=window.OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.IsVisible);
                        if(dialog==null) return;
                        var expected=seen<5 && dialog.Title.StartsWith($"{seen+1} / 5",StringComparison.Ordinal);
                        var button=(dialog.Content as DockPanel)?.Children.OfType<StackPanel>()
                            .SelectMany(panel=>panel.Children.OfType<Button>()).FirstOrDefault(b=>expected && Equals(b.Content,steps[seen]));
                        if(button==null){ timer.Stop(); dialog.Close(); return; }
                        seen++;
                        if(seen==5){ timer.Stop(); dialog.Close(); }
                        else button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    };
                    timer.Start();
                    try { start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
                    finally { timer.Stop(); }
                    liveOk &= seen==5 && window.SelectedSettingCount==priorCount;
                }
                var presetRows = (Panel)window.FindName("PickRows");
                var icons=SoftwareCatalog.Items.Select(a=>new AppMark { Label=a.Name }).ToArray();
                var drawn=icons.Select(i=>i.Child).OfType<Viewbox>().Select(v=>v.Child).OfType<System.Windows.Shapes.Path>()
                    .Where(p=>p.Stroke!=null && p.Fill==null).ToArray();
                foreach(double zoom in new[]{1.0,1.25,1.5,2.0})
                {
                    var columns=new ColumnStack();
                    foreach(int length in new[]{16,4,8,7})
                        columns.Children.Add(new TextBlock { Text=string.Concat(Enumerable.Repeat("Long setting name ",length)),
                            TextWrapping=TextWrapping.Wrap,FontSize=14*zoom });
                    foreach(double width in new[]{540,610,920})
                    {
                        columns.Measure(new Size(width,double.PositiveInfinity));
                        columns.Arrange(new Rect(columns.DesiredSize));
                        var slots=columns.Children.Cast<FrameworkElement>()
                            .Select(System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot).ToArray();
                        liveOk &= slots.All(a=>a.Right<=width && a.Bottom<=columns.ActualHeight+.01 && a.Height>0)
                            && slots.Select(a=>a.Left).Distinct().Count()==(width<610 ? 1 : 2)
                            && !slots.Where((a,i)=>slots.Take(i).Any(b=>Rect.Intersect(a,b) is { Width:>0.01, Height:>0.01 })).Any();
                    }
                }
                bool presetOk = liveOk && icons.All(i=>i.Child is Viewbox {Child:System.Windows.Shapes.Path p} &&
                    p.Data.Bounds.Width>0 && p.Data.Bounds.Height>0) && drawn.Length==500 &&
                    drawn.Select(p=>p.Data.ToString()).Distinct().Count()==500 &&
                    drawn.All(p=>p.Data.Bounds.Left>=0 && p.Data.Bounds.Top>=0 && p.Data.Bounds.Right<=24 && p.Data.Bounds.Bottom<=24);
                var sheet=new System.Windows.Controls.Primitives.UniformGrid { Columns=20,Rows=40 };
                foreach(var icon in icons)
                {
                    icon.Margin=new Thickness(0);
                    sheet.Children.Add(icon);
                }
                var sheetSize=new Size(600,1200);
                sheet.Measure(sheetSize);
                sheet.Arrange(new Rect(sheetSize));
                sheet.UpdateLayout();
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(600,1200,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(sheet);
                var pixels=new byte[600*1200*4];
                bitmap.CopyPixels(pixels,600*4,0);
                for (int i=0;i<icons.Length;i++)
                {
                    int ink=0;
                    for(int y=0;y<30;y++) for(int x=0;x<30;x++)
                    {
                        int offset=4*((i/20*30+y)*600+i%20*30+x);
                        if(pixels[offset]>210 && pixels[offset+1]>210 && pixels[offset+2]>210) ink++;
                    }
                    if(ink<8) { Console.WriteLine($"Missing artwork in icon {i}"); presetOk=false; }
                }
                presetOk &= new AppMark { Label="Steam" }.Child is Viewbox &&
                    new AppMark { Label="VLC media player" }.Child is Viewbox &&
                    new AppMark { Label="Dolphin Emulator" }.Child is Viewbox && new AppMark { Label="digiKam" }.Child is Viewbox;
                // Settings that this account already changed one by one are left out of a preset.
                ulong own=PersonalSettings.IsPortable ? PersonalSettings.ChangedAlone() : 0;
                int Free(ulong mask)=>System.Numerics.BitOperations.PopCount(mask & ~own);
                foreach (var (name,profile,full) in new[] { ("LightPreset",GameProfile.Light,11),("MediumPreset",GameProfile.Medium,24),("HeavyPreset",GameProfile.Heavy,50) })
                {
                    ulong defaults=PresetSelection.Defaults(profile);
                    int size=Free(defaults);
                    presetOk &= System.Numerics.BitOperations.PopCount(defaults)==full;
                    var button = (Button)window.FindName(name);
                    if (!button.IsEnabled) break; // an existing recovery record takes priority
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    int Picks() => window.SelectedSettingCount;
                    presetOk &= Picks() == size && presetRows.Children.Count == 4;
                    CheckBox Toggle(Preference id) => presetRows.Children.OfType<StackPanel>()
                        .SelectMany(g => g.Children.OfType<CheckBox>()).Single(b => Equals(b.Tag,id));
                    var task = Toggle(Preference.HideEndTask);
                    bool prior=task.IsChecked==true;
                    task.IsChecked = !prior;
                    task.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    presetOk &= Picks() == size + (prior ? -1 : 1);
                    task = Toggle(Preference.HideEndTask);
                    task.IsChecked = prior;
                    task.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var appearance = (CheckBox)window.FindName("Appearance");
                    string[] Sizes() => [..new[]{"LightSize","MediumSize","HeavySize"}.Select(n=>((TextBlock)window.FindName(n)).Text)];
                    var withLook = Sizes();
                    appearance.IsChecked = false;
                    appearance.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    presetOk &= !Toggle(Preference.HideEndTask).IsEnabled && !Toggle(Preference.Transparency).IsEnabled;
                    presetOk &= Picks() == Free(PresetSelection.WithoutAppearance(defaults));
                    presetOk &= Sizes().Zip(withLook).All(p=>p.First!=p.Second) && Sizes()[2].StartsWith("28 settings, ",StringComparison.Ordinal);
                    appearance.IsChecked = true;
                    appearance.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    presetOk &= Picks() == size && Sizes().SequenceEqual(withLook);
                    var keep = (Panel)window.FindName("KeepRows");
                    if (keep.Children.OfType<CheckBox>().FirstOrDefault() is { } choice)
                    {
                        var summary = (TextBlock)window.FindName("RemovalSummary");
                        presetOk &= choice.IsChecked == true && summary.Text.Length == 0;
                        choice.IsChecked = false;
                        presetOk &= summary.Text.StartsWith("Will remove ", StringComparison.Ordinal);
                        ((Button)window.FindName("KeepAll")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        presetOk &= choice.IsChecked == true && summary.Text.Length == 0;
                    }
                }
                var items = (ItemsControl)window.FindName("Reviews");
                presetOk &= window.FindName("Advanced")==null && window.FindName("PerformancePage")==null &&
                    window.FindName("BenchmarksPage")==null;
                nav.SelectedItem=window.FindName("ToolkitPage");
                window.UpdateLayout();
                var query = (TextBox)window.FindName("ToolQuery");
                query.Text = "Quad9";
                window.UpdateLayout();
                var drives=(Panel)window.FindName("DriveRows");
                for(int wait=0;wait<100 && drives.Children.Count==0;wait++) await Task.Delay(50);
                presetOk &= drives.Children.Count==DriveOptimizer.Read().Length && ((Button)window.FindName("OptimizeDrives")).IsEnabled==(drives.Children.Count>0 && vm.Tools.Personal) && ((Button)window.FindName("AnalyzeDrives")).IsVisible;
                presetOk &= query.IsVisible && ((Panel)window.FindName("ToolSections")).Children.Count==1;
                foreach (var page in new[] { "DiagnosticsPage","HistoryPage","ReviewPage" })
                {
                    nav.SelectedItem=window.FindName(page);
                    window.UpdateLayout();
                }
                presetOk &= items.Items.Count == vm.Plan.Count(d=>d.Status!=Outcome.Clear);
                vm.ShowClear = true;
                window.UpdateLayout();
                success = presetOk && items.IsVisible && items.Items.Count == vm.Plan.Length && vm.Plan.All(d=>d.Rule.Id!=Probe.Memory); Mark();
                nav.SelectedItem=window.FindName("OptimizePage");
                window.UpdateLayout();
                var actions=(ActionsPanel)window.FindName("Actions");
                int every=48+Annoyance.Items.Length+1,advised=PresetSelection.Recommended.Length+Annoyance.Items.Length+1;
                success &= actions.IsVisible && ((ItemsControl)actions.FindName("Options")).Items.Count==every; Mark();
                var chips=((Panel)actions.FindName("TopicChips")).Children.OfType<RadioButton>().ToArray();
                chips[1].IsChecked=true;
                success &= chips.Length==12 && ((ItemsControl)actions.FindName("Options")).Items.Count==advised && ((FrameworkElement)actions.FindName("Recommended")).IsVisible &&
                    ((ContentControl)actions.FindName("RecommendedAction")).Content is string { Length:>0 };
                chips[2].IsChecked=true;
                success &= ((ItemsControl)actions.FindName("Options")).Items.Count==11 && !((FrameworkElement)actions.FindName("Recommended")).IsVisible;
                chips[0].IsChecked=true;
                window.UpdateLayout();
                success &= ((ItemsControl)actions.FindName("Options")).Items.Count==every; Mark();
                if(Child<CheckBox>((ItemsControl)actions.FindName("Options")) is { IsVisible:true,IsEnabled:true } flip && vm.Tools.Personal && PersonalSettings.IsPortable)
                {
                    // Pressing a switch asks first. It must not look changed before that.
                    var before=flip.IsChecked;
                    flip.IsChecked=before!=true;
                    flip.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    success &= flip.IsChecked==before && ((Button)actions.FindName("ConfirmAction")).IsVisible;
                    ((Button)actions.FindName("CancelAction")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Mark();
                }
                // Opening Settings during a scan must not leave the wait message behind once the scan ends.
                var notice=(TextBlock)actions.FindName("Message");
                nav.SelectedItem=window.FindName("OverviewPage");
                var rescan=vm.Scan();
                nav.SelectedItem=window.FindName("OptimizePage");
                bool waited=notice.Text.StartsWith("Wait for",StringComparison.Ordinal);
                await rescan;
                while(vm.Tools.Busy || vm.Lab.Busy) await Task.Delay(50);
                await Task.Delay(200);
                bool noticeOk=!PersonalSettings.IsPortable || waited &&
                    notice.Text.StartsWith(vm.Tools.Personal ? "Review a choice" : "Wait for",StringComparison.Ordinal);
                if(!noticeOk) Console.WriteLine($"Settings notice stayed: {notice.Text}");
                success &= noticeOk; Mark();
                var impact = (ComboBox)actions.FindName("Impact");
                impact.SelectedIndex = 3;
                success &= ((ItemsControl)actions.FindName("Options")).Items.Count==1; Mark();
                impact.SelectedIndex = 0;
                nav.SelectedItem=window.FindName("InstallPage");
                window.UpdateLayout();
                var catalog=(ItemsControl)actions.FindName("Catalog");
                success &= catalog.IsVisible && catalog.Items.Count==800; Mark();
                var operation=(ComboBox)actions.FindName("Operation");
                success &= ((Button)actions.FindName("AppListsButton")).IsVisible; Mark();
                operation.SelectedIndex=3;
                window.UpdateLayout();
                success &= catalog.Items.Count==356 && !((Button)actions.FindName("ReviewBatch")).IsVisible &&
                    !((Button)actions.FindName("AppListsButton")).IsVisible;
                operation.SelectedIndex=0;
                success &= catalog.Items.Count==800; Mark();
                var categories=(ComboBox)actions.FindName("Category");
                categories.SelectedItem=SoftwareCatalog.OpenSourceCategory;
                window.UpdateLayout();
                success &= catalog.Items.Count==622; Mark();
                categories.SelectedItem="Gaming";
                window.UpdateLayout();
                success &= catalog.Items.Count==SoftwareCatalog.Find("","Gaming").Length; Mark();
                categories.SelectedIndex=0;
                ((TextBox)actions.FindName("Search")).Text="discord";
                window.UpdateLayout();
                success &= catalog.Items.Count>=1; Mark();
                var pick=Child<CheckBox>(catalog)!;
                pick.SetCurrentValue(CheckBox.IsCheckedProperty,true);
                var searchApps=(TextBox)actions.FindName("Search");
                searchApps.Text="Telegram.TelegramDesktop";
                window.UpdateLayout();
                Child<CheckBox>(catalog)!.SetCurrentValue(CheckBox.IsCheckedProperty,true);
                window.UpdateLayout();
                var review=(Button)actions.FindName("ReviewBatch");
                success &= review.IsEnabled && ((TextBlock)actions.FindName("SelectedCount")).Text.StartsWith("2 ",StringComparison.Ordinal); Mark();
                if(vm.Tools.Personal && vm.Ready && vm.Tools.Ready && vm.Lab.Ready)
                {
                    review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var details=((TextBlock)actions.FindName("DetailsText")).Text;
                    success &= details.Contains("Discord.Discord") && details.Contains("Telegram.TelegramDesktop"); Mark();
                    ((Button)actions.FindName("CancelAction")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                ((Button)actions.FindName("ClearBatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                success &= !review.IsEnabled; Mark();
                nav.SelectedItem = window.FindName("DebloatPage");
                window.UpdateLayout();
                var remove = (Button)window.FindName("RemoveOptionalApps");
                success &= remove.IsVisible && vm.Apps.Plan.IsEmpty; Mark();
                if (vm.Apps.Plan.IsEmpty) remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                success &= vm.Apps.Plan.IsEmpty && ((TextBlock)window.FindName("InventoryResult")).Text.Length > 0; Mark();
                vm.Apps.Group = "All entries";
                var apps = (ListBox)window.FindName("Applications");
                var groups = (ComboBox)window.FindName("AppGroup");
                var search = (TextBox)window.FindName("AppQuery");
                success &= apps.IsVisible && apps.Items.Count > 0; Mark();
                var inventory = (TabControl)window.FindName("InventoryPanel");
                inventory.SelectedItem=window.FindName("ShellTab");
                window.UpdateLayout();
                success &= ((StackPanel)window.FindName("StartupRows")).IsVisible; Mark();
                var (startup,_)=PersonalSettings.OtherStartup();
                success &= startup.All(s=>s.Name.Length>0 && !s.Name.Contains('\\')) &&
                    ((StackPanel)window.FindName("StartupRows")).Children.Count==Math.Max(1,PersonalSettings.StartupList().Count()+startup.Length);
                inventory.SelectedIndex = 1;
                window.UpdateLayout();
                var guide = (StackPanel)window.FindName("GuideSteps");
                for(int wait=0;wait<200 && guide.Children.Count==0 && PersonalSettings.IsPortable && vm.Tools.Personal;wait++) await Task.Delay(50);
                success &= guide.IsVisible && guide.Children.Count == (PersonalSettings.IsPortable && vm.Tools.Personal ? Cleanup.Targets.Length : 0) && vm.Apps.Plan.IsEmpty; Mark();
                inventory.SelectedIndex = 0;
                window.UpdateLayout();
                groups.SelectedItem = "Optional";
                window.UpdateLayout();
                success &= apps.Items.Count == vm.Apps.Visible.Count() && vm.Apps.Group == "Optional"; Mark();
                if (apps.Items.Count > 0)
                {
                    var row = (AppRow)apps.Items[0];
                    var container = (ListBoxItem)apps.ItemContainerGenerator.ContainerFromIndex(0);
                    var checkbox = Child<CheckBox>(container) ?? throw new Exception("App checkbox missing");
                    checkbox.SetCurrentValue(CheckBox.IsCheckedProperty, true);
                    window.UpdateLayout();
                    success &= row.Selected && vm.Apps.Plan.Length == 1; Mark();
                    nav.SelectedItem = window.FindName("ReviewPage");
                    window.UpdateLayout();
                    success &= ((ItemsControl)window.FindName("AppPlan")).Items.Count == 1; Mark();
                    vm.Apps.Clear();
                    success &= vm.Apps.Plan.Length == 0; Mark();
                    nav.SelectedItem = window.FindName("DebloatPage");
                }
                groups.SelectedItem = "Desktop";
                search.SetCurrentValue(TextBox.TextProperty, "ZZZ_no_app_matches_this_search_999");
                window.UpdateLayout();
                success &= apps.Items.Count == 0 && vm.Apps.Group == "Desktop"; Mark();
                nav.SelectedItem=window.FindName("CustomPage");
                window.UpdateLayout();
                success &= window.FindName("GamingPage")==null && Within<Border>((DependencyObject)window.FindName("CustomRows")).Count(b=>b.Tag is "Row" && Within<LookPicture>(b).Count()==1)==20; Mark();
                nav.SelectedItem=window.FindName("OptimizePage");
                window.UpdateLayout();
                success &= actions.IsVisible && window.FindName("GameTab")==null && window.FindName("LabHost")==null; Mark();
                var dot=new StateDot { State="On" };
                var green=((System.Windows.Media.SolidColorBrush)dot.Background).Color;
                dot.State="Off";
                var red=((System.Windows.Media.SolidColorBrush)dot.Background).Color;
                dot.State="Default";
                success &= green.G>green.R && red.R>red.G && dot.Background==System.Windows.Media.Brushes.Gray; Mark();
                nav.SelectedItem=window.FindName("InfoPage");
                var driverCount=(TextBlock)window.FindName("DriverCount");
                for(int wait=0;wait<400 && driverCount.Text.StartsWith("Reading",StringComparison.Ordinal);wait++) await Task.Delay(100);
                window.UpdateLayout();
                success &= driverCount.IsVisible && ((ItemsControl)window.FindName("Specs")).Items.Count>0; Mark();
                nav.SelectedItem=window.FindName("DriverPage");
                var driverStatus=(TextBlock)window.FindName("DriverStatus");
                for(int wait=0;wait<450 && driverStatus.Text.StartsWith("Reading",StringComparison.Ordinal);wait++) await Task.Delay(100);
                window.UpdateLayout();
                var driverRows=(ItemsControl)window.FindName("DriverRows");
                success &= driverRows.IsVisible && driverRows.Items.Count>0 && (driverStatus.Text.Contains("press Check Windows Update") || driverStatus.Text.Contains(", checked ")) &&
                    driverRows.Items.Cast<DriverRow>().Any(r=>r.Part==HardwarePart.Processor);
                var queryDevices=(TextBox)window.FindName("DeviceQuery");
                queryDevices.Text="no-match-synthetic-034";
                success &= driverRows.Items.Count==0; Mark();
                queryDevices.Clear();
                success &= driverRows.Items.Count>0; Mark();
                ((Button)window.FindName("OurAppsLink")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.UpdateLayout();
                var ourRows=((StackPanel)window.FindName("OurAppRows")).Children.OfType<Border>().Select(b=>b.Child).OfType<Expander>().ToArray();
                bool ourOk=nav.SelectedItem==window.FindName("OurAppsPage") && ourRows.Length==4 && ourRows.All(r=>r.IsVisible && !r.IsExpanded) &&
                    !((UIElement)window.FindName("OurAppsPage")).IsVisible && !((UIElement)window.FindName("ScanButtons")).IsVisible;
                foreach(var row in ourRows)
                {
                    var details=(StackPanel)row.Content;
                    row.IsExpanded=true;
                    window.UpdateLayout();
                    var buttons=details.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
                    ourOk &= details.IsVisible && buttons.Length==2 && buttons.All(b=>b.IsVisible && b.IsEnabled);
                    row.IsExpanded=false;
                    window.UpdateLayout();
                    ourOk &= !details.IsVisible;
                }
                if(!ourOk) Console.WriteLine("Our apps page check failed");
                success &= ourOk; Mark();
                nav.SelectedItem=window.FindName("TweakPage");
                var tweakQuery=(TextBox)window.FindName("TweakQuery");
                var tweakNotice=(TextBlock)window.FindName("TweakNotice");
                for(int wait=0;wait<300 && tweakNotice.Text.Length==0;wait++) await Task.Delay(100);
                window.UpdateLayout();
                var tweakBoxes=((StackPanel)window.FindName("TweakGroups")).Children.OfType<Border>().ToArray();
                // Rows are made when their group opens.
                foreach(var b in tweakBoxes) ((Expander)b.Child).IsExpanded=true;
                window.UpdateLayout();
                static string TweakId(DependencyObject x)=>System.Windows.Automation.AutomationProperties.GetAutomationId(x);
                var tweakSwitches=tweakBoxes.SelectMany(Within<CheckBox>).ToArray();
                bool tweakOk=tweakSwitches.Length==TweakCatalog.Items.Count(GraphicsCards.Fits) && tweakSwitches.Select(TweakId).Distinct().Count()==tweakSwitches.Length && !((UIElement)window.FindName("TweakBar")).IsVisible &&
                    tweakSwitches.All(s=>{ var item=TweakCatalog.Items.Single(t=>"Tweak"+t.Key==TweakId(s)); return !item.Admin || !s.IsEnabled; }) &&
                    tweakBoxes.SelectMany(Within<Button>).Select(TweakId).Where(x=>x.StartsWith("Once",StringComparison.Ordinal)).Distinct().Count()==OneWay.Items.Length;
                foreach(var b in tweakBoxes) ((Expander)b.Child).IsExpanded=false;
                tweakQuery.Text="memory integrity";
                window.UpdateLayout();
                tweakOk &= tweakBoxes.Count(b=>b.IsVisible)==1 && tweakSwitches.All(s=>s.IsVisible==TweakCatalog.Items.Single(t=>"Tweak"+t.Key==TweakId(s)).Title.Contains("memory integrity",StringComparison.Ordinal));
                tweakQuery.Clear();
                window.UpdateLayout();
                tweakOk &= tweakBoxes.All(b=>b.IsVisible && !((Expander)b.Child).IsExpanded);
                // Home offers the same tweaks as this page, and Choose stages exactly those.
                nav.SelectedItem=window.FindName("OverviewPage");
                var tweakLine=(UIElement)window.FindName("TweakLine");
                var include=(CheckBox)window.FindName("IncludeTweaks");
                if(((Button)window.FindName("LightPreset")).IsEnabled && PersonalSettings.IsPortable && vm.Tools.Personal)
                    foreach(var name in new[]{"LightPreset","MediumPreset","HeavyPreset"})
                    {
                        nav.SelectedItem=window.FindName("OverviewPage");
                        ((Button)window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        for(int wait=0;wait<200 && window.HomeTweakKeys.Length==0;wait++) await Task.Delay(50);
                        ((RadioButton)window.FindName("TweaksPart")).IsChecked=true;
                        window.UpdateLayout();
                        var profile=Enum.Parse<GameProfile>(name.Replace("Preset","",StringComparison.Ordinal));
                        var offered=window.HomeTweakKeys;
                        bool homeOk=tweakLine.IsVisible && !offered.Except(TweakCatalog.Preset(profile)).Any() && offered.All(k=>TweakCatalog.Items.Single(t=>t.Key==k) is { Risk:not "High" } item && (!item.Admin || AdminTweaks.Enabled));
                        // One tick for each tweak. Taking one away leaves the others alone.
                        var ticks=Within<CheckBox>((Panel)window.FindName("TweakPicks")).ToArray();
                        homeOk &= ticks.Length==offered.Length && ticks.All(t=>t.IsChecked==true);
                        if(ticks.FirstOrDefault() is { } one)
                        {
                            one.IsChecked=false;
                            one.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            homeOk &= window.HomeTweakKeys.Length==offered.Length-1;
                            one=Within<CheckBox>((Panel)window.FindName("TweakPicks")).First(t=>t.IsChecked!=true);
                            one.IsChecked=true;
                            one.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            homeOk &= window.HomeTweakKeys.SequenceEqual(offered);
                        }
                        var look=(CheckBox)window.FindName("Appearance");
                        look.IsChecked=false;
                        look.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        homeOk &= window.HomeTweakKeys.All(k=>!TweakCatalog.Items.Single(t=>t.Key==k).Look);
                        look.IsChecked=true;
                        include.IsChecked=false;
                        include.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        homeOk &= window.HomeTweakKeys.Length==0 && tweakLine.IsVisible;
                        include.IsChecked=true;
                        include.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        homeOk &= window.HomeTweakKeys.SequenceEqual(offered);
                        if(!homeOk) Console.WriteLine($"Home tweaks check failed for {name}, {offered.Length} offered");
                        tweakOk &= homeOk;
                    }
                if(!tweakOk) Console.WriteLine("Tweaks page check failed");
                success &= tweakOk; Mark();
                // The search reaches every kind of page, and opening a result changes the page only.
                var find=(TextBox)window.FindName("FindBox");
                var hits=(Panel)window.FindName("SearchRows");
                bool findOk=true;
                foreach(var (text,place,target) in new[]{("sticky keys question","Basic settings","OptimizePage"),("memory integrity","All tweaks","TweakPage"),("hidden files","Look & feel","CustomPage"),("optimize all drives","Tools","ToolkitPage"),("7-Zip","Install apps","InstallPage"),("microphone","Privacy","PrivacyPage")})
                {
                    nav.SelectedItem=window.FindName("OverviewPage");
                    find.Text=text;
                    var row=hits.Children.OfType<Button>().FirstOrDefault(b=>System.Windows.Automation.AutomationProperties.GetName(b).Contains(", "+place,StringComparison.Ordinal));
                    row?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    bool one=row!=null && hits.Children.Count==0 && find.Text.Length==0 && nav.SelectedItem==window.FindName(target);
                    if(!one) Console.WriteLine("Search check failed for "+text);
                    findOk &= one;
                }
                success &= findOk; Mark();
                ((TextBox)window.FindName("TweakQuery")).Clear();
                nav.SelectedItem=window.FindName("RestorePage");
                var restore=(StackPanel)window.FindName("RestoreRows");
                for(int wait=0;wait<200 && restore.Children.Count==0;wait++) await Task.Delay(50);
                window.UpdateLayout();
                success &= restore.IsVisible && restore.Children.Count>0 && vm.Apps.Plan.IsEmpty; Mark();
                var panel=(ToolsPanel)window.FindName("ToolsPanel");
                foreach(var (page,rows,count) in new[]{("Privacy","Preferences",11),("Network","Interfaces",-1),("Health","Findings",10),("Repairs","Plans",4)})
                {
                    nav.SelectedItem=window.FindName(page+"Page");
                    while(vm.Tools.Busy) await Task.Delay(50);
                    window.UpdateLayout();
                    var list=(ItemsControl)panel.FindName(rows);
                    success &= panel.IsVisible && list.IsVisible && list.Items.Count==(count<0?vm.Tools.Adapters.Length:count + (page=="Health" && vm.Tools.Health?.FreePercent < 10 ? 1 : 0)); Mark();
                    if(page=="Network")
                    {
                        var targets=(System.Windows.Controls.Primitives.Selector)panel.FindName("Targets");
                        success &= targets.SelectedIndex==0 && targets.Items.Count==3; Mark();
                        targets.SelectedIndex=1;
                        success &= vm.Tools.Target.Id==Destination.Cloudflare && !vm.Tools.HasReport; Mark();
                        targets.SelectedIndex=0;
                    }
                }
                foreach(var name in new[]{"MediumLook","HeavyLook"})
                    success &= ((CheckBox)window.FindName(name)).IsChecked==((CheckBox)window.FindName("Appearance")).IsChecked;
                var usual=window.ThemeName;
                foreach(var palette in Palette.All)
                {
                    window.UseTheme(palette.Name);
                    success &= window.ThemeName==palette.Name && palette.Colors().All(c=>window.Resources[c.Key] is System.Windows.Media.SolidColorBrush b && b.Color==(System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c.Color));
                }
                Mark();
                foreach(var light in new[]{true,false})
                {
                    window.UseTheme(light ? "Daylight" : "OLED black");
                    window.Width=light?840:1280;
                    window.Height=light?560:820;
                    window.UpdateLayout();
                    success &= ((System.Windows.Media.SolidColorBrush)window.Resources["Canvas"]).Color == (light ? System.Windows.Media.Color.FromRgb(243,246,249) : System.Windows.Media.Colors.Black); Mark();
                    success &= panel.IsVisible && panel.ActualWidth>400 && panel.ActualHeight>200; Mark();
                }
                window.UseTheme(usual);
                await vm.Scan();
                success &= vm.Ready && vm.Tools.Health==null && vm.Lab.Hardware==null && vm.Plan.Length>0; Mark();
                window.Close();
            }));
            app.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(200)) && success;
    }

    static IEnumerable<T> Within<T>(DependencyObject root) where T : DependencyObject =>
        LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().SelectMany(x=>x is T item ? Within<T>(x).Prepend(item) : Within<T>(x));

    static T? Child<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T item) return item;
            if (Child<T>(child) is { } nested) return nested;
        }
        return null;
    }
}
