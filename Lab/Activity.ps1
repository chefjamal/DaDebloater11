# Host-only orchestration. Output is limited to fixed numeric readings.
$desktopReady30 = {
    $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    [bool]@(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object {
        $_.SessionId -gt 0 -and (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid
    }).Count
}
$metrics30 = {
    param($tag)
    if($tag -cnotmatch '^[a-f0-9]{32}$'){ throw 'Invalid run' }
    $key=Get-Item -LiteralPath "HKCU:\Software\DaDebloater11Lab-$tag\Activity" -ErrorAction SilentlyContinue
    if(!$key){return}
    foreach($name in $key.GetValueNames()){
        if($name -cmatch '^((Before|Immediate|Reboot)(CpuTenths|MiB|Count)|Step|Action|Skipped[0-9]{1,2}|NoEffect[0-9]{1,2}|SettingsVerified|Checking|Unavailable|Light|Medium|Heavy|Eligible|Applied|Removed|RemovedCount|StayedRemoved|Power(RoundTrip|Switched|Persisted|Restored)|Ultimate(Eligible|Created)|Rules(Applied|Persisted|SignOut|Restored)|SettingsMatched|SignOutClean|Kill(Rounds|Pending|Partial|sClean)|Cut(Count|Pending|Partial|sClean)|Startup(Seeded|RoundTrip|Disabled|ControlRan|Blocked|Restored)|RemovalFailed|Persistence|Drift|AppRestored|RestoreUnavailable|SettingsRestored|Cleared|StartCleanup|HistoryPersisted|HistoryCleared|DeviceCount|DriverOffers|DriverRows|SearchComplete|ErrorCode|Cloudflare|Local|Google|LatestMinor|(User|Admin)(Total|Passed|Already|Applied|Shared|OnceDone|AfterOnce|AfterRestart|Held|Health|Restored|Clean|Empty|Features|AloneCount|AloneKept|Page|Error|Bulk(Twelve|Light|Medium|Heavy|All)(Count|On|Health|Page|Back|Empty)|Hold(Light|Medium|Heavy)(Count|On|Health|Kept|Back|Empty)|Shell(Base|Light|Medium|Heavy|End)|Kill(s|Pending|Partial)|Cut(s|Pending|Partial|Health)|(Missed|Skipped|Denied|Refused|Fail|Drift|Left|Again)[0-9]{1,3}))$' -and
            $key.GetValueKind($name) -eq 'DWord'){ "$name=$($key.GetValue($name))" }
    }
}

function Invoke-Activity30($Session30,$Stage30) {
    if($Stage30 -notin 'Before30','After30','Final30','Crash30','Recover30' -or (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId))) {throw 'Expected offline test'}
    Write-LabStage "Starting $Stage30"
    $receipt=Invoke-Command -Session $Session30 -ScriptBlock $guestSoftware -ArgumentList $tag,$Stage30,'',$signer.Thumbprint
    $evidence[$Stage30]=[int]$receipt
    $evidence.Activity30=@(Invoke-Command -Session $Session30 -ScriptBlock $metrics30 -ArgumentList $tag | ForEach-Object { [string]$_ })
    Write-LabStage "$Stage30 receipt $receipt · $($evidence.Activity30 -join ', ')"
    if($receipt -ne 8030){throw "Activity probe failed at $Stage30 ($receipt)"}
}

