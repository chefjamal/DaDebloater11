# DaDebloater11
Private 0.1.0 preview for Windows 11 x64. Inspect a PC and see why a check warrants attention. No settings are changed. This build is unsigned.

## Run
Use the [Microsoft .NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) or the .NET 10 SDK. Compare the ZIP with its SHA-256 file using Get-FileHash. Extract all files into a trusted folder and open DaDebloater11.exe as a regular user. Keep the DLLs together. Close and delete the extracted folder to uninstall. No service, scheduled task, account or telemetry.

The initial scan runs automatically. Select Review plan for individual observations and reasons, Diagnostics for more hardware and Windows details, Session log for the last 100 events. Expert mode adds a CPU contention hypothesis and source information. Preferences and logs last only for this process. Scan PC refreshes the snapshot. Cancel keeps the previous results. A pending WMI read may finish on a background thread after cancellation.

Startup covers 64-bit user and machine Run entries only. Disabled registrations may be included. CPU represents a short whole-system sample. Memory is OS-visible physical RAM. Reboot checks cover two registry flags. Enrollment detection is preliminary and does not authorize changes. Missing WMI providers or permissions can limit results. Only recognized client build, release and edition combinations get reviews. No package removal, benchmarks, rollback, driver updates or performance claims in Phase 1.

## Develop
Use Windows x64, PowerShell and the .NET 10 SDK (tested with 10.0.405). No external NuGet packages. From the project root run

```powershell
dotnet restore
dotnet build -m:1 -c Debug --no-restore
dotnet run --project Tests --no-build
dotnet run --project Desktop --no-build
dotnet build -m:1 -c Release --no-restore
dotnet run --project Tests -c Release --no-build -- --scan --ui
./Package.ps1
```

Tests is a console harness that exits nonzero on failure. The optional scan and UI switches read the local PC and briefly open the desktop window. CI uses synthetic tests. Package.ps1 creates a framework-dependent ZIP and checksum in artifacts after the Release build. The ZIP is generated locally. See PROJECT_SPEC.md, SECURITY.md, TWEAKS.md, ROADMAP.md and QA.md for design, evidence and release gates.

## Phase 2 developer tests
The desktop stays at 0.1.0. Only Tests references Transactions. The normal harness runs encrypted journal and simulated rollback checks on Windows x64. Use a local NTFS checkout with a working Windows user profile, DPAPI, hard-link creation and permission to launch the test executable. No elevation is required. Restricted sandboxes may block the hard-link fixture.

The tests write synthetic backups under Tests/bin/<configuration>/net10.0-windows/SimulationData and leave them for inspection. Each run creates fresh sessions, including intentionally corrupt fixtures. They can be removed with the test build output after tests exit. The child process interruption test deliberately exits with code 73 and the parent validates recovery. Never supply real system data to this harness.
