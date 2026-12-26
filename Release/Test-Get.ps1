# Runs get.ps1 like "irm | iex" does, with stand-ins for the download, Windows Installer and Explorer. Installs nothing and stays offline.
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot
$bytes=[IO.File]::ReadAllBytes("$repo/get.ps1")
if (@($bytes | Where-Object { $_ -gt 126 }).Count) { throw 'get.ps1 must stay plain ASCII without a BOM' }
$text=[Text.Encoding]::ASCII.GetString($bytes)
$url=[regex]::Match($text,"\`$url = '([^']+)'").Groups[1].Value
$pinned=[regex]::Match($text,"\`$version = '([^']+)'").Groups[1].Value
$expected="https://github.com/chefjamal/DaDebloater11/releases/download/v$pinned/DaDebloater11-$pinned-x64-Setup-Unsigned.msi"
if ($url -cne $expected -or $text -cnotmatch "\`$sha256 = '[0-9A-F]{64}'") { throw 'get.ps1 needs one fixed installer and its digest' }
if (!([IO.File]::ReadAllText("$repo/README.md")).Contains($url)) { throw 'README and get.ps1 name different installers' }

$root=(New-Item -ItemType Directory -Path (Join-Path "$repo/artifacts" "get-$([guid]::NewGuid().ToString('N'))")).FullName
$oldProgramFiles=$env:ProgramFiles; $oldTemp=$env:TEMP; $oldTmp=$env:TMP
$good=[Text.Encoding]::ASCII.GetBytes('installer stand-in')
$sha=[Security.Cryptography.SHA256]::Create()
$digest=[BitConverter]::ToString($sha.ComputeHash($good)).Replace('-','')
$text=$text -creplace "(\`$sha256 = ')[0-9A-F]{64}","`${1}$digest"
$state=@{}
function Invoke-WebRequest { param($Uri,$OutFile,[switch]$UseBasicParsing) $state.Calls+='download'; if($Uri -cne $url){ throw 'Unexpected address' }; if($state.Offline){ throw 'No connection' }; [IO.File]::WriteAllBytes($OutFile,$state.Bytes) }
function Get-Process { [CmdletBinding()]param($Name) if($state.Running){ 'running' } }
function Write-Host { param($Object,$ForegroundColor) $state.Said+="$Object" }
function Start-Process {
    param($FilePath,$ArgumentList,[switch]$Wait,[switch]$PassThru)
    $state.Calls+=[IO.Path]::GetFileNameWithoutExtension($FilePath)
    if ($FilePath -clike '*msiexec.exe') {
        $file="$($ArgumentList[1])".Trim('"')
        $state.Readable=[IO.File]::ReadAllBytes($file).Length -gt 0
        try { [IO.File]::WriteAllText($file,'swapped'); $state.Swapped=$true } catch { $state.Swapped=$false }
        [pscustomobject]@{ExitCode=$state.Code}
    } else { $state.Opened="$ArgumentList" }
}
try {
    $env:ProgramFiles=$root; $env:TEMP=$root; $env:TMP=$root
    $app=Join-Path $root 'DaDebloater11 Desktop\DaDebloater11.exe'
    foreach ($case in @(
        @('new PC','download,msiexec,explorer','Installed.'), @('restart needed','download,msiexec,explorer','Installed.'), @('wrong file','download','does not match'),
        @('offline','download','No connection'), @('permission refused','download,msiexec','canceled'), @('setup error','download,msiexec','code 1603'),
        @('installed','explorer','already installed'), @('older and open','','Close DaDebloater11 first'), @('older','download,msiexec,explorer','Installed.'))) {
        $state.Calls=@(); $state.Said=@(); $state.Opened=$null; $state.Swapped=$false; $state.Readable=$true
        $state.Bytes=if($case[0] -eq 'wrong file'){ [byte[]](1,2,3) } else { $good }
        $state.Offline=$case[0] -eq 'offline'; $state.Running=$case[0] -eq 'older and open'
        $state.Code=switch($case[0]){ 'restart needed' {3010} 'permission refused' {1602} 'setup error' {1603} default {0} }
        if (Test-Path -LiteralPath $app) { Remove-Item -LiteralPath $app }
        if ($case[0] -in 'installed','older','older and open') {
            $null=New-Item -ItemType Directory -Force -Path (Split-Path $app)
            # Any program with a version will do.
            Copy-Item -LiteralPath "$env:SystemRoot\System32\where.exe" -Destination $app
        }
        $run=$text
        if ($case[0] -like 'older*') { $run=$run.Replace("`$version = '$pinned'","`$version = '99.0.0'") }
        Invoke-Expression $run
        if (($state.Calls -join ',') -cne $case[1] -or ($state.Said -join "`n") -notlike "*$($case[2])*") { throw "$($case[0]): $($state.Calls -join ',') · $($state.Said -join ' / ')" }
        if ($state.Swapped -or !$state.Readable) { throw "$($case[0]): the checked file was not protected" }
        if ($case[1] -like '*explorer' -and $state.Opened -cne "`"$app`"") { throw "$($case[0]): opened $($state.Opened)" }
        if (@(Get-ChildItem -LiteralPath $root -Filter 'DaDebloater11-*').Count) { throw "$($case[0]): the download stayed behind" }
    }
} finally {
    $env:ProgramFiles=$oldProgramFiles; $env:TEMP=$oldTemp; $env:TMP=$oldTmp
    Remove-Item -LiteralPath $root -Recurse -Force
}
'PASS nine start command cases without a download or installation'
