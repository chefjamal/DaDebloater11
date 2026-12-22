using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;

namespace DaDebloater11;

public partial class MainWindow
{
    readonly List<(string Title,string Detail,Border Card)> lookRows=[];
    void LoadCustom()
    {
        lookRows.Clear();
        CustomRows.Children.Clear();
        bool ready=CanUseApps && Nav.SelectedItem==CustomPage;
        CustomIcon.Text=ready ? Icons.Undo : Icons.Info;
        CustomNotice.Text=ready ? "The pictures show how it is now. Press a switch to change it. You confirm first and can undo it later." :
            "You can read the list. Changes need the portable app, a finished scan and a supported personal PC.";
        TextBlock Text(string text,string style,double top=0)=>new() { Text=text,Style=(Style)Resources[style],Margin=new Thickness(0,top,0,0) };
        TileFlow card=new();
        void Section(string title,string glyph,string tone)
        {
            card=new TileFlow { Most=2 };
            var heading=PickHeading(title,glyph,tone);
            heading.Margin=new Thickness(2,CustomRows.Children.Count==0 ? 0 : 14,0,8);
            CustomRows.Children.Add(heading);
            CustomRows.Children.Add(card);
        }
        // Picture, words and control. Every tile has the same three columns.
        void Line(string title,string detail,LookScene scene,string state,bool on,FrameworkElement control)
        {
            var text=new StackPanel { VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,10,0),Children={ Text(title,"CardTitle"),Text(detail,"Small",1) } };
            if(state.Length>0) { var note=Text(state,"Small",1); note.SetResourceReference(TextBlock.ForegroundProperty,"InfoInk"); text.Children.Add(note); }
            var line=new Grid { ColumnDefinitions={ new() { Width=GridLength.Auto },new(),new() { Width=GridLength.Auto } } };
            var picture=new LookPicture(scene,on) { VerticalAlignment=VerticalAlignment.Center };
            line.Children.Add(picture);
            Grid.SetColumn(text,1);
            line.Children.Add(text);
            control.VerticalAlignment=VerticalAlignment.Center;
            Grid.SetColumn(control,2);
            line.Children.Add(control);
            var tile=new Border { Style=(Style)Resources["Card"],Margin=default,Padding=new Thickness(10,9,14,9),Tag="Row",Child=line };
            card.Children.Add(tile);
            lookRows.Add((title,detail,tile));
        }
        void Row(string title,string detail,LookScene scene,string state,bool? on=null,Action? apply=null,string status="",bool undo=false)
        {
            var toggle=new CheckBox { Style=(Style)Resources["Switch"],IsEnabled=ready && apply!=null,IsChecked=on==true };
            if (apply!=null)
            {
                AutomationProperties.SetName(toggle,title);
                AutomationProperties.SetHelpText(toggle,detail);
                toggle.Click += async (_,_) =>
                {
                    toggle.IsChecked=on==true;
                    if (!CanUseApps || Nav.SelectedItem!=CustomPage || !ReviewChanges(title,detail,[status],undo ? "Undo" : "Apply")) return;
                    SetWorking(true);
                    string message;
                    bool done=false;
                    try { await Task.Run(apply); message=title+" was changed and checked."; done=true; }
                    catch(Exception ex) when (ex is not OutOfMemoryException) { message=title+" could not be confirmed. A company rule or another program may control it."; }
                    finally { SetWorking(false); }
                    LoadCustom();
                    CustomIcon.Text=done ? Icons.Check : Icons.Warning;
                    CustomNotice.Text=message;
                    if(!done) CustomNotice.BringIntoView();
                };
            }
            Line(title,detail,scene,undo ? "Changed here. The switch puts it back." : state is "On" or "Off" ? "" : state,on==true,toggle);
        }

        void Direct(Preference id,string name,string detail,LookScene scene,bool invert=false)
        {
            try
            {
                var change=PersonalSettings.Inspect(id);
                // Every setting on this page is on in a fresh Windows, so no stored value means on.
                bool On(Choice value)=>(value!=Choice.Off)!=invert;
                string State(Choice value)=>(On(value) ? "On" : "Off")+(value==Choice.Default ? ", Windows default" : "");
                // Game Mode already runs by default, so there is nothing to switch until someone turned it off.
                if(id==Preference.GameMode && change is { From:Choice.Default,Undo:false }) { Row(name,detail,scene,"On by default in Windows.",true); return; }
                Row(name,detail,scene,On(change.From) ? "On" : "Off",On(change.From),()=>PersonalSettings.Apply(change),
                    (change.Undo ? "Undo · " : "")+State(change.From)+" → "+State(change.To),change.Undo);
            }
            catch(Exception ex) when (ex is not OutOfMemoryException) { Row(name,detail,scene,"Not available. If a level on Home is active, undo it first."); }
        }

