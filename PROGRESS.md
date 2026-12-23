# Public preview handoff

The version is 1.0.0. Parts below still say 0.40 for the same work. The README download links point to v1.0.0.

`ITweakHost.SaveToDisk` runs before a saved original is removed. `RegistryDisk.SaveSystem` flushes SYSTEM, SOFTWARE, the boot store and the system drive for kinds that are changed through Windows tools. Game recording and background capture are one option now, and Windows/LiveDesktop.cs tells the running desktop about changed animation, mouse and window values.

## 0.40 local handoff

Unlocked local build: the owner runs `dotnet build Desktop -c Release --no-restore -p:LabAdmin=true`, so administrator options work there. The public ZIP, MSIX and EXE stay locked and Package.ps1 refuses that flag. The installer carries administrator options by owner decision. Build Release again without it before packaging. TweakCatalog.Optional holds 66 administrator options that Heavy lists unticked. Another 117 are in no level: opposites, one-of-many choices such as DNS, extras such as Hyper-V, and options that take away protection.

README, screenshots and the other documents describe 0.40. The README download links point to v0.40.0-preview and work only after the release, so do not merge to main before publishing. After the final guest test, update "What hasn't been tested" in README.md and the top of QA.md. The pictures come from the private renderer with made-up apps and an empty registry file in place of the account.

Installer: Release/Build-Installer.ps1 with Release/MsiWriter.cs, about 53 MB, 248 files, see RELEASE.md. Windows/ProtectedInstall.cs guards the installed administrator step. Checked by rehearsal, unpacking and tests only. The real install belongs in the final guest test. Elevate is the native starter for the administrator step, outside the solution and built with the installer only. Tests compile its CleanStart.cs. The lab run SetupOnly covers the installer, the drive buttons, Home levels with tweaks, Recommended, a startup switch and the Restore page. Lab/BootEvidence.ps1 saves more when the guest does not start. Both are checked with synthetic evidence only and have never run in a guest. The optimize button is not tested, only Analyze all.

Search: Core/Finder.cs ranks, Desktop/SearchPanel.cs lists what can be found and opens it. A new page, setting or tweak is found by itself. A new privacy topic needs a line in PrivacyPlaces. MainWindow.LevelSize is the one count of tweaks per level. AppReview.Join shows an app and its startup entry as one row, by name and for display only. The actions that deleted all restore points and turned System Restore off are gone by owner decision. Do not add them back.

Your drives on Tools: Core/DriveCare.cs holds the states, Windows/DriveCare.cs reads the saved results and starts defrag.exe, Desktop/DrivePanel.cs shows them. Tests cover the reading, the wording and the fixed arguments. Neither button has run yet, so both belong in the final guest test, including No at the permission prompt.

Third layout pass: Desktop/Themes.cs holds the palettes and MainWindow.UseTheme, Windows/SavedTheme.cs remembers the name. Look.xaml must match the first palette, and tests check the contrast of every palette. Desktop/ProgramLook.cs and Windows/ProgramFile.cs give Running programs its icons and names. Recommended is a selection across the topics in ActionsPanel, not a topic. Rows of the Interruptions topic (Nag) apply a tweak from Core/Annoyances.cs or the Sticky Keys feature and leave the level that Home can undo. These switches, the new tweaks and the optional tweaks next to Heavy have not run on real Windows and belong in the final guest test. Presets hold 51, 132 and 231 tweaks, of which 21, 51 and 87 work without administrator rights. Debug and Release each passed 11,371 checks.

Second layout pass: Home has PlanPart radio buttons with SettingsPane, TweaksPane and AppsPane (DebloatPresets.cs, HomeTweaks.cs). Desktop/RestorePanel.cs is the Restore page. Core/Cleanup.cs and Desktop/CleanupPanel.cs count what is left, FreeSpace only reads sizes. Desktop/LookPicture.cs draws the Look & feel pictures from the current state. Windows/PeripheralScan.cs and LogitechNames.cs list plugged-in products, Core/Peripherals.cs drops generic names. PersonalSettings.ToggleAppStartup changes the State value of a startup task in an app package of this account and has only been built, never run: it needs the final guest test, like Apply and Undo from Home and Restore.

