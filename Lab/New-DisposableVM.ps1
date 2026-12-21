#requires -Version 7.2
[CmdletBinding(SupportsShouldProcess,ConfirmImpact='High')]
param(
    [Parameter(Mandatory)][string]$Iso,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [switch]$HomeGuest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/Provisioning.ps1"
. "$PSScriptRoot/Checks.ps1"
$media = Get-VerifiedLabMedia $Iso $Sha256
Import-Module Hyper-V -ErrorAction Stop
if ((Get-Service vmms).Status -ne 'Running') { throw 'Hyper-V management service unavailable. Check pending restart.' }
$name = if ($HomeGuest) { 'DaDebloater11-Home' } else { 'DaDebloater11-Disposable' }
$hostSettings = Get-VMHost
$directory = Get-Item -LiteralPath $hostSettings.VirtualHardDiskPath
$diskPath = Join-Path $directory.FullName "$name.vhdx"
$drive = [IO.DriveInfo]::new($directory.Root.FullName)
Confirm-ProvisioningTarget -Storage $directory -Drive $drive -Machines @(Get-VM) -Name $name -DiskExists (Test-Path -LiteralPath $diskPath)
if (!$PSCmdlet.ShouldProcess($diskPath,'Create a powered-off Windows 11 lab VM with 8 GiB RAM, 4 vCPUs, a 100 GiB dynamic disk and no network adapter')) { return }

# Create only. On failure retain the powered-off partial VM for review. Never adopt a namesake.
$vm = New-VM -Name $name -Generation 2 -MemoryStartupBytes 8GB -NewVHDPath $diskPath -NewVHDSizeBytes 100GB
if (!$vm -or $vm.Name -cne $name -or $vm.State -ne 'Off' -or $vm.Id -eq [guid]::Empty) { throw 'Unexpected new VM identity' }
Set-VM -VM $vm -AutomaticStartAction Nothing -AutomaticCheckpointsEnabled $false -CheckpointType ProductionOnly
Get-VMNetworkAdapter -VM $vm | Remove-VMNetworkAdapter -Confirm:$false
Set-VMProcessor -VM $vm -Count 4
Set-VMKeyProtector -VM $vm -NewLocalKeyProtector
Enable-VMTPM -VM $vm
$dvd = Add-VMDvdDrive -VM $vm -Path $media -Passthru
Set-VMFirmware -VM $vm -EnableSecureBoot On -SecureBootTemplate MicrosoftWindows -FirstBootDevice $dvd
$created = Get-VM -Id $vm.Id
$disks = @(Get-VMHardDiskDrive -VM $created)
$firmware = Get-VMFirmware -VM $created
$security = Get-VMSecurity -VM $created
Confirm-LabBootSecurity $firmware $security
if ($created.State -ne 'Off' -or $created.Generation -ne 2 -or $created.CheckpointType -ne 'ProductionOnly' -or
    $created.AutomaticCheckpointsEnabled -or $created.AutomaticStartAction -ne 'Nothing' -or
    $created.ProcessorCount -ne 4 -or $created.MemoryStartup -ne 8GB -or
    (Get-VMNetworkAdapter -VM $created) -or $disks.Count -ne 1 -or $disks[0].Path -ne $diskPath -or
    (Get-VMDvdDrive -VM $created).Path -ne $media) {
    throw 'VM configuration verification failed. Leave this VM off for inspection.'
}
$created | Select-Object Name,Id,State,Generation,MemoryStartup,ProcessorCount,CheckpointType
