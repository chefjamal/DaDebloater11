# Phase 1
2026-12-19 · Private DaDebloater11 preview 0.1.0. Read AGENTS.md first. Reference findings in PROJECT_SPEC.md, recommendations in TWEAKS.md. Core contains the catalog and dry-run planner, Windows implements the local scanner, Desktop contains WPF and MVVM, Tests is a dependency-free console harness.

Debug and Release built locally on .NET SDK 10.0.405. Both passed 45 checks including 41 synthetic checks, cancellation, live scan, live plan and WPF smoke. Windows 11 Pro x64 26H2 returned data for all 15 displayed fields outside the sandbox. Sandbox WMI and startup reads were restricted. Fixed empty Entra result handling. Enrollment signals are preliminary. No system-changing tests. Verified local ZIP extraction against published files. No third-party package references.

Limits include partial startup and security coverage, edition allowlist, short samples, no app inventory, no per-process attribution, no benchmark or transaction features. WPF ThemeMode uses an evaluation API. UI smoke covers navigation and Expert switching only. Cross-device, DPI, accessibility and full manual checks remain open. No signing or installer.

Next gate is Phase 2 mock-only transaction and recovery work per SECURITY.md. Add failure injection, drift, tamper, interrupted session and rollback tests before any privileged implementation. Expand read-only detection for hybrid topology, display, app dependencies, game settings and per-process resource use. Review release dates and edition coverage before broadening compatibility.
