#requires -Version 7.2
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/Checks.ps1"
. "$PSScriptRoot/Cycle.ps1"
. "$PSScriptRoot/Software.ps1"
. "$PSScriptRoot/Provisioning.ps1"
. "$PSScriptRoot/BootEvidence.ps1"
. "$PSScriptRoot/Installer.ps1"
$errors=$null
foreach ($script in 'Activity.ps1','New-DisposableVM.ps1','Invoke-DisposableVM.ps1') {
    $null=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$script",[ref]$null,[ref]$errors)
    if ($errors.Count) { throw $errors[0] }
}
function Assert-ProvisioningBlock([scriptblock]$action,[string]$reason) {
    try { & $action } catch {
        if ($_.Exception.Message.StartsWith($reason)) { return }
        throw
    }
    throw "Expected refusal for $reason"
}
$storage=@{FullName='C:\Lab';Attributes=0;Parent=$null}
$drive=@{DriveType='Fixed';DriveFormat='NTFS';AvailableFreeSpace=128GB}
$labName='DaDebloater11-Disposable'
Confirm-ProvisioningTarget $storage $drive @() 'DaDebloater11-Home' $false
Confirm-ProvisioningTarget $storage $drive @() $labName $false
Assert-ProvisioningBlock { Confirm-ProvisioningTarget $storage $drive @() $labName $true } 'Existing VM'
Assert-ProvisioningBlock { Confirm-ProvisioningTarget $storage $drive @(@{Name=$labName}) $labName $false } 'Existing VM'
Assert-ProvisioningBlock { Confirm-ProvisioningTarget $storage $drive @() 'Other' $false } 'Existing VM'
foreach ($change in @(@{DriveType='Network'},@{DriveFormat='FAT32'},@{AvailableFreeSpace=127GB})) {
    $bad=$drive.Clone()
    foreach ($key in $change.Keys) { $bad[$key]=$change[$key] }
    Assert-ProvisioningBlock { Confirm-ProvisioningTarget $storage $bad @() $labName $false } 'The default Hyper-V'
}
$storage.Parent=@{Attributes=[IO.FileAttributes]::ReparsePoint;Parent=$null}
Assert-ProvisioningBlock { Confirm-ProvisioningTarget $storage $drive @() $labName $false } 'Redirected VM'
$folder=[IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../artifacts/lab-fixtures')).FullName
$fixture=Join-Path $folder ("test-"+[guid]::NewGuid()+'.iso')
[IO.File]::WriteAllText($fixture,'digest test only')
$digest=(Get-FileHash $fixture).Hash
if ((Get-VerifiedLabMedia $fixture $digest) -cne $fixture) { throw 'Incorrect media path' }
Assert-ProvisioningBlock { Get-VerifiedLabMedia $fixture ('0'*64) } 'Unexpected ISO digest'
foreach ($unsafe in 'relative.iso','C:\image.exe','\\server\media\Windows.iso','C:\media\..\Windows.iso','C:\image.iso:extra.iso') {
    Assert-ProvisioningBlock { Get-VerifiedLabMedia $unsafe $digest } 'Use an absolute local ISO'
}
Write-Output 'PASS provisioning checks and 13 unsafe storage and media cases'
Confirm-LabBootSecurity @{SecureBoot='On'} @{TpmEnabled=$true}
Assert-ProvisioningBlock { Confirm-LabBootSecurity @{SecureBoot='Off'} @{TpmEnabled=$true} } 'Secure Boot'
Assert-ProvisioningBlock { Confirm-LabBootSecurity @{SecureBoot='On'} @{TpmEnabled=$false} } 'Secure Boot'
Write-Output 'PASS firmware and virtual TPM requirements'
$id = [guid]::NewGuid()
$vm = @{Id=$id;Name='DaDebloater11-Disposable';Generation=2;State='Running';CheckpointType='ProductionOnly';AutomaticCheckpointsEnabled=$false}
$disk = @{Path='D:\Labs\Isolated.vhdx';SupportPersistentReservations=$false}
Confirm-LabMachine $vm $id @() @($disk)
$homeVm=$vm.Clone(); $homeVm.Name='DaDebloater11-Home'
Confirm-LabMachine $homeVm $id @() @($disk) -Name 'DaDebloater11-Home'
Assert-ProvisioningBlock { Confirm-LabMachine $homeVm $id @() @($disk) } 'Expected a running'
Assert-ProvisioningBlock { Confirm-LabMachine $vm $id @() @($disk) -Name 'DaDebloater11-Home' } 'Expected a running'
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
$base=@{Version='0.7.0.0';Thumbprint=('A'*40)}
$next=@{Version='0.7.0.1';Thumbprint=$base.Thumbprint}
Confirm-LabPair $base $next
foreach ($invalid in @($base,@{Version='0.7.0.2';Thumbprint=$base.Thumbprint},@{Version=$next.Version;Thumbprint=('B'*40)})) {
    Assert-ProvisioningBlock { Confirm-LabPair $base $invalid } 'Upgrade identity mismatch'
}
Assert-ProvisioningBlock { Get-LabRevision '0.7.0.1' } 'Expected base revision zero'
Write-Output 'PASS upgrade revision and publisher gates'
$parent=[guid]::NewGuid()
$child=$vm.Clone()
$child.ParentSnapshotId=$parent
$delta=@{Path='D:\Labs\Delta.avhdx';SupportPersistentReservations=$false;ParentPath=$disk.Path;VhdType='Differencing'}
$report=@{Run=('a'*32);Checkpoint=$parent.ToString();Rollback='BaselineVerified';Outcome='DesktopCycleVerified'}
$snap=@{Id=$parent;VMId=$id;Name="DaDebloater11-$($report.Run)"}
Confirm-LabMachine $child $id @() @($delta) -ChildDisk
Assert-LabBlock $vm @() @($delta)
Confirm-LabParent $child @($snap) $parent $report $delta $disk.Path
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap,$snap) $parent $report $delta $disk.Path } 'Unverified checkpoint'
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap) $parent $report $delta 'D:\Other.vhdx' } 'Unverified checkpoint'
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap) $id $report $delta $disk.Path } 'Unverified checkpoint'
$report.Outcome='Incomplete'
$intermediate=$delta.Clone()
$intermediate.ParentPath=$delta.Path
Confirm-LabParent $child @($snap) $parent $report $intermediate $delta.Path -Intermediate
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap) $parent $report $intermediate $delta.Path } 'Unverified checkpoint'
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap) $parent $report $delta $disk.Path -Intermediate } 'Unverified checkpoint'
$report.Rollback='Unverified'
Assert-ProvisioningBlock { Confirm-LabParent $child @($snap) $parent $report $delta $disk.Path } 'Unverified checkpoint'
Write-Output 'PASS previous checkpoint identity, inventory, rollback and disk gates'
foreach ($outcome in 'RegisteredRemovedRegistered','RegisteredUpgradedRemovedRecovered') {
    $record=[ordered]@{UpgradeSHA256=('A'*64);Outcome='Incomplete';Broker='NotRun'}
    $failed=$false
    try { Invoke-LabCycle $record {'10.0.26300'} {$id} {$outcome} {'10.0.26300'} }
    catch { if ($_.Exception.Message -ne 'Guest verification did not complete') { throw }; $failed=$true }
    if ($record.Rollback -ne 'BaselineVerified' -or $failed -ne ($outcome -eq 'RegisteredRemovedRegistered') -or
        $record.Contains('AppRecovery') -eq $failed -or $record.Broker -ne 'NotRun') { throw 'Incorrect interactive evidence' }
}
Write-Output 'PASS separate interactive evidence and incomplete cycle rejection'
foreach ($order in 'Initial,Upgrade,Recovery','Initial','Initial,Recovery,Upgrade','Initial,Upgrade,Upgrade','') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@($order -split ',')
        Outcome='Incomplete'; Broker='NotRun'
    }
    $cycle = { Invoke-LabCycle $record {'10.0.26300'} {$id} {'RegisteredUpgradedRemovedRecovered'} {'10.0.26300'} }
    if ($order -eq 'Initial,Upgrade,Recovery') {
        & $cycle
        if ($record.Interactive -ne 'PackageActivationNavigationExitVerifiedThreeTimes' -or
            $record.Outcome -ne 'DesktopCycleVerified') { throw 'Automated evidence missing' }
    } else {
        Assert-ProvisioningBlock $cycle 'Incomplete automated launch evidence'
        if ($record.Outcome -ne 'Incomplete' -or $record.Contains('AppRecovery')) { throw 'False recovery evidence' }
    }
    if ($record.Rollback -ne 'BaselineVerified' -or $record.Broker -ne 'NotRun') { throw 'Unexpected probe rollback' }
}
Write-Output 'PASS ordered automatic launch evidence and rollback on partial results'
foreach ($receipt in 'TenRestoredAndInstallCanceled','AppliedOnly','Pending','') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@('Initial','Upgrade','Recovery')
        Preferences=$receipt; Outcome='Incomplete'; Broker='NotRun'
    }
    if ($receipt -ceq 'TenRestoredAndInstallCanceled') {
        & $cycle
        if ($record.Outcome -ne 'DesktopCycleVerified') { throw 'Preference receipt rejected' }
    } else {
        Assert-ProvisioningBlock $cycle 'Missing preference recovery evidence'
        if ($record.Outcome -ne 'Incomplete' -or $record.Contains('AppRecovery')) { throw 'False preference success' }
    }
    if ($record.Rollback -ne 'BaselineVerified') { throw 'Missing rollback after preference test' }
}
Write-Output 'PASS simulated preference verification and rejection of partial evidence'
foreach ($receipt in 'Pending','ProfilesRestoredAndSamplesVerified') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@('Initial','Upgrade','Recovery')
        Preferences='TenRestoredAndInstallCanceled'; Gaming=$receipt; Outcome='Incomplete'; Broker='NotRun'
    }
    if ($receipt -eq 'Pending') { Assert-ProvisioningBlock $cycle 'Missing gaming verification' }
    else { & $cycle }
    if ($record.Rollback -ne 'BaselineVerified') { throw 'Missing rollback after gaming test' }
}
foreach ($fault in 'None','DriverOk','HistoryMissing','HistoryNotCleared','Partial','Duplicate','WrongId','Failed','Connected','Short','Batch','MissingCatalog','Restart','Network','NoEffect','AppUndo','Persistence','Drift','StartupRan','NoControl','AppReturned','PowerLost','LayoutLost','NoSignOut','Final','NoCut','CutDirty','KillMissed','CutMissed','Crash','DriverError','DriverConnected','DriverPartial','NoStartCleanup') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@('Initial','Upgrade','Recovery')
        Preferences='TenRestoredAndInstallCanceled'; Outcome='Incomplete'; Broker='NotRun'
        Installers=@('Code-InstalledRemoved','Telegram-InstalledRemoved')
        Catalog=@(Get-ExpectedCatalog | ForEach-Object { [pscustomobject]@{Id=$_;ExitCode=0} })
        Disconnected=$true; Batch='BothInstalledAndRemoved'
        Version='0.39.0.0'; Rebooted=$true; SignedOut=$true; Before30=8030; After30=8030; Final30=8030; Crash30=8030; Recover30=8030; PowerCuts=2; Network30=8030
        Activity30=@('HistoryPersisted=1','HistoryCleared=1','Applied=1','Removed=1','AppRestored=1','Drift=0','Persistence=1','SettingsRestored=1','Cleared=1',
            'StayedRemoved=1','StartupRoundTrip=1','StartupDisabled=1','StartupControlRan=1','StartupBlocked=1','StartupRestored=1',
            'PowerRoundTrip=1','PowerSwitched=1','PowerPersisted=1','PowerRestored=1','SettingsMatched=1','RulesPersisted=1',
            'RulesSignOut=1','RulesRestored=1','SignOutClean=1',
            'KillRounds=20','KillPending=19','KillPartial=9','KillsClean=1','CutCount=2','CutPending=2','CutPartial=1','CutsClean=1')
    }
    if($fault -in 'DriverOk','DriverError','DriverConnected','DriverPartial','NoStartCleanup'){
        $record.Remove('Catalog')
        $record.Remove('Batch')
        $record.Drivers34=8034
        $record.Activity30+=@('DriverOffers=0','DeviceCount=3')
        if ($fault -ne 'NoStartCleanup') { $record.Activity30+='StartCleanup=1' }
        if ($fault -ne 'DriverPartial') { $record.Activity30+='SearchComplete=1' }
        if ($fault -eq 'DriverError') { $record.Drivers34=815 }
        if ($fault -eq 'DriverConnected') { $record.Disconnected=$false }
        if ($fault -eq 'DriverOk') { $fault='None' }
    }
    switch ($fault) {
        'HistoryMissing' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'HistoryPersisted=1' }) }
        'HistoryNotCleared' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'HistoryCleared=1' }) }
        'Restart' { $record.Rebooted=$false }
        'Network' { $record.Network30=815 }
        'NoEffect' { $record.Activity30+='NoEffect31=1' }
        'AppUndo' { $record.Activity30[2]='RestoreUnavailable=1' }
        'Drift' { $record.Activity30[3]='Drift=1' }
        'Persistence' { $record.Activity30[4]='Persistence=0' }
        'StartupRan' { $record.Activity30[11]='StartupBlocked=0' }
        'NoControl' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'StartupControlRan=1' }) }
        'AppReturned' { $record.Activity30[7]='StayedRemoved=0' }
        'PowerLost' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'PowerPersisted=1' }) }
        'LayoutLost' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'RulesSignOut=1' }) }
        'NoSignOut' { $record.SignedOut=$false }
        'Final' { $record.Final30=852 }
        'Crash' { $record.Crash30=862 }
        'NoCut' { $record.PowerCuts=1 }
        'CutDirty' { $record.Activity30=@($record.Activity30 | Where-Object { $_ -cne 'CutsClean=1' }) }
        'KillMissed' { $record.Activity30=@($record.Activity30 -replace '^KillPartial=9$','KillPartial=0') }
        'CutMissed' { $record.Activity30=@($record.Activity30 -replace '^CutPending=2$','CutPending=0') }
        'Partial' { $record.Installers=@('Code-InstalledRemoved') }
        'Batch' { $record.Batch='Pending' }
        'MissingCatalog' { $record.Remove('Catalog') }
        'Duplicate' { $record.Catalog[1].Id=$record.Catalog[0].Id }
        'WrongId' { $record.Catalog[1].Id='Unknown.Package' }
        'Failed' { $record.Catalog[0].ExitCode=1 }
        'Connected' { $record.Disconnected=$false }
        'Short' { $record.Catalog=$record.Catalog[0..20] }
    }
    if ($fault -eq 'None') { & $cycle }
    elseif ($fault -eq 'Partial') { Assert-ProvisioningBlock $cycle 'Missing software recovery evidence' }
    elseif ($fault -in 'HistoryMissing','HistoryNotCleared','Restart','Network','NoEffect','AppUndo','Persistence','Drift','StartupRan','NoControl','AppReturned','PowerLost','LayoutLost','NoSignOut','Final','NoCut','CutDirty','KillMissed','CutMissed','Crash','DriverError','DriverConnected','DriverPartial','NoStartCleanup') { Assert-ProvisioningBlock $cycle 'Incomplete restart test' }
    elseif ($fault -in 'Batch','MissingCatalog') { Assert-ProvisioningBlock $cycle 'Missing batch recovery evidence' }
    else { Assert-ProvisioningBlock $cycle 'Incomplete WinGet catalog verification' }
    if ($record.Rollback -ne 'BaselineVerified' -or ($record.Outcome -eq 'DesktopCycleVerified') -ne ($fault -eq 'None')) {
        throw 'Incorrect software rollback evidence'
    }
}
foreach ($case in 'Good','Pending','Connected','NoReceipt') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@('Initial','Upgrade','Recovery')
        Outcome='Incomplete'; Broker='NotRun'; Scope='BatchOnly'; Batch='BothInstalledAndRemoved'; Disconnected=$true
    }
    switch ($case) { 'Pending' { $record.Batch='Pending' } 'Connected' { $record.Disconnected=$false } 'NoReceipt' { $record.Remove('Batch') } }
    if ($case -eq 'Good') { & $cycle } else { Assert-ProvisioningBlock $cycle 'Missing batch recovery evidence' }
    if ($record.Rollback -ne 'BaselineVerified' -or ($record.Outcome -eq 'DesktopCycleVerified') -ne ($case -eq 'Good')) { throw 'Incorrect short batch evidence' }
}
Write-Output 'PASS short install and uninstall run rejects missing receipts and a connected guest'
Assert-ProvisioningBlock { Confirm-InstallerFixture "$PSScriptRoot/Cycle.ps1" ('A'*64) } 'Fixture mismatch'
Write-Output 'PASS synthetic catalog, installer receipt, fixture pin and adapter cleanup checks'
foreach ($order in 'Exported,AfterUpgrade,AfterRemoval,AfterRecovery','Exported,AfterUpgrade,AfterRecovery','Exported','') {
    $record = [ordered]@{
        UpgradeSHA256=('A'*64); ProbeSHA256=('B'*64); VerifiedLaunches=@('Initial','Upgrade','Recovery')
        ReportChecks=@($order -split ','); Outcome='Incomplete'; Broker='NotRun'
    }
    if ($order -eq 'Exported,AfterUpgrade,AfterRemoval,AfterRecovery') {
        & $cycle
        if ($record.BinaryRecovery -ne 'RevisionChangedAndOriginalHashesRestored') { throw 'Missing revision evidence' }
    } else {
        Assert-ProvisioningBlock $cycle 'Incomplete guest export evidence'
        if ($record.Outcome -ne 'Incomplete' -or $record.Contains('BinaryRecovery')) { throw 'Unexpected report success' }
    }
    if ($record.Rollback -ne 'BaselineVerified') { throw 'Missing rollback after export test' }
}
Write-Output 'PASS opt-in report preservation stages and partial export refusal'
# A power cut can undo the task removal from the previous recovery check. Every guest cmdlet is a local stand-in here.
& {
    $run = 'a' * 32
    $tasks = @{ "DaDebloater11Lab-$run-Recover30" = 'stale' }
    function Get-CimInstance { [pscustomobject]@{Model='Virtual Machine';Manufacturer='Microsoft Corporation';PartOfDomain=$false} }
    function Test-Path { $true }
    function Get-AuthenticodeSignature { param($LiteralPath) [pscustomobject]@{Status='Valid';SignerCertificate=[pscustomobject]@{Thumbprint='LAB'}} }
    function New-ScheduledTaskAction { 'action' }
    function New-ScheduledTaskPrincipal { 'principal' }
    function New-ScheduledTaskSettingsSet { 'settings' }
    function Start-Sleep { }
    function Start-ScheduledTask { param($TaskName) if ($tasks[$TaskName] -ne 'new') { throw 'Started a stale task' } }
    function Get-ScheduledTaskInfo { [pscustomobject]@{LastRunTime=[datetime]::Now;LastTaskResult=8030} }
    function Get-ScheduledTask { [CmdletBinding()]param($TaskName) if ($tasks.ContainsKey($TaskName)) { [pscustomobject]@{TaskName=$TaskName;State='Ready'} } }
    function Register-ScheduledTask { param($TaskName,$Principal,$Action,$Settings)
        if ($tasks.ContainsKey($TaskName)) { throw 'Task already exists' }
        $tasks[$TaskName] = 'new' }
    function Unregister-ScheduledTask { [CmdletBinding()]param([Parameter(ValueFromPipelineByPropertyName)]$TaskName,[switch]$Confirm) process { $tasks.Remove($TaskName) } }
    if ((& $guestSoftware $run 'Recover30' '' 'LAB') -ne 8030 -or $tasks.Count) { throw 'Stale recovery task was not replaced' }
    $tasks["DaDebloater11Lab-$run-Before30"] = 'stale'
    $blocked = $false
    try { $null = & $guestSoftware $run 'Before30' '' 'LAB' } catch { $blocked = $_.Exception.Message -eq 'Task already exists' }
    if (!$blocked) { throw 'Unexpected task was replaced outside power recovery' }
}
Write-Output 'PASS stale recovery task after a simulated power cut'
$fixture = (New-Item -ItemType Directory -Path "$PSScriptRoot/../artifacts/probe-$([guid]::NewGuid().ToString('N'))").FullName
$archive = Join-Path $fixture 'LabProbe.zip'
$zip = [IO.Compression.ZipFile]::Open($archive,'Create')
try {
    foreach ($name in 'LabProbe.exe','LabProbe.dll','LabProbe.deps.json','LabProbe.runtimeconfig.json') {
        $stream = $zip.CreateEntry($name).Open()
        try { $stream.WriteByte(42) } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }
$digest = (Get-FileHash $archive).Hash
Confirm-LabProbe $archive $digest
Assert-ProvisioningBlock { Confirm-LabProbe $archive ('A'*64) } 'Lab probe digest mismatch'
$zip = [IO.Compression.ZipFile]::Open($archive,'Update')
try { $null = $zip.CreateEntry('../Unexpected.dll') } finally { $zip.Dispose() }
Assert-ProvisioningBlock { Confirm-LabProbe $archive (Get-FileHash $archive).Hash } 'Invalid probe contents'
Write-Output 'PASS inert helper archive, digest and unexpected entry checks'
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

$tweakRecord=[ordered]@{ Rollback='Pending'; Outcome='Incomplete'; Broker='NotRun'; Scope='TweaksOnly'; UpgradeSHA256='x'; ProbeSHA256='x'; VerifiedLaunches=@('Initial','Upgrade','Recovery')
    Tweaks=@('TweakApply=8040','AdminApply=8040','TweakCheck=8040','AdminCheck=8040','TweakDone=8040','AdminDone=8040','AdminFeatures=8040','AdminCheck=8040','TweakOnce=8040','AdminOnce=8040','TweakFinal=8040','AdminFinal=8040')
    Activity30=@('UserPage=1','AdminPage=1','UserHealth=1','AdminHealth=1','UserClean=1','AdminClean=1','UserAfterRestart=1','AdminAfterRestart=1','AdminSkipped12=1') }
foreach($case in 'Good','Failed','Drift','Short','NoHealth') {
    $record=[ordered]@{}; foreach($key in $tweakRecord.Keys){ $record[$key]=$tweakRecord[$key] }
    switch($case){ 'Failed' { $record.Activity30+='AdminFail101=5' } 'Drift' { $record.Activity30+='UserDrift3=1' } 'Short' { $record.Tweaks=$record.Tweaks[0..10] } 'NoHealth' { $record.Activity30=$record.Activity30 -cne 'AdminHealth=1' } }
    $cycle={ Invoke-LabCycle $record { '10.0.26200' } { [guid]::NewGuid() } { 'RegisteredUpgradedRemovedRecovered' } { '10.0.26200' } }
    if($case -eq 'Good'){ & $cycle; if($record.Outcome -cne 'DesktopCycleVerified'){ throw 'Tweak cycle not accepted' } }
    else { Assert-ProvisioningBlock $cycle 'Incomplete tweak verification'; if($record.Rollback -cne 'BaselineVerified'){ throw 'Tweak failure skipped rollback' } }
}
Write-Output 'PASS five tweak evidence cases'
$bulkFacts=@('UserAfterRestart=1','AdminAfterRestart=1') + @(foreach($side in 'User','Admin'){ foreach($set in 'Twelve','Light','Medium','Heavy','All'){ foreach($fact in 'Count=12','On=12','Back=12','Health=1','Page=1'){ "${side}Bulk$set$fact" } } })
foreach($case in 'Good','RefusedInAll','RefusedInPreset','NotBack','Unhealthy','LostAlone','Short') {
    $record=[ordered]@{}; foreach($key in $tweakRecord.Keys){ $record[$key]=$tweakRecord[$key] }
    $record.Scope='BulkOnly'; $record.Tweaks=@('TweakBulk=8040','AdminBulk=8040','TweakFinal=8040','AdminFinal=8040'); $record.Activity30=$bulkFacts
    switch($case){ 'RefusedInAll' { $record.Activity30=$bulkFacts -creplace '^AdminBulkAllOn=12$','AdminBulkAllOn=11' } 'RefusedInPreset' { $record.Activity30=$bulkFacts -creplace '^AdminBulkHeavyOn=12$','AdminBulkHeavyOn=11' }
        'NotBack' { $record.Activity30=$bulkFacts -creplace '^UserBulkAllBack=12$','UserBulkAllBack=11' } 'Unhealthy' { $record.Activity30=$bulkFacts -cne 'AdminBulkAllHealth=1' } 'LostAlone' { $record.Activity30=$bulkFacts+'UserAloneCount=2','UserAloneKept=1' } 'Short' { $record.Tweaks=$record.Tweaks[0..2] } }
    $cycle={ Invoke-LabCycle $record { '10.0.26200' } { [guid]::NewGuid() } { 'RegisteredUpgradedRemovedRecovered' } { '10.0.26200' } }
    if($case -in 'Good','RefusedInAll'){ & $cycle; if($record.Outcome -cne 'DesktopCycleVerified'){ throw 'Bulk cycle not accepted' } }
    else { Assert-ProvisioningBlock $cycle 'Incomplete bulk verification'; if($record.Rollback -cne 'BaselineVerified'){ throw 'Bulk failure skipped rollback' } }
}
Write-Output 'PASS seven bulk evidence cases'
$hardFacts=@('UserShellBase=15','UserShellLight=15','UserShellMedium=15','UserShellHeavy=15','UserShellEnd=15','UserCutPending=1','AdminCutPending=1') + @(foreach($side in 'User','Admin'){
    foreach($set in 'Light','Medium','Heavy'){ foreach($fact in 'Count=12','On=12','Kept=12','Back=12','Health=1','Empty=0'){ "${side}Hold$set$fact" } }
    "${side}Kills=8"; "${side}KillPending=7"; "${side}Cuts=2"; "${side}CutHealth=1" })
$hardRound='TweakHold=8040','AdminHold=8040','TweakKeep=8040','AdminKeep=8040'
$hardStages=$hardRound+$hardRound+$hardRound+'TweakHard=8040','AdminHard=8040','TweakRecover=8040','AdminRecover=8040','TweakRecover=8040','AdminRecover=8040'
foreach($case in 'Good','NoStart','StartUntestable','NoExplorer','NotKept','NotBack','OneCut','NoneCutOff','FewKills','Short') {
    $record=[ordered]@{}; foreach($key in $tweakRecord.Keys){ $record[$key]=$tweakRecord[$key] }
    $record.Scope='HardOnly'; $record.PowerCuts=2; $record.Tweaks=$hardStages; $record.Activity30=$hardFacts
    switch($case){
        'NoStart' { $record.Activity30=$hardFacts -creplace '^UserShellMedium=15$','UserShellMedium=11' }
        'StartUntestable' { $record.Activity30=$hardFacts -creplace '^(UserShell\w+)=15$','$1=11' }
        'NoExplorer' { $record.Activity30=$hardFacts -creplace '^(UserShell\w+)=15$','$1=14' }
        'NotKept' { $record.Activity30=$hardFacts -creplace '^AdminHoldHeavyKept=12$','AdminHoldHeavyKept=11' }
        'NotBack' { $record.Activity30=$hardFacts -creplace '^UserHoldLightBack=12$','UserHoldLightBack=11' }
        'OneCut' { $record.PowerCuts=1 }
        'NoneCutOff' { $record.Activity30=$hardFacts -creplace 'CutPending=1$','CutPending=0' }
        'FewKills' { $record.Activity30=$hardFacts -creplace '^AdminKills=8$','AdminKills=7' }
        'Short' { $record.Tweaks=$hardStages[0..16] } }
    $cycle={ Invoke-LabCycle $record { '10.0.26200' } { [guid]::NewGuid() } { 'RegisteredUpgradedRemovedRecovered' } { '10.0.26200' } }
    if($case -in 'Good','StartUntestable'){ & $cycle; if($record.Outcome -cne 'DesktopCycleVerified'){ throw 'Hard cycle not accepted' } }
    else { Assert-ProvisioningBlock $cycle 'Incomplete hard verification'; if($record.Rollback -cne 'BaselineVerified'){ throw 'Hard failure skipped rollback' } }
}
Write-Output 'PASS ten hard evidence cases'
$cuts=@(1..24 | ForEach-Object { "$_;$(if($_ % 2){'Settings'}else{'Idle'});70;1;Ok" })
foreach($case in 'Good','StartedLate','IdleStartedLate','Left','Short') {
    $record=[ordered]@{}; foreach($key in $tweakRecord.Keys){ $record[$key]=$tweakRecord[$key] }
    $record.Scope='CutsOnly'; $record.Tweaks=@('AdminHard=8040'); $record.Activity30=@(); $record.Repeats=@($cuts)
    switch($case){ 'StartedLate' { $record.Repeats[2]='3;Settings;70;2;Ok' } 'IdleStartedLate' { $record.Repeats[3]='4;Idle;70;2;Ok' }
        'Left' { $record.Repeats[4]='5;Settings;70;1;Left1' } 'Short' { $record.Repeats=@($cuts[0..22]) } }
    $cycle={ Invoke-LabCycle $record { '10.0.26200' } { [guid]::NewGuid() } { 'RegisteredUpgradedRemovedRecovered' } { '10.0.26200' } }
    if($case -eq 'Good'){ & $cycle; if($record.Outcome -cne 'DesktopCycleVerified'){ throw 'Power cut cycle not accepted' } }
    else { Assert-ProvisioningBlock $cycle 'Incomplete power cut verification'; if($record.Rollback -cne 'BaselineVerified'){ throw 'Power cut failure skipped rollback' } }
}
Write-Output 'PASS five power cut evidence cases'
$setupFacts=@('Opened','Unlocked','RecommendedBack','StartupOff','StartupBack','RestoreBack','Closed','StarterRefuses','PlantControl','PlantIgnored','DriveNo','DriveYes','TweakYes','LeftOpen','AfterUnlocked','AfterKept','AfterClosed','AfterBack','AfterHealth' |
    ForEach-Object { "Setup$_=1" }) + 'SetupRecommendedCount=20','SetupRecommendedOn=20','SetupAskDone=1' + @(foreach($set in 'Light','Medium','Heavy'){
    foreach($fact in 'Answer=1','Count=12','On=12','Extra=0','Settings=1','Health=1','Back=1'){ "SetupHome$set$fact" }; foreach($fact in 'Count=9','On=9','Back=9','Health=1'){ "AdminBulk$set$fact" } })
foreach($case in 'Good','NoControl','PlantLoaded','WrongAnswer','AdminWithoutYes','LevelNotBack','StarterMissed','DriveSilent','Leftovers','DowngradeAccepted','NotKept','NoFacts','Short') {
    $record=[ordered]@{}; foreach($key in $tweakRecord.Keys){ $record[$key]=$tweakRecord[$key] }
    $record.Scope='SetupOnly'; $record.Setup=@($setupSteps); $record.Tweaks=@($setupStages | ForEach-Object { "$_=8040" }); $record.Activity30=$setupFacts
    switch($case){
        'NoControl' { $record.Activity30=$setupFacts -creplace '^SetupPlantControl=1$','SetupPlantControl=0' }
        'PlantLoaded' { $record.Activity30=$setupFacts -creplace '^SetupPlantIgnored=1$','SetupPlantIgnored=0' }
        'WrongAnswer' { $record.Activity30=$setupFacts -creplace '^SetupHomeLightAnswer=1$','SetupHomeLightAnswer=0' }
        'AdminWithoutYes' { $record.Activity30=$setupFacts -creplace '^SetupHomeMediumExtra=0$','SetupHomeMediumExtra=1' }
        'LevelNotBack' { $record.Activity30=$setupFacts -creplace '^SetupHomeHeavyBack=1$','SetupHomeHeavyBack=0' }
        'StarterMissed' { $record.Activity30=$setupFacts -creplace '^AdminBulkHeavyOn=9$','AdminBulkHeavyOn=8' }
        'DriveSilent' { $record.Activity30=$setupFacts -cne 'SetupDriveNo=1' }
        'Leftovers' { $record.Setup[4]='Remove=Leftovers' }
        'DowngradeAccepted' { $record.Setup[3]='Downgrade=Exit0' }
        'NotKept' { $record.Activity30=$setupFacts -creplace '^SetupAfterKept=1$','SetupAfterKept=0' }
        'NoFacts' { $record.Activity30=@() }
        'Short' { $record.Tweaks=$record.Tweaks[0..4] } }
    $cycle={ Invoke-LabCycle $record { '10.0.26200' } { [guid]::NewGuid() } { 'RegisteredUpgradedRemovedRecovered' } { '10.0.26200' } }
    if($case -eq 'Good'){ & $cycle; if($record.Outcome -cne 'DesktopCycleVerified'){ throw 'Installer cycle not accepted' } }
    else { Assert-ProvisioningBlock $cycle 'Incomplete installer verification'; if($record.Rollback -cne 'BaselineVerified'){ throw 'Installer failure skipped rollback' } }
}
# Every fact the probe writes must pass the filter of the host, or a passed step would look like a missing one.
$filter=[regex]::Match((Get-Content -LiteralPath "$PSScriptRoot/Activity.ps1" -Raw),"-cmatch '(\^\(\(Before[^']+)'").Groups[1].Value
if(!$filter -or @($setupFacts | Where-Object { ($_ -split '=')[0] -cnotmatch $filter }).Count){ throw 'The host filter drops installer facts' }
Write-Output 'PASS thirteen installer evidence cases'
$there=[pscustomobject]@{ Files=@('a|1','b|2'); Folder=$true; Shortcut=$true; Versions=@('0.40.0'); Open=0 }
$gone=[pscustomobject]@{ Files=@(); Folder=$false; Shortcut=$false; Versions=@(); Open=0 }
foreach($case in @(@($there,0,'Installed',@{}),@($there,3010,'Installed',@{}),@($there,1603,'Exit1603',@{}),@($there,1603,'Refused',@{Refused=$true}),@($there,0,'Exit0',@{Refused=$true}),@($there,1618,'Exit1618',@{}),
    @($gone,0,'Removed',@{Removed=$true}),@($there,0,'Leftovers',@{Removed=$true}),@($gone,0,'NoShortcut',@{}))) {
    $options=$case[3]; $said=Get-LabSetupResult $case[0] $case[1] @('a|1','b|2') '0.40.0' @options
    if($said -cne $case[2]){ throw "Setup result $said instead of $($case[2])" }
}
$there.Versions=@('0.0.1'); if((Get-LabSetupResult $there 0 @('a|1','b|2') '0.40.0') -cne 'WrongVersion'){ throw 'Old version accepted' }
$there.Versions=@('0.40.0'); if((Get-LabSetupResult $there 0 @('a|1','b|3') '0.40.0') -cne 'WrongFiles'){ throw 'Changed file accepted' }
Write-Output 'PASS eleven setup results'
$work=Join-Path ([IO.Path]::GetTempPath()) "DaDebloater11-lab-$([guid]::NewGuid().ToString('N'))"
try {
    # A synthetic disk folder: a whole hive, an unfinished one and a damaged one.
    $config=New-Item -ItemType Directory -Path "$work/disk/Windows/System32/config"
    $null=New-Item -ItemType Directory -Path "$work/disk/Windows/Minidump","$work/out","$work/set/App"
    function Set-Hive($name,$mark,$first,$second){ [IO.File]::WriteAllBytes("$config/$name",[Text.Encoding]::ASCII.GetBytes($mark)+[BitConverter]::GetBytes([uint32]$first)+[BitConverter]::GetBytes([uint32]$second)+[byte[]]::new(20)) }
    Set-Hive SYSTEM regf 7 7; Set-Hive SOFTWARE regf 8 7; Set-Hive SAM junk 1 1
    'x' | Set-Content "$work/disk/Windows/ntbtlog.txt"; 'x' | Set-Content "$work/disk/Windows/Minidump/one.dmp"
    $said=@(Copy-LabBootFiles "$work/disk" "$work/out")
    if($said -cnotcontains 'registry SYSTEM 32 bytes, valid start, complete' -or $said -cnotcontains 'registry SOFTWARE 32 bytes, valid start, unfinished write (8 and 7)' -or $said -cnotcontains 'registry SAM 32 bytes, DAMAGED START, complete' -or
        $said -cnotcontains 'missing registry file DRIVERS' -or $said -cnotcontains 'crash dump one.dmp' -or !(Test-Path "$work/out/ntbtlog.txt") -or !(Test-Path "$work/out/one.dmp") -or (Test-Path "$work/out/SAM")){ throw 'Unexpected start evidence' }
    $picture=ConvertTo-LabBitmap ([byte[]](0x00,0xF8,0xE0,0x07,0x1F,0x00,0xFF,0xFF)) 2 2
    if($picture.Length -ne 74 -or $picture[0] -ne 0x42 -or [BitConverter]::ToInt32($picture,22) -ne -2){ throw 'Unexpected screen file' }
    Add-Type -AssemblyName System.Drawing.Common -ErrorAction SilentlyContinue
    $stream=[IO.MemoryStream]::new($picture); $image=[Drawing.Bitmap]::new($stream)
    try { if($image.Width -ne 2 -or $image.GetPixel(0,0).R -lt 240 -or $image.GetPixel(0,0).B -ne 0 -or $image.GetPixel(0,1).B -lt 240){ throw 'The screen file shows wrong colors' } } finally { $image.Dispose(); $stream.Dispose() }
    Assert-ProvisioningBlock { ConvertTo-LabBitmap ([byte[]]::new(7)) 2 2 } 'Unexpected screen size'
    $notes=@(Get-LabHostEvents @([pscustomobject]@{Id=18590;Message="Guest ABC-1 stop code 0x7B`nmore"},[pscustomobject]@{Id=1;Message='Other machine'}) 'abc-1')
    if(@($notes).Count -ne 1 -or $notes[0] -cne 'event 18590 Guest ABC-1 stop code 0x7B'){ throw 'Unexpected Hyper-V notes' }
    Write-Output 'PASS start failure evidence from a synthetic disk, screen and host log'
    foreach($i in 1..100){ "$i" | Set-Content "$work/set/App/f$i.dll" }; 'x' | Set-Content "$work/set/App/DaDebloater11.Admin.exe"
    $new="$work/set/DaDebloater11-0.40.0-preview-x64-Setup-Unsigned.msi"; $old="$work/set/DaDebloater11-0.0.1-x64-Setup-LabOnly.msi"
    'new' | Set-Content $new; 'old' | Set-Content $old
    $a=(Get-FileHash $new).Hash; $b=(Get-FileHash $old).Hash
    $found=Confirm-LabSetup "$work/set" $a $b
    if($found.Version -cne '0.40.0' -or $found.Files.Count -ne 101){ throw 'Installer pair not read' }
    Assert-ProvisioningBlock { Confirm-LabSetup "$work/set" $b $a } 'Installer digest mismatch'
    Assert-ProvisioningBlock { Confirm-LabSetup "$work/set" $a $a } 'Expected two pinned installer digests'
    Remove-Item -LiteralPath $old
    Assert-ProvisioningBlock { Confirm-LabSetup "$work/set" $a $b } 'Expected one installer'
    Write-Output 'PASS installer pair identity'
} finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
