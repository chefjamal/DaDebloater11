# [Release 12 · 0.39.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.39.0-preview)

- Added all-users preference review from Tools and Customize, with separately gated Apply and Undo requests. Unsigned builds stay review-only.
- Expanded WinGet uninstall from four to 356 current-user or portable entries. Filter by the last installed matches and confirm each removal separately.
- Added **Our other apps**, a small link at the bottom left. It lists ClearScan, the Claude and Codex usage widget and Game Focus Dimmer with a short summary and a button that opens the download or install guide in your browser.
- Replaced catalog initials and several shared icons with original illustrations. WPF coverage now renders all 800 entries.

# 0.38.0 preview (not published separately, included in 0.39)

- Added guided setup choices, a custom preset starting point, ten more startup registrations and review tools for cleanup, machine values and active changes.
- Added optional encrypted history and a comparison export with boot and optional package counts.
- Added gaming inspection, opt-in CPU sampling and PresentMon comparisons under Tools.
- Expanded Install apps to 800 entries with bundles, list transfer, retry and separately confirmed uninstall for four current-user IDs.
- Strengthened simulated Maintenance receipt checks. Signing and guest validation are pending.

# [Release 11 · 0.34.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.34.0-preview)

- Start now offers **Clear backup** if Windows already has the saved original. Unexpected state still blocks Undo.
- Driver updates keeps separate chipset identities and clears previous offers before rescans. An incomplete update search cannot report a clean result. Filter by device or show only items needing attention.
- All 500 install entries have artwork. The 180 new icons are original illustrations. Narrow preset lists switch to a single column.
- Verified the guest's Start backup cleanup, reboot and sign-out persistence, optional app recovery and Undo after 20 forced process stops and two power cuts. Windows Update completed a search and returned zero driver offers on the virtual hardware.
- Tidied the layout of every page. Driver updates rows now share the same columns, right edges line up, long instructions wrap instead of being cut off, and empty gaps are gone.
- Search boxes now show a hint, and the Overview setting groups no longer leave a large blank area.

# [Release 10 · 0.33.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.33.0-preview)

- Fixed the Settings and Install apps pages keeping a "Wait for a supported, unmanaged scan" message after the scan had finished.
- The app now has its own icon in Explorer, the taskbar and the window title. The Windows package tiles use the same logo.
- Install apps shows brand or publisher logos for 320 of its 500 entries, up from 310. The rest keep their category symbol because no openly licensed logo is available.

# [Release 09 · 0.32.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.32.0-preview)

- Guided setup now starts with an optional step for creating a Windows restore point. It opens System Protection, where Windows asks for admin approval. The app does not create the point or check that one exists.
- Declining the admin prompt for a Windows page no longer shows an error.
- Review and setup pop-ups now use the same true-black or light theme as the main window.
- Simulated tests stop every preset before each write, while applying and while undoing, and require Undo to restore the exact originals. The offline guest test adds twenty killed preset changes and two hard power cuts.
- The lab helper can run the same offline cycle on a separate Windows 11 Home guest.

# [Release 08 · 0.31.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.31.0-preview)

This release replaces the unpublished 0.30 preview and includes its changes below. 0.30 was held back because its Start Recommended and pin controls could not work without admin rights.

- Added **Driver updates**. It lists the GPU, CPU, chipset, drives, network, audio and BIOS with current drivers and drive firmware, flags problems, generic display drivers and aging maker drivers, optionally asks Windows Update for driver offers and links each part to its maker's official tool.
- The offline guest test now removes and restores up to two reviewed inbox apps across a restart and proves that a disabled startup entry stays off at sign-in. Navigation items expose stable automation IDs.
- Start menu controls now use the per-user switches from Windows Settings: Hide the Recent section, Hide recently added apps and, in Look & feel, search history on this device. The earlier policy-based Recommended rules and Start pin layout could never work, because Windows lets only elevated administrators write HKCU\Software\Policies and the app never elevates. Pin editing was removed. Open Start settings links to the Windows page.
- The offline guest test now covers power plan switching and Undo across a restart, the three Start and search switches read back from the real Settings page after a restart and after a sign-out, and an inactive Ultimate Performance copy where the guest qualifies.
- Redesigned the interface for readability on true-black OLED. Navigation is grouped into Clean up, Personalize, System and Extras. Optimize is now **Settings**, App inventory is **Apps & startup**, Background is **Running now** and Customize Preferences is **Look & feel**. Secondary text uses a solid high-contrast color instead of transparency, settings rows and preset checkboxes are larger, Overview lists choices in two columns and Tools search has a hint. Light theme follows the same color tokens.