# Every compiled tweak: one by one, then all together across two restarts.
function Invoke-TweakStage($Session,$Stage,$SignedOut) {
    if($Stage -cnotin 'TweakApply','AdminApply','TweakCheck','AdminCheck','TweakDone','AdminDone','TweakOnce','AdminOnce','TweakFinal','AdminFinal','TweakBulk','AdminBulk','AdminFeatures',
        'TweakHold','AdminHold','TweakKeep','AdminKeep','TweakHard','AdminHard','TweakRecover','AdminRecover' -or (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId))) {throw 'Expected offline test'}
    Write-LabStage "Starting $Stage"
    $receipt=[int](Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,$Stage,'',$signer.Thumbprint,([bool]$SignedOut))
    $evidence.Activity30=@(Invoke-Command -Session $Session -ScriptBlock $metrics30 -ArgumentList $tag | ForEach-Object { [string]$_ })
    $evidence.Tweaks += "$Stage=$receipt"
    Write-LabStage "$Stage receipt $receipt · $(@($evidence.Activity30 -cmatch '^(User|Admin)') -join ', ')"
    # Reasons go to the private run log only. Each is reported once.
    Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock {
        param($tag)
        $key=Get-Item -LiteralPath "HKCU:\Software\DaDebloater11Lab-$tag\Tweaks" -ErrorAction SilentlyContinue
        if($key){ foreach($name in $key.GetValueNames()){ if($name -cmatch '^Why'){ [string]$key.GetValue($name); Remove-ItemProperty -LiteralPath $key.PSPath -Name $name } } }
    } | ForEach-Object { Write-LabStage "  why · $_" }
    if($receipt -ne 8040){throw "Tweak probe failed at $Stage ($receipt)"}
}

