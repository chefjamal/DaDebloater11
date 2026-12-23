# Offline fixtures. Online lookup and batch validation require separate authorization.
$fixtures = [ordered]@{
    Code='D83D74EA0A886445C3860B73C7D4CA2EE8C346E89540F0419B4E122F9BB8F4DA'
    Telegram='3DF4528EC476A548120BE47B2162107E28AD15401F7D0B758252B640A5973C6C'
}
function Confirm-InstallerFixture($Path,$Digest) {
    $file = Get-Item -LiteralPath $Path
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint -or $file.Length -gt 250MB -or
        (Get-FileHash -LiteralPath $Path).Hash -cne $Digest) { throw 'Fixture mismatch' }
    if ((Get-AuthenticodeSignature -LiteralPath $Path).Status -ne 'Valid') { throw 'Invalid installer signature' }
}

$guestSoftware = {
    param($tag,$mode,$digest,$thumb,$signedOut)
    $ErrorActionPreference='Stop'
    if ($signedOut -and $mode -cnotin 'AdminHard','AdminLoop','AdminRecover') { throw 'Expected a signed-in desktop' }
    $base = "DaDebloater11Lab-$tag"
    $dir = "$env:ProgramFiles\$base"
    $pc = Get-CimInstance Win32_ComputerSystem
    if ($tag -cnotmatch '^[a-f0-9]{32}$' -or $mode -cnotin 'Code','Telegram','Catalog','Batch','Before30','After30','Final30','Crash30','Loop30','Recover30','Network30','Drivers34','TweakApply','TweakCheck','TweakDone','AdminApply','AdminCheck','AdminDone','TweakOnce','AdminOnce','TweakFinal','AdminFinal','TweakBulk','AdminBulk','AdminFeatures',
        'TweakAll','AdminAll','AdminStrip','TweakChaos','AdminChaos','TweakChaosWide','AdminChaosWide','TweakChaosBase','AdminChaosBase','TweakChaosWideBase','AdminChaosWideBase','TweakDay','TweakOpen','TweakUse','AdminUse','TweakMix','AdminMix','TweakMixKeep','AdminMixKeep','TweakChaosEnd','AdminChaosEnd','TweakChaosDone','TweakHarm','AdminHarm','TweakLevel','AdminLevel','TweakIdle','TweakHold','AdminHold','TweakKeep','AdminKeep','TweakHard','AdminHard','TweakLoop','AdminLoop','TweakRecover','AdminRecover','SetupPages','AdminSetup','SetupAsk','AdminHelp','SetupLeave','SetupAfter','AdminSetupEnd','SetupKill','SetupLoop','SetupRecover','AdminServe','SetupUpdate' -or
        $pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or $pc.PartOfDomain -or
        !(Test-Path "HKLM:\SOFTWARE\$base")) { throw 'Unexpected guest' }
    $probe = "$dir\LabProbe.exe"
    $sig = Get-AuthenticodeSignature -LiteralPath $probe
    # The certificate of a lab package lasts a few days. With the clock set wrong on purpose, the fingerprint noted while it was valid decides.
    $print = (Get-FileHash -LiteralPath $probe -Algorithm SHA256).Hash
    $signer = $sig.SignerCertificate
    $expired = $signer -and ((Get-Date) -lt $signer.NotBefore -or (Get-Date) -gt $signer.NotAfter)
    $known = (Get-ItemProperty -LiteralPath "HKLM:\SOFTWARE\$base").ProbePrint
    if (!$signer -or $signer.Thumbprint -ne $thumb -or ($sig.Status -ne 'Valid' -and !($expired -and $known -and $known -ceq $print)) -or ($known -and $known -cne $print)) { throw 'Probe identity changed' }
    if (!$known) { Set-ItemProperty -LiteralPath "HKLM:\SOFTWARE\$base" -Name ProbePrint -Value $print }
    $token = $base
    if ($mode -in 'Catalog','Batch') {
        $app = @(Get-AppxPackage -Name Microsoft.DesktopAppInstaller)
        if ($app.Count -ne 1 -or $app[0].PackageFamilyName -cne 'Microsoft.DesktopAppInstaller_8wekyb3d8bbwe' -or
            $app[0].SignatureKind -notin 'Store','System' -or $app[0].IsDevelopmentMode -or $app[0].Status -ne 'Ok') {
            throw 'Microsoft App Installer unavailable'
        }
        $token = $app[0].PackageFullName
        if ($token -cnotmatch '^Microsoft\.DesktopAppInstaller_\d+\.\d+\.\d+\.\d+_x64__8wekyb3d8bbwe$' -or
            $app[0].InstallLocation -ne "$env:ProgramFiles\WindowsApps\$token" -or
            !(Test-Path "$env:ProgramFiles\WindowsApps\$token\winget.exe")) { throw 'Unexpected WinGet path' }
    } elseif ($mode -in 'Code','Telegram') {
        $dest = "$dir\$mode.exe"
        Copy-Item -LiteralPath "$env:ProgramData\$base\$mode.exe" -Destination $dest
        if ((Get-FileHash -LiteralPath $dest).Hash -cne $digest) { throw 'Guest fixture mismatch' }
    }
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $task = "$base-$mode"
    $action = New-ScheduledTaskAction -Execute $probe -WorkingDirectory $dir -Argument "$mode $($id.User.Value) $token"
    $principal = New-ScheduledTaskPrincipal -UserId $id.Name -LogonType $(if ($signedOut) {'S4U'} else {'Interactive'}) -RunLevel $(if ($mode -clike 'Admin*') {'Highest'} else {'Limited'})
    $minutes = switch ($mode) { 'Catalog' {55} 'Batch' {32} 'Before30' {14} 'After30' {10} 'Crash30' {10} {$_ -like 'Tweak*' -or $_ -like 'Admin*' -or $_ -like 'Setup*'} {90} default {6} }
    $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes $minutes) -AllowStartIfOnBatteries
    if ($mode -in 'Loop30','TweakLoop','AdminLoop','AdminStrip','AdminHelp','SetupLoop','AdminServe') {
        # Left running on purpose. The host cuts power next, so a stale task from the previous cut may remain.
        Get-ScheduledTask -TaskName $task -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
        $activity = "HKCU:\Software\$base\Activity"
        Set-ItemProperty -LiteralPath $activity -Name LoopRounds -Value 0 -Type DWord
        $null = Register-ScheduledTask -TaskName $task -Principal $principal -Action $action -Settings $settings
        Start-ScheduledTask -TaskName $task
        $deadline = [datetime]::UtcNow.AddSeconds($(if ($mode -eq 'SetupLoop') {90} else {45}))
        while ((Get-ItemPropertyValue -LiteralPath $activity -Name LoopRounds) -lt 1) {
            if ([datetime]::UtcNow -gt $deadline) { throw "$mode did not start" }
            Start-Sleep -Milliseconds 200
        }
        return 'Looping'
    }
    if ($mode -eq 'Recover30' -or $mode -clike 'Tweak*' -or $mode -clike 'Admin*' -or $mode -clike 'Setup*') {
        # A power cut can follow seconds after the previous step, so a task that step removed can come back.
        Get-ScheduledTask -TaskName $task -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
    }
    $null = Register-ScheduledTask -TaskName $task -Principal $principal -Action $action -Settings $settings
    try {
        Start-ScheduledTask -TaskName $task
        $deadline = [datetime]::UtcNow.AddMinutes($minutes).AddSeconds(10)
        # Asking the guest every two seconds would show up as CPU load.
        if ($mode -eq 'TweakIdle') { Start-Sleep -Seconds 385 }
        do {
            Start-Sleep -Seconds 2
            $info = Get-ScheduledTaskInfo -TaskName $task
            if ((Get-ScheduledTask -TaskName $task).State -eq 'Ready' -and $info.LastRunTime.Year -gt 2000 -and
                $info.LastTaskResult -ne 267009) {
                if ($mode -in 'Code','Telegram' -and $info.LastTaskResult -eq 7209) { return "$mode-InstalledRemoved" }
                if ($mode -eq 'Batch' -and $info.LastTaskResult -eq 7410) { return 'BothInstalledAndRemoved' }
                if ($mode -eq 'Catalog' -and $info.LastTaskResult -eq 7309) {
                    $key = Get-Item -LiteralPath "HKCU:\Software\$base"
                    foreach ($name in $key.GetValueNames()) {
                        if ($name -cnotmatch '^[A-Za-z0-9._+-]{1,60}$' -or $key.GetValueKind($name) -ne 'DWord') {
                            throw 'Unexpected result'
                        }
                        [pscustomobject]@{Id=$name; ExitCode=$key.GetValue($name)}
                    }
                    return
                }
                if ($mode -in 'Before30','After30','Final30','Crash30','Recover30','Network30','Drivers34' -or $mode -clike 'Tweak*' -or $mode -clike 'Admin*' -or $mode -clike 'Setup*') { return [int]$info.LastTaskResult }
                throw "$mode result $($info.LastTaskResult)"
            }
        } until ([datetime]::UtcNow -gt $deadline)
        throw "$mode timeout"
    } finally { Unregister-ScheduledTask -TaskName $task -Confirm:$false }
}

