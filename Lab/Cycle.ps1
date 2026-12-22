function Get-ExpectedCatalog {
    $ids = @(Select-String -LiteralPath "$PSScriptRoot/../Core/Software.cs" -Pattern '^\s+new\("[^"]+","([A-Za-z0-9._+-]+)",' |
        ForEach-Object { $_.Matches[0].Groups[1].Value })
    if ($ids.Count -ne 800 -or @($ids | Sort-Object -Unique).Count -ne $ids.Count) { throw 'Unexpected catalog' }
    $ids
}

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
        $interactive = $Evidence.Contains('UpgradeSHA256')
        $expected = if ($interactive) { 'RegisteredUpgradedRemovedRecovered' } else { 'RegisteredRemovedRegistered' }
        if ($result -isnot [string] -or $result -cne $expected) { throw 'Guest verification did not complete' }
        if ($interactive) {
            if ($Evidence.Contains('ProbeSHA256')) {
                if ($Evidence.Contains('Activity30') -and (!$Evidence.Rebooted -or $Evidence.Before30 -ne 8030 -or
                    $Evidence.After30 -ne 8030 -or $Evidence.Activity30 -notcontains 'Persistence=1' -or
                    $Evidence.Activity30 -notcontains 'SettingsRestored=1' -or $Evidence.Activity30 -notcontains 'Cleared=1' -or
                    ($Evidence.Contains('Version') -and $Evidence.Version -eq '0.39.0.0' -and
                        ($Evidence.Activity30 -notcontains 'HistoryPersisted=1' -or $Evidence.Activity30 -notcontains 'HistoryCleared=1')) -or
                    $Evidence.Activity30 -notcontains 'Drift=0' -or
                    $Evidence.Activity30 -notcontains 'Applied=1' -or
                    $Evidence.Activity30 -notcontains 'Removed=1' -or $Evidence.Activity30 -notcontains 'AppRestored=1' -or
                    $Evidence.Activity30 -notcontains 'StayedRemoved=1' -or
                    !$Evidence.SignedOut -or $Evidence.Final30 -ne 8030 -or
                    @('PowerRoundTrip','PowerSwitched','PowerPersisted','PowerRestored','SettingsMatched','RulesPersisted','RulesSignOut','RulesRestored','SignOutClean' | Where-Object { $Evidence.Activity30 -notcontains "$_=1" }).Count -or
                    @('StartupRoundTrip','StartupDisabled','StartupControlRan','StartupBlocked','StartupRestored' | Where-Object { $Evidence.Activity30 -notcontains "$_=1" }).Count -or
                    $Evidence.Crash30 -ne 8030 -or $Evidence.Recover30 -ne 8030 -or $Evidence.PowerCuts -ne 2 -or
                    @('KillRounds=20','KillsClean=1','CutCount=2','CutsClean=1' | Where-Object { $Evidence.Activity30 -notcontains $_ }).Count -or
                    !@($Evidence.Activity30 -match '^KillPartial=[1-9]').Count -or !@($Evidence.Activity30 -match '^CutPending=[1-9]').Count -or
                    @($Evidence.Activity30 -match '^NoEffect').Count -or
                    ($Evidence.Contains('Drivers34') -and (!$Evidence.Disconnected -or $Evidence.Drivers34 -ne 8034 -or
                        $Evidence.Activity30 -notcontains 'SearchComplete=1' -or $Evidence.Activity30 -notcontains 'StartCleanup=1' -or
                        !@($Evidence.Activity30 -match '^DriverOffers=[0-9]+$').Count -or
                        !@($Evidence.Activity30 -match '^DeviceCount=[1-9]').Count)) -or
                    ($Evidence.Contains('Catalog') -and $Evidence.Network30 -ne 8030))) { throw 'Incomplete restart test' }
                if ($Evidence.Contains('Gaming') -and (!$Evidence.Contains('Preferences') -or
                    $Evidence.Gaming -cne 'ProfilesRestoredAndSamplesVerified')) { throw 'Missing gaming verification' }
                if ($Evidence.Contains('Preferences') -and $Evidence.Preferences -cne 'TenRestoredAndInstallCanceled') {
                    throw 'Missing preference recovery evidence'
                }
                if ($Evidence.Contains('Installers') -and ($Evidence.Installers -join ',') -cne 'Code-InstalledRemoved,Telegram-InstalledRemoved') {
                    throw 'Missing software recovery evidence'
                }
                $batchOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'BatchOnly'
                if ($batchOnly -and (!$Evidence.Contains('Batch') -or !$Evidence.Disconnected)) { throw 'Missing batch recovery evidence' }
                if ($Evidence.Contains('Batch') -and ((!$batchOnly -and !$Evidence.Contains('Catalog')) -or
                    $Evidence.Batch -cne 'BothInstalledAndRemoved')) { throw 'Missing batch recovery evidence' }
                if ($Evidence.Contains('Catalog') -and (!$Evidence.Disconnected -or $Evidence.Catalog.Count -ne 800 -or
                    (Compare-Object (Get-ExpectedCatalog) $Evidence.Catalog.Id -CaseSensitive) -or
                    @($Evidence.Catalog | Where-Object { $_.ExitCode -isnot [int] -or $_.ExitCode -ne 0 }).Count)) {
                    throw 'Incomplete WinGet catalog verification'
                }
                if (($Evidence.VerifiedLaunches -join ',') -cne 'Initial,Upgrade,Recovery') {
                    throw 'Incomplete automated launch evidence'
                }
                if ($Evidence.Contains('ReportChecks') -and
                    ($Evidence.ReportChecks -join ',') -cne 'Exported,AfterUpgrade,AfterRemoval,AfterRecovery') {
                    throw 'Incomplete guest export evidence'
                }
                $Evidence.Interactive = 'PackageActivationNavigationExitVerifiedThreeTimes'
            } else {
                $Evidence.Interactive = 'OperatorConfirmedAndProcessVerifiedThreeTimes'
            }
            $Evidence.AppRecovery = 'OriginalRegistrationAndLaunchVerified'
            $Evidence.BinaryRecovery = 'RevisionChangedAndOriginalHashesRestored'
        }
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
