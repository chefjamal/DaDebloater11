using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

// Writes and reads a Windows Installer database through msi.dll. Used by Build-Installer.ps1 only, never by the app.
public sealed class MsiWriter : IDisposable
{
    const string Dll="msi.dll";
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiOpenDatabaseW(string path,IntPtr mode,out uint database);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiDatabaseOpenViewW(uint database,string query,out uint view);
    [DllImport(Dll)] static extern uint MsiViewExecute(uint view,uint record);
    [DllImport(Dll)] static extern uint MsiViewFetch(uint view,out uint record);
    [DllImport(Dll)] static extern uint MsiCreateRecord(uint count);
    [DllImport(Dll)] static extern uint MsiRecordGetFieldCount(uint record);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiRecordSetStringW(uint record,uint field,string value);
    [DllImport(Dll)] static extern uint MsiRecordSetInteger(uint record,uint field,int value);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiRecordSetStreamW(uint record,uint field,string file);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiRecordGetStringW(uint record,uint field,char[] value,ref uint length);
    [DllImport(Dll)] static extern uint MsiDatabaseCommit(uint database);
    [DllImport(Dll)] static extern uint MsiCloseHandle(uint handle);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiGetSummaryInformationW(uint database,string path,uint count,out uint summary);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiSummaryInfoSetPropertyW(uint summary,uint id,uint type,int number,ref long time,string text);
    [DllImport(Dll)] static extern uint MsiSummaryInfoPersist(uint summary);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiGetFileVersionW(string path,char[] version,ref uint versionLength,char[] language,ref uint languageLength);
    [StructLayout(LayoutKind.Sequential)] struct FileHash { public uint Size; public int A,B,C,D; }
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiGetFileHashW(string path,uint options,ref FileHash hash);

    readonly uint database;
    static void Check(uint code,string what) { if(code!=0) throw new Win32Exception((int)code,what+": "+new Win32Exception((int)code).Message); }

    public MsiWriter(string path,bool create) => Check(MsiOpenDatabaseW(path,create ? (IntPtr)3 : IntPtr.Zero,out database),path);
    // Opens an existing package for changes. Used for the test VM's older version only.
    MsiWriter(string path) => Check(MsiOpenDatabaseW(path,(IntPtr)1,out database),path);
    public static MsiWriter Edit(string path) => new(path);

    // Values travel as parameters, never inside the query text. A FileInfo is stored as a stream.
    public void Run(string query,params object[] values)
    {
        Check(MsiDatabaseOpenViewW(database,query,out var view),query);
        uint record=values.Length==0 ? 0 : MsiCreateRecord((uint)values.Length);
        try
        {
            for(int i=0;i<values.Length;i++)
            {
                uint field=(uint)i+1;
                // PowerShell hands over its own wrapper around some values.
                if(values[i]?.GetType() is { Name:"PSObject" } wrapper) values[i]=wrapper.GetProperty("BaseObject").GetValue(values[i]);
                if(values[i]?.GetType().Name=="PSCustomObject") values[i]=null; // PowerShell's empty result
                if(values[i] is int number) Check(MsiRecordSetInteger(record,field,number),query);
                else if(values[i] is FileInfo file) Check(MsiRecordSetStreamW(record,field,file.FullName),query);
                else if(values[i]!=null) Check(MsiRecordSetStringW(record,field,(string)values[i]),query);
            }
            Check(MsiViewExecute(view,record),query);
        }
        finally { if(record!=0) MsiCloseHandle(record); MsiCloseHandle(view); }
    }