function Invoke-DriverCheck($VMId,$Session,$Tag,$Thumb,$Evidence) {
    $machine=Get-VM -Id $VMId
    if ($machine.Name -cne 'DaDebloater11-Disposable' -or (Get-VMNetworkAdapter -VM $machine) -or
        (Get-VMSwitch -Name 'Default Switch').Id -ne [guid]'c08cb7b8-9b3c-408e-8e30-5e16a3aeb444') {throw 'Unexpected networking baseline'}
    Invoke-Command -Session $Session -ScriptBlock {
        $policy=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate')
        if ($policy -and ($policy.ValueCount -or $policy.SubKeyCount)) {throw 'Windows Update policy present'}
    }
    $name="Driver-$Tag"
    try {
        Add-VMNetworkAdapter -VM $machine -Name $name -SwitchName 'Default Switch'
        Write-LabStage 'Checking driver offers through Windows Update'
        Start-Sleep -Seconds 20
        $Evidence.Drivers34=[int](Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Drivers34','',$Thumb)
    } finally {
        Get-VMNetworkAdapter -VM $machine | Where-Object Name -ceq $name | Remove-VMNetworkAdapter -Confirm:$false
        if(Get-VMNetworkAdapter -VM $machine){ throw 'Driver adapter removal unverified' }
        $Evidence.Disconnected=$true
        Write-LabStage 'Driver adapter removed'
    }
    $Evidence.Activity30=@(Invoke-Command -Session $Session -ScriptBlock $metrics30 -ArgumentList $Tag | ForEach-Object { [string]$_ })
    Write-LabStage "Driver receipt $($Evidence.Drivers34) · $($Evidence.Activity30 -match '^(DeviceCount|Driver|SearchComplete|ErrorCode)' -join ', ')"
}

function Invoke-BatchCheck($VMId,$Session,$Tag,$Thumb,$Evidence) {
    $machine = Get-VM -Id $VMId
    if ($machine.Name -cne 'DaDebloater11-Disposable' -or (Get-VMNetworkAdapter -VM $machine) -or
        (Get-VMSwitch -Name 'Default Switch').Id -ne [guid]'c08cb7b8-9b3c-408e-8e30-5e16a3aeb444') { throw 'Unexpected networking baseline' }
    $name = "Batch-$Tag"
    try {
        Add-VMNetworkAdapter -VM $machine -Name $name -SwitchName 'Default Switch'
        Write-LabStage 'Installing VS Code and Telegram. Then confirm each uninstall window in the guest, Telegram first.'
        Start-Sleep -Seconds 15
        $Evidence.Batch = [string](Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Batch','',$Thumb)
        Write-LabStage "Batch $($Evidence.Batch)"
    } finally {
        Get-VMNetworkAdapter -VM $machine | Where-Object Name -ceq $name | Remove-VMNetworkAdapter -Confirm:$false
        if (Get-VMNetworkAdapter -VM $machine) { throw 'Network removal unverified' }
        $Evidence.Disconnected = $true
        Write-LabStage 'Adapter removed'
    }
}

function Invoke-CatalogCheck($VMId,$Session,$Tag,$Thumb,$Evidence) {
    $machine = Get-VM -Id $VMId
    if ($machine.Name -cne 'DaDebloater11-Disposable' -or (Get-VMNetworkAdapter -VM $machine) -or
        (Get-VMSwitch -Name 'Default Switch').Id -ne [guid]'c08cb7b8-9b3c-408e-8e30-5e16a3aeb444') {
        throw 'Unexpected networking baseline'
    }
    $name = "Catalog-$Tag"
    try {
        Add-VMNetworkAdapter -VM $machine -Name $name -SwitchName 'Default Switch'
        Write-LabStage 'Temporary adapter attached for WinGet'
        Start-Sleep -Seconds 15
        if ($Evidence.Contains('Activity30')) {
            $Evidence.Network30=Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Network30','',$Thumb
            Write-LabStage "Ping and release checks · receipt $($Evidence.Network30)"
        }
        $Evidence.Catalog = @(Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Catalog','',$Thumb |
            Select-Object Id,ExitCode)
        Write-LabStage "WinGet lookups completed · $($Evidence.Catalog.Count)"
        if ($Evidence.Contains('Batch')) {
            $targets = @($Evidence.Catalog | Where-Object { $_.Id -cin 'Microsoft.VisualStudioCode','Telegram.TelegramDesktop' -and $_.ExitCode -eq 0 })
            if ($targets.Count -ne 2) { throw 'Missing live batch targets' }
            $Evidence.Batch = Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Batch','',$Thumb
            Write-LabStage 'Batch helper finished'
        }
    } finally {
        Get-VMNetworkAdapter -VM $machine | Where-Object Name -ceq $name | Remove-VMNetworkAdapter -Confirm:$false
        if (Get-VMNetworkAdapter -VM $machine) { throw 'Network removal unverified' }
        Write-LabStage 'Adapter removed'
    }
}
