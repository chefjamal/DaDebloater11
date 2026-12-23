# Test matrix

## 1.0.0

Windows 11 Pro build 26300, offline guests, a lab build of the published app code. Each of these rounds passed, and the guest went back to its verified clean state:

- **Levels (HardOnly 33326022):** Light, Medium and Heavy stayed on through a restart and were undone, power plans and scheduled tasks included. Ending the app in the middle of a change and cutting the power left nothing half done.
- **Many options at once (BulkOnly aac5a7b9):** large sets and everything compatible in one step, then undone.
- **Random use (ChaosOnly bcf822ee):** random changes and Undo through a restart and power cuts. Registry values, services, boot options, scheduled tasks, power plans, network settings and hibernation were compared, and everything was back.
- **Everyday use (RegularOnly 777b8d79):** an app update, 57 settings on and back, a restart, a sign-out, a forced end and two power cuts.
- **Power cuts with 419 options on (BlastOnly 29d839d3):** six cuts, high-risk options included. No option was left on without Undo, all 518 originals came back and 7 of 7 health checks were good. Two boot options can lose a new value when the power fails right after they are turned on. Undo still works then.

**Repair screen after a power cut:** in the 24 cuts of CutsOnly 3a7df95a, from the third cut on every second one brought up the Windows repair screen first, 6 times in an idle guest and 5 times during changes. Each guest started at the second try, and all changes were undone. Repeated power cuts cause it, not the app.

**Installer:** every build checks that all 248 files unpack unchanged, that Windows resolves the right folder and that Windows older than 11 is refused. The native starter refuses to run outside its folder. With a planted .NET profiler path the app tried to open it and the starter did not.

**Normal suite:** 11,457 checks passed in Debug and in Release. Every option is applied, undone, refused at each write and interrupted at each write against an in-memory Windows. This is simulated evidence.

## Earlier guest rounds, before 1.0.0

These used older builds and smaller levels.

Real Windows 11 Pro, offline guests, lab builds only:

- **One by one:** 519 of 576 options turned on and were undone, 34 were already set, 19 are not available in the guest and Windows refused 4 without leaving a change (Widgets and news policies, AI background tasks, .NET 3.5 without its download).
- **Together through a restart:** 420 options were on at once. 417 held and Windows stayed healthy. Windows changed two itself (the OneDrive entry in Explorer, media sharing). Hiding the taskbar was lost with everything on, cause unknown. In the later bulk run it was on without the other options and held.
- **Second full round (TweaksOnly, incomplete):** 417 options on together, 417 held through the restart. Hiding the taskbar, the OneDrive entry and the rarely used services were left out of that set and checked in the bulk run. Two options were not back exactly at the end, both changed by Windows: the OneDrive entry and Smart App Control. The optional features stalled again.
- **Third full round (TweaksOnly, incomplete):** the only original not back at the end was the OneDrive entry in Explorer. Deleting restore points now works. Two component cleanups were refused because the features undone just before still needed a restart. The app now says so.
- **After Undo and another restart:** Windows switched Smart App Control off again. The option warns about that.
- **Each preset through its own restart (HardOnly, passed on the second guest):** with the new presets, Light, Medium and Heavy held every available option (41, 93 and 121), came back exactly in random order, and Explorer, Settings, Start and Search opened. Heavy still had the game recording policy in that run.
- **Interruptions (HardOnly):** in the passed run Undo repaired 16 kills and two power cuts. In an earlier run, after the second cut, GameDVR_Enabled was 0 without a saved original. The bulk run confirmed the cause: with only the game recording policy on, Windows sets that account value to 0 at a restart, and undoing the policy does not restore it. The policy is no longer in Heavy and its text says so.
- **Removals and cleanups without Undo:** 36 of 39 ran and Windows was healthy after the restart. PowerShell 7 is missing in the guest, Edge refused to uninstall, and deleting restore points failed because there were none (fixed). Most PC maker packages are not in the guest, so those actions had nothing to remove.
- **Fourth full round (TweaksOnly 13a249cf on lab package 1d7d428e, incomplete):** 415 of 416 options held together through the restart, 35 of 39 one-way actions finished and every original was back at the end. With OneDriveSync left out of the shared set, the OneDrive entry in Explorer came back too, so that option was the cause of the earlier miss. The one failure was Show every tray icon: Explorer writes its own hidden value as soon as Undo removes ours, and Undo reported that as an error. Undo now accepts it. The full round has to be repeated.
- **Fifth full round (TweaksOnly 563c8718, lab package 19602c02, first with every redesigned page): finished.** Every option that could be tested turned on, held through the restart and undid cleanly, including Show every tray icon.
- **Regular cycle 3c63ff2a (Verify030, lab package 1d7d428e): finished** through the restart, sign-out and both power cuts.
- **Repeated power cuts 693811dc (CutsOnly, package e7c90d01, alternating order): incomplete.** All 12 cuts with settings on needed a second start, all 12 idle cuts started at once, and Undo left nothing behind in all 24. The order cannot separate the settings from the Windows rule of two interrupted starts. The paired order in the next run can.
- **Lost Undo after a power cut (found by HardOnly 29105bcd, fix in guest test):** after the first cut GameDVR_Enabled, the classic menu key and the Gallery entry were on again without a saved original. The last two were still there after the second cut. The other 45 of 49 account options were back. .NET only writes a registry key to disk after a value is set, not after one is deleted, so the removal was lost while the deleted record was not. `RegistryDisk.Save` now writes both, and a test fails if Windows code uses the old call. GameDVR_Enabled has its own cause, described above.
- **Repeated power cuts (CutsOnly 693811dc, running):** in the first eight cuts every odd one ended in Windows startup repair and the next start worked. Undo restored everything each time and the registry file was complete. The repair logs read so far (cuts 1 and 5) show no failed check. Windows opens repair after two starts that are cut off early, which fits every second cut. The test changed settings only before the odd cuts, so it does not prove this alone. The next run changes the order in pairs. On screen, repair tries to connect to a network, which the guest does not have, and then shows "Your device ran into a problem and couldn't be repaired". This is the same screen as in the next point.
- **Windows did not start after a power cut:** in the third HardOnly run the guest showed "Your device ran into a problem and couldn't be repaired" after the second cut, during administrator changes of the Heavy preset. The presets, 16 kills and the first cut had passed. The run stopped after three minutes without an answer and the guest was reset. Windows was seen loading after Continue, but the reset came at almost the same moment, so that is not proof that it started. Two earlier runs with the same timing did start. The later CutsOnly round explains it, see Repair screen above.
- **Regular cycle (Verify030, passed on the second guest):** settings, presets, app removal, startup entries, power plan and Start switches through a restart and a sign-out, 20 kills and two power cuts, and the restored baseline.
- **Optional features:** adding six at once with Sandbox included stalled the restart in the container installer, because the guest has no virtualization. Windows dropped all six and stayed healthy. A first check meant to hide Sandbox and Hyper-V there trusted the firmware flag and failed. The check now reads the processor. In the third full round both were hidden, the restart took under a minute, and the other four features held and came back.
- **In one step (BulkOnly, passed):** twelve options, Light, Medium, Heavy and everything compatible. Every preset applied fully and every original returned, also after a restart. With everything on, 426 of 430 applied. The other four are the refusals above and two empty keys remained in places Windows protects.
- **Not testable there:** NVIDIA and AMD options and PC maker apps. The guest has none of them. The AMD values were read, not changed, on one PC.