Latest layout pass: LiveCard shows only on BackgroundPage (System activity) and draws with Desktop/TrendChart.cs. Setup tiles are in ToolSetup on Tools and SetupFromTools returns to Home before the dialogs. UpdateButton, UpdateNote and UpdateGet are in the sidebar footer. ActionsPanel rows use the shared Switch style with a one-way IsChecked, so Preview resets the switch until the change is read back. TopicChips filters by topic. ShellPanel.ShellSwitch does the same for startup and Start. Windows/AppUses.cs reads the ConsentStore of the current account for Privacy. Newer Windows builds keep use dates in a protected database, so AppUse never says that an app was not used. Debug and Release each passed 11,290 checks. No guest run covers these changes yet.

Use `RegistryDisk.Save` after every registry change in Windows code, never `RegistryKey.Flush`, which skips deletes. The redesign keeps shared colors, text styles and buttons in Desktop/Look.xaml and icons, risk labels and tiles in Desktop/Look.cs. Reuse them instead of setting colors on a page. Lab package 19602c02 has every redesigned page and the tray icon Undo fix. It lacks the Running now sorting, the full startup list with Turn off for every account entry, and the driver page wording. The startup change needs a new lab package and a Verify030 run: Activity30 now also covers an unknown Run name and a Startup folder file. Next: guest rounds on that package, then new README screenshots at release.

Branch codex/release-040, not published. Core/Preferences.cs and Windows/PersonalSettings.cs hold the 18 new settings, with saved numbers 41 to 58. The selection mask has room for four more. Core/ProfileApps.cs holds 97 apps. Core/TweakCatalog.cs, TweakExtras.cs and TweakChoices.cs hold the All tweaks list (583), Core/OneWay.cs and Windows/OneWayActions.cs the 37 actions without Undo, Windows/TweakKinds.cs the setting types that are not plain registry values, Core/Tweaks.cs the save, verify and Undo engine, Windows/TweakSettings.cs the Windows side, Windows/GraphicsCards.cs the card detection and AMD driver access and Desktop/TweaksPanel.cs the page. Machine tweaks need a LabAdmin=true build. The runner's TweaksOnly switch applies and undoes every tweak in the guest across four restarts. On the second guest, BulkOnly applies whole sets in one step and HardOnly keeps each preset through a restart, undoes it in random order, kills the change eight times per side and cuts the power twice. Restart detection uses a volatile registry key, because UtcClock moves the guest clock by hours. Rebuild Release without LabAdmin after packaging the lab. Update docs/debloat-comparison.md when either list changes. Before release, run the offline guest cycle with a 0.40 lab package. See QA.md for what has run on real Windows. NVIDIA and AMD options cannot be tested in a guest. The AMD values were only read on one real PC.

Owner decision, 22 December 2026: no more guest rounds until the app is finished. Then one final test on the finished package: TweaksOnly, HardOnly, CutsOnly, BulkOnly, SetupOnly and Verify030, including startup Turn off, the Recommended category, presets beside single changes, Home levels with their tweaks and the start failure after a power cut. The release waits for it. The fifth HardOnly and the Verify030 and BulkOnly rounds on 19602c02 were cut short for this and prove nothing.

Home applies the tweaks of the chosen level after its settings (Desktop/HomeTweaks.cs). Windows/HomeTweaks.cs saves the names Home turned on beside the recovery records, so Home can undo them together and leaves ones turned on by hand alone. Each tweak keeps its own original. Tests cover the choice and the page. The write path has not run yet and belongs in the final guest test, unlocked and as a standard user.

## 0.39 guest run handoff

