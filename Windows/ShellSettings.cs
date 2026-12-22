using Microsoft.Win32;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DaDebloater11;

public sealed record StartupReview(StartupItem Item, bool Undo, bool Available, string State, bool On, bool Folder);
// Family and Task are set for app packages of this account. Undo means this app turned it off.
public sealed record StartupEntry(string Name, string Where, bool On, string? Family=null, string? Task=null, bool Undo=false)
{
    public bool CanSwitch => Family!=null && (Undo || On);
}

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
        key.Save();
        if (value==null ? ShellReceipt(name)!=null : ShellReceipt(name)?.SequenceEqual(value)!=true)
            throw new IOException("Recovery record verification failed.");
    }

    const string FolderApproval = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    static string ApprovalKey(bool folder) => folder ? FolderApproval : ApprovalPath;
    static byte[]? Approval(string name,bool folder)
    {
        using var key = Registry.CurrentUser.OpenSubKey(ApprovalKey(folder));
        return key?.GetValue(name) switch { null => null, byte[] b=>b, _=>throw new InvalidDataException() };
    }
    // Names of known apps keep the record name of earlier versions. Others ignore case, as Windows does.
    static string StartupId(string name,bool folder) => folder ? "Folder."+name.ToLowerInvariant() :
        "Run."+(StartupCatalog.Items.Any(i=>i.Key==name) ? name : name.ToLowerInvariant());
    static IEnumerable<string> StartupFiles(Environment.SpecialFolder folder)
    {
        var path = Environment.GetFolderPath(folder);
        return path.Length==0 || !Directory.Exists(path) ? [] : Directory.GetFiles(path).Select(f=>Path.GetFileName(f))
            .Where(n=>!n.Equals("desktop.ini",StringComparison.OrdinalIgnoreCase));
    }
    // Everything that starts for this account alone. Only the on/off mark is changed, never the entry or its command.
    public static IEnumerable<StartupReview> StartupList()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunPath);
        var names = (run?.GetValueNames() ?? []).Where(n=>n.Length>0)
            .Select(n=>(Name:StartupCatalog.Items.FirstOrDefault(i=>i.Key.Equals(n,StringComparison.OrdinalIgnoreCase))?.Key ?? n,Folder:false))
            .Concat(StartupFiles(Environment.SpecialFolder.Startup).Select(n=>(Name:n,Folder:true)));
        foreach (var (name,folder) in names)
        {
            var bytes = Approval(name,folder);
            var receipt = ShellReceipt(StartupId(name,folder));
            bool enabled = StartupCatalog.Enabled(bytes);
            bool own = receipt is { Length:13 } && bytes!=null && bytes.SequenceEqual(receipt.Skip(1));
            bool canUndo = own || receipt is { Length:13 } && enabled && (bytes==null)==(receipt[0]==0);
            yield return new(new(name,AppInventory.Clean(StartupCatalog.Title(name))),receipt!=null,receipt==null ? enabled : canUndo,
                receipt!=null ? (own ? "Disabled here" : canUndo ? "Pending recovery" : "Changed outside this app") :
                enabled ? "Enabled at sign-in" : "Already disabled or managed externally",StartupCatalog.Shown(bytes),folder);
        }
    }

    const string AppStartup = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";
    static string TaskReceipt(string family,string task) => "AppTask."+(family+"!"+task).ToLowerInvariant();
    // What the switch of Windows Settings stores for a startup task of an app package.
    const int TaskOff = 1, TaskOn = 2;

    // Startup apps of the whole PC and of app packages: names and on/off, never commands. Only the packages of this account can be switched.
    public static (StartupEntry[] Entries,bool Complete) OtherStartup()
    {
        const string approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        var found = new List<StartupEntry>();
        bool complete = true;
        void Try(Action read)
        {
            try { read(); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { complete=false; }
        }
        void Add(RegistryKey root,string list,IEnumerable<string> names,string where)
        {
            using var states = root.OpenSubKey(approved+list);
            foreach (var name in names)
                found.Add(new(AppInventory.Clean(StartupCatalog.Title(name)),where,StartupCatalog.Shown(states?.GetValue(name) as byte[])));
        }
        foreach (var (path,list) in new[] { (RunPath,"Run"),(@"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run","Run32") })
            Try(() =>
            {
                using var run = Registry.LocalMachine.OpenSubKey(path);
                Add(Registry.LocalMachine,list,(run?.GetValueNames() ?? []).Where(n=>n.Length>0),"Everyone on this PC");
            });
        Try(() => Add(Registry.LocalMachine,"StartupFolder",StartupFiles(Environment.SpecialFolder.CommonStartup),"Startup folder for everyone"));
        Try(() =>
        {
            using var data = Registry.CurrentUser.OpenSubKey(AppStartup);
            var manager = new global::Windows.Management.Deployment.PackageManager();
            foreach (var family in data?.GetSubKeyNames() ?? [])
                Try(() =>
                {
                    using var app = data!.OpenSubKey(family);
                    foreach (var task in app?.GetSubKeyNames() ?? [])
                    {
                        using var key = app!.OpenSubKey(task);
                        if (key?.GetValue("State") is not int state) continue;
                        // Left-over records of removed apps are skipped.
                        if (manager.FindPackagesForUser("",family).FirstOrDefault() is not { } package) break;
                        // 2 is on and 4 is on by policy. The others are off.
                        bool saved = ShellReceipt(TaskReceipt(family,task))!=null;
                        // A policy decides the other states, so those stay with Windows.
                        bool own = state is TaskOff or TaskOn && (state==TaskOn || saved);
                        found.Add(new(AppInventory.Clean(package.DisplayName),"App package",state is 2 or 4,own ? family : null,own ? task : null,own && saved && state==TaskOff));
                    }
                });
        });
        return ([..found.Distinct().OrderByDescending(e=>e.On).ThenBy(e=>e.Name,StringComparer.CurrentCultureIgnoreCase)],complete);
    }

    // Changes the same on/off mark as Windows Settings. The entry must still be in the list that was just read.
    public static void ToggleAppStartup(StartupEntry entry) => Locked(_ =>
    {
        if (!entry.CanSwitch || !OtherStartup().Entries.Contains(entry)) throw new InvalidOperationException();
        var id = TaskReceipt(entry.Family!,entry.Task!);
        using var tasks = Registry.CurrentUser.OpenSubKey(AppStartup);
        using var app = tasks?.OpenSubKey(entry.Family!);
        using var key = app?.OpenSubKey(entry.Task!,true) ?? throw new InvalidOperationException();
        int from = entry.Undo ? TaskOff : TaskOn, to = entry.Undo ? TaskOn : TaskOff;
        if (key.GetValue("State") is not int now || now!=from) throw new InvalidOperationException();
        if (!entry.Undo) SaveShell(id,[TaskOn]);
        key.SetValue("State",to,RegistryValueKind.DWord);
        key.Save();
        if (key.GetValue("State") is not int after || after!=to) throw new IOException();
        if (entry.Undo) SaveShell(id,null);
        RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Startup,entry.Name[..Math.Min(entry.Name.Length,StartupCatalog.LogLength)],entry.Undo)]);
    });

    public static void ToggleStartup(StartupReview review) => Locked(_ =>
    {
        if (!review.Available || !StartupList().Contains(review)) throw new InvalidOperationException();
        var name = review.Item.Key;
        var id = StartupId(name,review.Folder);
        var before = Approval(name,review.Folder);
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
        using var key = Registry.CurrentUser.CreateSubKey(ApprovalKey(review.Folder));
        if (!Same(Approval(name,review.Folder),before)) throw new InvalidOperationException();
        if (target==null) key.DeleteValue(name); else key.SetValue(name,target,RegistryValueKind.Binary);
        key.Save();
        if (!Same(Approval(name,review.Folder),target)) throw new IOException();
        if (review.Undo) SaveShell(id,null);
        RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Startup,LogName(name),review.Undo)]);
        static string LogName(string name) { var shown=StartupCatalog.Items.Any(i=>i.Key==name) ? name : AppInventory.Clean(StartupCatalog.Title(name)); return shown[..Math.Min(shown.Length,StartupCatalog.LogLength)]; }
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
            key.Save();
        }
        Verify(action==StartAction.Disable ? 0 : original);
        if (action!=StartAction.Disable) SaveShell(id,null);
        if(action!=StartAction.ClearBackup) RecordChanges([new(DateTimeOffset.UtcNow,ChangeArea.Start,rule.ToString(),action!=StartAction.Disable)]);
    });
}
