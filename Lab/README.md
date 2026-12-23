# Windows 11 isolated validation

## 1.0.0 public installer

`-SetupOnly` tests the public installer on DaDebloater11-Disposable, offline, on the reused checkpoint. Build the pair with `Release/Build-Installer.ps1 -LabFixture`. It writes the public installer and an older copy, version 0.0.1, of the same files. The older copy is for this guest only and is never published. Also save the published 0.39 EXE in `artifacts/published`. The run refuses any other file. Pass the build folder as `-SetupFolder` and both digests as `-SetupSha256` and `-SetupOlderSha256`.

1. Install the older copy and open the app from the Start menu.
2. Recommended on Basic settings, a startup switch and the Restore page, each with Undo.
3. The administrator part of Light, Medium and Heavy through the native starter. A planted .NET library path must reach the app and must not reach the starter.
4. Analyze all with No and Yes, then Optimize all. Every level on Home with its settings and tweaks, then Undo. Light and Medium get No for the administrator part, Heavy gets Yes. Heavy also removes up to two apps. One administrator tweak stays on.
5. The Look & feel switches with their own Undo, and the startup task of an app package turned off. A guest has no battery, so that switch is missing. The one for Outlook is offered through an empty registry key, because classic Outlook is not installed.
6. Update while the app is open, then one restart. The files, the version, the saved Undo, the switches and the removed apps must be right, and the app package must not start. Then everything goes back through the pages.
7. App removal killed eight times at random moments, then one power cut during it. The app must be present or listed on Restore, never neither. Restore has to bring it back. After this start the app package must start again, or staying quiet before proves nothing.
8. The published 0.39 and the installed app ask for a new version. The guest stays offline. A server inside it answers for GitHub with version 1.0.0, trusted by this guest only.
9. Install the same version again, refuse the older one, uninstall without leftovers.

A person signs in again twice and answers eight Windows permission questions. A script cannot answer them and must not weaken the prompt. A note in the guest says what to choose before each one.

If a guest does not start, `Lab/BootEvidence.ps1` saves its screen, the crash codes that Hyper-V noted, the boot and driver logs, crash dumps, the boot configuration and the state of every registry file. The runs with power cuts turn on the Windows boot log first. All of this stays in the private artifacts folder.

## 1.0.0 second guest and bulk run

The owner authorized a second offline guest on 22 December 2026, named exactly DaDebloater11-Second. It is a copy of the clean, verified checkpoint of DaDebloater11-Disposable with its own machine id, one private disk, no network adapter and no checkpoints. `-SecondGuest` selects it. Its first run needs no parent and takes its own checkpoint. Later runs use `-Reuse030` with that one checkpoint. It accepts one offline cycle at a time, `-BulkOnly`, `-HardOnly` or `-Verify030`, and no online switches.

`-BulkOnly` applies and undoes twelve options, Light, Medium, Heavy and every compatible option, each set in one step. Current-user options go through the real page. Administrator options go through the app's elevated step without the UAC prompt, which a script cannot approve. Every preset must apply fully, every original must return exactly and Windows must stay healthy, also after a restart.

`-CutsOnly` cuts the power 24 times without a signed-in desktop. Half of the cuts hit administrator changes of the Heavy preset, the other half hit an idle guest for comparison. If the guest does not answer within four minutes, the script turns it off, reads the startup repair log and the system event log from its disk, read-only, and starts it again.

`-ChaosOnly` tries to break the app on the first guest, at the owner's request of 23 December 2026. Eight rounds of sixty random steps per side switch levels, basic settings, Start choices and tweaks on and off in any order, through a restart and two power cuts. After every step Home must be readable and an active level must offer Undo. The seed is kept, so a failure can be repeated. Then twelve kinds of deliberate damage follow, sixteen cases in all: changed values, deleted keys, broken and lost Undo records, a company policy, denied access, a full disk, two changes at once, Explorer ended during a level, one deleted service and one deleted task. Windows has to start and work afterwards. Expect five sign-ins.