Run ab608629 stopped at the second Recover30, before the probe started. Lab/Software.ps1 now replaces a Recover30 task left behind by a power cut, Test-Lab covers it and the runner logs why it stopped. Run 807af8df then passed every offline stage, the driver search and Network30, and verified the baseline after restore. Its Catalog stage returned 1, an unhandled exception in the probe. SoftwareProbe.Lookup now records an error code per ID and retries, instead of losing all results. The lookups were not repeated.

The new BatchOnly switch runs just the live VS Code and Telegram install and uninstall on the reused checkpoint. Run b03fa1f8 passed with it on lab package aed5c7d9. An operator must confirm each uninstaller window in the guest. Still open for 0.39: the 800 lookups, the other uninstall entries and opening Our other apps in a guest. 0.39 is published as v0.39.0-preview.

## Our other apps handoff

Core/OurApps.cs holds the three entries. Update the version, address, size and SHA-256 together when an app releases. ClearScan has no GitHub release, so its link is pinned to the commit that added the EXE. The usage widget has no build and links to its install guide. If it gets a release, add a version and digest. The page opens the browser only. See SECURITY.md before adding any in-app download.

## 0.39 release handoff

The local preview adds a constrained desktop handoff to machine review, 356 supported WinGet removal IDs and offline artwork for all 800 entries. The public EXE and ZIP are unsigned. Signing, enrollment, protected installation and live guest testing remain pending. See [Maintenance](MAINTENANCE.md) before attempting enrollment. Never treat a completed desktop review as proof of a machine change.

## 0.38 local handoff

The combined 0.35–0.38 work was published with 0.39. See [roadmap](ROADMAP.md) and [catalog](CATALOG.md). Do not publish raw evidence or keys. Keep privilege enrollment disabled. No new VM, signing, installer or online catalog execution is claimed. Preserve the existing guest chain. The guest launcher still pins earlier versions. Review its version and evidence gates before a future authorized run. Obtain fresh destination-specific consent before guest networking.

## 0.34 release handoff

The full 0.34 cycle passed on the disposable Windows 11 Pro guest including recovery after two power cuts, Start receipt cleanup and a complete Microsoft driver search with zero offers. The temporary adapter was removed and the original guest baseline verified. The public EXE and ZIP remain unsigned. Keep future driver checks opt-in. The next live test should exercise a positive update offer on authorized hardware. See [QA](QA.md) for exclusions.

## Layout handoff (included in 0.34)

Layout only, on branch tidy-layout. Desktop/ColumnStack.cs replaces UniformGrid for PickRows and ManualRows so each column keeps its own height. Text in list templates needs its own TextWrapping because it does not inherit the window style. Driver rows use a fixed button column. No setting, removal or Undo code changed, so no guest run is needed.

## Signing handoff

The owner chose the MIT license and SignPath Foundation signing. LICENSE, THIRD-PARTY-NOTICES.md, CODE_SIGNING_POLICY.md, .signpath/artifact-configuration.xml and the manual Release workflow are in place. The owner still has to apply at signpath.org, create the SignPath project, policy and artifact configuration and add the SIGNPATH_API_TOKEN secret and SIGNPATH_ORGANIZATION_ID variable. The workflow's unsigned packaging passed a local dry run. The signed path is untested until approval. The README states that signing is planned. Change it to the full SignPath attribution with the first signed release. Desktop/Marks.txt matches Simple Icons (CC0).

## 0.33 handoff

0.33 is published as v0.33.0-preview. Its guest cycle stopped at a missed sign-in after the restart stage passed, and the owner chose not to rerun it (see QA.md). Publish the release before moving main, because the README links the new files. ActionsPanel.UpdateNotice replaces the wait message when the scan, Tools or Lab becomes ready, and the window smoke test covers it.

Desktop/App.ico and docs/icon.png are drawn by Release/New-AppIcon.ps1 from the sidebar logo, and the MSIX tiles share the drawing code. Ten marks from Simple Icons 16.41.0 were added. That set has no match for the other 180 entries, so they keep category symbols.

## 0.32 handoff

v0.32.0-preview is published. The README links both downloads, uses 0.32 screenshots and lists what is untested. Bug and idea forms live in .github/ISSUE_TEMPLATE. Update the README version, file links and screenshots with each release.

