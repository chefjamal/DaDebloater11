using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace LabProbe;

// Standalone, interactive, limited-token test client. No command, path or URL input.
internal static class Program
{
    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IApplicationActivationManager
    {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id,
            [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out int pid);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetPackageFullName(IntPtr process, ref uint length, StringBuilder name);

    [MTAThread]
    private static int Main(string[] args)
    {
        int step = 1;
        try
        {
            using var user = WindowsIdentity.GetCurrent();
            using var self = Process.GetCurrentProcess();
            if (args.Length != 2 || user.User?.Value != args[1] || self.SessionId == 0 ||
                new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator)) return step;
            var match = Regex.Match(args[0], @"\ADaDebloater11\.Lab_[0-9]+\.[0-9]+\.[0-9]+\.[01]_x64__([a-z0-9]{13})\z");
            if (!match.Success) return step;
            step = 2;
            var type = Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"), true)!;
            var manager = (IApplicationActivationManager)Activator.CreateInstance(type)!;
            manager.ActivateApplication($"DaDebloater11.Lab_{match.Groups[1].Value}!Desktop", "", 0, out int pid);
            step = 3;
            using var app = Process.GetProcessById(pid);
            uint size = 256;
            var name = new StringBuilder((int)size);
            if (app.SessionId != self.SessionId || app.ProcessName != "DaDebloater11" ||
                GetPackageFullName(app.Handle, ref size, name) != 0 || name.ToString() != args[0]) return step;
            step = 4;
            if (!SpinWait.SpinUntil(() => {
                app.Refresh();
                return app.MainWindowHandle != IntPtr.Zero && app.MainWindowTitle == "DaDebloater11" && app.Responding;
            }, 30000)) return step;
            var window = AutomationElement.FromHandle(app.MainWindowHandle);
            if (window.Current.ProcessId != pid) return step;
            step = 5;
            var nav = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "Nav"));
            foreach (var page in new[] { "Gaming", "Overview" })
            {
                var target = nav.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
                    new PropertyCondition(AutomationElement.NameProperty, page)));
                var item = (SelectionItemPattern)target.GetCurrentPattern(SelectionItemPattern.Pattern);
                if (item.Current.IsSelected) return step;
                item.Select();
                if (!SpinWait.SpinUntil(() => item.Current.IsSelected && app.Responding, 5000)) return step;
                step++;
            }
            if (!app.CloseMainWindow() || !app.WaitForExit(15000) || app.ExitCode != 0) return step;
            return 7100; // Distinct from a task that has never run or an ordinary zero exit.
        }
        catch (Exception) { return step; }
    }
}
