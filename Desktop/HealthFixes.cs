using System.Diagnostics;
using System.IO;

namespace DaDebloater11;

// What to do about each health finding. Text and destinations are fixed here; nothing comes from the reading itself.
public sealed record HealthFix(string Why,string[] Steps,string Open="",string Target="")
{
    public const string Drivers="drivers",Reliability="reliability";

    public static HealthFix? For(string label) => label switch
    {
        "Restart required" => new("Windows has to restart to finish an update or a repair.",
            ["Save your work and close your apps.","Restart from Start › Power. Do not only shut down, because Fast startup can skip this step.","Press Refresh here afterward."]),
        "Low disk space" => new("Windows needs free space for updates and to run smoothly.",
            ["Empty the Recycle Bin and look through your Downloads folder.","Let Windows show what takes up space, and remove only what you know.","Uninstall big apps and games you no longer use."],"Open Storage","ms-settings:storagesense"),
        "Physical disk health" => new("A drive reports a problem. It may fail, so your files come first.",
            ["Copy your important files to another drive or the cloud now.","Check the drive with its maker's app.","Replace the drive if the warning stays."],"Open Disks","ms-settings:disksandvolumes"),
        "Devices with errors" => new("Windows cannot use one or more parts of this PC properly.",
            ["Open Driver updates. The part is listed there under Needs attention.","Press Check Windows Update, or get the driver from the maker's page.","Unplug and reconnect the device if it is external, then restart."],"Open Driver updates",Drivers),
        "Defender real-time" => new("Real-time checks by Microsoft Defender are off. This is normal when you use another antivirus app.",
            ["Open Windows Security and look under Virus & threat protection.","If no other antivirus app is listed, turn Real-time protection on.","If you turned it off under All tweaks, use Undo there."],"Open Windows Security","windowsdefender:"),
        "Hardware errors" => new("A part of the PC reported errors, often the processor, memory or graphics card. Some are corrected and harmless.",
            ["If you overclocked or undervolted anything, set it back to normal first. That includes memory profiles (XMP or EXPO) in the BIOS.","Check for high temperatures and dust.","Install the latest BIOS and chipset driver only from the maker of your board or PC.",
             "Search Start for Windows Memory Diagnostic and run it.","If errors keep coming together with crashes, have the hardware checked."],"Open Reliability history",Reliability),
        "Storage warnings" => new("Windows had trouble reading or writing a drive. USB drives that were pulled out can cause this too.",
            ["Back up your important files first.","If you unplugged a USB drive without ejecting it, that may be all it was.","Shut down and check the drive's cable, or try another port.",
             "In File Explorer, right-click the drive › Properties › Tools › Check.","Check the drive with its maker's app."],"Open Reliability history",Reliability),
        "Unexpected shutdowns" => new("Windows stopped without shutting down properly: a power cut, a crash, or a long press on the power button.",
            ["If you know why, such as a power cut, there is nothing to fix.","If not, look at that day in Reliability history for a crash.","Undo any overclock, and check temperatures and power cables.",
             "Update the graphics and chipset drivers."],"Open Reliability history",Reliability),
        "Update failures" => new("A Windows update did not install. Windows often tries again by itself and succeeds.",
            ["Open the update history and see whether the same update installed later. Then it is solved.","If not, restart and press Check for updates.","Make sure the Windows drive has at least 20 GB free.",
             "Run the Windows Update troubleshooter: Settings › System › Troubleshoot › Other troubleshooters."],"Open update history","ms-settings:windowsupdate-history"),
        _ => null
    };

    public ProcessStartInfo? Start() => Target switch
    {
        Reliability => new(Path.Combine(Environment.SystemDirectory,"perfmon.exe"),"/rel") { UseShellExecute=true,WorkingDirectory=Environment.SystemDirectory },
        "" or Drivers => null,
        _ => new(Target) { UseShellExecute=true }
    };
}

public partial class MainWindow
{
    internal void ShowHealthFix(ToolRow row)
    {
        if (!row.Fixable || row.Item is not Fact fact || HealthFix.For(fact.Label) is not { } fix) return;
        bool page=fix.Open.Length>0;
        if (!ReviewChanges(row.Title,$"{row.Text}\n\n{fix.Why}",fix.Steps.Select((s,i)=>$"{i+1}. {s}"),page ? fix.Open : "Done") || !page) return;
        if (fix.Target==HealthFix.Drivers) { Nav.SelectedItem=DriverPage; return; }
        try { Process.Start(fix.Start()!)?.Dispose(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { model.Tools.Notice("Windows could not open this page. Search for it in Start."); }
    }
}