`-ChaosAllOnly` repeats the eight rounds, the restart and both power cuts with every option of All tweaks, at the owner's request of 23 December 2026. Every second pick is a high-risk option, such as updates, Defender or start options off, and three quarters of those must really have been switched. Left out are optional Windows features, which need a restart each, and four options Windows changes by itself: hiding the taskbar, OneDrive off, unused services off and Smart App Control off. The damage cases follow at the end.

`-DailyOnly`, `-MixOnly` and `-AllOnly` are the owner's rounds of 23 December 2026. They run on four guests at the same time, together with `-ChaosAllOnly`: DaDebloater11-Disposable, -Second, -Third and -Fourth, each with a fixed 4 GB. `-SecondGuest -Copy Third` selects a copy.

- `-DailyOnly` is a normal user. It clicks Light, restarts, uses the PC (Explorer, Settings, Start, Search, Notepad, Calculator, Paint, Edge, PowerShell, saving a file, this app), saves a checkpoint when all is well, and goes on with Medium and Heavy. Then it undoes everything, compares it with the originals and opens the app fifty times.
- `-MixOnly` makes twelve selections, from six tweaks and three settings up to half of everything and every high-risk option. Each goes through a restart and is undone in random order.
- `-ChaosAllOnly` is the destructive round. It now includes the deliberate damage.
- `-AllOnly` does all of it on one Windows: levels, two large mixes on top, chaos, two power cuts, undo, a normal day and the damage.
- `-RescueOnly` asks whether the PC can still be saved: 180 own files, system files (`sfc`, `DISM`), the disk, the recovery environment, a new restore point, the account and a real start in Safe Mode. It asks before the first change, with Heavy on, after chaos with high-risk options and after Undo.
- `-BlastOnly`, `-BootOnly`, `-StripOnly` and `-BlueOnly` try to wreck the guest with everything on that can be on together, high-risk options included: power cuts during the changes, power cuts while Windows is starting, every removal without Undo with the power cut in the middle, and real blue screens. Each looks at own files, system files, disk, recovery, restore points and the account before and after, and undoes everything.
- `-TenOnly`, `-ClockOnly`, `-FullOnly`, `-BrokenOnly` and `-OtherOnly` cover ten rounds of Heavy and Undo, a moved clock, a full disk, damaged saved originals and the first sign-in of a second account. That account gets a random password that is never written down, and it is removed again. The clock round turns the time service of the guest off until its checkpoint is restored.

The guests sign in by themselves in these rounds. The runner stores the account typed by the owner as a protected secret of Windows inside the guest, never as plain text and never on the host. The restored checkpoint removes it, except for the first checkpoint of the third and fourth guest, which is made after it. If the repair screen appears after a power cut, the runner saves a picture and starts the guest again, up to four times.

`-LevelsOnly` measures idle use before and after Light, Medium and Heavy, at the owner's request of 23 December 2026. Each state follows a restart, a sign-in and four quiet minutes. Fifteen samples of ten seconds give the middle number of processes, memory in use and CPU load. The levels build on each other. The runner gives the guest a fixed 8 GB, because changing memory would distort the result, and does not ask it anything while it measures. A last sample after Undo shows how much changes by itself. The guest is offline, so background work that needs the internet does not count. Expect six sign-ins.

`-HardOnly` keeps each preset on through its own restart and undoes it in random order. It then kills the change eight times per side at random moments and cuts the power once during the standard change and once during the administrator change. Only the app's own Undo may repair the result. File Explorer, Settings, Start and Search must open whenever they did before. The desktop must be signed in and unlocked. Expect five sign-ins.

A restart is recognized by a volatile registry key, not by the guest clock. Windows may restart a second time by itself while it finishes optional features. The controller reconnects and keeps waiting.

## 0.39 combined guest validation

Use the 0.39 signed lab revision pair and its matching probe. The 0.39 restart gate requires encrypted change history and optional app counts to survive reboot. The guest verifies a package restoration event before clearing history. Checkpoint rollback remains mandatory. The product Maintenance broker stays unenrolled.

