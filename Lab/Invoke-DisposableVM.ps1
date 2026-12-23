#requires -Version 7.2
[CmdletBinding(SupportsShouldProcess,ConfirmImpact='High')]
param(
    [Parameter(Mandatory)][guid]$VMId,
    [Parameter(Mandatory)][pscredential]$GuestCredential,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Sha256,
    [string]$UpgradePackage,
    [string]$UpgradeSha256,
    [string]$ProbeSha256,
    [switch]$VerifyExport,
    [switch]$VerifyPreferences,
    [switch]$VerifyGaming,
    [Alias('RegularOnly')][switch]$Verify030,
    [switch]$Reuse030,
    [switch]$HomeGuest,
    [switch]$VerifyInstallers,
    [switch]$OnlineDrivers,
    [switch]$OnlineCatalog,
    [switch]$OnlineBatch,
    [switch]$BatchOnly,
    [switch]$TweaksOnly,
    [switch]$SecondGuest,
    [switch]$BulkOnly,
    [switch]$HardOnly,
    [switch]$CutsOnly,
    [switch]$LevelsOnly,
    [switch]$ChaosOnly,
    [switch]$ChaosAllOnly,
    [switch]$DailyOnly,
    [switch]$MixOnly,
    [switch]$AllOnly,
    [switch]$RescueOnly,
    [switch]$TenOnly,
    [switch]$ClockOnly,
    [switch]$FullOnly,
    [switch]$BrokenOnly,
    [switch]$OtherOnly,
    [switch]$BlastOnly,
    [switch]$BootOnly,
    [switch]$StripOnly,
    [switch]$BlueOnly,
    [ValidateSet('Second','Third','Fourth')][string]$Copy = 'Second',
    [ValidateRange(0,16)][int]$MemoryGB = 0,
    [switch]$SetupOnly,
    [string]$SetupFolder,
    [string]$SetupSha256,
    [string]$SetupOlderSha256,
    [guid[]]$ParentCheckpoint = @()
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/../Release/Tools.ps1"
. "$PSScriptRoot/Checks.ps1"
. "$PSScriptRoot/Software.ps1"
. "$PSScriptRoot/Activity.ps1"
. "$PSScriptRoot/BootEvidence.ps1"
. "$PSScriptRoot/Installer.ps1"
# Windows 11 Home uses its own VM: the first run starts without checkpoints, later runs restore that one checkpoint.
if ($OnlineDrivers -and (!$Verify030 -or $HomeGuest -or $VerifyInstallers)) { throw "Expected isolated Windows 11 Pro driver stage" }
if ($HomeGuest -and (!$Verify030 -or $OnlineCatalog -or $OnlineBatch -or (!$Reuse030 -and $ParentCheckpoint.Count))) {
    throw 'Home requires its own offline cycle'
}
if ($BatchOnly -and (!$Reuse030 -or !$ProbeSha256 -or $HomeGuest -or $Verify030 -or $VerifyGaming -or $VerifyPreferences -or $VerifyInstallers -or
    $VerifyExport -or $OnlineDrivers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Expected a dedicated install and uninstall run on the reused checkpoint' }
if ($TweaksOnly -and (!$Reuse030 -or !$ProbeSha256 -or $BatchOnly -or $HomeGuest -or $Verify030 -or $VerifyGaming -or $VerifyPreferences -or $VerifyInstallers -or
    $VerifyExport -or $OnlineDrivers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Expected a dedicated offline tweak run on the reused checkpoint' }
if ($ChaosAllOnly) { if ($ChaosOnly) { throw 'Choose one chaos run' }; $ChaosOnly = $true }
# The owner's four rounds of 23 December 2026: a normal user, creative mixes, chaos with every option, and all of it on one Windows.
$rounds = @($labRounds | Where-Object { $PSBoundParameters[$_] })
$fourOnly = $rounds.Count -gt 0
if ($rounds.Count + [int][bool]$ChaosOnly -gt 1) { throw 'Choose one round' }
$ownRun = $ChaosOnly -or $fourOnly
if ($ownRun -and ((!$Reuse030 -and !$SecondGuest) -or !$ProbeSha256 -or $LevelsOnly -or $BulkOnly -or $HardOnly -or $CutsOnly -or $SetupOnly -or $TweaksOnly -or $BatchOnly -or $HomeGuest -or $Verify030 -or $VerifyGaming -or $VerifyPreferences -or
    $VerifyInstallers -or $VerifyExport -or $OnlineDrivers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Expected a dedicated offline chaos run on the reused checkpoint' }
if ($SetupOnly -and (!$Reuse030 -or !$ProbeSha256 -or $SecondGuest -or $LevelsOnly -or $BulkOnly -or $HardOnly -or $CutsOnly -or $TweaksOnly -or $BatchOnly -or $HomeGuest -or $Verify030 -or $VerifyGaming -or $VerifyPreferences -or
    $VerifyInstallers -or $VerifyExport -or $OnlineDrivers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Expected a dedicated offline installer run on the reused checkpoint' }
# Without a folder the installer of the private pin list is used. Its digests are checked the same way.
if ($SetupOnly -and !($SetupFolder -or $SetupSha256 -or $SetupOlderSha256)) {
    $pin = Get-Content -LiteralPath "$PSScriptRoot/../artifacts/final-pins.json" -Raw | ConvertFrom-Json
    $SetupFolder = $pin.SetupFolder; $SetupSha256 = $pin.SetupSha256; $SetupOlderSha256 = $pin.SetupOlderSha256
}
if ($SetupOnly -ne [bool]($SetupFolder -or $SetupSha256 -or $SetupOlderSha256)) { throw 'SetupOnly needs the installer folder and both digests' }
if ($SetupOnly) { $setup = Confirm-LabSetup $SetupFolder $SetupSha256 $SetupOlderSha256; $setup.Published = Confirm-LabPublished "$PSScriptRoot/../artifacts/published/$published" }
# The second VM is an offline copy of the clean Pro checkpoint. Like Home, its first run takes its own checkpoint.
if ($SecondGuest -and ($HomeGuest -or $BatchOnly -or $TweaksOnly -or $OnlineDrivers -or $OnlineCatalog -or $OnlineBatch -or (@($Verify030,$BulkOnly,$HardOnly,$CutsOnly,$LevelsOnly,$ChaosOnly,$fourOnly | Where-Object { $_ })).Count -ne 1 -or
    (!$Reuse030 -and $ParentCheckpoint.Count))) { throw 'The second guest runs one offline cycle at a time' }
if (!$SecondGuest -and $Copy -cne 'Second') { throw 'Copy belongs to an offline copy' }
if (($BulkOnly -or $HardOnly -or $CutsOnly -or $LevelsOnly) -and (!$SecondGuest -or !$ProbeSha256 -or $VerifyGaming -or $VerifyPreferences -or $VerifyInstallers -or $VerifyExport)) { throw 'Expected a dedicated bulk run on the second guest' }
$ownChain = $HomeGuest -or $SecondGuest
if ($Reuse030 -and ((!$Verify030 -and !$BatchOnly -and !$TweaksOnly -and !$BulkOnly -and !$HardOnly -and !$CutsOnly -and !$LevelsOnly -and !$ownRun -and !$SetupOnly) -or $ParentCheckpoint.Count -ne $(if ($ownChain) {1} else {13}))) {throw 'Expected verified 0.30 checkpoint for retry'}
if ($Verify030 -and ($VerifyGaming -or $VerifyPreferences -or $VerifyInstallers -or $VerifyExport -or
    !$ProbeSha256 -or (!$Reuse030 -and !$ownChain -and $ParentCheckpoint.Count -ne 12))) { throw 'Expected the approved twelve-parent 0.30 cycle' }
if ($VerifyGaming -and (!$VerifyPreferences -or $VerifyInstallers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Gaming requires offline preference cycle' }
if ($OnlineBatch -and (!$OnlineCatalog -or (!$VerifyPreferences -and !$Verify030) -or $VerifyInstallers)) {
    throw 'Online batch requires a separate catalog and preference cycle'
}
if ($OnlineCatalog -and !$VerifyInstallers -and !$OnlineBatch) { throw 'Online checks require the software cycle' }
if ($VerifyInstallers) {
    if (!$VerifyPreferences) { throw 'Software cycle requires preference verification' }
    foreach ($mode in $fixtures.Keys) {
        Confirm-InstallerFixture "$PSScriptRoot/../artifacts/Phase9$mode.exe" $fixtures[$mode]
    }
}
$signer = Confirm-LabPackage $Package $Sha256
$interactive = [bool]($UpgradePackage -or $UpgradeSha256)
$automated = $PSBoundParameters.ContainsKey('ProbeSha256')
if ($VerifyExport) { throw 'The report export page was retired in 0.14. Use the existing gaming probe for activity samples.' }
if ($VerifyPreferences -and (!$automated -or $VerifyExport)) { throw 'Preference testing requires its own automated cycle' }
if ($automated) {
    if (!$interactive) { throw 'Automated launch requires an upgrade pair' }
    $probePath = Join-Path (Split-Path -Parent $Package) 'LabProbe.zip'
    Confirm-LabProbe $probePath $ProbeSha256
}
if ($interactive) {
    $next = Confirm-LabPackage $UpgradePackage $UpgradeSha256 -Revision
    Confirm-LabPair $signer $next
}
Import-Module Hyper-V -ErrorAction Stop
$vm = Get-VM -Id $VMId
$disks = @(Get-VMHardDiskDrive -VM $vm)
$adapters = @(Get-VMNetworkAdapter -VM $vm)
$child = $ParentCheckpoint.Count -gt 0
$vmName = if ($HomeGuest) { 'DaDebloater11-Home' } elseif ($SecondGuest) { "DaDebloater11-$Copy" } else { 'DaDebloater11-Disposable' }
Confirm-LabMachine $vm $VMId $adapters $disks -ChildDisk:$child -Name $vmName
$existing = @(Get-VMSnapshot -VM $vm)
if ($existing.Count -gt 8 -and (!$child -or $vm.ParentSnapshotId -ne $ParentCheckpoint[0] -or
    !(($existing.Count -eq 9 -and $VerifyInstallers) -or ($existing.Count -eq 10 -and $OnlineBatch) -or
      ($existing.Count -eq 11 -and $VerifyGaming) -or ($existing.Count -eq 12 -and $Verify030) -or ($existing.Count -eq 13 -and $Reuse030)))) {
    throw 'Only the approved software or gaming cycles may extend this chain'
}
if ($child) {
    if ($existing.Count -ne $ParentCheckpoint.Count -or $existing.Count -gt 13 -or
        @($ParentCheckpoint | Sort-Object -Unique).Count -ne $existing.Count) {
        throw 'Expected the complete approved checkpoint chain'
    }
    $link = $vm
    $path = $disks[0].Path
    foreach ($approved in $ParentCheckpoint) {
        $selected = @($existing | Where-Object Id -eq $approved)
        if ($selected.Count -ne 1 -or $selected[0].Name -cnotmatch '^DaDebloater11-([0-9a-f]{32})$') {
            throw 'Unexpected snapshot identity'
        }
        $prior = Get-Content -LiteralPath "$PSScriptRoot/../artifacts/lab/$($Matches[1]).json" -Raw | ConvertFrom-Json
        if ($HomeGuest -and ($prior.Edition -cnotin 'Core','CoreN','CoreSingleLanguage' -or $prior.Rollback -cne 'BaselineVerified')) {
            throw 'Not a restored Home checkpoint'
        }
        if ($SecondGuest -and ($prior.Version -cnotin '0.40.0.0','1.0.0.0' -or $prior.Rollback -cne 'BaselineVerified')) { throw 'Not a restored checkpoint of the second guest' }
        if (!$ownChain -and $Reuse030 -and $approved -eq $ParentCheckpoint[0] -and
            ($prior.Version -cne '0.30.0.0' -or $prior.Rollback -cne 'BaselineVerified' -or !$prior.Activity30)) {
            throw 'Not the restored 0.30 test checkpoint'
        }
        if (!$ownChain -and ($Verify030 -or $BatchOnly -or $TweaksOnly -or $ownRun -or $SetupOnly) -and $approved -eq $ParentCheckpoint[[int]$Reuse030.IsPresent] -and
            ($prior.Version -cne '0.11.0.0' -or $prior.Gaming -cne 'ProfilesRestoredAndSamplesVerified' -or
             $prior.Outcome -cne 'DesktopCycleVerified')) { throw 'Expected verified Phase 11 parent' }
        if ($existing.Count -eq 11 -and $approved -eq $ParentCheckpoint[0] -and
            ($prior.Version -cne '0.10.0.0' -or $prior.Preferences -cne 'TenRestoredAndInstallCanceled' -or
             $prior.Batch -cne 'BothInstalledAndRemoved' -or !$prior.Disconnected -or $prior.Catalog.Count -ne 223 -or
             $prior.Outcome -cne 'DesktopCycleVerified')) { throw 'Expected verified Phase 10 parent' }
        if ($existing.Count -eq 10 -and $approved -eq $ParentCheckpoint[0] -and
            ($prior.Version -cne '0.9.0.0' -or $prior.Preferences -cne 'TenRestoredAndInstallCanceled' -or
            $prior.Outcome -cne 'DesktopCycleVerified' -or !$prior.Disconnected -or
            ($prior.Installers -join ',') -cne 'Code-InstalledRemoved,Telegram-InstalledRemoved')) {
            throw 'Expected verified Phase 9 parent'
        }
        if ($existing.Count -eq 9 -and $approved -eq $ParentCheckpoint[0] -and
            ($prior.Version -cne '0.8.0.0' -or $prior.Preferences -cne 'FourRestoredAndInstallCanceled' -or
            $prior.Outcome -cne 'DesktopCycleVerified')) { throw 'Expected verified Phase 8 parent' }
        $original = @(Get-VMHardDiskDrive -VMSnapshot $selected[0])
        if ($original.Count -ne 1 -or $original[0].SupportPersistentReservations) { throw 'Unexpected snapshot disk inventory' }
        $middle = $approved -ne $ParentCheckpoint[-1]
        Confirm-LabParent $link $selected $approved $prior (Get-VHD -Path $path) $original[0].Path -Intermediate:$middle
        $path = $original[0].Path
        $link = @{Id=$VMId; ParentSnapshotId=$selected[0].ParentSnapshotId}
    }
} elseif ($existing.Count) { throw 'Unexpected existing checkpoint' }
Confirm-LabBootSecurity (Get-VMFirmware -VM $vm) (Get-VMSecurity -VM $vm)
if ((Get-VMDvdDrive -VM $vm | Where-Object Path) -or
    (Get-VMAssignableDevice -VMName $vm.Name) -or (Get-VMFibreChannelHba -VM $vm)) {
    throw 'Attached media and pass-through devices are not allowed'
}
$tag = [guid]::NewGuid().ToString('N')

. "$PSScriptRoot/Cycle.ps1"
$evidence = [ordered]@{
    Run=$tag; Started=[datetime]::UtcNow.ToString('o'); PackageSHA256=$Sha256; Signer=$signer.Thumbprint
    Version=$signer.Version; GuestBuild=$null; Edition=$null; Checkpoint=$null; Lifecycle='Pending'
    PrivilegedMarker='Pending'; Rollback='Pending'; Broker='NotRun'; Outcome='Incomplete'
}
if ($interactive) {
    $evidence.UpgradeSHA256=$UpgradeSha256
    $evidence.UpgradeVersion=$next.Version
    $evidence.Interactive='Pending'
    $evidence.AppRecovery='Pending'
    if ($automated) {
        $evidence.ProbeSHA256=$ProbeSha256
        $evidence.VerifiedLaunches=@()
        if ($VerifyExport) { $evidence.ReportChecks=@() }
        if ($Verify030) { $evidence.Activity30=@(); $evidence.Rebooted=$false; $evidence.SignedOut=$false; $evidence.PowerCuts=0 }
        if ($OnlineDrivers) { $evidence.Drivers34=0; $evidence.Disconnected=$false }
        if ($VerifyGaming) { $evidence.Gaming='Pending' }
        if ($VerifyPreferences) { $evidence.Preferences='Pending' }
        if ($VerifyInstallers) { $evidence.Installers=@() }
        if ($OnlineCatalog) { $evidence.Catalog=@(); $evidence.Disconnected=$false }
        if ($OnlineBatch) { $evidence.Batch='Pending' }
        if ($TweaksOnly) { $evidence.Scope='TweaksOnly'; $evidence.Tweaks=@(); $evidence.Activity30=@() }
        if ($BulkOnly) { $evidence.Scope='BulkOnly'; $evidence.Tweaks=@(); $evidence.Activity30=@() }
        if ($HardOnly) { $evidence.Scope='HardOnly'; $evidence.Tweaks=@(); $evidence.Activity30=@(); $evidence.PowerCuts=0 }
        if ($CutsOnly) { $evidence.Scope='CutsOnly'; $evidence.Tweaks=@(); $evidence.Activity30=@(); $evidence.Repeats=@() }
        if ($LevelsOnly) { $evidence.Scope='LevelsOnly'; $evidence.Tweaks=@(); $evidence.Activity30=@() }
        if ($ChaosOnly) { $evidence.Scope=$(if ($ChaosAllOnly) {'ChaosAllOnly'} else {'ChaosOnly'}); $evidence.Tweaks=@(); $evidence.Activity30=@(); $evidence.PowerCuts=0 }
        if ($fourOnly) { $evidence.Scope=$rounds[0]; $evidence.Looks=@(); $evidence.Tweaks=@(); $evidence.Activity30=@(); $evidence.PowerCuts=0; $evidence.Steps=@() }
        if ($SetupOnly) { $evidence.Scope='SetupOnly'; $evidence.PowerCuts=0; $evidence.InstallerSHA256=$SetupSha256; $evidence.Setup=@(); $evidence.Tweaks=@(); $evidence.Activity30=@(); $evidence.UpdateCode=$null }
        if ($BatchOnly) { $evidence.Scope='BatchOnly'; $evidence.Batch='Pending'; $evidence.Disconnected=$false }
    }
}
function Open-GuestSession([switch]$AfterRestore) {
    $deadline = [datetime]::UtcNow.AddMinutes(3)
    $again = 0
    do {
        try { return New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop }
        catch {
            # A wrong password stays wrong.
            if ("$_" -match 'credential is invalid|user name or password') { throw }
            if (!$AfterRestore -and !$ownRun) { throw }
            if ([datetime]::UtcNow -ge $deadline) {
                # Several hard stops in a row can bring up the repair screen, which waits for a person. Keep a picture, then start the guest again.
                $again++
                if (!$ownRun -or $again -gt 3) { throw }
                Write-LabStage "  no answer from the guest, start $again. Taking a picture of the screen"
                try { Save-LabScreen "$report-open$again.bmp" } catch { Write-LabStage "  no picture: $($_.Exception.Message)" }
                $stuck = Get-VM -Id $VMId
                if ($stuck.Name -cne $vmName) { throw 'Unexpected power target' }
                if ($stuck.State -ne 'Off') { Stop-VM -VM $stuck -TurnOff -Force -Confirm:$false }
                Start-LabPower
                $deadline = [datetime]::UtcNow.AddMinutes(4)
            }
            Start-Sleep -Seconds 5
        }
    } while ($true)
}
function Test-GuestBaseline {
    if (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId)) { throw 'Guest not isolated' }
    if ($OnlineBatch -or $BatchOnly) {
        Invoke-Command -Session $session -ScriptBlock {
            if ((Test-Path "$env:LOCALAPPDATA\Programs\Microsoft VS Code\Code.exe") -or
                (Test-Path "$env:APPDATA\Telegram Desktop\Telegram.exe") -or
                (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
                    Where-Object DisplayName -match '^(Microsoft Visual Studio Code|Telegram Desktop)')) {
                throw 'Expected no batch applications'
            }
        }
    }
    Invoke-Command -Session $session -ScriptBlock $guestCheck -ArgumentList $signer.Thumbprint,$tag,([bool]$VerifyExport)
}
if($Verify030 -and $signer.Version -notin '0.31.0.0','0.32.0.0','0.33.0.0','0.34.0.0','0.39.0.0','0.40.0.0','1.0.0.0'){throw 'Unexpected lab package version'}
if ($OnlineDrivers -and $signer.Version -notin '0.34.0.0','0.39.0.0','0.40.0.0','1.0.0.0') {throw 'Unexpected driver probe version'}
if ($BatchOnly -and $signer.Version -notin '0.39.0.0','0.40.0.0','1.0.0.0') {throw 'Expected 0.39 batch probe'}
if (($TweaksOnly -or $BulkOnly -or $HardOnly -or $CutsOnly -or $LevelsOnly -or $ownRun -or $SetupOnly) -and $signer.Version -cnotin '0.40.0.0','1.0.0.0') {throw 'Expected 0.40 or 1.0 tweak probe'}
if ($OnlineCatalog -and $signer.Version -notin '0.39.0.0','0.40.0.0','1.0.0.0') {throw 'Expected 0.39 catalog probe'}
$steps = if ($interactive) { 'interactive launch, upgrade, removal and recovery' } else { 'removal and reinstall' }
if ($automated) { $steps += ' using temporary limited interactive guest tasks' }
if ($VerifyExport) { $steps += ' with one 10-second guest sample and local JSON export' }
if ($Verify030) { $steps += ', offline preference tests, removal of up to two reviewed inbox apps, two seeded startup entries with one disabled, a power plan switch, three Start and search switches checked in Windows Settings, samples, guest reboot, persistence checks, app restoration, Undo, a guest sign-out, switch restoration, twenty killed preset changes and TWO HARD POWER CUTS of this VM during preset changes, each recovered with Undo'
    if($OnlineCatalog){ $steps += ', GitHub release lookup and Cloudflare and Google ping tests' }
}
if ($VerifyGaming) { $steps += ' with two gaming profiles, Undo and two 10-second guest samples' }
if ($VerifyPreferences) { $steps += ' with ten taskbar and visual preference toggles and Undo plus canceled WinGet preview' }
if ($VerifyInstallers) { $steps += ', offline VS Code and Telegram installation and removal' }
if ($OnlineCatalog) { $steps += ', temporary Default Switch for Microsoft WinGet catalog lookups and Windows background traffic, then disconnect' }
if ($OnlineDrivers) { $steps += ', temporary Default Switch for Microsoft Windows Update driver search and background traffic, then disconnect' }
if ($OnlineBatch) { $steps += ' after a live VS Code and Telegram WinGet batch and user-scope removal' }
if ($TweaksOnly) { $steps += ', then EVERY compiled tweak including Defender, SmartScreen, Windows Update, UAC, memory integrity, boot and service changes, applied and undone inside this isolated guest across restarts, then EVERY one-way removal and cleanup (Edge, OneDrive, AI components, Xbox, Store, restore points, drive decryption) and a third restart' }
if ($BulkOnly) { $steps += ', then twelve tweaks, each preset and every compatible tweak including Defender, updates, boot and service changes applied and undone in single steps inside this isolated guest, with one restart' }
if ($CutsOnly) { $steps += ', then twenty-four power cuts, half during administrator changes and half while idle, inside this isolated guest' }
if ($HardOnly) { $steps += ', then each preset kept through its own restart and undone in random order, the change killed eight times per side and two power cuts during it, inside this isolated guest' }
if ($LevelsOnly) { $steps += ', then idle samples before and after Light, Medium and Heavy, each applied and followed by a restart, and once more after Undo, inside this isolated guest' }
if ($ChaosAllOnly) { $steps += ', then every option in any order, HIGH-RISK ones included (updates, Defender, start options and services off), through a restart and two power cuts inside this isolated guest' }
elseif ($ChaosOnly) { $steps += ', then random levels, settings and tweaks in any order through a restart and two power cuts, and DELIBERATE DAMAGE: broken Undo records, deleted keys, one deleted service and task, denied access and a full disk, inside this isolated guest' }
if ($fourOnly) { $steps += ', then levels, random selections of every option (HIGH-RISK ones included), restarts, checkpoints of this guest and, depending on the round, power cuts, deliberate damage, Safe Mode, a moved clock, a full disk or a temporary second account, inside this isolated guest' }
if ($ownRun) { $steps += '. The guest signs in by itself during the round' }
if ($SetupOnly) { $steps += ', then the public installer: an older test copy, its buttons on Tools, Home, Basic settings, startup and Restore, every level through its administrator starter, an update while the app is open, drive optimization, removal of up to two reviewed apps, one restart, a removal killed eight times and ONE HARD POWER CUT during it, a fake update server inside the guest that the published 0.39 asks, a refused downgrade and uninstall. A PERSON answers eight Windows permission questions in the guest' }
if ($BatchOnly) { $steps += ', then a live WinGet install and user-scope uninstall of VS Code and Telegram over a temporary Default Switch, then disconnect' }
if (!$PSCmdlet.ShouldProcess("$vmName ($VMId)",
    "Checkpoint, install lab signer and desktop inside the guest, exercise $steps, then revert ALL guest changes since checkpoint")) { return }
$reports = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../artifacts/lab')).FullName
$report = Join-Path $reports "$tag.json"
function Write-LabStage([string]$stage) {
    Write-Host $stage
    Add-Content -LiteralPath "$report.progress" -Value "$([datetime]::UtcNow.ToString('o')) $stage"
}
try {
    # Idle samples need the memory of an ordinary PC. The usual size comes back with the checkpoint below.
    if ($LevelsOnly -and $MemoryGB -and $MemoryGB -lt 8) {
        $current = Get-VM -Id $VMId
        if ($current.Name -cne $vmName) { throw 'Unexpected power target' }
        if ($current.State -ne 'Off') { Stop-VM -VM $current -TurnOff -Force -Confirm:$false }
        Set-VMMemory -VM (Get-VM -Id $VMId) -DynamicMemoryEnabled $false -StartupBytes 8GB
        Start-LabPower
        Write-LabStage 'Fixed memory of 8 GB for the samples'
        Start-Sleep -Seconds 60
    }
    Invoke-LabCycle $evidence {
        # Right after a restore the guest needs a moment. A few tries only, so a wrong password cannot lock the account.
        $session = $null
        for ($try=1; !$session; $try++) {
            try { $session = Open-GuestSession } catch { if ($try -ge 5) { throw }; Start-Sleep -Seconds 10 }
        }
        try {
            if ($interactive) {
                if($Verify030 -or $BatchOnly -or $TweaksOnly -or $BulkOnly -or $HardOnly -or $CutsOnly -or $LevelsOnly -or $ownRun -or $SetupOnly){
                    $session=Enable-LabSignIn $session
                    $loginDeadline=[datetime]::UtcNow.AddMinutes(6)
                    while(!(Invoke-Command -Session $session -ScriptBlock $desktopReady30)){
                        if([datetime]::UtcNow -gt $loginDeadline){throw "Sign in to guest first"}
                        Start-Sleep -Seconds 4
                    }
                }
                Invoke-Command -Session $session -ScriptBlock {
                    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
                    $shell = @(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object {
                        $_.SessionId -gt 0 -and (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid
                    })
                    if (!$shell.Count) { throw 'Sign in to the guest desktop with the local lab administrator first' }
                }
            }
            $edition = Invoke-Command -Session $session -ScriptBlock {
                (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').EditionID }
            $evidence.Edition = [string]$edition
            if ($HomeGuest -ne ($edition -cin 'Core','CoreN','CoreSingleLanguage')) { throw 'Unexpected Windows edition for this run' }
            Test-GuestBaseline
        }
        finally { Remove-PSSession -Session $session }
    } {
        if($Reuse030) {
            $evidence.Reused=$true
            Write-LabStage 'Reusing authorized 0.30 checkpoint after baseline verification'
            return $ParentCheckpoint[0]
        }
        $snapshot = Checkpoint-VM -VM $vm -SnapshotName "DaDebloater11-$tag" -Passthru
        if (!$snapshot -or $snapshot.VMId -ne $VMId) { throw 'Checkpoint identity mismatch' }
        $snapshot.Id
    } {
        $session = Open-GuestSession
        try {
            $folder = Invoke-Command -Session $session -ArgumentList $tag -ScriptBlock {
                param($tag)
                (New-Item -ItemType Directory -Path "$env:ProgramData\DaDebloater11Lab-$tag" -ErrorAction Stop).FullName
            }
            Copy-Item -LiteralPath $Package -Destination "$folder\test.msix" -ToSession $session
            if ($interactive) {
                Copy-Item -LiteralPath $UpgradePackage -Destination "$folder\revision.msix" -ToSession $session
            }
            if ($automated) {
                Copy-Item -LiteralPath $probePath -Destination "$folder\LabProbe.zip" -ToSession $session
            }
            Invoke-Command -Session $session -ScriptBlock $guestExercise -ArgumentList $signer.Thumbprint,$tag,$Sha256,$signer.Version,$UpgradeSha256,$ProbeSha256,([bool]$VerifyExport),([bool]$VerifyPreferences),([bool]$VerifyGaming),([bool]($Verify030 -or $BatchOnly -or $TweaksOnly -or $BulkOnly -or $CutsOnly -or $HardOnly -or $LevelsOnly -or $ownRun -or $SetupOnly)) |
                ForEach-Object {
                    if ($automated -and $_ -cin 'Initial','Upgrade','Recovery') {
                        $evidence.VerifiedLaunches += [string]$_
                        Write-LabStage "Verified guest UI and clean exit for $_"
                    } elseif ($automated -and $_ -cmatch '^Slow:(Initial|Upgrade|Recovery) ([0-9]{2,3}) s$') {
                        Write-LabStage "  slow · a page of $($Matches[1]) needed $($Matches[2]) seconds"
                    } elseif ($VerifyGaming -and $_ -ceq 'ProfilesRestoredAndSamplesVerified') {
                        $evidence.Gaming = [string]$_
                        Write-LabStage 'Both gaming profiles restored and samples verified'
                    } elseif ($VerifyPreferences -and $_ -ceq 'TenRestoredAndInstallCanceled') {
                        $evidence.Preferences = [string]$_
                        Write-LabStage 'Ten preference round trips and installer cancellation passed'
                    } elseif ($VerifyExport -and $_ -cin 'Exported','AfterUpgrade','AfterRemoval','AfterRecovery') {
                        $evidence.ReportChecks += [string]$_
                    } else { $_ }
                }
            if ($Verify030) {
                Invoke-Activity30 $session 'Before30'
                if (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId)) { throw 'Network detected before restart' }
                $session = Restart-LabGuest $session
                $evidence.Rebooted=$true
                Invoke-Activity30 $session 'After30'
                # Sign out the lab user, not the guest, to prove the Start switches survive a fresh sign-in.
                Write-LabStage 'Signing out the guest user. Sign back in to the guest desktop.'
                $desktops=@(Invoke-Command -Session $session -ScriptBlock {
                    $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
                    $shell=@(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object {
                        $_.SessionId -gt 0 -and (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid })
                    $shell | ForEach-Object { "$($_.ProcessId) $($_.CreationDate.Ticks)" }
                    $ids=@($shell.SessionId | Sort-Object -Unique)
                    if($ids.Count -ne 1){ throw 'Expected one interactive lab session' }
                    # Windows signs the same account in again by itself. If it does not, the runner waits for a person as before.
                    Set-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon' -Name ForceAutoLogon -Value '1' -Type String
                    & "$env:SystemRoot\System32\logoff.exe" $ids[0]
                    if($LASTEXITCODE){ throw 'Guest sign-out failed' }
                })
                # The next desktop can be there within seconds, so the old one has to be gone, not every one.
                $limit=[datetime]::UtcNow.AddMinutes(2)
                while(Invoke-Command -Session $session -ArgumentList (,$desktops) -ScriptBlock { param($desktops) [bool]@(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object { $desktops -ccontains "$($_.ProcessId) $($_.CreationDate.Ticks)" }).Count }){
                    if([datetime]::UtcNow -gt $limit){throw 'Sign-out unverified'}
                    Start-Sleep -Seconds 2
                }
                $evidence.SignedOut=$true
                $limit=[datetime]::UtcNow.AddMinutes(12)
                while(!(Invoke-Command -Session $session -ScriptBlock $desktopReady30)){
                    if([datetime]::UtcNow -gt $limit){throw 'Guest sign-in timeout'}
                    Start-Sleep -Seconds 4
                }
                Start-Sleep -Seconds 20
                Invoke-Activity30 $session 'Final30'
                Invoke-Activity30 $session 'Crash30'
                foreach ($cut in 1,2) {
                    $null = Invoke-Command -Session $session -ScriptBlock $guestSoftware -ArgumentList $tag,'Loop30','',$signer.Thumbprint
                    Start-Sleep -Milliseconds (Get-Random -Minimum 300 -Maximum 4000)
                    # Hard power loss of the verified lab guest only. No shutdown, no flush.
                    $target = Get-VM -Id $VMId
                    if ($target.Name -cne $vmName -or $target.State -ne 'Running') { throw 'Unexpected power target' }
                    Stop-VM -VM $target -TurnOff -Force -Confirm:$false
                    if ((Get-VM -Id $VMId).State -ne 'Off') { throw 'Power cut unverified' }
                    Remove-PSSession -Session $session -ErrorAction SilentlyContinue
                    Write-LabStage "Power cut $cut of 2 done. Starting the guest. Sign back in to the guest desktop."
                    Start-LabPower
                    $session = Open-GuestSession -AfterRestore
                    $limit=[datetime]::UtcNow.AddMinutes(12)
                    while(!(Invoke-Command -Session $session -ScriptBlock $desktopReady30)){
                        if([datetime]::UtcNow -gt $limit){throw 'Guest sign-in timeout'}
                        Start-Sleep -Seconds 4
                    }
                    Start-Sleep -Seconds 20
                    Invoke-Activity30 $session 'Recover30'
                    $evidence.PowerCuts=$cut
                }
            }
            if ($VerifyInstallers) {
                foreach ($mode in $fixtures.Keys) {
                    if (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId)) { throw 'Installer requires isolation' }
                    Copy-Item -LiteralPath "$PSScriptRoot/../artifacts/Phase9$mode.exe" -Destination "$folder\$mode.exe" -ToSession $session
                    $receipt = Invoke-Command -Session $session -ScriptBlock $guestSoftware -ArgumentList $tag,$mode,$fixtures[$mode],$signer.Thumbprint
                    if ($receipt -cne "$mode-InstalledRemoved") { throw 'Installer receipt missing' }
                    $evidence.Installers += [string]$receipt
                    Write-Host "Verified $mode installation and removal"
                }
            }
            if ($TweaksOnly) {
                Invoke-TweakStage $session 'TweakApply'
                Invoke-TweakStage $session 'AdminApply'
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakCheck'
                Invoke-TweakStage $session 'AdminCheck'
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakDone'
                Invoke-TweakStage $session 'AdminDone'
                Invoke-TweakStage $session 'AdminFeatures'
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'AdminCheck'
                # Windows refuses its component cleanup until the features that were just turned back are finished.
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakOnce'
                Invoke-TweakStage $session 'AdminOnce'
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakFinal'
                Invoke-TweakStage $session 'AdminFinal'
            }
            if ($BulkOnly) {
                Invoke-TweakStage $session 'TweakBulk'
                Invoke-TweakStage $session 'AdminBulk'
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakFinal'
                Invoke-TweakStage $session 'AdminFinal'
            }
            if ($SetupOnly) { $session = Invoke-SetupRun $session $setup }
            if ($CutsOnly) { $session = Invoke-RepeatedCuts $session }
            if ($LevelsOnly) {
                # Every sample follows a restart and a fresh sign-in, so the states compare fairly.
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakIdle'
                foreach ($round in 1..4) {
                    Invoke-TweakStage $session 'TweakLevel'
                    Invoke-TweakStage $session 'AdminLevel'
                    $session = Restart-LabGuest $session
                    Invoke-TweakStage $session 'TweakIdle'
                }
            }
            if ($ChaosOnly) {
                Enable-LabBootLog $session
                $first = if ($ChaosAllOnly) { 'Wide' } else { '' }
                Invoke-TweakStage $session "TweakChaos$first"; Invoke-TweakStage $session "AdminChaos$first"
                foreach ($round in 2..4) { Invoke-TweakStage $session 'TweakChaos'; Invoke-TweakStage $session 'AdminChaos' }
                $session = Restart-LabGuest $session
                foreach ($round in 1..2) { Invoke-TweakStage $session 'TweakChaos'; Invoke-TweakStage $session 'AdminChaos' }
                foreach ($loop in 'TweakLoop','AdminLoop') {
                    $session = Stop-LabPower $session $loop
                    $evidence.PowerCuts++
                    Invoke-TweakStage $session 'TweakChaos'
                    Invoke-TweakStage $session 'AdminChaos'
                }
                foreach ($stage in 'TweakChaosEnd','AdminChaosEnd') { Invoke-TweakStage $session $stage }
                foreach ($stage in 'TweakHarm','AdminHarm') { Invoke-TweakStage $session $stage }
                # The deleted service and task stay deleted. Windows has to start without them.
                $session = Restart-LabGuest $session
                Invoke-TweakStage $session 'TweakChaosDone'
            }
            if ($fourOnly) {
                Enable-LabBootLog $session
                foreach ($step in Get-LabRound $evidence.Scope) { $session = Invoke-LabStep $session $step | Select-Object -Last 1 }
            }
            if ($HardOnly) {
                Enable-LabBootLog $session
                foreach ($round in 1..3) {
                    Invoke-TweakStage $session 'TweakHold'
                    Invoke-TweakStage $session 'AdminHold'
                    $session = Restart-LabGuest $session
                    Invoke-TweakStage $session 'TweakKeep'
                    Invoke-TweakStage $session 'AdminKeep'
                }
                Invoke-TweakStage $session 'TweakHard'
                Invoke-TweakStage $session 'AdminHard'
                foreach ($loop in 'TweakLoop','AdminLoop') {
                    $session = Stop-LabPower $session $loop
                    Invoke-TweakStage $session 'TweakRecover'
                    Invoke-TweakStage $session 'AdminRecover'
                    $evidence.PowerCuts++
                }
            }
            if ($BatchOnly) { Invoke-BatchCheck $VMId $session $tag $signer.Thumbprint $evidence }
            if ($OnlineDrivers) { Invoke-DriverCheck $VMId $session $tag $signer.Thumbprint $evidence }
            if ($OnlineCatalog) {
                if ($OnlineDrivers -and (!$evidence.Disconnected -or $evidence.Drivers34 -ne 8034)) {throw 'Driver stage incomplete'}
                $evidence.Disconnected=$false
                try { Invoke-CatalogCheck $VMId $session $tag $signer.Thumbprint $evidence }
                finally {
                    $evidence.Disconnected = !(Get-VMNetworkAdapter -VM (Get-VM -Id $VMId))
                    if($Verify030){ $evidence.Activity30=@(Invoke-Command -Session $session -ScriptBlock $metrics30 -ArgumentList $tag) }
                }
            }
        } catch {
            # Keep the reason even if the window closes before the report is written.
            Write-LabStage "Stopped · $($_.Exception.Message)"
            throw
        } finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    } {
        param($checkpointId)
        $target = Get-VMSnapshot -VM (Get-VM -Id $VMId) | Where-Object Id -eq $checkpointId
        $expectedName=if($Reuse030){($existing | Where-Object Id -eq $ParentCheckpoint[0]).Name}else{"DaDebloater11-$tag"}
        if (!$target -or $target.VMId -ne $VMId -or $target.Name -cne $expectedName) { throw 'Lost checkpoint identity' }
        Write-LabStage 'Restoring the verified production checkpoint'
        # A guest that is just restarting refuses this for a moment.
        for ($try = 1; ; $try++) {
            try { Restore-VMSnapshot -VMSnapshot $target -Confirm:$false -ErrorAction Stop; break } catch { if ($try -ge 6) { throw }; Start-Sleep -Seconds 10 }
        }
        $current = Get-VM -Id $VMId
        Remove-LabSteps $current
        if ($MemoryGB) {
            if ($current.State -ne 'Off') { Stop-VM -VM $current -TurnOff -Force -Confirm:$false }
            Set-VMMemory -VM $current -DynamicMemoryEnabled $false -StartupBytes ($MemoryGB*1GB)
            $current = Get-VM -Id $VMId
        }
        if ($current.State -eq 'Off') { Start-LabPower }
        $session = Open-GuestSession -AfterRestore
        try { Test-GuestBaseline }
        finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    }
} finally {
    $evidence | ConvertTo-Json -Depth 4 | Out-File -LiteralPath $report -NoClobber -Encoding utf8
    Write-Output "Guest evidence saved to $report"
}