SignPath readiness: all project binaries share the product name DaDebloater11 and a product version without the commit hash. The artifact configuration enforces both through the version parameter that release.yml passes. The signed path is still untested. The owner has not applied yet, because SignPath requires verifiable reputation.

0.32 adds the guided setup restore point step, themed pop-ups, interrupted-change coverage and Home support in the lab helper. ReviewChanges merges the MainWindow resources so tokens follow ThemeClick. The guest cycle needs five sign-ins: start, restart, sign-out and two power cuts. The Pro cycle passed (report 977e646c). The owner decided on 2026-12-21 to test on Pro only for now. The Home lab support is unused and Home stays listed as untested. Build with -p:AnalysisLevelSecurity=latest-all before pushing, because CI treats those findings as errors.

## 0.31 release handoff

PR 1 merged into main and v0.31.0-preview is the latest release, built unsigned by the Release workflow with sign=false. The 0.31.0.0 lab package passed the full offline guest cycle (report 921e0f3b). Guided setup now has five steps. The first opens System Protection through the fixed RestorePoints route. The app stays non-elevated and never reports whether a point exists. Opening that page from setup has not been exercised in a guest.

## 0.31 development handoff

Driver updates follows PC Info. It is read-only apart from the consented Windows Update search and fixed maker links. Bump Directory.Build.props and the MSIX identity together for each release. Validate the Windows Update search, Optional updates handoff, high DPI and localized device names in a guest. Verified locally: the hardware scan on an AMD Ryzen and Radeon desktop with mixed Samsung, Kingston and WD drives.

Offline guest coverage for app removal and startup approval is in ReleaseProbe Before30 and After30 (receipts 816–829). Power plans use receipts 830–834 and 840–841. The Start and search switches use 835–837 and 842, and Final30 (850–853) runs after a host-driven sign-out. The probe reads each switch from the Settings page by its SystemSettings automation ID, so a wrong registry mapping fails the run. The guest owner signs in three times: before the test, after the restart and after the sign-out. Run it with Full030.ps1 without -Online. The seeded Run entries use catalog keys Everything and ZoomIt and only create marker files under the lab tag folder. Navigation items carry explicit AutomationProperties.AutomationId values. The WPF item peers do not fall back to x:Name.

The OLED redesign keeps every page, control name and navigation target. Only visible labels changed. Color tokens are defined once in MainWindow.xaml and swapped as light/dark pairs in ThemeClick. Code-built secondary text uses Theme.Muted. Navigation section labels are disabled, unfocusable list items. Unverified: 125–200% DPI, Narrator reading of the section labels and the Look & feel and Privacy pages rendered with real data (the local renderer uses synthetic scans). Verified: Debug 4,817 checks including the WPF smoke, Release 4,816 checks with analyzers, dark and light renders of Overview, Settings, Apps & startup and Tools.

## 0.30 validation handoff

The owner decided on 2026-12-21 not to publish 0.30, because its Start policy buttons and pin editing always fail on real PCs. 82c4f84 fixed that and 0.31 replaced it. The reusable lab checkpoint is still DaDebloater11-7004eaea2eca4832b0ade51e257b4611. Restore it with `-Verify030 -Reuse030`, which accepts 0.30 and 0.31 packages.

## 0.26 local preview

The local 0.26 preview covers the roadmap from live measurements to standalone packaging. GitHub remains on 0.19. No VM was started. Next validate saved comparisons through sign-out and reboot, profile imports, inventory recovery, startup changes, current WinGet IDs, update detection and installation, and runtime extraction on a clean Windows 11 desktop. The signed Maintenance enrollment and protected installation remain outstanding.


## 0.19 preview

The public download is v0.19.0-preview at commit 90f9580. Release titles use publication order, independently of build versions. Keep existing tags and download names stable. README screenshots show Overview, Install apps and Tools from the release binaries. Earlier download instructions below are historical.

