using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace DaDebloater11;

// Administrator changes start this program again with full rights. That is only safe from a folder other programs cannot change.
public static class ProtectedInstall
{
    // The Maintenance client owns the plain DaDebloater11 folder and accepts no other files there.
    public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"DaDebloater11 Desktop");
    public const string Starter="DaDebloater11.Admin.exe";
    static readonly Lazy<bool> ready=new(()=>Check(Folder,Environment.ProcessPath,AppContext.BaseDirectory));
    public static bool Ready=>ready.Value;

    // Every file counts, because Windows loads libraries from this folder. The app must bring its own .NET, so no outside setting can point it to another.
    public static bool Check(string folder,string? image,string home)
    {
        try
        {
            if(!string.Equals(image,Path.Combine(folder,"DaDebloater11.exe"),StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.TrimEndingDirectorySeparator(home),folder,StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(folder,"coreclr.dll")) ||
                !File.Exists(Path.Combine(folder,"Windows.dll")) || !File.Exists(Path.Combine(folder,Starter))) return false;
            var root=new DirectoryInfo(folder);
            return Safe(root) && root.EnumerateFileSystemInfos("*",new EnumerationOptions { RecurseSubdirectories=true,AttributesToSkip=0,IgnoreInaccessible=false }).All(Safe);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or SystemException) { return false; }
    }

    static bool Safe(FileSystemInfo node) => node.Exists && !node.Attributes.HasFlag(FileAttributes.ReparsePoint) &&
        Safe(node is DirectoryInfo folder ? folder.GetAccessControl(AccessControlSections.Owner|AccessControlSections.Access) : ((FileInfo)node).GetAccessControl(AccessControlSections.Owner|AccessControlSections.Access));

    public static bool Safe(FileSystemSecurity acl)
    {
        if(!Trusted(acl.GetOwner(typeof(SecurityIdentifier)))) return false;
        const FileSystemRights read=FileSystemRights.ReadAndExecute|FileSystemRights.Synchronize;
        // An inherit-only entry says nothing about this item. Each item below is checked on its own.
        return acl.GetAccessRules(true,true,typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().All(r=>r.AccessControlType==AccessControlType.Deny ||
            r.PropagationFlags.HasFlag(PropagationFlags.InheritOnly) || Trusted(r.IdentityReference) || (r.FileSystemRights & ~read)==0);
    }

    static bool Trusted(IdentityReference? id) => id is SecurityIdentifier sid && (sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid) ||
        sid.Value=="S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"); // TrustedInstaller
}
