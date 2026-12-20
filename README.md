# DaDebloater11
[Download the Windows x64 portable ZIP](https://github.com/chefjamal/DaDebloater11/releases/download/v0.10.0-preview/DaDebloater11-0.10.0-preview-x64-Unsigned.zip) · [SHA-256 and release notes](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.10.0-preview)

Sign in to GitHub with an account that has access to this private repository. Use the ZIP under Assets. The source archives require a build.

Private 0.10.0 preview for Windows 11 x64. Inspect your PC, compare measurements, adjust ten Windows preferences or install selected apps. Use a regular Windows account. The portable ZIP is unsigned. Test signatures have no publisher trust.

The portable ZIP and MSIX exclude the lab helper and the separate disabled [maintenance client and broker](MAINTENANCE.md). The test-signed MSIX is a validation artifact. Trusted publisher signing remains pending. See the [release guide](RELEASE.md) and [security review](AUDIT.md).

## Run
Use the [Microsoft .NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) or the .NET 10 SDK. Compare the ZIP with its SHA-256 file using Get-FileHash. Extract all files into a trusted folder and open DaDebloater11.exe as a regular user. Keep the DLLs together. Close and delete the extracted folder to uninstall. No service, scheduled task, account or telemetry.

The initial scan runs automatically. Select Review plan for individual observations and reasons, Diagnostics for more hardware and Windows details, Session log for the last 100 events. Scan PC refreshes the snapshot. Cancel keeps the previous results. A pending WMI read may finish on a background thread after cancellation.

## Optimize
After a supported personal PC scan, open **Optimize** and review a single change. Confirm **Apply change** to change taskbar controls, menu motion, smooth scrolling, tooltip and window effects or the way windows move during dragging. Some apps ignore classic Windows effects. These settings carry no FPS guarantee. Expert adds manual reviews for capture history and optional Windows features.

To reverse a change, select **Undo** and confirm. If you already restored it elsewhere, **Clear backup** removes the saved entry. Use Refresh after an interruption. Changes and encrypted undo records can outlast the portable folder. Undo before deleting the app if you want the original settings back. See the [catalog](TWEAKS.md) for limitations.

## Install apps
Check the apps you want across categories, then choose **Review selected**. The list preserves selection order even when a search hides an app. Review every name, package ID and expected download host before confirming the batch. **Stop after current app** skips pending downloads and leaves completed installations in place. **Last results** shows the most recent queue in this session. Successfully completed entries leave the selection. Review any remaining entries before retrying. An individual Install button runs only its own row.

Browse [223 apps across 12 categories](CATALOG.md) in **Install apps**, review the exact package and select **Download and install**. This starts Microsoft WinGet directly. You need App Installer, internet access and a compatible user installer. Review any prompts and decline elevation. Publishers can change installers or add startup items. Use Windows Settings → Apps → Installed apps to uninstall separately. Use the category filter and search together. Portable entries explicitly request the portable installer. Catalog availability can differ by Windows version and installer scope. See [test coverage](QA.md) for the distinction between catalog lookups and installation.

## Guided cleanup
Open **Debloat → Guided cleanup**. Choose Apps, Suggestions, or Privacy & bandwidth. Each step describes a change, its tradeoff and where to review it. Review apps filters the current inventory to eligible candidates. Windows Settings handles actual changes. Check marks record your own progress until the next scan. They never apply a change or certify its result. See the [research notes](PROJECT_SPEC.md) for sources.

## Saving reports
After measuring or importing a run in Performance or Benchmarks, select **Save to profile** for a new JSON file in your Windows user folder. Enter `%USERPROFILE%` in File Explorer and look for the filename displayed after saving. Use **Export session JSON** to choose another local folder. Both options include the current session’s runs and labels. Keep reports private.

## Privacy, Network and Windows health
Open Privacy to review eleven topics. On supported personal PCs, Open settings takes you to the relevant Windows page. Record the original preference there, make any change yourself and refresh when you return. Available controls vary with Windows edition, build, policy and app type. Clearing history can be permanent.

Network lists adapters, gateway addresses and DNS servers. The default echo test stays on this PC. Choose Cloudflare or Google only if you want to send ten ICMP echoes to that address. The confirmation shows who receives them. A failed echo can reflect filtering. Repeat under the same conditions before drawing conclusions. Stop discards an unfinished test.

Windows health checks local restart indicators, power, storage, devices, Defender and recent system errors. The optional update search uses cached metadata. Verify current patch status separately in Windows Update. Repairs shows prerequisites and four servicing plans. This preview cannot run SFC or DISM. See [maintenance limits](MAINTENANCE.md) before considering any repair.

## Gaming and performance
Open Gaming for hardware-aware checks and shortcuts to Windows Settings. Performance samples local system activity on demand. Benchmarks imports existing PresentMon CSVs and lets you select a single game stream. Use Before and After for repeated comparable runs. Export a JSON report to a new local file before closing. The [measurement guide](BENCHMARKS.md) covers formulas, safe comparisons and supported inputs. No capture service is required. The app does not record gameplay, modify drivers or clear shader caches.

## Review apps
Open Debloat and choose Optional. Expand an entry to inspect the publisher, identity, version and package relationships. Check only apps you don't use, then choose Review plan to see the current-user impact. Filtering preserves selections. Use Selected to see them all. Clear selection or complete a fresh scan to reset. No uninstall, startup changes, backup or restoration of applications is available. App data may be lost during a real uninstall. No performance gain is assumed.

Packages covers current-user AppX/MSIX. Desktop shows named uninstall registrations. Startup lists Run registrations, which can include disabled entries. Both machine registry views are included in Debloat. Overview retains its narrower 64-bit Run count. Registrations can overlap. The app does not enumerate other users. Provisioned entries for future users are queried only with existing administrator access. The normal scan skips that scope and never asks for elevation.

CPU represents a short whole-system sample. Memory is OS-visible physical RAM. Reboot checks cover two registry flags. Enrollment detection is preliminary. Missing WMI providers or permissions can limit results. Only recognized client build, release and edition combinations get reviews.

## Develop
Use Windows x64, PowerShell 7 and the .NET 10 SDK (tested with 10.0.405). The first restore needs Microsoft's Windows SDK reference pack via NuGet or a populated cache. Keep Microsoft.Windows.SDK.NET.dll and WinRT.Runtime.dll with the portable application. From the project root run

```powershell
dotnet restore --locked-mode
dotnet build -m:1 -c Debug --no-restore
dotnet run --project Tests --no-build
dotnet run --project Desktop --no-build
dotnet build -m:1 -c Release --no-restore
dotnet run --project Tests -c Release --no-build -- --scan --ui
./Release/Test-Release.ps1
./Lab/Test-Lab.ps1
./Package.ps1 -Mode Unsigned
```

Tests is a console harness that exits nonzero on failure. The optional --scan reads the local PC and cached update catalog and tests loopback. The --ui switch opens the desktop briefly. CI uses synthetic operations and non-destructive local checks. Package.ps1 creates a framework-dependent ZIP and checksum in artifacts after the Release build. The ZIP is generated locally. See PROJECT_SPEC.md, SECURITY.md, TWEAKS.md, ROADMAP.md and QA.md for design, evidence and release gates.

The [isolated lab workflow](Lab/README.md) verified installation, an in-place MSIX revision upgrade, removal and recovery of the original registration on Windows 11 build 26300. Automated launch, navigation and exit passed at all three stages before checkpoint rollback. The maintenance broker remained disabled. See [test coverage](QA.md).

## Phase 2 developer tests
Only Tests references Transactions. The normal harness runs encrypted journal and simulated rollback checks on Windows x64. Use a local NTFS checkout with a working Windows user profile, DPAPI, hard-link creation and permission to launch the test executable. No elevation is required. Restricted sandboxes may block the hard-link fixture.

The tests write synthetic backups under `Tests/bin/<configuration>/net10.0-windows10.0.19041.0/SimulationData` and leave them for inspection. Each run creates fresh sessions, including intentionally corrupt fixtures. They can be removed with the test build output after tests exit. The child process interruption test deliberately exits with code 73 and the parent validates recovery. Never supply real system data to this harness.
