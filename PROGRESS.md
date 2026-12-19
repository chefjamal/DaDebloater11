# Phase 7 follow-up · Hyper-V guest provisioned
The private v0.7.0-preview release contains the portable ZIP built at 9e6555b and its checksum. Re-downloaded both and verified their hashes. The host restarted with Hyper-V running. The verified Microsoft English x64 ISO was attached to the newly created offline guest. Provisioning checks passed and Hyper-V started the VM. The owner reached the Windows desktop. The temporary setup adapter was removed and Hyper-V confirmed zero adapters, Secure Boot and TPM enabled. Do not recreate the guest or restart the installer. Prepared local artifacts/runtime.iso with the Microsoft-signed x64 .NET Desktop Runtime 10.0.16. Verified the extracted installer SHA-256 against the original (CB64D47D25E65B95D9A33ACACABC8742BF432DB2CC687E0642765566FC3A3FD3). The runtime ISO is mounted. The first PowerShell Direct login was rejected before DVD verification. Resume with a password-protected local guest administrator after the owner signs in. Verify the DVD in the guest before installation. Debug passed 549 checks, extended Release passed 569 and all 10 simulated lab checks passed. Windows licensing and account steps belong to the owner. Guest deployment, elevated operations and rollback still require separate evidence.

# Phase 7 · 0.7.0 preview · live validation pending
Updated Maintenance/Policy.cs and Maintenance/RepairJournal.cs. Debug and Release each passed 569 local checks. Release regressions and simulated lab tests passed. Checked fresh unsigned and lab-signed packages and temporary credential cleanup. The guest workflow is in Lab/README.md. No production signing identity is configured. No guest enrollment, installation, privileged broker operations or live rollback were performed. Independent review, a controlled signing identity and signed provisioning are still required before maintenance testing.

# Phase 6 · 0.6.0 preview
See AUDIT.md and RELEASE.md. Debug and Release each passed 529 local checks on Windows 11 Pro 26H2, with both themes, repeat scans, loopback and PresentMon fixtures. Security analyzer build and packaging regression checks passed. Extracted portable app opened and exited normally. Verified unsigned and disposable test-signed ZIP/MSIX payloads and removed the lab key. No trust changes, installation, real maintenance or public probes. Production identity, lab deployment, broader hardware validation and independent review remain open.

# Phase 5 · 0.5.0 preview
Privacy, Network, Windows health and Repairs pages are in Desktop/ToolsPanel. Core owns the allowlists, measurements and repair prerequisites. Windows supplies local checks and the optional ICMP transport. Maintenance/Servicing.cs implements the gated broker workflow. The portable app never initiates servicing.

Debug and Release each passed 434 local checks including --scan --ui --presentmon-fixtures, local update metadata and loopback. ZIP hash and dependency isolation verified. No public test packets, Windows preference changes, elevation, restore point creation or live servicing. Signing, independent review, backup validation, interrupted-operation reconciliation and isolated Windows 11 trials remain pending. See QA.md and MAINTENANCE.md before Phase 6.

# Phase 4 · 0.4.0 preview
Implemented Gaming, Performance and Benchmarks with local diagnostics, guidance, timed samples, PresentMon analysis, before and after comparisons and JSON export. Key paths and formulas are in PROJECT_SPEC.md and BENCHMARKS.md. Desktop remains independent of maintenance. No optimization changes or external capture tools were run.

Local Debug and Release each passed 357 checks including --scan --ui --presentmon-fixtures. The public reference streams agreed with independent counts and average FPS. Portable archive and dependency isolation checks passed. Boot data was unavailable on this host. Thermal telemetry and synchronized live game measurement remain unavailable. No controlled game performance or cross-device validation has been performed. See QA.md for remaining checks. Phase 5 can proceed independently of the outstanding Windows 11 maintenance lab.

