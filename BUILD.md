# Build and test DaDebloater11

## Standalone EXE and installer

After the normal tests run `./Release/Build-Standalone.ps1` and `./Release/Build-Installer.ps1` in PowerShell 7 from the repository root. The installer is described in [RELEASE.md](RELEASE.md#installer). The first script uses separate standalone lock files and writes a self-contained win-x64 executable plus SHA-256 checksum under artifacts. The executable extracts native runtime components on launch. Keep the framework-dependent ZIP and the standalone build separate.


For the ready-to-run ZIP, see the [download and setup guide](README.md#first-run). The application uses C# and WPF on .NET 10.

## Local development

Use Windows x64, PowerShell 7 and the .NET 10 SDK (tested with 10.0.405). The first restore needs Microsoft's Windows SDK reference pack via NuGet or a populated cache. Keep Microsoft.Windows.SDK.NET.dll and WinRT.Runtime.dll with the portable application. From the project root run

```powershell
dotnet restore --locked-mode
dotnet build -m:1 -c Debug --no-restore
dotnet run --project Tests --no-build
dotnet run --project Desktop --no-build
dotnet build -m:1 -c Release --no-restore
dotnet run --project Tests -c Release --no-build -- --scan --ui
./Release/Test-Release.ps1
./Lab/Test-Lab.ps1
./Package.ps1 -Mode Unsigned
```

Tests is a console harness that exits nonzero on failure. The optional --scan reads the local PC and cached update catalog and tests loopback. The --ui switch opens the desktop briefly. CI uses synthetic operations and non-destructive local checks. Package.ps1 creates a framework-dependent ZIP and checksum in artifacts after the Release build. The ZIP is generated locally. See PROJECT_SPEC.md, SECURITY.md, TWEAKS.md, ROADMAP.md and QA.md for design, evidence and release gates.

The [isolated lab workflow](Lab/README.md) verified installation, an in-place MSIX revision upgrade, removal and recovery of the original registration on Windows 11 build 26300. Automated launch, navigation and exit passed at all three stages before checkpoint rollback. The maintenance broker remained disabled. See [test coverage](QA.md).

## Simulated recovery tests
Only Tests references Transactions. The normal harness runs encrypted journal and simulated rollback checks on Windows x64. Use a local NTFS checkout with a working Windows user profile, DPAPI, hard-link creation and permission to launch the test executable. No elevation is required. Restricted sandboxes may block the hard-link fixture.

The tests write synthetic backups under `Tests/bin/<configuration>/net10.0-windows10.0.19041.0/SimulationData` and leave them for inspection. Each run creates fresh sessions, including intentionally corrupt fixtures. They can be removed with the test build output after tests exit. The child process interruption test deliberately exits with code 73 and the parent validates recovery. Never supply real system data to this harness.
