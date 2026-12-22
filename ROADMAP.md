# Delivery gates

## 0.40 · finished locally, not published

Done: the redesign, All tweaks (583 options) and Removal and cleanup (37 actions), 66 basic settings, 97 removable apps, levels with their tweaks, the Restore page, Search everything, drive care, 13 themes, and an installer. The options match the public lists of the [five compared tools](docs/debloat-comparison.md), except for deleting all restore points and turning off System Restore, which the owner took out. Administrator options are sorted into the levels and open in the owner's local build only.

Before release, in order:

1. One final guest test on the finished package: installer, levels with their tweaks, administrator options and Undo, startup switches, drive buttons, restarts and power cuts.
2. An explanation for the guest that did not start after a power cut.
3. The owner's go-ahead to publish.

Separate decision by the owner: administrator options in the public installer. The protected folder check is ready. Open are the environment-variable risk in [SECURITY.md](SECURITY.md) and signing.

## 0.39 · published preview

The desktop now selects a fixed machine preference and Apply or Undo for independent review in Maintenance. The unsigned edition remains review-only. Uninstall covers a separate list of current-user IDs. All catalog entries have local artwork. Final-stage work includes the trust and protected installation review, signing and authorized Windows 11 runs covering elevation, rollback and package matching.

## 0.35 through 0.38 · combined local preview

- **0.35** shows five machine values under Tools. Maintenance now checks receipt integrity around writes. Protected installation, enrollment, trusted signing and live administrator actions remain pending.
- **0.36** adds a custom starting point, seven guided setup choices, ten startup keys and a read-only cleanup review. Vendor and trial matches are hints. Review recommended pins manually. No task or folder deletion.
- **0.37** brings opt-in background CPU, gaming inspection and local PresentMon comparison into Tools. Saved activity pairs include last recorded boot data and optional package counts. Local change history is optional.
- **0.38** adds 300 catalog entries, app bundles, list transfer, progress, retries and a restricted single-app uninstall review.

Next validate manifest availability, scope, user app removal, reboot persistence, recoverability and failure paths in the dedicated lab. Keep signing and guest runs for the final stage. Do not treat 0.34 evidence as preview coverage.

## 0.34 preview

Guest recovery and an online driver search with zero offers passed on Windows 11 Pro. Future coverage includes positive driver offers, Windows 11 Home, other languages, native DPI changes and interrupted app removal. Trusted signing is still pending.

## 0.33 preview

0.33 adds the app icon, ten more catalog marks and a fix for the Settings wait message. Its guest cycle passed through the restart stage and was not rerun, because the code that changes Windows is the same as in 0.32. 0.32 was published unsigned on 2026-12-21. It added the restore point step and passed its guest cycle with killed changes and hard power cuts. 0.31 added Driver updates, the OLED redesign and Start switches that use Windows Settings values. 0.30 was not published. The [test matrix](QA.md) separates guest measurements from synthetic checks.

Next, in order:

1. Collect feedback from people using 0.33 on their own PCs and fix what they report. Run the full guest cycle again before the next release that changes settings, removal or Undo code.
2. Trusted signing. SignPath Foundation asks for a verifiable reputation, so the owner applies once there is public feedback.
3. Guest coverage for build 26100, another display language, interrupted app removal and the five Look & feel switches. Windows 11 Home is deferred by the owner. Lab support is ready.
4. Protected deployment, licensing and package availability reviews before a stable release.

## 0.26 local preview

0.20 live Overview and 0.21 local comparisons are joined by 0.22 Background, 0.23 targeted debloat selections, 0.24 guided setup and settings profiles, 0.25 expanded WinGet queues and 0.26 standalone distribution with a user-initiated update check. Outstanding gates include broker trust, Windows 11 compatibility, real rollback tests and signing. No automatic reboot or unattended machine changes.


## 0.19 preview

The 0.19 portable preview is published. Next, validate the expanded presets, app removal and recovery on an authorized disposable Windows 11 guest. The numbered phases below record earlier plans.

The compact OLED layout is implemented. Review localized device labels and recovery of older gaming settings in the next client validation pass.

1. Read-only desktop, local inventory, evidence catalog, compatibility, preview, log and tests. Ship a framework-dependent portable preview.
2. Simulation implemented for verified backup, journal, drift checks and crash recovery. Broker design documented. Before real writes, review broker isolation, production storage, restore points, reboot handling and authorized snapshot VM tests.
3. Implemented current-user package inventory, dependency-aware review, desktop and startup registrations. Cleanup check now counts six kinds of leftovers instead of the ten manual workflows including startup load, background permissions and promotions. Direct execution and profile selection remain gated. Safe, Gaming, Maximum Performance and granular Expert plans require review. Keep irreversible removals manual.
   - Phase 3.5 implements an unenrolled maintenance executable and non-destructive tests. Remaining gates include independent security review, trusted installer provisioning, signing, protected lab deployment and disposable Windows 11 validation. See MAINTENANCE.md and QA.md.