# 0.30.0 local preview (not published)

This release includes the changes from 0.20 through 0.26 below. Install apps now has a cross-category Open Source filter with 322 entries. The [500-app catalog](docs/catalog-030.md) drops 37 paid, trial or uncertain listings. More rows have brand icons and all others have category symbols. The Windows 11 lab checks individual preferences, preset recovery, restart persistence and before/after system activity. Activity comparisons no longer fail when total memory changes during a sample, such as under VM dynamic memory.

# 0.26.0 local preview

- **0.20–0.21** added opt-in process, CPU and RAM trends and a local comparison that can be reopened after restarting.
- **0.22–0.23** added a Background page, more startup choices, focused debloat selections, driver issue reporting and an indicator when removed packages appear again.
- **0.24** added a four-step setup review and portable settings-only profiles.
- **0.25** expanded the catalog to 537 entries. Check selected apps with WinGet and queue detected packages for a separate update review.
- **0.26** added a standalone x64 build and an explicit GitHub release check under Tools. Machine-wide Maintenance remains unenrolled.

# [Release 07 · 0.19.0 Preview](https://github.com/chefjamal/DaDebloater11/releases/tag/v0.19.0-preview)

This download includes the development changes since 0.11. The sections below group changes by build version.

- Removed Gaming profiles from Optimize and retained recovery of previous settings in Overview.
- Added a black theme and labeled status dots. Compacted Privacy and Tools with contextual guidance.
- Filtered generic hardware and duplicate drivers in PC Info. Removed memory usage snapshots from the desktop.

# 0.18.0 development

- Made both app lists compact, grouped Gaming profiles with Optimize and moved personal switches to Customize Preferences.
- Added PC Info with searchable driver records, plan activation, Undo and optional Ultimate Performance creation.
- Expanded the Light, Medium and Heavy defaults to 6, 16 and 33 settings.

# 0.17.0 development

- Added current-user startup Disable and Undo, one-time Start layout review and Recommended policies.
- Added five protected machine actions to the separate, unenrolled Maintenance client.

# 0.16.0 development

- Choose which of 50 supported Store families to keep, review a scrollable removal list and retry local recovery in bulk.
- Added a promotions selection, four direct privacy controls and two File Explorer history controls.
- Preserved the privileged broker’s original request mapping and documented separate admin review.

# 0.15.0 development

- Grouped Overview tweaks into three columns with details, an independent settings confirmation and more Windows controls.
- Added reversible End task menu and scrollbar preferences. Existing presets keep their defaults.
- Added direct removal and recovery controls to App inventory, local package logos and offline catalog icons.

# 0.14.0 development

- Customize 32 preferences from Overview, omit Windows appearance changes and undo saved selections from earlier versions.
- Simplified navigation to seven pages. Removed Expert and standalone Performance and Benchmark screens. Added searchable Windows tools.
- Check installed apps or update selected catalog entries through WinGet.

# 0.13.0 development

- Choose which eligible Store apps to keep in each profile. Review exact identities and confirm current-user removals. Restore individual apps from a saved registration or open their Microsoft Store pages.
- Removed the PC details block and routine system drive rows. Low-space warnings remain. Passed review checks are hidden by default.
- Validated with simulated deployments. Live uninstall and restore testing remains pending.

# 0.12.0 development

- Choose Light, Medium or Heavy Debloat on Overview and apply or undo the reviewed set together. Filter 19 individual preferences by impact and risk.
- Added 35 packages for a total of 258. Steam and portable VLC appear first. Install rows now include local icons and scope. Machine-wide apps require separate confirmation.
- Live testing deferred. The public download remains 0.11.

# 0.11.0 preview

- Gaming now previews and restores two account-wide profiles with a protected recovery record.
- Compare ten-second system samples, see possible background CPU activity and review separate imported FPS and frame-time changes.
- Added offline VM verification of both profiles, paired samples and recovery. No measured gaming gain claimed.

