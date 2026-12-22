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
        if(!CanUseApps || approvedPreset?.Undo==true) { ToolNote.Text="Wait for the scan to finish, or undo the active settings on Home first."; return; }
        var link=Look.Item("Save my choices to a file…",Icons.Save);
        var import=Look.Item("Load choices from a file…",Icons.Import);
        var menu=new ContextMenu { PlacementTarget=(Button)sender,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom };
        link.Click+=(_,_)=>ProfileFile(false);
        import.Click+=(_,_)=>ProfileFile(true);
        menu.Items.Add(link);
        menu.Items.Add(import);
        menu.IsOpen=true;
    }

    // Both fill in Home, so they continue there.
    void SetupFromTools(object sender,RoutedEventArgs args)
    {
        if(!CanUseApps || model.CurrentScan==null || approvedPreset?.Undo==true)
        { ToolNote.Text="Guided setup needs a finished scan on a supported PC that is not managed by work or school. If settings are active, undo them on Home first."; return; }
        Nav.SelectedItem=OverviewPage;
        StartSetup(sender,args);
    }

    void ProfileFile(bool load)
    {
        Nav.SelectedItem=OverviewPage;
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
                GuideMessage.Text="Your setting choices are saved. App and startup choices are not part of the file.";
                return;
            }
            if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException();
            using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(input.Length is 0 or >16384) throw new InvalidDataException();
            var data=new byte[input.Length];
            input.ReadExactly(data);
            var profile=SetupProfile.Decode(data);
            if(!ReviewChanges("Load your saved choices","This replaces what is ticked now. All apps are kept and nothing changes on your PC yet.",
                [$"Level: {profile.Preset}",profile.Appearance ? "Look changes are included." : "The look of Windows stays as it is."],"Load choices")) return;
            preset=profile.Preset;
            picks=profile.Selection;
            Appearance.IsChecked=profile.Appearance;
            IncludeTweaks.IsChecked=false;
            ShowPreset();
            SettingsPart.IsChecked=true;
            GuideMessage.Text="Your choices are loaded. Look them over below. Nothing has changed on your PC.";
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { GuideMessage.Text="That file did not work. To load, choose a file saved by this app. To save, choose a new name on a drive inside this PC."; }
    }

    void StartSetup(object sender,RoutedEventArgs args)
    {
        if(!CanRun || approvedPreset?.Undo==true || model.CurrentScan is not {} scan)
        { GuideMessage.Text="Guided setup needs a finished scan on a supported PC that is not managed by work or school. If settings are active, undo them first."; return; }
        // Optional. Windows asks for admin approval itself, so the app cannot tell whether a point was created.
        var safety=new StackPanel();
        var restore=new Button { Content="Open System Protection",HorizontalAlignment=HorizontalAlignment.Left }.With(Icons.Open);
        restore.Click+=(_,_)=>OpenTool(ToolDirectory.RestorePoint);
        safety.Children.Add(restore);
        if(!ReviewChanges("1 / 5    Create a restore point","A safety net for your first change. This step is optional. Windows opens its own window and may ask for administrator approval.",
            ["1. Select your system drive, usually C:.","2. If Protection is Off, choose Configure and turn it on.","3. Choose Create, enter a name and wait for Windows to confirm.",
             "A restore point covers system files, drivers and the registry. It does not back up personal files or app data, and it is separate from Undo in this app."],
            "Choose a preset",safety)) return;
        var first=new StackPanel();
        var level=new ComboBox { ItemsSource=new[]{"Light: tips and suggestions","Medium: also app offers and ad tracking",
            "Heavy: also File Explorer, animations and game replays"},SelectedIndex=0,Margin=new Thickness(0,4,0,16) };
        var usage=new ComboBox { ItemsSource=SetupPlan.Choices,DisplayMemberPath=nameof(SetupPlan.Name),Margin=new Thickness(0,4,0,0) };
        var why=new TextBlock { Style=(Style)FindResource("Hint"),Margin=new Thickness(0,8,0,16) };
        TextBlock Label(string text)=>new() { Text=text,Style=(Style)FindResource("CardTitle") };
        usage.SelectionChanged+=(_,_)=>{
            if(usage.SelectedItem is SetupPlan plan)
            {
                level.SelectedIndex=plan.Level==GameProfile.Medium ? 1 : 0;
                why.Text=plan.Reason;
            }
        };
        level.SelectionChanged+=(_,_)=>{
            if(usage.SelectedItem is SetupPlan plan)
                why.Text=level.SelectedIndex==(plan.Level==GameProfile.Medium ? 1 : 0) ? plan.Reason : "You picked another level. The app suggestions stay the same.";
        };
        usage.SelectedIndex=WindowsScanner.SuggestedSetup();
        System.Windows.Automation.AutomationProperties.SetName(usage,"What do you use this PC for?");
        System.Windows.Automation.AutomationProperties.SetName(level,"How much do you want to clean up?");
        first.Children.Add(Label("What do you use this PC for?"));
        first.Children.Add(usage);
        first.Children.Add(why);
        first.Children.Add(Label("How much do you want to clean up?"));
        first.Children.Add(level);
        var appearance=new CheckBox { Content="Also change how Windows looks (taskbar, File Explorer, animations)",IsChecked=false };
        first.Children.Add(appearance);
        if(!ReviewChanges("2 / 5    Choose a starting point","Light keeps changes small. Heavy may turn off game recording in the background. Nothing changes during setup.",
            ["The last step replaces what is ticked on Home. Undo works for settings. Apps are restored separately."],"Choose apps to keep",first)) return;
        var setup=(SetupPlan)usage.SelectedItem;
        var chosen=level.SelectedIndex switch { 2=>GameProfile.Heavy,1=>GameProfile.Medium,_=>GameProfile.Light };
        var keep=new StackPanel();
        if(recoveryAvailable)
            foreach(var item in ProfileApps.Candidates(scan,chosen,DateOnly.FromDateTime(DateTime.Today)))
            {
                if(savedApps.Any(s=>s.Family==item.Family)) continue;
                var app=ProfileApps.Lookup(item.Family);
                var box=new CheckBox { IsChecked=true,Tag=item,Content=AppLabel(app,app.Impact),HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                    VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(8,8,0,8) };
                System.Windows.Automation.AutomationProperties.SetName(box,"Keep "+app.Name);
                keep.Children.Add(box);
            }
        if(!ReviewChanges("3 / 5    Keep your apps","Checked apps stay. Uncheck an app if you want to remove it later. Removing an app can erase its data.",
            keep.Children.Count==0 ? ["There are no apps here that can be removed. Continue to the next step."] : [],"Choose software",keep)) return;
        var remove=keep.Children.OfType<CheckBox>().Where(x=>x.IsChecked==false).Select(x=>(Removal)x.Tag).ToArray();
        var software=new StackPanel();
        foreach(var item in AppLists.Bundle(setup.Bundle))
        {
            var text=new StackPanel();
            text.Children.Add(new TextBlock { Text=item.Name,Style=(Style)FindResource("CardTitle") });
            text.Children.Add(new TextBlock { Text=item.InstallKind,Style=(Style)FindResource("Hint") });
            var box=new CheckBox { Tag=item,Content=AppMark.WithIcon(item.Name,text,""),HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(8,8,0,8) };
            System.Windows.Automation.AutomationProperties.SetName(box,"Add "+item.Name);
            software.Children.Add(box);
        }
        if(!ReviewChanges("4 / 5    Add essentials","Optional. Ticked apps go to Install apps, where you start the install yourself. They replace the apps selected there now. Installs for everyone on this PC need extra approval.",
            [],"Review setup",software)) return;
        var installs=software.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(Software)x.Tag).ToArray();
        ulong mask;
        try { mask=PersonalSettings.ReviewPreset(chosen,setup.Selection(chosen)).Backup.Selection ?? setup.Selection(chosen); }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        { GuideMessage.Text="Setup stopped, because the current settings could not be read. Undo any active settings and try again."; return; }
        var ids=PresetSelection.Resolve(chosen,appearance.IsChecked==true ? mask : PresetSelection.WithoutAppearance(mask));
        if(!ReviewChanges("5 / 5    Review setup","This puts your choices on Home, together with the tweaks of this level. Nothing changes yet. Back up app data, then press the button on Home. Start new apps under Install apps.",
            new[]{ $"{chosen}  ·  {ids.Length} settings, {remove.Length} apps to remove, {installs.Length} apps to install" }
                .Concat(remove.Select(r=>"Remove · "+ProfileApps.Lookup(r.Family).Name))
                .Concat(installs.Select(i=>"Queue · "+i.Name)).Concat(ids.Select(GameProfiles.Label)),"Load choices")) return;
        if(!CanRun || model.CurrentScan!=scan || !Actions.StageQueue(installs)) return;
        preset=chosen;
        picks=mask;
        Appearance.IsChecked=appearance.IsChecked==true;
        IncludeTweaks.IsChecked=true;
        ShowPreset();
        foreach(var box in KeepRows.Children.OfType<CheckBox>())
            if(box.Tag is Removal item && remove.Contains(item)) box.IsChecked=false;
        GuideMessage.Text=$"Your choices are ready below. Apps to remove: {SelectedApps().Length}. Apps waiting under Install apps: {installs.Length}. Nothing has changed yet.";
    }
}
