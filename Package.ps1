#requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('Unsigned','Lab','Production')][string]$Mode='Unsigned',
    [string]$Thumbprint,
    [uri]$TimestampUrl,
    [switch]$LabUpgrade,
    [switch]$LabAutomation
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Push-Location $PSScriptRoot
$certificate = $null
try {
    if ($LabAutomation -and !$LabUpgrade) { throw 'Automation requires LabUpgrade' }
    if ($LabUpgrade -and $Mode -ne 'Lab') { throw 'Upgrade fixture requires Lab mode' }
    . ./Release/Tools.ps1
    $version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
    $manifest = [xml](Get-Content Release/AppxManifest.xml -Raw)
    if ($version -notmatch '^\d+\.\d+\.\d+(-preview)?$' -or
        $manifest.Package.Identity.Version -ne ($version.Split('-')[0]+'.0')) { throw 'Version disagreement' }
    if ($Mode -eq 'Production') {
        if ($Thumbprint -notmatch '^[a-fA-F0-9]{40}$' -or !$TimestampUrl -or $TimestampUrl.Scheme -ne 'https' -or $TimestampUrl.UserInfo) {
            throw 'Supply a CurrentUser signing certificate thumbprint and an HTTPS RFC 3161 timestamp service'
        }
        $certificate = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object Thumbprint -eq $Thumbprint
        if (!$certificate -or !$certificate.HasPrivateKey -or !$certificate.Verify() -or $certificate.Subject -eq $certificate.Issuer) {
            throw 'Trusted signing identity unavailable'
        }
    }
    $artifacts = [IO.Directory]::CreateDirectory((Join-Path $PWD 'artifacts')).FullName
    if ((Get-Item -LiteralPath $artifacts).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected artifacts directory' }
    $bin = Get-PackagingTools
    $signTool = Join-Path $bin signtool.exe
    $makeAppx = Join-Path $bin makeappx.exe
    $label = "DaDebloater11-$version-x64-$Mode"
    # Machine changes exist only in test VM builds. A public package with that marker must never leave this script.
    $code = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes("$PWD/Windows/bin/Release/net10.0-windows10.0.19041.0/Windows.dll"))
    if ($code.Contains('DaDebloater11InstalledAdmin')) { throw 'This build belongs to the installer' }
    $marked = $code.Contains('DaDebloater11LabAdmin')
    if ($marked -ne ($Mode -eq 'Lab')) { throw $(if ($marked) { 'This build carries test VM administrator access' } else { 'Build Release with -p:LabAdmin=true for the lab package' }) }
    $root = (New-Item -ItemType Directory -Path (Join-Path $artifacts ($label+'-'+[guid]::NewGuid().ToString('N').Substring(0,8)))).FullName
    $out = Join-Path $root 'Desktop'
    $stage = Join-Path $root 'Layout'
    $null = New-Item -ItemType Directory -Path $out,$stage
    $publish = Join-Path $root 'Publish'
    dotnet publish Desktop -m:1 -c Release --no-restore --no-build -o $publish
    if ($LASTEXITCODE) { throw 'Release publish failed' }
    $files = @('DaDebloater11.exe','DaDebloater11.dll','DaDebloater11.deps.json','DaDebloater11.runtimeconfig.json','Core.dll','Windows.dll','Microsoft.Windows.SDK.NET.dll','WinRT.Runtime.dll')
    $owned = @('DaDebloater11.exe','DaDebloater11.dll','Core.dll','Windows.dll')
    $runtimeHashes = @{
        'Microsoft.Windows.SDK.NET.dll'='0EC371D93798852E36461C8ADDDBEADCE0F963A04752F0B64E54FE19C1C834A7'
        'WinRT.Runtime.dll'='BCF3A14E8712A90837FC5C0D8C8A24696AF2BD7F74E9767597EC81EDEDFB23DB'
    }
    $deps = Get-Content "$publish/DaDebloater11.deps.json" -Raw | ConvertFrom-Json
    $libraries = @("DaDebloater11/$version","Core/$version","Windows/$version",'runtimepack.Microsoft.Windows.SDK.NET.Ref/10.0.19041.57')
    if (Compare-Object -CaseSensitive $libraries $deps.libraries.PSObject.Properties.Name) { throw 'Unexpected release dependencies or stale restore' }
    $runtime = Get-Content "$publish/DaDebloater11.runtimeconfig.json" -Raw | ConvertFrom-Json
    if ($runtime.runtimeOptions.configProperties.'System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization' -ne $false) { throw 'Unsafe runtime configuration' }
    foreach ($name in $files) {
        $item = Get-Item -LiteralPath (Join-Path $publish $name)
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected publish entry' }
        if ($runtimeHashes.ContainsKey($name) -and (Get-FileHash -LiteralPath $item.FullName).Hash -ne $runtimeHashes[$name]) {
            throw "Unexpected SDK component $name"
        }
        if ($name -in $owned -and $item.VersionInfo.FileVersion -ne $manifest.Package.Identity.Version) { throw "Stale file $name" }
        Copy-Item -LiteralPath $item.FullName -Destination $out
    }
    if ($Mode -eq 'Lab') {
        $manifest.Package.Identity.Name = 'DaDebloater11.Lab'
        $manifest.Package.Properties.DisplayName = 'DaDebloater11 TEST ONLY'
        $manifest.Package.Applications.Application.VisualElements.DisplayName = 'DaDebloater11 TEST ONLY'
        $certificate = New-SelfSignedCertificate -Subject "CN=DaDebloater11 Lab $([guid]::NewGuid())" -Type CodeSigningCert -KeyExportPolicy NonExportable -HashAlgorithm SHA256 -KeyLength 3072 -NotAfter (Get-Date).AddDays(2) -CertStoreLocation Cert:\CurrentUser\My
    }
    if ($certificate) {
        $manifest.Package.Identity.Publisher = $certificate.Subject
        foreach ($name in $owned) { Set-PublisherSignature (Join-Path $out $name) }
    }
    $zip = Join-Path $root "$label.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($out,$zip)
    Confirm-Contents $zip $out $files
    foreach ($name in $files) { Copy-Item -LiteralPath (Join-Path $out $name) -Destination $stage }
    $manifest.Save((Join-Path $stage 'AppxManifest.xml'))
    New-TileAssets (Join-Path $stage 'Assets')
    $msix = Join-Path $root "$label.msix"
    & $makeAppx pack /d $stage /p $msix /h SHA256 /no
    if ($LASTEXITCODE) { throw 'MSIX build failed' }
    $metadata = @('AppxBlockMap.xml','[Content_Types].xml')
    if ($certificate) {
        Set-PublisherSignature $msix
        $metadata += @('AppxSignature.p7x','AppxMetadata/CodeIntegrity.cat')
        Confirm-PackageSignature $msix $certificate.Thumbprint
    }
    if ($Mode -eq 'Lab') {
        . ./Lab/Checks.ps1
        $lab = Confirm-LabPackage $msix (Get-FileHash -LiteralPath $msix).Hash
        if ($lab.Version -ne $manifest.Package.Identity.Version -or $lab.Thumbprint -ne $certificate.Thumbprint) {
            throw 'Unexpected lab package version or signer'
        }
    }
    $payload = $files + @('AppxManifest.xml','Assets/App.png','Assets/StoreLogo.png','Assets/Tile.png')
    Confirm-Contents $msix $stage $payload $metadata
    & $makeAppx unpack /p $msix /d (Join-Path $root 'Verified') /no
    if ($LASTEXITCODE) { throw 'MSIX unpack failed' }
    $outputs = @($zip,$msix)
    if ($LabUpgrade) {
        # Keep the publisher and dependencies fixed, but build distinct versioned binaries.
        $manifest.Package.Identity.Version = Get-LabRevision $lab.Version
        $revision = $manifest.Package.Identity.Version
        $buildArgs = @("-p:ArtifactsPath=$root/RevisionBuild","-p:FileVersion=$revision",'-p:LabAdmin=true')
        dotnet restore Desktop --locked-mode @buildArgs
        if ($LASTEXITCODE) { throw 'Upgrade restore failed' }
        dotnet publish Desktop -m:1 -c Release --no-restore @buildArgs -o "$root/RevisionPublish"
        if ($LASTEXITCODE) { throw 'Upgrade publish failed' }
        foreach ($name in $files) {
            $item = Get-Item -LiteralPath "$root/RevisionPublish/$name"
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected revision output' }
            if ($name -in $owned) {
                if ($item.VersionInfo.FileVersion -ne $revision) { throw "Stale revision file $name" }
                Copy-Item -LiteralPath $item.FullName -Destination "$stage/$name"
                Set-PublisherSignature "$stage/$name"
            } elseif ($name -eq 'DaDebloater11.deps.json') {
                $baseDeps = Get-Content -LiteralPath "$stage/$name" -Raw
                $revised = Get-Content -LiteralPath $item.FullName -Raw
                $oldField = '"fileVersion": "' + $lab.Version + '"'
                $newField = '"fileVersion": "' + $revision + '"'
                if (!$baseDeps.Contains($oldField) -or $baseDeps.Replace($oldField,$newField) -cne $revised) {
                    throw 'Unexpected revision dependency manifest'
                }
                Copy-Item -LiteralPath $item.FullName -Destination "$stage/$name"
            } elseif ((Get-FileHash $item.FullName).Hash -ne (Get-FileHash "$stage/$name").Hash) {
                throw "Unexpected revision dependency change $name"
            }
        }
        $manifest.Save((Join-Path $stage 'AppxManifest.xml'))
        $upgrade = Join-Path $root 'Revision-Lab.msix'
        & $makeAppx pack /d $stage /p $upgrade /h SHA256 /no
        if ($LASTEXITCODE) { throw 'Upgrade fixture build failed' }
        Set-PublisherSignature $upgrade
        Confirm-Contents $upgrade $stage $payload $metadata
        $next = Confirm-LabPackage $upgrade (Get-FileHash $upgrade).Hash -Revision
        Confirm-LabPair $lab $next
        $outputs += $upgrade
        if ($LabAutomation) {
            # Separate helper, never part of either app payload.
            $probe = (New-Item -ItemType Directory -Path "$root/Probe").FullName
            $files = @('LabProbe.exe','LabProbe.dll','LabProbe.deps.json','LabProbe.runtimeconfig.json')
            foreach ($file in $files) {
                Copy-Item -LiteralPath "Lab/Probe/bin/Release/net10.0-windows10.0.19041.0/$file" -Destination $probe
            }
            foreach ($file in 'LabProbe.exe','LabProbe.dll') { Set-PublisherSignature "$probe/$file" }
            $probeZip = Join-Path $root 'LabProbe.zip'
            [IO.Compression.ZipFile]::CreateFromDirectory($probe,$probeZip)
            Confirm-Contents $probeZip $probe $files
            $outputs += $probeZip
        }
    }
    foreach ($path in $outputs) {
        $digest = (Get-FileHash -LiteralPath $path).Hash
        "$digest  $(Split-Path -Leaf $path)" | Set-Content -LiteralPath "$path.sha256" -Encoding ascii
        Write-Output "$digest  $path"
    }
    Write-Output "Validated $Mode package set at $root"
} finally {
    if ($Mode -eq 'Lab' -and $certificate) {
        $path = "Cert:\CurrentUser\My\$($certificate.Thumbprint)"
        Remove-Item -LiteralPath $path -DeleteKey -Force
        if (Test-Path -LiteralPath $path) { throw 'Lab certificate cleanup failed' }
    }
    Pop-Location
}
