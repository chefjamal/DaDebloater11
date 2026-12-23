# Windows opens its repair screen after several power cuts in a row, even when nothing is wrong. Such a guest must start at the second
# try with everything restored, and cuts during changes may not cause it more often than cuts of an idle guest.
function Get-LabCutGaps([string[]]$Repeats) {
    if(@($Repeats).Count -ne 24){ 'count' }
    foreach($kind in 'Settings','Idle'){ if(@($Repeats -cmatch "^\d+;$kind;\d+;[12];Ok$").Count -ne 12){ "$kind cuts" } }
    $during=@($Repeats -cmatch '^\d+;Settings;\d+;2;').Count; $idle=@($Repeats -cmatch '^\d+;Idle;\d+;2;').Count
    if($during -and (!$idle -or $during -gt $idle+1)){ 'repair screen more often during changes' }
}
# What each of the owner's rounds has to show. Every line returned is something that was not good.
function Get-LabRoundGaps($Record) {
    $seen=@{}; foreach($line in $Record.Activity30){ $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
    $plan=@(Get-LabRound $Record.Scope)
    $stages=@($plan | Where-Object { $_ -cnotmatch $labHostStep } | ForEach-Object { "$_=8040" })
    if(($Record.Tweaks -join ',') -cne ($stages -join ',')){ 'stages' }
    if($Record.PowerCuts -ne @($plan -clike 'Cut:*').Count){ 'power cuts' }
    if((@($Record.Steps) -join ',') -cne (@($plan -clike 'Keep:*' | ForEach-Object { $_.Substring(5) }) -join ',')){ 'checkpoints' }
    foreach($fact in @($plan | ForEach-Object { Get-LabStepFacts $_ })){
        if(@(@($Record.Looks) -ceq "$fact=1").Count -ne 1 -or @(@($Record.Looks) -clike "$fact=*").Count -ne 1){ $fact }
    }
    if($Record.Scope -cin 'TenOnly','ClockOnly','FullOnly','BrokenOnly','OtherOnly'){
        if(([int]$seen['UserDayBase'] -band 1795) -ne 1795){ 'first day' }
        if($seen['UserDayRounds'] -ne (Get-LabDays $plan) -or $seen['UserDayLost'] -ne 0 -or $seen['UserDaySick'] -ne 0){ 'normal day' }
        foreach($side in 'User','Admin'){
            foreach($level in 'Heavy','After'){
                # With a full disk Windows may refuse an option. It must not be half done then, and Undo below proves that.
                $some=$Record.Scope -ceq 'FullOnly' -and $level -ceq 'Heavy'
                if($seen["${side}Level${level}Count"] -lt 1 -or $seen["${side}Level${level}On"] -lt 1 -or (!$some -and $seen["${side}Level${level}On"] -ne $seen["${side}Level${level}Count"])){ "$side $level" }
            }
            if($seen["${side}ChaosCount"] -lt 1 -or $seen["${side}ChaosBack"] -ne $seen["${side}ChaosCount"]){ "$side undo" }
        }
        if($seen['UserChaosSettings'] -ne 1){ 'settings back' }
    }
    if($Record.Scope -cin 'BlastOnly','BootOnly','StripOnly','BlueOnly'){
        if(([int]$seen['UserDayBase'] -band 1795) -ne 1795){ 'first day' }
        if($seen['UserDayRounds'] -ne 2 -or $seen['UserDayLost'] -ne 0 -or $seen['UserDaySick'] -ne 0){ 'normal day' }
        if($seen['UserOpenCount'] -ne 50 -or $seen['UserOpenFailed'] -ne 0){ 'fifty openings' }
        if($seen['UserChaosSettings'] -ne 1){ 'settings back' }
        foreach($side in 'User','Admin'){
            if($seen["${side}AllRounds"] -ne @($plan -ceq "$(if($side -eq 'User'){'Tweak'}else{'Admin'})All").Count -or $seen["${side}AllWrong"] -ne 0){ "$side everything" }
            if($seen["${side}AllCount"] -lt 1 -or $seen["${side}AllOn"] -lt 0.9*$seen["${side}AllCount"] -or $seen["${side}AllHigh"] -lt $(if($side -eq 'User'){3}else{20})){ "$side not enough on" }
            if($seen["${side}ChaosCount"] -lt 1 -or $seen["${side}ChaosBack"] -ne $seen["${side}ChaosCount"]){ "$side undo" }
            if($Record.Scope -ceq 'StripOnly' -and ($seen["${side}OnceDone"] -lt 1 -or $seen["${side}AfterOnce"] -ne 1)){ "$side removals" }
        }
    }
    $base=[int]$seen['UserShellBase']
    if(($base -band 3) -ne 3){ 'desktop' }
    if($Record.Scope -cin 'DailyOnly','AllOnly','RescueOnly'){
        # Explorer, Settings, PowerShell, saving a file and the app itself must have worked on the first day.
        if(([int]$seen['UserDayBase'] -band 1795) -ne 1795){ 'first day' }
        if($seen['UserDayRounds'] -ne 5 -or $seen['UserDayLost'] -ne 0 -or $seen['UserDaySick'] -ne 0){ 'normal day' }
        foreach($side in 'User','Admin'){
            foreach($level in 'Light','Medium','Heavy','After'){
                if($seen["${side}Level${level}Count"] -lt 1 -or $seen["${side}Level${level}On"] -ne $seen["${side}Level${level}Count"]){ "$side $level" }
                if($Record.Scope -ceq 'DailyOnly' -and $seen["${side}Level${level}Page"] -ne 1){ "$side $level clicks" }
            }
            if($seen["${side}ChaosCount"] -lt 1 -or $seen["${side}ChaosBack"] -ne $seen["${side}ChaosCount"]){ "$side undo" }
        }
        foreach($level in 'Light','Medium','Heavy'){ if($seen["UserLevel${level}Settings"] -lt 1){ "settings $level" } }
        if($seen['UserChaosSettings'] -ne 1){ 'settings back' }
    }
    if($Record.Scope -cin 'RescueOnly','OtherOnly'){ foreach($side in 'User','Admin'){ if($seen["${side}ChaosRounds"] -ne 2 -or $seen["${side}ChaosSteps"] -lt 50 -or $seen["${side}ChaosTried"] -lt 0.2*$seen["${side}ChaosHigh"]){ "$side steps" } } }
    if($Record.Scope -cin 'DailyOnly','RescueOnly','BrokenOnly' -and ($seen['UserOpenCount'] -ne 50 -or $seen['UserOpenFailed'] -ne 0)){ 'fifty openings' }
    if($Record.Scope -cin 'MixOnly','AllOnly'){
        $rounds=if($Record.Scope -ceq 'MixOnly'){12}else{2}
        foreach($side in 'User','Admin'){
            $on=$seen["${side}MixOn"]
            if($seen["${side}MixRounds"] -ne $rounds -or $on -lt 5*$rounds){ "$side mixes" }
            if($seen["${side}MixWrong"] -ne 0 -or $seen["${side}MixCount"] -ne $on+$seen["${side}MixRefused"]+[int]$seen["${side}MixTaken"]){ "$side switched" }
            if($seen["${side}MixKept"] -ne $on){ "$side kept" }
            if($seen["${side}MixBack"] -ne $on){ "$side back" }
            if($seen["${side}MixHealthLost"] -ne 0){ "$side health" }
        }
        if($seen['UserMixSettings'] -lt $rounds -or $seen['UserMixSettingsBack'] -ne $seen['UserMixSettings']){ 'mixed settings' }
        if($seen['UserMixShellLost'] -ne 0){ 'mixed desktop' }
    }
    if($Record.Scope -ceq 'AllOnly'){
        if(([int]$seen['UserShellEnd'] -band $base) -ne $base){ 'desktop at the end' }
        if($seen['UserChaosHealth'] -ne 1){ 'health' }
        foreach($side in 'User','Admin'){
            if($seen["${side}ChaosRounds"] -ne 4 -or $seen["${side}ChaosSteps"] -lt 100){ "$side steps" }
            if($seen["${side}ChaosHigh"] -lt $(if($side -eq 'User'){4}else{25}) -or $seen["${side}ChaosTried"] -lt 0.5*$seen["${side}ChaosHigh"]){ "$side high risk" }
            if($seen["${side}Harm"] -ne $(if($side -eq 'User'){8}else{9}) -or $seen["${side}HarmFail"] -ne 0){ "$side damage" }
        }
    }
}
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
                $tweaksOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'TweaksOnly'
                if ($tweaksOnly -and (($Evidence.Tweaks -join ',') -cne 'TweakApply=8040,AdminApply=8040,TweakCheck=8040,AdminCheck=8040,TweakDone=8040,AdminDone=8040,AdminFeatures=8040,AdminCheck=8040,TweakOnce=8040,AdminOnce=8040,TweakFinal=8040,AdminFinal=8040' -or
                    @('UserPage=1','AdminPage=1','UserHealth=1','AdminHealth=1','UserClean=1','AdminClean=1','UserAfterRestart=1','AdminAfterRestart=1' | Where-Object { $Evidence.Activity30 -cnotcontains $_ }).Count -or
                    @($Evidence.Activity30 -cmatch '^(User|Admin)(Fail|Drift|Left|Again)').Count)) { throw 'Incomplete tweak verification' }
                $bulkOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'BulkOnly'
                if ($bulkOnly) {
                    $seen=@{}; foreach($line in $Evidence.Activity30){ $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
                    # Windows may refuse protected options when everything is on, but every preset must apply fully and every set must come back exactly.
                    $gaps=@(foreach($side in 'User','Admin'){
                        if($seen["${side}AfterRestart"] -ne 1){ "$side restart" }
                        if([int]$seen["${side}AloneKept"] -ne [int]$seen["${side}AloneCount"]){ "$side alone through restart" }
                        foreach($set in 'Twelve','Light','Medium','Heavy','All'){
                            $count=$seen["${side}Bulk${set}Count"]
                            if($count -lt 1 -or $seen["${side}Bulk${set}Back"] -ne $count -or $seen["${side}Bulk${set}Health"] -ne 1 -or $seen["${side}Bulk${set}Page"] -ne 1 -or
                                $seen["${side}Bulk${set}On"] -lt 1 -or ($set -ne 'All' -and $seen["${side}Bulk${set}On"] -ne $count)){ "$side $set" }
                        } })
                    if($gaps.Count -or ($Evidence.Tweaks -join ',') -cne 'TweakBulk=8040,AdminBulk=8040,TweakFinal=8040,AdminFinal=8040' -or
                        @($Evidence.Activity30 -cmatch '^(User|Admin)(Fail|Left)').Count){ throw "Incomplete bulk verification $($gaps -join ', ')" }
                }
                $cutsOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'CutsOnly'
                if ($cutsOnly) {
                    $gaps=@(if(($Evidence.Tweaks -join ',') -cne 'AdminHard=8040'){ 'kills' }; Get-LabCutGaps $Evidence.Repeats)
                    if($gaps.Count){ throw "Incomplete power cut verification $($gaps -join ', ')" }
                }
                $hardOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'HardOnly'
                if ($hardOnly) {
                    $seen=@{}; foreach($line in $Evidence.Activity30){ $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
                    $base=[int]$seen['UserShellBase']
                    # Explorer and Settings must be testable at all. Whatever opened before the presets must still open with them on.
                    $gaps=@(if(($base -band 3) -ne 3){ 'desktop baseline' }
                        foreach($name in 'Light','Medium','Heavy','End'){ if(([int]$seen["UserShell$name"] -band $base) -ne $base){ "desktop $name" } }
                        foreach($side in 'User','Admin'){
                            foreach($set in 'Light','Medium','Heavy'){
                                $count=$seen["${side}Hold${set}Count"]
                                if($count -lt 1 -or $seen["${side}Hold${set}Health"] -ne 1 -or @('On','Kept','Back' | Where-Object { $seen["${side}Hold${set}$_"] -ne $count }).Count){ "$side $set" }
                            }
                            if($seen["${side}Kills"] -ne 8 -or $seen["${side}KillPending"] -lt 1){ "$side kills" }
                            if($seen["${side}Cuts"] -ne 2 -or $seen["${side}CutHealth"] -ne 1){ "$side power cuts" }
                        }
                        # Undo right after the app was ended while Windows itself was still turning a feature off.
                        if($seen["AdminFeatureKills"] -ne 3 -or $seen["AdminFeatureRunning"] -lt 1){ "interrupted feature" }
                        if($Evidence.PowerCuts -ne 2 -or [int]$seen['UserCutPending']+[int]$seen['AdminCutPending'] -lt 1){ 'no change was cut off' })
                    $round='TweakHold=8040,AdminHold=8040,TweakKeep=8040,AdminKeep=8040'
                    $cut='TweakRecover=8040,AdminRecover=8040'
                    if($gaps.Count -or ($Evidence.Tweaks -join ',') -cne "$round,$round,$round,TweakHard=8040,AdminHard=8040,$cut,$cut" -or
                        @($Evidence.Activity30 -cmatch '^(User|Admin)(Fail|Left|Drift)').Count){ throw "Incomplete hard verification $($gaps -join ', ')" }
                }
                $chaosOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -cin 'ChaosOnly','ChaosAllOnly'
                if ($chaosOnly) {
                    $wide=$Evidence.Scope -ceq 'ChaosAllOnly'
                    $seen=@{}; foreach($line in $Evidence.Activity30){ $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
                    $base=[int]$seen['UserShellBase']
                    $gaps=@(if(($base -band 3) -ne 3 -or ([int]$seen['UserShellEnd'] -band $base) -ne $base){ 'desktop' }
                        if($seen['UserChaosHealth'] -ne 1){ 'health' }
                        if($seen['UserChaosSettings'] -ne 1){ 'settings' }
                        if($Evidence.PowerCuts -ne 2){ 'power cuts' }
                        foreach($side in 'User','Admin'){
                            if($seen["${side}ChaosRounds"] -ne 8 -or $seen["${side}ChaosSteps"] -lt 200){ "$side steps" }
                            if($seen["${side}ChaosCount"] -lt 1 -or $seen["${side}ChaosBack"] -ne $seen["${side}ChaosCount"]){ "$side undo" }
                            if($wide){
                                # Nearly all high-risk options must really have been switched, and there must be a full set of them.
                                if($seen["${side}ChaosHigh"] -lt $(if($side -eq 'User'){4}else{25}) -or $seen["${side}ChaosTried"] -lt 0.75*$seen["${side}ChaosHigh"]){ "$side high risk" }
                            }
                            if($seen["${side}Harm"] -ne $(if($side -eq 'User'){8}else{9}) -or $seen["${side}HarmFail"] -ne 0){ "$side damage" }
                        })
                    $wanted=@(1..8 | ForEach-Object { 'TweakChaos=8040','AdminChaos=8040' })+@('TweakChaosEnd=8040','AdminChaosEnd=8040','TweakHarm=8040','AdminHarm=8040','TweakChaosDone=8040')
                    if($wide){ $wanted=@('TweakChaosWide=8040','AdminChaosWide=8040')+@($wanted | Select-Object -Skip 2) }
                    if($gaps.Count -or ($Evidence.Tweaks -join ',') -cne ($wanted -join ',')){ throw "Incomplete chaos evidence $($gaps -join ', ')" }
                }
                $fourOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -cin $labRounds
                if ($fourOnly) {
                    $gaps=@(Get-LabRoundGaps $Evidence)
                    if ($gaps.Count) { throw "Incomplete round $($gaps -join ', ')" }
                }
                $levelsOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'LevelsOnly'
                if ($levelsOnly) {
                    $seen=@{}; foreach($line in $Evidence.Activity30){ $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
                    $gaps=@(foreach($state in 'Before','Light','Medium','Heavy','After'){
                            if($seen["UserIdle${state}Count"] -lt 1 -or $seen["UserIdle${state}MiB"] -lt 1 -or $null -eq $seen["UserIdle${state}Cpu"] -or $seen["UserIdle${state}Health"] -ne 1){ "sample $state" }
                        }
                        foreach($state in 'Light','Medium','Heavy','After'){
                            if($state -ne 'After' -and $seen["UserLevel${state}Settings"] -lt 1){ "settings $state" }
                            foreach($side in 'User','Admin'){ if($seen["${side}Level${state}Count"] -lt 1 -or $seen["${side}Level${state}On"] -ne $seen["${side}Level${state}Count"]){ "$side $state" } }
                        })
                    if($gaps.Count -or ($Evidence.Tweaks -join ',') -cne ('TweakIdle=8040'+',TweakLevel=8040,AdminLevel=8040,TweakIdle=8040'*4)){ throw "Incomplete level measurement $($gaps -join ', ')" }
                }
                $setupOnly = $Evidence.Contains('Scope') -and $Evidence.Scope -ceq 'SetupOnly'
                if ($setupOnly) {
                    $gaps=@(Get-LabSetupGaps $Evidence)
                    if ($gaps.Count) { throw "Incomplete installer verification $($gaps -join ', ')" }
                }
                if (!$setupOnly -and !$tweaksOnly -and !$bulkOnly -and !$hardOnly -and !$cutsOnly -and !$levelsOnly -and !$chaosOnly -and !$fourOnly -and $Evidence.Contains('Activity30') -and (!$Evidence.Rebooted -or $Evidence.Before30 -ne 8030 -or
                    $Evidence.After30 -ne 8030 -or $Evidence.Activity30 -notcontains 'Persistence=1' -or
                    $Evidence.Activity30 -notcontains 'SettingsRestored=1' -or $Evidence.Activity30 -notcontains 'Cleared=1' -or
                    ($Evidence.Contains('Version') -and $Evidence.Version -in '0.39.0.0','0.40.0.0','1.0.0.0' -and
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
