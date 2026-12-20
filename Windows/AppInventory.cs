using Microsoft.Win32;
using System.Collections.Immutable;
using System.Globalization;
using System.Security.Principal;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace DaDebloater11;

internal static class AppInventory
{
    const string KeyRoot = @"SOFTWARE\Microsoft\Windows\CurrentVersion\";
    internal static string Clean(string? input, string fallback = "Unknown")
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;
        var result = new string(input.Take(256).Where(c => !char.IsControl(c) &&
            char.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray()).Trim();
        return result.Length == 0 ? fallback : result;
    }

    static bool Recoverable(Exception ex) => ex is not (OperationCanceledException or OutOfMemoryException);
    static string Label(Func<string> read, string fallback)
    {
        try { return Clean(read(), fallback); }
        catch (Exception ex) when (Recoverable(ex)) { return fallback; }
    }

    static Entry PackageEntry(Package package, Source source)
    {
        var id = package.Id;
        var version = id.Version;
        bool main = false;
        var state = source == Source.Package ? InstallState.Unknown : InstallState.Provisioned;
        ImmutableArray<string> dependencies = default;
        if (source == Source.Package)
        {
            try { dependencies = [.. package.Dependencies.Select(p => p.Id.FullName)]; }
            catch (Exception ex) when (Recoverable(ex)) { }
            try
            {
                state = package.IsStub ? InstallState.Stub :
                    package.IsFramework ? InstallState.Framework :
                    package.IsBundle ? InstallState.Bundle :
                    package.IsOptional ? InstallState.Component :
                    package.IsResourcePackage ? InstallState.Resource :
                    package.IsDevelopmentMode ? InstallState.Development :
                    package.Status.IsPartiallyStaged ? InstallState.Partial :
                    !package.Status.VerifyIsOK() ? InstallState.Unhealthy : InstallState.Installed;
                main = state == InstallState.Installed && package.SignatureKind == PackageSignatureKind.Store;
            }
            catch (Exception ex) when (Recoverable(ex)) { }
        }
        return new(source, Label(() => package.DisplayName, id.Name), Label(() => package.PublisherDisplayName, id.Publisher),
            id.FullName, $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}",
            source == Source.Package ? "Current user" : "Future users", id.FamilyName, main, dependencies, state);
    }

    static string? Read(RegistryKey key, string field) =>
        key.GetValue(field, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;

    internal static Inventory Scan(CancellationToken token, bool packagesOnly = false)
    {
        var entries = ImmutableArray.CreateBuilder<Entry>();
        var notices = new HashSet<string>();
        bool complete = true;
        token.ThrowIfCancellationRequested();

        void Packages(Source source)
        {
            void Partial()
            {
                if (source == Source.Package) complete = false;
                notices.Add(source == Source.Package ? "Current-user package list incomplete." : "Provisioned inventory incomplete.");
            }
            try
            {
                var manager = new PackageManager();
                var packages = source == Source.Package ? manager.FindPackagesForUser("") : manager.FindProvisionedPackages();
                foreach (var package in packages)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        var entry = PackageEntry(package, source);
                        if (source == Source.Package && entry.Dependencies.IsDefault)
                        {
                            complete = false;
                            notices.Add("Package dependencies incomplete. Selection disabled.");
                        }
                        entries.Add(entry);
                    }
                    catch (Exception ex) when (Recoverable(ex)) { Partial(); }
                }
            }
            catch (Exception ex) when (Recoverable(ex)) { Partial(); }
        }

        Packages(Source.Package);
        if (packagesOnly) return new(entries.ToImmutable(), complete, [.. notices]);
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            Packages(Source.Provisioned);
        else notices.Add("Future-user provisioning requires administrator access and was skipped.");

        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                // HKCU Software is shared across registry views for these keys.
                if (hive == RegistryHive.CurrentUser && view == RegistryView.Registry32) continue;
                var scope = hive == RegistryHive.CurrentUser ? "Current user" :
                    view == RegistryView.Registry64 ? "Machine · 64-bit view" : "Machine · 32-bit view";
                foreach (var section in new[] { "Uninstall", "Run" })
                {
                    token.ThrowIfCancellationRequested();
                    void Partial() => notices.Add($"{scope} {section} inventory incomplete.");
                    try
                    {
                        using var root = RegistryKey.OpenBaseKey(hive, view);
                        using var key = root.OpenSubKey(KeyRoot + section);
                        if (key == null) continue;
                        if (section == "Run")
                        {
                            foreach (var name in key.GetValueNames())
                            {
                                token.ThrowIfCancellationRequested();
                                if (name.Length != 0)
                                    entries.Add(new(Source.Startup, Clean(name), "Publisher unavailable",
                                        $"{scope} · Run · {Clean(name)}", "Version unavailable", scope));
                            }
                            continue;
                        }
                        foreach (var subkey in key.GetSubKeyNames())
                        {
                            token.ThrowIfCancellationRequested();
                            try
                            {
                                using var app = key.OpenSubKey(subkey);
                                if (app == null) { Partial(); continue; }
                                var name = Clean(Read(app, "DisplayName"), "");
                                if (name.Length == 0) continue;
                                entries.Add(new(Source.Desktop, name, Clean(Read(app, "Publisher")),
                                    $"{scope} · Uninstall · {Clean(subkey)}", Clean(Read(app, "DisplayVersion")), scope));
                            }
                            catch (Exception ex) when (Recoverable(ex)) { Partial(); }
                        }
                    }
                    catch (Exception ex) when (Recoverable(ex)) { Partial(); }
                }
            }
        return new(entries.ToImmutable(), complete, [.. notices]);
    }
}
