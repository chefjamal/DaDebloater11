#Requires -Version 7.2
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $version=([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+(-preview)?$') { throw 'Unexpected version' }
    $artifacts=[IO.Directory]::CreateDirectory((Join-Path $PWD 'artifacts'))
    if ($artifacts.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected output' }
    $root=(New-Item -ItemType Directory -Path (Join-Path $artifacts.FullName ("Standalone-$version-"+[Guid]::NewGuid().ToString('N').Substring(0,8)))).FullName
    $out=Join-Path $root 'win-x64'
    dotnet publish Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=false `
        -p:DebugType=None -p:DebugSymbols=false -p:RestoreLockedMode=true "-p:ArtifactsPath=$root/build" `
        -p:NuGetLockFilePath=standalone.packages.lock.json -o $out
    if ($LASTEXITCODE) { throw 'Standalone publish failed' }
    $exe=Get-Item -LiteralPath (Join-Path $out 'DaDebloater11.exe')
    if (@(Get-ChildItem -LiteralPath $out -Force).Count -ne 1 -or $exe.VersionInfo.ProductVersion.Split('+')[0] -ne $version) {
        throw 'Unexpected output or mismatched version'
    }
    $hash=(Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash
    "$hash  DaDebloater11.exe" | Set-Content -LiteralPath (Join-Path $root 'DaDebloater11.exe.sha256') -Encoding ascii
    Write-Output "$hash  $($exe.FullName)"
}
finally { Pop-Location }
