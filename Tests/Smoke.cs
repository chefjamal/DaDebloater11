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
            EventManager.RegisterClassHandler(typeof(MainWindow), FrameworkElement.LoadedEvent, new RoutedEventHandler(async (sender,_) =>
            {
                var window = (MainWindow)sender;
                await Task.Yield();
                var vm = (Dashboard)window.DataContext;
                while (vm.Busy) await Task.Delay(50);
                var nav = (ListBox)window.FindName("Nav");
                var items = (ItemsControl)window.FindName("Reviews");
                var toggle = (CheckBox)window.FindName("Advanced");
                foreach (var index in new[] {2,3,1})
                {
                    nav.SelectedIndex=index;
                    window.UpdateLayout();
                }
                toggle.IsChecked=true;
                window.UpdateLayout();
                success = items.IsVisible && items.Items.Count==4 && vm.Expert;
                toggle.IsChecked=false;
                window.UpdateLayout();
                success &= items.Items.Count==3 && !vm.Expert;
                window.Close();
            }));
            app.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(60)) && success;
    }
}
