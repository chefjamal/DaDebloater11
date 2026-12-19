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
                var items = (ItemsControl)window.FindName("Reviews");
                var toggle = (CheckBox)window.FindName("Advanced");
                foreach (var index in new[] { 2, 3, 1 })
                {
                    nav.SelectedIndex = index;
                    window.UpdateLayout();
                }
                toggle.IsChecked = true;
                window.UpdateLayout();
                success = items.IsVisible && items.Items.Count == 4 && vm.Expert;
                toggle.IsChecked = false;
                window.UpdateLayout();
                success &= items.Items.Count == 3 && !vm.Expert;
                nav.SelectedItem = window.FindName("DebloatPage");
                window.UpdateLayout();
                var apps = (ListBox)window.FindName("Applications");
                var groups = (ComboBox)window.FindName("AppGroup");
                var search = (TextBox)window.FindName("AppQuery");
                success &= apps.IsVisible && apps.Items.Count > 0;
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
                window.Close();
            }));
            app.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(60)) && success;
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