4. Implemented gaming review, driver and display checks, CPU efficiency classes, power, cache and boot diagnostics, timed samples, frame imports and reports. Remaining work includes hardware matrix validation, reliable thermal telemetry and synchronized game and system traces. Any real tuning stays behind the execution gates.
5. Implemented Settings-based privacy review, opt-in echo tests, adapter and DNS inventory, local health checks and gated SFC/DISM workflows. Pending authorized external path trials, Windows edition and policy checks, isolated servicing and recovery validation.
6. Completed internal review, dependency and packaging gates, compatibility policy tests, portable and MSIX preparation and disposable signing rehearsal. Pending independent review, trusted publisher signing and Windows 11 installation, upgrade and removal tests. See AUDIT.md and RELEASE.md.
7. Hardened registration and servicing checkpoints and added a Hyper-V desktop validation workflow. The private ZIP and checksum are published. Live Windows 11 installation, automated interactive launch, MSIX revision upgrade, original registration recovery, privileged marker readback and checkpoint rollback passed. Trusted signing, protected provisioning, independent assessment and broker validation remain open. See Lab/README.md and QA.md.
8. Add four individually confirmed user preferences with persistent Undo, a limited-token VM round trip and a searchable catalog of ten WinGet installs. Leave online vendor installation and uninstall testing, cross-build coverage and post-sign-in visual checks open. Expert review covers capture history and optional Windows components. Machine-wide changes remain gated.
9. Expand Optimize to ten personal preferences and Install apps to 223 packages across 12 categories. Check the two pinned offline install/removal pairs separately from online discovery. Remaining work includes more Windows builds, post-login visual effects, vendor residue checks and end-to-end testing of other user installers.
10. Add one reviewed queue across categories, sequential user installs, per-item results and stop after current app. Validate every catalog lookup separately from the representative install and removal pair. Investigate small gaming gains through controlled recording, filter and background workload comparisons in BENCHMARKS.md. Hardware-specific replication remains open.
11. Gaming adds reversible Focused play and Low motion profiles, foreground-aware workload grouping and separate before/after system trials. Physical GPU tests, additional Windows builds and per-game experiments remain open.
12. Development adds three reversible debloat presets, impact and risk filters, category icons and 258 catalog entries. Validate settings and machine-scope install behavior before promotion. Automatic package deletion and system service changes stay outside the presets.

13. Overview now supports explicit removal for five exact app families, per-app recovery and Store fallback. Verify true package eligibility, interrupted deployment, local registration, Store reinstall and data-loss warnings on an authorized disposable Windows client before release.
14. Custom presets, appearance exclusion, scoped WinGet updates and simplified navigation are in development. Verify actual Windows behavior and rollback before promoting the download.

15. Verify the compact picker at different display scales, local icon fallback, independent app removal and recovery and the two new UI preferences in a future authorized Windows lab.

16. Validate eligibility and reinstallation on clean Windows builds, including Teams variants and promoted shortcuts. Verify privacy changes and history effects in a disposable guest. The separately confirmed admin design remains unenrolled.

17. Check startup and pin changes across sign-in, approval drift and supported Start layouts. Review the machine preferences broker with a signed, protected installation before enrollment.
18. Validate compact navigation, settings defaults, driver inventory and power plans on supported desktops, laptops, Modern Standby devices and localized Windows clients.

## Feature priorities
Keep the [public feature guide](README.md#whats-inside) and [app catalog](CATALOG.md) in sync with each preview. Distinguish manual Windows Settings steps, direct changes and test-only workflows.

|Feature|Expected value|Safety and compatibility|Recovery|Cost|
|---|---|---|---|---|
|Evidence grades and skip reasons|Avoid unjustified changes|Local, all devices|Read only|Low|
|Snapshots and drift comparison|Separate regressions from updates|Redact identifiers|Delete local data|Medium|
|Startup impact ranking|Find measured contention|Avoid protected processes|Read only|Medium|
|Benchmark confidence and stutter timeline|Correlate CPU, disk and frame spikes|External imports, no injection|Read only|High|
|Per-title profiles (future)|Repeatable per-title tests|Respect launchers and anti-cheat|Journal per session|High|
|Standalone recovery|Recover after UI failure|Signed, authenticated local data|Verify prior state|High|
