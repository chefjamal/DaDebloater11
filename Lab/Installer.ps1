# The public installer inside the disposable guest: install, use, update while the app is open, repeat, refused downgrade, uninstall.
$setupStages='SetupPages','AdminSetup','SetupAsk','SetupLeave','SetupAfter','AdminSetupEnd','SetupKill','SetupRecover','SetupUpdate'
$setupSteps='Older=Installed','Update=Installed','Again=Installed','Downgrade=Refused','Remove=Removed'

# The 0.39 that people have today, with the digest that GitHub shows for it. It must notice the next version.
$published='DaDebloater11-0.39.0-preview-x64-Standalone-Unsigned.exe'
$publishedDigest='2A51EC629B1531162AFB430437D769215809ECEDD068A5CCCF7E57F1CA255CF7'
function Confirm-LabPublished([string]$Path) {
    $file=Get-Item -LiteralPath $Path -ErrorAction SilentlyContinue
    if (!$file) { throw "Save the published $published in artifacts/published first" }
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint -or $file.Length -gt 200MB -or (Get-FileHash -LiteralPath $file.FullName).Hash -cne $publishedDigest) { throw 'Not the published 0.39' }
    $file.FullName
}

# Both packages come from one Build-Installer.ps1 -LabFixture run, with the unpacked app next to them.
function Confirm-LabSetup([string]$Folder,[string]$Digest,[string]$OlderDigest) {
    if ($Digest -notmatch '^[a-fA-F0-9]{64}$' -or $OlderDigest -notmatch '^[a-fA-F0-9]{64}$' -or $Digest -eq $OlderDigest) { throw 'Expected two pinned installer digests' }
    $current=@(Get-ChildItem -LiteralPath $Folder -File -Filter 'DaDebloater11-*-x64-Setup-Unsigned.msi')
    $older=@(Get-ChildItem -LiteralPath $Folder -File -Filter 'DaDebloater11-0.0.1-x64-Setup-LabOnly.msi')
    if ($current.Count -ne 1 -or $older.Count -ne 1 -or $current[0].Name -cnotmatch '^DaDebloater11-(\d+\.\d+\.\d+)(?:-preview)?-x64-Setup-Unsigned\.msi$') { throw 'Expected one installer and its older test copy' }
    $version=$Matches[1]
    foreach ($pair in @(@($current[0],$Digest),@($older[0],$OlderDigest))) {
        if ($pair[0].Attributes -band [IO.FileAttributes]::ReparsePoint -or $pair[0].Length -gt 200MB -or (Get-FileHash -LiteralPath $pair[0].FullName).Hash -ne $pair[1]) { throw 'Installer digest mismatch' }
    }
    $files=@(Get-ChildItem -LiteralPath (Join-Path $Folder 'App') -File -Force)
    if ($files.Count -lt 100 -or 'DaDebloater11.Admin.exe' -cnotin $files.Name) { throw 'Missing unpacked app for comparison' }
    @{ Current=$current[0].FullName; Older=$older[0].FullName; Digest=$Digest; OlderDigest=$OlderDigest; Version=$version
       Files=@($files | Sort-Object Name -Culture '' | ForEach-Object { "$($_.Name)|$((Get-FileHash -LiteralPath $_.FullName).Hash)" }) }
}

