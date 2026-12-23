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
        if($name -cmatch '^((Before|Immediate|Reboot)(CpuTenths|MiB|Count)|Step|Action|Skipped[0-9]{1,2}|NoEffect[0-9]{1,2}|SettingsVerified|Checking|Unavailable|Light|Medium|Heavy|Eligible|Applied|Removed|RemovedCount|StayedRemoved|Power(RoundTrip|Switched|Persisted|Restored)|Ultimate(Eligible|Created)|Rules(Applied|Persisted|SignOut|Restored)|SettingsMatched|SignOutClean|Kill(Rounds|Pending|Partial|sClean)|Cut(Count|Pending|Partial|sClean)|Startup(Seeded|RoundTrip|Disabled|ControlRan|Blocked|Restored)|RemovalFailed|Persistence|Drift|AppRestored|RestoreUnavailable|SettingsRestored|Cleared|StartCleanup|HistoryPersisted|HistoryCleared|DeviceCount|DriverOffers|DriverRows|SearchComplete|ErrorCode|Cloudflare|Local|Google|LatestMinor|Setup(Optimize(Yes|Saved)|Look(Battery|Count|On|Kept|Back)|Task(Off|Kept|Quiet|Back|Starts)|Apps(Count|Gone|Stayed|Back)|Removal(Kills|Pending|Absent|Kinds|Shown|Safe)|Cut(Pending|Safe|Shown|Back|Health)|Update(Old|Now|Served|Done)|Opened|Unlocked|Recommended(Count|On|Back)|Startup(Off|Back)|RestoreBack|Closed|StarterRefuses|Plant(Control|Ignored)|Drive(No|Yes)|Home(Light|Medium|Heavy)(Answer|Count|On|Extra|Settings|Health|Back)|TweakYes|AskDone|LeftOpen|After(Unlocked|Kept|Closed|Back|Health)|Error)|(User|Admin)(Total|Passed|Already|Applied|Shared|OnceDone|AfterOnce|AfterRestart|Held|Health|Restored|Clean|Empty|Features|AloneCount|AloneKept|Page|Error|Bulk(Twelve|Light|Medium|Heavy|All)(Count|On|Health|Page|Back|Empty)|Hold(Light|Medium|Heavy)(Count|On|Health|Kept|Back|Empty)|Shell(Base|Light|Medium|Heavy|End)|Chaos(High|Tried|Count|Back|Empty|Steps|Refused|Rounds|Settings|Health)|Harm|HarmFail|All(Rounds|Count|On|Refused|Wrong|High)|DiskLeftKiB|Level(Light|Medium|Heavy|After)(Count|On|Settings|Page)|Day(Base|Rounds|Lost|Sick)|Open(Count|Failed)|Mix(Rounds|Count|On|Refused|Wrong|Taken|Kept|Back|Settings|SettingsBack|ShellLost|HealthLost)|Idle(Before|Light|Medium|Heavy|After)(Count|MiB|TotalMiB|Cpu|CpuLow|CpuHigh|Health)|Feature(Kills|Running)|Kill(s|Pending|Partial)|Cut(s|Pending|Partial|Health)|(Missed|Skipped|Denied|Refused|Fail|Drift|Left|Again)[0-9]{1,3}))$' -and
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
        'TweakAll','AdminAll','TweakChaos','AdminChaos','TweakChaosWide','AdminChaosWide','TweakChaosBase','AdminChaosBase','TweakChaosWideBase','AdminChaosWideBase','TweakDay','TweakOpen','TweakUse','AdminUse','TweakMix','AdminMix','TweakMixKeep','AdminMixKeep','TweakChaosEnd','AdminChaosEnd','TweakChaosDone','TweakHarm','AdminHarm','TweakLevel','AdminLevel','TweakIdle','TweakHold','AdminHold','TweakKeep','AdminKeep','TweakHard','AdminHard','TweakRecover','AdminRecover','SetupPages','AdminSetup','SetupAsk','SetupLeave','SetupAfter','AdminSetupEnd','SetupKill','SetupRecover','SetupUpdate' -or (Get-VMNetworkAdapter -VM (Get-VM -Id $VMId))) {throw 'Expected offline test'}
    Write-LabStage "Starting $Stage"
    $receipt=[int](Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,$Stage,'',$signer.Thumbprint,([bool]$SignedOut))
    $evidence.Activity30=@(Invoke-Command -Session $Session -ScriptBlock $metrics30 -ArgumentList $tag | ForEach-Object { [string]$_ })
    $evidence.Tweaks += "$Stage=$receipt"
    Write-LabStage "$Stage receipt $receipt · $(@($evidence.Activity30 -cmatch '^(User|Admin|Setup)') -join ', ')"
    # Reasons go to the private run log only. Each is reported once.
    Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock {
        param($tag)
        $key=Get-Item -LiteralPath "HKCU:\Software\DaDebloater11Lab-$tag\Tweaks" -ErrorAction SilentlyContinue
        if($key){ foreach($name in $key.GetValueNames()){ if($name -cmatch '^Why'){ [string]$key.GetValue($name); Remove-ItemProperty -LiteralPath $key.PSPath -Name $name } } }
    } | ForEach-Object { Write-LabStage "  why · $_" }
    if($receipt -ne 8040){throw "Tweak probe failed at $Stage ($receipt)"}
}