With fresh permission for each destination, the controller can run separate driver and catalog stages after offline recovery. The driver adapter must be gone before the catalog adapter is added. Catalog validation requires exactly 800 different IDs and successful WinGet results. The two-app batch uses the portable app for installation and its current-user WinGet removal code for the approved fixtures. Check publisher prompts in the guest. The probe verifies executable presence and uninstall registration before and after removal. Never sign in to a third-party app or accept unexpected elevation.

## 0.34 driver detection and Start recovery

Use `-OnlineDrivers` only with fresh permission for the Microsoft Windows Update search, the Default Switch and possible background traffic. This requires the 0.34 signed pair, the limited probe and `-Verify030` on DaDebloater11-Disposable. It excludes Home, installer and catalog runs. The guest must be offline before the search. An update policy blocks the test. The switch is attached only after offline recovery checks and removed before rollback. No driver installation is requested. A complete search may offer zero drivers. Partial searches, missing receipts or a remaining adapter fail verification.

The limited probe also exercises interruption recovery by putting the guest's own protected Start receipt back after successful Undo. It requires Clear backup to leave the exact original untouched. This staged case is distinct from the actual preset process kills and guest power interruptions below.

## 0.32 interrupted changes and Windows 11 Home

After the sign-out stage, Crash30 starts a second limited probe process that applies and undoes Heavy in a loop. It kills that process twenty times at random moments and recovers each time only through the app's Undo. The host then starts the loop again and turns the verified guest off without a shutdown, twice. Sign in after each power cut. Recover30 must find the exact original settings after Undo. At least one kill must land with settings partly applied and at least one power cut must leave a pending Undo, or the run fails as inconclusive. Receipts 860–866 cover these stages. Package removal is not interrupted by this test.

`-HomeGuest` targets a separate VM named exactly DaDebloater11-Home and requires a Home edition. Create it with `New-DisposableVM.ps1 -HomeGuest`. Its first run needs no parent checkpoint. Later runs use `-Reuse030` with that one checkpoint. Home setup normally requires a network connection and a Microsoft account. The owner decides how to complete it, creates a dedicated local administrator for testing and removes the network adapter before the first run.

## Windows 11 preview 0.30

Use the approved signed lab pair and digest-pinned limited probe with `-Verify030`. The initial run requires all twelve approved parents. A retry with `-Reuse030` requires separate authorization, all thirteen parents, verified recovery evidence for the 0.30 checkpoint and a clean baseline. The guest must remain dedicated to testing. Sign into the guest before testing and again after its offline restart.

The helper exercises the installed engine under the interactive user, reads back changes, tests Undo and checks a saved activity comparison across reboot. It removes up to two apps from a fixed list of reviewed, low-impact inbox apps (News, Weather, Tips, Sound Recorder, Clock, Feedback Hub, Movies & TV), confirms they stay removed after the restart and restores them. A guest with none of these apps fails the run. It also seeds two catalog startup entries whose only command creates an empty marker file. One is disabled through the engine with an immediate Undo round trip, then disabled again. After the restart the enabled control entry must have run and the disabled one must not, before Undo clears the approval flag. Unavailable restoration fails the run. It switches the active power plan to a built-in High performance, Balanced or Power saver plan with an immediate Undo round trip, creates an inactive Ultimate Performance copy only where the PC qualifies, turns off the three Start and search switches and reads each one back from the Settings page. After the restart the plan must persist, then Undo restores it, and the switches must still read off in Settings. The helper then signs out the lab user. Sign in again. The switches must still be off, then Undo must turn them back on in Settings. Keep measurements and raw evidence private.

Only with fresh consent, add `-OnlineCatalog -OnlineBatch` for the Microsoft WinGet lookups, VS Code and Telegram batch, GitHub release API and Google and Cloudflare ICMP checks. Networking comes after the offline measurements. Remove the adapter before checkpoint recovery. Older examples below describe historical tests.