Debug and Release each passed 11,392 checks including WPF navigation, with zero warnings. The simulated lab and release checks passed. Simulated coverage includes preview, change, readback failure, interruption and exact Undo for each of the 18 new settings, and removal and restore for all 70 optional apps. A read-only check on one Windows 11 Pro PC read every new setting. The guest cycle above ran the 18 new settings where the guest has them. The visible effect of each switch was not judged by eye.

## 0.39 Windows 11 Pro guest validation

The temporary lab-signed packages passed initial launch, in-place revision upgrade, recovery and clean exit on the disposable Pro guest. The standard-user probe exercised 39 preference round trips. Diagnostic-based offers was unavailable and skipped. Light, Medium and Heavy changed 6, 14 and 31 settings. The guest had 11 eligible packages. One matched the narrow test fixture list. It was removed, remained absent after reboot and was restored. The probe checked preset Undo, startup blocking against a control, active power plan persistence and restoration, the saved comparison and encrypted change history. Both local records could be cleared. The guest also qualified for an inactive Ultimate Performance copy.

| Guest observation | Before | Immediately after | After reboot |
|---|---:|---:|---:|
| Process count | 133 | 142 | 125 |
| CPU | 6.2% | 8.6% | 10.3% |
| RAM used | 1,811 MiB | 1,875 MiB | 2,602 MiB |

The table comes from the first run, which stopped when the recovery check after the second power cut failed to start. The lab script now replaces a guest task left behind by a power cut. A second run of the same packages passed every offline stage, including 20 forced stops and two power cuts that each interrupted a partly applied preset. Undo recovered all of them. The driver search completed with zero offers, and the ping and release checks passed.

The second run still ended as incomplete. The WinGet lookup helper stopped on an unexpected error after 24 minutes and kept no partial results, so catalog availability is unverified for 0.39. The network was disconnected and the original guest baseline was verified.

A separate short run used a rebuilt package that includes Our other apps. The app installed VS Code and Telegram through its queue, and both files and user registrations were confirmed. The app's own uninstall code then removed both after the operator confirmed each uninstaller window. The run ended as DesktopCycleVerified for this narrower scope, disconnected and with the baseline verified. The other 354 uninstall entries and the remaining installers are untested. The offline stages were not repeated on the rebuilt package. Its only product change is the Our other apps page, which was checked locally and not opened in the guest.

These are single observations at different times in one guest. Startup activity and virtualization affect the results. They cannot establish a speedup or a gaming benefit.

