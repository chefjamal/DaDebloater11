using System.Diagnostics;
using System.IO;
using System.Text.Json;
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
            if (args.Length is not (2 or 3) || user.User?.Value != args[1] || self.SessionId == 0 && args[0] is not ("AdminHard" or "AdminLoop" or "AdminRecover") || // Repeated power cuts run without a signed-in desktop.

                new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator)!=args[0].StartsWith("Admin",StringComparison.Ordinal)) return step;
            if (args.Length == 3 && args[0] is "TweakApply" or "TweakCheck" or "TweakDone" or "AdminApply" or "AdminCheck" or "AdminDone" or "TweakOnce" or "AdminOnce" or "TweakFinal" or "AdminFinal" or "TweakBulk" or "AdminBulk" or "AdminFeatures" or
                "TweakChaos" or "AdminChaos" or "TweakChaosBase" or "AdminChaosBase" or "TweakChaosWideBase" or "AdminChaosWideBase" or "TweakDay" or "TweakOpen" or "TweakUse" or "AdminUse" or "TweakMix" or "AdminMix" or "TweakMixKeep" or "AdminMixKeep" or "TweakChaosWide" or "AdminChaosWide" or "TweakChaosEnd" or "AdminChaosEnd" or "TweakChaosDone" or "TweakAll" or "AdminAll" or "AdminStrip" or "TweakHarm" or "AdminHarm" or "TweakLevel" or "AdminLevel" or "TweakIdle" or "TweakHold" or "AdminHold" or "TweakKeep" or "AdminKeep" or "TweakHard" or "AdminHard" or "TweakLoop" or "AdminLoop" or "TweakRecover" or "AdminRecover" or
                "SetupPages" or "SetupAsk" or "AdminHelp" or "AdminSetup" or "SetupLeave" or "SetupAfter" or "AdminSetupEnd" or "SetupKill" or "SetupLoop" or "SetupRecover" or "AdminServe" or "SetupUpdate")
                return SoftwareProbe.Run(args[0],args[2]);
            if (args.Length == 3 && args[0] is "Code" or "Telegram" or "Catalog" or "Batch" or "Before30" or "After30" or "Final30" or "Crash30" or "Loop30" or "Recover30" or "Network30" or "Drivers34")
                return SoftwareProbe.Run(args[0],args[2]);
            bool gaming = args.Length == 3 && args[2] == "gaming";
            bool preferences = gaming || args.Length == 3 && args[2] == "preferences";
            bool export = args.Length == 3 && !preferences;
            if (export && !Regex.IsMatch(args[2], @"\A[0-9a-f]{32}\z")) return step;
            var match = Regex.Match(args[0], @"\ADaDebloater11\.Lab_[0-9]+\.[0-9]+\.[0-9]+\.[01]_x64__([a-z0-9]{13})\z");
            if (!match.Success) return step;
            step = 2;
            int pid;
            string portable = Path.Combine(AppContext.BaseDirectory,"Portable","DaDebloater11.exe");
            if (preferences)
            {
                using var launched = Process.Start(new ProcessStartInfo(portable) {
                    UseShellExecute=false, WorkingDirectory=Path.GetDirectoryName(portable)!
                }) ?? throw new IOException();
                pid = launched.Id;
            }
            else
            {
                var type = Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"), true)!;
                var manager = (IApplicationActivationManager)Activator.CreateInstance(type)!;
                manager.ActivateApplication($"DaDebloater11.Lab_{match.Groups[1].Value}!Desktop", "", 0, out pid);
            }
            step = 3;
            using var app = Process.GetProcessById(pid);
            uint size = 256;
            var name = new StringBuilder((int)size);
            if (app.SessionId != self.SessionId || app.ProcessName != "DaDebloater11") return step;
            int identity = GetPackageFullName(app.Handle, ref size, name);
            if (preferences ? identity != 15700 || !string.Equals(app.MainModule?.FileName,portable,StringComparison.OrdinalIgnoreCase)
                : identity != 0 || name.ToString() != args[0]) return step;
            step = 4;
            int slow = 0;
            bool Ready() { app.Refresh(); return app.MainWindowHandle != IntPtr.Zero && app.MainWindowTitle == "DaDebloater11" && app.Responding; }
            if (!SpinWait.SpinUntil(Ready, 30000))
            {
                // Slow or broken? A late window is reported with its seconds. One that never comes, or an app that ended, still fails.
                var late = Stopwatch.StartNew();
                if (!SpinWait.SpinUntil(() => app.HasExited || Ready(), 90000) || app.HasExited) return step;
                slow = Math.Min(99, 30 + (int)late.Elapsed.TotalSeconds);
            }
            var window = AutomationElement.FromHandle(app.MainWindowHandle);
            if (window.Current.ProcessId != pid) return step;
            step = 5;
            var nav = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "Nav"));
            // Control names, not visible labels, so page renames never break navigation.
            string[] pages = preferences ? ["OptimizePage","InstallPage","GamingPage","OverviewPage"] :
                export ? ["PerformancePage","GamingPage","OverviewPage"] : ["BackgroundPage","InstallPage","OverviewPage"];
            foreach (var page in pages)
            {
                var target = nav.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
                    new PropertyCondition(AutomationElement.AutomationIdProperty, page)));
                var item = (SelectionItemPattern)target.GetCurrentPattern(SelectionItemPattern.Pattern);
                if (item.Current.IsSelected) return step;
                item.Select();
                bool Shown() { app.Refresh(); return app.Responding && item.Current.IsSelected; }
                if (!SpinWait.SpinUntil(Shown, 20000))
                {
                    // A slow page is reported with its seconds and the check goes on. 6900 and up: the page never came. The last digit is the page.
                    var late = Stopwatch.StartNew();
                    bool came = SpinWait.SpinUntil(() => app.HasExited || Shown(), 90000) && !app.HasExited;
                    slow = Math.Max(slow, Math.Min(99, 20 + (int)late.Elapsed.TotalSeconds));
                    if (!came) return (app.HasExited ? 6900 : app.Responding ? 6910 : 6920) + step - 5;
                }
                if (page == "OptimizePage")
                {
                    if (!PreferenceProbe.RoundTrip(window,ref step)) return step;
                    step = 5;
                }
                else if (page == "InstallPage" && preferences)
                {
                    step = 120;
                    if (!PreferenceProbe.CancelInstall(window)) return step;
                    step = 5;
                }
                else if (page == "GamingPage" && gaming)
                {
                    if (!PreferenceProbe.Gaming(window, ref step)) return step;
                    step = 5;
                }
                else if (page == "PerformancePage")
                {
                    if (!ExportSample(window, ref step)) return step;
                    step = 5;
                }
                else step++;
            }
            if (!app.CloseMainWindow() || !app.WaitForExit(15000) || app.ExitCode != 0) return step;
            return gaming ? 7111 : preferences ? 7109 : slow > 0 ? 7200 + slow : 7100; // Separate receipt for a verified preference round trip.
        }
        // The kind of error, kept short. 6800 and up: the window or a page was not there, 6810: Windows refused, 6820: anything else.
        catch (Exception ex) when (step is >= 5 and <= 8) { return (ex is ElementNotAvailableException or NullReferenceException ? 6800 : ex is InvalidOperationException or ElementNotEnabledException ? 6810 : 6820) + step - 5; }
        catch (Exception) { return step; }
    }

    private static bool ExportSample(AutomationElement window, ref int step)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] Reports() => Directory.GetFiles(profile, "DaDebloater11-report-*.json");
        if (Reports().Length != 0) return false;
        AutomationElement Button(string caption) => window.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
            new PropertyCondition(AutomationElement.NameProperty, caption)));
        static void Click(AutomationElement button) =>
            ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        step = 10;
        if (!SpinWait.SpinUntil(() => Button("Measure")?.Current.IsEnabled == true, 45000)) return false;
        Click(Button("Measure"));
        step = 11;
        if (!SpinWait.SpinUntil(() => Button("Save to profile")?.Current.IsEnabled == true, 35000)) return false;
        Click(Button("Save to profile"));
        step = 12;
        if (!SpinWait.SpinUntil(() => Reports().Length == 1, 20000)) return false;
        var path = Reports().Single();
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return false;
        step = 13;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                using var input = File.OpenRead(path);
                if (input.Length is <= 0 or > 4194304) return false;
                using var json = JsonDocument.Parse(input);
                var runs = json.RootElement.GetProperty("SystemRuns");
                return json.RootElement.GetProperty("Schema").GetInt32() == 1 && runs.GetArrayLength() == 1 &&
                    runs[0].GetProperty("Data").GetProperty("Readings").GetArrayLength() == 10;
            }
            catch (IOException) { Thread.Sleep(100); }
        }
        return false;
    }
}
