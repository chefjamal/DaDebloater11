<div align="center">

<img src="docs/icon.png" width="96" alt="DaDebloater11 icon">

# DaDebloater11

The first thing to run on a fresh Windows 11 install. Turn off ads, tips and tracking, remove the apps you don't want, keep startup lean and install your favorites. You review every change first, and settings and tweaks can be undone.

**[Download the installer](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Setup-Unsigned.msi)** (53 MB, all features)

**[Download the single EXE](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Standalone-Unsigned.exe)** (nothing to install, without the administrator tweaks)

**[Download the ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Unsigned.zip)** (small, same limits as the EXE, needs the [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0))

**v0.40.0 Preview** &nbsp; · &nbsp; Windows 11 x64 &nbsp; · &nbsp; Unsigned &nbsp; · &nbsp; No telemetry

[What's new](CHANGELOG.md) &nbsp; · &nbsp; [Verify your download](#verify-the-download) &nbsp; · &nbsp; [Report a problem](https://github.com/chefjamal/DaDebloater11/issues/new/choose)

</div>

![Home with the Light, Medium and Heavy levels and the plan for Light](docs/home-040.png)

*Screenshots use example data.*

## Why DaDebloater11

- **Nothing happens without your review.** The app scans first, shows every change and waits for you to confirm it.
- **Undo is built in.** Each setting and tweak saves the original value before it changes anything. The **Restore** page puts them back, together or one by one.
- **Every option shows its risk.** Low, medium or high, with what stops working. The app never selects a high-risk option for you.
- **It says what it can't undo.** Removing apps and the 37 removal and cleanup actions are separate from the levels' settings and tweaks. Each one asks first.
- **It respects limits.** If a work or school policy manages something, the app leaves it alone. It doesn't work around Microsoft Defender's Tamper Protection.
- **No telemetry.** Nothing is sent anywhere unless you start a network action yourself.

## First run

1. **Open the app** as a regular user, not as administrator. With the ZIP, extract it first and keep the files together. This preview is unsigned, so Windows SmartScreen may warn you. [Verify your download](#verify-the-download) before you run it.
2. **Make a restore point.** We recommend this before your first change. **Tools → Guided setup** starts with it.
3. **Pick Light on Home** for a first pass. Its settings, tweaks and apps are listed below the cards. Untick anything you don't want, then press **Apply Light**. You see the full list once more before anything changes.

## Which level should I use?

Each level includes the one before it.

| Level | What it covers | Settings | Tweaks, installed app | Tweaks, EXE or ZIP | Apps you can remove |
|:--|:--|--:|--:|--:|--:|
| **Light** | Tips, welcome screens and suggestions | 11 | 51 | 21 | Up to 34 |
| **Medium** | Adds app offers and ad tracking | 24 | 132 | 51 | Up to 67 |
| **Heavy** | Adds the taskbar, File Explorer, animations and game replays | 50 | 231 | 87 | Up to 97 |

The real number depends on your PC and on what is already set. Turn off **Change look** on a level to keep the way Windows looks. [See every tweak with its risk and level](docs/debloat-comparison.md#all-tweaks).

**Administrator tweaks need the installed app.** Of the 583 tweaks, 327 change the whole PC. Windows asks for permission, then the app asks again. The EXE and ZIP show these tweaks but can't turn them on, because only a program in a protected folder should get administrator rights.

Next to its own tweaks, Heavy lists up to 66 more under **Your choice**. Each one costs you a feature, comfort or protection, so the app never ticks them for you.

> [!IMPORTANT]
> **In the app list on Home, checked means keep.** Every app is kept until you uncheck it. Removing an app can erase its data, so read the final list and back up first.

## What's inside

| Section | Page | What you can do |
|:--|:--|:--|
| | **Home** | Pick a level, see everything it changes and apply it. |
| **Clean up** | **Apps & startup** | Remove apps and turn startup apps of your account off or on. |
| | **Restore** | Undo settings, tweaks and startup changes. Get removed Windows apps back. |
| | **System activity** | See what is running, with live processor and memory charts. |
| **Change Windows** | **Basic settings** | 66 common switches, sorted by topic. **Recommended** turns off 37 ads, offers and interruptions together. |
| | **Look & feel** | Theme, taskbar, File Explorer, mouse and keyboard, with a small picture of each choice. |
| | **Privacy** | See what Windows shares and which apps asked for your camera, microphone, location or account information. |
| | **All tweaks** | 583 options for speed, power, graphics, privacy, telemetry, AI, browsers, network, services and more, plus 37 removal and cleanup actions. |
| **This PC** | **PC info** | Your hardware and connected devices by their real names. |
| | **Driver updates** | Find old or missing drivers, check Windows Update and open the maker's page. |
| | **Tools** | Guided setup, Windows shortcuts, health checks, network tests, and analyze or optimize all drives. |
| **Add apps** | **Install apps** | Choose from 800 apps and install them with Microsoft's WinGet. [First 500](docs/catalog-030.md) · [300 more](docs/catalog-038.md) |

**Search everything** at the top of the menu finds any setting, tweak, tool or app. **Theme** offers seven dark and six light palettes.

| All tweaks · every option with its risk | Basic settings · one switch each |
|:--:|:--:|
| [![All tweaks with three levels, search, filters and groups of options](docs/tweaks-040.png)](docs/tweaks-040.png) | [![Basic settings with topics and switches for ads and tips](docs/settings-040.png)](docs/settings-040.png) |

| Restore · undo changes and get apps back | Install apps · choose one or many |
|:--:|:--:|
| [![Restore page listing Windows apps that can be installed again](docs/restore-040.png)](docs/restore-040.png) | [![Install apps list with Steam, VLC, Discord and more](docs/install-040.png)](docs/install-040.png) |

[How it compares with Win11Debloat, WinUtil, Winhance, O&O ShutUp10++ and Sparkle](docs/debloat-comparison.md)

## Undo and recovery

- **Settings and tweaks.** Use **Restore**, or the switch on the page where you changed it. If something else changed a value later, the app doesn't overwrite it.
- **Startup apps.** Turning one off keeps the app installed. Turn it on again on the same page.
- **Removed Windows apps.** **Restore** brings an app back while Windows or the Microsoft Store still offers it. **Its deleted data can't be recovered.**
- **Removal and cleanup actions** on All tweaks, and apps removed with WinGet, have no Undo. Back up your files first.

## What hasn't been tested

This is an early preview. Tests on real Windows used Windows 11 Pro virtual machines (build 26300). The full results are in the [test matrix](QA.md). Not fully tested yet:

- The final complete test round of 0.40, including the installer, the levels with their tweaks, startup switches and the drive buttons
- Why a test machine once failed to start after its power was cut during administrator changes. Only the installed app can make those changes
- Windows 11 Home, Windows 11 24H2 (build 26100) and other display languages
- NVIDIA and AMD options, and driver offers for physical hardware
- App removal that is interrupted partway
- Most installs and uninstalls from the 800-app catalog

If you try it on one of these, please [tell us how it went](https://github.com/chefjamal/DaDebloater11/issues/new/choose).

## Verify the download

Run the line for your file in PowerShell from the download folder. Compare the result with the published checksum for the [EXE](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Standalone-Unsigned.exe.sha256), the [installer](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Setup-Unsigned.msi.sha256) or the [ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.40.0-preview/DaDebloater11-0.40.0-preview-x64-Unsigned.zip.sha256). If they differ, delete the file.

```powershell
Get-FileHash .\DaDebloater11-0.40.0-preview-x64-Standalone-Unsigned.exe -Algorithm SHA256
Get-FileHash .\DaDebloater11-0.40.0-preview-x64-Setup-Unsigned.msi -Algorithm SHA256
Get-FileHash .\DaDebloater11-0.40.0-preview-x64-Unsigned.zip -Algorithm SHA256
```

A matching checksum shows that you have the file published here. It doesn't replace a trusted publisher signature, which this preview doesn't have yet.

## Remove DaDebloater11

First undo the changes you don't want to keep and restore removed apps, because the app needs its saved records for that. Then close it.

- **Installer:** open **Settings → Apps → Installed apps** and uninstall DaDebloater11.
- **EXE or ZIP:** delete the file or folder.

Your saved Undo records stay in the registry under `HKEY_CURRENT_USER\Software\DaDebloater11`, so Undo still works if you use the app again. If you delete that key, Undo is no longer possible.

## Code signing policy

Releases are currently unsigned. We plan to use free code signing provided by [SignPath.io](https://about.signpath.io/), with a certificate by [SignPath Foundation](https://signpath.org/). The [code signing policy](CODE_SIGNING_POLICY.md) lists what will be signed, who approves it and the privacy policy.

<details>
<summary><strong>Compatibility and privacy</strong></summary>

Changes require a supported, unmanaged Windows 11 x64 PC. Some options depend on your edition, build and hardware, and are hidden or marked when they don't apply. The app itself runs without administrator rights. The installer asks for them once, to copy the app into Program Files, and the installed app asks each time you apply administrator tweaks. Some apps you install, and optimizing drives, ask too.

DaDebloater11 has no telemetry. The update check, network tests and Windows Update driver lookups run only when you start them. WinGet installs contact Microsoft and the software publishers.

Fewer running programs don't prove that a PC is faster. Compare similar work before and after, and give Windows time to settle after a restart. [Test coverage](QA.md) · [Security boundaries](SECURITY.md)

</details>

---

[All releases](https://github.com/chefjamal/DaDebloater11/releases) · [Changelog](CHANGELOG.md) · [Settings guide](TWEAKS.md) · [Build and test](BUILD.md) · [Roadmap](ROADMAP.md) · [MIT License](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)
