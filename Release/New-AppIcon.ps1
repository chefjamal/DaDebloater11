#Requires -Version 7.2
# Redraws Desktop/App.ico and docs/icon.png from the sidebar logo. Run by hand after changing the logo, then commit both files.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Tools.ps1"
$repo = Split-Path $PSScriptRoot
$sizes = 16,20,24,32,40,48,64,128,256
$images = foreach ($size in $sizes) {
    $bitmap = New-AppBitmap $size
    $memory = [IO.MemoryStream]::new()
    try {
        $bitmap.Save($memory,[Drawing.Imaging.ImageFormat]::Png)
        if ($size -eq 128) { $bitmap.Save("$repo/docs/icon.png",[Drawing.Imaging.ImageFormat]::Png) }
        ,$memory.ToArray()
    } finally { $bitmap.Dispose(); $memory.Dispose() }
}
$file = [IO.BinaryWriter]::new([IO.File]::Create("$repo/Desktop/App.ico"))
try {
    foreach ($value in 0,1,$sizes.Count) { $file.Write([uint16]$value) }
    $offset = 6 + 16*$sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $edge = [byte]($sizes[$i] % 256)
        foreach ($value in $edge,$edge,[byte]0,[byte]0) { $file.Write([byte]$value) }
        foreach ($value in 1,32) { $file.Write([uint16]$value) }
        $file.Write([uint32]$images[$i].Length)
        $file.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($image in $images) { $file.Write([byte[]]$image) }
} finally { $file.Dispose() }