Overview handles earlier gaming backups. Optimize opens directly to settings. Validate older receipts in the next authorized offline guest cycle. Check localized placeholder names and high DPI. No live changes in this iteration.

## 0.18 handoff
PC Info, Customize Preferences, compact inventory and installation rows, and Optimize with Gaming profiles replace the earlier navigation. Presets select 6, 16 and 33 changes. Startup and Start menu are under App inventory. The machine route is implemented in Maintenance and remains unenrolled. No guest or real configuration writes were requested during this iteration. Preserve the existing published download until client validation. Test policy refresh, sign-in, unknown startup approval formats, replaced launch entries, multiple languages, power permissions, layout drift and the active plan journal in an authorized guest.

## 0.16 development handoff
50 desktop app families, 40 preferences, explicit keep review, local bulk recovery and an eleven-choice promotions selection. Confirmed 48 Store product-to-family mappings from the US public Microsoft display catalog. Teams uses two unverified family links. Store listings do not prove availability on any particular device. The separate admin design is documented in MAINTENANCE.md. No live removal, rollback or registry writes tested. Preserve the published preview until live validation.

## 0.15 development handoff
Overview exposes a compact 34-item selection with direct and guided routes separated. Inventory can independently remove selected eligible apps after confirmation. Restore opens existing receipts. Offline marks and local Store logos are presentation only. Live Windows validation of removal, recovery, taskbar behavior, scrollbars and Undo remains pending. Keep the 0.11 public download unchanged.

## 0.14 development handoff
Overview supports custom presets, an appearance exclusion and separate app recovery. Seven primary pages replace Expert and the standalone measurement pages. Tools holds secondary workflows. Install apps supports explicit scoped checks and upgrades. Preserve the legacy backup order when extending presets.
Local Debug and extended Release passed 2,888 and 2,908 checks respectively. Lab simulation, release tests and unsigned packaging passed. No live validation of the new preferences, app removal, WinGet updates or recovery. Keep the 0.11 public download until live validation. See QA.md for remaining work.

## 0.13 development handoff
Development stays on codex/debloat-presets. Overview owns the new removal selector and Restore apps list. The inventory selection remains review-only. Checked apps stay installed. App recovery entries are separate from settings Undo. The public ZIP remains on 0.11. Live testing is paused by request. No new VM, guest or host deployment was performed. See QA.md for remaining checks.

## 0.12 development handoff
The presets and installer expansion are on codex/debloat-presets. Keep the public ZIP on 0.11 until live tests are authorized. Do not start a VM automatically. Check new HKCU DWORD behavior after sign-in, all three presets and recovery after restart. Validate the additional machine confirmation, UAC refusal, every new ID and authorized sample installs separately. The existing lab cycle tests the original ten preferences and gaming only.

## Phase 11 handoff
The portable Gaming page adds two reversible profiles, opt-in activity comparisons and possible background workloads. See QA.md for the completed offline build 26300 cycle. The extra checkpoint authorization is consumed. Preserve all twelve checkpoints. Physical GPU comparisons and broader compatibility remain open. No host settings were optimized.

The README is the public setup and feature guide. Build instructions live in BUILD.md. The two WPF screenshots in docs use a sample scan with no personal inventory. When the navigation or catalog changes, refresh the guide and category links.
The owner requested public source and downloads. The Windows ZIP remains an unsigned preview. Keep the broker disabled and lab evidence private. Public visibility grants no new permission for live tests.

# Phase 10 handoff
The 0.10.0 preview adds sequential bulk installation and per-app results. The full catalog passed online lookup in the Windows 11 VM. VS Code and Telegram Desktop installed through the real review UI, then both were removed and verified before VM rollback. See QA.md and the small-gain research plan in BENCHMARKS.md. No host software or settings were changed.

The approved extension is consumed. Eleven preserved checkpoints remain, and the guest is offline. Use a fresh authorized baseline for future testing. Do not copy raw reports, credentials, lab helpers or publisher installers into Git. The broker remains unenrolled.

