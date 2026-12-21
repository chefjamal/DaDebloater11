<div align="center">

# DaDebloater11

Choose what stays on your Windows 11 PC. Reduce prompts, manage startup apps and install your favorites in one go.

**[Download for Windows 11 x64](https://github.com/chefjamal/DaDebloater11/releases/download/v0.30.0-preview/DaDebloater11-0.30.0-preview-x64-Unsigned.zip)** &nbsp; · &nbsp; [Release notes](https://github.com/chefjamal/DaDebloater11/releases/latest) &nbsp; · &nbsp; [Verify the ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.30.0-preview/DaDebloater11-0.30.0-preview-x64-Unsigned.zip.sha256)

**v0.30.0 Preview** &nbsp; · &nbsp; Portable &nbsp; · &nbsp; Unsigned &nbsp; · &nbsp; [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

</div>

![Overview with Light selected, individual settings and the option to apply settings without removing apps](docs/overview-030.png)

## First run

1. **Extract the ZIP** and open `DaDebloater11.exe` as a regular user. Keep the files together. If Windows asks for .NET, install the **Desktop Runtime** linked above.
2. **Wait for the read-only scan.** Open **Overview → Light** for a first pass. Expand **Customize settings** to review each choice.
3. **Choose what changes.** Turn off **Include UI changes** to keep your current look. Select **Apply settings only** to leave every app installed.

## Which preset should I use?

| Preset | What it covers | Settings | Optional apps |
|:--|:--|--:|--:|
| **Light** | Windows tips, welcome prompts and suggestions | 6 | Up to 16 |
| **Medium** | Adds promotion and activity tracking controls | 16 | Up to 32 |
| **Heavy** | Also changes Explorer, visual effects and background game recording | 33 | Up to 50 |

The totals show what each preset can review. The actual change count depends on your current settings and installed apps. [See the app lists and settings](CATALOG.md).

> [!IMPORTANT]
> **In the preset and Choose apps to keep lists, checked means keep.** Uncheck only the apps you want removed. The regular inventory list works the other way around — checking an app selects it for removal. Read the final removal list and back up your data before confirming.

## Find a feature

| Open | What you can do |
|:--|:--|
| **Overview** | Start guided setup, save a settings profile or compare ten-second process, CPU and RAM samples across a restart. |
| **Background** | Review running processes and startup items before deciding what to change. |
| **Optimize** | Filter 30 settings by impact and risk. Green means on, red means off and gray means default or unconfirmed. |
| **App inventory** | Review optional apps, disable supported startup entries and manage Start recommendations. |
| **Install apps** | Search [500 WinGet entries](docs/catalog-030.md), filter to 322 Open Source apps, check which apps are installed and queue installs or updates. All-users installs require separate confirmation. |
| **Customize Preferences** | Adjust themes, Explorer, Game Mode, mouse behavior and the taskbar. |
| **PC Info** | See named hardware, drivers and manufacturers. Switch power plans or add Ultimate Performance on supported AC-powered desktops. Plan changes affect the whole PC. |
| **Privacy** | Review 11 topics and open individual Windows permissions. |
| **Tools** | Check for new releases, review Windows health, inspect network adapters, review scan results and preview repair steps. |

| Install apps · choose a batch | Tools · find a Windows control |
|:--:|:--:|
| [![Install apps showing VLC and other Open Source packages with installation scope](docs/install-030.png)](docs/install-030.png) | [![Tools showing health, network, diagnostics and searchable Windows controls](docs/tools-030.png)](docs/tools-030.png) |

## Undo and recovery

- **Settings** — Use **Overview → Undo settings** for a preset or a saved gaming profile from an older version. Individual settings have their own Undo controls. Changes made in Windows Settings are outside the app’s Undo history.
- **Removed apps** — Use **Overview → Restore apps**. If the original package is unavailable, follow the Store link, reinstall and run Restore again. Availability varies. **Reinstalling cannot recover deleted app data.**

<details>
<summary><strong>Compatibility, privacy and testing</strong></summary>

Direct changes require a supported, unmanaged Windows 11 x64 PC. Some controls depend on your edition, hardware and permissions. This unsigned preview excludes the privileged Maintenance helper.

DaDebloater11 has no built-in telemetry. External network tests require confirmation. WinGet installs contact Microsoft and software publishers.

A lower process count alone does not establish a performance improvement. Compare similar workloads and give Windows time to settle after a restart. [Test coverage](QA.md) · [Security boundaries](SECURITY.md)

</details>

<details>
<summary><strong>Verify the download</strong></summary>

Run this in PowerShell from the download folder and compare the result with the [published SHA-256 checksum](https://github.com/chefjamal/DaDebloater11/releases/download/v0.30.0-preview/DaDebloater11-0.30.0-preview-x64-Unsigned.zip.sha256). Stop if they differ.

```powershell
Get-FileHash .\DaDebloater11-0.30.0-preview-x64-Unsigned.zip -Algorithm SHA256
```

The checksum verifies file contents. The preview has no trusted publisher signature.

</details>

---

[All releases](https://github.com/chefjamal/DaDebloater11/releases) · [Changelog](CHANGELOG.md) · [Settings guide](TWEAKS.md) · [Build and test](BUILD.md) · [Roadmap](ROADMAP.md) · [MIT License](LICENSE) · [Code signing policy](CODE_SIGNING_POLICY.md)
