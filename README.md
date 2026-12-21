<div align="center">

# DaDebloater11

The first thing to run on a fresh Windows 11 install. Turn off tips and promotions, remove the apps you don't want, keep startup lean and install your favorites. Every change can be undone.

**[Download for Windows 11 x64](https://github.com/chefjamal/DaDebloater11/releases/download/v0.32.0-preview/DaDebloater11-0.32.0-preview-x64-Unsigned.zip)** &nbsp; · &nbsp; [Release notes](https://github.com/chefjamal/DaDebloater11/releases/latest) &nbsp; · &nbsp; [Verify the ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.32.0-preview/DaDebloater11-0.32.0-preview-x64-Unsigned.zip.sha256)

**v0.32.0 Preview** &nbsp; · &nbsp; Portable &nbsp; · &nbsp; Unsigned &nbsp; · &nbsp; No admin rights needed &nbsp; · &nbsp; [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

</div>

![Overview with the Light preset selected and its individual settings listed](docs/overview-031.png)

## Why DaDebloater11

- **Nothing happens without your review.** The app scans first, shows every change and waits for you to confirm it.
- **Every change has Undo.** Settings, removed apps, startup entries, power plans and Start switches can all be put back.
- **It respects Windows.** It uses the same switches as Windows Settings, never weakens security and never disables services. If a work or school policy manages something, the app leaves it alone.
- **Tested on a real Windows 11 VM.** Each release runs through a disposable virtual machine that applies changes, restarts, signs out and checks every result. See [test coverage](QA.md).
- **No telemetry.** Nothing is sent anywhere unless you start a network action yourself.

## First run

1. **Extract the ZIP** and open `DaDebloater11.exe` as a regular user. Keep the files together. If Windows asks for .NET, install the **Desktop Runtime** linked above.
2. **Wait for the read-only scan.** Pick **Light** on **Overview** for a first pass, or open **Guided setup** for five short steps, starting with a Windows restore point.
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
| | **Overview** | Pick a preset, start guided setup, save a settings profile and compare process, CPU and RAM before and after a restart. |
| **Clean up** | **Settings** | Filter 30 Windows settings by impact and risk. Green means on, red means off and gray means default. |
| | **Apps & startup** | Remove optional apps, stop startup entries and turn off the Recent section and recently added apps in Start. |
| | **Running now** | See what is running and what starts with Windows before deciding what to change. |
| **Personalize** | **Look & feel** | Theme, Explorer, taskbar, mouse, Game Mode and search history on this device. |
| | **Privacy** | Review 11 privacy topics and jump to the matching Windows permission page. |
| **System** | **PC Info** | See your hardware and drivers. Switch power plans or add Ultimate Performance on supported desktops. |
| | **Driver updates** | Check the GPU, CPU, chipset, drives, network, audio and BIOS. Spot generic or aging drivers, optionally ask Windows Update for driver offers and open each maker's official tool. |
| | **Tools** | Check for app updates, review Windows health and network adapters, and search more than 40 Windows controls. |
| **Extras** | **Install apps** | Search [500 apps](docs/catalog-030.md), filter to 322 open-source picks and install or update them in one batch with WinGet. |

| Settings · every change with its current state | Install apps · choose a batch |
|:--:|:--:|
| [![Settings page listing Windows tips, Start suggestions and other settings with their current state](docs/settings-031.png)](docs/settings-031.png) | [![Install apps showing browsers with two selected for install](docs/install-031.png)](docs/install-031.png) |

| Tools · find a Windows control |
|:--:|
| [![Tools showing update check, Windows health, network, repairs and searchable control groups](docs/tools-031.png)](docs/tools-031.png) |

## Undo and recovery

- **Settings.** Use **Overview → Undo settings** for a preset. Each individual setting, Start switch, startup entry and power plan has its own Undo. Changes you make later in Windows Settings are outside the app's Undo history, and the app won't overwrite them.
- **Removed apps.** Use **Overview → Restore apps**. If the original package is unavailable, follow the Store link, reinstall and run Restore again. **Reinstalling cannot recover deleted app data.**

## Remove DaDebloater11

There is no installer. First undo any changes you don't want to keep and restore removed apps, because the app needs its saved records to do that. Then close it and delete its folder. Your saved Undo records stay in the registry under `HKEY_CURRENT_USER\Software\DaDebloater11`. You can delete that key too, but Undo and Restore won't be possible afterwards.

## Code signing policy

Releases are currently unsigned. We plan to use free code signing provided by [SignPath.io](https://about.signpath.io/), with a certificate by [SignPath Foundation](https://signpath.org/). The [code signing policy](CODE_SIGNING_POLICY.md) lists what will be signed, who approves it and the privacy policy.

<details>
<summary><strong>Compatibility, privacy and testing</strong></summary>

Changes require a supported, unmanaged Windows 11 x64 PC. Some controls depend on your edition, build, hardware and permissions. The Start switches need Windows 11 25H2 or later. This preview doesn't include the privileged Maintenance helper.

DaDebloater11 has no telemetry. The update check, network tests and Windows Update driver lookups run only when you start them. WinGet installs contact Microsoft and the software publishers.

A lower process count alone doesn't prove a performance improvement. Compare similar workloads and give Windows time to settle after a restart. [Test coverage](QA.md) · [Security boundaries](SECURITY.md)

</details>

<details>
<summary><strong>Verify the download</strong></summary>

Run this in PowerShell from the download folder and compare the result with the [published SHA-256 checksum](https://github.com/chefjamal/DaDebloater11/releases/download/v0.32.0-preview/DaDebloater11-0.32.0-preview-x64-Unsigned.zip.sha256). Stop if they differ.

```powershell
Get-FileHash .\DaDebloater11-0.32.0-preview-x64-Unsigned.zip -Algorithm SHA256
```

The checksum confirms the file contents. This preview has no trusted publisher signature yet. Free code signing is being set up through the SignPath Foundation, as described in the [code signing policy](CODE_SIGNING_POLICY.md).

</details>

---

[All releases](https://github.com/chefjamal/DaDebloater11/releases) · [Changelog](CHANGELOG.md) · [Settings guide](TWEAKS.md) · [Build and test](BUILD.md) · [Roadmap](ROADMAP.md) · [MIT License](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)