# Phase 9 handoff
After the live run, Install apps expanded from 22 to 223 entries. All IDs matched the signed Microsoft WinGet index, and each expected host matched a Microsoft manifest. The new lab harness compares the full ID list. The 201 later entries have no live VM evidence. Keep CATALOG.md and the lab checks synchronized with Core/Software.cs.
The 0.9.0 preview adds six reversible preferences and twelve app choices. The Windows 11 build 26300 run passed all ten Apply and Undo pairs, two offline install and removal cycles, 22 online catalog checks, desktop upgrade and recovery, adapter removal and checkpoint rollback. See QA.md for limits. The host received no application installs or preference changes.

The approved one-time chain extension is consumed. All ten checkpoints remain intact. Use a fresh authorized disposable baseline for future live testing. The guest is offline again. Future network tests and software fixtures need fresh approval. Keep the two installer files, lab binaries and raw evidence out of Git.

# Phase 8 handoff
The revised 0.8.0 lab cycle passed on Windows 11 build 26300, including all four Apply and Undo pairs, installer preview cancellation, upgrade, original binary recovery and checkpoint rollback. See QA.md. The disposable VM now has nine checkpoints. The current lab guard refuses more than eight prior checkpoints. Plan a fresh disposable baseline before the next cycle. Preserve the existing chain.

Use the portable build for Optimize. The packaged build blocks preference writes. The first signed lab attempt failed independent Task View readback and restored the guest. The revised lab copies eight files from the verified installation into a fresh protected subdirectory, compares hashes and launches the portable copy under a limited token. MSIX activation checks remain separate.

Keep the broker unenrolled. Do not connect this guest for installer validation. Online WinGet downloads, publisher prompts and uninstall residue need separate authorized testing. Keep credentials, raw reports and lab packages out of Git.

# Guided cleanup and report preservation

The Windows x64 preview 2 adds ten manual reviews under Debloat and a Save to profile action in Performance and Benchmarks. See PROJECT_SPEC.md for the WinUtil, Win11Debloat, CrapFixer and Microsoft reference comparison. No third-party scripts or automatic settings changes were added. Keep credentials, exports and raw reports out of Git.

Debug passed 557 checks and extended Release passed 577. Both builds completed without warnings. Sixteen lab groups and ten release checks passed. Verified the new unsigned eight-file ZIP after extraction. The private preview 2 release uses the same internal 0.7.0-preview version. The original release stays available separately.

The lab now rebuilds versioned binaries and has a separate opt-in export check. Two attempts using the Windows file dialog stopped at helper steps 12 and 15 and both restored the baseline. The new helper used Save to profile successfully at e79efd4. Verified a guest sample, report preservation, changed binary revisions, byte-identical binary recovery, three launches and final VM rollback. The seven preserved checkpoints are near the eight-parent preflight limit. Never remove them automatically. See QA.md for scope. Earlier runs below used a manifest-only upgrade fixture.

# Phase 7 · Automated desktop upgrade and recovery verified

The owner resumed testing. A new production checkpoint on the existing isolated Windows 11 build 26300 guest preserved the three earlier checkpoints. The guest ran the signed, limited interactive helper for initial installation, revision upgrade and original registration recovery. The retained base MSIX was reinstalled after verifying absence of the upgrade. All three launches passed before checkpoint restore. The separate post-restore baseline passed. See QA.md. Raw reports and packages stay local under artifacts. Preserve the checkpoint chain.

Local checks passed (549 Debug, 569 extended Release, 15 lab groups and 10 release checks). The disposable key was removed. The helper is separate from the desktop and requires no saved password. Use the automated procedure in Lab/README.md for future runs. The manual results below remain incomplete. The live test covers recovery of this lab package only. Production signing, maintenance enrollment and broker validation remain pending.

# Phase 7 · Earlier manual attempts

Two Windows 11 interactive attempts ended Incomplete. The first lacked the required confirmation. The owner reported that the app opened. The second reached the close prompt after an OPEN response and successful process path, session and SID checks. STOP ended the exercise. Both record BaselineVerified after fresh production checkpoint rollback and Broker NotRun.

