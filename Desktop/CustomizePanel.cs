using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace DaDebloater11;

public partial class MainWindow
{
    void LoadCustom()
    {
        CustomRows.Children.Clear();
        bool ready=CanUseApps && Nav.SelectedItem==CustomPage;
        CustomNotice.Text=ready ? "Review a switch before applying. Undo restores its previous value. Some settings take effect after sign-in." :
            "Use the portable build after a supported personal scan. Some controls depend on hardware or edition.";
        void Row(string title,string detail,string status,bool? on=null,Action? apply=null)
        {
            var line=new DockPanel { ToolTip=detail };
            var text=new StackPanel();
            text.Children.Add(new TextBlock { Text=title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap });
            var stateLine=new DockPanel();
            stateLine.Children.Add(new StateDot { State=on switch { true=>"On",false=>"Off",null=>null } });
            text.Children.Add(stateLine);
            stateLine.Children.Add(Theme.Muted(new TextBlock { Text=status,FontSize=12, TextWrapping=TextWrapping.Wrap }));
            if (apply!=null)
            {
                var toggle=new CheckBox { Style=(Style)Resources["Switch"],VerticalAlignment=VerticalAlignment.Center,
                    IsEnabled=ready,IsChecked=on==true,Margin=new Thickness(6,0,0,0) };
                AutomationProperties.SetName(toggle,title);
                AutomationProperties.SetHelpText(toggle,detail);
                toggle.Click += async (_,_) =>
                {
                    toggle.IsChecked=on==true;
                    if (!CanUseApps || Nav.SelectedItem!=CustomPage || !ReviewChanges(title,detail,[status],
                        status.StartsWith("Undo",StringComparison.Ordinal) ? "Undo" : "Apply")) return;
                    SetWorking(true);
                    string message;
                    try { await Task.Run(apply); message=title+" · value verified."; }
                    catch(Exception ex) when (ex is not OutOfMemoryException) { message="Unable to verify this setting. Check for policy or conflicting changes."; }
                    finally { SetWorking(false); }
                    LoadCustom();
                    CustomNotice.Text=message;
                };
                DockPanel.SetDock(toggle,Dock.Right);
                line.Children.Add(toggle);
            }
            line.Children.Add(text);
            CustomRows.Children.Add(new Border { Style=(Style)Resources["Card"],Padding=new Thickness(14,8,14,8),
                Margin=new Thickness(0,0,6,6),Child=line });
        }

        void Direct(Preference id,string name,bool invert=false)
        {
            try
            {
                var change=PersonalSettings.Inspect(id);
                string State(Choice value)=>value==Choice.Default ? "Windows default" : (value==Choice.On)!=invert ? "On" : "Off";
                var detail=id==Preference.GameMode ? "Windows Game Mode changes how Windows prioritizes games." :
                    Preferences.Options.Single(o=>o.Id==id).Detail;
                Row(name,detail,(change.Undo ? "Undo · " : "")+State(change.From)+" → "+State(change.To),
                    change.From==Choice.Default ? null : (change.From==Choice.On)!=invert,()=>PersonalSettings.Apply(change));
            }
            catch(Exception ex) when (ex is not OutOfMemoryException) { Row(name,"Undo any active profile first.","Unavailable or owned by a profile"); }
        }

        void Feature(PersonalFeature id,string title,string detail)
        {
            try
            {
                var change=PersonalSettings.InspectFeature(id);
                bool On(long value)=>id==PersonalFeature.NumLock ? (value&2)!=0 : value==1;
                string State(long? v)=>v==null ? "Default" : id==PersonalFeature.SearchIcon && v>1 ? "Search box" : On(v.Value) ? "On" : "Off";
                Row(title,detail,(change.Undo ? "Undo · " : "")+State(change.From)+" → "+State(change.Target),
                    change.From==null || (id==PersonalFeature.SearchIcon && change.From>1) ? null : On(change.From.Value),()=>PersonalSettings.ApplyFeature(change));
            }
            catch(Exception ex) when (ex is not OutOfMemoryException) { Row(title,detail,"Unavailable on this configuration"); }
        }

        Direct(Preference.LightShell,"Dark theme for Windows",true);
        Direct(Preference.LightApps,"Dark theme for apps",true);
        Direct(Preference.HideExtensions,"File extensions",true);
        Direct(Preference.HideHiddenFiles,"Hidden files",true);
        Direct(Preference.GameMode,"Game Mode");
        Direct(Preference.PointerAcceleration,"Mouse acceleration");
        Direct(Preference.AutoHideScrollbars,"Always show scrollbars",true);
        Direct(Preference.Recommendations,"Start recommendations");
        Direct(Preference.TaskbarCenter,"Centered taskbar icons");
        Direct(Preference.TaskView,"Task View button");
        Direct(Preference.WindowSnap,"Window snapping");
        Feature(PersonalFeature.SearchIcon,"Taskbar search icon","Switch between the icon and hidden search. Undo restores the previous search style.");
        Feature(PersonalFeature.StickyKeys,"Sticky Keys","Changes Sticky Keys for the current user. This accessibility feature helps with keyboard shortcuts.");
        Feature(PersonalFeature.NumLock,"Num Lock at sign-in","For your account after sign-in. Firmware and the login screen have separate controls.");
        Feature(PersonalFeature.Battery,"System tray battery percentage","Requires a battery and a Windows build with percentage display.");
        Feature(PersonalFeature.NewOutlook,"Hide the new Outlook switch","Classic Outlook only. Hiding the switch leaves mail, accounts and installed apps intact.");
        try
        {
            bool undo=PersonalSettings.CanReviewRule(StartRule.SearchHistory);
            Row("Search history on this device","Same as Settings › Privacy & security › Search permissions. Past history stays until you clear it there.",
                undo ? "Undo · restore previous" : "On → Off",null,()=>PersonalSettings.ToggleStartRule(StartRule.SearchHistory,undo));
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { Row("Search history on this device","Already off or changed in Windows Settings.","Unavailable"); }
        void Machine(MachineId id)
        {
            var option=MachineCatalog.Options.Single(o=>o.Id==id);
            var button=new Button { Content="Review…",Tag=id,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0) };
            AutomationProperties.SetName(button,"Review "+option.Title);
            button.Click+=AllUsersReview;
            var row=new DockPanel();
            DockPanel.SetDock(button,Dock.Right);
            row.Children.Add(button);
            var description=new StackPanel();
            description.Children.Add(new TextBlock { Text=option.Title,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap });
            description.Children.Add(Theme.Muted(new TextBlock { Text=MachineReviewLauncher.Enrolled ? "Administrator · all users" : "All users · review only",FontSize=12 }));
            row.Children.Add(description);
            CustomRows.Children.Add(new Border { Style=(Style)Resources["Card"],Padding=new Thickness(14,8,14,8),
                Margin=new Thickness(0,0,6,6),Child=row });
        }
        void Restricted(string title,string reason)=>Row(title,reason,reason);
        Restricted("Verbose blue screen details","System diagnostics · unchanged");
        Machine(MachineId.LongPaths);
        Restricted("Disable lock screen","Sign-in protection preserved");
        Machine(MachineId.NoBlur);
        Machine(MachineId.VerboseStatus);
        Restricted("S0 sleep network connectivity","Hardware and power policy dependent");
        Restricted("S3 sleep","Firmware dependent · no override");
        Restricted("Settings Home page","Machine policy · unchanged");
        Restricted("Multiplane overlay (MPO)","Driver default · no override");
    }
}
