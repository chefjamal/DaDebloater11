# Windows 11 isolated validation

**Status** — The orchestration and refusal tests use simulated machines. The live path has not run. It is separate from GitHub Actions and excluded from both desktop packages. No code here enrolls the maintenance signer.

## Before running

Use an authorized Hyper-V lab host and a disposable, licensed Windows 11 x64 guest. Do not use the development machine as a guest. Use a standalone Generation 2 VM named exactly **DaDebloater11-Disposable**, one private local VHDX, no network adapters, no attached media, no pass-through devices or host shares. Remove unrelated data and credentials. Use the normal Windows 11 security requirements. Configure ProductionOnly checkpoints, disable automatic checkpoints, start with no existing checkpoints and confirm adequate host space. Use an isolated local guest administrator with a profile, supported Windows build and .NET 10 Desktop Runtime. Confirm the guest is idle, update state is settled and Windows deployment policy permits the signed test package. Never relax policy to force a pass.

The host needs PowerShell 7, Hyper-V management rights and [PowerShell Direct](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/powershell-direct). The script does not install Hyper-V, download Windows, activate a guest, change networking or create accounts. Ensure exclusive control until rollback completes. Do not pass guest credentials on a command line or store them in files.

## Desktop cycle

Build the Lab package following RELEASE.md. Use a freshly built MSIX within its two-day validity. Independently confirm the expected SHA-256 from the successful build, package identity and intended VM ID. From the repository root on the lab host run

```powershell
./Lab/Test-Lab.ps1
Get-VM -Name DaDebloater11-Disposable | Format-List Id,Name,State,CheckpointType
$params = @{
    VMId = [guid](Read-Host 'Approved disposable VM ID')
    GuestCredential = Get-Credential
    Package = Read-Host 'Absolute path to the Lab MSIX'
    Sha256 = Read-Host 'Expected MSIX SHA-256 from the trusted build record'
}
./Lab/Invoke-DisposableVM.ps1 @params -WhatIf
./Lab/Invoke-DisposableVM.ps1 @params
```

WhatIf checks the package and host inventory. Live mode requests confirmation for the whole cycle including reversal of **all changes in the guest** since the new checkpoint. The guest baseline checks Windows, runtime, administrative context and absence of app registrations, test trust and markers. After the [checkpoint](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/checkpoints), the script transfers the MSIX into the guest, rechecks its digest, trusts only its public signer leaf in guest TrustedPeople and verifies Windows signature status. It writes and reads back one uniquely named HKLM marker. It installs the app, verifies the exact registration and project signatures, removes the current-user registration, checks absence and reinstalls it. The second registration and markers must disappear on rollback.

The host tries to restore only the newly created checkpoint in a finally block and verifies the guest baseline again. A failed transfer, app deployment, lost session or failed verification must be investigated. Host termination, power loss and lost checkpoint identity can prevent cleanup. Keep the guest isolated, preserve the checkpoint and host evidence, and have the lab owner verify the exact checkpoint before manual recovery. Discard the VM if recovery is uncertain. No checkpoint is automatically deleted.

## Evidence and limits

Keep artifacts/lab/*.json private. Record the commit and host configuration alongside the report. Require DesktopCycleVerified, BaselineVerified and independent confirmation of the correct guest. No report, an incomplete result or a script error means no pass. A restored baseline covers the named indicators only. Test interactive launch, runtime absence, UI behavior and upgrades separately. A remote session may lack an interactive user profile for AppX deployment. Record a failure in that case.

The HKLM marker checks guest administrator writes. Broker stays NotRun. Before separate broker testing, complete the independent security review and signed provisioning contract in MAINTENANCE.md. Use a fresh checkpoint for each QA.md scenario. Capture signed identities, before and after registration and dependency inventories for both test accounts, UAC refusal, interrupted journals, independently verified backups, restore point status and post-reboot checks. Never treat a VM reset as proof that application-level undo restored user data or servicing changes.
