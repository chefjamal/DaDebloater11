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
        static bool Same(byte[]? a,byte[]? b) => a==null ? b==null : b!=null && a.SequenceEqual(b);
    });

    static void CheckStartPolicy(string name)
    {
        var pc = WindowsScanner.PersonalSnapshot();
        if (pc==null || !Cleanup.Available(pc,DateOnly.FromDateTime(DateTime.Today)) ||
            pc.Edition.StartsWith("Core",StringComparison.Ordinal) || pc.Build<26200)
            throw new InvalidOperationException("Requires supported Windows 11 Pro or higher, 25H2 or later.");
        using var machine=Registry.LocalMachine.OpenSubKey(StartPolicy);
        if (machine?.GetValue(name)!=null || machine?.GetValue("LockedStartLayout")!=null)
            throw new InvalidOperationException("Start is managed.");
    }

    public static bool CanReviewRule(StartRule rule)
    {
        var name=StartRules.Describe(rule).Name;
        CheckStartPolicy(name);
        using var key=Registry.CurrentUser.OpenSubKey(StartPolicy);
        bool undo=RuleUndo(rule);
        if (key?.GetValue(name) is object value && (!undo || value is not 1)) throw new InvalidOperationException();
        return undo;
    }
    public static bool RuleUndo(StartRule rule)
    {
        StartRules.Describe(rule);
        return ShellReceipt("Rule."+rule) switch { null=>false,[1]=>true,_=>throw new InvalidDataException() };
    }
    public static void ToggleStartRule(StartRule rule,bool undo) => Locked(_ =>
    {
        var name = StartRules.Describe(rule).Name;
        CheckStartPolicy(name);
        using var key=Registry.CurrentUser.CreateSubKey(StartPolicy);
        if (RuleUndo(rule)!=undo) throw new InvalidOperationException();
        if (!undo)
        {
            if (key.GetValue(name)!=null) throw new InvalidOperationException("Existing policy preserved.");
            SaveShell("Rule."+rule,[1]);
            if (key.GetValue(name)!=null) throw new InvalidOperationException();
            key.SetValue(name,1,RegistryValueKind.DWord);
        }
        else
        {
            if (key.GetValue(name) is 1) key.DeleteValue(name);
            else if (key.GetValue(name)!=null) throw new InvalidOperationException();
        }
        key.Flush();
        if (undo ? key.GetValue(name)!=null : key.GetValue(name) is not 1) throw new IOException();
        if (undo) SaveShell("Rule."+rule,null);
    });
}