# The rounds as data, so the runner and the evidence check use the same list.
function Get-LabRound([string]$Scope) {
    $use='TweakUse','AdminUse','Restart','TweakDay'
    $level='TweakLevel','AdminLevel','Restart','TweakDay'
    $mix='TweakMix','AdminMix','Restart','TweakMixKeep','AdminMixKeep'
    $chaos='TweakChaos','AdminChaos'
    $all='TweakAll','AdminAll'
    $wreck=@('TweakChaosWideBase','AdminChaosWideBase','TweakDay') + $all
    $mend='Restart','TweakChaosEnd','AdminChaosEnd','Restart','Look:Undone','TweakDay','TweakOpen'
    switch -CaseSensitive ($Scope) {
        # Like a person: press a level, restart, use the PC, and only when all is well save a checkpoint and take the next one. Then undo it all.
        'DailyOnly' { @('TweakChaosBase','AdminChaosBase','TweakDay') + $use + 'Keep:Light' + $use + 'Keep:Medium' + $use + 'Keep:Heavy' + $use + @('TweakChaosEnd','AdminChaosEnd','Keep:Undone','TweakOpen') }
        'MixOnly' { foreach ($turn in 1..12) { $mix } }
        # Everything on one Windows: levels, large mixes on top, chaos and two power cuts on top of Heavy, undo, a normal day, then damage.
        'AllOnly' { @('TweakChaosWideBase','AdminChaosWideBase','TweakDay') + $level + $mix + $level + $mix + $level + $chaos + 'Cut:TweakLoop' + $chaos + 'Restart' + $chaos + 'Cut:AdminLoop' + $chaos +
            @('TweakLevel','AdminLevel','TweakChaosEnd','AdminChaosEnd','Restart','TweakDay','TweakHarm','AdminHarm','Restart','TweakChaosDone') }
        # Can the PC still be saved? Own files, system files, disk, recovery, restore points, account and Safe Mode, before, with everything on and after Undo.
        'RescueOnly' { @('Look:First','Safe:First','TweakChaosWideBase','AdminChaosWideBase','TweakDay') + $level + $level + $level + 'Look:Heavy','Safe:Heavy' + $chaos + $chaos +
            @('Restart','Look:Chaos','Safe:Chaos','TweakLevel','AdminLevel','Restart','TweakChaosEnd','AdminChaosEnd','Restart','Look:Undone','TweakDay','TweakOpen') }
        # Heavy and Undo ten times in a row, each through a restart. Nothing may pile up or get lost on the way.
        'TenOnly' { @('TweakChaosBase','AdminChaosBase','TweakDay') + @(foreach ($turn in 1..10) { 'Round:3','TweakLevel','AdminLevel',"Turn:On$turn",'Restart','Round:4','TweakLevel','AdminLevel',"Turn:Off$turn",'Restart' }) +
            @('TweakChaosEnd','AdminChaosEnd','TweakDay') }
        # A clock 45 days ahead and one 400 days back, like after a dead battery. First without any change, so a fault of Windows itself is not blamed on the app.
        'ClockOnly' { @('TweakChaosBase','AdminChaosBase','TweakDay','Clock:FirstAhead','TweakDay','Clock:FirstBack','TweakDay','Clock:FirstNow','Round:1') + $level + $level + $level +
            @('Clock:Ahead','TweakDay','Clock:Back','TweakDay','Round:4','TweakLevel','AdminLevel','Clock:Now','TweakChaosEnd','AdminChaosEnd','Restart','TweakDay') }
        # The whole of Heavy while the disk is as good as full, and a restart like that.
        'FullOnly' { @('TweakChaosBase','AdminChaosBase','TweakDay','Round:3','Fill:On','TweakLevel','AdminLevel','Restart','Fill:Off','TweakDay','TweakLevel','AdminLevel','Restart','TweakChaosEnd','AdminChaosEnd','TweakDay') }
        # Twelve saved originals damaged while Heavy is on. The app has to open, keep them untouched and undo everything once they are readable again.
        'BrokenOnly' { @('TweakChaosBase','AdminChaosBase','TweakDay','Round:3','TweakLevel','AdminLevel','Break:Records','Restart','TweakDay','TweakOpen','Mend:Records','TweakLevel','AdminLevel','Restart','TweakChaosEnd','AdminChaosEnd','Restart','TweakDay') }
        # Somebody else gets an account on this PC and signs in for the first time.
        'OtherOnly' { @('TweakChaosWideBase','AdminChaosWideBase','TweakDay','Other:First') + $level + $level + $level + 'Other:Heavy' + $chaos + $chaos +
            @('Restart','Other:Chaos','TweakLevel','AdminLevel','Restart','TweakChaosEnd','AdminChaosEnd','Restart','TweakDay') }
        # Four ways to wreck a PC, each with everything on that can be on together, high-risk options included. Added by the owner on 23 December 2026.
        # The heavy checks of a look slow the next first start of Settings, also on an untouched guest, so a restart comes before the first comparison.
        # The power goes while all of it is being changed.
        'BlastOnly' { @('Look:First','Restart') + $wreck + @(foreach ($turn in 1..3) { 'Cut:AdminLoop'; $all; 'Cut:TweakLoop'; $all }) + $mend }
        # The power goes three times in a row while Windows is still starting. Once before any change, so a fault of Windows itself is not blamed on the app.
        'BootOnly' { @('Look:First','Cut:Boot') + $wreck + @('Restart','Cut:Boot') + $all + 'Cut:Boot','Safe:All','Cut:Boot' + $mend }
        # Every removal without Undo, and the power goes in the middle of it.
        'StripOnly' { @('Look:First','Restart') + $wreck + @(foreach ($turn in 1..5) { 'Cut:AdminStrip'; $all }) + 'TweakOnce','AdminOnce' + $mend }
        # Real blue screens while all of it is being changed.
        'BlueOnly' { @('Look:First','Restart') + $wreck + @(foreach ($turn in 1..6) { "Blue:B$turn"; $all }) + $mend }
        default { throw 'Unknown round' }
    }
}
$labRounds='DailyOnly','MixOnly','AllOnly','RescueOnly','TenOnly','ClockOnly','FullOnly','BrokenOnly','OtherOnly','BlastOnly','BootOnly','StripOnly','BlueOnly'
# Steps the host does itself, and what each has to prove. A step that is not listed here is a stage of the test program.
$labHostStep='^(Restart$|(Keep|Cut|Look|Safe|Turn|Clock|Fill|Break|Mend|Other|Round|Blue):)'
function Get-LabStepFacts([string]$Step) {
    $kind,$name=$Step -split ':'
    $facts=switch -CaseSensitive ($kind) {
        'Look' { 'Files','Image','System','Disk','Recovery','Point','Account' } 'Safe' { 'Safe' } 'Turn' { 'Same' } 'Clock' { 'Clock' }
        'Fill' { if ($name -ceq 'On') { 'Full' } else { 'Freed' } } 'Break' { 'Broken' } 'Mend' { 'Kept' } 'Other' { 'Desktop','Start','Clean','Files','Back' } 'Blue' { 'Crashed' }
    }
    foreach ($fact in $facts) { "${name}:$fact" }
}
# How many days the test program must have counted. It keeps one number, which Round sets and every day raises by one.
function Get-LabDays([string[]]$Plan) {
    $at=0; $days=0
    foreach ($step in $Plan) { if ($step -clike 'Round:*') { $at=[int]$step.Substring(6) } elseif ($step -ceq 'TweakDay') { $at++; $days=$at } }
    $days
}
# Automatic sign-in for the length of a round. Windows keeps the password as its own protected secret inside the guest, never as plain text.
# It comes from the account typed into the runner window. The restored checkpoint removes it again.
$signIn30 = {
    param([pscredential]$Account,[string]$Name)
    $ErrorActionPreference='Stop'
    if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
    if (!('LabSecret' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class LabSecret {
    [StructLayout(LayoutKind.Sequential)] struct Text { public ushort Length, Room; public IntPtr Buffer; }
    [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Length; public IntPtr Root, Name; public int Flags; public IntPtr Security, Quality; }
    [DllImport("advapi32.dll")] static extern uint LsaOpenPolicy(IntPtr system, ref Attributes attributes, int access, out IntPtr policy);
    [DllImport("advapi32.dll")] static extern uint LsaStorePrivateData(IntPtr policy, ref Text name, ref Text data);
    [DllImport("advapi32.dll")] static extern uint LsaClose(IntPtr policy);
    static Text Make(string value) { return new Text { Length = (ushort)(value.Length * 2), Room = (ushort)(value.Length * 2 + 2), Buffer = Marshal.StringToHGlobalUni(value) }; }
    public static uint Store(string name, string value) {
        var attributes = new Attributes { Length = Marshal.SizeOf(typeof(Attributes)) }; IntPtr policy;
        uint result = LsaOpenPolicy(IntPtr.Zero, ref attributes, 0x20, out policy);
        if (result != 0) return result;
        Text key = Make(name), data = Make(value);
        try { return LsaStorePrivateData(policy, ref key, ref data); }
        finally { Marshal.FreeHGlobal(key.Buffer); Marshal.ZeroFreeGlobalAllocUnicode(data.Buffer); LsaClose(policy); }
    }
}
'@
    }
    $result=[LabSecret]::Store('DefaultPassword',$Account.GetNetworkCredential().Password)
    if ($result) { throw "Automatic sign-in was refused ($result)" }
    $who=[Security.Principal.WindowsIdentity]::GetCurrent().Name.Split([char]92)
    $key='HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon'
    foreach ($pair in @{AutoAdminLogon='1';DefaultDomainName=$who[0];DefaultUserName=$(if($Name){$Name}else{$who[1]})}.GetEnumerator()) { Set-ItemProperty -LiteralPath $key -Name $pair.Key -Value $pair.Value -Type String }
    foreach ($name in 'DefaultPassword','AutoLogonCount') { Remove-ItemProperty -LiteralPath $key -Name $name -ErrorAction SilentlyContinue }
}
function Enable-LabSignIn($Session) {
    Invoke-Command -Session $Session -ScriptBlock $signIn30 -ArgumentList $GuestCredential
    if (Invoke-Command -Session $Session -ScriptBlock $desktopReady30) { return $Session }
    Write-LabStage 'Automatic sign-in is set. Restarting the guest once for it'
    $before = Invoke-Command -Session $Session -ScriptBlock { $boot=(Get-CimInstance Win32_OperatingSystem).LastBootUpTime.Ticks; & "$env:SystemRoot\System32\shutdown.exe" /r /t 3; if ($LASTEXITCODE) { throw 'Guest restart failed' }; $boot }
    Remove-PSSession -Session $Session
    $limit=[datetime]::UtcNow.AddMinutes(12)
    while ($true) {
        if ([datetime]::UtcNow -gt $limit) { throw 'The guest did not sign in by itself' }
        Start-Sleep -Seconds 6
        $next=$null
        try {
            $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop
            if ((Invoke-Command -Session $next -ErrorAction Stop -ScriptBlock { (Get-CimInstance Win32_OperatingSystem).LastBootUpTime.Ticks }) -ne $before -and
                (Invoke-Command -Session $next -ErrorAction Stop -ScriptBlock $desktopReady30)) { Start-Sleep -Seconds 20; return $next }
        } catch { }
        if ($next) { Remove-PSSession -Session $next -ErrorAction SilentlyContinue }
    }
}
# A checkpoint after a good step, like a careful user would make. Only this round's own ones are ever removed.
function Save-LabStep($Session,[string]$Name) {
    for ($try=1; ; $try++) {
        try { $step = Checkpoint-VM -VM (Get-VM -Id $VMId) -SnapshotName "DaDebloater11-step-$tag-$Name" -Passthru -ErrorAction Stop; break } catch { if ($try -ge 3) { throw }; Start-Sleep -Seconds 15 }
    }
    if (!$step -or $step.VMId -ne $VMId) { throw 'Checkpoint identity mismatch' }
    $evidence.Steps += $Name
    Write-LabStage "All good after $Name. Checkpoint saved"
    # Windows freezes its disks for the checkpoint, and that ends the connection. Connect again before the next step.
    Remove-PSSession -Session $Session -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 5
    $next = Open-GuestSession -AfterRestore
    if (!(Invoke-Command -Session $next -ScriptBlock $desktopReady30)) { throw 'The desktop is gone after the checkpoint' }
    $next
}
function Remove-LabSteps($Machine) {
    foreach ($step in @(Get-VMSnapshot -VM $Machine | Where-Object Name -clike "DaDebloater11-step-$tag-*")) { Remove-VMSnapshot -VMSnapshot $step -Confirm:$false }
    $limit=[datetime]::UtcNow.AddMinutes(10)
    while (@(Get-VMSnapshot -VM (Get-VM -Id $VMId) | Where-Object Name -clike "DaDebloater11-step-$tag-*").Count) { if ([datetime]::UtcNow -gt $limit) { throw 'Step checkpoints remain' }; Start-Sleep -Seconds 3 }
}

# Facts about what a person needs to get a PC back. The host keeps the first answers and compares the later ones with them.
$look30 = {
    param([bool]$First)
    $ErrorActionPreference='Stop'
    if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
    $folders='Desktop','MyDocuments','MyPictures','MyMusic','MyVideos' | ForEach-Object { [Environment]::GetFolderPath($_) }
    $folders+=Join-Path $env:USERPROFILE 'Downloads'
    if ($First) {
        $random=[Random]::new(1100)
        foreach ($folder in $folders) {
            $own=Join-Path $folder 'Lab own files'; $null=New-Item -ItemType Directory -Path $own
            foreach ($i in 1..30) { $bytes=[byte[]]::new($random.Next(1,200000)); $random.NextBytes($bytes); [IO.File]::WriteAllBytes((Join-Path $own "Own $i$(('.txt','.jpg','.docx','.zip','.tmp','.log')[$i%6])"),$bytes) }
        }
        Enable-ComputerRestore -Drive "$env:SystemDrive\"
        Set-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore' SystemRestorePointCreationFrequency 0 -Type DWord
    }
    $facts=[ordered]@{}
    function Fact($name,$read) { try { $facts[$name]="$(& $read)" } catch { $facts[$name]="failed: $($_.Exception.Message)" } }
    Fact 'Files' { ($folders | ForEach-Object { Get-ChildItem -LiteralPath (Join-Path $_ 'Lab own files') -File | Sort-Object Name | ForEach-Object { "$($_.Name) $((Get-FileHash -LiteralPath $_.FullName).Hash)" } }) -join '|' }
    Fact 'Image' { (Repair-WindowsImage -Online -ScanHealth).ImageHealthState }
    Fact 'System' { $text=((& "$env:SystemRoot\System32\sfc.exe" /verifyonly | Out-String) -replace "`0",''); if ($text -match 'did not find any integrity violations') { 'Clean' } else { ($text -split '\r?\n' | Where-Object { $_.Trim() -and $_ -notmatch '%' } | Select-Object -Last 3) -join ' ' } }
    Fact 'Disk' { Repair-Volume -DriveLetter $env:SystemDrive[0] -Scan }
    Fact 'Recovery' { $text=(& "$env:SystemRoot\System32\reagentc.exe" /info | Out-String) -replace "`0",''; if ($LASTEXITCODE) { throw "reagentc $LASTEXITCODE" }; [regex]::Match($text,'Windows RE status:\s+(\w+)').Groups[1].Value }
    Fact 'Point' {
        $old=@(Get-ComputerRestorePoint); $before=$old.Count
        try { Checkpoint-Computer -Description 'Lab look' -RestorePointType MODIFY_SETTINGS -WarningAction Stop }
        catch {
            # The cmdlet refuses when an older point carries a later time, after a clock change for example. Windows itself can still make one.
            $newest=($old | ForEach-Object { [Management.ManagementDateTimeConverter]::ToDateTime($_.CreationTime) } | Sort-Object | Select-Object -Last 1)
            $utc=(Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\TimeZoneInformation').RealTimeIsUniversal
            $facts['PointNote']="refused: $($_.Exception.Message.Substring(0,[Math]::Min(160,$_.Exception.Message.Length))) · clock $((Get-Date).ToString('s')) · newest point $(if($newest){$newest.ToString('s')}) · clock in UTC '$utc'"
            # A point of this test from a clock that was ahead for a while. Windows makes no new one until that time has passed, so take only those away and ask again.
            $ahead=@($old | Where-Object { $_.Description -ceq 'Lab look' -and [Management.ManagementDateTimeConverter]::ToDateTime($_.CreationTime) -gt (Get-Date).AddMinutes(1) })
            if (!$ahead.Count) { throw }
            $restore=Add-Type -PassThru -Name LabRestore -Namespace Lab -MemberDefinition '[DllImport("srclient.dll")] public static extern int SRRemoveRestorePoint(int number);'
            foreach ($point in $ahead) { $code=$restore::SRRemoveRestorePoint([int]$point.SequenceNumber); if ($code) { throw "Windows kept the point from the future ($code)" } }
            $facts['PointNote']+=" · removed $($ahead.Count) from the future"
            $before=@(Get-ComputerRestorePoint).Count
            Checkpoint-Computer -Description 'Lab look' -RestorePointType MODIFY_SETTINGS -WarningAction Stop
        }
        if (@(Get-ComputerRestorePoint).Count -gt $before) { 'Made' } else { 'Not made' } }
    Fact 'Account' { $who=[Security.Principal.WindowsIdentity]::GetCurrent(); $account=Get-LocalUser -SID $who.User; "$($account.Enabled) $(@(Get-LocalGroupMember -SID 'S-1-5-32-544' | Where-Object SID -eq $who.User).Count)" }
    $facts
}
function Test-LabLook($Session,[string]$Name) {
    Write-LabStage "Looking at own files, system files, disk and recovery: $Name"
    $facts = Invoke-Command -Session $Session -ScriptBlock $look30 -ArgumentList ($Name -ceq 'First')
    if ($facts['PointNote']) { Write-LabStage "  point · $Name $($facts['PointNote'])" }
    if ($Name -ceq 'First') { $script:labLook=$facts }
    foreach ($key in 'Files','Image','System','Disk','Recovery','Point','Account') {
        # The first look has to be good by itself, or the later ones would only compare one fault with another.
        $good = $facts[$key] -and $facts[$key] -ceq $script:labLook[$key] -and $(switch ($key) {
            'Files' { @($facts.Files -split '\|').Count -eq 180 } 'Image' { $facts.Image -ceq 'Healthy' } 'System' { $facts.System -ceq 'Clean' } 'Disk' { $facts.Disk -ceq 'NoErrorsFound' }
            'Recovery' { $facts.Recovery -ceq 'Enabled' } 'Point' { $facts.Point -ceq 'Made' } 'Account' { $facts.Account -ceq 'True 1' } })
        $evidence.Looks += "${Name}:$key=$([int][bool]$good)"
        if (!$good) { Write-LabStage "  why · look $Name $key`: $("$($facts[$key])".Substring(0,[Math]::Min(300,"$($facts[$key])".Length)))" }
    }
    Write-LabStage "Look $Name $(@($evidence.Looks -clike "${Name}:*=1").Count) of 7 good"
}
# One start in Safe Mode. A small helper of this test runs there, notes how far Windows came, takes the setting back and restarts.
# If Windows does not get that far the guest never answers again, and the round fails.
function Test-LabSafeMode($Session,[string]$Name) {
    Write-LabStage "Starting Safe Mode: $Name"
    Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock {
        param($tag)
        $ErrorActionPreference='Stop'
        if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
        [Microsoft.Win32.Registry]::LocalMachine.CreateSubKey("SOFTWARE\DaDebloater11Lab-$tag").Dispose()
        Set-Content -LiteralPath "$env:ProgramData\LabSafe.ps1" -Value @"
if (!(Test-Path 'HKLM:\SYSTEM\CurrentControlSet\Control\SafeBoot\Option')) { exit }
`$how='nothing'
foreach (`$i in 1..60) { if (Get-Process explorer -ErrorAction SilentlyContinue) { `$how='desktop'; break }; if (Get-Process LogonUI -ErrorAction SilentlyContinue) { `$how='signin' }; Start-Sleep 2 }
Set-ItemProperty 'HKLM:\SOFTWARE\DaDebloater11Lab-$tag' LabSafe `$how
& "`$env:SystemRoot\System32\bcdedit.exe" /deletevalue '{current}' safeboot
& "`$env:SystemRoot\System32\shutdown.exe" /r /f /t 3
"@
        & "$env:SystemRoot\System32\sc.exe" create DaLabSafe start= auto binPath= "$env:SystemRoot\System32\cmd.exe /c start powershell.exe -NoProfile -ExecutionPolicy Bypass -File $env:ProgramData\LabSafe.ps1" | Out-Null
        if ($LASTEXITCODE) { throw 'Safe Mode helper refused' }
        $key=[Microsoft.Win32.Registry]::LocalMachine.CreateSubKey('SYSTEM\CurrentControlSet\Control\SafeBoot\Minimal\DaLabSafe'); $key.SetValue('','Service'); $key.Dispose()
        & "$env:SystemRoot\System32\bcdedit.exe" /set '{current}' safeboot minimal | Out-Null
        if ($LASTEXITCODE) { throw 'Safe Mode was not set' }
    }
    $next = Restart-LabGuest $Session
    $how = Invoke-Command -Session $next -ArgumentList $tag -ScriptBlock {
        param($tag)
        $how="$((Get-ItemProperty "HKLM:\SOFTWARE\DaDebloater11Lab-$tag").LabSafe)"
        Remove-ItemProperty "HKLM:\SOFTWARE\DaDebloater11Lab-$tag" LabSafe -ErrorAction SilentlyContinue
        & "$env:SystemRoot\System32\sc.exe" delete DaLabSafe | Out-Null
        [Microsoft.Win32.Registry]::LocalMachine.DeleteSubKey('SYSTEM\CurrentControlSet\Control\SafeBoot\Minimal\DaLabSafe',$false)
        Remove-Item -LiteralPath "$env:ProgramData\LabSafe.ps1"
        if ((& "$env:SystemRoot\System32\bcdedit.exe" /enum '{current}' | Out-String) -match 'safeboot') { throw 'Safe Mode is still set' }
        $how
    }
    $evidence.Looks += "${Name}:Safe=$([int]($how -cin 'signin','desktop'))"
    Write-LabStage "Look $Name Safe Mode reached: $how"
    $next
}

# Which level comes next. 1 to 3 turn on Light, Medium or Heavy, 4 undoes everything.
function Set-LabRound($Session,[int]$Round) {
    Invoke-Command -Session $Session -ArgumentList $tag,$Round -ScriptBlock { param($tag,$round) $ErrorActionPreference='Stop'; Set-ItemProperty -LiteralPath "HKCU:\Software\DaDebloater11Lab-$tag\Tweaks" -Name Round -Value $round -Type DWord }
}
function Add-LabFact([string]$Fact,$Good,[string]$Why) {
    $evidence.Looks += "$Fact=$([int][bool]$Good)"
    Write-LabStage "Look $Fact $(if ($Good) {'good'} else {'BAD'})$(if ($Why) {" · $Why"})"
}
# The readings keep only the newest level, so every turn is judged right after it. Each turn has to take exactly as many options as the first one.
function Test-LabTurn([string]$Name) {
    $seen=@{}; foreach ($line in $evidence.Activity30) { $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
    $level=if ($Name -clike 'On*') { 'Heavy' } else { 'After' }
    $now=foreach ($side in 'User','Admin') { [int]$seen["${side}Level${level}On"]; [int]$seen["${side}Level${level}Count"] }
    if ($Name -ceq 'On1') { $script:labTurn=$now }
    Add-LabFact "${Name}:Same" ($now[0] -ge 1 -and $now[2] -ge 1 -and $now[0] -eq $now[1] -and $now[2] -eq $now[3] -and ($now -join ',') -ceq ($script:labTurn -join ',')) "$($now[0]) of $($now[1]) and $($now[2]) of $($now[3])"
}
# Moves the clock of the guest and restarts it that way. Hyper-V would set it right again, so its time service in the guest is off meanwhile.
function Set-LabClock($Session,[string]$Name) {
    $days=if ($Name -clike '*Ahead') { 45 } elseif ($Name -clike '*Back') { -400 } else { 0 }
    Invoke-Command -Session $Session -ArgumentList ([datetime]::UtcNow.AddDays($days)) -ScriptBlock {
        param([datetime]$to)
        $ErrorActionPreference='Stop'
        if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
        # A password that runs out meanwhile would stop the sign-in, and that has nothing to do with the app.
        & "$env:SystemRoot\System32\net.exe" accounts /maxpwage:unlimited | Out-Null
        foreach ($name in 'vmictimesync','w32time') { Set-Service $name -StartupType Disabled; Stop-Service $name -Force -ErrorAction SilentlyContinue }
        $null=Set-Date -Date $to.ToUniversalTime().ToLocalTime()
    }
    $next=Restart-LabGuest $Session
    $now=Invoke-Command -Session $next -ScriptBlock { [datetime]::UtcNow }
    if ($days -lt 0 -and [Math]::Abs(($now.ToUniversalTime()-[datetime]::UtcNow.AddDays($days)).TotalHours) -ge 12) {
        # Windows replaces a date far in the past when it starts. The app still has to work on a PC whose clock is set back later.
        Write-LabStage "  clock · Windows started with $($now.ToString('yyyy-MM-dd')) instead. Setting the old date again without a restart"
        $now=Invoke-Command -Session $next -ArgumentList ([datetime]::UtcNow.AddDays($days)) -ScriptBlock { param([datetime]$to) $null=Set-Date -Date $to.ToUniversalTime().ToLocalTime(); [datetime]::UtcNow }
    }
    Add-LabFact "${Name}:Clock" ([Math]::Abs(($now.ToUniversalTime()-[datetime]::UtcNow.AddDays($days)).TotalHours) -lt 12) "guest $($now.ToString('yyyy-MM-dd'))"
    $next
}
# 16 MB stay free, because Windows itself and the test program have to write something. The file only claims the space, it is never written.
function Set-LabDisk($Session,[string]$Name) {
    $free=Invoke-Command -Session $Session -ArgumentList $Name -ScriptBlock {
        param($name)
        $ErrorActionPreference='Stop'
        if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
        $file="$env:SystemDrive\LabFull.bin"; $drive=[IO.DriveInfo]::new($env:SystemDrive)
        $before=$drive.AvailableFreeSpace
        if ($name -ceq 'On') { $stream=[IO.File]::Open($file,'CreateNew','Write'); try { $stream.SetLength($before-16MB) } finally { $stream.Dispose() } } else { Remove-Item -LiteralPath $file }
        $before,$drive.AvailableFreeSpace
    }
    if ($Name -ceq 'On') { Add-LabFact 'On:Full' ($free[1] -lt 64MB) "$([Math]::Round($free[1]/1MB)) MB free" }
    else { Add-LabFact 'Off:Freed' ($free[0] -lt 2GB -and $free[1] -gt 5GB) "$([Math]::Round($free[0]/1MB)) MB were free, now $([Math]::Round($free[1]/1GB)) GB" }
}
# Six records of each side: two of nonsense, two empty, two cut in half. Good copies go next to the notes of this test.
# Policies stay out. The app reads an own policy without a valid record as one of a company, on purpose, and the damage round covers that.
function Set-LabRecords($Session,[string]$Kind) {
    $result=Invoke-Command -Session $Session -ArgumentList $tag,$Kind -ScriptBlock {
        param($tag,$kind)
        $ErrorActionPreference='Stop'
        if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
        $good=0; $names=@()
        foreach ($side in @([Microsoft.Win32.Registry]::CurrentUser,'Software\DaDebloater11\ShellUndo','User','Tweak.*'),@([Microsoft.Win32.Registry]::LocalMachine,'SOFTWARE\DaDebloater11\AdminUndo','Admin','*')) {
            $records=$side[0].OpenSubKey($side[1],$true); $copy=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey("Software\DaDebloater11Lab-$tag\Broken$($side[2])"); $harm=$copy.CreateSubKey('Harm')
            if ($kind -ceq 'Break') {
                $picked=@($records.GetValueNames() | Where-Object { $_ -clike $side[3] -and $records.GetValueKind($_) -eq 'Binary' -and [Text.Encoding]::UTF8.GetString($records.GetValue($_)) -notmatch 'Policies' } | Get-Random -Count 6)
                $at=0
                foreach ($name in $picked) {
                    $bytes=[byte[]]$records.GetValue($name); $copy.SetValue($name,$bytes,'Binary')
                    [byte[]]$bad=if ($at -lt 2) { [byte[]](1,2,3) } elseif ($at -ge 4) { [byte[]]$bytes[0..([int]($bytes.Length/2))] }
                    if ($null -eq $bad) { $bad=[byte[]]::new(0) }
                    $at++
                    $harm.SetValue($name,$bad,'Binary'); $records.SetValue($name,$bad,'Binary'); $good++; $names+=$name
                }
            } else {
                foreach ($name in $copy.GetValueNames()) {
                    $now=$records.GetValue($name); $was=$harm.GetValue($name)
                    if ($records.GetValueNames() -ccontains $name -and "$now" -ceq "$was") { $good++ } else { $names+="$name was changed" }
                    $records.SetValue($name,$copy.GetValue($name),'Binary')
                }
            }
            $harm.Dispose(); $copy.Dispose(); $records.Dispose()
        }
        $good,($names -join ', ')
    }
    Add-LabFact "Records:$(if ($Kind -ceq 'Break') {'Broken'} else {'Kept'})" ($result[0] -eq 12) "$($result[0]) of 12 $($result[1])"
}
# A new standard account signs in for the first time. Its password is random, lives only in memory and goes with the account.
$otherReady30 = {
    $sid=(Get-LocalUser labother -ErrorAction SilentlyContinue).SID.Value
    [bool]($sid -and @(Get-CimInstance Win32_Process -Filter "Name='explorer.exe'" | Where-Object { $_.SessionId -gt 0 -and (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid }).Count)
}
function Test-LabOther($Session,[string]$Name) {
    Write-LabStage "A new account signs in: $Name"
    $bytes=[byte[]]::new(24); [Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
    $other=[pscredential]::new('labother',(ConvertTo-SecureString ([Convert]::ToBase64String($bytes)+'aA1!') -AsPlainText -Force))
    Invoke-Command -Session $Session -ArgumentList $other -ScriptBlock {
        param([pscredential]$other)
        $ErrorActionPreference='Stop'
        if ((Get-CimInstance Win32_ComputerSystem).Model -ne 'Virtual Machine') { throw 'Expected a guest' }
        $null=New-LocalUser -Name labother -Password $other.Password -PasswordNeverExpires
        Add-LocalGroupMember -SID 'S-1-5-32-545' -Member labother
    }
    Invoke-Command -Session $Session -ScriptBlock $signIn30 -ArgumentList $other,'labother'
    $next=Restart-LabGuest $Session $otherReady30
    $facts=Invoke-Command -Session $next -ScriptBlock {
        $ErrorActionPreference='Stop'
        $sid=(Get-LocalUser labother).SID.Value; $desktop=$false; $start=$false
        foreach ($try in 1..60) {
            $own=@(Get-CimInstance Win32_Process -Filter "Name='explorer.exe' OR Name='StartMenuExperienceHost.exe'" | Where-Object { (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $sid })
            $desktop=$own.Name -contains 'explorer.exe'; $start=$own.Name -contains 'StartMenuExperienceHost.exe'
            if ($desktop -and $start) { break }
            Start-Sleep -Seconds 3
        }
        $folder=(Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$sid").ProfileImagePath
        [bool]$desktop,[bool]$start,((Test-Path "Registry::HKEY_USERS\$sid\Software") -and !(Test-Path "Registry::HKEY_USERS\$sid\Software\DaDebloater11")),((Split-Path $folder -Leaf) -notmatch '^TEMP' -and (Test-Path -LiteralPath "$folder\Documents"))
    }
    $at=0; foreach ($fact in 'Desktop','Start','Clean','Files') { Add-LabFact "${Name}:$fact" $facts[$at]; $at++ }
    Invoke-Command -Session $next -ScriptBlock $signIn30 -ArgumentList $GuestCredential
    $next=Restart-LabGuest $next
    $gone=Invoke-Command -Session $next -ScriptBlock {
        $ErrorActionPreference='Stop'
        $sid=(Get-LocalUser labother).SID.Value
        Get-CimInstance Win32_UserProfile -Filter "SID='$sid'" | Remove-CimInstance
        Remove-LocalUser labother
        !(Get-LocalUser labother -ErrorAction SilentlyContinue) -and !(Get-CimInstance Win32_UserProfile -Filter "SID='$sid'")
    }
    Add-LabFact "${Name}:Back" $gone
    $next
}

# One step of a round. Returns the session to go on with.
function Invoke-LabStep($Session,[string]$Step) {
    $kind,$name=$Step -split ':'
    switch -CaseSensitive ($kind) {
        'Restart' { return Restart-LabGuest $Session }
        'Keep' { return Save-LabStep $Session $name }
        'Look' { Test-LabLook $Session $name; return $Session }
        'Safe' { return Test-LabSafeMode $Session $name }
        'Cut' { $next=Stop-LabPower $Session $name; $evidence.PowerCuts++; return $next }
        'Blue' { return Stop-LabBlue $Session $name }
        'Round' { Set-LabRound $Session $name; return $Session }
        'Turn' { Test-LabTurn $name; return $Session }
        'Clock' { return Set-LabClock $Session $name }
        'Fill' { Set-LabDisk $Session $name; return $Session }
        { $_ -cin 'Break','Mend' } { Set-LabRecords $Session $kind; return $Session }
        'Other' { return Test-LabOther $Session $name }
        default { Invoke-TweakStage $Session $Step; return $Session }
    }
}

function Restart-LabGuest($Session,$Ready=$desktopReady30) {
    Write-LabStage 'Restarting guest. The guest signs in by itself if that is set.'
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
    Wait-LabDesktop $next $Ready
}
function Wait-LabDesktop($next,$Ready=$desktopReady30) {
    $limit=[datetime]::UtcNow.AddMinutes(15)
    $note=[datetime]::UtcNow.AddMinutes(5)
    while($true){
        # Windows can restart once more by itself to finish features. Connect again instead of giving up.
        try {
            if(!$next -or $next.State -ne 'Opened'){
                $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop
                Write-LabStage '  connected again after an extra restart'
            }
            if(Invoke-Command -Session $next -ErrorAction Stop -ScriptBlock $Ready){ break }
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
# The host needs a moment to hand the memory of a guest that was just turned off back out, and other programs may use it meanwhile.
function Start-LabPower {
    $limit=[datetime]::UtcNow.AddMinutes(40); $said=$false
    while ($true) {
        try { Start-VM -VM (Get-VM -Id $VMId) -Confirm:$false -ErrorAction Stop; return }
        catch {
            if ("$_" -notmatch '0x8007000E|0x800705AA|0x800705AF|memory resources|system resources' -or [datetime]::UtcNow -gt $limit) { throw }
            if (!$said) { $said=$true; Write-LabStage '  the host is short of memory. Waiting to start the guest' }
            Start-Sleep -Seconds 10
        }
    }
}
# Hard power loss of the verified lab guest only, while it is changing settings. No shutdown, no flush.
function Stop-LabPower($Session,$Mode) {
    if ($Mode -cne 'Boot') { $null = Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,$Mode,'',$signer.Thumbprint }
    # Removals take minutes, and with everything on one pass of the loop takes longer as well.
    $most = if ($Mode -ceq 'AdminStrip') { 90000 } elseif ($evidence.Scope -ceq 'BlastOnly') { 20000 } else { 5000 }
    Start-Sleep -Milliseconds (Get-Random -Minimum 300 -Maximum $most)
    Stop-LabTarget
    if ($Mode -ceq 'Boot') {
        foreach ($turn in 1..3) {
            Start-LabPower
            $wait = Get-Random -Minimum 3000 -Maximum 30000
            Start-Sleep -Milliseconds $wait
            Stop-LabTarget
            Write-LabStage "  power cut $turn while Windows was starting, after $([math]::Round($wait/1000,1)) s"
        }
    }
    Remove-PSSession -Session $Session -ErrorAction SilentlyContinue
    Write-LabStage "Power cut during $Mode. Starting the guest. The guest signs in by itself if that is set."
    Start-LabPower
    Resume-LabPower $Mode
}
function Stop-LabTarget {
    $target = Get-VM -Id $VMId
    if ($target.Name -cne $vmName -or $target.State -ne 'Running') { throw 'Unexpected power target' }
    Stop-VM -VM $target -TurnOff -Force -Confirm:$false
    if ((Get-VM -Id $VMId).State -ne 'Off') { throw 'Power cut unverified' }
}
# A real blue screen of the verified lab guest while it is changing settings. Hyper-V sends the signal that broken hardware would send.
function Stop-LabBlue($Session,[string]$Name) {
    $mode = if ([int]$Name.Substring(1) % 2) { 'AdminLoop' } else { 'TweakLoop' }
    $null = Invoke-Command -Session $Session -ArgumentList $tag -ScriptBlock { param($tag) [Microsoft.Win32.Registry]::LocalMachine.CreateSubKey("SOFTWARE\DaDebloater11Lab-$tag\Running",[Microsoft.Win32.RegistryKeyPermissionCheck]::Default,[Microsoft.Win32.RegistryOptions]::Volatile).Dispose() }
    $null = Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,$mode,'',$signer.Thumbprint
    Start-Sleep -Milliseconds (Get-Random -Minimum 300 -Maximum 20000)
    $target = Get-VM -Id $VMId
    if ($target.Name -cne $vmName -or $target.State -ne 'Running') { throw 'Unexpected power target' }
    Debug-VM -VM $target -InjectNonMaskableInterrupt -Force -Confirm:$false
    Write-LabStage "Blue screen during $mode. Waiting for the guest to restart"
    Remove-PSSession -Session $Session -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 12
    $next = Resume-LabPower "Blue$Name"
    # The key is gone only when Windows really started anew.
    $seen = Invoke-Command -Session $next -ArgumentList $tag -ScriptBlock {
        param($tag)
        $last=Get-WinEvent -FilterHashtable @{LogName='System';ProviderName='Microsoft-Windows-Kernel-Power';Id=41} -MaxEvents 1 -ErrorAction SilentlyContinue
        $code=if ($last) { ([xml]$last.ToXml()).Event.EventData.Data | Where-Object Name -eq 'BugcheckCode' | ForEach-Object { $_.'#text' } }
        [pscustomobject]@{ New=(Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag") -and !(Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag\Running"); Code="$code" }
    }
    Add-LabFact "${Name}:Crashed" $seen.New "blue screen code $($seen.Code)"
    $next
}
function Resume-LabPower($Mode) {
    # Windows can open its repair screen instead of starting.
    $limit=[datetime]::UtcNow.AddMinutes(24)
    $note=[datetime]::UtcNow.AddMinutes(4)
    $again=0
    $next=$null
    try {
        while(!$next){
            try { $next = New-PSSession -VMId $VMId -Credential $GuestCredential -ErrorAction Stop }
            catch {
                if([datetime]::UtcNow -gt $limit){ throw }
                if([datetime]::UtcNow -gt $note){
                    # The repair screen waits for a person. Turning the guest off and on again gets past it, the way the owner would.
                    $again++
                    Write-LabStage "  no answer, start $again. Taking a picture of the screen, then starting the guest again"
                    Save-LabScreen "$report-$Mode$(if ($evidence.PowerCuts) { $evidence.PowerCuts })-waiting$again.bmp"
                    if($again -ge 4){ throw 'Guest did not start after four attempts' }
                    $stuck=Get-VM -Id $VMId
                    if($stuck.Name -cne $vmName){ throw 'Unexpected power target' }
                    if($stuck.State -ne 'Off'){ Stop-VM -VM $stuck -TurnOff -Force -Confirm:$false }
                    Start-LabPower
                    $note=[datetime]::UtcNow.AddMinutes(4)
                }
                Start-Sleep -Seconds 5
            }
        }
        $next = Wait-LabDesktop $next
        # A picture of a working desktop shows that the pictures of a stuck one can be trusted.
        if (!(Test-Path "$report-desktop.bmp*")) { Save-LabScreen "$report-desktop.bmp" }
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
    Enable-LabBootLog $Session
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
            Start-LabPower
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
