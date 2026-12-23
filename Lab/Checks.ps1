function Confirm-LabBootSecurity($firmware,$security) {
    if ($firmware.SecureBoot -ne 'On' -or $security.TpmEnabled -ne $true) {
        throw 'Secure Boot and virtual TPM must be enabled'
    }
}

function Confirm-LabMachine($machine,[guid]$id,$adapters,$disks,[switch]$ChildDisk,[string]$Name='DaDebloater11-Disposable') {
    if ($id -eq [guid]::Empty -or $machine.Id -ne $id -or $Name -cnotin 'DaDebloater11-Disposable','DaDebloater11-Home','DaDebloater11-Second','DaDebloater11-Third','DaDebloater11-Fourth' -or $machine.Name -cne $Name -or
        $machine.Generation -ne 2 -or $machine.State -ne 'Running' -or
        $machine.CheckpointType -ne 'ProductionOnly' -or $machine.AutomaticCheckpointsEnabled) {
        throw 'Expected a running, explicitly named Generation 2 disposable VM with production-only manual checkpoints'
    }
    $pattern = if ($ChildDisk) { '^[A-Za-z]:\\.+\.avhdx$' } else { '^[A-Za-z]:\\.+\.vhdx$' }
    if (@($adapters).Count -ne 0 -or @($disks).Count -ne 1 -or
        $disks[0].Path -notmatch $pattern -or $disks[0].SupportPersistentReservations) {
        throw 'Guest must have no network adapters and a single local unshared VHDX'
    }
}

function Confirm-LabParent($vm,$snapshots,[guid]$approved,$report,$disk,$backing,[switch]$Intermediate) {
    $pattern = if ($Intermediate) { '^[A-Za-z]:\\.+\.avhdx$' } else { '^[A-Za-z]:\\.+\.vhdx$' }
    if ($approved -eq [guid]::Empty -or @($snapshots).Count -ne 1 -or
        $vm.ParentSnapshotId -ne $approved -or $snapshots[0].Id -ne $approved -or
        $snapshots[0].VMId -ne $vm.Id -or $report.Checkpoint -ne $approved.ToString() -or
        $report.Run -cnotmatch '^[0-9a-f]{32}$' -or $snapshots[0].Name -cne "DaDebloater11-$($report.Run)" -or
        $report.Rollback -cne 'BaselineVerified' -or $report.Outcome -cnotin 'DesktopCycleVerified','Incomplete' -or
        $disk.VhdType -ne 'Differencing' -or $backing -notmatch $pattern -or
        $disk.ParentPath -ne $backing) { throw 'Unverified checkpoint parent' }
}

function Confirm-LabProbe([string]$path,[string]$digest) {
    if ($digest -cnotmatch '^[a-fA-F0-9]{64}$' -or $path -notmatch '^[A-Za-z]:\\.+\\LabProbe\.zip$') {
        throw 'Expected a pinned lab probe'
    }
    $item = Get-Item -LiteralPath $path
    if ($item.Length -gt 4MB -or $item.Attributes -band [IO.FileAttributes]::ReparsePoint -or
        (Get-FileHash -LiteralPath $path).Hash -ne $digest) { throw 'Lab probe digest mismatch' }
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $files = @('LabProbe.exe','LabProbe.dll','LabProbe.deps.json','LabProbe.runtimeconfig.json')
        if ($zip.Entries.Count -ne 4 -or (Compare-Object $files $zip.Entries.FullName -CaseSensitive) -or
            ($zip.Entries | Where-Object { $_.Length -gt 4MB -or !$_.Length })) { throw 'Invalid probe contents' }
    } finally { $zip.Dispose() }
}

function Get-LabRevision([string]$version) {
    if ($version -notmatch '^\d+\.\d+\.\d+\.0$') { throw 'Expected base revision zero' }
    $version -replace '\.0$','.1'
}

function Confirm-LabPair($base,$next) {
    if ($base.Thumbprint -notmatch '^[a-fA-F0-9]{40}$' -or $base.Thumbprint -ne $next.Thumbprint -or
        $next.Version -cne (Get-LabRevision $base.Version)) { throw 'Upgrade identity mismatch' }
}

