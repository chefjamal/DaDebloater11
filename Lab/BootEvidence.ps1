# What the host can still learn about a guest that did not start. Everything stays in the private artifacts folder.

# Hyper-V hands over the guest screen as 16-bit colors. This adds the header of a BMP file, top row first.
function ConvertTo-LabBitmap([byte[]]$Pixels,[int]$Width,[int]$Height) {
    if ($Width -lt 2 -or $Height -lt 1 -or $Width % 2 -or $Pixels.Length -ne $Width*$Height*2) { throw 'Unexpected screen size' }
    $head=[byte[]]::new(66)
    $head[0]=0x42; $head[1]=0x4D
    foreach ($part in @(@(2,(66+$Pixels.Length)),@(10,66),@(14,40),@(18,$Width),@(22,(-$Height)),@(30,3),@(34,$Pixels.Length),@(54,0xF800),@(58,0x07E0),@(62,0x001F))) {
        [BitConverter]::GetBytes([int]$part[1]).CopyTo($head,[int]$part[0])
    }
    $head[26]=1; $head[28]=16
    ,([byte[]]($head+$Pixels))
}
# WMI puts the length of the whole block, itself included, in front of the picture as four bytes, highest first.
function Remove-LabLength([byte[]]$Block) {
    $size=$Block.Length
    if ($size -gt 4 -and $Block[0] -eq (($size -shr 24) -band 255) -and $Block[1] -eq (($size -shr 16) -band 255) -and $Block[2] -eq (($size -shr 8) -band 255) -and $Block[3] -eq ($size -band 255)) { return ,([byte[]]$Block[4..($size-1)]) }
    ,$Block
}
# Shows the stop code or the repair screen while the guest is still on it.
function Save-LabScreen([string]$Path) {
    try {
        $space='root\virtualization\v2'
        $settings=Get-CimInstance -Namespace $space -ClassName Msvm_VirtualSystemSettingData -Filter "VirtualSystemIdentifier='$($VMId.ToString().ToUpperInvariant())' AND VirtualSystemType='Microsoft:Hyper-V:System:Realized'"
        $service=Get-CimInstance -Namespace $space -ClassName Msvm_VirtualSystemManagementService
        $shot=Invoke-CimMethod -InputObject $service -MethodName GetVirtualSystemThumbnailImage -Arguments @{ TargetSystem=$settings; WidthPixels=[uint16]1024; HeightPixels=[uint16]768 }
        if ($shot.ReturnValue -ne 0 -or !$shot.ImageData) { throw "Hyper-V answered $($shot.ReturnValue)" }
        $pixels=Remove-LabLength ([byte[]]$shot.ImageData)
        if ($pixels.Length -ne 1024*768*2) {
            # Keep what Hyper-V sent, so the picture can still be worked out from its real size.
            [IO.File]::WriteAllBytes("$Path.raw",$pixels)
            throw "Hyper-V sent $($pixels.Length) bytes instead of $(1024*768*2). Kept as $(Split-Path $Path -Leaf).raw"
        }
        [IO.File]::WriteAllBytes($Path,(ConvertTo-LabBitmap $pixels 1024 768))
        Write-LabStage "  boot · Saved the guest screen as $(Split-Path $Path -Leaf)"
    } catch { Write-LabStage "  boot · screen: $($_.Exception.Message)" }
}
# Hyper-V notes crashes of a guest with their stop code, even when the guest itself could not write anything.
function Get-LabHostEvents($Events,[string]$Id) {
    @($Events | Where-Object { "$($_.Message)" -match [regex]::Escape($Id) } | ForEach-Object { "event $($_.Id) $(("$($_.Message)" -split "\r?\n")[0])" })
}
# A complete registry file starts with regf. Two different counters mean that Windows was writing and needs its log files.
function Get-LabHiveState([byte[]]$Head,[long]$Size) {
    $first=[BitConverter]::ToUInt32($Head,4); $second=[BitConverter]::ToUInt32($Head,8)
    "$Size bytes, $(if ([Text.Encoding]::ASCII.GetString($Head,0,4) -ceq 'regf') {'valid start'} else {'DAMAGED START'}), $(if ($first -eq $second) {'complete'} else {"unfinished write ($first and $second)"})"
}
$bootFiles=@(
    'Windows\System32\LogFiles\Srt\SrtTrail.txt','Windows\System32\LogFiles\Srt\SrtTrail.log','Windows\System32\LogFiles\Srt\bcdinfo.txt','Windows\ntbtlog.txt','Windows\bootstat.dat','Windows\MEMORY.DMP',
    'Windows\System32\winevt\Logs\System.evtx','Windows\System32\winevt\Logs\Application.evtx','Windows\System32\winevt\Logs\Setup.evtx',
    'Windows\System32\winevt\Logs\Microsoft-Windows-Kernel-Boot%4Operational.evtx','Windows\System32\winevt\Logs\Microsoft-Windows-Kernel-PnP%4Configuration.evtx',
    'Windows\System32\winevt\Logs\Microsoft-Windows-Ntfs%4Operational.evtx','Windows\System32\winevt\Logs\Microsoft-Windows-CodeIntegrity%4Operational.evtx',
    'Windows\Logs\CBS\CBS.log','Windows\Logs\DISM\dism.log','Windows\INF\setupapi.dev.log','Windows\WinSxS\pending.xml',
    'Windows\System32\config\SYSTEM','Windows\System32\config\SYSTEM.LOG1','Windows\System32\config\SYSTEM.LOG2')

