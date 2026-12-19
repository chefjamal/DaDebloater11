# Restore whenever a verified checkpoint was acquired, even if staging or deployment fails.
function Invoke-LabCycle {
    param($Evidence,[scriptblock]$Baseline,[scriptblock]$Checkpoint,[scriptblock]$Exercise,[scriptblock]$Rollback)
    $Evidence.GuestBuild = & $Baseline
    if ($Evidence.GuestBuild -isnot [string] -or $Evidence.GuestBuild -notmatch '^10\.0\.(26100|26200|26300|28000)$') {
        throw 'Unexpected guest baseline'
    }
    $id = & $Checkpoint
    if ($id -isnot [guid] -or $id -eq [guid]::Empty) { throw 'Checkpoint was not confirmed' }
    $Evidence.Checkpoint = $id.ToString()
    try {
        $result = & $Exercise
        if ($result -isnot [string] -or $result -cne 'RegisteredRemovedRegistered') { throw 'Guest verification did not complete' }
        $Evidence.Lifecycle = $result
        $Evidence.PrivilegedMarker = 'ReadBack'
    } finally {
        $Evidence.Rollback = 'Unverified'
        $after = & $Rollback $id
        if ($after -isnot [string] -or $after -cne $Evidence.GuestBuild) { throw 'Guest baseline mismatch after restore' }
        $Evidence.Rollback = 'BaselineVerified'
    }
    $Evidence.Outcome = 'DesktopCycleVerified'
}
