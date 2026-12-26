#requires -Version 7.2
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/Tools.ps1"
$repo = Split-Path $PSScriptRoot
$folder = [IO.Directory]::CreateDirectory((Join-Path $repo ("artifacts/fixtures-"+[guid]::NewGuid()))).FullName
$source = [IO.Directory]::CreateDirectory((Join-Path $folder 'Input')).FullName
$file = Join-Path $source 'Example.dll'
$archive = Join-Path $folder 'sample.zip'
[IO.File]::WriteAllText($file,'original')
[IO.Compression.ZipFile]::CreateFromDirectory($source,$archive)
Confirm-Contents $archive $source @('Example.dll')
function Assert-Refusal([scriptblock]$action,[string]$message) {
    try { & $action } catch {
        if ($_.Exception.Message -notlike "*$message*") { throw }
        Write-Output "PASS $message"
        return
    }
    throw "Expected rejection for $message"
}
[IO.File]::WriteAllText($file,'tampered')
Assert-Refusal { Confirm-Contents $archive $source @('Example.dll') } 'Archive mismatch'
Assert-Refusal { Confirm-Contents $archive $source @('Example.dll','Core.dll') } 'Unexpected contents'
Assert-Refusal { Confirm-PackageSignature $archive 'absent' } 'Missing or oversized signature'
$zip = [IO.Compression.ZipFile]::Open($archive,'Update')
try { $null = $zip.CreateEntry('Example.dll') } finally { $zip.Dispose() }
Assert-Refusal { Confirm-Contents $archive $source @('Example.dll') } 'Unexpected contents'
Assert-Refusal { & "$repo/Package.ps1" -Mode Production } 'Supply a CurrentUser signing certificate'
Assert-Refusal { & "$repo/Package.ps1" -Mode Lab -LabAutomation } 'Automation requires LabUpgrade'
foreach ($mode in 'Unsigned','Production') {
    Assert-Refusal { & "$repo/Package.ps1" -Mode $mode -LabUpgrade } 'Upgrade fixture requires Lab mode'
}
Assert-Refusal { & "$repo/Package.ps1" -Mode Production -Thumbprint ('0'*40) -TimestampUrl 'http://example.invalid' } 'Supply a CurrentUser signing certificate'
# The installer database: values stay data, and no part of setup runs project code as administrator.
Add-Type -Path "$PSScriptRoot/MsiWriter.cs"
$sample = [MsiWriter]::new((Join-Path $folder 'sample.msi'),$true)
try {
    $sample.Run('CREATE TABLE `Property` (`Property` CHAR(72) NOT NULL, `Value` LONGCHAR NOT NULL LOCALIZABLE PRIMARY KEY `Property`)')
    $sample.Run('INSERT INTO `Property` (`Property`,`Value`) VALUES (?,?)',[object[]]@('Name',"a'b``c"))
    $row = $sample.Read('SELECT `Property`,`Value` FROM `Property`')
    if ($row.Count -ne 1 -or $row[0][1] -cne "a'b``c") { throw 'Installer database changed a value' }
} finally { $sample.Dispose() }
$builder = Get-Content "$PSScriptRoot/Build-Installer.ps1" -Raw
$actions = [regex]::Matches($builder,"@\('(StopDowngrade|OpenApp)',(\d+)")
if ([regex]::Matches($builder,'INTO `CustomAction`').Count -ne 2 -or ($actions.ForEach{ $_.Groups[1].Value+'='+$_.Groups[2].Value } -join ',') -cne 'StopDowngrade=19,OpenApp=210') { throw 'Unexpected installer action' }
$execute = [regex]::Match($builder,'(?s)InstallExecuteSequence=@\(.*?InstallUISequence=').Value
if (!$execute -or $execute.Contains('OpenApp')) { throw 'Setup must open the app outside the elevated part' }
Write-Output 'PASS installer database and actions'
$workflow = Get-Content "$repo/.github/workflows/release.yml" -Raw
if ((Get-Content "$PSScriptRoot/Build-Standalone.ps1" -Raw).Contains('InstalledAdmin') -or $workflow.Contains('InstalledAdmin') -or $workflow.Contains('LabAdmin')) { throw 'Only the installer may carry administrator options' }
Write-Output 'PASS administrator options stay in the installer'
& "$PSScriptRoot/Test-Get.ps1"
[xml]$manifest=Get-Content "$repo/Desktop/app.manifest" -Raw
$level = $manifest.assembly.trustInfo.security.requestedPrivileges.requestedExecutionLevel
if ($level.level -cne 'asInvoker' -or $level.uiAccess -cne 'false') { throw 'Desktop privilege change' }
[xml]$installer=Get-Content "$repo/Release/AppxManifest.xml" -Raw
if ($installer.Package.Capabilities.ChildNodes.Count -ne 1 -or $installer.Package.Capabilities.Capability.Name -cne 'runFullTrust' -or
    $installer.Package.Applications.ChildNodes.Count -ne 1 -or $installer.Package.Applications.Application.Executable -cne 'DaDebloater11.exe' -or
    $installer.Package.Identity.ProcessorArchitecture -cne 'x64' -or $installer.GetElementsByTagName('Extension').Count) {
    throw 'Unexpected installer capabilities'
}
Write-Output 'PASS desktop privilege and MSIX application checks'
