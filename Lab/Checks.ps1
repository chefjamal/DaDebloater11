function Confirm-LabBootSecurity($firmware,$security) {
    if ($firmware.SecureBoot -ne 'On' -or $security.TpmEnabled -ne $true) {
        throw 'Secure Boot and virtual TPM must be enabled'
    }
}

function Confirm-LabMachine($machine,[guid]$id,$adapters,$disks) {
    if ($id -eq [guid]::Empty -or $machine.Id -ne $id -or $machine.Name -cne 'DaDebloater11-Disposable' -or
        $machine.Generation -ne 2 -or $machine.State -ne 'Running' -or
        $machine.CheckpointType -ne 'ProductionOnly' -or $machine.AutomaticCheckpointsEnabled) {
        throw 'Expected a running, explicitly named Generation 2 disposable VM with production-only manual checkpoints'
    }
    if (@($adapters).Count -ne 0 -or @($disks).Count -ne 1 -or
        $disks[0].Path -notmatch '^[A-Za-z]:\\.+\.vhdx$' -or $disks[0].SupportPersistentReservations) {
        throw 'Guest must have no network adapters and a single local unshared VHDX'
    }
}

function Confirm-LabPackage([string]$path,[string]$digest) {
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
        if ($identity.Name -cne 'DaDebloater11.Lab' -or $identity.Publisher -cne $cert.Subject -or
            $identity.Version -cne $template.Package.Identity.Version -or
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
    param($thumb,$tag)
    $ErrorActionPreference='Stop'
    $os = Get-CimInstance Win32_OperatingSystem
    $pc = Get-CimInstance Win32_ComputerSystem
    $principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if ($pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or $pc.PartOfDomain -or
        $os.ProductType -ne 1 -or $os.BuildNumber -notin '26100','26200','26300','28000' -or
        $env:PROCESSOR_ARCHITECTURE -ne 'AMD64' -or !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Expected an isolated Windows 11 x64 Hyper-V guest with a local lab administrator'
    }
    if (!(Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.WindowsDesktop.App" -Directory -Filter '10.0.*')) {
        throw 'Missing .NET 10 Desktop runtime'
    }
    if ((Get-AppxPackage -AllUsers -Name 'DaDebloater11.*') -or
        (Test-Path "Cert:\LocalMachine\TrustedPeople\$thumb") -or
        (Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag") -or
        (Test-Path "$env:ProgramData\DaDebloater11Lab-$tag") -or
        (Test-Path 'HKLM:\SOFTWARE\DaDebloater11') -or (Test-Path "$env:ProgramFiles\DaDebloater11")) {
        throw 'Guest baseline is not clean'
    }
    [string]$os.Version
}

$guestExercise = {
    param($thumb,$tag,$hash,$version)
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
    foreach ($cycle in 1,2) {
        Add-AppxPackage -Path $msix -ErrorAction Stop
        $app = @(Get-AppxPackage -Name 'DaDebloater11.Lab')
        if ($app.Count -ne 1 -or $app[0].Version.ToString() -ne $version -or $app[0].Status -ne 'Ok' -or
            $app[0].Publisher -cne $cert.Subject) { throw 'Unexpected registration' }
        foreach ($file in 'DaDebloater11.exe','DaDebloater11.dll','Windows.dll','Core.dll') {
            $sig = Get-AuthenticodeSignature -LiteralPath (Join-Path $app[0].InstallLocation $file)
            if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $thumb) { throw 'Unexpected installed binary' }
        }
        if ($cycle -eq 1) {
            Remove-AppxPackage -Package $app[0].PackageFullName -ErrorAction Stop
            if (Get-AppxPackage -Name 'DaDebloater11.Lab') { throw 'Registration survived uninstall' }
        }
    }
    # Leave the second installation and both markers in place for the rollback check.
    'RegisteredRemovedRegistered'
}
