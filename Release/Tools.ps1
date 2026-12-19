function Get-PackagingTools {
    $id = 'microsoft.windows.sdk.buildtools'
    $version = '10.0.26100.9457'
    $hash = '4C2E0D85F3490E7F7C065C35B4C47FE913B1BC9627E9711AE349B2CDC7EDC791'
    $file = Join-Path $artifacts "$id.$version.nupkg"
    if (!(Test-Path -LiteralPath $file)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg" -OutFile $file
    }
    if ((Get-FileHash -LiteralPath $file).Hash -ne $hash) { throw 'SDK tool archive checksum mismatch' }
    dotnet nuget verify --all $file --certificate-fingerprint 9A1B131BEE0605433056A4EA3815478A8E177961A968C6C0027C1093D1FEB630 | Out-Host
    if ($LASTEXITCODE) { throw 'SDK signature check failed' }
    $folder = Join-Path $artifacts ("sdk-" + [guid]::NewGuid().ToString('N'))
    [IO.Compression.ZipFile]::ExtractToDirectory($file,$folder)
    $bin = Join-Path $folder 'bin/10.0.26100.0/x64'
    foreach ($tool in 'makeappx.exe','signtool.exe') {
        $signature = Get-AuthenticodeSignature -LiteralPath (Join-Path $bin $tool)
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation,') {
            throw "Unexpected SDK signature for $tool"
        }
    }
    return $bin
}

function New-TileAssets([string]$folder) {
    Add-Type -AssemblyName System.Drawing
    $null = New-Item -ItemType Directory -Path $folder
    foreach ($item in @{StoreLogo=50;Tile=150;App=44}.GetEnumerator()) {
        $size = $item.Value
        $bitmap = [Drawing.Bitmap]::new($size,$size)
        $canvas = [Drawing.Graphics]::FromImage($bitmap)
        $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(100,233,206),[single]10)
        try {
            $canvas.SmoothingMode = 'AntiAlias'
            $canvas.ScaleTransform($size/100,$size/100)
            $canvas.Clear([Drawing.Color]::FromArgb(19,39,55))
            $canvas.DrawArc($pen,12,22,56,56,-90,180)
            $canvas.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(40,22),[Drawing.Point]::new(23,22),[Drawing.Point]::new(23,78),[Drawing.Point]::new(40,78)))
            $pen.Color = [Drawing.Color]::White
            $canvas.DrawLine($pen,84,22,84,78)
            $bitmap.Save((Join-Path $folder ($item.Key+'.png')),[Drawing.Imaging.ImageFormat]::Png)
        } finally { $canvas.Dispose(); $bitmap.Dispose(); $pen.Dispose() }
    }
}

function Set-PublisherSignature([string]$path) {
    $options = @('sign','/fd','SHA256','/sha1',$certificate.Thumbprint)
    if ($Mode -eq 'Production') { $options += @('/tr',$TimestampUrl,'/td','SHA256') }
    & $signTool @options $path
    if ($LASTEXITCODE) { throw "Signing failed for $path" }
    $result = Get-AuthenticodeSignature -LiteralPath $path
    if ($result.SignerCertificate.Thumbprint -ne $certificate.Thumbprint) { throw 'Unexpected signer' }
    if ($Mode -eq 'Production') {
        & $signTool verify /pa /all /tw $path
        if ($LASTEXITCODE -or $result.Status -ne 'Valid' -or !$result.TimeStamperCertificate) { throw 'Publisher trust or timestamp verification failed' }
    } elseif ($result.Status -notin 'UnknownError','NotTrusted') {
        throw "Expected an untrusted lab signature, received $($result.Status)"
    }
}

function Confirm-PackageSignature([string]$path,[string]$expectedSigner) {
    $package = [IO.Compression.ZipFile]::OpenRead($path)
    $data = [IO.MemoryStream]::new()
    try {
        $entry = $package.GetEntry('AppxSignature.p7x')
        if (!$entry -or $entry.Length -gt 1MB) { throw 'Missing or oversized signature' }
        $entry.Open().CopyTo($data)
        $bytes = $data.ToArray()
        if ([Text.Encoding]::ASCII.GetString($bytes,0,4) -cne 'PKCX') { throw 'Unknown signature format' }
        $cms = [Security.Cryptography.Pkcs.SignedCms]::new()
        $cms.Decode([byte[]]$bytes[4..($bytes.Length-1)])
        $cms.CheckSignature($true)
        if ($cms.SignerInfos.Count -ne 1 -or $cms.SignerInfos[0].Certificate.Thumbprint -ne $expectedSigner) {
            throw 'Unexpected MSIX signer'
        }
    } finally { $data.Dispose(); $package.Dispose() }
}

function Confirm-Contents([string]$archivePath,[string]$source,[string[]]$expected,[string[]]$metadata=@()) {
    $archive = [IO.Compression.ZipFile]::OpenRead($archivePath)
    try {
        $names = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
        if ($names.Count -ne ($expected.Count+$metadata.Count) -or
            (Compare-Object -CaseSensitive ($expected+$metadata) $names)) { throw "Unexpected contents in $archivePath" }
        foreach ($entry in $archive.Entries) {
            $name = $entry.FullName.Replace('\','/')
            if ($name -cin $metadata) { continue }
            $original = Get-Item -LiteralPath (Join-Path $source $name)
            if ($entry.Length -ne $original.Length) { throw "Unexpected length for $name" }
            $stream = $entry.Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $original.FullName).Hash) {
                    throw "Archive mismatch for $name"
                }
            } finally { $stream.Dispose() }
        }
    } finally { $archive.Dispose() }
}