function Confirm-LabPackage([string]$path,[string]$digest,[switch]$Revision) {
    if ($digest -notmatch '^[a-fA-F0-9]{64}$' -or $path -notmatch '^[A-Za-z]:\\.+-Lab\.msix$') {
        throw 'Expected an absolute local lab MSIX path and a pinned SHA-256 digest'
    }
    $item = Get-Item -LiteralPath $path
    if ($item.Length -gt 64MB -or $item.Attributes -band [IO.FileAttributes]::ReparsePoint -or
        (Get-FileHash -LiteralPath $path).Hash -ne $digest) { throw 'Lab artifact mismatch' }
    $cert = (Get-AuthenticodeSignature -LiteralPath $path).SignerCertificate
    if (!$cert -or $cert.Subject -cnotmatch '^CN=DaDebloater11 Lab [0-9a-f-]{36}$' -or
        $cert.Subject -cne $cert.Issuer -or $cert.NotAfter -le (Get-Date) -or $cert.NotBefore -gt (Get-Date)) {
        throw 'Expected a current disposable lab signer'
    }
    Confirm-PackageSignature $path $cert.Thumbprint
    $archive = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $manifest = $archive.GetEntry('AppxManifest.xml')
        if (!$manifest -or $manifest.Length -gt 64KB) { throw 'Invalid lab manifest' }
        $xml = [xml]::new()
        $xml.XmlResolver = $null
        $xml.Load($manifest.Open())
        $identity = $xml.Package.Identity
        $template = [xml](Get-Content -LiteralPath "$PSScriptRoot/../Release/AppxManifest.xml" -Raw)
        $expected = $template.Package.Identity.Version
        if ($Revision) { $expected = Get-LabRevision $expected }
        if ($identity.Name -cne 'DaDebloater11.Lab' -or $identity.Publisher -cne $cert.Subject -or
            $identity.Version -cne $expected -or $xml.Package.Applications.Application.Id -cne 'Desktop' -or
            $identity.ProcessorArchitecture -cne 'x64' -or $xml.Package.Applications.ChildNodes.Count -ne 1 -or
            $xml.Package.Applications.Application.Executable -cne 'DaDebloater11.exe' -or
            $xml.Package.Capabilities.ChildNodes.Count -ne 1 -or $xml.Package.Capabilities.Capability.Name -cne 'runFullTrust') {
            throw 'Unexpected lab package identity or capability'
        }
        return [pscustomobject]@{ Thumbprint=$cert.Thumbprint; Version=$identity.Version }
    } finally { $archive.Dispose() }
}

