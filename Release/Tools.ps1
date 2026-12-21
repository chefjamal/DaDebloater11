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

# The sidebar logo: three stacked layers on the accent color. Small sizes drop a layer so the shape stays readable.
function New-AppBitmap([int]$size) {
    Add-Type -AssemblyName System.Drawing
    $bitmap = [Drawing.Bitmap]::new($size,$size)
    $canvas = [Drawing.Graphics]::FromImage($bitmap)
    $small = $size -le 24
    $fill = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(92,230,195))
    $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(3,32,26),[single]($small ? 3.6 : 2.5))
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $canvas.SmoothingMode = 'AntiAlias'
        $canvas.PixelOffsetMode = 'HighQuality'
        $canvas.ScaleTransform($size/32,$size/32)
        foreach ($corner in @(0,0,180),@(14,0,270),@(14,14,0),@(0,14,90)) { $shape.AddArc($corner[0],$corner[1],18,18,$corner[2],90) }
        $shape.CloseFigure()
        $canvas.FillPath($fill,$shape)
        $pen.LineJoin = $pen.StartCap = $pen.EndCap = 'Round'
        $layers = $small ? @(@(5,11.5,16,6.5,27,11.5,16,16.5,5,11.5),@(5,19.5,16,24.5,27,19.5)) :
            @(@(7,10.5,15,7.5,23,10.5,15,14.5,7,10.5),@(7,15.5,15,19.5,23,15.5),@(7,20.5,15,24.5,23,20.5))
        foreach ($layer in $layers) {
            $shift = $small ? 0 : 1
            $points = for ($i = 0; $i -lt $layer.Count; $i += 2) { [Drawing.PointF]::new($layer[$i]+$shift,$layer[$i+1]) }
            if ($layer.Count -gt 6) { $canvas.DrawPolygon($pen,[Drawing.PointF[]]$points[0..3]) } else { $canvas.DrawLines($pen,[Drawing.PointF[]]$points) }
        }
        return $bitmap
    } finally { $canvas.Dispose(); $pen.Dispose(); $fill.Dispose(); $shape.Dispose() }
}

function New-TileAssets([string]$folder) {
    $null = New-Item -ItemType Directory -Path $folder
    foreach ($item in @{StoreLogo=50;Tile=150;App=44}.GetEnumerator()) {
        $bitmap = New-AppBitmap $item.Value
        try { $bitmap.Save((Join-Path $folder ($item.Key+'.png')),[Drawing.Imaging.ImageFormat]::Png) }
        finally { $bitmap.Dispose() }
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