The 0.14 desktop retired the standalone performance export page. Do not use VerifyExport for this build. The helper rejects that path before guest work. Previous export evidence applies only to the tested versions.

## Phase 11 offline validation
Use the signed upgrade pair and limited UI probe with `-VerifyPreferences -VerifyGaming` only in the authorized guest. The eleven-parent exception requires the complete verified chain with the successful offline-restored Phase 10 parent. No installer or online switches are permitted. The probe checks the ten preferences, cancels an install preview, reads independent registry and SPI baselines, verifies both profiles and Undo, and checks one ten-second sample per side for Focused play. Require receipt 7111 plus verified checkpoint restoration. No raw samples leave the guest. The exception is exhausted after one additional checkpoint.


**Status** — The initial deployment cycle and the automated upgrade and recovery cycle passed on Windows 11 build 26300. See [QA](../QA.md) for the scope. GitHub Actions only builds the helper and runs non-destructive tests. Both desktop packages exclude the helper. No code here enrolls the maintenance signer.

## Before running

Use an authorized Hyper-V lab host and a disposable, licensed Windows 11 x64 guest. Do not use the development machine as a guest. Use a standalone Generation 2 VM named exactly **DaDebloater11-Disposable**, one private local VHDX, no network adapters, no attached media, no pass-through devices or host shares. Remove unrelated data and credentials. Use the normal Windows 11 security requirements. Configure ProductionOnly checkpoints, disable automatic checkpoints, start with no existing checkpoints and confirm adequate host space. Use an isolated local guest administrator with a profile, supported Windows build and .NET 10 Desktop Runtime. Confirm the guest is idle, update state is settled and Windows deployment policy permits the signed test package. Never relax policy to force a pass.

The host needs PowerShell 7, Hyper-V management rights and [PowerShell Direct](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/powershell-direct). The script does not install Hyper-V, download Windows, activate a guest or create accounts. The online software tests temporarily change guest networking with separate consent. Ensure exclusive control until rollback completes. Do not pass guest credentials on a command line or store them in files.

## Prepare a fresh VM

