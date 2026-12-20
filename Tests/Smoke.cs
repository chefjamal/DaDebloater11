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
                var presetRows = (ItemsControl)window.FindName("PresetChanges");
                bool presetOk = true;
                foreach (var (name,size) in new[] { ("LightPreset",3),("MediumPreset",8),("HeavyPreset",18) })
                {
                    var button = (Button)window.FindName(name);
                    if (!button.IsEnabled) break; // an existing recovery record takes priority
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    presetOk &= presetRows.Items.Count == size;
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
                var toggle = (CheckBox)window.FindName("Advanced");
                foreach (var index in new[] { 2, 3, 1 })
                {
                    nav.SelectedIndex = index;
                    window.UpdateLayout();
                }
                presetOk &= items.Items.Count == vm.Plan.Count(d=>d.Status!=Outcome.Clear);
                vm.ShowClear = true;
                toggle.IsChecked = true;
                window.UpdateLayout();
                success = presetOk && items.IsVisible && items.Items.Count == 4 && vm.Expert;
                toggle.IsChecked = false;
                window.UpdateLayout();
                success &= items.Items.Count == 3 && !vm.Expert;
                nav.SelectedItem=window.FindName("OptimizePage");
                window.UpdateLayout();
                var actions=(ActionsPanel)window.FindName("Actions");
                success &= actions.IsVisible && ((ItemsControl)actions.FindName("Options")).Items.Count==19;
                var impact = (ComboBox)actions.FindName("Impact");
                impact.SelectedIndex = 3;
                success &= ((ItemsControl)actions.FindName("Options")).Items.Count==1;
                impact.SelectedIndex = 0;
                nav.SelectedItem=window.FindName("InstallPage");
                window.UpdateLayout();
                var catalog=(ItemsControl)actions.FindName("Catalog");
                success &= catalog.IsVisible && catalog.Items.Count==258;
                var categories=(ComboBox)actions.FindName("Category");
                categories.SelectedItem="Gaming";
                window.UpdateLayout();
                success &= catalog.Items.Count==26;
                categories.SelectedIndex=0;
                ((TextBox)actions.FindName("Search")).Text="discord";
                window.UpdateLayout();
                success &= catalog.Items.Count==1;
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
                var apps = (ListBox)window.FindName("Applications");
                var groups = (ComboBox)window.FindName("AppGroup");
                var search = (TextBox)window.FindName("AppQuery");
                success &= apps.IsVisible && apps.Items.Count > 0;
                var inventory = (TabControl)window.FindName("InventoryPanel");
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
                    nav.SelectedIndex = 1;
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
                nav.SelectedItem=window.FindName("PerformancePage");
                window.UpdateLayout();
                var lab=(PerformancePanel)window.FindName("LabPanel");
                var results=(ItemsControl)lab.FindName("Results");
                success &= lab.IsVisible && results.Items.Count==8;
                await vm.Lab.Measure();
                window.UpdateLayout();
                success &= vm.Lab.HasSamples && vm.Lab.CpuTrace.Length==10;
                nav.SelectedItem=window.FindName("BenchmarksPage");
                window.UpdateLayout();
                success &= results.Items.Count==10;
                await vm.Lab.Import(BenchmarkTests.Fixture());
                window.UpdateLayout();
                success &= vm.Lab.HasFrames && vm.Lab.Peaks.Length==120;
                nav.SelectedItem=window.FindName("GamingPage");
                while(vm.Lab.Busy) await Task.Delay(50);
                window.UpdateLayout();
                success &= vm.Lab.Hardware!=null && vm.Lab.Advice.Any();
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
