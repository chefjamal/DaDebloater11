using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

// Home applies the tweaks of the chosen level together with its settings. Each tweak keeps its own Undo on All tweaks,
// and a saved list of names tells Home which ones it turned on, so it can undo them together.
public partial class MainWindow
{
    string[] homeKeys=[];
    bool homeRead;
    GameProfile? pickNext;
    readonly HashSet<string> skippedTweaks=[]; // Unticked on Home. They stay out of this run only.
    readonly HashSet<string> addedExtras=[]; // Options that cost something. Never ticked by the app itself.
    string tweakPicksFor="";

    TweakRowView[] LevelTweaks()
    {
        if(!homeRead || IncludeTweaks.IsChecked!=true || approvedPreset is not { Undo:false }) return [];
        var keys=TweakCatalog.Preset(preset);
        var extras=TweakCatalog.Optional(preset);
        return [..tweakRows.Where(r=>r.Usable && !r.On && (extras.ContainsKey(r.Tweak.Key) ? addedExtras.Contains(r.Tweak.Key) : keys.Contains(r.Tweak.Key) && !skippedTweaks.Contains(r.Tweak.Key)))];
    }
    TweakRowView[] HomeTweaks() => [..LevelTweaks().Where(r=>Appearance.IsChecked==true || !r.Tweak.Look)];
    TweakRowView[] AppliedTweaks() => [..tweakRows.Where(r=>r.Usable && r.On && homeKeys.Contains(r.Tweak.Key))];

    public string[] HomeTweakKeys => [..HomeTweaks().Select(r=>r.Tweak.Key)];
    static string Many(int count,string word)=>$"{count} {word}{(count==1 ? "" : "s")}";
    void ShowHomeTweaks()
    {
        bool undo=approvedPreset?.Undo==true;
        int next=HomeTweaks().Length,active=AppliedTweaks().Length,missing=undo ? tweakRows.Count(r=>r.Usable && !r.On && TweakCatalog.Preset(preset).Contains(r.Tweak.Key)) : 0,locked=AdminTweaks.Enabled ? 0 : tweakRows.Count(r=>r.Admin && !r.On && TweakCatalog.Preset(preset).Contains(r.Tweak.Key));
        TweakLine.Visibility=!homeRead || approvedPreset==null || undo && active+missing==0 ? Visibility.Collapsed : Visibility.Visible;
        IncludeTweaks.Visibility=undo ? Visibility.Collapsed : Visibility.Visible;
        SeeTweaks.Visibility=!undo || missing>0 ? Visibility.Visible : Visibility.Collapsed;
        UndoTweaks.Visibility=!undo && active>0 ? Visibility.Visible : Visibility.Collapsed;
        UndoTweaks.Content=$"Undo {Many(active,"tweak")}";
        TweakLineTitle.Text=undo ? active==0 ? $"{preset} also has {Many(missing,"tweak")}" : $"{Many(active,"tweak")} from this level {(active==1 ? "is" : "are")} on" : $"Include the tweaks of {preset}";
        TweakLineHint.Text=undo ? (active>0 ? "Undo settings puts these back too." : "")+(missing>0 ? (active>0 ? $" {missing} more are" : "They are")+" not on. Press Choose to add them." : "") :
            (IncludeTweaks.IsChecked!=true ? "Off. Only the settings change." : next>0 ? $"{Many(next,"tweak")} against ads, tracking and delays." : "Nothing left to turn on.")+
            (active>0 ? $" {active} already on." : "")+(locked>0 ? $" {locked} more need administrator rights. Use the installed app for those." : "");
        if(next>0 && approvedPreset is { } plan)
        {
            int count=plan.Changes.Count(x=>x.From!=x.To);
            PresetTitle.Text=$"{(Edited ? "Custom" : preset.ToString())}: "+(count>0 ? Many(count,"setting")+" and " : "")+Many(next,"tweak")+" will change";
            if(count==0) PresetHint.Text="The settings are already in place. You see the full list of tweaks before anything changes.";
        }
        if(homeRead)
        {
            // The same number as on the card. The line below says how many of them still change.
            TweaksTally.Text=Many(undo ? active : LevelSize(preset,Appearance.IsChecked==true),"tweak");
            int already=tweakRows.Count(r=>r.On && (!r.Admin || AdminTweaks.Enabled) && (Appearance.IsChecked==true || !r.Tweak.Look) && TweakCatalog.Preset(preset).Contains(r.Tweak.Key));
            TweaksNote.Text=undo ? "On from this level" : next>0 ? already>0 ? $"{next} new, {already} already on" : $"{next} will be turned on" : IncludeTweaks.IsChecked!=true ? "Left out" : "Nothing left to turn on";
        }
        FillTweakPicks(undo);
        UpdateRemoval();
    }

