using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace LabProbe;

internal static class PreferenceProbe
{
    [DllImport("user32.dll", EntryPoint="SystemParametersInfoW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool Query(uint action,uint unused,out int value,uint flags);

    private static int Read(int index)
    {
        string? name = index switch { 0=>"ShowTaskViewButton",4=>"TaskbarAl",5=>"TaskbarFlashing",6=>"TaskbarSd",_=>null };
        if (name != null)
        {
            using var explorer = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced");
            if (explorer == null) throw new InvalidOperationException();
            return explorer.GetValue(name) switch
            {
                null => -1, 0 => 0, 1 => 1, _ => throw new InvalidOperationException()
            };
        }
        uint action = index switch { 1=>0x1002,2=>0x1004,3=>0x1006,7=>0x1016,8=>0x1042,9=>0x26,_=>throw new InvalidOperationException() };
        if (!Query(action,0,out int value,0)) throw new InvalidOperationException();
        return value == 0 ? 0 : 1;
    }

    internal static void Press(AutomationElement window,string id,string? expected = null)
    {
        var condition = new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
            new PropertyCondition(AutomationElement.AutomationIdProperty,id));
        AutomationElement? button = null;
        if (!SpinWait.SpinUntil(() => {
            try
            {
                button = window.FindFirst(TreeScope.Descendants,condition);
                return button?.Current.IsEnabled == true && (expected == null || button.Current.Name == expected);
            }
            catch (ElementNotAvailableException) { return false; }
        }, 30000)) throw new TimeoutException();
        ((InvokePattern)button!.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }

    internal static bool RoundTrip(AutomationElement window,ref int step)
    {
        string[] names = ["TaskView","MenuAnimation","ComboAnimation","SmoothLists",
            "TaskbarCenter","TaskbarFlash","ShowDesktop","Tooltips","ClientAnimations","DragContents"];
        var before = Enumerable.Range(0,names.Length).Select(Read).ToArray();
        for (int i=0;i<names.Length;i++)
        {
            step = 20 + i*10;
            Press(window,names[i]+"Change");
            step++;
            Press(window,"ConfirmAction","Apply change");
            step++;
            if (!SpinWait.SpinUntil(() => Read(i) == (before[i] == 0 ? 1 : 0),15000)) return false;
            step++;
            Press(window,names[i]+"Undo","Undo…");
            step++;
            Press(window,"ConfirmAction","Confirm undo");
            step++;
            if (!SpinWait.SpinUntil(() => Read(i) == before[i],15000)) return false;
            step++;
            // Reopening the preview after undo proves no outstanding record remains.
            Press(window,names[i]+"Change");
            Press(window,"CancelAction","Cancel");
            if (!before.SequenceEqual(Enumerable.Range(0,names.Length).Select(Read))) return false;
        }
        return true;
    }

    internal static bool Gaming(AutomationElement window, ref int step)
    {
        static int[] Snapshot()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar");
            int mode = key?.GetValue("AutoGameModeEnabled") switch
            {
                null => -1, 0 => 0, 1 => 1, _ => throw new InvalidOperationException()
            };
            return [.. Enumerable.Range(0,10).Select(Read), mode];
        }
        static bool Saved()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\DaDebloater11\UserUndo");
            return key?.GetValue("Gaming.v1") != null;
        }
        bool Count(string expected) => SpinWait.SpinUntil(() =>
            window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty,
                "TrialCount"))?.Current.Name.EndsWith(expected, StringComparison.Ordinal) == true, 30000);

        step = 130;
        var original = Snapshot();
        if (Saved()) return false;
        foreach (bool focus in new[] { true, false })
        {
            step = focus ? 131 : 141;
            Press(window, focus ? "FocusProfile" : "MotionProfile");
            var expected = (int[])original.Clone();
            expected[10] = 1;
            foreach (int i in focus ? new[] { 5,6 } : new[] { 1,2,8 }) expected[i] = 0;
            if (expected.SequenceEqual(original)) return false;
            step++;
            if (focus)
            {
                Press(window,"TrialSample","Sample before");
                if (!Count("Before 1   /   After 0")) return false;
            }
            step++;
            Press(window,"ReviewProfile","Review changes");
            Press(window,"ConfirmProfile","Apply profile");
            step++;
            if (!SpinWait.SpinUntil(() => Saved() && expected.SequenceEqual(Snapshot()), 30000)) return false;
            step++;
            if (focus)
            {
                Press(window,"TrialSample","Sample after");
                if (!Count("Before 1   /   After 1")) return false;
            }
            step++;
            Press(window,"ReviewProfile","Review undo");
            Press(window,"ConfirmProfile","Confirm undo");
            step++;
            if (!SpinWait.SpinUntil(() => !Saved() && original.SequenceEqual(Snapshot()), 30000)) return false;
        }
        return true;
    }

    internal static bool CancelInstall(AutomationElement window)
    {
        var search = window.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"Search"));
        ((ValuePattern)search.GetCurrentPattern(ValuePattern.Pattern)).SetValue("Discord.Discord");
        Press(window,"InstallDiscord.Discord");
        if (!SpinWait.SpinUntil(() => window.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty,"ConfirmAction"))?.Current.Name == "Download and install",5000))
            return false;
        Press(window,"CancelAction","Cancel");
        return true;
    }
}