## 0.39 preview

Debug passed 6,769 checks, and Release with security analyzers passed 6,792 including read-only scan, loopback, WPF navigation and local PresentMon fixtures. The counts overlap. Both builds had zero warnings. The simulated lab and release checks passed. The WPF sheet renders 800 tiles and checks visible foreground pixels on each. It exposed thin brand marks and the previous 180-tile test limit. The corrected suite checks 500 distinct illustration geometries plus the publisher artwork.

Non-destructive checks cover the 356-ID uninstall restriction, user scope, confirmation refusal, invalid machine selections and refusal to start an unenrolled client. These checks use simulated actions. The live guest evidence above is separate. Production Maintenance, trusted publisher signing and physical hardware remain outside the verified scope.

## 0.38 local preview

Locked restore and Debug passed 6,754 checks. Release with security analyzers passed 6,777 checks with the read-only scan, loopback, WPF navigation and local PresentMon fixtures. The counts overlap. Both builds reported zero warnings. The simulated lab and release safeguards passed separately. These checks cover app list validation, catalog filters, scoped uninstall argument construction and refusal, mixed frame sets, history bounds, comparison serialization, review classifications and altered machine receipts.

No signing or disposable Windows 11 execution for this preview. Pending live checks include all 800 IDs, publisher installs and uninstall behavior, user history and data recovery after restart, new startup keys, task visibility, power and graphics differences and rollback. No FPS or process reduction claim follows from these tests.

## 0.34 Windows 11 guest testing

The signed lab pair ran on Windows 11 Pro build 26300. Initial launch, upgrade and recovery passed. The limited helper verified 39 individual preference round trips. Diagnostic-based offers had an unsupported value and was excluded. Light, Medium and Heavy changed 6, 14 and 31 settings respectively. One eligible inbox app was removed, remained absent after restart and was restored. The saved activity comparison survived restart. The disabled startup marker stayed blocked while its control ran. The active power plan persisted and was restored. The guest qualified for an inactive Ultimate Performance copy.

All three Start and search switches matched Windows Settings across reboot and sign-out. After Undo, a staged interrupted state using each original encrypted receipt verified that clearing a stale backup preserved the exact restored setting. Separately, 19 of 20 process interruptions and both hard guest power cuts caught partial presets. All original values were recovered and the Undo record cleared.

The final checkpoint restore passed the offline baseline verification after adapter removal. All 12 earlier checkpoints and the reused 0.30 checkpoint were retained.

The guest completed the Microsoft Windows Update driver search on three hardware rows with zero offers. No driver installation was requested. Positive matching, stale results and partial-search handling have local or synthetic coverage. This run does not establish driver availability on physical hardware, support for other Windows editions or performance improvements.

## 0.34 local build

Locked Debug passed 4,913 checks and extended Release passed 4,936, including the read-only scan, WPF navigation, driver filtering and PresentMon fixtures. Synthetic cases cover interrupted Start writes, backup corruption, conflicting updates, driver search errors, truncation and distinct chipset identities. The WPF test checks all 500 icon geometries and rasterizes 180 illustrations to verify visible strokes. Layout slots are checked at widths of 540, 610 and 920 device-independent units and four text sizes. Simulated lab and release checks passed. This local suite used no real registry writes or external driver lookups. Native monitor DPI transitions remain untested. See the separate guest results above.

## 0.33 partial guest cycle · 2026-12-21

The 0.33.0.0 lab package (d0f1dd4f, report dfc20844) ran on Windows 11 Pro build 26300 and ended Incomplete. The guest was not signed in again within twelve minutes after the sign-out stage. Rollback was verified (BaselineVerified). Before the stop, the three launches, 39 individual settings, the three presets, restart persistence with zero drift, app removal and restore, startup approval, power plans and the Start switches after the restart passed (Before30 and After30 8030). Not run on 0.33: the check after sign-out, the twenty killed changes and the two power cuts. The owner chose to publish without a rerun. Core and Windows, which hold the settings, removal and Undo code, are unchanged since v0.32.0-preview, where the full cycle passed.

The window smoke test opens Settings during a scan and requires the wait message to clear. It failed before the fix.

## 0.32 guest cycle · 2026-12-21

The 0.32.0.0 lab package (65035a24, report 977e646c) passed the full offline cycle on Windows 11 Pro build 26300 with DesktopCycleVerified and BaselineVerified. It repeated every 0.31 check. It then killed a process that was applying and undoing Heavy twenty times at random moments. Sixteen kills left settings partly changed, four found no pending change. Two hard power cuts of the guest both left settings partly changed. After every interruption the original settings and an empty Undo record were verified, with recovery only through Undo. Simulated tests stop each preset before every write in both directions (72 checks). Not covered: Windows 11 Home, build 26100, other languages, interrupted app removal, the five Look & feel switches and opening System Protection from guided setup.

## 0.30 guest cycle · 2026-12-21

