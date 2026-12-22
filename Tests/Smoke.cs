using DaDebloater11;
using System.Windows;
using System.Windows.Controls;

static class Smoke
{
    public static bool Run()
    {
        bool success = false;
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
                bool liveOk=live.IsChecked==false && !((FrameworkElement)window.FindName("LiveArea")).IsVisible;
                live.IsChecked=true;
                live.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ((Expander)window.FindName("RunningList")).IsExpanded=true;
                await Task.Delay(2600);
                window.UpdateLayout();
                liveOk &= ((ItemsControl)window.FindName("ProcessRows")).Items.Count>0 &&
                    ((TextBlock)window.FindName("RamValue")).Text.Contains("GiB") &&
                    ((TextBlock)window.FindName("CpuValue")).Text!="Measuring…";
                nav.SelectedItem=window.FindName("BackgroundPage");
                window.UpdateLayout();
                liveOk &= ((FrameworkElement)window.FindName("BackgroundTools")).IsVisible &&
                    !((FrameworkElement)window.FindName("PresetBody")).IsVisible;
                nav.SelectedItem=window.FindName("OverviewPage");
                window.UpdateLayout();
                liveOk &= ((Button)window.FindName("SetupButton")).IsVisible;
                live.IsChecked=false;
                live.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                liveOk &= ((ItemsControl)window.FindName("ProcessRows")).Items.Count==0;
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
                foreach (var (name,size) in new[] { ("LightPreset",6),("MediumPreset",16),("HeavyPreset",33) })
                {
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
                    appearance.IsChecked = false;
                    appearance.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    presetOk &= !Toggle(Preference.HideEndTask).IsEnabled && !Toggle(Preference.Transparency).IsEnabled;
                    presetOk &= Picks() == (size == 6 ? 6 : size == 16 ? 15 : 17);
                    appearance.IsChecked = true;
                    appearance.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    presetOk &= Picks() == size;
                    var keep = (StackPanel)window.FindName("KeepRows");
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
                presetOk &= query.IsVisible && ((StackPanel)window.FindName("ToolSections")).Children.Count==1;
                foreach (var page in new[] { "DiagnosticsPage","HistoryPage","ReviewPage" })
                {
                    nav.SelectedItem=window.FindName(page);
                    window.UpdateLayout();
                }
                presetOk &= items.Items.Count == vm.Plan.Count(d=>d.Status!=Outcome.Clear);
                vm.ShowClear = true;
                window.UpdateLayout();
                success = presetOk && items.IsVisible && items.Items.Count == vm.Plan.Length && vm.Plan.All(d=>d.Rule.Id!=Probe.Memory);
                nav.SelectedItem=window.FindName("OptimizePage");
                window.UpdateLayout();
                var actions=(ActionsPanel)window.FindName("Actions");
                success &= actions.IsVisible && ((ItemsControl)actions.FindName("Options")).Items.Count==30;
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
                success &= noticeOk;
                var impact = (ComboBox)actions.FindName("Impact");
                impact.SelectedIndex = 3;
                success &= ((ItemsControl)actions.FindName("Options")).Items.Count==1;
                impact.SelectedIndex = 0;
                nav.SelectedItem=window.FindName("InstallPage");
                window.UpdateLayout();
                var catalog=(ItemsControl)actions.FindName("Catalog");
                success &= catalog.IsVisible && catalog.Items.Count==800;
                var operation=(ComboBox)actions.FindName("Operation");
                success &= ((Button)actions.FindName("AppListsButton")).IsVisible;
                operation.SelectedIndex=3;
                window.UpdateLayout();
                success &= catalog.Items.Count==356 && !((Button)actions.FindName("ReviewBatch")).IsVisible &&
                    !((Button)actions.FindName("AppListsButton")).IsVisible;
                operation.SelectedIndex=0;
                success &= catalog.Items.Count==800;
                var categories=(ComboBox)actions.FindName("Category");
                categories.SelectedItem=SoftwareCatalog.OpenSourceCategory;
                window.UpdateLayout();
                success &= catalog.Items.Count==622;
                categories.SelectedItem="Gaming";
                window.UpdateLayout();
                success &= catalog.Items.Count==SoftwareCatalog.Find("","Gaming").Length;
                categories.SelectedIndex=0;
                ((TextBox)actions.FindName("Search")).Text="discord";
                window.UpdateLayout();
                success &= catalog.Items.Count>=1;
                var pick=Child<CheckBox>(catalog)!;
                pick.SetCurrentValue(CheckBox.IsCheckedProperty,true);
                var searchApps=(TextBox)actions.FindName("Search");
                searchApps.Text="Telegram.TelegramDesktop";
                window.UpdateLayout();
                Child<CheckBox>(catalog)!.SetCurrentValue(CheckBox.IsCheckedProperty,true);
                window.UpdateLayout();
                var review=(Button)actions.FindName("ReviewBatch");
                success &= review.IsEnabled && ((TextBlock)actions.FindName("SelectedCount")).Text.StartsWith("2 ",StringComparison.Ordinal);
                if(vm.Tools.Personal && vm.Ready && vm.Tools.Ready && vm.Lab.Ready)
                {
                    review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var details=((TextBlock)actions.FindName("DetailsText")).Text;
                    success &= details.Contains("Discord.Discord") && details.Contains("Telegram.TelegramDesktop");
                    ((Button)actions.FindName("CancelAction")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                ((Button)actions.FindName("ClearBatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                success &= !review.IsEnabled;
                nav.SelectedItem = window.FindName("DebloatPage");
                window.UpdateLayout();
                var remove = (Button)window.FindName("RemoveOptionalApps");
                success &= remove.IsVisible && vm.Apps.Plan.IsEmpty;
                if (vm.Apps.Plan.IsEmpty) remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                success &= vm.Apps.Plan.IsEmpty && ((TextBlock)window.FindName("InventoryResult")).Text.Length > 0;
                vm.Apps.Group = "All entries";
                var apps = (ListBox)window.FindName("Applications");
                var groups = (ComboBox)window.FindName("AppGroup");
                var search = (TextBox)window.FindName("AppQuery");
                success &= apps.IsVisible && apps.Items.Count > 0;
                var inventory = (TabControl)window.FindName("InventoryPanel");
                inventory.SelectedItem=window.FindName("ShellTab");
                window.UpdateLayout();
                success &= ((StackPanel)window.FindName("StartupRows")).IsVisible;
                inventory.SelectedIndex = 1;
                window.UpdateLayout();
                var guide = (ItemsControl)window.FindName("GuideSteps");
                success &= guide.IsVisible && guide.Items.Count == 10;
                ((ComboBox)window.FindName("SectionPicker")).SelectedIndex = 3;
                window.UpdateLayout();
                success &= guide.Items.Count == 2 && vm.Apps.Plan.IsEmpty;
                inventory.SelectedIndex = 0;
                window.UpdateLayout();
                groups.SelectedItem = "Optional";
                window.UpdateLayout();
                success &= apps.Items.Count == vm.Apps.Visible.Count() && vm.Apps.Group == "Optional";
                if (apps.Items.Count > 0)
                {
                    var row = (AppRow)apps.Items[0];
                    var container = (ListBoxItem)apps.ItemContainerGenerator.ContainerFromIndex(0);
                    var checkbox = Child<CheckBox>(container) ?? throw new Exception("App checkbox missing");
                    checkbox.SetCurrentValue(CheckBox.IsCheckedProperty, true);
                    window.UpdateLayout();
                    success &= row.Selected && vm.Apps.Plan.Length == 1;
                    nav.SelectedItem = window.FindName("ReviewPage");
                    window.UpdateLayout();
                    success &= ((ItemsControl)window.FindName("AppPlan")).Items.Count == 1;
                    vm.Apps.Clear();
                    success &= vm.Apps.Plan.Length == 0;
                    nav.SelectedItem = window.FindName("DebloatPage");
                }
                groups.SelectedItem = "Desktop";
                search.SetCurrentValue(TextBox.TextProperty, "ZZZ_no_app_matches_this_search_999");
                window.UpdateLayout();
                success &= apps.Items.Count == 0 && vm.Apps.Group == "Desktop";
                nav.SelectedItem=window.FindName("CustomPage");
                window.UpdateLayout();
                success &= window.FindName("GamingPage")==null && ((System.Windows.Controls.Primitives.UniformGrid)window.FindName("CustomRows")).Children.Count>=24;
                nav.SelectedItem=window.FindName("OptimizePage");
                window.UpdateLayout();
                success &= actions.IsVisible && window.FindName("GameTab")==null && window.FindName("LabHost")==null;
                var dot=new StateDot { State="On" };
                var green=((System.Windows.Media.SolidColorBrush)dot.Background).Color;
                dot.State="Off";
                var red=((System.Windows.Media.SolidColorBrush)dot.Background).Color;
                dot.State="Default";
                success &= green.G>green.R && red.R>red.G && dot.Background==System.Windows.Media.Brushes.Gray;
                nav.SelectedItem=window.FindName("InfoPage");
                var driverCount=(TextBlock)window.FindName("DriverCount");
                for(int wait=0;wait<400 && driverCount.Text.StartsWith("Reading",StringComparison.Ordinal);wait++) await Task.Delay(100);
                window.UpdateLayout();
                success &= driverCount.IsVisible && ((ItemsControl)window.FindName("Specs")).Items.Count>0;
                nav.SelectedItem=window.FindName("DriverPage");
                var driverStatus=(TextBlock)window.FindName("DriverStatus");
                for(int wait=0;wait<450 && driverStatus.Text.StartsWith("Reading",StringComparison.Ordinal);wait++) await Task.Delay(100);
                window.UpdateLayout();
                var driverRows=(ItemsControl)window.FindName("DriverRows");
                success &= driverRows.IsVisible && driverRows.Items.Count>0 && driverStatus.Text.Contains("not checked yet") &&
                    driverRows.Items.Cast<DriverRow>().Any(r=>r.Part==HardwarePart.Processor);
                var queryDevices=(TextBox)window.FindName("DeviceQuery");
                queryDevices.Text="no-match-synthetic-034";
                success &= driverRows.Items.Count==0;
                queryDevices.Clear();
                success &= driverRows.Items.Count>0;
                ((Button)window.FindName("OurAppsLink")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.UpdateLayout();
                var ourRows=((StackPanel)window.FindName("OurAppRows")).Children.OfType<Border>().Select(b=>b.Child).OfType<Expander>().ToArray();
                bool ourOk=nav.SelectedItem==window.FindName("OurAppsPage") && ourRows.Length==3 && ourRows.All(r=>r.IsVisible && !r.IsExpanded) &&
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
                success &= ourOk;
                var panel=(ToolsPanel)window.FindName("ToolsPanel");
                foreach(var (page,rows,count) in new[]{("Privacy","Preferences",11),("Network","Interfaces",-1),("Health","Findings",10),("Repairs","Plans",4)})
                {
                    nav.SelectedItem=window.FindName(page+"Page");
                    while(vm.Tools.Busy) await Task.Delay(50);
                    window.UpdateLayout();
                    var list=(ItemsControl)panel.FindName(rows);
                    success &= panel.IsVisible && list.IsVisible && list.Items.Count==(count<0?vm.Tools.Adapters.Length:count + (page=="Health" && vm.Tools.Health?.FreePercent < 10 ? 1 : 0));
                    if(page=="Network")
                    {
                        var targets=(ComboBox)panel.FindName("Targets");
                        success &= targets.SelectedIndex==0 && targets.Items.Count==3;
                        targets.SelectedIndex=1;
                        success &= vm.Tools.Target.Id==Destination.Cloudflare && !vm.Tools.HasReport;
                        targets.SelectedIndex=0;
                    }
                }
                var theme=(CheckBox)window.FindName("ThemeSwitch");
                foreach(var light in new[]{true,false})
                {
                    theme.IsChecked=light;
                    theme.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.Width=light?840:1280;
                    window.Height=light?560:820;
                    window.UpdateLayout();
                    success &= ((System.Windows.Media.SolidColorBrush)window.Resources["Canvas"]).Color == (light ? System.Windows.Media.Color.FromRgb(243,246,249) : System.Windows.Media.Colors.Black);
                    success &= panel.IsVisible && panel.ActualWidth>400 && panel.ActualHeight>200;
                }
                await vm.Scan();
                success &= vm.Ready && vm.Tools.Health==null && vm.Lab.Hardware==null && vm.Plan.Length>0;
                window.Close();
            }));
            app.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(200)) && success;
    }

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
