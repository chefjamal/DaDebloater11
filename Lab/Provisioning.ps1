function Get-VerifiedLabMedia([string]$Path,[string]$Expected) {
    if ($Path -notmatch '^[A-Za-z]:\\[^:]+\.iso$' -or $Expected -notmatch '^[A-Fa-f0-9]{64}$' -or
        [IO.Path]::GetFullPath($Path) -cne $Path -or [IO.DriveInfo]::new([IO.Path]::GetPathRoot($Path)).DriveType -ne 'Fixed') {
        throw 'Use an absolute local ISO path and the SHA-256 from Microsoft'
    }
    $item = Get-Item -LiteralPath $Path
    if ($item.PSIsContainer -or $item.Attributes -band ([IO.FileAttributes]::ReparsePoint -bor [IO.FileAttributes]::Offline)) {
        throw 'Expected a regular local ISO'
    }
    for ($parent = $item.Directory; $null -ne $parent; $parent = $parent.Parent) {
        if ($parent.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected ISO folder' }
    }
    if ((Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash -ne $Expected) { throw 'Unexpected ISO digest' }
    return $item.FullName
}

function Confirm-ProvisioningTarget($Storage,$Drive,$Machines,[string]$Name,[bool]$DiskExists) {
    if ($Name -cnotin 'DaDebloater11-Disposable','DaDebloater11-Home' -or $DiskExists -or ($Machines | Where-Object Name -eq $Name)) {
        throw 'Existing VM or disk, or unexpected lab name'
    }
    if ($Storage.FullName -notmatch '^[A-Za-z]:\\' -or $Drive.DriveType -ne 'Fixed' -or
        $Drive.DriveFormat -notin 'NTFS','ReFS' -or $Drive.AvailableFreeSpace -lt 128GB) {
        throw 'The default Hyper-V disk directory needs local NTFS or ReFS storage with 128 GiB free'
    }
    for ($entry = $Storage; $null -ne $entry; $entry = $entry.Parent) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected VM storage' }
    }
}