Commit 29c9d62 ran in the authorized guest on build 26300 with the reused 0.30 checkpoint. Initial, upgrade and recovery launches passed. Before30 verified 39 individual settings and the Light, Medium and Heavy presets (6, 14 and 31 changes). Diagnostic-based offers (preference 36) was unreadable in the guest and correctly excluded. The run stopped at step 4 with receipt 815 when the second activity sample failed. The guest uses Hyper-V Dynamic Memory, so total physical memory changed between readings and the sampler rejected the set. Rollback was verified. Online checks did not run. Samples now report the largest total and keep per-reading bounds. Rerun the full cycle before publishing 0.30.

The rerun at fba939c (report 5e78fee9) passed every Windows-changing check: three launches, 39 individual settings with readback and Undo, all three presets, Heavy applied and restored after a verified guest restart with zero drift, the saved comparison across the restart and its removal. Ping and the GitHub release check passed and all 500 WinGet lookups returned. The live VS Code and Telegram batch stopped with code 310 (file or result checks). The adapter was removed and rollback verified. Store app removal remains untested because the guest had no eligible News, Weather or Tips package. The owner deprioritized WinGet batch validation. Future cycles run offline and target Windows-changing features.

The next offline cycle adds app removal and startup coverage. The helper now removes up to two reviewed inbox apps and requires them to stay removed across the restart before restoring them. Two seeded startup entries prove that a disabled entry does not run at sign-in while an enabled control does, then Undo clears the flag. The launch probe selects pages by automation ID so renamed pages cannot break it. Lab simulations reject a disabled entry that ran, a missing control run and an app that returned after the restart.

The offline cycle (report ac2de966, lab package ddd5d458 built from the working tree after 4891ee7) passed with DesktopCycleVerified and BaselineVerified. Eleven apps were eligible. One reviewed inbox app was removed, stayed removed across the restart and was restored. The disabled startup entry did not run at sign-in while the enabled control did, and Undo cleared the approval flag. All 39 settings, the three presets, restart persistence with zero drift and the comparison cleanup passed again. Not covered: Start layout and Recommended policies, power plans, the five Look & feel switches, sign-out without restart, other editions, builds and languages.

The follow-up cycle (lab package d52cb870) passed every earlier check plus the power plan round trip, the switch to a built-in plan and creation of an inactive Ultimate Performance copy (the guest qualified). It then failed with receipt 815 and 0x80070005 on the first Start Recommended policy. HKCU\Software\Policies grants standard and filtered administrator tokens read access only, so the non-elevated app can never write the Recommended policies or the ConfigureStartPins layout. The synthetic tests did not model this ACL. Rollback verified. Power plan persistence across the restart, Start pins and the sign-out stage were not reached.

After the switch to per-user Settings values, the cycle (report e413be91, lab package 358223db) passed with DesktopCycleVerified and BaselineVerified. The guest Settings pages read all three switches on before the change, off after it, off after the restart, off after a host-driven sign-out and sign-in, and on again after Undo. This confirms Start\ShowRecentSection, Start\ShowRecentList and SearchSettings\IsDeviceSearchHistoryEnabled as the Settings switches on build 26300. The active power plan persisted across the restart and Undo restored it. An inactive Ultimate Performance copy was created because the guest qualified. All earlier checks passed again. Not covered: the five Look & feel personal switches, other editions, builds and languages, and an interrupted change.

The 0.31.0.0 lab package (77f246a9, report 921e0f3b) repeated the full offline cycle with the same result: DesktopCycleVerified, BaselineVerified, and receipts 8030 before the restart, after it and after the sign-out.

## 0.26 local preview

Use synthetic process groups and an in-memory store for failed saves, stale revisions, replacement, cancellation, corruption, and restart simulations. Use the scan and UI switches for live read-only process readings and WPF navigation. The setup smoke test cancels at final review when eligible. Network response tests use JSON fixtures. No actual installation, removal, registry persistence, reboot or privileged operation is exercised on the development PC.


## 0.19 preview

Release commit 90f9580 passed 3,318 non-destructive Release checks, WPF navigation, simulated rollback and package checks. The public ZIP matched its SHA-256 checksum. Live Windows 11 validation of the new controls is pending.

Check both themes, current-state colors, absent gaming navigation, driver and specification filtering, and all eleven privacy rows. With a guest backup from 0.18, separately verify Overview Undo and receipt clearance before release.

## 0.18 development checks
Locked restore, Debug (3,296 checks), Release with security analysis and extended tests (3,316 checks), WPF navigation, read-only scan, lab simulation, release tests and unsigned ZIP/MSIX packaging passed. Layout renders were reviewed locally. Startup flag handling, layout filtering, machine rollback, all 32 power eligibility combinations, active plan drift, interrupted plan activation and restoration were tested with synthetic state. Live user changes, power plan creation, re-login, package removal and elevation remain unvalidated pending the combined disposable Windows 11 test.