The optional LabUpgrade fixture produced signed package revisions 0.7.0.0 and 0.7.0.1 with the same publisher and binaries. Confirmed temporary key cleanup. Local non-destructive runs passed 549 Debug and 568 Release checks (scan and PresentMon fixtures, no host UI), 13 lab groups and nine release checks. See Lab/README.md for the explicit parent chain procedure. An expired fixture requires a newly built pair.

# Phase 7 · Earlier noninteractive desktop cycle verified

The private v0.7.0-preview ZIP and checksum at 9e6555b were downloaded and verified. They remain unsigned. The separate lab MSIX passed the desktop cycle under 55dc067 on a Windows 11 Pro x64 Hyper-V host, build 26300.10253. The Generation 2 guest had 8 GiB RAM, four vCPUs, one local VHDX, Secure Boot, virtual TPM, no network adapters or mounted media and manual production-only checkpoints. The owner completed setup. Verified the Microsoft runtime installer digest and signature in the guest and confirmed Desktop Runtime 10.0.16. An initial preflight stopped after DVD ejection. Rechecking inventory confirmed empty media and no pass-through devices before the successful dry run.

Live evidence dated 2026-12-19 UTC in ignored artifacts/lab matches the lab package hash and signer. See QA.md for coverage. Do not delete checkpoints automatically.

Separate non-destructive checks passed locally (549 Debug, 569 extended Release, 10 lab groups). CI at 55dc067 passed 549 checks per configuration on Server 2022 and 2025. Remaining work includes interactive MSIX launch, upgrades, production signing, independent review and signed provisioning. Maintenance stays unenrolled. No live broker, servicing or application-data recovery claim.

Earlier Phase 7 work hardened Maintenance/Policy.cs and Maintenance/RepairJournal.cs. Debug and Release each passed 569 local checks in that run. Release regressions, unsigned and disposable test-signed packaging and temporary key cleanup passed.

# Phase 6 · 0.6.0 preview
See AUDIT.md and RELEASE.md. Debug and Release each passed 529 local checks on Windows 11 Pro 26H2, with both themes, repeat scans, loopback and PresentMon fixtures. Security analyzer build and packaging regression checks passed. Extracted portable app opened and exited normally. Verified unsigned and disposable test-signed ZIP/MSIX payloads and removed the lab key. No trust changes, installation, real maintenance or public probes. Production identity, lab deployment, broader hardware validation and independent review remain open.

# Phase 5 · 0.5.0 preview
Privacy, Network, Windows health and Repairs pages are in Desktop/ToolsPanel. Core owns the allowlists, measurements and repair prerequisites. Windows supplies local checks and the optional ICMP transport. Maintenance/Servicing.cs implements the gated broker workflow. The portable app never initiates servicing.

Debug and Release each passed 434 local checks including --scan --ui --presentmon-fixtures, local update metadata and loopback. ZIP hash and dependency isolation verified. No public test packets, Windows preference changes, elevation, restore point creation or live servicing. Signing, independent review, backup validation, interrupted-operation reconciliation and isolated Windows 11 trials remain pending. See QA.md and MAINTENANCE.md before Phase 6.

# Phase 4 · 0.4.0 preview
Implemented Gaming, Performance and Benchmarks with local diagnostics, guidance, timed samples, PresentMon analysis, before and after comparisons and JSON export. Key paths and formulas are in PROJECT_SPEC.md and BENCHMARKS.md. Desktop remains independent of maintenance. No optimization changes or external capture tools were run.

Local Debug and Release each passed 357 checks including --scan --ui --presentmon-fixtures. The public reference streams agreed with independent counts and average FPS. Portable archive and dependency isolation checks passed. Boot data was unavailable on this host. Thermal telemetry and synchronized live game measurement remain unavailable. No controlled game performance or cross-device validation has been performed. See QA.md for remaining checks. Phase 5 can proceed independently of the outstanding Windows 11 maintenance lab.