        void Feature(PersonalFeature id,string title,string detail,LookScene scene,string needs="")
        {
            try
            {
                var change=PersonalSettings.InspectFeature(id);
                bool On(long value)=>id==PersonalFeature.NumLock ? (value&2)!=0 : value==1;
                string State(long? v)=>v==null ? "Windows default" : id==PersonalFeature.SearchIcon && v>1 ? "Search box" : On(v.Value) ? "On" : "Off";
                Row(title,detail,scene,State(change.From),change.From==null || (id==PersonalFeature.SearchIcon && change.From>1) ? null : On(change.From.Value),()=>PersonalSettings.ApplyFeature(change),
                    (change.Undo ? "Undo · " : "")+State(change.From)+" → "+State(change.Target),change.Undo);
            }
            catch(Exception ex) when (ex is not OutOfMemoryException) { Row(title,detail,scene,needs.Length>0 ? needs : "Windows did not give a value the app knows."); }
        }
        void Machine(MachineId id,string detail,LookScene scene)
        {
            var option=MachineCatalog.Options.Single(o=>o.Id==id);
            var button=new Button { Content="Review…",Tag=id,Margin=new Thickness(12,0,0,0) }.With(Icons.View);
            AutomationProperties.SetName(button,"Review "+option.Title);
            button.Click+=AllUsersReview;
            Line(option.Title,detail,scene,MachineReviewLauncher.Enrolled ? "For everyone on this PC" : "For everyone. Locked in this preview.",true,button);
        }

        Section("Theme",Icons.Colors,"Violet");
        Direct(Preference.LightShell,"Dark Windows","Start and the taskbar turn dark.",LookScene.Shell,true);
        Direct(Preference.LightApps,"Dark apps","Apps that follow Windows turn dark.",LookScene.Apps,true);
        Direct(Preference.AutoHideScrollbars,"Always show scrollbars","They no longer shrink to a thin line.",LookScene.Scrollbar,true);

        Section("Taskbar and Start",Icons.Taskbar,"Violet");
        Direct(Preference.TaskbarCenter,"Centered taskbar icons","Off puts them on the left.",LookScene.Center);
        Feature(PersonalFeature.SearchIcon,"Search icon","Win+S works without it.",LookScene.Search);
        Direct(Preference.TaskView,"Task View button","Overview of your windows. Win+Tab works without it.",LookScene.TaskView);
        Direct(Preference.Recommendations,"Start recommendations","Tips, shortcuts and suggested apps in Start.",LookScene.Recommended);
        Feature(PersonalFeature.Battery,"Battery percentage","A number next to the battery icon.",LookScene.Battery,"This PC has no battery, or Windows is too old.");

        Section("Windows and File Explorer",Icons.Folder,"Violet");
        Direct(Preference.WindowSnap,"Window snapping","Windows line up when you drag them to an edge.",LookScene.Snap);
        Direct(Preference.HideExtensions,"File extensions","Shows endings such as .pdf or .exe. Helps you spot unsafe files.",LookScene.Extensions,true);
        Direct(Preference.HideHiddenFiles,"Hidden files","Protected system files stay hidden.",LookScene.Hidden,true);

        Section("Mouse and keyboard",Icons.Mouse,"Violet");
        Direct(Preference.PointerAcceleration,"Mouse acceleration","The pointer goes further when you move fast.",LookScene.Pointer);
        Feature(PersonalFeature.StickyKeys,"Sticky Keys","Press the keys of a shortcut one after another.",LookScene.Sticky);
        Feature(PersonalFeature.NumLock,"Num Lock at sign-in","For your account, after you sign in.",LookScene.NumLock);

        Section("Sign-in and system",Icons.Pc,"Info");
        Direct(Preference.GameMode,"Game Mode","Windows favors the game you are playing.",LookScene.Game);
        const string history="Past searches show up in the search window. Turning it off does not clear them.";
        try
        {
            bool undo=PersonalSettings.CanReviewRule(StartRule.SearchHistory),off=PersonalSettings.ReviewStart(StartRule.SearchHistory)==StartAction.Restore;
            Row("Search history",history,LookScene.History,off ? "Off" : "On",!off,()=>PersonalSettings.ToggleStartRule(StartRule.SearchHistory,undo),undo ? "Undo · restore previous" : "On → Off",undo);
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { Row("Search history",history,LookScene.History,"Already off, or changed in Windows Settings."); }
        Feature(PersonalFeature.NewOutlook,"Hide the new Outlook switch","Your mail and accounts stay as they are.",LookScene.Outlook,"Only for classic Outlook.");
        Machine(MachineId.LongPaths,"Apps can open very long folder paths.",LookScene.LongPath);
        Machine(MachineId.NoBlur,"A clear picture behind the sign-in box.",LookScene.Blur);
        Machine(MachineId.VerboseStatus,"Windows says what it does while it starts.",LookScene.Verbose);
    }
}