function Restart-LabGuest($Session) {
    Write-LabStage 'Restarting guest. Sign back in to the guest desktop.'
    # A key that only lives until the next start. The guest clock cannot tell, because a tested option moves it by hours.
    $null = Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock {
        param($tag)
        [Microsoft.Win32.Registry]::LocalMachine.CreateSubKey("SOFTWARE\DaDebloater11Lab-$tag\Running",[Microsoft.Win32.RegistryKeyPermissionCheck]::Default,[Microsoft.Win32.RegistryOptions]::Volatile).Dispose()
        & "$env:SystemRoot\System32\shutdown.exe" /r /t 5
        if($LASTEXITCODE){throw 'Guest restart failed'}
    }
    Remove-PSSession -Session $Session
    # Windows finishes feature and update work while it shuts down, so the old session can answer for minutes.
    $limit=[datetime]::UtcNow.AddMinutes(20)
    $restarted=$false
    do {
        if([datetime]::UtcNow -gt $limit){ throw 'Restart unverified' }
        Start-Sleep -Seconds 10
        $next=$null
        try {
            $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop
            $restarted = Invoke-Command -Session $next -ErrorAction Stop -ArgumentList $tag -ScriptBlock { param($tag) (Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag") -and !(Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag\Running") }
        } catch { $restarted=$false }
        if(!$restarted -and $next){ Remove-PSSession -Session $next -ErrorAction SilentlyContinue }
    } while(!$restarted)
    Write-LabStage 'Restarted. Waiting for sign-in'
    Wait-LabDesktop $next
}
function Wait-LabDesktop($next) {
    $limit=[datetime]::UtcNow.AddMinutes(15)
    $note=[datetime]::UtcNow.AddMinutes(5)
    while($true){
        # Windows can restart once more by itself to finish features. Connect again instead of giving up.
        try {
            if(!$next -or $next.State -ne 'Opened'){
                $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop
                Write-LabStage '  connected again after an extra restart'
            }
            if(Invoke-Command -Session $next -ErrorAction Stop -ScriptBlock $desktopReady30){ break }
        } catch {
            if($next){ Remove-PSSession -Session $next -ErrorAction SilentlyContinue }
            $next=$null
        }
        if($next -and [datetime]::UtcNow -gt $note){
            # Nobody signed in, or Windows is still finishing its own work. Keep what it says about that.
            $note=[datetime]::MaxValue
            Invoke-Command -Session $next -ErrorAction SilentlyContinue -ScriptBlock {
                'processes ' + ((Get-Process TiWorker,TrustedInstaller,poqexec,LogonUI,winlogon,dism* -ErrorAction SilentlyContinue | ForEach-Object { "$($_.Name):$([int]$_.CPU)s" }) -join ' ')
                'services not settled ' + ((Get-CimInstance Win32_Service | Where-Object { $_.State -match 'Pending' -or ($_.StartMode -eq 'Auto' -and $_.State -ne 'Running') } | ForEach-Object { "$($_.Name):$($_.State)" }) -join ' ')
                Get-WinEvent -FilterHashtable @{LogName='System';Level=1,2;StartTime=(Get-Date).AddMinutes(-20)} -MaxEvents 25 -ErrorAction SilentlyContinue | ForEach-Object { "event $($_.ProviderName) $($_.Id) $(("$($_.Message)" -split "\r?\n")[0])" }
                Get-Content "$env:SystemRoot\Logs\CBS\CBS.log" -Tail 25 -ErrorAction SilentlyContinue | ForEach-Object { "cbs $_" }
            } | ForEach-Object { Write-LabStage "  waiting · $_" }
        }
        if([datetime]::UtcNow -gt $limit){throw 'Guest sign-in timeout'}
        Start-Sleep -Seconds 4
    }
    Start-Sleep -Seconds 20
    $next
}
# Hard power loss of the verified lab guest only, while it is changing settings. No shutdown, no flush.
function Stop-LabPower($Session,$Mode) {
    $null = Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,$Mode,'',$signer.Thumbprint
    Start-Sleep -Milliseconds (Get-Random -Minimum 300 -Maximum 5000)
    $target = Get-VM -Id $VMId
    if ($target.Name -cne $vmName -or $target.State -ne 'Running') { throw 'Unexpected power target' }
    Stop-VM -VM $target -TurnOff -Force -Confirm:$false
    if ((Get-VM -Id $VMId).State -ne 'Off') { throw 'Power cut unverified' }
    Remove-PSSession -Session $Session -ErrorAction SilentlyContinue
    Write-LabStage "Power cut during $Mode. Starting the guest. Sign back in to the guest desktop."
    Start-VM -VM (Get-VM -Id $VMId) -Confirm:$false
    # Windows can open its repair screen instead of starting. Leave time for a person to choose Continue there.
    $limit=[datetime]::UtcNow.AddMinutes(20)
    $note=[datetime]::UtcNow.AddMinutes(3)
    $next=$null
    try {
        while(!$next){
            try { $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop }
            catch {
                if([datetime]::UtcNow -gt $limit){ throw }
                if([datetime]::UtcNow -gt $note){ $note=[datetime]::MaxValue; Write-LabStage '  no answer for three minutes. If the guest shows a repair screen, choose Continue.' }
                Start-Sleep -Seconds 5
            }
        }
        $next = Wait-LabDesktop $next
    } catch { Save-LabBootEvidence; throw }
    Invoke-Command -Session $next -ErrorAction SilentlyContinue -ScriptBlock {
        $log="$env:SystemRoot\System32\LogFiles\Srt\SrtTrail.txt"
        if((Test-Path -LiteralPath $log) -and (Get-Item -LiteralPath $log).LastWriteTime -gt (Get-Date).AddMinutes(-40)){
            'Windows ran its startup repair'
            Get-Content -LiteralPath $log | Where-Object { $_.Trim() } | Select-Object -Last 45
        } else { 'Windows did not run its startup repair' }
    } | ForEach-Object { Write-LabStage "  repair · $_" }
    $next
}
# Many short power cuts without a person. Half of them hit administrator changes, the other half hit an idle guest, so a start
# problem that also happens without changes is not blamed on the app.
function Invoke-RepeatedCuts($Session) {
    Invoke-TweakStage $Session 'AdminHard' $true
    $evidence.Repeats=@()
    foreach($turn in 1..24){
        # Pairs, so a failed start can be told apart: every second cut, or only cuts during changes.
        $kind=if([math]::Ceiling($turn/2) % 2){'Settings'}else{'Idle'}
        if($kind -eq 'Settings'){ $null=Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,'AdminLoop','',$signer.Thumbprint,$true }
        else { Start-Sleep -Seconds 4 }
        Start-Sleep -Milliseconds (Get-Random -Minimum 300 -Maximum 5000)
        $target=Get-VM -Id $VMId
        if ($target.Name -cne $vmName -or $target.State -ne 'Running') { throw 'Unexpected power target' }
        $up=[int]$target.Uptime.TotalSeconds
        Stop-VM -VM $target -TurnOff -Force -Confirm:$false
        if ((Get-VM -Id $VMId).State -ne 'Off') { throw 'Power cut unverified' }
        Remove-PSSession -Session $Session -ErrorAction SilentlyContinue
        $Session=$null
        $starts=0
        while(!$Session){
            $starts++
            Start-VM -VM (Get-VM -Id $VMId) -Confirm:$false
            $limit=[datetime]::UtcNow.AddMinutes(4)
            while(!$Session -and [datetime]::UtcNow -lt $limit){
                try { $Session=New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop } catch { Start-Sleep -Seconds 3 }
            }
            if(!$Session){
                Write-LabStage "  cut $turn · $kind · Windows did not start, attempt $starts"
                Save-LabBootEvidence "cut$turn-$starts"
                if($starts -ge 3){ $evidence.Repeats += "$turn;$kind;$up;$starts;NoStart"; throw 'Guest did not start after three attempts' }
            }
        }
        $left=0
        if($kind -eq 'Settings'){
            $receipt=[int](Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,'AdminRecover','',$signer.Thumbprint,$true)
            $left=@(Invoke-Command -Session $Session -ScriptBlock $metrics30 -ArgumentList $tag | Where-Object { $_ -cmatch '^AdminLeft' }).Count
            if($receipt -ne 8040){ $left=-1 }
        }
        $evidence.Repeats += "$turn;$kind;$up;$starts;$(if($left){"Left$left"}else{'Ok'})"
        Write-LabStage "  cut $turn of 24 · $kind · up $up s · starts $starts · left $left"
        if($left){ throw 'Undo did not restore everything after a power cut' }
    }
    $evidence.Activity30=@(Invoke-Command -Session $Session -ScriptBlock $metrics30 -ArgumentList $tag | ForEach-Object { [string]$_ })
    $Session
}
# The guest did not start. Read its own logs from the switched off disk before the checkpoint replaces it.
function Save-LabBootEvidence($Name='boot') {
    $disk=$null
    try {
        $target = Get-VM -Id $VMId
        if ($target.Name -cne $vmName) { throw 'Unexpected guest' }
        if ($target.State -ne 'Off') { Stop-VM -VM $target -TurnOff -Force -Confirm:$false }
        $disk=@(Get-VMHardDiskDrive -VM (Get-VM -Id $VMId))[0].Path
        $folder=New-Item -ItemType Directory -Path "$report-$Name"
        $number=(Mount-VHD -Path $disk -ReadOnly -NoDriveLetter -Passthru -ErrorAction Stop).DiskNumber
        $part=Get-Partition -DiskNumber $number | Sort-Object Size -Descending | Select-Object -First 1
        $root=@($part.AccessPaths | Where-Object { $_ -like '\\?\Volume*' })[0]
        foreach($file in 'Windows\System32\LogFiles\Srt\SrtTrail.txt','Windows\System32\winevt\Logs\System.evtx'){
            try { [IO.File]::Copy("$root$file",(Join-Path $folder (Split-Path $file -Leaf))) } catch { Write-LabStage "  boot · $(Split-Path $file -Leaf): $($_.Exception.Message)" }
        }
        # A complete registry file starts with regf and has two equal counters.
        $head=[byte[]]::new(12)
        $stream=[IO.File]::Open("$root`Windows\System32\config\SYSTEM",'Open','Read','ReadWrite')
        try { $null=$stream.Read($head,0,12); $size=$stream.Length } finally { $stream.Dispose() }
        Write-LabStage "  boot · SYSTEM registry $size bytes, $([Text.Encoding]::ASCII.GetString($head,0,4)), counters $([BitConverter]::ToUInt32($head,4)) and $([BitConverter]::ToUInt32($head,8))"
        Write-LabStage '  boot · Saved the logs of the guest that did not start'
    } catch { Write-LabStage "  boot · $($_.Exception.Message)" }
    finally { if($disk){ Dismount-VHD -Path $disk -ErrorAction SilentlyContinue } }
}