# Phase 3.5 · disabled maintenance implementation
Maintenance contains the gated WPF client, broker protocol, peer verification, protected journal and Windows adapters. Tests/MaintenanceTests.cs covers policy, transport rejection, DPAPI, HMAC, transitions and synthetic faults. Local Debug and Release each built with zero warnings and passed 268 checks including the read-only Appx query and WPF smoke. The portable app remains 0.3.0 and excludes maintenance and simulation code.

The user selected disposable GitHub Windows Server runners for non-destructive checks. Hyper-V and Sandbox were disabled, with no configured Windows 11 VM, signing identity or self-hosted runner found. No host feature changes or real deployment, elevation, HKLM writes or System Restore tests performed. No signing material enrolled. Next work is the independent review, installer and isolated Windows 11 test matrix in MAINTENANCE.md and QA.md. Do not call this production-ready.

# Phase 3 · inventory and debloat preview
0.3.0-preview adds Windows/AppInventory.cs, Core/Applications.cs, Desktop/AppReview.cs and Tests/AppTests.cs. Debloat filters packages, installed desktop registrations and Run entries. Five exact package families can enter manual review after validation. The app remains read-only. The unsigned portable ZIP now includes two Microsoft Windows Runtime assemblies and Package.ps1 verifies its contents.

Debug and Release each passed 196 checks locally with --scan --ui, including the Phase 2 suite, on Windows 11 Pro x64 26H2. No warnings. The current-user package count agreed with Get-AppxPackage. UI smoke covered selection, preview, clear and filtering. Future-account provisioning was skipped without admin rights. No cross-user inventory, live uninstall, startup changes, provisioned VM tests, or package restoration. Registry registrations can overlap and do not establish active startup impact.

Next gate is a security review and isolated VM plan for real execution. Verify nonremovable flags and application-specific recovery before any removal path. Broader startup sources, promotion controls and profiles remain open. See SECURITY.md and ROADMAP.md.

# Phase 2 · simulation
Transactions/Contract.cs defines the synthetic allowlist, typed backups and transition rules. Coordinator.cs handles confirmation, verification and recovery. DiskJournal.cs persists protected history. Tests/TransactionTests.cs exercises fault injection and restart. The desktop has no reference to Transactions.

Local Debug and Release builds passed without warnings, each with 123 checks including live read-only scan and WPF smoke. Sandbox hard-link fixture creation failed. Both full runs passed in the normal Windows environment. Verified the Release desktop dependency manifest excludes Transactions. No system-changing tests. Synthetic journal files remain in ignored test output.

Next work can cover read-only application inventory. Before implementing writes, follow SECURITY.md for independent broker and storage review, signed execution, stronger replay and path protections, restore points, pending reboot recovery and authorized disposable VMs. Remaining manual checks are in QA.md. No production recovery or performance claims.

# Phase 1
2026-12-19 · Private DaDebloater11 preview 0.1.0. Read AGENTS.md first. Reference findings in PROJECT_SPEC.md, recommendations in TWEAKS.md. Core contains the catalog and dry-run planner, Windows implements the local scanner, Desktop contains WPF and MVVM, Tests is a dependency-free console harness.

Debug and Release built locally on .NET SDK 10.0.405. Both passed 45 checks including 41 synthetic checks, cancellation, live scan, live plan and WPF smoke. Windows 11 Pro x64 26H2 returned data for all 15 displayed fields outside the sandbox. Sandbox WMI and startup reads were restricted. Fixed empty Entra result handling. Enrollment signals are preliminary. No system-changing tests. Verified local ZIP extraction against published files. No third-party package references.

Limits include partial startup and security coverage, edition allowlist, short samples, no app inventory, no per-process attribution, no benchmark or transaction features. WPF ThemeMode uses an evaluation API. UI smoke covers navigation and Expert switching only. Cross-device, DPI, accessibility and full manual checks remain open. No signing or installer.

Expand read-only detection for hybrid topology, display, app dependencies, game settings and per-process resource use. Review release dates and edition coverage before broadening compatibility.
