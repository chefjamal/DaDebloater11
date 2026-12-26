using System.Collections.Immutable;

namespace DaDebloater11;

// Url is the only thing the button opens. Digest is the publisher's own SHA-256, shown so a download can be compared.
public sealed record OurApp(string Id,string Name,string Publisher,string Tagline,string Summary,string BeforeYouStart,
    string Button,string Url,string Page,string Version="",string Size="",string Digest="");

public static class OurApps
{
    public static ImmutableArray<OurApp> Items { get; } =
    [
        new("ClearScan","ClearScan","idahas","On-demand malware scanner",
            "Scans Downloads, whole drives, single folders, startup programs or USB sticks when you ask. Nothing is removed automatically. You choose what to quarantine, which can be restored, or delete.",
            "One EXE with no installer. Keep it in a folder of its own instead of running it from Downloads. It is a second opinion, so keep your regular antivirus on. It is unsigned, so Windows SmartScreen may warn you.",
            "Download EXE ↗",
            "https://github.com/idahas/clearscan/raw/dae66af47597b5e5e2ef0153a5e334a2de4f4734/release/ClearScan-2.3.2.exe",
            "https://github.com/idahas/clearscan","2.3.2","42.3 MB",
            "67bf9aab31369531b5b96881c2b20c2072c84fdd494e66d9a45d33d965d783a4"),
        new("UsageWidget","Claude and Codex usage widget","idahas","Usage limits in the taskbar",
            "Shows how much of your Claude and Codex limits you have used and when they reset. Click it for every limit. Windows notifications appear at 80% and 95%.",
            "There is no ready-made download. The guide builds it on your PC with a PowerShell script and needs the .NET 9 SDK and Claude Code. It is unsigned and does not run while Smart App Control is on.",
            "Open install guide ↗",
            "https://github.com/idahas/claude-usage-widget#install",
            "https://github.com/idahas/claude-usage-widget"),
        new("FocusDimmer","Game Focus Dimmer","chefjamal","Dims your other monitors while you play",
            "Dims the other displays when a game or app goes fullscreen, then brings them back. Set the strength, delays and rules for each app or display, or pause it with Ctrl+Alt+D.",
            "Extract the ZIP and run GameFocusDimmer.exe. This is the Full edition. A smaller tray-only Lite edition is on the project page. It is unsigned, so Windows SmartScreen may warn you.",
            "Download ZIP ↗",
            "https://github.com/chefjamal/game-focus-dimmer/releases/download/v0.3.2/GameFocusDimmer-Full-0.3.2-win-x64.zip",
            "https://github.com/chefjamal/game-focus-dimmer","0.3.2","2.5 MB",
            "f0d5bb12517503640a2092698264e3b7b9009aa920e96bd3b1975261a627f2a6"),
        new("OpenPeripherals","OpenPeripherals","idahas","One app for headset, mouse, keyboard and sound",
            "Equalizer, volume for each app, soundboard, voice effects, shortcuts, lighting and battery levels in one place. Supports several Logitech devices, RGB devices of many brands, monitors, webcams and controllers.",
            "There is no ready-made download yet. The guide builds it on your PC and needs Rust and the Visual Studio C++ Build Tools. It is a preview. Sound effects use Equalizer APO, which asks for administrator permission.",
            "Open install guide ↗",
            "https://github.com/idahas/OpenPeripherals#run-the-native-app",
            "https://github.com/idahas/OpenPeripherals")
    ];

    // Links must be one of the compiled entries. Display text and anything read at run time cannot select one.
    public static bool Allows(string? url) => url!=null && Items.Any(a=>a.Url==url || a.Page==url);
}
