# Next version

- One PowerShell line downloads, checks, installs and opens the app. It works with 1.0.0 already.
- **OpenPeripherals** is on the Our other apps page.

# [Release 13 · 1.0.0](https://github.com/chefjamal/DaDebloater11/releases/tag/v1.0.0)

- Turn off Game Bar recording and Turn off background capture are one option now. With only the second one on, recording could stay off after Undo.
- Tweaks for animations, the mouse, window dragging and snapping now take effect at once, and so does their Undo. Before, only the saved value changed until the next sign-in, and a basic animation switch used in between could take the tweak back.
- A level turns on every tweak even when Windows changes one of the original values between the list and the click. On a new PC Windows picks its default printer that way, and the tweak for it was skipped.
- Seven settings exist in Basic settings and as a tweak, such as menu animations, window snapping and mouse acceleration. Changing both and undoing them in the wrong order could leave one off. Now the app asks to undo the first one before it changes the other.
- A level with its administrator tweaks can be undone on Home again. The app mistook its own advertising and Start policies for those of a company and then refused to read or undo the settings. Policies set by anybody else still block changes.
- Undo makes sure that boot options, scheduled tasks, power plans, network settings and Windows features are on the disk before it forgets the saved original. A power cut at that moment could have left an option on without Undo.
- Undo now waits until Windows has finished turning a Windows feature on or off. Before this, ending the app in the middle of it and pressing Undo right away could lose the saved original of the old Windows Media Player.
- Redesigned every page: a menu with icons in plain groups, a sentence under each page name that says what it is for, colored risk labels, larger text and calmer cards in the dark and light theme. Overview is now **Home**, Apps is **Apps & startup** and Settings is **Basic settings**.
- Home shows one plan card with three parts: settings, tweaks and apps. The choices are open under it as soon as you pick a level. Each tweak and each app has its own tick.
- **Restore** is a new page. It undoes the level, single settings, tweaks, startup apps and Start choices, brings back removed apps and links to the Windows pages for the rest.
- **Cleanup check** replaces Guided cleanup. It counts what is left to clean on this PC by itself and shows Clean or To do, with one button to the right place. The ticks that did nothing are gone.
- Startup apps all use the same switch now. App packages of your account can be turned off here with Undo. Entries for everyone open the Windows page.
- The app list is alphabetical, and this list and Install apps are more compact.
- Look & feel shows a small picture of the current state beside every choice, in two columns.
- Privacy reads the real state of diagnostics, suggestions, notifications, speech, typing and activity history instead of saying Open to check.
- PC info also lists monitors, mouse, keyboard, speakers, headsets, microphones, webcams, controllers, printers and connected Bluetooth devices. Only real product names are shown. Mice and keyboards on a Logitech receiver are asked for their name.
- Driver updates has a yellow mark in the menu when a driver has a problem, an update or is old. It never goes online for this.
- **System activity** is the new name of Running now. Live tracking moved there from Home and has larger bordered charts with the lowest and highest value, and a longer program list.
- On and Off switches replace the Turn off and Undo buttons in Basic settings and in Startup and Start menu. On is green. A switch still asks first and only moves after the change is confirmed. Turning a changed setting back restores the saved original.
- Basic settings can show one topic at a time and says how many settings of a topic are on. Every description says what Off does, and only medium and high risk carry a label.
- Privacy is one compact list. Camera, microphone, location and account information show which apps asked for access and what you answered, with the last use where Windows shares it. The other topics say who uses the data.
- Windows shortcuts on Tools are all visible in two columns. Press a name to open the page.
- Looking for a new app version moved from Tools to the version number in the bottom left corner. It still asks before it goes online.
- Home is shorter. Guided setup, saved choices and changes for all users are on Tools under Set up. The empty Custom start is gone, because every level can be changed before it is applied.
- Driver updates: Only problems and updates now also shows older drivers, which it used to hide. Processors point to AMD or Intel, whose tools bring the chipset drivers, instead of saying that Windows does this.
- System activity sorts by name, copies, CPU or memory. Press a column name, and press it again to turn the order around.
- Startup and Start menu lists every startup app Windows records for your account, for everyone, in the Startup folders and in app packages. It used to show only well-known apps. Every app in your own account can be turned off with Undo, not only well-known ones. Entries for everyone and app packages open Windows Settings.
- Driver updates says what to press to look for newer drivers, offers Check if latest on each part, and remembers the Windows Update answer for a week while the drivers stay the same.
- PC info shows one card of the same size for each part.
- Windows health warnings have How to fix, with steps in plain words and a button to the right Windows page. Dismiss moves a warning to the bottom until something new happens. A failing drive cannot be dismissed.
- Drivers that Windows Update has nothing newer for say Latest.
- A preset now leaves out settings you already changed in Basic settings and says so. Before, one such setting blocked every preset.
- Basic settings has a **Recommended** category: 37 ads, offers, setup messages and small interruptions, turned off or undone together, in one list. The new Interruptions topic covers the Sticky Keys question, web results in Start, Copilot prompts, the panel that drops down while dragging files, the pop-up after copying a date and more.
- **Theme** replaces the Light switch: seven dark and six light palettes. The choice is remembered.
- Running programs shows the icon and full name of each program, with bars for processor and memory.
- Tools has **Your drives** with Analyze all and Optimize all. Each drive shows its type, free space and when Windows last worked on it. Windows' own tool does the work: it trims SSDs and defragments hard drives.
- **Search everything** at the top of the menu finds settings, tweaks, tools, privacy topics and apps on every page and opens the right place. Ctrl+F jumps to it.
- Home and All tweaks show the same number of tweaks for each level and say how many are already on.
- An app with a startup entry of the same name is one row in the app list, not two. The startup filter still shows it.
- Every level card on Home has its own Change look switch.
- Added six options: no share panel while dragging files, no pop-up after copying a date or number, no notice about new apps, no Store search for unknown files, no automatic sign-in after updates and a full right-click menu for up to 100 files.
- Heavy now includes the power, network, update delay and graphics options with a clear gain. Next to its own tweaks Heavy lists 67 more under Your choice: speed, privacy and features you may not use. Each gains something but costs a feature, comfort or protection, so none is ever ticked for you, and high-risk ones ask again.
- Fixed: a power cut right after Undo could bring an undone setting back without its saved original. Windows now saves removed values to disk before the app forgets the original. It was seen with two All tweaks options in guest testing.
- Added 18 settings: lock screen facts, Settings tips, setup reminders, suggested notifications, share and phone suggestions, search highlights, Ask Copilot, Office files, Snap suggestions, the Phone Link panel, Explorer preloading, taskbar animations, the Spotlight icon, account notices, backup reminders and the controller button for Game Bar.
- Added **All tweaks**, a page with 582 more options for performance, power plans, graphics cards, visual effects, the taskbar, Explorer, Start, right-click menus, region, notifications, privacy, app permissions, telemetry, AI, browsers, DNS, network, services, optional features, sign-in, updates and protection. Each shows its risk, saves the original and has Undo. Search them or start from Light, Medium or Heavy.
- Added **Removal and cleanup** on the same page: 37 actions such as removing Edge, OneDrive, AI components, Xbox parts and PC maker apps, or clearing temporary files. These have no Undo, ask one by one and are never in a preset.
- Options that set the same value, such as two DNS providers, replace each other in one step.
- On this page Light, Medium and Heavy select 51, 132 and 229 options.
- New installer (MSI). It puts the app in Program Files, adds it to the Start menu, updates an older version in place and uninstalls from Windows Settings. Your saved originals stay when you uninstall, so undo your changes first.
- Options that change the whole PC work in the installed app. The single EXE and the ZIP show them but cannot turn them on, because Windows should only give administrator rights to a program in a protected folder.
- Light, Medium and Heavy on Home now include their tweaks too, such as the telemetry, tracking, advertising and AI options. Home lists them before anything changes, can leave them out, opens them one by one with Choose and undoes them together. Options that need administrator rights work in the installed app only.
- Game recording is only turned off by Heavy. Added an option for PowerShell 7 usage data, and long file paths joined Medium.
- Graphics options follow the card in the PC. NVIDIA options are hidden without an NVIDIA card and the six new AMD Radeon options without an AMD card. An option you already turned on stays visible so you can undo it.
- 327 options and 29 actions change the whole PC. They need the installed app. No preset ticks a high-risk option.
- Windows Sandbox and Hyper-V are only offered when virtualization is on. Without it, Windows waited about six minutes at the next restart and then dropped every feature that was being added.
- Fixed during guest testing: options that store values in the same place are no longer skipped when applied together, Undo removes the registry keys the app created in any order.
- Added 47 optional apps for removal, including Paint 3D, Dev Home, Microsoft Family, Cortana, Skype, Windows Maps, more MSN apps, Mail and Calendar, Widgets and common sponsored apps.
- Light, Medium and Heavy now select 11, 24 and 50 settings and review up to 34, 67 and 97 apps. Presets already applied keep their original Undo.
- Every setting and optional app states its risk next to its name.
- Added a [comparison](docs/debloat-comparison.md) with Win11Debloat, WinUtil, Winhance, O&O ShutUp10++ and Sparkle, including the methods left out and why.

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
