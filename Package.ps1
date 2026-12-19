$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $out = Join-Path $PSScriptRoot 'artifacts\DaDebloater11-0.5.0-preview'
    dotnet publish Desktop -m:1 -c Release --no-restore --no-build -o $out
    if ($LASTEXITCODE) { throw 'Release publish failed' }
    $files = 'DaDebloater11.exe','DaDebloater11.dll','DaDebloater11.deps.json','DaDebloater11.runtimeconfig.json','Core.dll','Windows.dll','Microsoft.Windows.SDK.NET.dll','WinRT.Runtime.dll' |
        ForEach-Object { Join-Path $out $_ }
    $zip = Join-Path $PSScriptRoot 'artifacts\DaDebloater11-0.5.0-preview-x64.zip'
    Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
    $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
    try {
        if ($archive.Entries.Count -ne $files.Count) { throw 'Unexpected ZIP contents' }
        foreach ($file in $files) {
            $entry = $archive.GetEntry([System.IO.Path]::GetFileName($file))
            if ($null -eq $entry) { throw "Missing $file" }
            $stream = $entry.Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $file).Hash) {
                    throw "Archive mismatch for $file"
                }
            } finally { $stream.Dispose() }
        }
    } finally { $archive.Dispose() }
    $digest = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    "$digest  $(Split-Path -Leaf $zip)" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
    Write-Output $digest
} finally {
    Pop-Location
}