# Runs inside the guest through PowerShell Direct. Never invoke the guest tests on the host.
$guestCheck = {
    param($thumb,$tag,$verifyExport)
    $ErrorActionPreference='Stop'
    $os = Get-CimInstance Win32_OperatingSystem
    $pc = Get-CimInstance Win32_ComputerSystem
    $principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if ((Get-LocalUser -SID $principal.Identity.User).PrincipalSource -ne 'Local') { throw 'Expected local guest identity' }
    if ($pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or $pc.PartOfDomain -or
        $os.ProductType -ne 1 -or $os.BuildNumber -notin '26100','26200','26300','28000' -or
        $env:PROCESSOR_ARCHITECTURE -ne 'AMD64' -or !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Expected an isolated Windows 11 x64 Hyper-V guest with a local lab administrator'
    }
    if (!(Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.WindowsDesktop.App" -Directory -Filter '10.0.*')) {
        throw 'Missing .NET 10 Desktop runtime'
    }
    if (($verifyExport -and (Get-ChildItem -LiteralPath $env:USERPROFILE -Filter 'DaDebloater11-report-*.json' -Force)) -or
        (Get-ScheduledTask | Where-Object TaskName -like 'DaDebloater11Lab-*') -or
        (Test-Path "$env:ProgramFiles\DaDebloater11Lab-$tag") -or
        (Test-Path "$env:LOCALAPPDATA\DaDebloater11Lab-$tag") -or
        (Test-Path "HKCU:\Software\DaDebloater11Lab-$tag") -or
        (Get-AppxPackage -AllUsers -Name 'DaDebloater11.*') -or
        (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb") -or
        (Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag") -or
        (Test-Path "$env:ProgramData\DaDebloater11Lab-$tag") -or
        (Test-Path 'HKLM:\SOFTWARE\DaDebloater11') -or (Test-Path "$env:ProgramFiles\DaDebloater11")) {
        throw 'Guest baseline is not clean'
    }
    [string]$os.Version
}

$guestExercise = {
    param($thumb,$tag,$hash,$version,$upgradeHash,$probeHash,$verifyExport,$verifyPreferences,$verifyGaming,$release30=$false)
    $ErrorActionPreference='Stop'
    $pc = Get-CimInstance Win32_ComputerSystem
    if ($pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or $pc.PartOfDomain -or
        $tag -notmatch '^[a-f0-9]{32}$' -or $hash -notmatch '^[a-f0-9]{64}$') { throw 'Guest identity check failed' }
    $folder = "$env:ProgramData\DaDebloater11Lab-$tag"
    $msix = Join-Path $folder 'test.msix'
    if ((Get-FileHash -LiteralPath $msix).Hash -ne $hash) { throw 'Transferred package mismatch' }
    $cert = (Get-AuthenticodeSignature -LiteralPath $msix).SignerCertificate
    if (!$cert -or $cert.Thumbprint -ne $thumb) { throw 'Signer mismatch' }
    # Trust only the single public test leaf in this disposable guest, never a root.
    $store = [Security.Cryptography.X509Certificates.X509Store]::new('TrustedPeople','LocalMachine')
    try { $store.Open('ReadWrite'); $store.Add($cert) } finally { $store.Close() }
    if ((Get-AuthenticodeSignature -LiteralPath $msix).Status -ne 'Valid') { throw 'Guest signature verification failed' }
    $marker = "HKLM:\SOFTWARE\DaDebloater11Lab-$tag"
    $null = New-Item -Path $marker -ErrorAction Stop
    $null = New-ItemProperty -LiteralPath $marker -Name Digest -Value $hash -PropertyType String
    if ((Get-ItemPropertyValue -LiteralPath $marker -Name Digest) -ne $hash) { throw 'Privileged marker verification failed' }
    if ($probeHash) {
        $archive = Join-Path $folder 'LabProbe.zip'
        if (!$upgradeHash -or $probeHash -notmatch '^[0-9a-f]{64}$' -or
            (Get-FileHash -LiteralPath $archive).Hash -ne $probeHash) { throw 'Guest probe digest mismatch' }
        $probeDir = (New-Item -ItemType Directory -Path "$env:ProgramFiles\DaDebloater11Lab-$tag").FullName
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($archive)
        try {
            foreach ($name in 'LabProbe.exe','LabProbe.dll','LabProbe.deps.json','LabProbe.runtimeconfig.json') {
                $entry = $zip.GetEntry($name)
                if (!$entry -or $entry.Length -gt 4MB) { throw 'Invalid probe entry' }
                $dest = Join-Path $probeDir $name
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest)
                if ($name -match '\.(exe|dll)$') {
                    $sig = Get-AuthenticodeSignature -LiteralPath $dest
                    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $thumb) {
                        throw 'Unexpected probe signer'
                    }
                }
            }
        } finally { $zip.Dispose() }
    }
    function Invoke-UiProbe($package,$phase) {
        $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
        $full = $package.PackageFullName
        if ($full -cnotmatch '^DaDebloater11\.Lab_[0-9]+\.[0-9]+\.[0-9]+\.[01]_x64__[a-z0-9]{13}$') {
            throw 'Unexpected activation target'
        }
        $task = "DaDebloater11Lab-$tag-$phase"
        $arguments = "$full $($identity.User.Value)"
        if ($verifyExport -and $phase -eq 'Initial') { $arguments += " $tag" }
        $checkSettings = $verifyPreferences -and $phase -eq 'Portable'
        if ($checkSettings -and $verifyGaming) { $arguments += ' gaming' }
        elseif ($checkSettings) { $arguments += ' preferences' }
        $action = New-ScheduledTaskAction -Execute "$probeDir\LabProbe.exe" -WorkingDirectory $probeDir -Argument $arguments
        $principal = New-ScheduledTaskPrincipal -UserId $identity.Name -LogonType Interactive -RunLevel Limited
        $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes 4) -AllowStartIfOnBatteries
        $null = Register-ScheduledTask -TaskName $task -Action $action -Principal $principal -Settings $settings
        try {
            Start-ScheduledTask -TaskName $task
            $deadline = [datetime]::UtcNow.AddSeconds(255)
            do {
                Start-Sleep -Seconds 1
                $info = Get-ScheduledTaskInfo -TaskName $task
                $state = (Get-ScheduledTask -TaskName $task).State
                if ($state -eq 'Ready' -and $info.LastRunTime.Year -gt 2000 -and $info.LastTaskResult -ne 267009) {
                    $success = if ($checkSettings -and $verifyGaming) { 7111 } elseif ($checkSettings) { 7109 } else { 7100 }
                    # The page came, but only after this many seconds.
                    if ($success -eq 7100 -and $info.LastTaskResult -ge 7220 -and $info.LastTaskResult -le 7320) { "Slow:$phase $($info.LastTaskResult - 7200) s" }
                    elseif ($info.LastTaskResult -ne $success) {
                        # What Windows itself recorded about a crash, before the rollback removes it.
                        $alive = @(Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue).Count
                        Start-Sleep -Seconds 4
                        $crash = @(Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=(Get-Date).AddMinutes(-6)} -ErrorAction SilentlyContinue |
                            Where-Object { $_.ProviderName -in '.NET Runtime','Application Error','Application Hang' -and $_.Message -match 'DaDebloater11|LabProbe' } |
                            Select-Object -First 3 | ForEach-Object { $text = $_.Message -replace '\s+',' '; "[$($_.ProviderName)] " + $text.Substring(0,[Math]::Min(1400,$text.Length)) })
                        throw "$phase lab probe result $($info.LastTaskResult), app still running: $alive. $($crash -join ' || ')"
                    }
                    if (Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue) { throw 'Unexpected active desktop' }
                    if ($checkSettings -and $verifyGaming) { 'ProfilesRestoredAndSamplesVerified' }
                    if ($checkSettings) { return 'TenRestoredAndInstallCanceled' }
                    return $phase
                }
            } until ([datetime]::UtcNow -ge $deadline)
            throw "$phase interactive launch timeout"
        } finally {
            Unregister-ScheduledTask -TaskName $task -Confirm:$false
        }
    }
    function Confirm-Launch($package,$phase) {
        $exe = Join-Path $package.InstallLocation 'DaDebloater11.exe'
        if (Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue) { throw 'Unexpected running instance' }
        if ($probeHash) {
            if ($phase -eq 'Initial') {
                foreach ($dll in 'Core.dll','Windows.dll','WinRT.Runtime.dll','Microsoft.Windows.SDK.NET.dll') {
                    $source=Join-Path $package.InstallLocation $dll
                    $target=Join-Path $probeDir $dll
                    Copy-Item -LiteralPath $source -Destination $target
                    if ((Get-FileHash $target).Hash -ne (Get-FileHash $source).Hash) { throw 'Probe dependency mismatch' }
                }
            }
            Invoke-UiProbe $package $phase
            if (($verifyPreferences -or $release30) -and $phase -eq 'Initial') {
                $portable = (New-Item -ItemType Directory -Path "$probeDir\Portable").FullName
                foreach ($name in 'DaDebloater11.exe','DaDebloater11.dll','Core.dll','Windows.dll','WinRT.Runtime.dll',
                    'Microsoft.Windows.SDK.NET.dll','DaDebloater11.deps.json','DaDebloater11.runtimeconfig.json') {
                    $sourceFile = Join-Path $package.InstallLocation $name
                    $outputFile = Join-Path $portable $name
                    Copy-Item -LiteralPath $sourceFile -Destination $outputFile
                    if ((Get-FileHash -LiteralPath $sourceFile).Hash -ne (Get-FileHash -LiteralPath $outputFile).Hash) {
                        throw 'Portable file mismatch'
                    }
                }
                if ($verifyPreferences) { Invoke-UiProbe $package 'Portable' }
            }
            return
        }
        do {
            $answer = ([string](Read-Host "$phase - In VM Start open DaDebloater11 TEST ONLY. Change pages. Leave it open. Type OPEN here if responsive or STOP to abort")).Trim()
            if ($answer -eq 'STOP') { throw 'Operator did not confirm interactive UI' }
            if ($answer -ne 'OPEN') { Write-Host 'Please type OPEN or STOP, then press Enter.' }
        } until ($answer -eq 'OPEN')
        $running = @(Get-CimInstance Win32_Process -Filter "Name='DaDebloater11.exe'")
        if ($running.Count -ne 1 -or $running[0].ExecutablePath -ne $exe -or $running[0].SessionId -le 0) {
            throw 'Unexpected interactive executable or session'
        }
        $owner = Invoke-CimMethod -InputObject $running[0] -MethodName GetOwnerSid
        if ($owner.ReturnValue -ne 0 -or $owner.Sid -ne [Security.Principal.WindowsIdentity]::GetCurrent().User.Value) {
            throw 'Wrong interactive account'
        }
        do {
            $answer = Read-Host "$phase verified. Close the app in the VM, then press Enter here (STOP to abort)"
            if ($answer -eq 'STOP') { throw 'Operator aborted before close verification' }
        } while (Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue)
    }
    function Get-ReportDigest {
        $reports = @(Get-ChildItem -LiteralPath $env:USERPROFILE -Filter 'DaDebloater11-report-*.json' -Force)
        if ($reports.Count -ne 1 -or $reports[0].Name -cnotmatch '^DaDebloater11-report-[0-9]{8}-[0-9]{6}-[a-f0-9]{32}\.json$') {
            throw 'Expected one new profile report'
        }
        $item = $reports[0]
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint -or $item.Length -le 0 -or $item.Length -gt 4MB) {
            throw 'Unexpected guest export'
        }
        $item.Name + (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
    }
    $originalHashes = @{}
    $phases = if ($upgradeHash) { 'Initial','Upgrade','Recovery' } else { 'Install','Reinstall' }
    foreach ($phase in $phases) {
        $source = $msix
        $expected = $version
        $digest = $hash
        if ($phase -eq 'Upgrade') {
            $source = Join-Path $folder 'revision.msix'
            $expected = $version -replace '\.0$','.1'
            $digest = $upgradeHash
            if ((Get-AppxPackage -Name 'DaDebloater11.Lab').PackageFullName -cne $original) {
                throw 'Original registration changed before upgrade'
            }
        }
        if ((Get-FileHash -LiteralPath $source).Hash -ne $digest) { throw 'Retained payload mismatch' }
        $signature = Get-AuthenticodeSignature -LiteralPath $source
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $thumb) {
            throw 'Unexpected deployment signer'
        }
        Add-AppxPackage -Path $source -ErrorAction Stop
        $app = @(Get-AppxPackage -Name 'DaDebloater11.Lab')
        if ($app.Count -ne 1 -or $app[0].Version.ToString() -ne $expected -or $app[0].Status -ne 'Ok' -or
            $app[0].Publisher -cne $cert.Subject) { throw 'Unexpected registration' }
        foreach ($file in 'DaDebloater11.exe','DaDebloater11.dll','Windows.dll','Core.dll') {
            $installed = Get-Item -LiteralPath (Join-Path $app[0].InstallLocation $file)
            $sig = Get-AuthenticodeSignature -LiteralPath $installed.FullName
            if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $thumb) { throw 'Unexpected installed binary' }
            if ($installed.VersionInfo.FileVersion -ne $expected) { throw "Wrong installed version for $file" }
            $actual = (Get-FileHash -LiteralPath $installed.FullName).Hash
            if ($phase -in 'Initial','Install') { $originalHashes[$file] = $actual }
            elseif ($phase -eq 'Upgrade') {
                if ($actual -eq $originalHashes[$file]) { throw "Unchanged upgrade binary $file" }
            } elseif ($actual -ne $originalHashes[$file]) { throw "Changed recovered binary $file" }
        }
        if ($phase -eq 'Initial') {
            $original = $app[0].PackageFullName
            $family = $app[0].PackageFamilyName
        }
        if ($upgradeHash) {
            if ($app[0].PackageFamilyName -cne $family -or
                ($phase -eq 'Recovery' -and $app[0].PackageFullName -cne $original)) { throw 'Package identity drift' }
            Confirm-Launch $app[0] $phase
            if ($verifyExport) {
                if ($phase -eq 'Initial') {
                    $exportDigest = Get-ReportDigest
                    'Exported'
                } else {
                    if ((Get-ReportDigest) -ne $exportDigest) { throw 'Export changed across deployment' }
                    "After$phase"
                }
            }
        }
        if ($phase -in 'Install','Upgrade') {
            Remove-AppxPackage -Package $app[0].PackageFullName -ErrorAction Stop
            if (Get-AppxPackage -Name 'DaDebloater11.Lab') { throw 'Registration survived uninstall' }
            if ($verifyExport) {
                if ((Get-ReportDigest) -ne $exportDigest) { throw 'Export changed on uninstall' }
                'AfterRemoval'
            }
        }
    }
    # Leave the recovered installation and both markers for the separate VM rollback check.
    if ($upgradeHash) { 'RegisteredUpgradedRemovedRecovered' } else { 'RegisteredRemovedRegistered' }
}
