using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace DaDebloater11;

public sealed partial class WindowsScanner
{
    public sealed class LiveMeter(bool detailed=false)
    {
        Times? previous;
        Dictionary<(int,long),double> prior=[];
        long stamp;
        public LiveReading Read()
        {
            var now=CpuNow();
            double? cpu=previous is Times a && now is Times b ? CpuDelta(b.Idle-a.Idle,b.Kernel-a.Kernel,b.User-a.User) : null;
            previous=now;
            Memory mem=new(){ Size=(uint)Marshal.SizeOf<Memory>() };
            if(!GlobalMemoryStatusEx(ref mem) || mem.Total==0 || mem.Total>long.MaxValue || mem.Total<mem.Available)
                throw new InvalidOperationException();
            var next=new Dictionary<(int,long),double>();
            long tick=Stopwatch.GetTimestamp();
            double capacity=Stopwatch.GetElapsedTime(stamp,tick).TotalSeconds*Environment.ProcessorCount;
            var groups=new Dictionary<string,(int Count,long Bytes,double? Cpu)>(StringComparer.OrdinalIgnoreCase);
            var samples=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            foreach(var p in Process.GetProcesses())
            {
                using(p)
                {
                    if(p.Id==0) continue;
                    string name="(unavailable)";
                    long bytes=0;
                    double? load=null;
                    try
                    {
                        name=AppInventory.Clean(p.ProcessName);
                        bytes=p.WorkingSet64;
                        if(detailed)
                        {
                            var id=(p.Id,p.StartTime.ToUniversalTime().Ticks);
                            double cumulative=p.TotalProcessorTime.TotalSeconds;
                            next[id]=cumulative;
                            if(capacity>0 && prior.TryGetValue(id,out var last) && cumulative>=last)
                                load=Math.Min(100,(cumulative-last)*100/capacity);
                        }
                    }
                    catch(Exception ex) when(ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) {}
                    samples.TryAdd(name,p.Id);
                    var old=groups.GetValueOrDefault(name);
                    groups[name]=(old.Count+1,old.Bytes+bytes,old.Count==0 ? load : old.Cpu+load);
                }
            }
            prior=next;
            stamp=tick;
            if(groups.Count==0) throw new InvalidOperationException();
            return new(cpu,(long)(mem.Total-mem.Available),(long)mem.Total,
                groups.Select(g=>new ProcessGroup(g.Key,g.Value.Count,g.Value.Bytes,g.Value.Cpu))
                    .OrderByDescending(g=>g.WorkingBytes).ToArray()) { Samples=samples };
        }
    }
}

public static partial class PersonalSettings
{
    public sealed class ActivityStore : IActivityStore
    {
        const string Path=@"Software\DaDebloater11\Measurements";
        const string Key="ComparisonV1";
        static readonly byte[] Salt=Encoding.UTF8.GetBytes("DaDebloater11/Activity/v1/"+Environment.MachineName);

        public ActivityPair? Read()
        {
            using var key=Registry.CurrentUser.OpenSubKey(Path);
            var value=key?.GetValue(Key,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            if(value==null) return null;
            if(value is not byte[] { Length:>0 and <=550000 } data) throw new InvalidDataException();
            return ActivityPair.Decode(ProtectedData.Unprotect(data,Salt,DataProtectionScope.CurrentUser));
        }

        public void Replace(Guid? expected,ActivityPair? next) => Locked(_ =>
        {
            if(Read()?.Revision!=expected) throw new InvalidOperationException();
            using var key=Registry.CurrentUser.CreateSubKey(Path);
            if(next==null) key.DeleteValue(Key,false);
            else key.SetValue(Key,ProtectedData.Protect(next.Encode(),Salt,DataProtectionScope.CurrentUser),RegistryValueKind.Binary);
            if(Read()?.Revision!=next?.Revision) throw new InvalidDataException();
        });
    }
}