    public string[][] Read(string query)
    {
        var rows=new List<string[]>();
        Check(MsiDatabaseOpenViewW(database,query,out var view),query);
        try
        {
            Check(MsiViewExecute(view,0),query);
            while(true)
            {
                uint code=MsiViewFetch(view,out var record);
                if(code==259) return rows.ToArray();
                Check(code,query);
                var row=new string[MsiRecordGetFieldCount(record)];
                for(uint i=0;i<row.Length;i++)
                {
                    var text=new char[4096]; uint length=(uint)text.Length;
                    Check(MsiRecordGetStringW(record,i+1,text,ref length),query);
                    row[i]=new string(text,0,(int)length);
                }
                MsiCloseHandle(record);
                rows.Add(row);
            }
        }
        finally { MsiCloseHandle(view); }
    }

    public void Describe(string title,string subject,string author,string packageCode)
    {
        Check(MsiGetSummaryInformationW(database,null,20,out var summary),"Summary");
        try
        {
            long now=DateTime.UtcNow.ToFileTimeUtc(),none=0;
            foreach(var (id,text) in new[]{(2u,title),(3u,subject),(4u,author),(5u,"Installer"),(7u,"x64;1033"),(9u,packageCode),(18u,"DaDebloater11 Build-Installer")})
                Check(MsiSummaryInfoSetPropertyW(summary,id,30,0,ref none,text),"Summary");
            Check(MsiSummaryInfoSetPropertyW(summary,1,2,1252,ref none,null),"Summary");
            foreach(uint id in new uint[]{12,13}) Check(MsiSummaryInfoSetPropertyW(summary,id,64,0,ref now,null),"Summary");
            // Installer 5.0, compressed files with long names, always asks for administrator rights, read-only recommended.
            foreach(var (id,number) in new[]{(14u,500),(15u,2),(19u,2)}) Check(MsiSummaryInfoSetPropertyW(summary,id,3,number,ref none,null),"Summary");
            Check(MsiSummaryInfoPersist(summary),"Summary");
        }
        finally { MsiCloseHandle(summary); }
    }

    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiOpenPackageExW(string path,uint options,out uint session);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiDoActionW(uint session,string action);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiGetPropertyW(uint session,string name,char[] value,ref uint length);
    [DllImport(Dll,CharSet=CharSet.Unicode)] static extern uint MsiGetTargetPathW(uint session,string folder,char[] value,ref uint length);
    [DllImport(Dll)] static extern uint MsiSetInternalUI(uint level,IntPtr window);

    // Lets Windows work out where everything would go. The machine state is ignored and nothing is installed.
    public static string[] Rehearse(string path,string folder,string property)
    {
        MsiSetInternalUI(2,IntPtr.Zero);
        Check(MsiOpenPackageExW(path,1,out var session),path);
        try
        {
            Check(MsiDoActionW(session,"AppSearch"),"AppSearch");
            bool allowed=MsiDoActionW(session,"LaunchConditions")==0;
            foreach(var action in new[]{"CostInitialize","FileCost","CostFinalize"}) Check(MsiDoActionW(session,action),action);
            var target=new char[1024]; uint a=1024; Check(MsiGetTargetPathW(session,folder,target,ref a),folder);
            var value=new char[1024]; uint b=1024; Check(MsiGetPropertyW(session,property,value,ref b),property);
            return [new string(target,0,(int)a),new string(value,0,(int)b),allowed ? "allowed" : "refused"];
        }
        finally { MsiCloseHandle(session); }
    }

    public void Commit() => Check(MsiDatabaseCommit(database),"Commit");
    public void Dispose() => MsiCloseHandle(database);

    // Null when the file has no version. Windows then compares the hash.
    public static string[] Version(string path)
    {
        var version=new char[64]; var language=new char[256]; uint a=64,b=256;
        uint code=MsiGetFileVersionW(path,version,ref a,language,ref b);
        if(code is 1005 or 1006) return null;
        Check(code,path);
        return [new string(version,0,(int)a),new string(language,0,(int)b)];
    }
    public static int[] Hash(string path)
    {
        var hash=new FileHash { Size=20 };
        Check(MsiGetFileHashW(path,0,ref hash),path);
        return [hash.A,hash.B,hash.C,hash.D];
    }
}
