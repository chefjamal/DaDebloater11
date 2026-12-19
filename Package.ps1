$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $out = Join-Path $PSScriptRoot 'artifacts\DaDebloater11'
    dotnet publish Desktop -m:1 -c Release --no-restore --no-build -o $out
    if ($LASTEXITCODE) { throw 'Release publish failed' }
    $files = 'DaDebloater11.exe','DaDebloater11.dll','DaDebloater11.deps.json','DaDebloater11.runtimeconfig.json','Core.dll','Windows.dll' |
        ForEach-Object { Join-Path $out $_ }
    $zip = Join-Path $PSScriptRoot 'artifacts\DaDebloater11-0.1.0-preview-x64.zip'
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $digest = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    "$digest  $(Split-Path -Leaf $zip)" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
    Write-Output $digest
} finally {
    Pop-Location
}