After enabling Hyper-V and restarting the host, verify the VM management service is running. Use a fresh x64 ISO from [Microsoft's Windows 11 download page](https://www.microsoft.com/en-us/software-download/windows11). Record its exact language, build and SHA-256 from the page. Store the ISO on a local fixed drive in a trusted folder. Keep media, virtual disks, host details and credentials out of Git.

Run the following on the authorized Hyper-V host from a trusted checkout. Review the proposed path before confirming creation.

```powershell
./Lab/Test-Lab.ps1
$media = @{
    Iso = Read-Host 'Absolute path to the Microsoft x64 ISO'
    Sha256 = Read-Host 'Microsoft SHA-256 for this language and build'
}
./Lab/New-DisposableVM.ps1 @media -WhatIf
./Lab/New-DisposableVM.ps1 @media
```

The script requires at least 128 GiB free in the default Hyper-V disk location. It refuses to reuse an existing VM or disk. It creates a powered-off Generation 2 machine with 8 GiB RAM, four virtual processors, a 100 GiB dynamic VHDX, Secure Boot, a virtual TPM and no virtual network adapter. It sets DVD boot first and uses manual production-only checkpoints. If provisioning fails, inspect the partial VM before taking further action. There is no automatic deletion.

Record the returned VM ID. Use Hyper-V Manager to connect to the new VM and boot the installer. Only the owner should handle licensing, edition selection and account steps. Stop if Windows requires an online setup flow. Keep the guest isolated and avoid account or setup workarounds. Prepare the guest's x64 .NET 10 Desktop Runtime from a verified Microsoft offline installer. Eject installation media and confirm the clean baseline before the desktop cycle.

### First boot

Give the virtual machine console keyboard focus before startup. Press Space when prompted to boot from DVD. If the blank guest shows a UEFI boot summary after missing the prompt, choose Restart now inside the guest and retry. If the failure persists, verify the mounted image, its digest, DVD boot order and Secure Boot template. Keep Secure Boot enabled. During subsequent Windows installation restarts let the DVD prompt expire so the guest can boot from disk.

### Offline runtime

After reaching the Windows desktop, swap the Windows DVD for a data ISO containing just the verified Microsoft installer. Compare the installer SHA-256 inside the guest against the host build record and check its Microsoft signature before launch. The owner handles any license terms. Confirm that the guest's x64 `dotnet --list-runtimes` includes `Microsoft.WindowsDesktop.App 10.0.x`. Eject the ISO, re-query Get-VMDvdDrive to confirm an empty Path and complete any required guest restart before preflight.

### Guest access

Confirm the guest has zero network adapters after setup. In the guest, sign in once to a dedicated local administrator profile with a unique, nonempty password. Use that password only at the host's interactive PowerShell Direct credential prompt. A Windows Hello PIN is device-specific. If authentication fails, stop and check the guest account in Settings before retrying. Keep the host account and personal accounts out of the lab.

## Desktop cycle

Build the Lab package following RELEASE.md. Use a freshly built MSIX within its two-day validity. Independently confirm the expected SHA-256 from the successful build, package identity and intended VM ID. From the repository root on the lab host run

```powershell
./Lab/Test-Lab.ps1
Get-VM -Name DaDebloater11-Disposable | Format-List Id,Name,State,CheckpointType
$params = @{
    VMId = [guid](Read-Host 'Approved disposable VM ID')
    GuestCredential = Get-Credential
    Package = Read-Host 'Absolute path to the Lab MSIX'
    Sha256 = Read-Host 'Expected MSIX SHA-256 from the trusted build record'
}
./Lab/Invoke-DisposableVM.ps1 @params -WhatIf
./Lab/Invoke-DisposableVM.ps1 @params
```

WhatIf checks the package and host inventory. Live mode requests confirmation for the whole cycle including reversal of **all changes in the guest** since the new checkpoint. The guest baseline checks Windows, runtime, administrative context and absence of app registrations, test trust and markers. After the [checkpoint](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/checkpoints), the script transfers the MSIX into the guest, rechecks its digest, trusts only its public signer leaf in guest TrustedPeople and verifies Windows signature status. It writes and reads back one uniquely named HKLM marker. It installs the app, verifies the exact registration and project signatures, removes the current-user registration, checks absence and reinstalls it. The second registration and markers must disappear on rollback.

The host tries to restore only the newly created checkpoint in a finally block and verifies the guest baseline again. A failed transfer, app deployment, lost session or failed verification must be investigated. Host termination, power loss and lost checkpoint identity can prevent cleanup. Keep the guest isolated, preserve the checkpoint and host evidence, and have the lab owner verify the exact checkpoint before manual recovery. Discard the VM if recovery is uncertain. No checkpoint is automatically deleted.

## Interactive upgrade and recovery

The default above requires an empty checkpoint inventory. For a follow-up on the same disposable guest, explicitly supply `ParentCheckpoint` with the full chain of prior lab checkpoint GUIDs, newest first. Each link must match its VM, snapshot name, local disk chain and a report showing BaselineVerified. An incomplete exercise can have verified rollback. Never count that as a successful exercise. Branches, unlisted checkpoints and chains longer than eight are refused except for the approved Phase 9 and Phase 10 software cycles with nine and ten verified parents respectively. Keep the existing checkpoints intact. Each exercise creates and restores a fresh production checkpoint.

After the Release build and checks, run `./Package.ps1 -Mode Lab -LabUpgrade`. Record both MSIX hashes from the build. Rebuild both fixtures together. The revision now changes all four project binaries under the same disposable publisher. The guest verifies file versions, changed upgrade hashes and byte-identical recovery. Sign in to the guest desktop with the local lab administrator. Use the original package and hash in the parameters above and set these before WhatIf and the live run.

```powershell
$params.UpgradePackage = Read-Host 'Absolute path to Revision-Lab.msix from this same build'
$params.UpgradeSha256 = Read-Host 'Pinned revision SHA-256 from the build'
# Only for an approved follow-up, using independent local records
$params.ParentCheckpoint = [guid[]]((Read-Host 'Verified checkpoint IDs newest first, comma separated') -split ',')
```

In the interactive host console, follow the prompts for initial launch, in-place upgrade and restored launch. In the VM open DaDebloater11 TEST ONLY from Start, navigate between pages and confirm OPEN only after observing a responsive UI. Leave it running until the process check completes. Then close it and press Enter. Report any failure instead of confirming success. The lab checks the process path, session and account. After removing the upgrade it verifies absence and reinstalls the exact retained base package before any VM restore. This tests recovery of registration and launch only. No user-data migration, Store app recovery or maintenance enrollment is involved.

## Automated upgrade and recovery

Build the Release solution and run the release checks. Use `./Package.ps1 -Mode Lab -LabUpgrade -LabAutomation`. Record the two MSIX hashes and the separate LabProbe.zip hash from the trusted build. Keep all three files together. Use the same upgrade parameters above and set the probe digest **before** the dry run and live confirmation.

```powershell
$params.ProbeSha256 = Read-Host 'Pinned LabProbe.zip SHA-256 from the same build'
./Lab/Invoke-DisposableVM.ps1 @params -WhatIf
./Lab/Invoke-DisposableVM.ps1 @params
```

Sign in to the guest desktop with the local lab administrator first. Leave the session available and idle. The owner provides the guest password once through the host credential prompt and confirms the checkpoint cycle. No operator launch prompts are used in automated mode.

The host verifies the helper archive digest and file inventory. After the checkpoint the guest verifies the copy and both executable signatures, then uses a unique, on-demand, limited interactive task for each phase. The task has no trigger or saved password. Each helper checks its own account and rejects elevation. It activates the lab package by application ID, verifies the exact package full name and interactive session, finds the WPF window, selects Gaming and Overview through UI Automation, closes the window and checks the exit code. The task is unregistered in a finally block. The independent checkpoint restore must remove the helper directory, test signer, package, marker and staging files. Check the report for the ordered Initial, Upgrade and Recovery phases as well as verified rollback.

Probe results 1–7 identify account or arguments, activation, process identity, window, Gaming selection, Overview selection and clean exit respectively. Only 7100 means success. A timeout, missing phase, task failure or failed restore is incomplete. Keep failed reports and inspect them before retrying. This exercise cannot validate visual quality, user-data migration or recovery of other apps.

### Optional performance export

Only with fresh consent to sample the guest, set `$params.VerifyExport = $true` before the automated dry run and live confirmation. The guest profile must have no existing DaDebloater11-report-*.json files. On the first launch the probe opens Performance, measures for ten seconds and uses Save to profile. The helper requires schema 1 and ten readings. The guest compares the filename and report hash after upgrade, removal and recovery. No readings, paths or report digest leave the guest. The post-restore baseline requires the file to be absent. Steps 10–13 cover measurement, export readiness, file creation and report verification. This checks preservation of an external file only.

### Optional preference round trip

Set `$params.VerifyPreferences = $true` for both dry run and live confirmation with the signed automation pair. Do not combine with VerifyExport. Use a clean, unlocked guest desktop with no outstanding Undo records. Keep the guest offline throughout preference testing. After the first packaged launch, the lab copies the eight installed app files to a fresh Program Files subdirectory and compares their hashes. A separate limited process verifies that the copy runs without a package identity, then reads ten preferences, invokes the app's buttons, checks each changed value, requests Undo and compares all ten original states. Steps 20, 30, 40 and 50 begin Task View, menu, combo and list checks. Offsets 1 through 6 cover confirmation, readback, Undo, confirmation, restoration and preview reopening. Steps 60 through 110 cover centered icons, flashing, the desktop corner, tooltip motion, client animation and full-window dragging. Step 120 exercises the Discord preview and cancels before download. Require TenRestoredAndInstallCanceled plus the normal upgrade and rollback evidence. This verifies preference values, not rendered effects, online installations or persistence across sign-in.

### Phase 9 software cycle

Only with explicit software and licensing approval, stage the x64 user installers from the [VS Code 1.151.1 manifest](https://github.com/microsoft/winget-pkgs/blob/master/manifests/m/Microsoft/VisualStudioCode/1.151.1/Microsoft.VisualStudioCode.installer.yaml) and [Telegram 7.5.3 manifest](https://github.com/microsoft/winget-pkgs/blob/master/manifests/t/Telegram/TelegramDesktop/7.5.3/Telegram.TelegramDesktop.installer.yaml) as artifacts/Phase9Code.exe and artifacts/Phase9Telegram.exe. Never commit or distribute them. Set VerifyInstallers and VerifyPreferences for preflight and execution. Check for an unused guest profile and adequate free space. SHA-256 pins live in Software.ps1 and SoftwareProbe.cs. The limited helper checks the app executable, uninstaller and user registration before and after the vendor uninstall. The checkpoint handles remaining changes. Stop on any unexpected account, elevation or license prompt.

OnlineCatalog is a separate exception requiring fresh consent for Microsoft WinGet and potential Windows background traffic. The guest must begin offline. Only after both offline software checks does the host temporarily add the Hyper-V Default Switch, run exact WinGet show queries using the compiled catalog and remove the adapter in a finally block. Verify the adapter is gone before and after checkpoint restore. Require 223 unique successful results matching the current catalog, two InstalledRemoved receipts and verified rollback. A successful lookup does not prove installation, user scope suitability or agreement acceptance. Keep publisher downloads disabled unless separately authorized for the live batch below.

### Phase 10 live queue

Obtain fresh consent for the two named publishers, their terms, Microsoft WinGet and temporary network access. Set VerifyPreferences, OnlineCatalog and OnlineBatch together on the signed automation pair. Omit VerifyInstallers and VerifyExport. Inspect the dry run first. The historical ten-parent exception requires the successful disconnected Phase 9 baseline. Never discard prior checkpoints to make the check pass.

The limited helper runs at most three exact WinGet show lookups concurrently. A failed query gets one retry. Compare every ID and exit code with the compiled catalog. If the two target lookups succeeded, the guest selects Visual Studio Code and Telegram Desktop using the portable app’s search and checkboxes, confirms the two-entry review, validates both app results, files and user registrations and requests exact user-scope WinGet uninstalls in reverse order. Stop at unexpected account, licensing or administrator prompts. No agreements are accepted by the helper. The host checks both target apps absent before the checkpoint and after restore. The offline fixtures use a separate path and never count as a live batch receipt.

Require BothInstalledAndRemoved, all 223 distinct expected catalog IDs with zero exits, Disconnected, DesktopCycleVerified and BaselineVerified. The progress file is diagnostic only. Failure codes 301–307 cover the baseline, launch and selection. Codes 308–312 cover completion, file checks and exit. Codes 313–315 cover removal. The adapter is removed in a finally block and the lab checks for a clean baseline after checkpoint restore. Keep the guest offline outside this test.

## Evidence and limits

Keep artifacts/lab/*.json private. Record the commit and host configuration alongside the report. Require DesktopCycleVerified, BaselineVerified and independent confirmation of the correct guest. No report, an incomplete result or a script error means no pass. A restored baseline covers the named indicators only. Test interactive launch, runtime absence, UI behavior and upgrades separately. A remote session may lack an interactive user profile for AppX deployment. Record a failure in that case.

The HKLM marker checks guest administrator writes. Broker stays NotRun. Before separate broker testing, complete the independent security review and signed provisioning contract in MAINTENANCE.md. Use a fresh checkpoint for each QA.md scenario. Capture signed identities, before and after registration and dependency inventories for both test accounts, UAC refusal, interrupted journals, independently verified backups, restore point status and post-reboot checks. Never treat a VM reset as proof that application-level undo restored user data or servicing changes.
