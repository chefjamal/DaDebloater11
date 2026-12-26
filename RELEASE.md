# Signed releases through SignPath

Public signing uses the free [SignPath Foundation](https://signpath.org/) program for open-source projects. The certificate is issued to SignPath Foundation, so Windows shows it as the publisher. See [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md). Signing does not remove SmartScreen warnings immediately. Reputation builds as signed downloads accumulate.

**One-time setup by the owner**
1. Enable two-factor authentication on GitHub. Apply at [signpath.org/apply](https://signpath.org/apply) with this repository, the MIT license and the policy file. Approval is manual.
2. In SignPath create the project `DaDebloater11` with GitHub as its trusted build system, a signing policy `release-signing` that requires manual approval, and an artifact configuration `release` with the contents of [.signpath/artifact-configuration.xml](.signpath/artifact-configuration.xml).
3. In GitHub repository settings add the secret `SIGNPATH_API_TOKEN` (a SignPath CI user token that can only submit requests) and the variable `SIGNPATH_ORGANIZATION_ID`. Optional variables `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_POLICY_SLUG` and `SIGNPATH_ARTIFACT_SLUG` override the default slugs.

**Each release**
1. Pass the non-destructive tests and the authorized guest cycle. Push the tag for the tested commit.
2. Run **Actions → Release** with that tag. The runner builds from the tag, runs the Release tests, packages the portable ZIP and standalone executable and submits the project's five own binaries to SignPath.
3. Approve the request in SignPath after checking the tag and workflow run. The workflow verifies each signature, timestamp and signer, keeps Microsoft's own signatures on runtime files, writes SHA-256 files and creates a **draft** release.
4. Download the draft assets, verify the checksums and signatures locally, add notes and publish. Add the attribution line from the policy to the release notes.

Run with **sign** unchecked to create an unsigned draft with `-Unsigned` file names, for example before SignPath approval. Only unsigned drafts include the installer for now. Never upload locally built or lab-signed binaries as signed releases.

# Building and validating

Before distributing a build with Optimize enabled, require the [preference and gaming round trips](Lab/README.md) in addition to the non-destructive tests. Distribute only the verified portable ZIP and matching checksum as public release assets. Distinguish catalog lookup, installed-file verification and checkpoint recovery.

Use a clean, trusted Windows x64 checkout, PowerShell 7.2 or newer and the .NET 10 SDK. The tested SDK was 10.0.405. The desktop requires the .NET 10 Desktop Runtime x64. Keep credentials, guest reports, local paths and lab packages out of public releases. Use [Build and test](BUILD.md) for locked restore, builds and tests. Run Package.ps1 only after the Release tests pass. It consumes the existing Release build. Discard the entire run if any command fails.

## Packages

For unattended launches within an already signed-in disposable guest, add `-LabAutomation` to the LabUpgrade command. This requires the Release solution build. Pin the separate LabProbe.zip digest alongside the two package hashes. The helper is signed with the same disposable lab certificate and excluded from the app archives. Do not distribute it.

For the isolated interactive lab only, use `./Package.ps1 -Mode Lab -LabUpgrade` after the Release checks. Revision-Lab.msix shares the base package’s disposable signer. A separate locked build increments the package and four project file revisions from 0 to 1. The source and dependencies stay fixed. Pin both digests before following [the interactive procedure](Lab/README.md). Never publish either test package.

- **Unsigned** is the default. The portable ZIP is for private local testing. The unsigned MSIX is for inspection only.
- **Lab** signs the four project binaries and MSIX using a fresh non-exportable certificate in CurrentUser/My. It produces a separate test identity and no timestamp. Cleanup removes only that certificate and its private key in a finally block. Check for a leftover test identity after abrupt interruption. Never add it to host trust or any root store. Windows will report the untrusted chain. Only the [disposable lab workflow](Lab/README.md) may use the public leaf in guest TrustedPeople. Keep lab artifacts private.
- **Production** requires an approved, chain-trusted code signing identity in CurrentUser/My backed by a protected key, plus the publisher's approved HTTPS RFC 3161 endpoint. Sign only on a controlled builder after review of the exact source revision and build outputs. No secrets, certificate files or private keys belong in the repository. This mode has only been tested for refusal on incomplete inputs.

```powershell
./Release/Test-Release.ps1
./Package.ps1 -Mode Unsigned
# Optional signing rehearsal
./Package.ps1 -Mode Lab
# On an approved signing host only
./Package.ps1 -Mode Production -Thumbprint $approvedThumbprint -TimestampUrl $approvedTimestampUrl
```

The build downloads Microsoft.Windows.SDK.BuildTools 10.0.26100.9457 from NuGet on first use and verifies the archive hash, Microsoft author fingerprint and tool signatures before use. The runtime projections come from Microsoft.Windows.SDK.NET.Ref 10.0.19041.57. Review future dependency revisions against signed upstream packages. No code signing occurs in pull request jobs.

[MakeAppx](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool) validates the manifest, constructs the package and unpacks it. [SignTool](https://learn.microsoft.com/en-us/windows/msix/package/sign-app-package-using-signtool) uses SHA-256 and the supplied certificate subject as MSIX publisher. Its /sha1 option identifies the certificate by thumbprint. Production requires signature, signer and timestamp checks on project binaries and the MSIX. A separate CMS check verifies the embedded MSIX signature math. It does not establish trust. The ZIP container has a checksum, with signatures on its project binaries in signing modes.

Each successful run prints a unique artifacts directory and creates a .sha256 file beside each package. Compare Get-FileHash against a separately authenticated release record before use. Publish only verified package files and checksums from a successful run. Keep intermediate folders, test builds and signing logs private. Rebuilt archives may differ due to timestamps and signing.

After publishing, update the version, address and SHA-256 in get.ps1 together with the README links, and run `./Release/Test-Get.ps1`.

## Installer

`./Release/Build-Installer.ps1` builds the MSI with tools that are part of Windows (makecab and msi.dll). It publishes the app with its own .NET, writes the database, rehearses the installation folder and conditions, unpacks the package and compares every file. Nothing is installed on the build PC. Keep UpgradeCode and the component IDs unchanged, because updates depend on them. The same or an older version is replaced, a newer one stops setup.

It is the only public package with administrator options. `-LabFixture` also writes an older copy for the test VM. Never upload that one. It also builds the native starter in Elevate, which needs the Visual Studio C++ build tools and Microsoft's ILCompiler package from its own lock file. The Release workflow adds the installer to unsigned drafts only. Signed releases need the installer and its contents added to the SignPath configuration first.

For a real install, check these steps: install, open from the Start menu, administrator tweaks and Undo, install over an older version with the app open, a refused downgrade, and uninstall.

## Install and remove

For the installer, verify the MSI and open it. Uninstall it under Settings → Apps → Installed apps, after undoing changes in the app.

For the portable ZIP, verify and extract the ZIP, run DaDebloater11.exe as a regular user and remove the extracted directory after closing. User-exported reports are separate.

For a future trusted MSIX, verify the expected publisher and checksum, confirm the x64 desktop runtime is present, then open the package with Windows App Installer and review its permissions. Uninstall through Settings → Apps → Installed apps. The desktop application declares runFullTrust for classic desktop APIs and requests no administrator elevation. No service, scheduled task, update agent or maintenance provisioning is included. Check the QA.md installation matrix before distribution. Keep the same publisher and identity across upgrades and increment the package version. Never bypass Windows trust warnings.
