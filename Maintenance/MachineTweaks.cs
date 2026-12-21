using Microsoft.Win32;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal enum MachineId : byte { LongPaths=1, VerboseStatus, NoBlur, NoActivityFeed, NoPeerDownloads }
internal sealed record MachineOption(MachineId Id,string Title,string Path,string Value,byte Target);
internal interface IMachineHost
{
    Task Check();
    byte Read(MachineOption option);
    bool Confirm(string message);
    IDisposable RestorePoint();
    void Write(MachineOption option,byte state);
}

internal sealed class MachineHost(NamedPipeServerStream pipe) : IMachineHost
{
    public async Task Check()
    {
        Trust.Self(true);
        var pc=await Platform.Scan();
        Require(Planner.Supported(pc,DateOnly.FromDateTime(DateTime.Today)) && pc.Managed==false &&
            !pc.Edition.StartsWith("Core",StringComparison.Ordinal));
        using var client=Trust.CheckClient(pipe);
    }
    public byte Read(MachineOption option)
    {
        using var key=Registry.LocalMachine.OpenSubKey(option.Path);
        return key?.GetValue(option.Value,null,RegistryValueOptions.DoNotExpandEnvironmentNames) switch
        { null=>2, 0=>0, 1=>1, _=>throw new InvalidDataException() };
    }
    public bool Confirm(string message) => MessageBox.Show(message,"Administrator review · all users",
        MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    public IDisposable RestorePoint() => new RestorePoint();
    public void Write(MachineOption option,byte state)
    {
        using var key=Registry.LocalMachine.CreateSubKey(option.Path);
        if (state==2) key.DeleteValue(option.Value);
        else key.SetValue(option.Value,(int)state,RegistryValueKind.DWord);
        key.Flush();
    }
}

internal static class MachineTweaks
{
    const string SystemPolicy=@"SOFTWARE\Policies\Microsoft\Windows\System";
    internal static readonly System.Collections.Immutable.ImmutableArray<MachineOption> Options =
    [
        new(MachineId.LongPaths,"Enable long paths for compatible apps",@"SYSTEM\CurrentControlSet\Control\FileSystem","LongPathsEnabled",1),
        new(MachineId.VerboseStatus,"Show detailed sign-in and shutdown messages",@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System","VerboseStatus",1),
        new(MachineId.NoBlur,"Disable sign-in background blur",SystemPolicy,"DisableAcrylicBackgroundOnLogon",1),
        new(MachineId.NoActivityFeed,"Turn off the Windows activity feed",SystemPolicy,"EnableActivityFeed",0),
        new(MachineId.NoPeerDownloads,"Disable peer downloads for Delivery Optimization",@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization","DODownloadMode",0)
    ];
    internal static byte[] Frame(MachineId id,bool undo,Guid nonce)
    {
        Require(Enum.IsDefined(id) && nonce!=Guid.Empty);
        return [3,(byte)id,(byte)(undo?1:0),..nonce.ToByteArray()];
    }
    internal static async Task<bool> Run(IMachineHost host,IStore store,byte[] wire,Guid nonce,string sid)
    {
        Require(wire.Length==19 && wire.AsSpan().SequenceEqual(Frame((MachineId)wire[1],wire[2]==1,nonce)));
        var option=Options.Single(x=>(byte)x.Id==wire[1]);
        bool undo=wire[2]==1;
        string label="Machine.v1."+option.Id;
        string spent="Machine.Nonce."+nonce.ToString("N");
        Require(!store.HasHistory(spent) && new RepairJournal(store).Inspect()?.Pending!=true);
        var secret=store.Get(true,"Authentication") ?? throw new InvalidDataException();
        Require(secret.Length==32);
        byte[] Seal(byte original,byte active) =>
            [original,active,..HMACSHA256.HashData(secret,Encoding.UTF8.GetBytes($"{label}/{sid}/{original}/{active}"))];
        var receipt=store.Get(false,label);
        if (receipt!=null)
            Require(receipt.Length==34 && receipt[0]<=2 && receipt[1]<=1 &&
                CryptographicOperations.FixedTimeEquals(receipt,Seal(receipt[0],receipt[1])));
        Require(undo == (receipt is { Length:34 } && receipt[1]==1));
        await host.Check();
        var current=host.Read(option);
        var original=undo ? receipt![0] : current;
        var target=undo ? original : option.Target;
        Require(original<=2 && original!=option.Target && (current==original || current==option.Target));
        static string Describe(byte value) => value==2 ? "not configured" : value.ToString();
        if (!host.Confirm($"{(undo?"Undo":"Apply")} · {option.Title}\n\nAll accounts on this computer\nHKLM\\{option.Path}\\{option.Value}\n{Describe(current)} → {Describe(target)}\n\nRestart may be needed. Continue?")) return false;
        long approved=Environment.TickCount64;
        void Save(byte active)
        {
            var data=Seal(original,active);
            store.Put(false,label,data);
            Require(store.Get(false,label)?.SequenceEqual(data)==true);
        }
        await host.Check();
        Require(Environment.TickCount64-approved<90000 && !store.HasHistory(spent) && host.Read(option)==current);
        store.Put(false,spent,wire);
        Require(store.Get(false,spent)?.SequenceEqual(wire)==true);
        if (current!=target)
        {
            using var point=host.RestorePoint();
            await host.Check();
            Require(Environment.TickCount64-approved<90000 && host.Read(option)==current);
            if (!undo) Save(1);
            Require(host.Read(option)==current);
            host.Write(option,target);
            Require(host.Read(option)==target);
        }
        Require(host.Read(option)==target);
        if (undo) Save(0);
        return true;
    }
}