    // Built again only when the list itself changes, so a tick keeps its place and the keyboard focus.
    void FillTweakPicks(bool undo)
    {
        if(!homeRead || approvedPreset==null) { TweakPicks.Children.Clear(); tweakPicksFor=""; return; }
        var level=TweakCatalog.Preset(preset);
        var extras=TweakCatalog.Optional(preset);
        TweakRowView[] rows=undo ? AppliedTweaks() : [..tweakRows.Where(r=>r.Usable && !r.On && (level.Contains(r.Tweak.Key) || extras.ContainsKey(r.Tweak.Key)))];
        bool include=IncludeTweaks.IsChecked==true,look=Appearance.IsChecked==true;
        var made=$"{undo}|"+string.Join(',',rows.Select(r=>r.Tweak.Key));
        if(made!=tweakPicksFor)
        {
            TweakPicks.Children.Clear();
            tweakPicksFor=made;
            var looks=TweakTopics.SelectMany(t=>t.Groups).ToDictionary(g=>g.Group);
            foreach(var group in rows.GroupBy(r=>undo || !extras.TryGetValue(r.Tweak.Key,out var topic) ? r.Tweak.Group : OptionalMark+topic).OrderBy(g=>g.Key.StartsWith(OptionalMark,StringComparison.Ordinal)))
            {
                var column=new StackPanel { Margin=new Thickness(0,0,0,20) };
                column.Children.Add(group.Key.StartsWith(OptionalMark,StringComparison.Ordinal) ? PickHeading(group.Key,Icons.Help,"Warning") : PickHeading(group.Key,looks[group.Key].Glyph,looks[group.Key].Tone));
                foreach(var row in group)
                {
                    var tweak=row.Tweak;
                    var label=PickLabel(tweak.Title,tweak.Risk=="Low" ? "Low risk" : tweak.Risk+" risk");
                    if(undo) { label.Margin=new Thickness(8,6,0,6); label.ToolTip=tweak.Detail; column.Children.Add(label); continue; }
                    var box=PickBox(label,tweak.Title,tweak.Detail+(tweak.Admin ? "\nNeeds administrator permission." : ""));
                    box.Tag=tweak;
                    box.Click += (_,_)=>
                    {
                        if(extras.ContainsKey(tweak.Key)) { if(box.IsChecked==true) addedExtras.Add(tweak.Key); else addedExtras.Remove(tweak.Key); }
                        else if(box.IsChecked==true) skippedTweaks.Remove(tweak.Key); else skippedTweaks.Add(tweak.Key);
                        ShowPreset(true);
                    };
                    column.Children.Add(box);
                }
                TweakPicks.Children.Add(column);
            }
        }
        foreach(var box in TweakPicks.Children.OfType<StackPanel>().SelectMany(c=>c.Children.OfType<CheckBox>()))
        {
            var tweak=(Tweak)box.Tag;
            box.IsEnabled=include && (look || !tweak.Look);
            box.IsChecked=box.IsEnabled && (extras.ContainsKey(tweak.Key) ? addedExtras.Contains(tweak.Key) : !skippedTweaks.Contains(tweak.Key));
        }
    }

    const string OptionalMark="Your choice: ";

