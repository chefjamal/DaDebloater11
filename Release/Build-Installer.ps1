#Requires -Version 7.2
# Builds the Windows Installer package. Windows does the elevated copying itself, so no project code runs as administrator during setup.
# The only public package with administrator options. They work only from the protected folder it installs to.
[CmdletBinding()]
param([switch]$LabFixture) # Also writes an older version of the same files, for the update test in the test VM. Never published.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $version=([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+(-preview)?$') { throw 'Unexpected version' }
    $number=$version.Split('-')[0]
    $artifacts=[IO.Directory]::CreateDirectory((Join-Path $PWD 'artifacts'))
    if ($artifacts.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Redirected output' }
    $root=(New-Item -ItemType Directory -Path (Join-Path $artifacts.FullName ("Installer-$version-"+[guid]::NewGuid().ToString('N').Substring(0,8)))).FullName
    $app=Join-Path $root 'App'
    # Ordinary files, not a single file: that one unpacks libraries into a folder other programs can write to.
    # The analyzer keeps the package list identical to the standalone build, so both use one lock file.
    dotnet publish Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:EnableSingleFileAnalyzer=true -p:PublishTrimmed=false `
        -p:SatelliteResourceLanguages=en -p:DebugType=None -p:DebugSymbols=false -p:RestoreLockedMode=true "-p:ArtifactsPath=$root/build" `
        -p:NuGetLockFilePath=standalone.packages.lock.json -p:InstalledAdmin=true -o $app
    if ($LASTEXITCODE) { throw 'Installer publish failed' }
    # The native starter for the administrator step. Its linker looks for vswhere on the path.
    $tools="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
    $path=$env:PATH
    try {
        if (Test-Path -LiteralPath $tools) { $env:PATH="$path;$tools" }
        dotnet publish Elevate -c Release -p:RestoreLockedMode=true "-p:ArtifactsPath=$root/starter-build" -o "$root/Starter"
        if ($LASTEXITCODE) { throw 'Starter publish failed. It needs the Visual Studio C++ build tools.' }
    } finally { $env:PATH=$path }
    $starter=Get-Item -LiteralPath "$root/Starter/DaDebloater11.Admin.exe"
    if ($starter.Length -gt 8MB) { throw 'The starter must be native code' }
    Copy-Item -LiteralPath $starter.FullName -Destination $app
    # Outside Program Files it must refuse before it starts anything.
    $refused=Start-Process $starter.FullName -ArgumentList '--admin-apply','SysMain' -Wait -PassThru
    if ($refused.ExitCode -ne 2) { throw "The starter answered $($refused.ExitCode) outside its folder" }
    $files=@(Get-ChildItem -LiteralPath $app -File -Force | Sort-Object { $_.Name } -Culture '')
    if (Get-ChildItem -LiteralPath $app -Directory -Force) { throw 'Unexpected folder in the app' }
    foreach ($name in 'DaDebloater11.exe','DaDebloater11.dll','DaDebloater11.Admin.exe','Core.dll','Windows.dll') {
        if ((Get-Item -LiteralPath "$app/$name").VersionInfo.ProductVersion.Split('+')[0] -ne $version) { throw "Stale file $name" }
    }
    if (!(Test-Path -LiteralPath "$app/coreclr.dll")) { throw 'The app must bring its own runtime' }
    $code=[Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes("$app/Windows.dll"))
    if ($code.Contains('DaDebloater11LabAdmin') -or !$code.Contains('DaDebloater11InstalledAdmin')) { throw 'Unexpected administrator access marker' }

    # The file name in the cabinet is the File key, in Sequence order.
    $keys=@{}; $i=0
    $list=@('.OPTION EXPLICIT','.Set CabinetNameTemplate=App.cab',".Set DiskDirectoryTemplate=`"$root`"",".Set RptFileName=`"$root\cab.rpt`"",".Set InfFileName=`"$root\cab.inf`"",
        '.Set MaxDiskSize=0','.Set CabinetFileCountThreshold=0','.Set FolderFileCountThreshold=0','.Set FolderSizeThreshold=0','.Set Cabinet=on','.Set Compress=on',
        '.Set CompressionType=LZX','.Set CompressionMemory=21','.Set UniqueFiles=on')
    foreach ($file in $files) { $i++; $keys[$file.Name]="F$($i.ToString('0000'))"; $list+="`"$($file.FullName)`" $($keys[$file.Name])" }
    Set-Content -LiteralPath "$root/cab.ddf" -Value $list -Encoding ascii
    & "$env:SystemRoot\System32\makecab.exe" /V0 /F "$root/cab.ddf" | Out-Null
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath "$root/App.cab")) { throw 'Cabinet build failed' }

    Add-Type -Path "$PSScriptRoot/MsiWriter.cs"
    $label="DaDebloater11-$version-x64-Setup-Unsigned"
    $msi=Join-Path $root "$label.msi"
    # Never change these two. Windows finds older versions and shared parts through them.
    $upgrade='{7B0B8A53-6F0E-4B53-9B0C-2E5F1D1C40AE}'
    function Get-ComponentId([string]$name) {
        $hash=[Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($upgrade+'|'+$name.ToLowerInvariant()))[0..15]
        $hash[7]=($hash[7] -band 0x0F) -bor 0x50; $hash[8]=($hash[8] -band 0x3F) -bor 0x80
        [guid]::new([byte[]]$hash).ToString('B').ToUpperInvariant()
    }
    $db=[MsiWriter]::new($msi,$true)
    try {
        foreach ($table in @(
            'Property (`Property` CHAR(72) NOT NULL, `Value` LONGCHAR NOT NULL LOCALIZABLE PRIMARY KEY `Property`)'
            'Directory (`Directory` CHAR(72) NOT NULL, `Directory_Parent` CHAR(72), `DefaultDir` CHAR(255) NOT NULL LOCALIZABLE PRIMARY KEY `Directory`)'
            'Component (`Component` CHAR(72) NOT NULL, `ComponentId` CHAR(38), `Directory_` CHAR(72) NOT NULL, `Attributes` SHORT NOT NULL, `Condition` CHAR(255), `KeyPath` CHAR(72) PRIMARY KEY `Component`)'
            'Feature (`Feature` CHAR(38) NOT NULL, `Feature_Parent` CHAR(38), `Title` CHAR(64) LOCALIZABLE, `Description` CHAR(255) LOCALIZABLE, `Display` SHORT, `Level` SHORT NOT NULL, `Directory_` CHAR(72), `Attributes` SHORT NOT NULL PRIMARY KEY `Feature`)'
            'FeatureComponents (`Feature_` CHAR(38) NOT NULL, `Component_` CHAR(72) NOT NULL PRIMARY KEY `Feature_`, `Component_`)'
            'File (`File` CHAR(72) NOT NULL, `Component_` CHAR(72) NOT NULL, `FileName` CHAR(255) NOT NULL LOCALIZABLE, `FileSize` LONG NOT NULL, `Version` CHAR(72), `Language` CHAR(20), `Attributes` SHORT, `Sequence` LONG NOT NULL PRIMARY KEY `File`)'
            'MsiFileHash (`File_` CHAR(72) NOT NULL, `Options` SHORT NOT NULL, `HashPart1` LONG NOT NULL, `HashPart2` LONG NOT NULL, `HashPart3` LONG NOT NULL, `HashPart4` LONG NOT NULL PRIMARY KEY `File_`)'
            'Media (`DiskId` SHORT NOT NULL, `LastSequence` LONG NOT NULL, `DiskPrompt` CHAR(64) LOCALIZABLE, `Cabinet` CHAR(255), `VolumeLabel` CHAR(32), `Source` CHAR(72) PRIMARY KEY `DiskId`)'
            'Icon (`Name` CHAR(72) NOT NULL, `Data` OBJECT NOT NULL PRIMARY KEY `Name`)'
            'Shortcut (`Shortcut` CHAR(72) NOT NULL, `Directory_` CHAR(72) NOT NULL, `Name` CHAR(128) NOT NULL LOCALIZABLE, `Component_` CHAR(72) NOT NULL, `Target` CHAR(72) NOT NULL, `Arguments` CHAR(255), `Description` CHAR(255) LOCALIZABLE, `Hotkey` SHORT, `Icon_` CHAR(72), `IconIndex` SHORT, `ShowCmd` SHORT, `WkDir` CHAR(72) PRIMARY KEY `Shortcut`)'
            'Upgrade (`UpgradeCode` CHAR(38) NOT NULL, `VersionMin` CHAR(20), `VersionMax` CHAR(20), `Language` CHAR(255), `Attributes` LONG NOT NULL, `Remove` CHAR(255), `ActionProperty` CHAR(72) NOT NULL PRIMARY KEY `UpgradeCode`, `VersionMin`, `VersionMax`, `Language`, `Attributes`)'
            'CustomAction (`Action` CHAR(72) NOT NULL, `Type` SHORT NOT NULL, `Source` CHAR(72), `Target` CHAR(255) PRIMARY KEY `Action`)'
            'LaunchCondition (`Condition` CHAR(255) NOT NULL, `Description` CHAR(255) NOT NULL LOCALIZABLE PRIMARY KEY `Condition`)'
            'AppSearch (`Property` CHAR(72) NOT NULL, `Signature_` CHAR(72) NOT NULL PRIMARY KEY `Property`, `Signature_`)'
            'RegLocator (`Signature_` CHAR(72) NOT NULL, `Root` SHORT NOT NULL, `Key` CHAR(255) NOT NULL, `Name` CHAR(255), `Type` SHORT PRIMARY KEY `Signature_`)'
            'Signature (`Signature` CHAR(72) NOT NULL, `FileName` CHAR(255) NOT NULL, `MinVersion` CHAR(20), `MaxVersion` CHAR(20), `MinSize` LONG, `MaxSize` LONG, `MinDate` LONG, `MaxDate` LONG, `Languages` CHAR(255) PRIMARY KEY `Signature`)'
            'InstallExecuteSequence (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
            'InstallUISequence (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
            'AdminExecuteSequence (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
        )) { $db.Run("CREATE TABLE $table") }

        $properties=[ordered]@{ ProductCode=[guid]::NewGuid().ToString('B').ToUpperInvariant(); UpgradeCode=$upgrade; ProductName='DaDebloater11'; ProductVersion=$number; Manufacturer='DaDebloater11'; ProductLanguage='1033'
            ALLUSERS='1'; REINSTALLMODE='amus'; ARPNOMODIFY='1'; ARPPRODUCTICON='App.ico'; ARPURLINFOABOUT='https://github.com/chefjamal/DaDebloater11'
            ARPCOMMENTS='Undo your changes in the app before you uninstall it.'; SecureCustomProperties='OLDERFOUND;NEWERFOUND' }
        foreach ($item in $properties.GetEnumerator()) { $db.Run('INSERT INTO `Property` (`Property`,`Value`) VALUES (?,?)',[object[]]@($item.Key,$item.Value)) }
        foreach ($folder in @(,@('TARGETDIR',$null,'SourceDir')+,@('ProgramFiles64Folder','TARGETDIR','.')+,@('INSTALLFOLDER','ProgramFiles64Folder','DADEBL~1|DaDebloater11 Desktop')+,@('ProgramMenuFolder','TARGETDIR','.'))) {
            $db.Run('INSERT INTO `Directory` (`Directory`,`Directory_Parent`,`DefaultDir`) VALUES (?,?,?)',[object[]]$folder)
        }
        $db.Run('INSERT INTO `Feature` (`Feature`,`Title`,`Display`,`Level`,`Attributes`) VALUES (?,?,?,?,?)',[object[]]@('App','DaDebloater11',1,1,24))
        $i=0
        foreach ($file in $files) {
            $i++; $key=$keys[$file.Name]; $component="C$key"
            $ending=$file.Extension.TrimStart('.').ToUpperInvariant(); if ($ending.Length -gt 3) { $ending=$ending.Substring(0,3) }
            $db.Run('INSERT INTO `Component` (`Component`,`ComponentId`,`Directory_`,`Attributes`,`KeyPath`) VALUES (?,?,?,?,?)',[object[]]@($component,(Get-ComponentId $file.Name),'INSTALLFOLDER',256,$key))
            $db.Run('INSERT INTO `FeatureComponents` (`Feature_`,`Component_`) VALUES (?,?)',[object[]]@('App',$component))
            $about=[MsiWriter]::Version($file.FullName)
            $db.Run('INSERT INTO `File` (`File`,`Component_`,`FileName`,`FileSize`,`Version`,`Language`,`Attributes`,`Sequence`) VALUES (?,?,?,?,?,?,?,?)',
                [object[]]@($key,$component,"$key.$ending|$($file.Name)",[int]$file.Length,$(if ($about) { $about[0] }),$(if ($about -and $about[1]) { $about[1] }),512,$i))
            if (!$about) { $db.Run('INSERT INTO `MsiFileHash` (`File_`,`Options`,`HashPart1`,`HashPart2`,`HashPart3`,`HashPart4`) VALUES (?,?,?,?,?,?)',[object[]](@($key,0)+[MsiWriter]::Hash($file.FullName))) }
        }
        $db.Run('INSERT INTO `Media` (`DiskId`,`LastSequence`,`Cabinet`) VALUES (?,?,?)',[object[]]@(1,$i,'#App.cab'))
        $db.Run('INSERT INTO `_Streams` (`Name`,`Data`) VALUES (?,?)',[object[]]@('App.cab',[IO.FileInfo]"$root/App.cab"))
        $db.Run('INSERT INTO `Icon` (`Name`,`Data`) VALUES (?,?)',[object[]]@('App.ico',[IO.FileInfo]"$PWD/Desktop/App.ico"))
        $image=$keys['DaDebloater11.exe']
        $db.Run('INSERT INTO `Shortcut` (`Shortcut`,`Directory_`,`Name`,`Component_`,`Target`,`Description`,`WkDir`) VALUES (?,?,?,?,?,?,?)',
            [object[]]@('StartMenu','ProgramMenuFolder','DADEBL~1|DaDebloater11',"C$image","[#$image]",'Clean up Windows 11','INSTALLFOLDER'))
        # Same or older version: replace it. Newer version: stop.
        $db.Run('INSERT INTO `Upgrade` (`UpgradeCode`,`VersionMin`,`VersionMax`,`Attributes`,`ActionProperty`) VALUES (?,?,?,?,?)',[object[]]@($upgrade,'0.0.0',$number,0x301,'OLDERFOUND'))
        $db.Run('INSERT INTO `Upgrade` (`UpgradeCode`,`VersionMin`,`Attributes`,`ActionProperty`) VALUES (?,?,?,?)',[object[]]@($upgrade,$number,2,'NEWERFOUND'))
        $db.Run('INSERT INTO `AppSearch` (`Property`,`Signature_`) VALUES (?,?)',[object[]]@('WINBUILD','WindowsBuild'))
        $db.Run('INSERT INTO `RegLocator` (`Signature_`,`Root`,`Key`,`Name`,`Type`) VALUES (?,?,?,?,?)',[object[]]@('WindowsBuild',2,'SOFTWARE\Microsoft\Windows NT\CurrentVersion','CurrentBuildNumber',18))
        $db.Run('INSERT INTO `LaunchCondition` (`Condition`,`Description`) VALUES (?,?)',[object[]]@('Installed OR WINBUILD >= 22000','DaDebloater11 needs Windows 11.'))
        $db.Run('INSERT INTO `CustomAction` (`Action`,`Type`,`Target`) VALUES (?,?,?)',[object[]]@('StopDowngrade',19,'A newer version of DaDebloater11 is already installed.'))
        # Opens the app after setup, from the part of setup that runs as the signed-in user and not as administrator.
        $db.Run('INSERT INTO `CustomAction` (`Action`,`Type`,`Source`,`Target`) VALUES (?,?,?,?)',[object[]]@('OpenApp',210,$image,''))
        $steps=@{
            InstallExecuteSequence=@(@('FindRelatedProducts',$null,25),@('AppSearch',$null,50),@('LaunchConditions',$null,100),@('StopDowngrade','NEWERFOUND',150),@('ValidateProductID',$null,700),@('CostInitialize',$null,800),@('FileCost',$null,900),
                @('CostFinalize',$null,1000),@('MigrateFeatureStates',$null,1200),@('InstallValidate',$null,1400),@('InstallInitialize',$null,1500),@('RemoveExistingProducts',$null,1510),@('ProcessComponents',$null,1600),
                @('UnpublishFeatures',$null,1800),@('RemoveShortcuts',$null,3200),@('RemoveFiles',$null,3500),@('InstallFiles',$null,4000),@('CreateShortcuts',$null,4500),
                @('RegisterUser',$null,6000),@('RegisterProduct',$null,6100),@('PublishFeatures',$null,6300),@('PublishProduct',$null,6400),@('InstallFinalize',$null,6600))
            InstallUISequence=@(@('FindRelatedProducts',$null,25),@('AppSearch',$null,50),@('LaunchConditions',$null,100),@('StopDowngrade','NEWERFOUND',150),@('ValidateProductID',$null,700),@('CostInitialize',$null,800),@('FileCost',$null,900),
                @('CostFinalize',$null,1000),@('MigrateFeatureStates',$null,1200),@('ExecuteAction',$null,1300),@('OpenApp','NOT Installed',1310))
            AdminExecuteSequence=@(@('CostInitialize',$null,800),@('FileCost',$null,900),@('CostFinalize',$null,1000),@('InstallValidate',$null,1400),@('InstallInitialize',$null,1500),@('InstallAdminPackage',$null,3900),@('InstallFiles',$null,4000),@('InstallFinalize',$null,6600))
        }
        foreach ($table in $steps.Keys) { foreach ($step in $steps[$table]) { $db.Run("INSERT INTO ``$table`` (``Action``,``Condition``,``Sequence``) VALUES (?,?,?)",[object[]]$step) } }
        $db.Describe('Installation Database',"DaDebloater11 $number",'DaDebloater11',[guid]::NewGuid().ToString('B').ToUpperInvariant())
        $db.Commit()
    } finally { $db.Dispose() }

    # A rehearsal resolves the folders and conditions without installing. The app accepts administrator changes only from this exact folder.
    $plan=[MsiWriter]::Rehearse($msi,'INSTALLFOLDER','WINBUILD')
    $build=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').CurrentBuildNumber
    if ($plan[0] -cne "$env:ProgramFiles\DaDebloater11 Desktop\" -or $plan[1] -cne $build) { throw "Unexpected installation plan: $($plan -join ', ')" }
    # A build machine older than Windows 11 must be refused.
    if ($plan[2] -cne $(if ([int]$build -ge 22000) { 'allowed' } else { 'refused' })) { throw "Setup is $($plan[2]) on build $build" }

    # An administrative install only unpacks. Every file must come back unchanged, with nothing added.
    $check=Join-Path $root 'Verified'
    $run=Start-Process "$env:SystemRoot\System32\msiexec.exe" -ArgumentList '/a',"`"$msi`"",'/qn',"TARGETDIR=`"$check`"",'/L*v',"`"$root\unpack.log`"" -Wait -PassThru
    if ($run.ExitCode) { throw "Unpack check failed with $($run.ExitCode). See $root\unpack.log" }
    $unpacked=@(Get-ChildItem -LiteralPath $check -Recurse -File | Where-Object Extension -ne '.msi')
    if ($unpacked.Count -ne $files.Count) { throw "Expected $($files.Count) files, found $($unpacked.Count)" }
    foreach ($file in $unpacked) {
        if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $app $file.Name)).Hash) { throw "Changed file $($file.Name)" }
    }
    if ($LabFixture) {
        $older=Join-Path $root 'DaDebloater11-0.0.1-x64-Setup-LabOnly.msi'
        Copy-Item -LiteralPath $msi -Destination $older
        $db=[MsiWriter]::Edit($older)
        try {
            $db.Run('UPDATE `Property` SET `Value`=? WHERE `Property`=?',[object[]]@('0.0.1','ProductVersion'))
            $db.Run('UPDATE `Property` SET `Value`=? WHERE `Property`=?',[object[]]@([guid]::NewGuid().ToString('B').ToUpperInvariant(),'ProductCode'))
            $db.Run('DELETE FROM `Upgrade`')
            $db.Run('INSERT INTO `Upgrade` (`UpgradeCode`,`VersionMin`,`VersionMax`,`Attributes`,`ActionProperty`) VALUES (?,?,?,?,?)',[object[]]@($upgrade,'0.0.0','0.0.1',0x301,'OLDERFOUND'))
            $db.Run('INSERT INTO `Upgrade` (`UpgradeCode`,`VersionMin`,`Attributes`,`ActionProperty`) VALUES (?,?,?,?)',[object[]]@($upgrade,'0.0.1',2,'NEWERFOUND'))
            $db.Describe('Installation Database','DaDebloater11 0.0.1','DaDebloater11',[guid]::NewGuid().ToString('B').ToUpperInvariant())
            $db.Commit()
        } finally { $db.Dispose() }
        Write-Output "Test VM only: $((Get-FileHash -LiteralPath $older).Hash)  $older"
    }
    $hash=(Get-FileHash -LiteralPath $msi).Hash
    "$hash  $label.msi" | Set-Content -LiteralPath "$msi.sha256" -Encoding ascii
    Write-Output "$($files.Count) files, $([math]::Round((Get-Item $msi).Length/1MB,1)) MB"
    Write-Output "$hash  $msi"
}
finally { Pop-Location }
