# Internal security review · 0.6.0 preview

**Decision** — Keep the desktop in private preview. Hold production distribution and privileged enrollment. No independent assessment, trusted publisher certificate, protected maintenance installer or Windows 11 snapshot lab was available.

## Scope and evidence

Reviewed the desktop dependency graph, Windows adapters, local input and export boundaries, network consent, simulation isolation, maintenance trust and recovery design, signing scripts and GitHub workflow. Rechecked the [Windows release table](https://learn.microsoft.com/en-us/windows/release-health/windows11-release-information) against the build and edition policy. The tests enforce this project's conservative allowlist. They do not establish device compatibility. See QA.md for actual and pending coverage.

| Boundary | Evidence and action | Residual risk |
|---|---|---|
| Desktop privilege | Explicit asInvoker and UI access disabled. Inspected process launch sites and fixed Settings routes. Gaming now applies the support and management gate used by Privacy. Repeat scans invalidate cached hardware. | Launching from an elevated parent can inherit its privileges. Use a standard account. Enrollment and policy checks are partial. |
| Local observations | System32 import search for native probes. Registry and WMI data remain display inputs. Optional package review uses typed identity and dependency checks. No executable uninstall strings used. | Local providers can fail, block or return misleading results. A single scan cannot prove integrity or eligibility. |
| Files and privacy | CSV size and field limits, fixed-drive checks, handle checks and create-new JSON exports. No uploaded captures. Session output avoids raw adapter addresses. | Directory races, shell extensions and user-selected report labels remain concerns. Keep folders private and trusted. |
| External traffic | Desktop uses fixed IPs, explicit single-use consent and cancellation. Cached update lookup requests offline search. No updater. Tests use loopback and simulated destinations. | Public endpoint behavior and offline network isolation need controlled packet capture. Build, certificate and timestamp tooling can use the network. |
| Privileged execution | Empty enrollment pin, fixed messages, peer checks, replay controls, protected receipts and an exclusive lease. Maintenance and Transactions excluded from package payloads. Simulation uses fake operations. | **Release blocker.** No demonstrated signed deployment, independent broker review, source isolation, verified backup recovery or interrupted servicing reconciliation. Do not enroll. |
| Dependencies | Previous preview listed stale project versions in dependency metadata. Refreshed restore, checked in lock files, enabled transitive auditing and enforced exact release dependencies. Compared both runtime DLL hashes to the signed Microsoft SDK package. | Lock files omit framework runtime packs. Review and update both the SDK and pinned DLL hashes together. Runtime patching remains a host responsibility. |
| Packaging | Previously reused publish paths. Each run now creates a fresh layout. Exact file counts, names, lengths and SHA-256 checks protect both formats. Lab validation identified an additional Windows code-integrity catalog. Signed packages require it. | Package scripts assume a trusted checkout, tools, build machine and output tree. Checksums beside a file do not independently authenticate its origin. |
| Signing and CI | Read-only workflow token, actions pinned by commit, no signing in CI. Checked tracked paths and common private key and token markers. Lab test used a unique temporary personal certificate with no trust installation. | **Release blocker.** Local test signatures fail chain trust by design. A pattern scan cannot rule out every secret or historical exposure. Production key protection and timestamp service require separate approval and testing. |

## Reproduce the review

Run the README builds and release checks in a clean checkout. Also run

```powershell
dotnet list package --vulnerable --include-transitive --no-restore
dotnet build Tests -m:1 --no-restore -c Audit -p:AnalysisLevelSecurity=latest-all -p:RunAnalyzers=true
```

All six projects built with the SDK security rules and zero diagnostics. NuGet reported no known vulnerable packages from its configured advisory source at review time. This result does not cover the installed OS or runtime, undisclosed issues or an independent source audit. Recheck advisories and signing identities at each release. The security model and pending VM cases in SECURITY.md, MAINTENANCE.md and QA.md remain in force.