    // High-risk options need a yes of their own, after the list was reviewed.
    bool AcceptRisk(IEnumerable<TweakRowView> chosen)
    {
        var risky=chosen.Where(r=>!r.On && r.Tweak.Risk=="High").ToArray();
        return risky.Length==0 || MessageBox.Show(this,"High risk. Read each one before you continue.\n\n"+string.Join("\n\n",risky.Take(8).Select(r=>r.Tweak.Title+"\n"+r.Tweak.Detail))+
            (risky.Length>8 ? $"\n\nand {risky.Length-8} more" : "")+"\n\nTurn these on?","High-risk changes",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    }

    // What each level holds on this PC. Look changes only count while they are included.
    int LevelSize(GameProfile profile,bool look)
    {
        var keys=TweakCatalog.Preset(profile);
        return tweakRows.Count(r=>(!r.Admin || AdminTweaks.Enabled) && (look || !r.Tweak.Look) && keys.Contains(r.Tweak.Key));
    }
    void ShowLevelSizes()
    {
        bool look=Appearance.IsChecked==true;
        foreach(var (text,profile) in new[]{(LightSize,GameProfile.Light),(MediumSize,GameProfile.Medium),(HeavySize,GameProfile.Heavy)})
        {
            var mask=PresetSelection.Defaults(profile);
            text.Text=$"{System.Numerics.BitOperations.PopCount(look ? mask : PresetSelection.WithoutAppearance(mask))} settings, "+
                $"{LevelSize(profile,look)} tweaks";
        }
    }

    void IncludeClick(object sender,RoutedEventArgs e) => ShowPreset(true);
    void OpenLevelTweaks(object sender,RoutedEventArgs e)
    {
        if(!CanRun) return;
        pickNext=preset;
        Nav.SelectedItem=TweakPage;
    }

    static IEnumerable<string> TweakLines(IEnumerable<TweakRowView> rows)=>rows.Select(r=>
        $"{(r.On ? "Undo" : "Turn on")}  ·  {r.Tweak.Title}  ·  {RiskWord(r.Tweak.Risk)} risk\n{(r.On ? "Puts the saved original back." : r.Tweak.Detail)}");

    sealed record TweakJob(TweakRowView[] Rows,Dictionary<string,bool> Expected) { public int Left; public string Note=""; }
    static TweakJob NewJob(TweakRowView[] rows)=>new(rows,rows.ToDictionary(r=>r.Tweak.Key,r=>!r.On));

    // The caller has shown the list and marked the window as busy.
    async Task CommitTweaks(TweakJob job,bool home)
    {
        try
        {
            await Task.Run(()=>
            {
                // Saved first, so a stopped run can still be undone from Home.
                // One turned on or undone by hand is no longer part of the level.
                var keys=job.Rows.Where(r=>!r.On).Select(r=>r.Tweak.Key).ToArray();
                var saved=PersonalSettings.HomeTweaks();
                if(keys.Length>0 && (home || saved.Length>0)) PersonalSettings.SaveHomeTweaks(home ? saved.Union(keys) : saved.Except(keys));
                // Undo first. A choice that replaces another one can only be read after that.
                foreach(var row in job.Rows.Where(r=>!r.Tweak.Admin).OrderByDescending(r=>r.On))
                    try
                    {
                        var now=PersonalSettings.InspectTweak(row.Tweak)!;
                        job.Left+=PersonalSettings.ApplyTweak(row.Plan is { } seen && !seen.SameChange(now) ? seen : now);
                    }
                    catch(Exception ex) when(ex is not OutOfMemoryException) { }
                PersonalSettings.AnnounceSettings();
            });
            foreach(bool undo in new[]{true,false})
            {
                var keys=job.Rows.Where(r=>r.Tweak.Admin && r.On==undo).Select(r=>r.Tweak.Key).ToArray();
                if(keys.Length==0) continue;
                try { await AdminTweaks.Launch(keys,undo); }
                catch(Win32Exception) { job.Note=" Administrator permission was not given."; break; }
            }
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { job.Note=" Not every step could start."; }
    }

    // The result comes from reading Windows again, not from what the steps above reported.
    async Task<string> FinishTweaks(TweakJob job)
    {
        if(tweakLoad is { IsCompleted:false } running) await running;
        await LoadTweaks();
        var done=tweakRows.Where(r=>job.Expected.TryGetValue(r.Tweak.Key,out var on) && r.On==on).ToArray();
        var missed=job.Rows.Where(r=>!done.Contains(r)).ToArray();
        try
        {
            foreach(var group in done.Where(r=>r.Tweak.Admin).GroupBy(r=>!job.Expected[r.Tweak.Key])) PersonalSettings.RecordTweaks(group.Select(r=>r.Tweak.Key),group.Key);
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { job.Note+=" Change history was not updated."; }
        return $"{done.Length} of {job.Rows.Length} {(job.Rows.Length==1 ? "tweak" : "tweaks")} changed."+(done.Length==0 ? "" : done.Any(r=>r.Tweak.Admin) ? " Restart to finish." : " Sign out and back in to finish.")+
            (job.Left>0 ? $" {job.Left} values changed outside the app were left alone." : "")+(missed.Length>0 ? " Not changed: "+string.Join(", ",missed.Take(6).Select(r=>r.Tweak.Title))+(missed.Length>6 ? " and more." : ".") : "")+job.Note;
    }

    async void UndoHomeTweaks(object sender,RoutedEventArgs e)
    {
        var rows=AppliedTweaks();
        if(!CanRun || rows.Length==0 || !ReviewChanges("Undo tweaks","This puts back what Home changed. Tweaks you turned on yourself on All tweaks stay on.",TweakLines(rows),"Undo tweaks")) return;
        var job=NewJob(rows);
        SetWorking(true);
        try { await CommitTweaks(job,true); }
        finally { SetWorking(false); }
        PresetResult.Text=await FinishTweaks(job);
        model.Record(PresetResult.Text);
    }
}
