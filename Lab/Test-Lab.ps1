#requires -Version 7.2
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/Checks.ps1"
. "$PSScriptRoot/Cycle.ps1"
$errors=$null
$null=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Invoke-DisposableVM.ps1",[ref]$null,[ref]$errors)
if ($errors.Count) { throw $errors[0] }
$id = [guid]::NewGuid()
$vm = @{Id=$id;Name='DaDebloater11-Disposable';Generation=2;State='Running';CheckpointType='ProductionOnly';AutomaticCheckpointsEnabled=$false}
$disk = @{Path='D:\Labs\Isolated.vhdx';SupportPersistentReservations=$false}
Confirm-LabMachine $vm $id @() @($disk)
function Assert-LabBlock($machine,$nics,$drives) {
    try { Confirm-LabMachine $machine $id $nics $drives } catch {
        if ($_.Exception.Message -match '^Expected a running|^Guest must have') { return }
        throw
    }
    throw 'Unsafe VM accepted'
}
foreach ($key in $vm.Keys) {
    $changed=$vm.Clone()
    $changed[$key]=switch ($key) {
        'Generation' { 1 }
        'Id' { [guid]::NewGuid() }
        'AutomaticCheckpointsEnabled' { $true }
        default { 'Unknown' }
    }
    Assert-LabBlock $changed @() @($disk)
}
Assert-LabBlock $vm @('Default Switch') @($disk)
Assert-LabBlock $vm @() @()
Assert-LabBlock $vm @() @($disk,$disk)
Assert-LabBlock $vm @() @(@{Path='\\host\shared\VM.vhdx';SupportPersistentReservations=$false})
Assert-LabBlock $vm @() @(@{Path=$disk.Path;SupportPersistentReservations=$true})
Write-Output 'PASS isolated VM policy and 11 unsafe configurations'
foreach ($fault in 'None','Baseline','Checkpoint','Transfer','MissingResult','Restore','Drift') {
    $trace=[Collections.Generic.List[string]]::new()
    $evidence=@{Outcome='Incomplete';Rollback='Pending';Broker='NotRun'}
    $failed=$false
    try {
        Invoke-LabCycle $evidence {
            $trace.Add('B')
            if ($fault -eq 'Baseline') { return '10.0.20348' }
            '10.0.26300'
        } {
            $trace.Add('C')
            if ($fault -eq 'Checkpoint') { return [guid]::Empty }
            $id
        } {
            $trace.Add('E')
            if ($fault -eq 'Transfer') { throw 'Copy failed' }
            if ($fault -ne 'MissingResult') { 'RegisteredRemovedRegistered' }
        } {
            param($selected)
            $trace.Add('R')
            if ($selected -ne $id -or $fault -eq 'Restore') { throw 'Restore failed' }
            if ($fault -eq 'Drift') { return '10.0.26200' }
            '10.0.26300'
        }
    } catch { $failed=$true }
    $expected=switch ($fault) { 'Baseline' {'B'} 'Checkpoint' {'BC'} default {'BCER'} }
    $rollback=switch ($fault) {
        {$_ -in 'Baseline','Checkpoint'} { 'Pending' }
        {$_ -in 'Restore','Drift'} { 'Unverified' }
        default { 'BaselineVerified' }
    }
    if (($trace -join '') -ne $expected -or $failed -ne ($fault -ne 'None') -or $evidence.Rollback -ne $rollback -or
        ($evidence.Outcome -eq 'DesktopCycleVerified') -ne ($fault -eq 'None') -or $evidence.Broker -ne 'NotRun') {
        throw "Failed simulated lab cycle $fault $trace $($evidence.Rollback)"
    }
    Write-Output "PASS simulated lab cycle $fault"
}
