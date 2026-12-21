using DaDebloater11;
using System.IO;
using System.Text.Json;

internal static class WorkloadTests
{
    sealed class FakeStore : IActivityStore
    {
        public byte[]? Data;
        public bool Fail;
        public ActivityPair? Read()=>Data==null ? null : ActivityPair.Decode(Data);
        public void Replace(Guid? expected,ActivityPair? next)
        {
            if(Fail || expected!=Read()?.Revision) throw new InvalidOperationException();
            Data=next?.Encode();
        }
    }

    public static async Task Run(Action<string,bool> check,bool live)
    {
        void Reject(string name,Action action)
        {
            bool refused=false;
            try { action(); }
            catch(Exception e) when(e is InvalidDataException or InvalidOperationException or JsonException) { refused=true; }
            check(name,refused);
        }
        foreach(var preset in new[]{GameProfile.Light,GameProfile.Medium,GameProfile.Heavy})
        {
            var profile=new SetupProfile(preset,PresetSelection.Defaults(preset),false);
            check("Settings-only profile round trip "+preset,SetupProfile.Decode(profile.Encode())==profile);
        }
        foreach(var group in new[]{"Offers","Explorer","Effects","Recording"})
            check("Bounded quick selection "+group,PresetSelection.Resolve(GameProfile.Light,PresetSelection.QuickSelection(group)).Length>0);
        Reject("Unexpected custom profile action",()=>SetupProfile.Decode("""{"version":1,"preset":"Light","appearance":false,"settings":["RemoveAll"]}"""u8.ToArray()));
        Reject("Duplicate profile entry",()=>SetupProfile.Decode("""{"version":1,"preset":"Light","appearance":true,"settings":["Tips","Tips"]}"""u8.ToArray()));
        Reject("Extra profile instruction",()=>SetupProfile.Decode("""{"version":1,"preset":"Light","appearance":true,"settings":[],"apps":[]}"""u8.ToArray()));
        Reject("Profile too large",()=>SetupProfile.Decode(new byte[16385]));
        byte[] Metadata(string tag,bool draft=false,string? url=null)=>JsonSerializer.SerializeToUtf8Bytes(new { tag_name=tag,draft,html_url=url??ReleaseCheck.Releases+"/tag/"+tag });
        check("GitHub release version",ReleaseCheck.Parse(Metadata("v0.26.0-preview"))==new Version(0,26,0));
        check("Stable release version",ReleaseCheck.Parse(Metadata("v1.0.0"))==new Version(1,0,0));
        Reject("Unexpected version suffix",()=>ReleaseCheck.Parse(Metadata("v1.0.0-extra")));
        Reject("Draft not current",()=>ReleaseCheck.Parse(Metadata("v1.0.0",true)));
        Reject("Untrusted release URL",()=>ReleaseCheck.Parse(Metadata("v1.0.0",url:"https://example.invalid")));
        Reject("Oversize update response",()=>ReleaseCheck.Parse(new byte[ReleaseCheck.Limit+1]));
        int index=0;
        List<int> times=[];
        var first=await WorkloadSampler.Run(()=>Task.FromResult(new LiveReading(index==0 ? null : index*10,100*index++,1000,
            [new("Shell",2,123),new("Player",1,100)])),
            (ms,_)=>{check("Two-second sampling interval",ms==2000);return Task.CompletedTask;},times.Add,default);
        check("Discard warmup and average five samples",first.Cpu==30 && first.Used==300 && first.Processes==3 &&
            times.SequenceEqual([0,2,4,6,8,10]));
        int step=0;
        var dynamic=await WorkloadSampler.Run(()=>{ int i=step++; return Task.FromResult(new LiveReading(5,400+i*100,i<3 ? 4096 : 8192,[new("Shell",1,1)])); },
            (_,_)=>Task.CompletedTask,_=>{},default);
        check("Dynamic memory total changes between readings",dynamic.Total==8192 && dynamic.Used==700 && dynamic.Used<=dynamic.Total);
        Reject("Reading above its own total",()=>ActivitySnapshot.Measure(
            [..Enumerable.Repeat(new LiveReading(1,100,1000,[new("A",1,0)]),4),new LiveReading(1,2000,1000,[new("A",1,0)])],DateTimeOffset.UtcNow));
        var after=first with { Names=new() { ["Shell"]=1,["Chat"]=2 },At=first.At.AddHours(1),Cpu=null };
        var store=new FakeStore();
        var session=new ActivityHistory(store);
        session.Load();
        Reject("No comparison without baseline",()=>session.Record(after,true));
        session.Record(first,false);
        var restarted=new ActivityHistory(store);
        restarted.Load();
        check("Reload baseline after restart",restarted.Current?.Before.Processes==3 && restarted.Current.After==null);
        restarted.Record(after,true);
        var reopened=new ActivityHistory(store);
        reopened.Load();
        check("Saved deltas survive restart and missing CPU",reopened.Current!.After!.Cpu==null &&
            reopened.Current.Changes().SequenceEqual([("Chat",2),("Player",-1),("Shell",-1)]));
        Reject("Stale session cannot clear new results",session.Clear);
        Reject("Earlier timestamp rejected",()=>reopened.Record(after with { At=first.At.AddMinutes(-1) },true));
        store.Fail=true;
        Reject("Failed replace",()=>reopened.Record(first,false));
        check("Failed save preserves pair",reopened.Current.After!=null && store.Read()!.After!=null);
        store.Fail=false;
        reopened.Record(first,false);
        check("New baseline clears stale After",store.Read()?.After==null);
        reopened.Clear();
        check("Clear removes only saved pair",store.Data==null && reopened.Current==null);
        Reject("Corrupt record",()=>ActivityPair.Decode([1,2]));
        Reject("Oversize record",()=>ActivityPair.Decode(new byte[524289]));
        Reject("Invalid CPU",()=>session.Record(first with{Cpu=double.NaN},false));
        Reject("Invalid RAM",()=>session.Record(first with{Used=1001},false));
        Reject("Invalid name",()=>session.Record(first with{Names=new(){["a\nb"]=1}},false));
        Reject("Invalid count",()=>session.Record(first with{Names=new(){["App"]=-1}},false));
        using var cancel=new CancellationTokenSource();
        bool stopped=false;
        try
        {
            await WorkloadSampler.Run(()=>Task.FromResult(new LiveReading(null,0,1,[new("A",1,0)])),
                (_,_)=>{ cancel.Cancel(); return Task.CompletedTask; },_=>{},cancel.Token);
        }
        catch(OperationCanceledException) { stopped=true; }
        check("Canceled sample discarded",stopped);
        if(!live) return;
        var meter=new WindowsScanner.LiveMeter();
        var snapshot=await WorkloadSampler.Run(()=>Task.Run(meter.Read),Task.Delay,_=>{},default);
        check("Live activity measurement",snapshot.Processes>0 && snapshot.Used>0 && snapshot.Cpu is null or >=0 and <=100);
        check("Live snapshot serializable",ActivityPair.Decode(new ActivityPair(Guid.NewGuid(),snapshot,null).Encode()).Before.Processes==snapshot.Processes);
    }
}
