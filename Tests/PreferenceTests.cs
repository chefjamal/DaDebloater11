using DaDebloater11;
using System.IO;

internal static class PreferenceTests
{
    sealed class Fake(Choice value) : IPreferenceStore
    {
        internal Choice Current = value;
        internal SavedChoice? Saved;
        internal int Writes;
        internal bool LoseBackup, IgnoreWrite, FailWrite;
        public Choice Read(Preference id) => Current;
        public SavedChoice? Backup(Preference id) => Saved;
        public void Save(Preference id,SavedChoice? data) { if (!LoseBackup) Saved = data; }
        public void Write(Preference id,Choice data)
        {
            if (Saved == null) throw new Exception("Write before backup");
            Writes++;
            if (!IgnoreWrite) Current = data;
            if (FailWrite) throw new IOException();
        }
    }

    static bool Blocked(Action action)
    {
        try { action(); return false; }
        catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or InvalidDataException)
        { return true; }
    }

    internal static void Run(Action<string,bool> check)
    {
        check("Exactly one row per preference", Preferences.Options.Select(o=>o.Id).Order().SequenceEqual(Enum.GetValues<Preference>()));
        check("Unique WinGet identities", SoftwareCatalog.Items.Select(i=>i.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()==SoftwareCatalog.Items.Length);
        foreach (var id in Enum.GetValues<Preference>())
        {
            foreach (var original in Enum.GetValues<Choice>())
            {
                var fake = new Fake(original);
                if (original == Choice.Default && id is not (Preference.TaskView or Preference.TaskbarCenter or Preference.TaskbarFlash or Preference.ShowDesktop))
                {
                    check($"Refuse missing {id}",Blocked(() => Preferences.Preview(fake,id)));
                    continue;
                }
                var change = Preferences.Preview(fake,id);
                check($"Preview only {id} {original}", fake.Writes == 0 && fake.Saved == null && !change.Undo);
                Preferences.Commit(fake,change);
                check($"Verified change {id} {original}", fake.Current != original && fake.Saved?.Original == original &&
                    Blocked(() => Preferences.Commit(fake,change)));
                Preferences.Commit(fake,Preferences.Preview(fake,id));
                check($"Exact undo {id} {original}",fake.Current == original && fake.Saved == null && fake.Writes == 2);
            }
            var sample = new Fake(Choice.On) { LoseBackup=true };
            var plan = Preferences.Preview(sample,id);
            check($"Refuse lost backup {id}", Blocked(() => Preferences.Commit(sample,plan)) && sample.Writes == 0);
            sample.LoseBackup=false;
            sample.IgnoreWrite=true;
            check($"Readback failure {id}", Blocked(() => Preferences.Commit(sample,plan)) && sample.Saved != null);
            var clear = Preferences.Preview(sample,id);
            Preferences.Commit(sample,clear);
            check($"Stale intent cleanup {id}",clear.AlreadyRestored && sample.Writes == 1 && sample.Saved == null);
            sample.IgnoreWrite=false;
            sample.FailWrite=true;
            check($"Interrupted write {id}",Blocked(() => Preferences.Commit(sample,plan)) && Preferences.Preview(sample,id).Undo);
            sample.FailWrite=false;
            Preferences.Commit(sample,Preferences.Preview(sample,id));
            check($"Recovered after failure {id}",sample.Current == Choice.On && sample.Saved == null);
            sample.Saved=new(Choice.On,Choice.On);
            check($"Corrupt backup refused {id}",Blocked(() => Preferences.Preview(sample,id)));
        }
        var drift = new Fake(Choice.On) { Saved=new(Choice.Default,Choice.Off) };
        check("Task View drift refusal",Blocked(() => Preferences.Preview(drift,Preference.TaskView)));
        check("Unknown action refused",Blocked(() => Preferences.Preview(drift,(Preference)999)));
        const string official = """{"Name":"winget","Type":"Microsoft.PreIndexed.Package","Arg":"https://cdn.winget.microsoft.com/cache","Data":"Microsoft.Winget.Source_8wekyb3d8bbwe","Identifier":"Microsoft.Winget.Source_8wekyb3d8bbwe"}""";
        check("Microsoft WinGet source",SoftwareCatalog.OfficialSource(official));
        foreach (string invalid in new[]{ "{}", "[]", "x", official.Replace("https:","http:"), official.Replace("cdn.","other."),
            official.Replace("PreIndexed","Rest"), official.Replace("Identifier","missing"), official.Replace("8weky","other"),
            official.Replace("{","{\"Name\":\"winget\",") })
            check("Reject untrusted source",!SoftwareCatalog.OfficialSource(invalid));
        check("All categories represented",SoftwareCatalog.Categories.Length==12 &&
            SoftwareCatalog.Categories.Sum(c=>SoftwareCatalog.Find("",c).Length)==223);
        check("Combined category and word search",SoftwareCatalog.Find(" chrome GOOGLE ","Browsers").Single().Id=="Google.Chrome.EXE" &&
            SoftwareCatalog.Find("chrome","Gaming").Length==0 && SoftwareCatalog.Find("","unknown").Length==0);
        foreach (var app in SoftwareCatalog.Items)
        {
            string[] expected = ["install","--id",app.Id,"--exact","--source","winget","--scope","user","--no-upgrade"];
            if (app.Format=="portable") expected=[..expected,"--installer-type","portable"];
            check($"User-only exact {app.Id}",SoftwareCatalog.InstallArguments(app).SequenceEqual(expected));
            check($"Metadata {app.Id}",Uri.CheckHostName(app.DownloadHost)==UriHostNameType.Dns &&
                app.Format is "portable" or "user" or "appx" or "msix" && SoftwareCatalog.Find(app.Id,app.Category).Contains(app));
            check($"Reject forged format {app.Id}",Blocked(()=>SoftwareCatalog.InstallArguments(app with { Format="--override" })));
            check($"Reject forged {app.Id}",Blocked(() => SoftwareCatalog.InstallArguments(app with { Id = app.Id + " --force" })));
        }
    }
}
