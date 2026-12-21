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
    [switch]$VerifyInstallers,
    [switch]$OnlineCatalog,
    [switch]$OnlineBatch,
    [guid[]]$ParentCheckpoint = @()
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/../Release/Tools.ps1"
. "$PSScriptRoot/Checks.ps1"
. "$PSScriptRoot/Software.ps1"
if ($VerifyGaming -and (!$VerifyPreferences -or $VerifyInstallers -or $OnlineCatalog -or $OnlineBatch)) { throw 'Gaming requires offline preference cycle' }
if ($OnlineBatch -and (!$OnlineCatalog -or !$VerifyPreferences -or $VerifyInstallers)) {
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
Confirm-LabMachine $vm $VMId $adapters $disks -ChildDisk:$child
$existing = @(Get-VMSnapshot -VM $vm)
if ($existing.Count -gt 8 -and (!$child -or $vm.ParentSnapshotId -ne $ParentCheckpoint[0] -or
    !(($existing.Count -eq 9 -and $VerifyInstallers) -or ($existing.Count -eq 10 -and $OnlineBatch) -or
      ($existing.Count -eq 11 -and $VerifyGaming)))) {
    throw 'Only the approved software or gaming cycles may extend this chain'
}
if ($child) {
    if ($existing.Count -ne $ParentCheckpoint.Count -or $existing.Count -gt 11 -or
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
    Version=$signer.Version; GuestBuild=$null; Checkpoint=$null; Lifecycle='Pending'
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
        if ($VerifyGaming) { $evidence.Gaming='Pending' }
        if ($VerifyPreferences) { $evidence.Preferences='Pending' }
        if ($VerifyInstallers) { $evidence.Installers=@() }
        if ($OnlineCatalog) { $evidence.Catalog=@(); $evidence.Disconnected=$false }
        if ($OnlineBatch) { $evidence.Batch='Pending' }
    }
}
function Open-GuestSession([switch]$AfterRestore) {
    $deadline = [datetime]::UtcNow.AddMinutes(3)
    do {
        try { return New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop }
        catch { if (!$AfterRestore -or [datetime]::UtcNow -ge $deadline) { throw }; Start-Sleep -Seconds 5 }
    } while ($true)
}
function Test-GuestBaseline {
    if (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId)) { throw 'Guest not isolated' }
    if ($OnlineBatch) {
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
$steps = if ($interactive) { 'interactive launch, upgrade, removal and recovery' } else { 'removal and reinstall' }
if ($automated) { $steps += ' using temporary limited interactive guest tasks' }
if ($VerifyExport) { $steps += ' with one 10-second guest sample and local JSON export' }
if ($VerifyGaming) { $steps += ' with two gaming profiles, Undo and two 10-second guest samples' }
if ($VerifyPreferences) { $steps += ' with ten taskbar and visual preference toggles and Undo plus canceled WinGet preview' }
if ($VerifyInstallers) { $steps += ', offline VS Code and Telegram installation and removal' }
if ($OnlineCatalog) { $steps += ', temporary Default Switch for Microsoft WinGet catalog lookups and Windows background traffic, then disconnect' }
if ($OnlineBatch) { $steps += ' after a live VS Code and Telegram WinGet batch and user-scope removal' }
if (!$PSCmdlet.ShouldProcess("DaDebloater11-Disposable ($VMId)",
    "Checkpoint, install lab signer and desktop inside the guest, exercise $steps, then revert ALL guest changes since checkpoint")) { return }
$reports = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../artifacts/lab')).FullName
$report = Join-Path $reports "$tag.json"
function Write-LabStage([string]$stage) {
    Write-Host $stage
    Add-Content -LiteralPath "$report.progress" -Value "$([datetime]::UtcNow.ToString('o')) $stage"
}
try {
    Invoke-LabCycle $evidence {
        $session = Open-GuestSession
        try {
            if ($interactive) {
                Invoke-Command -Session $session -ScriptBlock {
                    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
                    $shell = @(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object {
                        $_.SessionId -gt 0 -and (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid
                    })
                    if (!$shell.Count) { throw 'Sign in to the guest desktop with the local lab administrator first' }
                }
            }
            Test-GuestBaseline
        }
        finally { Remove-PSSession -Session $session }
    } {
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
            Invoke-Command -Session $session -ScriptBlock $guestExercise -ArgumentList $signer.Thumbprint,$tag,$Sha256,$signer.Version,$UpgradeSha256,$ProbeSha256,([bool]$VerifyExport),([bool]$VerifyPreferences),([bool]$VerifyGaming) |
                ForEach-Object {
                    if ($automated -and $_ -cin 'Initial','Upgrade','Recovery') {
                        $evidence.VerifiedLaunches += [string]$_
                        Write-LabStage "Verified guest UI and clean exit for $_"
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
            if ($OnlineCatalog) {
                try { Invoke-CatalogCheck $VMId $session $tag $signer.Thumbprint $evidence }
                finally { $evidence.Disconnected = !(Get-VMNetworkAdapter -VM (Get-VM -Id $VMId)) }
            }
        } finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    } {
        param($checkpointId)
        $target = Get-VMSnapshot -VM (Get-VM -Id $VMId) | Where-Object Id -eq $checkpointId
        if (!$target -or $target.VMId -ne $VMId -or $target.Name -cne "DaDebloater11-$tag") { throw 'Lost checkpoint identity' }
        Restore-VMSnapshot -VMSnapshot $target -Confirm:$false
        $current = Get-VM -Id $VMId
        if ($current.State -eq 'Off') { Start-VM -VM $current -Confirm:$false }
        $session = Open-GuestSession -AfterRestore
        try { Test-GuestBaseline }
        finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    }
} finally {
    $evidence | ConvertTo-Json -Depth 4 | Out-File -LiteralPath $report -NoClobber -Encoding utf8
    Write-Output "Guest evidence saved to $report"
}
