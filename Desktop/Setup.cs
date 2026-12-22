using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace DaDebloater11;

public partial class MainWindow
{
    static bool LocalProfile(string path)
    {
        if(!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\",StringComparison.Ordinal) ||
            !path.EndsWith(".json",StringComparison.OrdinalIgnoreCase) || path.AsSpan(2).Contains(':') ||
            new DriveInfo(Path.GetPathRoot(path)!).DriveType!=DriveType.Fixed) return false;
        for(var dir=Directory.GetParent(path);dir!=null;dir=dir.Parent)
            if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
        return true;
    }

    void ManageProfile(object sender,RoutedEventArgs args)
    {
        if(!CanRun || approvedPreset?.Undo==true) { ActivityMessage.Text="Finish the scan or undo the active preset first."; return; }
        var link=new MenuItem { Header="Save selections…" };
        var import=new MenuItem { Header="Import for review…" };
        var menu=new ContextMenu { PlacementTarget=(Button)sender };
        link.Click+=(_,_)=>ProfileFile(false);
        import.Click+=(_,_)=>ProfileFile(true);
        menu.Items.Add(link);
        menu.Items.Add(import);
        menu.IsOpen=true;
    }

    void ProfileFile(bool load)
    {
        if(!CanRun || approvedPreset?.Undo==true) return;
        try
        {
            FileDialog picker=load ? new OpenFileDialog() : new SaveFileDialog { FileName=$"DaDebloater-{preset}-{DateTime.Now:yyyyMMdd-HHmmss}.json" };
            picker.Filter="Settings profile (*.json)|*.json";
            picker.AddExtension=true;
            if(picker.ShowDialog(this)!=true) return;
            var path=picker.FileName;
            if(!LocalProfile(path)) throw new InvalidDataException();
            if(!load)
            {
                var bytes=new SetupProfile(preset,picks,Appearance.IsChecked==true).Encode();
                using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                output.Write(bytes);
                ActivityMessage.Text="Saved settings only. App and startup choices are excluded.";
                return;
            }
            if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException();
            using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(input.Length is 0 or >16384) throw new InvalidDataException();
            var data=new byte[input.Length];
            input.ReadExactly(data);
            var profile=SetupProfile.Decode(data);
            if(!ReviewChanges("Load settings for review","Replaces unsaved choices. All apps will be kept.",
                [profile.Preset.ToString(),profile.Appearance ? "Include UI changes" : "Keep existing interface"],"Load selection")) return;
            preset=profile.Preset;
            picks=profile.Selection;
            Appearance.IsChecked=profile.Appearance;
            ShowPreset();
            Customize.IsExpanded=true;
            ActivityMessage.Text="Profile loaded for review. Nothing applied.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { ActivityMessage.Text="Use a valid local profile or a new filename on a fixed drive."; }
    }

    void StartSetup(object sender,RoutedEventArgs args)
    {
        if(!CanRun || approvedPreset?.Undo==true || model.CurrentScan is not {} scan)
        { ActivityMessage.Text="Wait for a supported personal scan or undo the active preset first."; return; }
        // Optional. Windows asks for admin approval itself, so the app cannot tell whether a point was created.
        var safety=new StackPanel();
        var restore=new Button { Content="Open System Protection ↗",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,12) };
        restore.Click+=(_,_)=>OpenTool(ToolDirectory.RestorePoint);
        safety.Children.Add(restore);
        if(!ReviewChanges("1 / 5    Create a restore point","Recommended before your first change. Windows opens its own page and may ask for admin approval.",
            ["1. Select your system drive, usually C:.","2. If Protection is Off, choose Configure and turn it on.","3. Choose Create, enter a name and wait for Windows to confirm.",
             "A restore point covers system files, drivers and the registry. It does not back up personal files or app data, and it is separate from Undo in this app."],
            "Choose a preset",safety)) return;
        var first=new StackPanel();
        var level=new ComboBox { ItemsSource=new[]{"Light · tips and prompts","Medium · promotions and privacy",
            "Heavy · Explorer, effects and replay capture"},SelectedIndex=0,Margin=new Thickness(0,8,0,10) };
        var usage=new ComboBox { ItemsSource=SetupPlan.Choices,DisplayMemberPath=nameof(SetupPlan.Name) };
        var why=new TextBlock { MaxWidth=485,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0) };
        usage.SelectionChanged+=(_,_)=>{
            if(usage.SelectedItem is SetupPlan plan)
            {
                level.SelectedIndex=plan.Level==GameProfile.Medium ? 1 : 0;
                why.Text=plan.Reason;
            }
        };
        level.SelectionChanged+=(_,_)=>{
            if(usage.SelectedItem is SetupPlan plan)
                why.Text=level.SelectedIndex==(plan.Level==GameProfile.Medium ? 1 : 0) ? plan.Reason : "Manual preset override. Your software suggestions stay the same.";
        };
        usage.SelectedIndex=WindowsScanner.SuggestedSetup();
        first.Children.Add(usage);
        first.Children.Add(why);
        first.Children.Add(level);
        var appearance=new CheckBox { Content="Include interface changes",IsChecked=false };
        first.Children.Add(appearance);
        if(!ReviewChanges("2 / 5    Choose a starting point","Light keeps changes small. Heavy may affect game recording. Nothing runs during setup.",
            ["The final step replaces unsaved selections. Undo restores settings separately from apps."],"Choose apps to keep",first)) return;
        var setup=(SetupPlan)usage.SelectedItem;
        var chosen=level.SelectedIndex switch { 2=>GameProfile.Heavy,1=>GameProfile.Medium,_=>GameProfile.Light };
        var keep=new StackPanel();
        if(recoveryAvailable)
            foreach(var item in ProfileApps.Candidates(scan,chosen,DateOnly.FromDateTime(DateTime.Today)))
            {
                if(savedApps.Any(s=>s.Family==item.Family)) continue;
                var app=ProfileApps.Lookup(item.Family);
                keep.Children.Add(new CheckBox { IsChecked=true,Tag=item,Content=new TextBlock { Text=app.Name+" · "+app.Impact,MaxWidth=500 } });
            }
        if(!ReviewChanges("3 / 5    Keep your apps","Checked apps stay installed. Uncheck only to propose removal. Removing an app can erase its data.",
            keep.Children.Count==0 ? ["No eligible apps available."] : [],"Choose software",keep)) return;
        var remove=keep.Children.OfType<CheckBox>().Where(x=>x.IsChecked==false).Select(x=>(Removal)x.Tag).ToArray();
        var software=new StackPanel();
        foreach(var item in AppLists.Bundle(setup.Bundle))
            software.Children.Add(new CheckBox { Tag=item,Content=item.Name+" · "+item.InstallKind });
        if(!ReviewChanges("4 / 5    Add essentials","Optional. These replace the install queue for separate review. Machine installs require additional approval.",
            [],"Review setup",software)) return;
        var installs=software.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(Software)x.Tag).ToArray();
        ulong mask;
        try { mask=PersonalSettings.ReviewPreset(chosen,setup.Selection(chosen)).Backup.Selection ?? setup.Selection(chosen); }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { ActivityMessage.Text="Review existing Undo records and supported preferences before setup."; return; }
        var ids=PresetSelection.Resolve(chosen,appearance.IsChecked==true ? mask : PresetSelection.WithoutAppearance(mask));
        if(!ReviewChanges("5 / 5    Review setup","Load these choices into Overview. Back up app data first. Use Apply on Overview and review the queue separately under Install apps.",
            new[]{ $"{chosen} · {ids.Length} settings · {remove.Length} removals · {installs.Length} installs" }
                .Concat(remove.Select(r=>"Remove · "+ProfileApps.Lookup(r.Family).Name))
                .Concat(installs.Select(i=>"Queue · "+i.Name)).Concat(ids.Select(GameProfiles.Label)),"Load choices")) return;
        if(!CanRun || model.CurrentScan!=scan || !Actions.StageQueue(installs)) return;
        preset=chosen;
        picks=mask;
        Appearance.IsChecked=appearance.IsChecked==true;
        ShowPreset();
        foreach(var box in KeepRows.Children.OfType<CheckBox>())
            if(box.Tag is Removal item && remove.Contains(item)) box.IsChecked=false;
        ActivityMessage.Text=$"Review below · {SelectedApps().Length} proposed removals. Install apps · {installs.Length} queued. Nothing applied.";
    }
}
