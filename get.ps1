# Installs and opens DaDebloater11:  irm https://raw.githubusercontent.com/chefjamal/DaDebloater11/main/get.ps1 | iex
# It downloads one fixed installer from this repository, checks its SHA-256 and starts Windows Installer. Nothing else is downloaded or changed.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    $version = '1.0.0'
    $url = 'https://github.com/chefjamal/DaDebloater11/releases/download/v1.0.0/DaDebloater11-1.0.0-x64-Setup-Unsigned.msi'
    $sha256 = '79FCD23811F232890264A45167FE21874B47ED5C65F0069A940831E3FAB4D925'
    $app = Join-Path $env:ProgramFiles 'DaDebloater11 Desktop\DaDebloater11.exe'

    # Explorer opens the app with normal rights, also from an administrator window. The app does not run as administrator.
    function Open-App { Start-Process -FilePath (Join-Path $env:SystemRoot 'explorer.exe') -ArgumentList "`"$app`"" }

    $folder = $null
    $lock = $null
    try {
        if ([Environment]::OSVersion.Version.Build -lt 22000) { throw 'DaDebloater11 needs Windows 11.' }
        if (![Environment]::Is64BitProcess -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') { throw 'DaDebloater11 needs 64-bit PowerShell on an Intel or AMD PC.' }

        if (Test-Path -LiteralPath $app) {
            $found = (Get-Item -LiteralPath $app).VersionInfo.ProductVersion -replace '[-+].*$'
            if ($found -as [version] -and [version]$found -ge [version]$version) {
                Write-Host "DaDebloater11 $found is already installed. Opening it."
                Open-App
                return
            }
            if (Get-Process -Name DaDebloater11 -ErrorAction SilentlyContinue) { throw 'Close DaDebloater11 first, then run the command again.' }
        }

        $folder = Join-Path ([IO.Path]::GetTempPath()) ('DaDebloater11-' + [guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $folder
        $file = Join-Path $folder 'DaDebloater11.msi'
        Write-Host "Downloading DaDebloater11 $version (53 MB)..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing

        # The file stays open until setup is done, so nothing can swap it after the check.
        $lock = [IO.File]::Open($file, 'Open', 'Read', 'Read')
        if ((Get-FileHash -InputStream $lock -Algorithm SHA256).Hash -ne $sha256) { throw 'The download does not match the published file. Nothing was installed.' }

        Write-Host 'Checked. Installing. Windows asks for permission once.'
        $setup = Start-Process -FilePath (Join-Path $env:SystemRoot 'System32\msiexec.exe') -ArgumentList '/i', "`"$file`"", '/passive', '/norestart' -Wait -PassThru
        if ($setup.ExitCode -eq 1602) { throw 'Setup was canceled. Nothing was installed.' }
        if ($setup.ExitCode -notin 0, 3010) { throw "Setup did not finish (code $($setup.ExitCode))." }
        Write-Host 'Installed. Opening DaDebloater11. You find it in the Start menu from now on.'
        Open-App
    } catch {
        Write-Host "$($_.Exception.Message)" -ForegroundColor Red
        Write-Host 'Help: https://github.com/chefjamal/DaDebloater11/issues'
    } finally {
        if ($lock) { $lock.Dispose() }
        if ($folder -and (Test-Path -LiteralPath $folder)) { Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue }
    }
}
