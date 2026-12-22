# Action and observation catalog

## 0.40 local preview

Administrator options work in the installed app only. The EXE and ZIP show them.

Your drives on Tools is not a tweak and has no Undo. Analyze all only reads. Optimize all asks first, then Windows trims SSDs and defragments hard drives.

Light, Medium and Heavy on Home select 11, 24 and 50 settings plus 51, 132 and 231 tweaks. Home skips tweaks that are already on, not on this PC, locked, or look changes when those are off. A preset never ticks a High risk option, an action without Undo or a personal taste. Heavy holds a few options for NVIDIA and AMD drivers, shown only with that card. Another 66 administrator options are listed next to Heavy, unticked, because each costs a feature, comfort or protection (TweakCatalog.Optional). High-risk ones ask again. Core/Annoyances.cs names the low-risk tweaks that Basic settings also shows as Interruptions.

All tweaks options are listed with risk, preset and effect in [the comparison](docs/debloat-comparison.md#all-tweaks). Core/TweakCatalog.cs, TweakExtras.cs and TweakChoices.cs are the source, and Core/OneWay.cs for actions without Undo.

Light adds lock screen facts, Settings tips, setup reminders, suggested notifications and share suggestions. Medium adds phone suggestions, search highlights and Ask Copilot. Heavy adds Start account notices, Office files, Snap suggestions, the Phone Link panel, Explorer preloading, taskbar animations, the Spotlight icon, recent documents and the Game Bar controller button. The 11 / 24 / 50 defaults become 11 / 22 / 28 with interface changes excluded. Account notices in Settings and Windows Backup reminders are never preselected, because they can hide a security or backup warning. See the [risk table](docs/debloat-comparison.md).

## 0.39 preview

**Tools → All users** lets you review long paths, verbose logon status, acrylic blur, activity feed and Delivery Optimization peer downloads. Choose an option to see the machine registry target or inspect the Undo direction. **Customize** links directly to the corresponding review for long paths, blur and verbose status. The unsigned build cannot request elevation or write machine settings.

## 0.38 local preview

Guided setup on **Tools** provides General use, Gaming desktop, Gaming laptop, Limited memory, Development, Office and Privacy suggestions. The memory suggestion uses reported physical capacity up to 8 GiB. You can override the level, decline appearance changes and keep every optional app.

**Tools → Review changes** compares active preference receipts against current values. Matching an original value does not identify what changed it. **History** optionally records preference, startup, Start and optional package operations. **Cleanup review** checks app returns, vendor and trial names, data folders and logon tasks. **All users** shows the five machine options without changing Windows. Task names and vendor matches never determine eligibility for removal.

## 0.34 recovery and drivers

**Clear backup** removes only the matching Start receipt when Windows already has the exact original value. **Undo** restores the original value or removes the newly created value if it was absent. Refresh if the state changes during review.

Driver updates shows one row per distinct hardware record. **Latest** means no newer matching offer in a completed Windows Update search. The manufacturer may still have updates. Before a check, each part offers **Check if latest**. The answer is kept in this account for seven days, only while the hardware and driver versions are the same. The attention filter includes reported problems, generic graphics drivers and offers.

## 0.31 development · driver updates

**Driver updates** lists the GPU, CPU, chipset, storage, network, audio, Bluetooth and BIOS on this PC with the current driver, date and drive firmware. States are driver problem, generic display driver, Windows Update offer, check vendor (maker GPU drivers over a year old, other maker drivers over three years, every BIOS), not checked and up to date. Inbox Microsoft drivers carry a fixed 2006 date and never count as aging. The optional Windows Update search uses the [Windows Update Agent](https://learn.microsoft.com/en-us/windows/win32/wua_sdk/searching--downloading--and-installing-updates) with `Type='Driver'` and installs nothing. Install opens Settings → Optional updates, where Windows downloads, elevates and installs with Device Manager rollback. GPU, SSD firmware, chipset and BIOS links open a fixed official page per maker (NVIDIA, AMD, Intel, Samsung, Western Digital, Crucial, Kingston, Seagate, ASUS, MSI, Gigabyte, ASRock, Dell, HP, Lenovo). Drive links come only from the drive maker. No third-party driver sites, bundled updaters, silent installs or BIOS flashing.

## 0.30 preset review

When Windows stores an unexpected value for a preference, preset review names the excluded setting and removes it from the proposed changes. Managed settings, read errors and damaged recovery records still block the operation. Undo never shrinks the saved selection. Window Snap now passes a consistent flag to Windows and verifies the result before reporting success.


## 0.26 local preview

Quick selections group promotions, Explorer history and suggestions, visual effects or background game recording. They replace unsaved settings selections for review. Guided setup first links to System Protection so you can create a Windows restore point. That step is optional and separate from Undo. Setup also prepares optional app and software queues. Final confirmation remains separate. Only settings can be transferred by JSON. Startup reviews now recognize 51 fixed registration names. Process name matches can filter the inventory and cannot authorize actions.


## 0.19 development

Green denotes on or allowed and red denotes off or denied. Gray includes defaults and unverified readings. The dots describe current preferences, independent of the pending action or whether the preference is recommended.

## 0.17–0.18 · execution map
Light adds Start suggestions and Settings offers. Medium also disables advertising ID, diagnostic-based offers and launch tracking. Heavy adds Explorer recent and frequent items, the taskbar End task command and always-visible scrollbars. The resulting 6 / 16 / 33 defaults become 6 / 15 / 17 with UI changes excluded. Customization options included in presets are summarized once and listed again at confirmation. Dismissing a profile cannot restore cleared usage history.

- **Customize Preferences** owns Windows and app colors, file extensions, hidden files, Game Mode, mouse acceleration, scrollbars, recommendations, taskbar alignment, Task View, Snap, search icon, Sticky Keys, Num Lock at sign-in, battery percentage on supported devices, the classic Outlook switch and the Explorer suggestions policy. Some builds still return Bing results. App sign-in, firmware and driver overrides are not implied by switches.
- **Startup and Start menu** turns any startup app of the current account off or on again (Run entries and the personal Startup folder). Only the Windows on/off mark changes, after a confirmation and with Undo. Entries for everyone and app packages are listed by name and state only, with a link to Windows Settings. Scheduled tasks and services are not listed. Hide the Recent section and Hide recently added apps flip the same per-user switches as Settings › Personalization › Start, with Undo. Pins are changed in Start itself. Open Start settings links to the Windows page. Look & feel can turn off search history on this device, the Search permissions switch.
- **PC Info** uses Windows [power plan enumeration](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powerenumerate), [duplication](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powerduplicatescheme) and [activation](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetactivescheme). Creation leaves a separate plan installed. Undo restores the previous active scheme.
- **Maintenance only** includes long paths, sign-in blur, verbose logon, activity feed and peer downloads. It remains unsigned and unenrolled.
- **Tools** provides guided Windows controls for temporary files, System Protection, location, search, widgets, optional software, browsers, notification settings, DNS, power and other system policies. No automatic driver blocking, BitLocker removal, RDP warning suppression, service lists, firmware or sleep-state overrides, third-party block lists, network protocol disabling or bundled optimizers. The [WinUtil reference](https://github.com/ChrisTitusTech/winutil/blob/main/config/tweaks.json) is a comparison source only.

## 0.16 · promotions and per-user privacy
**Reduce promotions** selects eleven existing reversible choices covering Start, suggested installs, OEM promotions, tips and Settings offers. It leaves existing pins, startup registrations and app packages intact. Windows may ignore individual values. Installed app removal is a separate confirmation.

Direct opt-in choices now include advertising ID, diagnostic-based offers, launch tracking, recent document tracking, Explorer recent files and Explorer frequent folders. The last two respect Include UI changes. Undo restores values, not the advertising identifier or cleared history. See [launch tracking](https://learn.microsoft.com/en-us/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services), [advertising ID](https://www.elevenforum.com/t/enable-or-disable-advertising-id-for-personalized-ads-in-apps-in-windows-11.3730/) and [personalized offers](https://www.elevenforum.com/t/enable-or-disable-personalized-offers-in-windows-11.7554/).

## 0.15 · quick selection
Overview groups changes under Essential, Advanced and Personalization. Hover or use accessibility help for the effect, risk and proposed state. Use **Apply settings only** for preferences alone. More tweaks opens Windows controls or explains exclusions. It never schedules a change. Privacy, power, DNS and app-specific settings stay manual. Security protections, service configuration, firmware overrides, third-party block lists and remote scripts remain out of scope.

Two opt-in visual changes are excluded when Include UI changes is off. [End task](https://www.elevenforum.com/t/enable-or-disable-end-task-in-taskbar-by-right-click-in-windows-11.14325/) uses the inverse of Hide taskbar End task, writing TaskbarEndTask = 1. This only exposes a command. Using it can discard unsaved work. [Always show scrollbars](https://compourri.github.io/essentials/dev/tweaks/customize-preferences/scrollbars/) sets DynamicScrollbars = 0. Both are current-user DWORDs with absent-value restoration. Availability depends on build and app.

## 0.14 development · customizable profiles
Light adds introductory tips. Medium also limits promotional installs, manufacturer apps and further offers, and shows extensions. Heavy adds transparency, taskbar alignment and background replay controls. The 4 / 13 / 26 defaults are independent of optional app removal. Switching off Include UI changes excludes taskbar, animation, theme, Explorer visibility and Snap controls. Only differences need writing.

Custom-only additions include showing hidden files, dark app and Windows themes, turning off Storage Sense, Snap and pointer acceleration. Visibility changes can expose unfamiliar files. Input changes can affect precision. Disabling Storage Sense may consume more disk space and disabling replay stops retrospective clips. No FPS gain is assumed. Registry behavior varies by build. Validate effective behavior as well as Undo.

References include [WinUtil definitions](https://github.com/ChrisTitusTech/winutil/blob/main/config/tweaks.json), [Windows preferences](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common), [SystemParametersInfoW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow), [capture behavior](https://www.elevenforum.com/t/enable-or-disable-record-what-happened-for-gaming-captures-in-windows-11.17900/) and [Settings destinations](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings). Tools provides manual routes for privacy, power, network, update and maintenance decisions. A shortcut does not apply or undo the change.

## 0.13 development · optional package removal

[WinUtil’s current presets](https://github.com/ChrisTitusTech/winutil/blob/main/config/preset.json) separate Minimal, Standard and Advanced from the default Appx list. [Its tweak definitions](https://github.com/ChrisTitusTech/winutil/blob/main/config/tweaks.json) cover additional system changes. DaDebloater11 uses its own allowlist. It never downloads WinUtil code.

|Requested area|DaDebloater11 behavior|
|---|---|
|Preinstalled Store apps|Light offers [News](https://apps.microsoft.com/detail/9wzdncrfhvfw). Medium adds [Solitaire](https://apps.microsoft.com/detail/9wzdncrfhwd2) and [Feedback Hub](https://apps.microsoft.com/detail/9nblggh4r32n). Heavy adds [To Do](https://apps.microsoft.com/detail/9nblggh5r558) and [Clipchamp](https://apps.microsoft.com/detail/9p1j8s7ccwwt). All start checked to keep.|
|Suggestions, promotions and desktop effects|Reversible per-user settings below. New app removal is a separate high-risk choice because data can be lost.|
|Privacy, location, background activity and recording|Windows Settings controls. No automated telemetry or browser policy edits.|
|Gaming, shell and startup|Game Mode and selected visual preferences. No global process, service, scheduler or boot modifications.|
|Windows AI, browsers, OneDrive and built-in components|Outside the five approved identities. No Edge, Copilot, OneDrive or Windows feature removal.|
|Network, updates and servicing|Diagnostics and explicit Settings links only. No DNS rewrite, IPv6 disablement, update suppression or new privileged repairs.|

Recovery uses the exact local package when available. Store reinstall can require a network connection or sign-in. Restore cannot recover local data. Windows may remove unused dependencies. Changes affect this account only. The profile does not deprovision other accounts.

## 0.12 development presets
Light turns off Start recommendations, Windows tips and the welcome experience. Medium adds two Start suggestion switches, suggested content in Settings, lock screen tips and automatic promoted-app installation. Heavy adds Explorer sync notices, Task View, flashes, the Show desktop corner and six motion effects. No changes to privacy permissions, Windows Update, security or installed apps.

Impact describes the extent of behavior changes. Risk describes potential disruption. The highest-impact setting limits future promoted installs. Moderate risks include losing sync provider and urgent taskbar notices or changing motion and dragging behavior. The previous registry value, including absence, or SPI flag is restored by Undo. Sign out if needed. No cleanup or performance result is guaranteed.

Sources include [WinUtil preset selection](https://github.com/ChrisTitusTech/winutil/blob/main/config/preset.json), [Microsoft's Start recommendations reference](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11) and [Win11Debloat's suggestions catalog](https://github.com/Raphire/Win11Debloat/blob/master/Regfiles/Undo/Enable_Windows_Suggestions.reg). Community-documented values may be ignored on newer builds. No external scripts are loaded.

## Phase 11 · Gaming
Both profiles set [Game Mode](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11) to On through the current user's `Software\Microsoft\GameBar\AutoGameModeEnabled` DWORD. Undo restores 0 or removes a previously absent value. An empty GameBar key may remain. An existing 1 is left alone.

|Profile|Additional settings turned off|Tradeoff|
|---|---|---|
|Focused play|Taskbar flashing and Show desktop corner|Urgent flashes may be missed. Sign out if needed.|
|Low motion|Menu, combo box and client animations|Transitions can feel abrupt. Apps vary in support.|

These are global account preferences. Test one profile at a time. No assumed FPS benefit. See [measurement protocol](BENCHMARKS.md).

## Phase 10
Install apps now queues selected packages in the order checked. Removing a package is still a separate Windows Settings operation. See the [catalog](CATALOG.md) for all 223 IDs. The [gaming research plan](BENCHMARKS.md) prioritizes active workloads over idle package counts. No automatic gaming changes, service edits, driver tweaks or process termination were added.

## Phase 9
The [WinUtil catalog](https://github.com/ChrisTitusTech/winutil/blob/main/config/tweaks.json) informed the taskbar review. Each setting is an independent per-user choice. No preset or third-party script runs.

|Preference|When off|Undo|
|---|---|---|
|Centered taskbar icons|Icons move left|Restore TaskbarAl or remove the new value|
|Taskbar flashing|Less visual interruption, requests may be missed|Restore TaskbarFlashing or its absence|
|Show desktop corner|Avoid accidental minimization, Win+D still works|Restore TaskbarSd or its absence|
|Tooltip animations|Tooltips can appear instantly|Restore SPI_GETTOOLTIPANIMATION|
|Animations inside windows|Reduce motion in supporting apps|Restore SPI_GETCLIENTAREAANIMATION|
|Show contents while dragging|Some windows move as outlines|Restore SPI_GETDRAGFULLWINDOWS|

Explorer may need a fresh sign-in to reflect these values. See the [Windows settings reference](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11) and [Win32 parameters](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow). No measured performance improvement is implied.

The first expansion added Telegram Desktop, VSCodium, Windows Terminal, Sumatra PDF, Brave, Postman, Figma, JetBrains Toolbox, Joplin, Logseq, Bitwarden and Zed. The catalog uses [Microsoft package manifests](https://github.com/microsoft/winget-pkgs/tree/master/manifests). A matching ID alone cannot guarantee successful per-user installation.

## Phase 8
|Option|Effect and tradeoff|Recovery|
|---|---|---|
|Task View button|Toggles the shortcut, preserving Win+Tab. Explorer may need a new session.|Restore the prior DWORD or remove it if originally absent.|
|Menu animations|Changes transitions for supported menus. Less motion can feel abrupt.|Restore SPI_GETMENUANIMATION state.|
|Drop-down animations|Changes sliding in classic combo boxes. Modern controls may ignore it.|Restore SPI_GETCOMBOBOXANIMATION state.|
|Smooth list scrolling|Changes classic list motion. Scrolling may feel less fluid.|Restore SPI_GETLISTBOXSMOOTHSCROLLING state.|
|Expert capture review|Review background recording if you never save recent clips. Disabling it loses that capability.|Record your original selection and restore in Captures.|
|Expert optional features review|Check unused components. Removal can break dependent tools and reinstallation may need downloads.|Record the feature name and reinstall through Settings if available.|

Only the first four use in-app Undo. These are interface preferences with no measured FPS benefit. See [Windows preference locations](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11), [SystemParametersInfoW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow) and [optional features](https://learn.microsoft.com/en-us/windows/client-management/client-tools/add-remove-hide-features). A documented read location does not guarantee future support for changing Explorer through the registry.

Install apps uses the [223 catalog entries](CATALOG.md) in Core/Software.cs. Review [WinGet install options](https://learn.microsoft.com/en-us/windows/package-manager/winget/install) and [source management](https://learn.microsoft.com/en-us/windows/package-manager/winget/source). Installer actions have no automated rollback.

## Phase 7 recovery review
The optional lab probe navigates between Gaming and Overview. A separate, opt-in guest test samples for ten seconds and exports a report to check file preservation. No performance conclusion follows from this sample. The upgrade fixture rebuilds the same source with a new file revision. Recovery compares the original registration and installed binary hashes. It cannot establish internal data migration or recovery of unrelated Store applications.

## Cleanup check

Counts removable apps, startup apps, promotions, tracking settings, leftovers and temporary files on this PC. Below 500 MB of temporary files counts as clean. Each open point has one button to the place where you decide.

## Phase 6 release review
No new tuning operations. Gaming and Privacy shortcuts require a supported, unmanaged device and a completed scan. Repeating a scan invalidates prior gaming hardware findings. The broker remains disabled in all packaging modes.

## Phase 4 gaming review
The [measurement guide](BENCHMARKS.md) defines the diagnostics and limits. Settings buttons navigate only. Compare AC and battery separately. Check rates at or below 60 Hz against display support. Multiple CPU efficiency classes justify leaving placement to Windows. Known overlay process names only indicate that a tool is running.

Review thresholds are average CPU at least 80%, commit at least 90%, available RAM below 1 GiB, mean disk queue at least two requests and system volume below 10% available. They trigger manual investigation only. Expert graphics guidance uses reported GPU busy time at least 90% of average interval as a prompt to test lower resolution. No automated repairs, tuning or inferred FPS gains.

Cache inspection checks D3DSCache and selected NVIDIA, AMD and Intel folders under local app data. Count top-level regular file sizes up to 2,000 files per folder. Folder presence and size do not prove cache validity. Preserve caches.

Phase 3.5 retains the five-family review list. Its separate maintenance path is disabled. A candidate would additionally require a removable Store registration, verified dependencies and an independently retained exact copy. Re-registration is conditional and local app data may be permanently lost. Never include these removals in automatic profiles.
## Phase 3 manual review
The five reviewed package families below were matched to Store package registrations on a Windows 11 26H2 PC. Inclusion only identifies a user-facing feature to consider. Removability, Store availability and recovery of local data remain unverified. No automatic profile includes these entries.

|Family|Keep when|
|---|---|
|Microsoft.MicrosoftSolitaireCollection_8wekyb3d8bbwe|Using the games or retaining local progress|
|Microsoft.BingNews_8wekyb3d8bbwe|Using news or alerts|
|Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe|Reporting issues or participating in Insider testing|
|Microsoft.Todos_8wekyb3d8bbwe|Using tasks or awaiting sync|
|Clipchamp.Clipchamp_yxz26nhyzhsrt|Editing video or retaining local projects|

Use the [current-user enumeration API](https://learn.microsoft.com/en-us/uwp/api/windows.management.deployment.packagemanager.findpackagesforuser) and [package dependencies](https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.package.dependencies). The graph reflects reported current-user package references only. It cannot establish the absence of all software dependencies. [Provisioned package enumeration](https://learn.microsoft.com/en-us/uwp/api/windows.management.deployment.packagemanager.findprovisionedpackages) requires administrator access. [Desktop registration metadata](https://learn.microsoft.com/en-us/windows/win32/msi/uninstall-registry-key) and [Run entries](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys) provide inventory only.

## System checks
Phase 2 adds no desktop optimizations. Layout, CompactLabels and SpaciousLabels are synthetic test identifiers with no mapping to Windows controls.
Review-only rules. No writes, privilege, reboot or rollback needed. See Core/catalog.json for fields. [Windows lifecycle](https://learn.microsoft.com/windows/release-health/supported-versions-windows-client) checked December 2026. Recheck before expanding support.
- Startup registrations and low system volume space have [Microsoft guidance](https://support.microsoft.com/en-us/windows/experience/performance-optimization/tips-to-improve-pc-performance-in-windows). Counts do not prove launch impact. Review individually. Preserve shader caches.
- High physical memory use warrants checking pressure over time. 90% memory and 10% free space are triage heuristics. Neither proves a bottleneck.
- Expert CPU sample is experimental. Repeat at idle and compare during play before attributing stutter. [GetSystemTimes](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes) includes idle in kernel time.
- [NVIDIA shader cache guidance](https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nv3D/Manage_3D_Settings_%28reference%29.htm) supports retaining compiled shaders. Allow game precompilation to finish. Driver changes can trigger rebuilding. Engine traversal stalls can persist.
- Defer Game Mode, capture, VRR, HAGS, windowed optimizations, overlay and power comparisons to controlled device trials. No universal settings.
- Reject generic HPET, timer, scheduler, affinity, core parking, TCP and boot edits without workload evidence. Reject page-file removal, standby purges, automatic service changes and registry cleaners due to lost functionality, cache or recovery risk. DNS changes cannot establish a frame-time benefit. Privacy controls require separate consent and edition checks.
## Phase 5 controls and diagnostics

- [Windows Settings destinations](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings) cover advertising, diagnostics, Start, notifications, activity, camera, microphone, location, account information, speech and typing. Stored user values are hints. [Privacy policy](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-privacy) and [diagnostic policy](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-system) can override them. Policy detection is partial. Use Settings to verify and restore prior choices. Restricting access can break calling, dictation and location features. No performance benefit assumed.
- [ICMP echo](https://learn.microsoft.com/en-us/dotnet/api/system.net.networkinformation.ping.sendpingasync?view=net-10.0) is path-specific. Filtering, route changes and small samples limit conclusions. No DNS, TCP, IPv6 or firewall changes.
- [Offline Windows Update searches](https://learn.microsoft.com/en-us/windows/win32/api/wuapi/nf-wuapi-iupdatesearcher-put_online) can miss new updates. Local event counts indicate past failures. No score or automatic repairs. The 10% free space gate is a conservative project heuristic. See MAINTENANCE.md for servicing evidence and incomplete reversibility.
