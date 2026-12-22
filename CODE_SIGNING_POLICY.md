# Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

**Status:** all releases so far are unsigned. This policy applies from the first signed release.

## What is signed

Only release binaries built by the [Release workflow](.github/workflows/release.yml) on GitHub-hosted runners from a tagged commit in this public repository are signed. This covers the project's own files:

- `DaDebloater11.exe`, `DaDebloater11.dll`, `Core.dll` and `Windows.dll` in the portable ZIP
- the self-contained `DaDebloater11.exe` standalone build

The installer (MSI) is not part of the signing configuration yet, so signed releases leave it out until it is.

Microsoft runtime and SDK projection files keep their original Microsoft signatures. Lab helpers, test packages, the Maintenance client and simulation code are never signed with this certificate.

## Team roles

| Role | Members |
|---|---|
| Committers and reviewers | [chefjamal](https://github.com/chefjamal) |
| Approvers | [chefjamal](https://github.com/chefjamal) |

Every signing request is approved manually in SignPath by an approver after reviewing the tagged source and the workflow run. All team members use multi-factor authentication for GitHub and SignPath.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

DaDebloater11 has no telemetry. It contacts a network service only after a separate confirmation for that action:

- **Check for updates** contacts `api.github.com` for public release information.
- **Check Windows Update** for drivers asks Windows Update (Microsoft or your organization's update server) and sends hardware IDs.
- **Install apps** runs Microsoft WinGet, which contacts Microsoft and the selected publishers.
- **Network tests** send echo requests to the fixed destinations shown before the test.

Scan results, settings backups and activity comparisons stay on the PC. See [SECURITY.md](SECURITY.md) for the full boundaries.