## 0.16 development checks
Locked restore, Debug (3,211 checks), extended Release (3,231 checks including WPF, read-only scan and fixtures), lab simulation, release scripts and unsigned package validation passed. The sandbox denied a simulated maintenance pipe. The normal Windows rerun passed. Tests cover each of 50 fake package families, bulk removal with reverse-order restoration, frozen maintenance indexes and promotion Undo. Microsoft metadata matched 48 Store IDs. Neither the two Teams family links nor actual uninstall, restore, policy effects or registry writes were live-tested.

## 0.15 development checks
Locked restore, Debug (2,930 checks), extended Release (2,950 checks), simulated lab, release tests and unsigned packaging passed. Tested three-column selection, appearance filtering, all-preference simulated recovery, offline icon construction, Steam and VLC artwork, and the empty selection path in App inventory. No confirmation of a live uninstall or settings change. Verify actual Windows package icons, taskbar behavior, scrollbar behavior, removal and recovery separately in an authorized guest.

## 0.14 development checks
Locked restore, Debug (2,888 checks), extended Release (2,908 checks including read-only scan, WPF and PresentMon fixtures), simulated lab, release tests and unsigned ZIP/MSIX packaging passed locally. Coverage includes preset filtering, custom selections, old backup decoding, simulated recovery and fixed WinGet arguments. No live changes, network diagnostics or deployments. Before release, test the new controls and Undo across restarts, actual WinGet scope matching, Store recovery and Tools destinations on supported Windows clients.

## 0.13 development checks
Debug passed 2,150 checks and extended Release passed 2,170 with locked restore, WPF navigation, read-only scan and PresentMon fixtures. The lab simulation and release script checks passed. Synthetic package cases verify tier membership, keeping every other app, identity drift, duplicate or untrusted requests, missing dependency evidence, management, nonremovability, lost or substituted receipts, interrupted removal, retained recovery after registration failure and external reinstall reconciliation. UI checks toggle a keep checkbox only if eligible apps are present. They never confirm deployment.

No live uninstall or registration occurred. Verify current-user removability and Store availability on real Windows builds, local registration with and without retained dependencies, Store fallback and confirmation behavior in a future authorized disposable lab. No guarantee of local data recovery.

## 0.12 development checks
Locked restore and both builds passed with zero warnings. Debug passed 2,107 checks. Extended Release passed 2,127 including scan, WPF navigation, preset previews, filtering and PresentMon fixtures. Synthetic preference tests cover all three presets, write failure at each step, retries and recovery. The mock installer queue covers all 258 entries. Release and simulated lab checks passed. Local unsigned packaging passed.

The 35 additions were checked against Microsoft WinGet manifest metadata. No new installer, machine UAC flow, preset or new preference was exercised live. No new VM cycle was run. Require separate authorization and live verification before release.

## Phase 11
- Local locked restore, Debug (1,683 checks) and extended Release (1,703 checks including navigation, scan and PresentMon fixtures) passed with zero build warnings. Lab simulation and release checks passed. Synthetic tests include lost backups, forged plans, failures during each write and Undo, external changes, CPU grouping and mismatched trials.
- The offline Windows 11 build 26300 guest passed on 2026-12-20. The limited desktop probe compared independent registry and SPI reads before, during and after both profiles, verified journal removal, and confirmed one ten-second sample per side for Focused play. The ten individual preferences and installer cancellation passed. Packaged launch, upgrade from 0.11.0.0 to 0.11.0.1, recovery launch and checkpoint baseline verification passed. The broker stayed disabled.
- A single pair verifies the workflow only. Hardware FPS, game-specific effects, other builds and post-sign-in visuals remain unverified.

## Phase 10
- [x] Local locked restore and both builds passed without warnings. Debug passed 1,612 checks and extended Release passed 1,632 including WPF, scan and PresentMon fixtures. Synthetic queue tests covered all 223 entries, forged and duplicate rows, snapshot ordering, replay, ordinary failure, guard failure, pre-cancellation and stop after the current app. The lab and packaging scripts passed.
- [x] On 2026-12-20 the Windows 11 build 26300 guest passed all ten preference round trips, preview cancellation, three packaged launches, 0.10.0.0 to 0.10.0.1 upgrade and original registration and binary recovery.
- [x] With temporary network access, exact Microsoft WinGet show queries returned zero for 223 of 223 expected IDs. No IDs were missing, substituted or duplicated. The limited helper selected Visual Studio Code and Telegram Desktop through the portable lab UI and confirmed one two-app review. Both returned completion and had the expected new executables and user registrations. Both reverse-order WinGet removals succeeded. The helper verified absence before checkpoint rollback. The temporary adapter was removed and the restored guest baseline passed. The broker was not run.
- [ ] The remaining 221 packages were queried only. Publisher behavior, other builds, residual user files and game performance on physical hardware remain unverified. The signed lab copy uses the same desktop source as the unsigned download.