$guestMsi = {
    param($tag,$name,$digest,$remove)
    $ErrorActionPreference='Stop'
    $pc=Get-CimInstance Win32_ComputerSystem
    if ($tag -cnotmatch '^[a-f0-9]{32}$' -or $name -cnotin 'current','older' -or $pc.Model -ne 'Virtual Machine' -or $pc.Manufacturer -ne 'Microsoft Corporation' -or
        $pc.PartOfDomain -or !(Test-Path "HKLM:\SOFTWARE\DaDebloater11Lab-$tag")) { throw 'Unexpected guest' }
    $folder="$env:ProgramData\DaDebloater11Lab-$tag"
    if ((Get-FileHash -LiteralPath "$folder\$name.msi").Hash -ne $digest) { throw 'Guest installer mismatch' }
    $log="$folder\msi-$([guid]::NewGuid().ToString('N')).log"
    $run=Start-Process "$env:SystemRoot\System32\msiexec.exe" -ArgumentList $(if ($remove) {'/x'} else {'/i'}),"`"$folder\$name.msi`"",'/qn','/norestart','/L*v',"`"$log`"" -PassThru
    $null=$run.Handle # Keeps the exit code readable.
    if (!$run.WaitForExit(600000)) { throw 'Setup did not finish in ten minutes' }
    [string]$run.ExitCode
    # Only the lines that explain a failure, for the private run log.
    if ($run.ExitCode -notin 0,3010) { Get-Content -LiteralPath $log | Select-String 'Return value 3|Error \d{4}|newer version' | Select-Object -Last 8 | ForEach-Object { "$_" } }
}
$guestSetupState = {
    $folder="$env:ProgramFiles\DaDebloater11 Desktop"
    [pscustomobject]@{
        Files=@(if (Test-Path -LiteralPath $folder) { Get-ChildItem -LiteralPath $folder -Recurse -File -Force | Sort-Object Name -Culture '' | ForEach-Object { "$($_.Name)|$((Get-FileHash -LiteralPath $_.FullName).Hash)" } })
        Folder=Test-Path -LiteralPath $folder
        Shortcut=Test-Path -LiteralPath "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\DaDebloater11.lnk"
        Versions=@(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue | Where-Object { $_.PSObject.Properties['DisplayName'] -and $_.DisplayName -ceq 'DaDebloater11' } | ForEach-Object { [string]$_.DisplayVersion })
        Open=@(Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue).Count
    }
}
# The guest runs Windows PowerShell and the host PowerShell 7. They sort the same names differently, so order never counts.
function Get-LabFileGaps([string[]]$Found,[string[]]$Expected) {
    $left=[Collections.Generic.HashSet[string]]::new([string[]]@($Found),[StringComparer]::Ordinal)
    $right=[Collections.Generic.HashSet[string]]::new([string[]]@($Expected),[StringComparer]::Ordinal)
    if (@($Found).Count -ne $left.Count -or @($Expected).Count -ne $right.Count) { 'the same file twice' }
    @($Found | Where-Object { !$right.Contains($_) } | ForEach-Object { "unexpected $($_.Split('|')[0])" })
    @($Expected | Where-Object { !$left.Contains($_) } | ForEach-Object { "missing $($_.Split('|')[0])" })
}
# Installed, Refused, Removed or what is wrong. A refusal must leave the installed version exactly as it was.
function Get-LabSetupResult($State,[int]$Code,[string[]]$Files,[string]$Version,[switch]$Removed,[switch]$Refused) {
    if ($Removed) {
        if ($Code -notin 0,3010) { return "Exit$Code" }
        return $(if ($State.Folder -or $State.Shortcut -or @($State.Versions).Count) { 'Leftovers' } else { 'Removed' })
    }
    if ($Refused -ne ($Code -eq 1603)) { return "Exit$Code" }
    if (!$Refused -and $Code -notin 0,3010) { return "Exit$Code" }
    if (!$State.Shortcut) { return 'NoShortcut' }
    if ((@($State.Versions) -join ',') -cne $Version) { return 'WrongVersion' }
    if (@(Get-LabFileGaps $State.Files $Files).Count) { return 'WrongFiles' }
    if ($Refused) { 'Refused' } else { 'Installed' }
}

function Invoke-SetupRun($Session,$Setup) {
    $folder="C:\ProgramData\DaDebloater11Lab-$tag"
    Copy-Item -LiteralPath $Setup.Current -Destination "$folder\current.msi" -ToSession $Session
    Copy-Item -LiteralPath $Setup.Older -Destination "$folder\older.msi" -ToSession $Session
    Copy-Item -LiteralPath $Setup.Published -Destination "$folder\published.exe" -ToSession $Session
    function Step([string]$Name,[string]$File,[string]$Version,[switch]$Removed,[switch]$Refused,[switch]$Later) {
        Write-LabStage "Setup step $Name"
        $lines=@(Invoke-Command -Session $Session -ScriptBlock $guestMsi -ArgumentList $tag,$File,$(if ($File -eq 'older') {$Setup.OlderDigest} else {$Setup.Digest}),([bool]$Removed))
        $lines | Select-Object -Skip 1 | ForEach-Object { Write-LabStage "  setup · $_" }
        Write-LabStage "  setup · exit $($lines[0])"
        if ($Later) { return [int]$lines[0] }
        Check $Name ([int]$lines[0]) $Version -Removed:$Removed -Refused:$Refused
    }
    function Check([string]$Name,[int]$Code,[string]$Version,[switch]$Removed,[switch]$Refused) {
        $state=Invoke-Command -Session $Session -ScriptBlock $guestSetupState
        $said=Get-LabSetupResult $state $Code $Setup.Files $Version -Removed:$Removed -Refused:$Refused
        $evidence.Setup += "$Name=$said"
        Write-LabStage "Setup step $Name · $said"
        if ($said -ceq 'WrongFiles') { Get-LabFileGaps $state.Files $Setup.Files | Select-Object -First 12 | ForEach-Object { Write-LabStage "  setup · $_" } }
        if ($said -cnotin 'Installed','Refused','Removed') { throw "Setup step $Name ended with $said" }
    }
    Step 'Older' 'older' '0.0.1'
    Invoke-TweakStage $Session 'SetupPages'
    Invoke-TweakStage $Session 'AdminSetup'
    # Answers the app's own questions in the background. The person at the guest answers the ones from Windows.
    $null=Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,'AdminHelp','',$signer.Thumbprint
    Write-LabStage 'Please look at the guest now. Notes there say what to choose. Windows asks eight times.'
    Invoke-TweakStage $Session 'SetupAsk'
    Invoke-TweakStage $Session 'SetupLeave'
    if ((Invoke-Command -Session $Session -ScriptBlock $guestSetupState).Open -ne 1) { throw 'The app must be open for the update test' }
    $code=Step 'Update' 'current' $Setup.Version -Later
    $evidence.UpdateCode=$code
    # Files in use are replaced at the next start, so the result is read after it.
    $Session=Restart-LabGuest $Session
    Check 'Update' $code $Setup.Version
    Invoke-TweakStage $Session 'SetupAfter'
    Invoke-TweakStage $Session 'AdminSetupEnd'
    # An app removal that is killed eight times, then one power cut while Windows removes it.
    Invoke-TweakStage $Session 'SetupKill'
    Enable-LabBootLog $Session
    $Session=Stop-LabPower $Session 'SetupLoop'
    $evidence.PowerCuts++
    Invoke-TweakStage $Session 'SetupRecover'
    # The guest stays offline. A server inside it answers in place of GitHub.
    $null=Invoke-Command -Session $Session -ScriptBlock $guestSoftware -ArgumentList $tag,'AdminServe','',$signer.Thumbprint
    Invoke-TweakStage $Session 'SetupUpdate'
    Step 'Again' 'current' $Setup.Version
    Step 'Downgrade' 'older' $Setup.Version -Refused
    Step 'Remove' 'current' '' -Removed
    $Session
}