# Only one copy of the evidence per start, so a later success cannot replace it.
function Copy-LabBootFiles([string]$Root,[string]$Folder) {
    foreach ($file in $bootFiles) {
        $source=Join-Path $Root $file
        if (![IO.File]::Exists($source)) { "missing $file"; continue }
        try {
            if ([IO.FileInfo]::new($source).Length -gt 600MB) { "too large $file"; continue }
            [IO.File]::Copy($source,(Join-Path $Folder (Split-Path $file -Leaf)))
        } catch { "failed $file · $($_.Exception.Message)" }
    }
    $dumps=Join-Path $Root 'Windows\Minidump'
    if ([IO.Directory]::Exists($dumps)) { foreach ($dump in [IO.Directory]::GetFiles($dumps,'*.dmp') | Select-Object -Last 5) { [IO.File]::Copy($dump,(Join-Path $Folder ([IO.Path]::GetFileName($dump)))); "crash dump $([IO.Path]::GetFileName($dump))" } }
    # The account databases are looked at, never copied.
    foreach ($hive in 'SYSTEM','SOFTWARE','DRIVERS','DEFAULT','SAM','SECURITY') {
        $source=Join-Path $Root "Windows\System32\config\$hive"
        if (![IO.File]::Exists($source)) { "missing registry file $hive"; continue }
        $head=[byte[]]::new(12)
        $stream=[IO.File]::Open($source,'Open','Read','ReadWrite')
        try { $stream.ReadExactly($head,0,12); "registry $hive $(Get-LabHiveState $head $stream.Length)" } finally { $stream.Dispose() }
    }
}

# The guest did not start. Keep its screen, what Hyper-V noted, and its own logs from the switched off disk, read-only.
function Save-LabBootEvidence($Name='boot') {
    $disk=$null
    try {
        $target = Get-VM -Id $VMId
        if ($target.Name -cne $vmName) { throw 'Unexpected guest' }
        $folder=(New-Item -ItemType Directory -Path "$report-$Name").FullName
        if ($target.State -ne 'Off') {
            Write-LabStage "  boot · heartbeat $($target.Heartbeat), up $([int]$target.Uptime.TotalSeconds) s, processor $($target.CPUUsage)%"
            Save-LabScreen (Join-Path $folder 'screen.bmp')
        }
        try {
            $noted=Get-LabHostEvents (Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-Hyper-V-Worker-Admin';StartTime=(Get-Date).AddMinutes(-40)} -ErrorAction Stop) $VMId.ToString()
            $noted | Set-Content -LiteralPath (Join-Path $folder 'hyper-v.txt')
            $noted | Select-Object -First 12 | ForEach-Object { Write-LabStage "  boot · $_" }
        } catch { Write-LabStage "  boot · Hyper-V events: $($_.Exception.Message)" }
        if ($target.State -ne 'Off') { Stop-VM -VM $target -TurnOff -Force -Confirm:$false }
        $disk=@(Get-VMHardDiskDrive -VM (Get-VM -Id $VMId))[0].Path
        $number=(Mount-VHD -Path $disk -ReadOnly -NoDriveLetter -Passthru -ErrorAction Stop).DiskNumber
        $parts=@(Get-Partition -DiskNumber $number)
        $root=@(($parts | Sort-Object Size -Descending | Select-Object -First 1).AccessPaths | Where-Object { $_ -like '\\?\Volume*' })[0]
        Copy-LabBootFiles $root $folder | ForEach-Object { Write-LabStage "  boot · $_" }
        $boot=@(($parts | Where-Object Type -eq 'System' | Select-Object -First 1).AccessPaths | Where-Object { $_ -like '\\?\Volume*' })
        if ($boot.Count) { try { [IO.File]::Copy("$($boot[0])EFI\Microsoft\Boot\BCD",(Join-Path $folder 'BCD')) } catch { Write-LabStage "  boot · BCD: $($_.Exception.Message)" } }
        Write-LabStage '  boot · Saved the evidence of the guest that did not start'
    } catch { Write-LabStage "  boot · $($_.Exception.Message)" }
    finally { if($disk){ Dismount-VHD -Path $disk -ErrorAction SilentlyContinue } }
}
# Before any power cut: a list of loaded drivers for each start, and small crash dumps. Undone by the checkpoint.
function Enable-LabBootLog($Session) {
    Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock {
        param($tag)
        $pc=Get-CimInstance Win32_ComputerSystem
        if ($pc.Model -ne 'Virtual Machine' -or $pc.PartOfDomain -or !(Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag")) { throw 'Unexpected guest' }
        & "$env:SystemRoot\System32\bcdedit.exe" /set '{current}' bootlog yes | Out-Null
        if ($LASTEXITCODE) { throw 'Boot log unavailable' }
        Set-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' -Name CrashDumpEnabled -Value 3 -Type DWord
    }
    Write-LabStage 'Windows writes a start log in this guest'
}