## Phase 9
- [x] Final catalog build passed 1,603 Debug and 1,623 Release checks locally. Tests include exact allowlisted arguments, forged entry rejection, category filtering, multi-word searches and WPF navigation. Both PowerShell test suites passed.
- [x] After the live run, all 223 IDs in the expanded catalog matched Microsoft's signed source2.msix index. Each expected download host appeared in its corresponding manifest. No additional vendor installers were downloaded or run.
- [ ] The online VM report below covers the original 22 IDs only. The later 201 additions, category UI and updated lookup probe have no live VM results.
- [x] Local locked restore, Debug and Release builds passed without warnings. Debug passed 753 checks and Release passed 773 including scan, WPF and PresentMon fixtures. The 18 lab test groups and 10 release checks used no guest installations.
- [x] On 2026-12-20 the Windows 11 build 26300 guest passed all ten portable preference changes and exact restorations through the signed limited helper. It canceled a desktop install preview. The packaged app passed launch, upgrade from 0.9.0.0 to 0.9.0.1, removal and original registration and binary recovery.
- [x] Offline limited-token tests installed VS Code 1.151.1 and Telegram Desktop 7.5.3 using the pinned x64 user installers. Both showed the expected user registration, app binary and uninstaller. Both vendor uninstallers completed and those indicators disappeared. No third-party app was signed into.
- [x] After the offline tests, 22 exact WinGet show queries returned zero. The reported IDs matched all 22 catalog IDs. The temporary network adapter was absent before restore and after the baseline check. The original guest baseline was verified and the broker remained disabled.
- [ ] This did not test a complete online desktop download and installation, the other 20 vendor installers, all possible leftover files, app usability, visual behavior after sign-in or performance gains. The portable guest copy used signed lab binaries built from the same source as the unsigned ZIP.

