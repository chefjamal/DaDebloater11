using Microsoft.Win32;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DaDebloater11;

public sealed record StartupReview(StartupItem Item, bool Undo, bool Available, string State);

public static partial class PersonalSettings
{
    const string ShellJournal = @"Software\DaDebloater11\ShellUndo";
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovalPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string StartPolicy = @"Software\Policies\Microsoft\Windows\Explorer";

    static byte[]? ShellReceipt(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(ShellJournal);
        if (key?.GetValue(name) is not { } raw) return null;
        if (raw is not byte[] { Length: >0 and <=262144 } data) throw new InvalidDataException();
        return ProtectedData.Unprotect(data,Encoding.UTF8.GetBytes("Shell1/"+name),DataProtectionScope.CurrentUser);
    }
    static void SaveShell(string name,byte[]? value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(ShellJournal);
        if (value==null) key.DeleteValue(name);
        else key.SetValue(name,ProtectedData.Protect(value,Encoding.UTF8.GetBytes("Shell1/"+name),
            DataProtectionScope.CurrentUser),RegistryValueKind.Binary);
        key.Flush();
        if (value==null ? ShellReceipt(name)!=null : ShellReceipt(name)?.SequenceEqual(value)!=true)
            throw new IOException("Recovery record verification failed.");
    }

    static byte[]? Approval(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(ApprovalPath);
        return key?.GetValue(name) switch { null => null, byte[] { Length:12 } b=>b, _=>throw new InvalidDataException() };
    }
    public static IEnumerable<StartupReview> StartupList()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunPath);
        var names = run?.GetValueNames() ?? [];
        foreach (var item in StartupCatalog.Items)
        {
            if (!names.Contains(item.Key,StringComparer.OrdinalIgnoreCase)) continue;
            var bytes = Approval(item.Key);
            var receipt = ShellReceipt("Run."+item.Key);
            bool enabled = StartupCatalog.Enabled(bytes);
            bool own = receipt is { Length:13 } && bytes!=null && bytes.SequenceEqual(receipt.Skip(1));
            bool canUndo = own || receipt is { Length:13 } && enabled && (bytes==null)==(receipt[0]==0);
            yield return new(item,receipt!=null,receipt==null ? enabled : canUndo,
                receipt!=null ? (own ? "Disabled here" : canUndo ? "Pending recovery" : "Changed outside this app") :
                enabled ? "Enabled at sign-in" : "Already disabled or managed externally");
        }
    }

    public static void ToggleStartup(StartupReview review) => Locked(_ =>
    {
        if (!review.Available || !StartupList().Contains(review)) throw new InvalidOperationException();
        var name = review.Item.Key;
        var id = "Run."+name;
        var before = Approval(name);
        byte[]? target;
        if (!review.Undo)
        {
            if (!StartupCatalog.Enabled(before) || ShellReceipt(id)!=null) throw new InvalidOperationException();
            target = StartupCatalog.Disable(DateTime.UtcNow.ToFileTimeUtc());
            SaveShell(id,[(byte)(before==null ? 0 : 1),..target]);
        }
        else
        {
            var saved = ShellReceipt(id) ?? throw new InvalidDataException();
            if (saved.Length!=13 || saved[0]>1 || saved[1]!=3) throw new InvalidDataException();
            target = saved[0]==0 ? null : [2,0,0,0,0,0,0,0,0,0,0,0];
            if (Same(before,target)) { SaveShell(id,null); return; }
            if (!Same(before,saved[1..])) throw new InvalidOperationException();
        }
        using var key = Registry.CurrentUser.CreateSubKey(ApprovalPath);
        if (!Same(Approval(name),before)) throw new InvalidOperationException();
        if (target==null) key.DeleteValue(name); else key.SetValue(name,target,RegistryValueKind.Binary);
        key.Flush();
        if (!Same(Approval(name),target)) throw new IOException();
        if (review.Undo) SaveShell(id,null);
        RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Startup,name,review.Undo)]);
        static bool Same(byte[]? a,byte[]? b) => a==null ? b==null : b!=null && a.SequenceEqual(b);
    });

    // Start and search switches are the per-user values Windows Settings writes. Policies stay untouched and win.
    static void CheckStartSetting(StartSetting setting)
    {
        var pc = WindowsScanner.PersonalSnapshot();
        if (pc==null || !Cleanup.Available(pc,DateOnly.FromDateTime(DateTime.Today)) || pc.Build<26200)
            throw new InvalidOperationException("Requires supported Windows 11 25H2 or later.");
        if (setting.Policy!=null)
            foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                using var policy=root.OpenSubKey(StartPolicy);
                if (policy?.GetValue(setting.Policy)!=null) throw new InvalidOperationException("Start is managed by policy.");
            }
    }
    static int? StartValue(StartSetting setting)
    {
        using var key=Registry.CurrentUser.OpenSubKey(setting.Key);
        return key?.GetValue(setting.Name) switch { null=>null, int value=>value, _=>throw new InvalidDataException() };
    }
    static byte[]? StartReceipt(StartRule rule) => ShellReceipt("Start2."+rule);

    public static StartAction ReviewStart(StartRule rule)
    {
        var setting=StartRules.Describe(rule);
        CheckStartSetting(setting);
        return StartRules.Review(StartValue(setting),StartReceipt(rule),out _);
    }

    public static bool CanReviewRule(StartRule rule) => ReviewStart(rule)!=StartAction.Disable;
    public static bool RuleUndo(StartRule rule) => StartReceipt(rule)!=null;
    public static void ToggleStartRule(StartRule rule,bool undo) =>
        ToggleStartRule(rule,undo ? StartAction.Restore : StartAction.Disable);

    public static void ToggleStartRule(StartRule rule,StartAction approved) => Locked(_ =>
    {
        var setting=StartRules.Describe(rule);
        CheckStartSetting(setting);
        var before=StartValue(setting);
        var receipt=StartReceipt(rule);
        var action=StartRules.Review(before,receipt,out var original);
        if (action!=approved) throw new InvalidOperationException("Review the current Start setting again.");
        var id="Start2."+rule;
        if (action==StartAction.Disable)
        {
            receipt=[(byte)(before==null ? 0 : 1),..BitConverter.GetBytes(before ?? 0)];
            SaveShell(id,receipt);
        }
        void Verify(int? expected)
        {
            if (StartValue(setting)!=expected || StartReceipt(rule)?.SequenceEqual(receipt!)!=true)
                throw new IOException("Start setting or recovery record changed.");
        }
        Verify(before);
        if (action!=StartAction.ClearBackup)
        {
            using var key=Registry.CurrentUser.CreateSubKey(setting.Key);
            Verify(before);
            if (action==StartAction.Disable) key.SetValue(setting.Name,0,RegistryValueKind.DWord);
            else if (original.HasValue) key.SetValue(setting.Name,original.Value,RegistryValueKind.DWord);
            else key.DeleteValue(setting.Name);
            key.Flush();
        }
        Verify(action==StartAction.Disable ? 0 : original);
        if (action!=StartAction.Disable) SaveShell(id,null);
        if(action!=StartAction.ClearBackup) RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Start,rule.ToString(),action!=StartAction.Disable)]);
    });
}
