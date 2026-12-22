<div align="center">

<img src="docs/icon.png" width="96" alt="DaDebloater11 icon">

# DaDebloater11

The first thing to run on a fresh Windows 11 install. Turn off tips and promotions, remove the apps you don't want, keep startup lean and install your favorites. You review every change first, and settings can be undone.

**[Download the single EXE](https://github.com/chefjamal/DaDebloater11/releases/download/v0.39.0-preview/DaDebloater11-0.39.0-preview-x64-Standalone-Unsigned.exe)** (72 MB, nothing else to install)

**[Download the ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.39.0-preview/DaDebloater11-0.39.0-preview-x64-Unsigned.zip)** (7 MB, needs the [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0))

**v0.39.0 Preview** &nbsp; · &nbsp; Windows 11 x64 &nbsp; · &nbsp; Portable &nbsp; · &nbsp; Unsigned &nbsp; · &nbsp; No admin rights needed

[What's new](https://github.com/chefjamal/DaDebloater11/releases/latest) &nbsp; · &nbsp; [Verify your download](#verify-the-download) &nbsp; · &nbsp; [Report a problem](https://github.com/chefjamal/DaDebloater11/issues/new/choose)

</div>

*Screenshots show 0.33. Version 0.39 adds seven guided setup choices, a custom preset, comparison tools, a page for our other apps and artwork for all 800 catalog entries.*

![Overview with the Light preset selected and its individual settings listed](docs/overview-033.png)

## Why DaDebloater11

- **Nothing happens without your review.** The app scans first, shows every change and waits for you to confirm it.
- **Undo is built in.** Settings, startup entries, power plans and Start switches can be put back. Removed apps can be restored while Windows or the Microsoft Store still offers them, but their data can't.
- **It respects Windows.** It uses the same switches as Windows Settings, never weakens security and never disables services. If a work or school policy manages something, the app leaves it alone.
- **Tested against sudden stops.** On a disposable Windows 11 Pro VM, version 0.39 recovered the original preset settings after 20 forced process stops and two guest power cuts. [See the test results](QA.md).
- **No telemetry.** Nothing is sent anywhere unless you start a network action yourself.

## First run

1. **Open the app** as a regular user, not as administrator. With the ZIP, extract it first and keep the files together. This preview is unsigned, so Windows SmartScreen may warn you. [Verify your download](#verify-the-download) before you run it.
2. **Wait for the read-only scan.** Pick **Light** on **Overview** for a first pass, or open **Guided setup** for five short steps. The first one helps you create a Windows restore point, which we recommend before your first change.
3. **Choose what changes.** Expand **Customize settings** to review each choice. Turn off **Include UI changes** to keep your current look, or choose **Apply settings only** to keep every app installed.

## Which preset should I use?

| Preset | What it covers | Settings | Optional apps |
|:--|:--|--:|--:|
| **Light** | Windows tips, welcome prompts and suggestions | 6 | Up to 16 |
| **Medium** | Adds promotions and activity tracking | 16 | Up to 32 |
| **Heavy** | Also changes Explorer, visual effects and background game recording | 33 | Up to 50 |

These totals are what each preset can review. The real number depends on your current settings and installed apps. [See the app lists and settings](CATALOG.md).

> [!IMPORTANT]
> **In the preset and Choose apps to keep lists, checked means keep.** Uncheck only the apps you want removed. The regular inventory list works the other way around: checking an app selects it for removal. Read the final removal list and back up your data before confirming.

## What's inside

| Section | Page | What you can do |
|:--|:--|:--|
| | **Overview** | Choose a preset or start with Custom. Save settings profiles and compare processes, CPU, RAM, boot statistics and optional app counts across restarts. |
| **Clean up** | **Settings** | Filter 30 Windows settings by impact and risk. Green means on, red means off and gray means default. |
| | **Apps & startup** | Remove optional apps, stop startup entries and turn off the Recent section and recently added apps in Start. |
| | **Running now** | See what is running and what starts with Windows before deciding what to change. |
| **Personalize** | **Look & feel** | Theme, Explorer, taskbar, mouse, Game Mode and search history on this device. |
| | **Privacy** | Review 11 privacy topics and jump to the matching Windows permission page. |
| **System** | **PC Info** | See your hardware and drivers. Switch power plans or add Ultimate Performance on supported desktops. |
| | **Driver updates** | Check the GPU, CPU, chipset, drives, network, audio and BIOS. Filter by device, version or maker and review individual chipset devices. Check Windows Update for offers and use the manufacturer links for details. |
| | **Tools** | Check gaming hardware, compare local PresentMon captures, review cleanup hints and enable encrypted change history. Machine preferences are review-only. |
| **Extras** | **Install apps** | Search 800 apps, including 622 tagged open source. Choose a bundle, import a list, retry incomplete installs or uninstall one supported app at a time. [Original catalog](docs/catalog-030.md) · [300 additions](docs/catalog-038.md) |

| Settings · every change with its current state | Install apps · choose a batch |
|:--:|:--:|
| [![Settings page listing Windows tips, Start suggestions and other settings with their current state](docs/settings-033.png)](docs/settings-033.png) | [![Install apps showing browsers with two selected for install](docs/install-033.png)](docs/install-033.png) |

| Tools · find a Windows control | Guided setup · create a restore point first |
|:--:|:--:|
| [![Tools showing update check, Windows health, network, repairs and searchable control groups](docs/tools-033.png)](docs/tools-033.png) | [![First guided setup step with an Open System Protection button and instructions for creating a restore point](docs/setup-033.png)](docs/setup-033.png) |

## Undo and recovery

**WinGet uninstall** is separate from restoring optional Windows apps. It supports [356 user and portable entries](Core/RemovalCatalog.cs). Choose **Check installed** first to filter by the last successful matches. Removal checks the exact user installation again and asks for confirmation. Back up your files first. WinGet removal has no Undo. Decline elevation for uninstalls.

- **Settings.** Use **Overview → Undo settings** for a preset. Each individual setting, Start switch, startup entry and power plan has its own Undo. Changes you make later in Windows Settings are outside the app's Undo history, and the app won't overwrite them.
- **Interrupted Start changes.** If the exact original is already in place, **Clear backup** removes only the saved receipt. A conflicting value blocks Undo.
- **Removed apps.** Use **Overview → Restore apps**. If the original package is unavailable, follow the Store link, reinstall and run Restore again. **Reinstalling cannot recover deleted app data.**

## What hasn't been tested

This is an early preview. The automated tests on real Windows ran on one Windows 11 Pro virtual machine (build 26300). These are not tested yet:

- Windows 11 Home
- Windows 11 24H2 (build 26100)
- Windows in other display languages
- App removal that is interrupted partway
- Physical GPU, chipset and storage driver offers. The VM completed its online search and received zero offers.
- Five of the Look & feel switches
- Most app installs and uninstalls. In 0.39 only VS Code and Telegram were installed and removed on real Windows, and the full catalog lookup did not finish

If you try it on one of these, please [tell us how it went](https://github.com/chefjamal/DaDebloater11/issues/new/choose).

## Verify the download

Run the line for your file in PowerShell from the download folder. Compare the result with the published checksum for the [EXE](https://github.com/chefjamal/DaDebloater11/releases/download/v0.39.0-preview/DaDebloater11-0.39.0-preview-x64-Standalone-Unsigned.exe.sha256) or the [ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.39.0-preview/DaDebloater11-0.39.0-preview-x64-Unsigned.zip.sha256). If they differ, delete the file.

```powershell
Get-FileHash .\DaDebloater11-0.39.0-preview-x64-Standalone-Unsigned.exe -Algorithm SHA256
Get-FileHash .\DaDebloater11-0.39.0-preview-x64-Unsigned.zip -Algorithm SHA256
```

A matching checksum shows that you have the file published here. It doesn't replace a trusted publisher signature, which this preview doesn't have yet.

## Remove DaDebloater11

There is no installer. First undo any changes you don't want to keep and restore removed apps, because the app needs its saved records to do that. Then close it and delete the app's folder or EXE. Your saved Undo records stay in the registry under `HKEY_CURRENT_USER\Software\DaDebloater11`. You can delete that key too, but Undo and Restore won't be possible afterwards.

## Code signing policy

Releases are currently unsigned. We plan to use free code signing provided by [SignPath.io](https://about.signpath.io/), with a certificate by [SignPath Foundation](https://signpath.org/). The [code signing policy](CODE_SIGNING_POLICY.md) lists what will be signed, who approves it and the privacy policy.

<details>
<summary><strong>Compatibility and privacy</strong></summary>

Changes require a supported, unmanaged Windows 11 x64 PC. Some controls depend on your edition, build, hardware and permissions. The Start switches need Windows 11 25H2 or later. This preview doesn't include the privileged Maintenance helper.

DaDebloater11 has no telemetry. The update check, network tests and Windows Update driver lookups run only when you start them. WinGet installs contact Microsoft and the software publishers.

A lower process count alone doesn't prove a performance improvement. Compare similar workloads and give Windows time to settle after a restart. [Test coverage](QA.md) · [Security boundaries](SECURITY.md)

</details>

---

[All releases](https://github.com/chefjamal/DaDebloater11/releases) · [Changelog](CHANGELOG.md) · [Settings guide](TWEAKS.md) · [Build and test](BUILD.md) · [Roadmap](ROADMAP.md) · [MIT License](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)