# Phase 3.5 · disabled maintenance implementation
Maintenance contains the gated WPF client, broker protocol, peer verification, protected journal and Windows adapters. Tests/MaintenanceTests.cs covers policy, transport rejection, DPAPI, HMAC, transitions and synthetic faults. Local Debug and Release each built with zero warnings and passed 268 checks including the read-only Appx query and WPF smoke. The portable app remains 0.3.0 and excludes maintenance and simulation code.

The user selected disposable GitHub Windows Server runners for non-destructive checks. Hyper-V and Sandbox were disabled, with no configured Windows 11 VM, signing identity or self-hosted runner found. No host feature changes or real deployment, elevation, HKLM writes or System Restore tests performed. No signing material enrolled. Next work is the independent review, installer and isolated Windows 11 test matrix in MAINTENANCE.md and QA.md. Do not call this production-ready.

# Phase 3 · inventory and debloat preview
0.3.0-preview adds Windows/AppInventory.cs, Core/Applications.cs, Desktop/AppReview.cs and Tests/AppTests.cs. Debloat filters packages, installed desktop registrations and Run entries. Five exact package families can enter manual review after validation. The app remains read-only. The unsigned portable ZIP now includes two Microsoft Windows Runtime assemblies and Package.ps1 verifies its contents.

Debug and Release each passed 196 checks locally with --scan --ui, including the Phase 2 suite, on Windows 11 Pro x64 26H2. No warnings. The current-user package count agreed with Get-AppxPackage. UI smoke covered selection, preview, clear and filtering. Future-account provisioning was skipped without admin rights. No cross-user inventory, live uninstall, startup changes, provisioned VM tests, or package restoration. Registry registrations can overlap and do not establish active startup impact.

Next gate is a security review and isolated VM plan for real execution. Verify nonremovable flags and application-specific recovery before any removal path. Broader startup sources, promotion controls and profiles remain open. See SECURITY.md and ROADMAP.md.

# Phase 2 · simulation
Transactions/Contract.cs defines the synthetic allowlist, typed backups and transition rules. Coordinator.cs handles confirmation, verification and recovery. DiskJournal.cs persists protected history. Tests/TransactionTests.cs exercises fault injection and restart. The desktop has no reference to Transactions.

Local Debug and Release builds passed without warnings, each with 123 checks including live read-only scan and WPF smoke. Sandbox hard-link fixture creation failed. Both full runs passed in the normal Windows environment. Verified the Release desktop dependency manifest excludes Transactions. No system-changing tests. Synthetic journal files remain in ignored test output.

Next work can cover read-only application inventory. Before implementing writes, follow SECURITY.md for independent broker and storage review, signed execution, stronger replay and path protections, restore points, pending reboot recovery and authorized disposable VMs. Remaining manual checks are in QA.md. No production recovery or performance claims.

# Phase 1
2026-12-19 · Private DaDebloater11 preview 0.1.0. Read AGENTS.md first. Reference findings in PROJECT_SPEC.md, recommendations in TWEAKS.md. Core contains the catalog and dry-run planner, Windows implements the local scanner, Desktop contains WPF and MVVM, Tests is a dependency-free console harness.

Debug and Release built locally on .NET SDK 10.0.405. Both passed 45 checks including 41 synthetic checks, cancellation, live scan, live plan and WPF smoke. Windows 11 Pro x64 26H2 returned data for all 15 displayed fields outside the sandbox. Sandbox WMI and startup reads were restricted. Fixed empty Entra result handling. Enrollment signals are preliminary. No system-changing tests. Verified local ZIP extraction against published files. No third-party package references.

Limits include partial startup and security coverage, edition allowlist, short samples, no app inventory, no per-process attribution, no benchmark or transaction features. WPF ThemeMode uses an evaluation API. UI smoke covers navigation and Expert switching only. Cross-device, DPI, accessibility and full manual checks remain open. No signing or installer.

Expand read-only detection for hybrid topology, display, app dependencies, game settings and per-process resource use. Review release dates and edition coverage before broadening compatibility.
