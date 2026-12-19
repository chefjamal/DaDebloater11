#requires -Version 7.2
[CmdletBinding(SupportsShouldProcess,ConfirmImpact='High')]
param(
    [Parameter(Mandatory)][guid]$VMId,
    [Parameter(Mandatory)][pscredential]$GuestCredential,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Sha256
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/../Release/Tools.ps1"
. "$PSScriptRoot/Checks.ps1"
$signer = Confirm-LabPackage $Package $Sha256
Import-Module Hyper-V -ErrorAction Stop
$vm = Get-VM -Id $VMId
$disks = @(Get-VMHardDiskDrive -VM $vm)
$adapters = @(Get-VMNetworkAdapter -VM $vm)
Confirm-LabMachine $vm $VMId $adapters $disks
Confirm-LabBootSecurity (Get-VMFirmware -VM $vm) (Get-VMSecurity -VM $vm)
if ((Get-VMSnapshot -VM $vm) -or (Get-VMDvdDrive -VM $vm | Where-Object Path) -or
    (Get-VMAssignableDevice -VMName $vm.Name) -or (Get-VMFibreChannelHba -VM $vm)) {
    throw 'Existing checkpoints, attached media and pass-through devices are not allowed'
}
$tag = [guid]::NewGuid().ToString('N')

. "$PSScriptRoot/Cycle.ps1"
$evidence = [ordered]@{
    Run=$tag; Started=[datetime]::UtcNow.ToString('o'); PackageSHA256=$Sha256; Signer=$signer.Thumbprint
    Version=$signer.Version; GuestBuild=$null; Checkpoint=$null; Lifecycle='Pending'
    PrivilegedMarker='Pending'; Rollback='Pending'; Broker='NotRun'; Outcome='Incomplete'
}
function Open-GuestSession {
    $deadline = [datetime]::UtcNow.AddMinutes(3)
    do {
        try { return New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop }
        catch { if ([datetime]::UtcNow -ge $deadline) { throw }; Start-Sleep -Seconds 5 }
    } while ($true)
}
function Test-GuestBaseline {
    Invoke-Command -Session $session -ScriptBlock $guestCheck -ArgumentList $signer.Thumbprint,$tag
}
if (!$PSCmdlet.ShouldProcess("DaDebloater11-Disposable ($VMId)",
    'Checkpoint, install lab signer and desktop inside the guest, exercise removal and reinstall, then revert ALL guest changes since checkpoint')) { return }
$reports = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../artifacts/lab')).FullName
$report = Join-Path $reports "$tag.json"
try {
    Invoke-LabCycle $evidence {
        $session = Open-GuestSession
        try { Test-GuestBaseline }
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
            Invoke-Command -Session $session -ScriptBlock $guestExercise -ArgumentList $signer.Thumbprint,$tag,$Sha256,$signer.Version
        } finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    } {
        param($checkpointId)
        $target = Get-VMSnapshot -VM (Get-VM -Id $VMId) | Where-Object Id -eq $checkpointId
        if (!$target -or $target.VMId -ne $VMId -or $target.Name -cne "DaDebloater11-$tag") { throw 'Lost checkpoint identity' }
        Restore-VMSnapshot -VMSnapshot $target -Confirm:$false
        $current = Get-VM -Id $VMId
        if ($current.State -eq 'Off') { Start-VM -VM $current -Confirm:$false }
        $session = Open-GuestSession
        try { Test-GuestBaseline }
        finally { Remove-PSSession -Session $session -ErrorAction SilentlyContinue }
    }
} finally {
    $evidence | ConvertTo-Json | Out-File -LiteralPath $report -NoClobber -Encoding utf8
    Write-Output "Guest evidence saved to $report"
}