## Phase 8
- [x] On 2026-12-20 the offline Windows 11 build 26300 guest passed the revised 0.8.0.0 lab cycle. The limited helper independently observed Task View, menu, combo and list state changes and exact restorations in the portable lab copy. It canceled the Discord preview. Packaged activation, 0.8.0.1 upgrade, removal, original binary recovery and checkpoint rollback passed. The broker stayed disabled. This exercised signed lab files from the same source as the unsigned ZIP.
- [x] [Windows CI](https://github.com/chefjamal/DaDebloater11/actions/runs/50607206376) passed 643 Debug and 643 Release checks per runner on Windows Server 2022 and 2025.
- [x] Local Debug passed 643 checks. Release passed 663 with WPF navigation, read-only scan, loopback and PresentMon fixtures. Synthetic tests cover exact originals, absent Task View state, missing backup, interrupted write, drift, malformed source metadata and forged catalog entries. Lab and release script checks passed.
- [x] Read-only local export of the installed Microsoft WinGet source matched the expected name, URL, type and package identifiers. No host install or preference change.
- [ ] Online package installation, license prompts, uninstall residue, edition matrix and post-login visual effects remain unverified.

The first 26300 packaged preference test failed at step 22. The independent process did not observe the changed Task View value. Checkpoint restoration passed. Settings now require an unpackaged process because package registry virtualization can make self-readback unreliable.

## Guided cleanup
- [x] Tested fixed destinations, missing and managed scan refusal, stale row rejection, group filters, session-only review progress and isolation from the removal plan. WPF smoke opened Debloat, switched to Guided cleanup, filtered the sections and returned to the inventory. No settings URI was launched in normal tests.
- [ ] Verify individual Windows Settings routes across supported editions. No automatic changes, measured speedup or validation of a third-party preset is claimed.

## Preview 2 live report preservation
- [x] On 2026-12-20 UTC the isolated Windows 11 build 26300 guest passed the automated cycle at e79efd4. The signed initial app used Performance to measure for ten seconds and Save to profile to export schema 1 with one system run and ten readings. The report filename and SHA-256 stayed unchanged through in-place upgrade, removal and recovery. The final VM restore verified its absence.
- [x] The four project files changed revision and hash on upgrade from 0.7.0.0 to 0.7.0.1. All four recovered hashes matched the initial files. The helper verified activation, page navigation and clean exit three times. The guest read back the registry marker. The broker remained NotRun. Same-source revisions do not test migration between different data schemas.
- [x] Two earlier automated attempts using the file picker ended Incomplete at dialog lookup and report verification. Both restored the baseline. The successful test used the new profile action. Automated file picker export remains unverified.
- [x] Re-downloaded the private preview 2 portable ZIP and checksum and compared both with build outputs. The unsigned ZIP SHA-256 was 56C4F09D1F1553A38EB36D4ACBDD261E15C1BC4049B6F51C4BD5261CA9EB8F51.

## Phase 7
- [x] Rebuilt the desktop from the release commit, ran 569 Release checks and verified both private assets by downloading them again. Offline tests rejected 13 unsafe storage and media cases.
- [x] After restart, verified live Generation 2 provisioning, Secure Boot, virtual TPM, four virtual processors, 8 GiB RAM, one new VHDX, DVD first and no network adapter. Hyper-V reported the VM running. The first boot reached the UEFI summary.
- [x] Windows setup completed. Confirmed guest x64 Desktop Runtime 10.0.16, no network adapter and no mounted media before the cycle. PowerShell Direct reconnected after production checkpoint restore.
- [x] Local Debug and Release, 569 checks each. Reopened the encrypted in-memory package ledger across fresh simulated authorities. Tested lost payload, deployment interruption, failed restore point closure and failed final record. Verified restoration of synthetic registration identity and refusal of repeated restoration.
- [x] Seven injected servicing journal write failures. Rejected altered checkpoints, bad keys, changed receipts, cross-user advancement, replay and invalid terminal states. No real repairs.
- [x] Checked 11 rejected machine configurations and seven simulated lifecycle paths. Verified lab MSIX identity, signer, checksum, previous version refusal and unsigned path refusal. Confirmed all four private package checksums.
- [x] Live Windows 11 x64 10.0.26300, 2026-12-19 UTC. Lab/Invoke-DisposableVM.ps1 at 55dc067 recorded DesktopCycleVerified for lab MSIX 0.7.0.0 (SHA-256 CEF702F0E674A988E4F2F519B740C44A1C15E73EC94ED39C7D5E8FC3C7F82A63). Verified guest test certificate trust, HKLM digest readback, registration and project signatures, current-user removal and reinstall. After restoring the production checkpoint the same OS build passed baseline checks including absence of the app, signer, staging folder and registry marker. Broker was NotRun.
- [x] Built and verified the paired lab packages. The upgrade fixture changes only the MSIX revision. Tested wrong publisher, wrong revision, unrelated disk, unverified restore and incomplete evidence rejection with synthetic inputs.
- [x] Observed initial interactive launch on Windows 11 build 26300. Operator confirmed the UI and the script verified the executable path, interactive session and owner SID before the close prompt. Both interrupted attempts produced Incomplete reports with BaselineVerified after VM restore. The reports do not identify the last completed launch phase.
- [x] Automated live run on Windows 11 x64 build 26300, 2026-12-19 UTC. The lab helper verified activation in the signed-in session, package full name, responsive window, Gaming and Overview selections and clean exit on the original 0.7.0.0, in-place upgrade 0.7.0.1 and recovered 0.7.0.0. The exercise verified removal of the upgraded registration before reinstalling the retained original and checking its exact identity. The report recorded RegisteredUpgradedRemovedRecovered, OriginalRegistrationAndLaunchVerified and all three launches in order. The subsequent checkpoint restore recorded BaselineVerified. The privileged marker was read back. Broker remained NotRun.
- [x] Checked the three digests and signer against local build artifacts. Independently exercised synthetic rejection of reordered, missing and repeated phases, altered helper hashes and unexpected archive entries. The app archives excluded the probe.
- [ ] Check missing-runtime handling separately. The revision-only upgrade used identical application binaries. Data migration, user-file recovery and recovery of unrelated applications remain outside this result.
- [ ] Complete the independent maintenance review, signing and provisioning, then run the Phase 3.5 and Phase 5 guest matrices. No synthetic check qualifies as live broker evidence.

## Phase 6
- [x] Local Windows 11 Pro x64 26H2 build 26300.10253, .NET Desktop 10.0.16 and SDK 10.0.405. Debug and Release each passed 529 tests. UI automation exercised light/dark switches, 840×560 and 1280×820 windows, navigation and rescan invalidation. The extracted unsigned ZIP launched and closed with exit code zero.
- [x] Simulated all 44 release and edition pairs in the product allowlist at and after expiry, plus server, unsupported architecture, unknown build and management restrictions. These are policy tests.
- [x] Verified ZIP and MSIX contents, unpacked MSIX, checked lab signature, and confirmed rejection of changed, missing and duplicate files, missing signatures and incomplete production signing inputs. No trust anchors added.
- [ ] With trusted signing in authorized snapshot VMs, test fresh install, launch, repair, upgrade, same version, downgrade refusal, removal, missing desktop runtime, multiple users, interrupted installation, invalid signatures and protected policy. Compare file system, registry, Start entries, tasks and services before and after uninstall. Keep user exports intact.
- [ ] Validate actual Home, Pro, Education and Enterprise across supported releases, non-English profiles, keyboard navigation, high contrast, multiple monitors and real per-monitor scaling. Complete the hardware and recovery matrix below.

## Phase 5
- [x] Local Debug and Release with eleven Settings destinations, stored preference mapping, adapter queries, local health findings, offline update metadata, ten loopback echoes and WPF navigation. No Settings changes or public probes.
- [x] Synthetic consent refusal, expiry, cancellation, overlap, malformed replies, loss and jitter gaps, repair frames, nonce replay, health gates, interruption, restore point failure, backup refusal, verification order and restart outcomes.
- [ ] Check the actual Settings pages on supported personal and managed Windows editions. Exercise missing providers, high contrast, DPI, VPN, IPv6-only networks, captive portals and authorized external targets with packet capture.
- [ ] After signed provisioning in snapshot Windows 11 VMs, verify broker identity, native loading, DISM policy and offline behavior, SFC results across locales, UAC refusal, no-op healthy scans, corrupt images, missing sources, System Restore and recovery from independent backups. Interrupt each stage and reconcile protected records before retry.

## Phase 4
- [x] Local Debug and Release with CPU, memory, disk, queue, GPU, display and cache probes, WPF measurement, frame import and navigation.
- [x] Check known interval series, spike positions, short tails, mixed captures, malformed CSV, missing data, CPU topology records, cancellation, spread, export privacy and protected file destinations.
- [x] Compare public PresentMon default, v1 and v2 test data with independent sums for one stream.
- [ ] Test live laptops on battery, multi-group CPUs, multi-GPU and multi-display PCs, actual event 100 and 101 access, scaled layouts, Settings navigation and restricted permissions. Compare controlled repeated real game captures with an independent analyzer.

## Phase 3.5
- [x] Local non-destructive tests cover request framing, unauthorized process rejection, installation ACL policy, review binding, stale nonce rejection, consent, encrypted records, journal mutation, fault injection, verification and interrupted-state reconciliation.
- [x] Verify read-only Appx eligibility and desktop smoke locally. Confirm package isolation.
- [ ] In a separately authorized disposable Windows 11 x64 VM, record edition, build, account scopes, snapshot ID and signed artifact hashes. Use synthetic app data and a recovery checkpoint. Revert and verify the snapshot after each destructive scenario.
- [ ] Validate signed installation, protected keys, owner and ACL checks, signer pin, offline trust, expired and revoked signatures, startup environment and DLL search paths. Test UAC denial, a different administrator, multiple sessions, rejected network peers, replay, stale clients, locked files and concurrent operations.
- [ ] With the exact version retained in a second test account, exercise removal and re-registration for each reviewed family. Compare both accounts, provisioning, data loss, dependencies, package status and launchability after reboot. Verify unretained, changed, nonremovable, managed and protected entries are blocked.
- [ ] Validate actual restore point begin and end behavior, registry flush failures, journal corruption, process exits at every boundary, interrupted deployment, alternate package versions, feature updates and missing payloads. Complete the existing regression matrix before enabling release builds.

## Phase 3
- [x] Match current-user inventory count with Windows. Exercise live package dependencies and desktop enumeration.
- [x] Reject lookalikes, unknown identities, unsupported package states, stale selections, incomplete scans, protected components, dependency conflicts, mixed requests and managed systems.
- [x] Run WPF inventory navigation, filter, selection, review and clear on a PC with optional candidates. Verify archive file hashes.
- [ ] Compare provisioned inventory with Windows in a disposable VM. Exercise restricted policies, offline accounts, different languages, Store changes during a scan and several Windows editions.

## Phase 2 automated checks
- [x] Simulate policy and identity changes, forged, declined, expired and replayed reviews, invalid types, dependencies and conflicting operations.
- [x] Exercise failed backup readback, all nine checkpoint failures, four post-write interruptions, verification failure, cancellation, no-op behavior and drift during apply and rollback.
- [x] Exercise Windows DPAPI, exclusive access, corrupted and reordered records, missing tails, invalid markers, hard links and cross-session substitution.
- [x] Exit a test child with an outstanding intent. Discover and reopen in the parent and restore a reconstructed in-memory target. Real machine settings are untouched.

Record edition, build, architecture, processor topology, GPUs, power state, test version and observed results. Treat unchecked items as pending.
## Read-only preview
- [ ] Standard user startup, no elevation or network prompt. Test 100%, 150% and 200% DPI, keyboard focus, light and dark themes.
- [ ] Scan twice, cancel during a probe, close while scanning, simulate denied reads. Confirm unavailable fields and no stale changes.
- [ ] Compare CPU, GPU driver, RAM, storage, startup registrations, power and security signals with Windows tools.
- [ ] Verify unknown builds, managed devices and unavailable checks skip suggestions. Toggle Expert and search by category and risk.
- [ ] Run on Home, Pro, Enterprise and Education with Intel hybrid and AMD CPUs, integrated and dedicated graphics, laptop AC/battery, desktops and VMs.
## Future writes — authorized disposable snapshot VMs only
- [ ] Baseline boot, login, Start, Search, Windows Update, Microsoft Store and Windows Security.
- [ ] Network connectivity, audio, Bluetooth, printing, sleep, hibernation, GPU drivers and controller support.
- [ ] Steam, Epic, Game Pass, Xbox services, Battle.net, EA, Ubisoft, Riot and anti-cheat compatibility where supported.
- [ ] Reject forbidden operations, untrusted IPC, unsafe paths, reparse points, backup tampering and interrupted writes.
- [ ] Force backup and verification failures. Compare original state after individual and session rollback. Simulate crashes at each journal step.
- [ ] Repeat optimization, reboot, simulate external changes and Windows feature updates. Verify drift detection and recovery.
- [ ] Record repeated baseline and changed workload measurements per PROJECT_SPEC.md.