# 0.10.0 preview
Added a visual setup guide, a feature map and category links for browsing the app catalog on GitHub.
The repository and portable preview download are now public.
Verified all 223 online lookups, a live VS Code and Telegram Desktop queue, both removals and checkpoint rollback on Windows 11 build 26300.
Select multiple apps across searches, review their exact IDs and expected hosts, and install sequentially. Stop after the active installer or review individual results before retrying. Added online catalog and two-app VM automation plus a repeatable small-gain gaming test plan.

# 0.9.0 preview
Expanded Install apps again to 223 choices with 12 category filters, multi-word search, format labels and a virtualized list. Explicit portable installer selection preserves the user-only scope.
Added six reversible taskbar and visual preferences, twelve more WinGet apps and separate guest checks for offline installer removal and online catalog availability. Only the lab can run the pinned installer fixtures. The desktop continues to ask before each action.

# 0.8.0 preview
Verified all four portable preference round trips and installer preview cancellation in an isolated Windows 11 guest. The MSIX build blocks preference writes after an external readback failed during validation.
Optimize previews one preference at a time and saves the original value for Undo. Expert adds two manual reviews. Install apps lists ten user-scope WinGet choices with individual confirmation. The offline lab can exercise Apply, Undo and installer cancellation separately from performance export.

# 0.7.0 preview 2
Verified a ten-reading performance report survived upgrade, uninstall and recovery in an offline Windows 11 VM. Restored all four original binary hashes before reverting the VM.
Added Save to profile beside the existing JSON export option. Each save uses a new filename in the Windows user folder.
Added Guided cleanup under Debloat with per-scan review progress, three topic groups, optional app filtering and fixed Windows Settings routes. App removal and settings changes remain manual. The lab now builds versioned binaries and has a separate opt-in check for exported performance reports.

# 0.7.0 preview
Added optional automation for the isolated interactive upgrade and recovery cycle. The separate lab helper checks package activation, page navigation and clean exit for the initial, upgraded and recovered packages. The desktop release is unchanged.
Verified an in-place package revision upgrade and recovery of the original registration and interactive launch before VM rollback on Windows 11 build 26300. Both earlier interrupted manual runs restored the VM baseline.
Verified test-signed MSIX installation, removal, reinstall, privileged marker readback and checkpoint rollback in a disconnected Windows 11 guest. The maintenance broker stayed disabled.
Verified Hyper-V guest creation and isolation on a live host. Added first-boot troubleshooting to the lab guide. The desktop binaries are unchanged.
Published the unsigned desktop ZIP and checksum on private GitHub Releases. Added a separate, host-side script to provision a new isolated Hyper-V guest from verified Microsoft media.

Delayed package completion until System Restore closes and registration is checked. Added authenticated servicing checkpoints, restart and interruption tests, and an isolated Hyper-V desktop test workflow. A lab signature grants no maintenance authority.

# 0.6.0 preview
Added explicit desktop privilege and DPI settings, a device policy gate for Gaming shortcuts, dependency locks and repeat-scan invalidation of hardware evidence. Added ZIP and MSIX verification, signing modes, runtime hash checks, release regression tests and an internal security review. Trusted publisher signing and Windows installer deployment remain pending.

# 0.5.0 preview
Added Privacy, Network, Windows health and Repairs. Review Windows preferences, inspect adapters, measure echo latency, loss and jitter with consent, and review local health and cached updates. Added gated SFC and DISM workflows to the separate disabled maintenance build.

# 0.4.0 preview
Added Gaming, Performance and Benchmarks pages. Compare repeated system samples, select one PresentMon stream, inspect frame spikes and export local JSON. Added boot-event and cache diagnostics, hardware-aware guidance and Windows Settings shortcuts. No automated changes or live game capture.

# Unreleased · Phase 3.5
Added an unenrolled maintenance client and one-shot broker, constrained IPC, protected registration journal, conditional current-user removal and re-registration adapters, failure tests and two Windows Server CI jobs. Production activation and Windows 11 VM tests remain pending.

# 0.3.0 preview
Added current-user package, desktop and startup inventories, provisioning coverage notices, reverse package references and manual current-user removal previews. Added portable archive verification. No uninstall functionality is enabled.

## Phase 2
Added an isolated simulation project with reviewed plans, access validation, encrypted checkpoint history, conditional writes, single-step and reverse session rollback. Added fault injection, tamper, dependency and process restart coverage. Desktop functionality stays read-only.

# 0.1.0 preview
Initial read-only Windows inventory and review planner.
