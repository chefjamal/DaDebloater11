using Microsoft.Win32;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Windows.Management.Deployment;

namespace DaDebloater11;

public static partial class PersonalSettings
{
    static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static ImmutableArray<Removal> RecoveryList()
    {
        if (!IsPortable) return [];
        var host = new Deployment();
        var rows = ImmutableArray.CreateBuilder<Removal>();
        foreach (var app in ProfileApps.Catalog)
            if (host.Read(app.Family) is string id) rows.Add(new(app.Family,id));
        return rows.ToImmutable();
    }

    public static void RestoreApp(Removal app) =>
        Locked(_ =>
        {
            ProfileApps.Restore(new Deployment(), app, Today);
            RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Package,app.Family,true)]);
        });

    public static void ApplyWithApps(GameProfile profile, GamePlan? plan, ImmutableArray<Removal> apps, Action<string> removed)
    {
        if (!GameProfiles.Debloating(profile) || plan != null && (plan.Undo || plan.Backup.Profile != profile)) throw new InvalidOperationException();
        Locked(store =>
        {
            var host = new Deployment();
            ProfileApps.Check(host, profile, apps, Today);
            if (plan != null)
            {
                if (!GameProfiles.Preview(store, profile, plan.Backup.Selection).Matches(plan)) throw new InvalidOperationException();
                if (plan.CanCommit)
                {
                    GameProfiles.Commit(store, plan);
                    RecordPreferences(plan.Changes);
                }
            }
            foreach (var app in apps)
            {
                ProfileApps.Remove(host, profile, app, Today);
                RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Package,app.Family,false)]);
                removed(ProfileApps.Lookup(app.Family).Name);
            }
        });
    }

    // Synchronous worker under the same thread-owned mutex as settings. No privileged broker.
    sealed class Deployment : IProfileDeployment
    {
        const string Journal = @"Software\DaDebloater11\RemovedApps\v1";
        static byte[] Entropy(string family) =>
            Encoding.UTF8.GetBytes($"DaDebloater11/removed/v1/{Environment.MachineName}/{ProfileApps.Lookup(family).Family}");

        public string? Read(string family)
        {
            using var key = Registry.CurrentUser.OpenSubKey(Journal);
            if (key == null || !key.GetValueNames().Contains(family,StringComparer.OrdinalIgnoreCase)) return null;
            if (key.GetValue(family) is not byte[] { Length: >0 and <=4096 } bytes) throw new InvalidDataException();
            var id = Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,Entropy(family),DataProtectionScope.CurrentUser));
            if (id.Length > 256 || !Debloat.ReviewedIdentity(family,id)) throw new InvalidDataException();
            return id;
        }

        public void Save(string family, string? identity)
        {
            using var key = Registry.CurrentUser.CreateSubKey(Journal);
            if (identity == null) key.DeleteValue(family);
            else key.SetValue(family, ProtectedData.Protect(Encoding.UTF8.GetBytes(identity),
                Entropy(family),DataProtectionScope.CurrentUser),RegistryValueKind.Binary);
            key.Flush();
        }

        public Snapshot Inspect()
        {
            var pc = WindowsScanner.PersonalSnapshot();
            if (pc == null || !Cleanup.Available(pc, Today)) throw new InvalidOperationException();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            return pc with { Apps = AppInventory.Scan(deadline.Token, packagesOnly:true) };
        }

        public bool Removable(string identity)
        {
            foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                using var policy = root.OpenSubKey(@"Software\Policies\Microsoft\WindowsStore");
                if (policy?.GetValue("RemoveWindowsStore") != null || policy?.GetValue("DisableStoreApps") != null)
                    return false;
            }
            if (!new PackageManager().FindPackagesForUser("", "Microsoft.WindowsStore_8wekyb3d8bbwe")
                .Any(p => !p.IsResourcePackage && !p.IsFramework && p.Status.VerifyIsOK())) return false;

            // Fixed read-only query. No app, UI or journal value enters PowerShell.
            var folder = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0");
            var start = new ProcessStartInfo(Path.Combine(folder, "powershell.exe"))
            {
                WorkingDirectory=folder, UseShellExecute=false, CreateNoWindow=true,
                RedirectStandardOutput=true, RedirectStandardError=true
            };
            start.Environment["PSModulePath"] = Path.Combine(folder,"Modules");
            foreach (var arg in new[] { "-NoLogo","-NoProfile","-NonInteractive","-Command",
                @"$ErrorActionPreference='Stop'; Import-Module ($PSHOME+'\Modules\Appx\Appx.psd1'); " +
                @"foreach ($p in Appx\Get-AppxPackage) { if ($p.NonRemovable -is [bool] -and !$p.NonRemovable) { $p.PackageFullName } }" })
                start.ArgumentList.Add(arg);
            using var child = Process.Start(start) ?? throw new IOException();
            try
            {
                var output = new char[262144];
                var errors = new char[1024];
                var read = child.StandardOutput.ReadBlockAsync(output,0,output.Length);
                var error = child.StandardError.ReadBlockAsync(errors,0,errors.Length);
                if (!child.WaitForExit(20000) || child.ExitCode != 0 || !Task.WaitAll([read,error],2000) ||
                    error.Result != 0 || read.Result == output.Length) return false;
                return new string(output,0,read.Result).Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries)
                    .Count(line => line == identity) == 1;
            }
            finally { if (!child.HasExited) child.Kill(); }
        }

        public void Uninstall(string identity)
        {
            var result = new PackageManager().RemovePackageAsync(identity, RemovalOptions.None).AsTask().GetAwaiter().GetResult();
            if (result.ExtendedErrorCode != null) throw new IOException();
        }

        public void Register(string identity)
        {
            var result = new PackageManager().RegisterPackageByFullNameAsync(identity, Array.Empty<string>(),
                DeploymentOptions.None).AsTask().GetAwaiter().GetResult();
            if (result.ExtendedErrorCode != null) throw new IOException();
        }
    }
}
