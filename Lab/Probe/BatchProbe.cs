using DaDebloater11;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows.Automation;

namespace LabProbe;

internal static class BatchProbe
{
    sealed record Fixture(string Id,string Display,string Binary)
    {
        internal bool Registered()
        {
            using var root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
            if (root == null) return false;
            foreach (string key in root.GetSubKeyNames())
            {
                using var item = root.OpenSubKey(key);
                if (item?.GetValue("DisplayName") is string name && name.StartsWith(Display,StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        internal bool Absent => !File.Exists(Binary) && !Registered();
        internal bool Present => File.Exists(Binary) && Registered();
    }

    internal static int Run()
    {
        Fixture[] fixtures = [
            new("Microsoft.VisualStudioCode","Microsoft Visual Studio Code",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Microsoft VS Code\Code.exe")),
            new("Telegram.TelegramDesktop","Telegram Desktop",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Telegram Desktop\Telegram.exe"))
        ];
        int step = 301;
        try
        {
            if (!fixtures.All(f=>f.Absent)) return step;
            string folder = Path.Combine(AppContext.BaseDirectory,"Portable");
            string file = Path.Combine(folder,"DaDebloater11.exe");
            using var app = Process.Start(new ProcessStartInfo(file) { UseShellExecute=false, WorkingDirectory=folder })
                ?? throw new IOException();
            step = 302;
            if (!SpinWait.SpinUntil(()=>{ app.Refresh(); return app.MainWindowHandle != IntPtr.Zero && app.Responding; },30000) ||
                !string.Equals(app.MainModule?.FileName,file,StringComparison.OrdinalIgnoreCase)) return step;
            var window = AutomationElement.FromHandle(app.MainWindowHandle);
            if (window.Current.ProcessId != app.Id) return step;
            AutomationElement? Find(string id) => window.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,id));
            AutomationElement Wait(string id,int seconds=45)
            {
                AutomationElement? element=null;
                if (!SpinWait.SpinUntil(()=> {
                    try { element = Find(id); return element?.Current.IsEnabled == true; }
                    catch (ElementNotAvailableException) { return false; }
                },seconds*1000)) throw new TimeoutException();
                return element!;
            }
            step = 303;
            var page = Wait("InstallPage");
            ((SelectionItemPattern)page.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
            foreach (var f in fixtures)
            {
                step++;
                ((ValuePattern)Wait("Search").GetCurrentPattern(ValuePattern.Pattern)).SetValue(f.Id);
                var toggle = (TogglePattern)Wait("Pick"+f.Id).GetCurrentPattern(TogglePattern.Pattern);
                if (toggle.Current.ToggleState != ToggleState.Off) return step;
                toggle.Toggle();
            }
            step = 306;
            PreferenceProbe.Press(window,"ReviewBatch");
            string review = Wait("DetailsText").Current.Name;
            if (!fixtures.All(f=>review.Contains(f.Id,StringComparison.Ordinal))) return step;
            step = 307;
            PreferenceProbe.Press(window,"ConfirmAction","Install 2 apps");
            step = 308;
            Wait("LastBatch",750);
            var outcome = Wait("DetailsText").Current.Name;
            if (!outcome.Contains("Visual Studio Code · Completed")) return 309;
            if (!outcome.Contains("Telegram Desktop · Completed")) return 310;
            if (!fixtures.All(f=>f.Present)) return 311;
            if (!app.CloseMainWindow() || !app.WaitForExit(15000) || app.ExitCode != 0) return 312;
            step = 313;
            foreach (var f in fixtures.Reverse())
            {
                // Use the product's exact user-scope detection and interactive uninstall. The guest operator confirms each uninstaller window.
                var item=SoftwareCatalog.Items.Single(x=>x.Id==f.Id && x.CanRemove);
                if(!f.Present) return step;
                var result=SoftwareInstaller.Install(item,false,PackageOperation.Remove,uninstallApproved:true)
                    .WaitAsync(TimeSpan.FromMinutes(7)).GetAwaiter().GetResult();
                if (result != 0 || !SpinWait.SpinUntil(()=>f.Absent,30000)) return step;
                step++;
            }
            return fixtures.All(f=>f.Absent) ? 7410 : 315;
        }
        catch (Exception) { return step; }
    }
}
