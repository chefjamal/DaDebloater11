# Fixed fixtures only. Do not fetch anything during a lab run.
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
    param($tag,$mode,$digest,$thumb)
    $ErrorActionPreference='Stop'
    $base = "DaDebloater11Lab-$tag"
    $dir = "$env:ProgramFiles\$base"
    $pc = Get-CimInstance Win32_ComputerSystem
    if ($tag -cnotmatch '^[a-f0-9]{32}$' -or $mode -cnotin 'Code','Telegram','Catalog' -or
        $pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or $pc.PartOfDomain -or
        !(Test-Path "HKLM:\SOFTWARE\$base")) { throw 'Unexpected guest' }
    $probe = "$dir\LabProbe.exe"
    $sig = Get-AuthenticodeSignature -LiteralPath $probe
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $thumb) { throw 'Probe identity changed' }
    $token = $base
    if ($mode -eq 'Catalog') {
        $app = @(Get-AppxPackage -Name Microsoft.DesktopAppInstaller)
        if ($app.Count -ne 1 -or $app[0].PackageFamilyName -cne 'Microsoft.DesktopAppInstaller_8wekyb3d8bbwe' -or
            $app[0].SignatureKind -notin 'Store','System' -or $app[0].IsDevelopmentMode -or $app[0].Status -ne 'Ok') {
            throw 'Microsoft App Installer unavailable'
        }
        $token = $app[0].PackageFullName
        if ($token -cnotmatch '^Microsoft\.DesktopAppInstaller_\d+\.\d+\.\d+\.\d+_x64__8wekyb3d8bbwe$' -or
            $app[0].InstallLocation -ne "$env:ProgramFiles\WindowsApps\$token" -or
            !(Test-Path "$env:ProgramFiles\WindowsApps\$token\winget.exe")) { throw 'Unexpected WinGet path' }
    } else {
        $dest = "$dir\$mode.exe"
        Copy-Item -LiteralPath "$env:ProgramData\$base\$mode.exe" -Destination $dest
        if ((Get-FileHash -LiteralPath $dest).Hash -cne $digest) { throw 'Guest fixture mismatch' }
    }
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $task = "$base-$mode"
    $action = New-ScheduledTaskAction -Execute $probe -WorkingDirectory $dir -Argument "$mode $($id.User.Value) $token"
    $principal = New-ScheduledTaskPrincipal -UserId $id.Name -LogonType Interactive -RunLevel Limited
    $minutes = if ($mode -eq 'Catalog') { 19 } else { 6 }
    $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes $minutes) -AllowStartIfOnBatteries
    $null = Register-ScheduledTask -TaskName $task -Principal $principal -Action $action -Settings $settings
    try {
        Start-ScheduledTask -TaskName $task
        $deadline = [datetime]::UtcNow.AddMinutes($minutes).AddSeconds(10)
        do {
            Start-Sleep -Seconds 2
            $info = Get-ScheduledTaskInfo -TaskName $task
            if ((Get-ScheduledTask -TaskName $task).State -eq 'Ready' -and $info.LastRunTime.Year -gt 2000 -and
                $info.LastTaskResult -ne 267009) {
                if ($mode -ne 'Catalog' -and $info.LastTaskResult -eq 7209) { return "$mode-InstalledRemoved" }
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
                throw "$mode result $($info.LastTaskResult)"
            }
        } until ([datetime]::UtcNow -gt $deadline)
        throw "$mode timeout"
    } finally { Unregister-ScheduledTask -TaskName $task -Confirm:$false }
}

function Invoke-CatalogCheck($VMId,$Session,$Tag,$Thumb) {
    $machine = Get-VM -Id $VMId
    if ($machine.Name -cne 'DaDebloater11-Disposable' -or (Get-VMNetworkAdapter -VM $machine) -or
        (Get-VMSwitch -Name 'Default Switch').Id -ne [guid]'c08cb7b8-9b3c-408e-8e30-5e16a3aeb444') {
        throw 'Unexpected networking baseline'
    }
    $name = "Catalog-$Tag"
    try {
        Add-VMNetworkAdapter -VM $machine -Name $name -SwitchName 'Default Switch'
        Start-Sleep -Seconds 15
        Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $Tag,'Catalog','',$Thumb
    } finally {
        Get-VMNetworkAdapter -VM $machine | Where-Object Name -ceq $name | Remove-VMNetworkAdapter -Confirm:$false
        if (Get-VMNetworkAdapter -VM $machine) { throw 'Network removal unverified' }
    }
}
