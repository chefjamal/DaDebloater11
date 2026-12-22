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
        if($name -cmatch '^((Before|Immediate|Reboot)(CpuTenths|MiB|Count)|Step|Action|Skipped[0-9]{1,2}|NoEffect[0-9]{1,2}|SettingsVerified|Checking|Unavailable|Light|Medium|Heavy|Eligible|Applied|Removed|RemovedCount|StayedRemoved|Power(RoundTrip|Switched|Persisted|Restored)|Ultimate(Eligible|Created)|Rules(Applied|Persisted|SignOut|Restored)|SettingsMatched|SignOutClean|Kill(Rounds|Pending|Partial|sClean)|Cut(Count|Pending|Partial|sClean)|Startup(Seeded|RoundTrip|Disabled|ControlRan|Blocked|Restored)|RemovalFailed|Persistence|Drift|AppRestored|RestoreUnavailable|SettingsRestored|Cleared|StartCleanup|HistoryPersisted|HistoryCleared|DeviceCount|DriverOffers|DriverRows|SearchComplete|ErrorCode|Cloudflare|Local|Google|LatestMinor)$' -and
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