# Used by Cycle.ps1. Everything must be there, and the control must prove that the planted file check works.
function Get-LabSetupGaps($Evidence) {
    $seen=@{}; foreach ($line in $Evidence.Activity30) { $part=$line -split '='; $seen[$part[0]]=[int]$part[1] }
    foreach ($name in 'Opened','Unlocked','RecommendedBack','StartupOff','StartupBack','RestoreBack','Closed','StarterRefuses','PlantControl','PlantIgnored','DriveNo','DriveYes','TweakYes','OptimizeYes','OptimizeSaved',
        'TaskOff','TaskKept','TaskQuiet','TaskBack','TaskStarts','RemovalSafe','CutSafe','CutBack','CutHealth','UpdateOld','UpdateNow',
        'LeftOpen','AfterUnlocked','AfterKept','AfterClosed','AfterBack','AfterHealth') { if ($seen["Setup$name"] -ne 1) { $name } }
    if ($seen['SetupRecommendedCount'] -lt 1 -or $seen['SetupRecommendedOn'] -ne $seen['SetupRecommendedCount']) { 'Recommended' }
    # Four switches, because a guest has no battery.
    if ($seen['SetupLookCount'] -lt 4 -or @('On','Kept','Back' | Where-Object { $seen["SetupLook$_"] -ne $seen['SetupLookCount'] }).Count) { 'Look & feel' }
    if ($seen['SetupAppsCount'] -lt 1 -or @('Gone','Stayed','Back' | Where-Object { $seen["SetupApps$_"] -ne $seen['SetupAppsCount'] }).Count) { 'apps with a level' }
    # At least one kill must leave something behind, or Restore was never needed.
    if ($seen['SetupRemovalKills'] -ne 8 -or $seen['SetupRemovalPending'] -lt 1 -or $seen['SetupRemovalKinds'] -lt 1 -or $seen['SetupRemovalShown'] -ne $seen['SetupRemovalKinds']) { 'interrupted removal' }
    if ($Evidence.PowerCuts -ne 1 -or $null -eq $seen['SetupCutPending'] -or ($seen['SetupCutPending'] -eq 1 -and $seen['SetupCutShown'] -ne 1)) { 'power cut during removal' }
    if ($seen['SetupUpdateServed'] -ne 2) { 'update answers' }
    foreach ($level in 'Light','Medium','Heavy') {
        $count=$seen["SetupHome${level}Count"]
        if ($count -lt 1 -or $seen["SetupHome${level}On"] -ne $count -or $seen["SetupHome${level}Extra"] -ne 0 -or
            @('Answer','Settings','Health','Back' | Where-Object { $seen["SetupHome${level}$_"] -ne 1 }).Count) { "Home $level" }
        $count=$seen["AdminBulk${level}Count"]
        if ($count -lt 1 -or $seen["AdminBulk${level}On"] -ne $count -or $seen["AdminBulk${level}Back"] -ne $count -or $seen["AdminBulk${level}Health"] -ne 1) { "Starter $level" }
    }
    if ((@($Evidence.Setup) -join ',') -cne ($setupSteps -join ',')) { 'setup steps' }
    if ((@($Evidence.Tweaks) -join ',') -cne (($setupStages | ForEach-Object { "$_=8040" }) -join ',')) { 'stages' }
}
