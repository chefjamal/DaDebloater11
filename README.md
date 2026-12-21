# DaDebloater11

Review what starts with Windows, adjust your taskbar and animations, and install multiple apps from one list.

**[Download the Windows 11 x64 ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.19.0-preview/DaDebloater11-0.19.0-preview-x64-Unsigned.zip)** · [Release notes](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.19.0-preview) · [Browse the catalog](CATALOG.md)

**v0.19.0 · Unsigned preview** · Portable · Requires [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

### What’s in the 0.19 preview

Dark mode uses a black canvas. Green means on or allowed, red means off or denied, and gray means default or unconfirmed. PC Info shows RAM capacity and named devices. Use Overview to undo a saved gaming profile from an earlier preview.

This preview passed non-destructive tests. Live Windows 11 validation of the new changes is pending. Back up app data before removal.

|Overview preset|Settings|Optional app removal for this account|
|---|---|---|
|Light Debloat|6 · Fewer tips and prompts|Up to 16 including Tips, TikTok and Spotify|
|Medium Debloat|16 · Also limits promotions and launch tracking and shows file extensions|Up to 32 including both Teams families and Copilot|
|Heavy Debloat|33 · Also changes effects, Explorer history display, End task and replay recording|Up to 50 including apps that handle photos, text and email|

1. In **Overview**, select a preset. Turn off **Include UI changes** to preserve your layout, themes, animations and Explorer display. Tick the changes you want under **Customize settings**. Use **Apply settings only** to leave apps alone. **More tweaks** offers separate Windows controls and explains restrictions.
2. **For apps, checked means keep.** Only eligible installed apps appear. Uncheck only the apps you want removed. Back up files and sync data first. Review the removal list and confirm. Windows can delete local data and unused dependencies.
3. **Undo settings** restores preferences. For software, use **Restore apps** on Overview. Restore tries to register the original version locally. If unavailable, open its Store page, reinstall, then select Restore again to verify. Availability and version can change. Local files, projects and settings cannot be recovered here.

Only one settings profile can be active. App recovery stays available separately across sessions. **Optimize** has 30 settings with impact and risk filters. **Customize Preferences** holds the individual theme, input and taskbar controls. [Review the scope and WinUtil comparison](TWEAKS.md).

**Remove apps without applying a preset** in **App inventory → Choose apps to keep**. Leave the apps you want checked, then review the removal list. In the regular inventory list a tick instead selects removal. Only eligible [catalog entries](CATALOG.md) qualify. Use **Restore apps** for individual or bulk local recovery. Microsoft Store fallback depends on availability.

**Reduce promotions** prepares 11 settings for review. A recommendation may be a Start pin with nothing installed. Use **App inventory → Startup and Start menu** to disable supported sign-in entries, hide Recommended or review individual pins. One-time pin changes require a supported Pro or higher build from 25H2. Sign out and back in, then verify the layout. Windows may flatten folders and omit items. Undo can only restore the exported list.

**PC Info** shows hardware, driver manufacturer, provider, version and power plans. Activation affects the PC. Undo restores the previous active plan. Adding Ultimate Performance on supported AC desktops does not switch plans or promise a performance gain. Machine changes requiring the signed Maintenance helper are unavailable in this unsigned download.

Use **App inventory** for a broader review, **Optimize** for individual settings, **Privacy** for four direct controls and Windows Settings and **Tools** for diagnostics, recovery and searchable Windows controls. Manual changes made outside the app are outside Undo.

**Install apps** lists 258 apps with local category icons. Choose Install, Check installed or Update for selected entries. Steam and portable VLC are first. Machine-wide installers require an additional confirmation and may show Windows administrator prompts. No prompt is accepted automatically.

## Get started

1. Download the ZIP above. If you use the Releases page, choose the file ending in `Unsigned.zip`. The two **Source code** downloads are for developers.
2. Install the **.NET 10 Desktop Runtime** for **Windows x64** if it's missing.
3. Right-click the ZIP, choose **Extract All**, then open **DaDebloater11.exe** from the extracted folder. Keep the other files beside it. Run as a regular user.
4. Wait for the scan. Start with **Tools → Review plan** to see what the app found and why each item matters.

<details>
<summary>How to verify the download before opening it</summary>

Open PowerShell in the folder containing the ZIP and run

```powershell
Get-FileHash .\DaDebloater11-0.19.0-preview-x64-Unsigned.zip -Algorithm SHA256
```

Compare the result with the [published SHA-256 checksum](https://github.com/chefjamal/DaDebloater11/releases/download/v0.19.0-preview/DaDebloater11-0.19.0-preview-x64-Unsigned.zip.sha256). Stop if they differ. Matching hashes verify the file contents against this release. The preview has no trusted publisher signature. Keep Windows security protections enabled.

</details>

<details>
<summary>Previous version 0.11 — screenshots and instructions for older installations</summary>

## Find the right tool

| I want to… | Open | What happens |
|---|---|---|
| See what needs attention | **Overview** and **Review plan** | Review memory, free space and startup activity. See which checks were skipped and why. |
| Look up system details | **Diagnostics** and **Session log** | Inspect hardware and Windows information and the last 100 events from this session. |
| Clean up a new PC | [**Debloat**](#guided-cleanup) | Review installed apps, startup entries and ten cleanup steps. You make the changes in Windows Settings. |
| Simplify my desktop | [**Optimize**](#ten-reversible-settings) | Preview one of ten preferences, apply it to your account and undo it later. |
| Set up several apps | [**Install apps**](#install-apps) | Search 12 categories and run selected installers in order with Microsoft WinGet. |
| Check gaming performance | [**Gaming**, **Performance** and **Benchmarks**](#gaming-and-performance) | Review game settings, sample system activity and compare frame times from your own captures. |
| Change privacy preferences | **Privacy** | Review 11 topics and open the relevant Windows Settings pages. |
| Troubleshoot a connection | **Network** | Inspect adapters, gateways and DNS. Run a local test or confirm a test to Cloudflare or Google. |
| Check Windows health | **Windows health** and **Repairs** | Review pending restarts, storage, power, devices, Defender and system errors. The optional update search uses cached data. Four repair plans explain SFC and DISM without running them. |

## Install apps

Search for an app like Firefox, Spotify or Visual Studio Code. You can install one app with **Install…** or build a queue.

1. Check apps across any categories. Your selections stay checked when you change the filter.
2. Select **Review selected**. Check the names, package IDs and expected download hosts, including any selections hidden by your current search.
3. Confirm the list. WinGet installs one app at a time in the order you selected them. **Stop after current app** skips the rest.
4. Open **Last results** to see which apps completed, failed or were skipped. Review the remaining selection before retrying.

![Install apps in dark mode with the Browsers filter active and two apps selected](docs/install-apps.png)

*Example selection in dark mode. Both screenshots use sample scan data.*

You need Microsoft App Installer, internet access and an installer that supports your account. Review publisher prompts and decline administrator requests. Some installers may start the app or add startup entries. To remove an app, use **Windows Settings → Apps → Installed apps**.

[Browse the expanded catalog by category](CATALOG.md)

## Guided cleanup

Open **Debloat → App inventory** to review packaged apps, desktop programs and startup entries. Choose **Optional** to see candidates. Expand an entry to check its publisher, version and dependencies. A check mark adds it to your review plan. Nothing is uninstalled.

**Debloat → Guided cleanup** walks through ten decisions about unused apps, sign-in load, background activity, Start recommendations, Windows tips, Widgets, lock screen suggestions, personalization and update sharing. Each step explains the tradeoff. Progress resets when you scan again.

![Guided cleanup in light mode showing its checklist, tradeoffs and Windows Settings shortcuts](docs/guided-cleanup.png)

Before uninstalling, back up any data you need. Reinstalling an app may not bring your data back. The 0.11 ZIP cannot restore removed apps or undo manual Windows Settings changes.

## Ten reversible settings

| In **Optimize** | What you can change |
|---|---|
| Taskbar | Task View button, centered icons, flashing notifications and the Show desktop corner |
| Menus and lists | Menu animations, drop-down animations, smooth list scrolling and tooltip animations |
| Windows | Animations inside windows and whether window contents stay visible while dragging |

Choose a setting, review its current and proposed values, then select **Apply change**. The app saves the previous value locally for your Windows account. Choose **Undo** and confirm to restore it. If interrupted, select **Refresh** first. Some taskbar changes need a new sign-in.

**Expert mode** adds CPU analysis, technical details and shortcuts to review background recording and optional Windows features. It grants no extra permissions. **Light theme** switches the appearance of the app.

[Read the effects and recovery limits for each setting](TWEAKS.md)

## Gaming and performance

Open **Gaming** in the portable app and choose **Focused play** for fewer taskbar distractions or **Low motion** for shorter desktop transitions. Both enable Game Mode. Changes affect your Windows account across games and continue after closing the app.

1. Choose **Sample before** for an optional ten-second baseline.
2. Select **Review changes**, check every setting and apply the profile.
3. Repeat the same workload with **Sample after**. Compare system load and possible background CPU activity. No processes are closed.
4. Choose **Review undo** and confirm to restore the saved settings. Reset samples separately to start another trial.

See the [benchmark guide](BENCHMARKS.md) for repeated measurements and limitations. Use separate PresentMon recordings for game FPS.

- **Gaming** checks your display, drivers and power configuration. Open Game Mode, Captures, Graphics, Display or Power in Windows Settings.
- **Performance** records a 10, 30 or 60 second sample of CPU, memory and disk activity. Look for processes competing with your game.
- **Benchmarks** imports an existing PresentMon CSV. Select the game and frame stream, label runs **Before** or **After** and compare FPS, slow frames and frame times. The app does not record gameplay.

Try one change at a time. For example, compare the same game scene with a background video playing and paused. Repeat both runs to see whether the difference is consistent. No FPS gain is guaranteed.

**Save to profile** creates a JSON report in `%USERPROFILE%`. **Export session JSON** lets you choose another local folder. Save before closing if you want to keep your measurements.

[How to benchmark a small change](BENCHMARKS.md)

</details>

## Common questions

**Why is an action unavailable?**

Direct changes require a supported, unmanaged Windows 11 x64 PC and a regular user session. Wait for **Scan PC** to finish. If the app cannot verify compatibility or management status, it leaves those actions unavailable.

**What leaves my PC?**

DaDebloater11 has no built-in telemetry. Reports stay local. The default network test stays on your PC. External tests send ten pings to the destination you confirm. Installing software contacts Microsoft and publishers, whose apps have their own privacy policies.

**How do I remove DaDebloater11?**

Use **Undo** first for any preferences you want to restore. Then close the app and delete the extracted folder. Deleting the folder leaves your installed programs, saved reports, Windows preferences and saved undo records in place.

**What was tested?**

Version 0.19 passed 3,318 Release checks including WPF navigation. The following results apply to the earlier catalog only. All 223 original catalog IDs passed online lookups in a Windows 11 test VM. Visual Studio Code and Telegram Desktop were installed together and removed in that VM. The other 221 installers were not run. All ten preferences passed change and restore checks. [Full test results and limitations](QA.md)

## Project links

[Build and test](BUILD.md) · [Security](SECURITY.md) · [Release process](RELEASE.md) · [Changelog](CHANGELOG.md) · [Roadmap](ROADMAP.md)
