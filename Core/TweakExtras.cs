namespace DaDebloater11;

// The rest of the options found in Win11Debloat, WinUtil, Winhance, O&O ShutUp10++ and Sparkle.
public static partial class TweakCatalog
{
    public const string Monitors=@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MonitorDataStore\*",TrayIcons=@"Control Panel\NotifyIconSettings\*";
    static TweakEdit UB(string path,string value,int index,int mask,bool on)=>new(EditKind.Bit,path,$"{value}:{index}:{mask}",on ? "s:On" : "s:Off");
    static TweakEdit Fx(int index,int mask)=>UB(Desk,"UserPreferencesMask",index,mask,false);
    static TweakEdit UP(string path,string name,int value)=>new(EditKind.UserPolicy,@"Software\Policies\Microsoft\"+path,name,"d:"+value);
    static TweakEdit Gone(string path,string name)=>new(EditKind.Machine,path,name,null);
    static TweakEdit[] Plan(string group,string setting,int plugged,int? battery=null)
    {
        var path=$"{{{group}}}\\{{{setting}}}\\*";
        var ac=new TweakEdit(EditKind.Power,path,"AC","d:"+plugged);
        return battery is int dc ? [ac,new(EditKind.Power,path,"DC","d:"+dc)] : [ac];
    }
    static TweakEdit Feature(string name,bool on)=>new(EditKind.Feature,"",name,on ? "s:On" : "s:Off");
    static TweakEdit[] Menu(string key,string title,string icon,string command,bool shield=false)=>
        [MS(key,"MUIVerb",title),MS(key,"Icon",icon),..shield ? new[]{MS(key,"HasLUAShield","")} : [],MS(key+@"\command","",command)];

    static IEnumerable<Tweak> Extras()
    {
        string group="";
        Tweak T(string key,string title,string detail,string risk,int level,params TweakEdit[] edits)=>new(key,group,title,detail,risk,level,[..edits]);
        const string cpu="54533251-82be-4824-96c1-47b60b740d00",usb="2a737441-1930-4402-8d77-b2bebba308a3",buttons="4f971e89-eebd-4455-a8de-9e59040e7347",
            sleep="238c9fa8-0aad-41ed-83f4-97be242c8f20",battery="e73a048d-bf27-4f12-9731-8b2076e8891f",media="9596fb26-9850-41fd-ac3e-f7c3c00afd4b",saver="de830923-a562-41af-a086-e3a2c6bad2da";
        const string tcp=Svc+@"\Tcpip\Parameters\Interfaces\*",tcp6=Svc+@"\Tcpip6\Parameters\Interfaces\*",consent=MCV+@"\CapabilityAccessManager\ConsentStore\",
            UX=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",blocked=MCV+@"\Shell Extensions\Blocked",classes=@"SOFTWARE\Classes\",intl=@"Control Panel\International",
            office=@"Software\Microsoft\Office\16.0\";

        group="Performance";
        yield return T("GameModeAuto","Let Game Mode turn on by itself","Windows favors the game you play. Game Mode itself is under Settings.",Low,2,U(@"Software\Microsoft\GameBar","AllowAutoGameMode",1));
        yield return T("GameCapture","Turn off background capture","Game Bar stops recording screenshots and clips for your account.",Low,3,U(CV+@"\GameDVR","AppCaptureEnabled",0));
        yield return T("GameBarTips","No Game Bar tips","Hides the panel that opens with a game.",Low,1,U(@"Software\Microsoft\GameBar","ShowStartupPanel",0));
        yield return T("MenuInstant","Open menus with no delay","Submenus open at once, which can feel jumpy.",Low,0,US(Desk,"MenuShowDelay","0"));
        yield return T("OldComposition","Turn off desktop composition policy","Ignored by most Windows 11 versions. Included for completeness.",Mid,0,U(@"Software\Microsoft\Windows\DWM","CompositionPolicy",0));

        group="Visual effects";
        yield return T("FxMenus","No menu animation","Menus appear at once.",Low,3,Fx(0,2),Fx(1,2));
        yield return T("FxCombo","No drop-down animation","Lists open at once.",Low,3,Fx(0,4));
        yield return T("FxLists","No smooth scrolling in lists","Older list boxes jump line by line.",Low,3,Fx(0,8));
        yield return T("FxSelect","No fade after clicking a menu item","Menus close at once.",Low,3,Fx(1,4));
        yield return T("FxTips","No tooltip animation","Tooltips appear at once.",Low,3,Fx(1,8),Fx(1,16));
        yield return T("FxCursor","No shadow under the pointer","Only the pointer changes.",Low,3,Fx(1,32));
        yield return T("FxShadows","No shadows under windows","Window edges can be harder to see.",Low,3,Fx(2,4));
        yield return T("DragOutline","Drag windows as an outline","Shows a frame while you move a window.",Low,0,US(Desk,"DragFullWindows","0"));
        yield return T("FontSmoothing","Turn off font smoothing","Text looks jagged. Rarely worth it.",Mid,0,US(Desk,"FontSmoothing","0"));
        yield return T("CustomEffects","Mark visual effects as custom","Stops Windows choosing effects by itself. Use it with the options above.",Low,3,U(Exp+@"\VisualEffects","VisualFXSetting",3));
        yield return T("TaskbarThumbs","Do not keep taskbar previews","Saves a little memory.",Low,3,U(@"Software\Microsoft\Windows\DWM","AlwaysHibernateThumbnails",0));

        group="Mouse, keyboard and sound";
        yield return T("MouseAcceleration","Turn off mouse acceleration","The pointer moves the same distance at any speed. Takes a few days to get used to.",Low,0,US(@"Control Panel\Mouse","MouseSpeed","0"),US(@"Control Panel\Mouse","MouseThreshold1","0"),US(@"Control Panel\Mouse","MouseThreshold2","0"));
        yield return T("MouseKeys","No Mouse Keys shortcut","Left Alt+Shift+Num Lock no longer asks.",Low,2,US(Access+@"\MouseKeys","Flags","58"));
        yield return T("HighContrast","No high contrast shortcut","Left Alt+Shift+Print Screen no longer asks. Leave this if anyone needs it.",Mid,0,US(Access+@"\HighContrast","Flags","122"));
        yield return T("AccessSounds","No accessibility shortcut sounds","The shortcuts still work.",Low,1,U(Access,"Sound on Activation",0),U(Access,"Warning Sounds",0));
        yield return T("Ducking","Keep other sounds loud during calls","Windows no longer lowers music and games.",Low,2,U(@"Software\Microsoft\Multimedia\Audio","UserDuckingPreference",3));
        yield return T("NarratorDucking","Keep other sounds loud with Narrator","The screen reader can be harder to hear.",Low,0,U(@"Software\Microsoft\Narrator\NoRoam","DuckAudio",0));
        yield return T("Lighting","Windows does not control RGB lighting","Leaves lights to the maker's own app.",Low,2,U(@"Software\Microsoft\Lighting","AmbientLightingEnabled",0),U(@"Software\Microsoft\Lighting","ControlledByForegroundApp",0));
        yield return T("DefaultPrinter","Windows does not change the default printer","You choose the default printer.",Low,1,U(@"Software\Microsoft\Windows NT\CurrentVersion\Windows","LegacyDefaultPrinterMode",1));
        yield return T("AutoPlay","Turn off AutoPlay","Nothing starts when you plug in a drive.",Low,2,U(Exp+@"\AutoplayHandlers","DisableAutoplay",1));

        group="Date and region";
        yield return T("Clock24","24-hour clock","For your account.",Low,0,US(intl,"sShortTime","HH:mm"),US(intl,"sTimeFormat","HH:mm:ss"));
        yield return T("IsoDate","Dates as 2026-12-31","Some old programs expect the local order.",Low,0,US(intl,"sShortDate","yyyy-MM-dd"));
        yield return T("Monday","Weeks start on Monday","In the calendar and apps that follow Windows.",Low,0,US(intl,"iFirstDayOfWeek","0"));
        yield return T("Metric","Metric units","In apps that follow Windows.",Low,0,US(intl,"iMeasure","0"));
        yield return T("DecimalPoint","Point as decimal sign","Spreadsheets saved with commas can be read wrongly.",Mid,0,US(intl,"sDecimal","."),US(intl,"sMonDecimalSep","."),US(intl,"sThousand",","),US(intl,"sMonThousandSep",","));

        group="Taskbar";
        yield return T("CombineFull","Combine taskbar buttons when full","Labels until there is no more room.",Low,0,U(Adv,"TaskbarGlomLevel",1),U(Adv,"MMTaskbarGlomLevel",1));
        yield return T("CombineAlways","Always combine taskbar buttons","One icon for each app.",Low,0,U(Adv,"TaskbarGlomLevel",0),U(Adv,"MMTaskbarGlomLevel",0));
        yield return T("TaskbarBoth","Show buttons on the main taskbar and where the window is","For more than one display.",Low,0,U(Adv,"MMTaskbarMode",1));
        yield return T("TaskbarDesktops","Show windows from all virtual desktops on the taskbar","Not only from the current one.",Low,0,U(Adv,"VirtualDesktopTaskbarFilter",0));
        yield return T("AltTabDesktops","Show windows from all virtual desktops in Alt+Tab","Not only from the current one.",Low,0,U(Adv,"VirtualDesktopAltTabFilter",0));
        yield return T("TaskbarClear","See-through taskbar","Needs transparency effects. Some Windows versions ignore it.",Low,0,U(Adv,"TaskbarAcrylicOpacity",0));
        yield return T("TaskbarOldSmall","Small taskbar on older versions","Windows 10 style. Newer versions ignore it.",Low,0,U(Adv,"TaskbarSmallIcons",1));
        yield return T("AllTrayIcons","Show all tray icons on older versions","Newer versions ignore it.",Low,0,U(Exp,"EnableAutoTray",0));
        yield return T("CopilotNudges","No Copilot prompts on the taskbar","Hides suggestions to try Copilot.",Low,1,U(Adv,"ShowCopilotNudges",0));

        group="File Explorer";
        yield return T("OpenDownloads","Open to Downloads","Explorer opens on your Downloads folder.",Low,0,U(Adv,"LaunchTo",3));
        yield return T("OpenOneDrive","Open to OneDrive","Explorer opens on your OneDrive folder.",Low,0,U(Adv,"LaunchTo",4));
        yield return T("DriveLettersLast","Show drive letters last","Shows the drive name before (C:).",Low,0,U(Exp,"ShowDriveLettersFirst",0));
        yield return T("DriveLettersNetwork","Show drive letters first on network drives","Other drives keep the name first.",Low,0,U(Exp,"ShowDriveLettersFirst",1));
        yield return T("DriveLettersHidden","Hide drive letters","Shows only the drive name.",Low,0,U(Exp,"ShowDriveLettersFirst",2));
        yield return T("SingleClick","Open files with one click","Hover to select.",Low,0,UB(Exp,"ShellState",4,32,false),U(Exp,"IconUnderline",2));
        yield return T("WholeDriveSearch","Search inside every folder without an index","Finds more, much slower.",Low,0,U(Exp+@"\Search\Preferences","WholeFileSystem",1));
        yield return T("DesktopThisPc","This PC on the desktop","Adds the icon.",Low,0,U(Exp+@"\HideDesktopIcons\NewStartPanel","{20D04FE0-3AEA-1069-A2D8-08002B30309D}",0));
        yield return T("DesktopUser","Your folder on the desktop","Adds the icon.",Low,0,U(Exp+@"\HideDesktopIcons\NewStartPanel","{59031a47-3f72-44a7-89c5-5595fe6b30ee}",0));
        yield return T("DesktopNetwork","Network on the desktop","Adds the icon.",Low,0,U(Exp+@"\HideDesktopIcons\NewStartPanel","{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}",0));
        yield return T("DesktopControl","Control Panel on the desktop","Adds the icon.",Low,0,U(Exp+@"\HideDesktopIcons\NewStartPanel","{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}",0));
        yield return T("DesktopBin","No Recycle Bin on the desktop","Deleted files still go there.",Low,0,U(Exp+@"\HideDesktopIcons\NewStartPanel","{645FF040-5081-101B-9F08-00AA002F954E}",1));
        yield return T("NotepadWrap","Wrap lines in classic Notepad","The Store app has its own setting.",Low,0,U(@"Software\Microsoft\Notepad","fWrap",1));
        yield return T("PhotoViewer","Offer the old Windows Photo Viewer","Adds it to Open with. Choose it once for each picture type.",Low,0,
            [..new[]{".bmp",".dib",".gif",".jfif",".jpe",".jpeg",".jpg",".png",".tif",".tiff",".wdp"}.Select(x=>US($@"Software\Classes\{x}\OpenWithProgids","PhotoViewer.FileAssoc.Tiff",""))]);

        group="Start and windows";
        yield return T("StartGrid","All apps as a grid","On the newer Start design.",Low,0,U(Start,"AllAppsViewMode",1));
        yield return T("StartCategories","All apps by category","On the newer Start design.",Low,0,U(Start,"AllAppsViewMode",0));
        yield return T("StartSmall","Small Start menu","On the newer Start design.",Low,0,U(Start,"StartMenuSize",1));
        yield return T("StartLarge","Large Start menu","On the newer Start design.",Low,0,U(Start,"StartMenuSize",2));
        yield return T("StartNoPins","Hide the pinned section in Start","Pins come back with Undo.",Low,0,U(Start,"ShowPinnedSection",0));
        yield return T("StartNoFiles","No suggested files in Start","Your files stay.",Low,2,U(Start,"ShowSuggestedFiles",0));
        yield return T("ShutdownDefault","Alt+F4 on the desktop offers Restart first","In place of Shut down.",Low,0,U(Adv,"Start_PowerButtonAction",4));
        yield return T("AltTab3","Three recent browser tabs in Alt+Tab","More tabs stay hidden.",Low,0,U(Adv,"MultiTaskingAltTabFilter",2));
        yield return T("AltTab5","Five recent browser tabs in Alt+Tab","More tabs stay hidden.",Low,0,U(Adv,"MultiTaskingAltTabFilter",1));
        yield return T("AltTab20","Twenty recent browser tabs in Alt+Tab","Alt+Tab gets crowded.",Low,0,U(Adv,"MultiTaskingAltTabFilter",0));
        yield return T("NoSnap","Turn off window snapping","Dragging to an edge or Win+arrow no longer arranges windows.",Low,0,US(Desk,"WindowArrangementActive","0"));
        yield return T("SnapGroups","No Snap groups on the taskbar and Alt+Tab","Windows show one by one.",Low,3,U(Adv,"EnableTaskGroups",0));
        yield return T("SnapEdge","Snap only at the very edge","Drag all the way to the edge before windows snap.",Low,0,U(Adv,"DITest",0));
        yield return T("OpenMaximized","Open Store apps maximized","For apps that support it.",Low,0,U(@"Software\Microsoft\Accessibility","MaximizeWindowsByDefault",1));
        yield return T("BlackDesktop","Plain black desktop","Removes the wallpaper. Undo brings it back.",Low,0,US(Desk,"WallPaper",""),US(@"Control Panel\Colors","Background","0 0 0"));

        group="Notifications and shortcuts";
        yield return T("DropTray","No share panel while dragging files","Hides the panel that drops from the top of the screen.",Low,1,U(CV+@"\CDP","DragTrayEnabled",0));
        yield return T("SuggestedActions","No pop-up after copying a date or number","Windows no longer offers to call or make an appointment.",Low,1,U(CV+@"\SmartActionPlatform\SmartClipboard","Disabled",1));
        yield return T("NewAppNotice","No notice about newly installed apps","Stops \"You have new apps that can open this type of file\".",Low,2,M(Pol+@"\Explorer","NoNewAppAlert",1));
        yield return T("StoreOpenWith","No Store search for unknown files","Windows no longer offers to look for an app in the Store.",Low,2,M(Pol+@"\Explorer","NoUseStoreOpenWith",1));
        yield return T("NoticeLong","Keep notifications on screen for 15 seconds","More time to read them.",Low,0,U(Access,"MessageDuration",15));
        yield return T("NearbySharing","Turn off nearby sharing","Other PCs can no longer send files here.",Low,2,U(CV+@"\CDP","NearShareChannelUserAuthzPolicy",0),U(CV+@"\CDP\SettingsPage","NearShareChannelUserAuthzPolicy",0),U(CV+@"\CDP","CdpSessionUserAuthzPolicy",1));

        group="Privacy and search";
        yield return T("CortanaConsent","No Cortana in search","For older Windows versions.",Low,1,U(CV+@"\Search","CortanaConsent",0));
        yield return T("InputInsights","No typing insights","Clears no saved data.",Low,2,U(@"Software\Microsoft\input\Settings","InsightsEnabled",0));
        yield return T("CopilotShell","Mark Copilot as unavailable","Hides older Copilot entry points.",Low,2,U(@"Software\Microsoft\Windows\Shell\Copilot","IsCopilotAvailable",0),U(@"Software\Microsoft\Windows\Shell\Copilot\BingChat","IsUserEligible",0));
        yield return T("CopilotMicrophone","No microphone for Copilot","Voice chat with Copilot stops working.",Low,2,US(CV+@"\CapabilityAccessManager\ConsentStore\microphone\Microsoft.Copilot_8wekyb3d8bbwe","Value","Deny"),US(CV+@"\CapabilityAccessManager\ConsentStore\microphone\Microsoft.MicrosoftOfficeHub_8wekyb3d8bbwe","Value","Deny"));
        yield return T("OfficeCopilot","Turn off Copilot in Word, Excel and OneNote","For your account. Office can turn it back on for some plans.",Low,2,U(office+@"Word\Options","EnableCopilot",0),U(office+@"Excel\Options","EnableCopilot",0),
            U(office+@"OneNote\Options\Other","EnableCopilot",0),U(office+@"OneNote\Options\Other","EnableCopilotNotebooks",0),U(office+@"OneNote\Options\Other","EnableCopilotSkittle",0));
        yield return T("LockScreenRotation","No rotating lock screen pictures","Turns off Windows Spotlight on the lock screen.",Low,2,U(Cdm,"RotatingLockScreenEnabled",0));
        yield return T("NewOutlook","Keep classic Outlook","Stops the move to the new Outlook.",Low,1,U(office+@"Outlook\Options\General","DoNewOutlookAutoMigration",0),U(office+@"Outlook\Preferences","NewOutlookMigrationUserSetting",0));

        group="Power plan";
        yield return T("PlanMinCpu","Processor never slows down when plugged in","Lower delay, but more heat and power. Changes the active plan.",Mid,0,Plan(cpu,"893dee8e-2bef-41e0-89c6-b55d0929964c",100));
        yield return T("PlanMaxCpu","Allow full processor speed","Removes a limit set by a PC maker.",Low,2,Plan(cpu,"bc5038f7-23e0-4960-96da-33abaf5935ec",100,100));
        yield return T("PlanParking","Keep all processor cores awake when plugged in","Can hurt boost speed on some processors.",Mid,0,[..Plan(cpu,"0cc5b647-c1df-4637-891a-dec35c318583",100),..Plan(cpu,"ea062031-0e34-4ff1-9b6d-eb1059334028",100)]);
        yield return T("PlanPreference","Processor prefers speed when plugged in","Uses more power.",Mid,3,Plan(cpu,"36687f9e-e3a5-4dbf-b1dc-15eb381c6863",0));
        yield return T("PlanBoost","Aggressive processor boost","More heat and fan noise.",Mid,0,Plan(cpu,"be337238-0d82-4146-a960-4f3749d470c7",2));
        yield return T("PlanRamp","Raise processor speed sooner","Reacts faster and stays fast longer when plugged in.",Mid,3,[..Plan(cpu,"465e1f50-b610-473a-ab58-00d1077dc418",2),..Plan(cpu,"40fbefc7-2e9d-4d25-a185-0cfd8574bac6",1),
            ..Plan(cpu,"06cadf0e-64ed-448a-8927-ce7bf90eb35d",10),..Plan(cpu,"12a0ab44-fe28-4fa9-b3bd-4b64f44960a6",8)]);
        yield return T("PlanCooling","Speed up the fan before slowing down","When plugged in.",Low,2,Plan(cpu,"94d3a615-a899-4ac5-ae2b-e4d8f634367f",1));
        yield return T("PlanPcie","No power saving on PCI Express","Can fix stutter. Uses more power.",Mid,3,Plan("501a4d13-42af-4429-9fd1-a8218c268e20","ee12f906-d277-404b-b6da-e5fa1a576df5",0));
        yield return T("PlanUsb","No USB power saving when plugged in","Can fix devices that drop out.",Mid,3,[..Plan(usb,"48e6b7a6-50f5-4782-a5d4-53bb8f07e226",0),..Plan(usb,"0853a681-27c8-4100-a2fd-82013e970683",0),..Plan(usb,"d4e98f31-5ffe-4ce1-be31-1b38b384c009",0)]);
        yield return T("PlanWifi","Full Wi-Fi power when plugged in","Can lower delay.",Low,2,Plan("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1","12bbebe6-58d6-4636-95bb-3217ef867c1a",0));
        yield return T("PlanDisk","Never turn off drives when plugged in","Avoids a pause when a hard drive wakes.",Low,3,Plan("0012ee47-9041-4b5d-9b77-535fba8b1442","6738e2c4-e8a5-4a42-b16a-e040e769756e",0));
        yield return T("PlanSleep","Never sleep when plugged in","Uses more power.",Low,0,[..Plan(sleep,"29f6c1db-86da-48c5-9fdb-f2b67b1f44da",0),..Plan(sleep,"9d7815a6-7ee4-497e-8888-515a05f02364",0)]);
        yield return T("PlanScreen","Turn the screen off after 15 minutes","5 minutes on battery.",Low,0,Plan("7516b95f-f776-4464-8c53-06167f40cc99","3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e",900,300));
        yield return T("PlanWake","No wake timers","Updates and tasks no longer wake the PC. Neither do alarms.",Mid,3,Plan(sleep,"bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d",0,0));
        yield return T("PlanHybrid","Hybrid sleep","Keeps open work safe if a desktop loses power while asleep.",Low,0,Plan(sleep,"94ac6d29-73ce-41a6-809f-6363ba21b47e",1,1));
        yield return T("PlanSlideshow","Pause the desktop slideshow","On battery and when plugged in.",Low,3,Plan("0d7dbae2-4294-402a-ba8e-26777e8488cd","309dce9b-bef4-4119-9921-a851fb12f0f4",1,1));
        yield return T("PlanScripts","Full speed script timers when plugged in","Only for old web controls.",Low,0,Plan("02f815b5-a5cf-4c84-bf20-649d1f75d3d8","4c793e7d-a264-42e1-87d3-7a0d2f523ccd",1));
        yield return T("PlanMedia","Best video quality when plugged in","Also keeps the PC awake while it shares media.",Low,0,[..Plan(media,"03680956-93bc-4294-bba6-4e0f09bb717f",1),..Plan(media,"10778347-1370-4ee0-8bbd-33bdacaade49",1),..Plan(media,"34c7b99f-9a6d-4b3c-8dc7-b6693b78cef4",0)]);
        yield return T("PlanGraphics","Highest graphics power when plugged in","Covers the Intel, AMD and dual graphics entries this PC has.",Mid,3,[..Plan("44f3beca-a7c0-460e-9df2-bb8b99e0cba6","3619c3f2-afb2-4afc-b0e9-e7fef372de36",2),
            ..Plan("c763b4ec-0e50-4b6b-9bed-2b92a6ee884e","7ec1751b-60ed-4588-afb5-9819d3d77d90",3),..Plan("f693fb01-e858-4f00-b20f-f30e12ac06d6","191f65b5-d45c-4a4f-8aae-1ab8bfd980e6",2),..Plan("e276e160-7cb0-43c6-b20b-73f5dce39954","a1662ab2-9d34-4e53-ba8b-2639b9e20857",2)]);
        yield return T("PlanPowerButton","Power button shuts down","On battery too.",Low,0,Plan(buttons,"7648efa3-dd9c-4e3e-b566-50f929386280",3,3));
        yield return T("PlanSleepButton","Sleep button sleeps","On battery too.",Low,0,Plan(buttons,"96996bc0-ad50-47ec-923b-6f41874dd9eb",1,1));
        yield return T("PlanLid","Closing the lid does nothing when plugged in","Do not put a running laptop in a bag.",Mid,0,Plan(buttons,"5ca83367-6e45-459f-a27b-476b1d01c936",0));
        yield return T("PlanBattery","Safe low battery behavior","Warns at 10 percent and hibernates at 5.",Low,2,[..Plan(battery,"8183ba9a-e910-48da-8769-14ae6dc1170a",10,10),..Plan(battery,"9a66d8d7-4ff7-4ef9-b5a2-5a326ca2a469",5,5),..Plan(battery,"bcded951-187b-4d05-bccc-f7e51960c258",1,1),
            ..Plan(battery,"5dbb7c9f-38e9-40d2-9749-4f8a0e9f640f",1,1),..Plan(battery,"637ea02f-bbcb-4015-8e2c-a1c7b9c0b546",2,2),..Plan(battery,"d8742dcb-3e6a-4b3c-b3fe-374623cdcf06",0,0),..Plan(battery,"f3c5027d-cd16-4930-aa6b-90db844a8f00",7,7)]);
        yield return T("PlanSaver","Stronger energy saver on battery","Starts at 30 percent and dims the screen to 70.",Low,0,new TweakEdit(EditKind.Power,$"{{{saver}}}\\{{e69653ca-cf7f-4f05-aa73-cb833fa90ad4}}\\*","DC","d:30"),
            new TweakEdit(EditKind.Power,$"{{{saver}}}\\{{13d09884-f74e-474a-a852-b6bde8ad03a8}}\\*","DC","d:70"),new TweakEdit(EditKind.Power,$"{{{saver}}}\\{{5c5bb349-ad29-4ee2-9d0b-2b25270f7a81}}\\*","DC","d:1"));
        yield return T("LockOption","No Lock in the account menu","Win+L still works.",Low,0,M(MCV+@"\Explorer\FlyoutMenuSettings","ShowLockOption",0));
        yield return T("SleepOption","No Sleep in the power menu","The power button and timers still work.",Low,0,M(MCV+@"\Explorer\FlyoutMenuSettings","ShowSleepOption",0));

        group="Graphics card";
        TweakEdit Nv(uint id,long value)=>new(EditKind.Nvidia,"",id.ToString(System.Globalization.CultureInfo.InvariantCulture),"d:"+unchecked((int)value));
        yield return T("NvidiaPower","NVIDIA: prefer maximum performance","More heat and power, also on the desktop.",Mid,0,Nv(274197361,1));
        yield return T("NvidiaLatency","NVIDIA: low latency mode","One frame prepared ahead, also in VR. Some games lose frame rate.",Low,0,Nv(8102046,1),Nv(277041152,1),Nv(269553971,1));
        yield return T("NvidiaTextures","NVIDIA: fastest texture filtering","Slightly blurrier textures.",Low,3,Nv(13510289,20),Nv(15151633,1),Nv(8703344,1),Nv(3066610,0),Nv(1686376,0));
        yield return T("NvidiaSmoothing","NVIDIA: no forced smoothing","Turns off FXAA, MFAA, ambient occlusion and scaling in the driver. Games can still use their own.",Low,3,Nv(276089202,0),Nv(10011052,0),Nv(6714153,0),Nv(276652957,0),Nv(11250721,0));
        yield return T("NvidiaSync","NVIDIA: vertical sync off","Lower delay, with possible tearing. Removes the driver frame limit too.",Low,0,Nv(11041231,138504007),Nv(277041154,0));
        yield return T("NvidiaCache","NVIDIA: unlimited shader cache","Less stutter, more disk space.",Low,3,Nv(11306135,4294967295));
        yield return T("NvidiaSharpening","NVIDIA: old sharpening slider","Only for older drivers.",Low,0,M(@"SOFTWARE\NVIDIA Corporation\Global\FTS","EnableGR535",0));
        // AMD counterparts, through the driver interface AMD documents. It has no shader cache size or texture quality setting.
        TweakEdit Amd(string name,string value)=>new(EditKind.Amd,"",name,value);
        yield return T("AmdPower","AMD: keep the card fully awake","Turns off the ultra low power state. More idle power. Mostly helps PCs with two cards.",Mid,0,Amd("Ulps","d:0"));
        yield return T("AmdLatency","AMD: Anti-Lag","Lower delay in games. Turns off Radeon Chill, which cannot run with it.",Low,3,Amd("Chill","d:0"),Amd("AntiLag","d:1"));
        yield return T("AmdTessellation","AMD: less surface detail","Limits tessellation to 8x. Faster in some older games.",Low,3,Amd("Tessellation","s:2/8"));
        yield return T("AmdSmoothing","AMD: no forced smoothing or scaling","Turns off morphological smoothing, forced texture filtering, Radeon Boost and Super Resolution. Games can still use their own.",Low,3,
            Amd("Smoothing","d:0"),Amd("Anisotropic","d:0"),Amd("Boost","d:0"),Amd("SuperResolution","d:0"));
        yield return T("AmdSync","AMD: vertical sync off","Lower delay, with possible tearing. Turns off Enhanced Sync and the driver frame limit too.",Low,0,
            Amd("EnhancedSync","d:0"),Amd("FrameLimit","d:0"),Amd("VSync","d:0"));
        yield return T("AmdSharpening","AMD: sharper image","Turns on Radeon Image Sharpening at its current strength.",Low,0,Amd("Sharpening","d:1"));
        yield return T("OverlayFps","Keep display overlays at low frame rates","Can fix flicker in video players and games.",Low,0,M(@"SOFTWARE\Microsoft\Windows\Dwm","OverlayMinFPS",0));

        group="System performance";
        yield return T("ShortNames","Stop creating short 8.3 file names","New files only. Very old programs can fail.",Mid,3,M(Ctl+@"\FileSystem","NtfsDisable8dot3NameCreation",1));
        yield return T("IconCache","Larger icon cache","Icons reload less often.",Low,2,MS(MCV+@"\Explorer","MaxCachedIcons","4096"));
        yield return T("ThumbCleanup","Keep thumbnails during disk cleanup","Folders with pictures stay fast.",Low,2,M(MCV+@"\Explorer\VolumeCaches\Thumbnail Cache","Autorun",0),M(@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches\Thumbnail Cache","Autorun",0));
        yield return T("ServiceTimeout","Fail slow services after 30 seconds","Windows normally waits longer for some. Slow PCs can lose a service at startup.",Mid,0,M(Ctl,"ServicesPipeTimeout",30000));
        yield return T("SearchWebView","No web view in Start search","Uses a hidden Windows switch. An update can drop it.",Mid,0,M(Ctl+@"\FeatureManagement\Overrides\8\1694661260","EnabledState",1));
        yield return T("OldStart","Previous Start menu design","Uses a hidden Windows switch. Only some versions still have the old one.",Mid,0,M(Ctl+@"\FeatureManagement\Overrides\14\3036241548","EnabledState",1));
        yield return T("AppArchiving","Do not archive unused apps","Windows no longer removes apps you rarely open.",Low,2,M(Pol+@"\Appx","AllowAutomaticAppArchiving",0));
        yield return T("BackgroundPolicy","Block background Store apps for everyone","Mail, alarms and messages can arrive late.",Mid,3,M(Pol+@"\AppPrivacy","LetAppsRunInBackground",2));
        yield return T("StorageSensePolicy","Turn off Storage Sense for everyone","Windows no longer cleans up by itself.",Low,0,M(Pol+@"\StorageSense","AllowStorageSenseGlobal",0));
        yield return T("AdobeServices","Turn off Adobe background services","Adobe apps no longer update by themselves.",Mid,0,[..Off("AdobeARMservice","AdobeUpdateService"),new TweakEdit(EditKind.Task,@"\Adobe Acrobat Update Task","","s:Off")]);

        group="Telemetry and AI";
        yield return T("CompatRecorder","Turn off Steps Recorder data","The old problem recorder stops.",Low,2,M(Pol+@"\AppCompat","DisableUAR",1));
        yield return T("PowerShellData","PowerShell 7 sends no usage data","Windows PowerShell never sends any.",Low,1,MS(Ctl+@"\Session Manager\Environment","POWERSHELL_TELEMETRY_OPTOUT","1"));
        yield return T("DeviceNameData","Leave the PC name out of diagnostic data","Windows sends no device name.",Low,1,M(Pol+@"\DataCollection","AllowDeviceNameInTelemetry",0));
        yield return T("LicenseData","No extra activation data","Activation still works.",Low,2,M(@"SOFTWARE\Policies\Microsoft\Windows NT\CurrentVersion\Software Protection Platform","NoGenTicket",1));
        yield return T("Handwriting","Do not share handwriting data","Handwriting recognition stays.",Low,1,M(Pol+@"\TabletPC","PreventHandwritingDataSharing",1),M(Pol+@"\HandwritingErrorReports","PreventHandwritingErrorReports",1));
        yield return T("CloudClipboard","No clipboard sync between devices","Copy and paste on this PC still works.",Low,2,M(Pol+@"\System","AllowCrossDeviceClipboard",0));
        yield return T("SpeechPolicy","Turn off online speech for everyone","Voice typing stops. Also stops speech model updates.",Mid,3,M(@"SOFTWARE\Policies\Microsoft\InputPersonalization","AllowInputPersonalization",0),M(@"SOFTWARE\Policies\Microsoft\Speech","AllowSpeechModelUpdate",0));
        yield return T("AdvertisingPolicy","No advertising ID for everyone","For all accounts.",Low,1,M(Pol+@"\AdvertisingInfo","DisabledByGroupPolicy",1));
        yield return T("BluetoothAds","No Bluetooth advertising","Beacons can no longer send offers.",Low,1,M(@"SOFTWARE\Microsoft\PolicyManager\current\device\Bluetooth","AllowAdvertising",0));
        yield return T("CopilotRuntime","Turn off the Copilot runtime","For AI features that use it.",Low,2,M(Pol+@"\WindowsAI","AllowCopilotRuntime",0));
        yield return T("CopilotMenu","No Ask Copilot in the right-click menu","Copilot itself stays.",Low,1,MS(blocked,"{CB3B0003-8088-4EDE-8769-8B354AB2FF8C}",""));
        yield return T("AiTasks","Turn off Windows AI tasks","Newer Windows versions refuse this. The other AI options still apply.",Low,0,Task(@"WindowsAI\Recall\InitialConfiguration"),Task(@"WindowsAI\Recall\PolicyConfiguration"),Task(@"WindowsAI\RecallPipeline"));
        yield return T("MoreTasks","Turn off more background tasks","Family Safety refresh, energy reports and Office agent tasks.",Mid,3,Task(@"Shell\FamilySafetyMonitor"),Task(@"Shell\FamilySafetyRefreshTask"),Task(@"Power Efficiency Diagnostics\AnalyzeSystem"),Task(@"PI\Sqm-Tasks"));
        yield return T("RecallFeature","Turn off the Recall feature","Takes the Recall component out of use.",Mid,3,Feature("Recall",false));
        yield return T("OfficePrivacy","Turn off online AI features in Office","For your account. Editor suggestions, translations and similar tools stop.",Mid,3,UP(@"office\16.0\common\privacy","controllerconnectedservicesenabled",2),UP(@"office\16.0\common\privacy","usercontentdisabled",2),
            UP(@"office\16.0\common\ai\training","optionalconnectedexperiencesenabled",0),UP(@"office\16.0\common\ai","contentsafetyserviceenabled",0));

        group="App permissions";
        (string Key,string Name,string Title,string Detail)[] access=[("Camera","Camera","camera","Video calls in Store apps stop."),("Microphone","Microphone","microphone","Voice calls and dictation in Store apps stop."),
            ("Location","Location","location","Maps and weather in Store apps lose your position."),("Contacts","Contacts","contacts","Mail and People can lose names."),("Calendar","Calendar","calendar","Calendar apps and reminders can stop."),
            ("Email","Email","email","Store mail apps stop."),("Messages","Messaging","messages","Phone Link and SMS apps stop."),("CallHistory","CallHistory","call history","Phone apps lose the list."),("Phone","Phone","phone calls","Phone Link calls stop."),
            ("AccountInfo","AccountInfo","your name and picture","Apps may ask you to sign in."),("Motion","Motion","motion data","Fitness and rotation features stop."),("Radios","Radios","Bluetooth and Wi-Fi switches","Apps cannot turn radios on or off."),
            ("PairedDevices","SyncWithDevices","nearby devices","Apps cannot use beacons and similar devices."),("TrustedDevices","TrustedDevices","connected devices","Apps cannot use printers, cameras and similar on their own."),("Tasks","Tasks","tasks","To-do apps lose access."),
            ("NoticeAccess","Notifications","notifications of other apps","Phone Link and watch apps stop mirroring."),("Diagnostics","GetDiagnosticInfo","information about other apps","Task tools from the Store show less."),
            ("Eyes","GazeInput","eye tracking","Eye control stops."),("Cellular","CellularData","mobile data","Apps need Wi-Fi."),("VoiceStart","ActivateWithVoice","voice start","Apps no longer listen for a wake word.")];
        foreach(var (key,name,title,detail) in access)
            yield return T("Access"+key,$"Block apps from {title}",detail+" Desktop programs are not affected.",Mid,name is "Motion" or "GetDiagnosticInfo" or "ActivateWithVoice" or "AccountInfo" or "CallHistory" or "Contacts" or "Tasks" or "GazeInput" or "SyncWithDevices" ? 3 : 0,M(Pol+@"\AppPrivacy",name=="ActivateWithVoice" ? "LetAppsActivateWithVoice" : "LetAppsAccess"+name,2));
        foreach(var (key,name,title,detail) in new[]{("Webcam","webcam","Turn off the camera for this PC","All apps that respect Windows settings lose the camera, desktop ones too."),("Mic","microphone","Turn off the microphone for this PC","All apps that respect Windows settings lose the microphone, desktop ones too."),
            ("Files","broadFileSystemAccess","Block apps from the whole drive","Store file managers stop working."),("Documents","documentsLibrary","Block apps from Documents","For Store apps."),("Pictures","picturesLibrary","Block apps from Pictures","The Photos app stops working."),
            ("Videos","videosLibrary","Block apps from Videos","Store video players find nothing."),("Music","musicLibrary","Block apps from Music","Media Player finds nothing."),("Downloads","downloadsFolder","Block apps from Downloads","For Store apps."),
            ("Capture","graphicsCaptureProgrammatic","Block apps from capturing the screen","Snipping Tool video and some meeting apps stop.")})
            yield return T("Consent"+key,title,detail,Mid,0,MS(consent+name,"Value","Deny"));
        yield return T("VoiceActivation","No voice activation","The microphone no longer waits for a wake word.",Low,2,U(@"Software\Microsoft\Speech_OneCore\Settings\VoiceActivation\UserPreferenceForAllApps","AgentActivationEnabled",0),U(@"Software\Microsoft\Speech_OneCore\Settings\VoiceActivation\UserPreferenceForAllApps","AgentActivationLastUsed",0));
        yield return T("LockCamera","No camera on the lock screen","The camera works after sign-in.",Low,2,M(Pol+@"\Personalization","NoLockScreenCamera",1));

        group="Ads, Edge and other browsers";
        yield return T("StartRecommended","Remove the Recommended section in Start","Uses an education setting. Windows can show \"managed by your organization\".",Low,3,M(Pol+@"\Explorer","HideRecommendedSection",1),M(@"SOFTWARE\Microsoft\PolicyManager\current\device\Start","HideRecommendedSection",1),M(@"SOFTWARE\Microsoft\PolicyManager\current\device\Education","IsEducationEnvironment",1));
        yield return T("EmptyStart","Empty Start pins","New accounts start with no pins. While this is on, you cannot pin apps.",Mid,0,MS(Pol+@"\Explorer","ConfigureStartPins","{\"pinnedList\":[]}"),MS(@"SOFTWARE\Microsoft\PolicyManager\current\device\Start","ConfigureStartPins","{\"pinnedList\":[]}"));
        yield return T("NoAllApps","Remove All apps from Start","Search still finds every app.",Low,0,M(MCV+@"\Policies\Explorer","NoStartMenuMorePrograms",1));
        yield return T("MeetNow","No Meet Now","For older Windows versions.",Low,1,M(MCV+@"\Policies\Explorer","HideSCAMeetNow",1));
        yield return T("NewsFeeds","No News and interests","For Windows 10. Windows 11 blocks it.",Low,0,M(Pol+@"\Windows Feeds","EnableFeeds",0));
        yield return T("SpotlightDesktop","No Spotlight pictures on the desktop","Your own wallpaper stays.",Low,2,M(Pol+@"\CloudContent","DisableSpotlightCollectionOnDesktop",1));
        yield return T("GetStarted","No Get Started and Copilot welcome screens","After big updates.",Low,1,M(Pol+@"\CloudContent","DisableGetStarted",1),M(Pol+@"\CloudContent","DisableCopilotPinScreen",1));
        yield return T("NotificationCenter","Remove the notification center","You cannot look back at notifications. The calendar panel can go too.",High,0,M(Pol+@"\Explorer","DisableNotificationCenter",1));
        yield return T("StoreSource","Allow apps from anywhere","No hint to use the Store.",Low,2,MS(MCV+@"\Explorer","AicEnabled","Anywhere"));
        yield return T("EdgeDefault","Edge does not ask to be the default browser","For all accounts.",Low,1,M(Edge,"DefaultBrowserSettingEnabled",0));
        yield return T("EdgeShortcut","No Edge shortcut on the desktop after updates","Existing shortcuts stay.",Low,1,M(@"SOFTWARE\Policies\Microsoft\EdgeUpdate","CreateDesktopShortcutDefault",0));
        const string chrome=@"SOFTWARE\Policies\Google\Chrome";
        yield return T("ChromeAiMore","Turn off newer AI features in Chrome","Autofill predictions, tab sharing with Gemini and voice typing.",Low,2,[..Policies(chrome,1,"ChromeSuggestionsSettings","GeminiSparkSettings","SmartTabSharingSettings","ThirdPartyAiChatSettings"),..Policies(chrome,2,"AutofillPredictionSettings","FindAndFillWithGeminiSettings","VoiceTypingSettings")]);
        yield return T("BraveData","Send less data from Brave","Safe Browsing keeps working with less reporting.",Low,1,Policies(@"SOFTWARE\Policies\BraveSoftware\Brave",0,"UrlKeyedAnonymizedDataCollectionEnabled","SafeBrowsingExtendedReportingEnabled","MetricsReportingEnabled"));
        yield return T("SettingsSync","No settings sync with your Microsoft account","Themes, passwords and preferences stay on this PC.",Mid,0,M(Pol+@"\SettingSync","DisableSettingSync",2),M(Pol+@"\SettingSync","DisableSettingSyncUserOverride",1));
        yield return T("OneDriveBackup","No OneDrive folder backup prompts","Folders already backed up stay that way.",Low,2,M(@"SOFTWARE\Policies\Microsoft\OneDrive","KFMBlockOptIn",1));
        yield return T("OneDriveTraffic","No OneDrive traffic before you sign in to it","OneDrive works after you sign in.",Low,2,M(@"SOFTWARE\Microsoft\OneDrive","PreventNetworkTrafficPreUserSignIn",1));

        group="Network";
        (string Key,string Title,string Detail,string Four,string Six)[] dns=[
            ("CloudflareDns","Use Cloudflare DNS","Fast, no filtering.","1.1.1.1,1.0.0.1","2606:4700:4700::1111,2606:4700:4700::1001"),
            ("CloudflareMalwareDns","Use Cloudflare DNS with malware blocking","Blocks known harmful sites.","1.1.1.2,1.0.0.2","2606:4700:4700::1112,2606:4700:4700::1002"),
            ("CloudflareFamilyDns","Use Cloudflare DNS for families","Blocks harmful and adult sites.","1.1.1.3,1.0.0.3","2606:4700:4700::1113,2606:4700:4700::1003"),
            ("GoogleDns","Use Google DNS","Fast, no filtering.","8.8.8.8,8.8.4.4","2001:4860:4860::8888,2001:4860:4860::8844"),
            ("Quad9Dns","Use Quad9 DNS","Blocks known harmful sites.","9.9.9.9,149.112.112.112","2620:fe::fe,2620:fe::9"),
            ("OpenDns","Use OpenDNS","Blocks some harmful sites.","208.67.222.222,208.67.220.220","2620:119:35::35,2620:119:53::53"),
            ("AdGuardDns","Use AdGuard DNS","Blocks many ads and trackers. Some sites break.","94.140.14.14,94.140.15.15","2a10:50c0::ad1:ff,2a10:50c0::ad2:ff"),
            ("AdGuardFamilyDns","Use AdGuard DNS for families","Blocks ads, trackers and adult sites.","94.140.14.15,94.140.15.16","2a10:50c0::bad1:ff,2a10:50c0::bad2:ff")];
        foreach(var (key,title,detail,four,six) in dns)
            yield return T(key,title,detail+" Work networks and hotel sign-in pages can stop working. The provider sees the names you look up.",Mid,0,MS(tcp,"NameServer",four),MS(tcp6,"NameServer",six));
        yield return T("DnsOverHttps","Encrypt DNS lookups when possible","For DNS servers Windows knows, such as the ones above.",Low,2,M(Svc+@"\Dnscache\Parameters","EnableAutoDoh",2));
        yield return T("NoIpv6","Turn off IPv6","Microsoft advises against it. Some networks, Xbox and Store features stop working.",High,0,M(Svc+@"\Tcpip6\Parameters","DisabledComponents",255));
        yield return T("Ecn","Turn on congestion signals","Can help busy connections. Some old routers drop the traffic.",Mid,0,new TweakEdit(EditKind.Tcp,"Internet","EcnCapability","d:1"),new TweakEdit(EditKind.Tcp,"InternetCustom","EcnCapability","d:1"));
        yield return T("Ctcp","Use the older CTCP congestion control","Windows 11's own default is usually faster.",Mid,0,new TweakEdit(EditKind.Tcp,"Internet","CongestionProvider","d:2"),new TweakEdit(EditKind.Tcp,"InternetCustom","CongestionProvider","d:2"));
        yield return T("TcpTimestamps","Turn off network timestamps","Saves a few bytes per packet.",Mid,0,new TweakEdit(EditKind.Tcp,"Internet","Timestamps","d:0"),new TweakEdit(EditKind.Tcp,"InternetCustom","Timestamps","d:0"));
        yield return T("WifiSense","No automatic connection to open hotspots","Also stops hotspot reports.",Low,1,M(@"SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowWiFiHotSpotReporting","Value",0),M(@"SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowAutoConnectToWiFiSenseHotspots","Value",0));
        yield return T("NoProbe","No internet connection test","Windows can show \"No internet\" while you are online, and hotel sign-in pages no longer open by themselves.",High,0,M(Pol+@"\NetworkConnectivityStatusIndicator","NoActiveProbe",1));

        group="Windows services";
        yield return T("ConnectedDevices","Turn off connected devices","Nearby sharing, Phone Link and cross-device features stop.",Mid,0,Off("CDPSvc","CDPUserSvc"));
        yield return T("SmartCards","Turn off smart cards","Work badges and card readers stop.",High,0,Off("SCardSvr","ScDeviceEnum","SCPolicySvc"));
        yield return T("SpotVerifier","Turn off the spot verifier","Windows no longer checks suspected bad spots on a drive.",Mid,0,Off("svsvc"));
        yield return T("SyncService","Turn off mail and contacts sync","Mail, Calendar and People stop updating.",High,0,Off("OneSyncSvc"));

        group="Optional Windows features";
        yield return T("Sandbox","Turn on Windows Sandbox","A throwaway desktop for testing files. Only offered when virtualization is on in the BIOS.",Low,0,Feature("Containers-DisposableClientVM",true));
        yield return T("Wsl","Turn on Windows Subsystem for Linux","Install a Linux version afterward.",Low,0,Feature("Microsoft-Windows-Subsystem-Linux",true),Feature("VirtualMachinePlatform",true));
        yield return T("HyperV","Turn on Hyper-V","Virtual machines. Some games and other VM programs dislike it. Only offered when virtualization is on in the BIOS.",Mid,0,Feature("Microsoft-Hyper-V-All",true));
        yield return T("NetFx3","Turn on .NET Framework 3.5","For old programs. Downloads files from Windows Update.",Low,0,Feature("NetFx3",true));
        yield return T("OldMedia","Turn off the old Windows Media Player","The newer Media Player app stays.",Low,3,Feature("WindowsMediaPlayer",false));

        group="Right-click menu";
        yield return T("ManyFiles","Full right-click menu for up to 100 files","Windows hides Open and Print when more than 15 files are selected.",Low,3,U(CV+@"\Explorer","MultipleInvokePromptMinimum",100));
        yield return T("MenuTerminal","No Open in Terminal","Terminal itself stays.",Low,0,MS(blocked,"{9F156763-7844-4DC4-B2B1-901F640F5155}",""));
        yield return T("MenuShare","No Share in the classic menu","For all accounts.",Low,3,MS(blocked,"{e2bf9676-5f8f-435c-97eb-11607a5bedf7}",""));
        yield return T("MenuAccess","No Give access to","Share folders from Properties.",Low,3,MS(blocked,"{f81e9010-6ea4-11ce-a7ff-00aa003ca9f6}",""));
        yield return T("MenuLibrary","No Include in library","For all accounts.",Low,3,MS(blocked,"{3dad6c5d-2167-4cae-9914-f99e41c12cfa}",""));
        yield return T("MenuCompress","Compress to in the classic menu","Adds ZIP, 7z and TAR.",Low,0,[..new[]{"*","Folder"}.SelectMany(x=>new[]{MS(classes+x+@"\shell\DaDebloater11.Compress","CommandStateSync",""),
            MS(classes+x+@"\shell\DaDebloater11.Compress","ExplorerCommandHandler","{7AE6900F-6EB0-44A2-9CA1-DB2F7EF352AF}"),MS(classes+x+@"\shell\DaDebloater11.Compress","MUIVerb","@Windows.UI.FileExplorer.dll,-51797")})]);
        yield return T("MenuExtensions","Show or hide file extensions from the menu","Adds a switch.",Low,0,[..new[]{"AllFilesystemObjects",@"Directory\Background"}.SelectMany(x=>new[]{MS(classes+x+@"\shell\DaDebloater11.Extensions","CommandStateSync",""),
            MS(classes+x+@"\shell\DaDebloater11.Extensions","ExplorerCommandHandler","{4ac6c205-2853-4bf5-b47c-919a42a48a16}"),MS(classes+x+@"\shell\DaDebloater11.Extensions","MUIVerb","@shell32.dll,-37570")})]);
        yield return T("MenuOwnership","Take ownership","Gives you control of a file. Using it on Windows files can break Windows.",High,0,MS(classes+@"*\shell\runas","","Take ownership"),MS(classes+@"*\shell\runas","HasLUAShield",""),MS(classes+@"*\shell\runas","NoWorkingDirectory",""),
            MS(classes+@"*\shell\runas\command","","cmd.exe /d /c takeown.exe /f \"%1\" && icacls.exe \"%1\" /grant *S-1-3-4:F"));
        yield return T("MenuFirewall","Block a program in Windows Firewall","Adds a menu to EXE files. Remove a block in the firewall window.",Mid,0,[MS(classes+@"exefile\shell\DaDebloater11.Firewall","MUIVerb","Windows Firewall"),MS(classes+@"exefile\shell\DaDebloater11.Firewall","Icon","FirewallControlPanel.dll,0"),MS(classes+@"exefile\shell\DaDebloater11.Firewall","SubCommands",""),
            MS(classes+@"exefile\shell\DaDebloater11.Firewall\shell\runas","MUIVerb","Block outgoing connections"),MS(classes+@"exefile\shell\DaDebloater11.Firewall\shell\runas","HasLUAShield",""),
            MS(classes+@"exefile\shell\DaDebloater11.Firewall\shell\runas\command","","netsh.exe advfirewall firewall add rule name=\"Blocked from the menu\" dir=out action=block program=\"%1\""),
            ..Menu(classes+@"exefile\shell\DaDebloater11.Firewall\shell\zopen","Open firewall rules","FirewallControlPanel.dll,0","mmc.exe wf.msc",true)]);
        yield return T("MenuScripts","Run or edit PowerShell scripts","Adds a menu to PS1 files. Run only scripts you trust.",Mid,0,[MS(classes+@"SystemFileAssociations\.ps1\Shell\DaDebloater11.Script","MUIVerb","Edit or run with"),MS(classes+@"SystemFileAssociations\.ps1\Shell\DaDebloater11.Script","SubCommands",""),
            ..Menu(classes+@"SystemFileAssociations\.ps1\Shell\DaDebloater11.Script\shell\01Run","Windows PowerShell","powershell.exe","powershell.exe -NoExit -ExecutionPolicy RemoteSigned -File \"%1\""),
            ..Menu(classes+@"SystemFileAssociations\.ps1\Shell\DaDebloater11.Script\shell\02Run7","PowerShell 7","powershell.exe","pwsh.exe -NoExit -ExecutionPolicy RemoteSigned -File \"%1\""),
            ..Menu(classes+@"SystemFileAssociations\.ps1\Shell\DaDebloater11.Script\shell\03Edit","Notepad","notepad.exe","notepad.exe \"%1\"")]);
        const string repair=classes+@"Directory\Background\shell\DaDebloater11.Repair",trouble=classes+@"Directory\Background\shell\DaDebloater11.Trouble";
        static string Elevated(string command)=>"powershell.exe -NoProfile -WindowStyle Hidden -Command \"Start-Process cmd.exe -Verb RunAs -ArgumentList '/k "+command+"'\"";
        yield return T("MenuRepair","Repair and maintenance menu","Adds a desktop menu with Windows' own repair tools.",Low,0,[MS(repair,"MUIVerb","Repair and maintenance"),MS(repair,"Icon","wscui.cpl,-101"),MS(repair,"SubCommands",""),
            ..Menu(repair+@"\shell\01Sfc","Check system files","cmd.exe",Elevated("sfc.exe /scannow"),true),..Menu(repair+@"\shell\02Dism","Repair the Windows image","cmd.exe",Elevated("dism.exe /Online /Cleanup-Image /RestoreHealth"),true),
            ..Menu(repair+@"\shell\03Chkdsk","Check the Windows drive","cmd.exe",Elevated("chkdsk.exe C: /scan"),true),..Menu(repair+@"\shell\04Restore","System Restore","rstrui.exe","rstrui.exe",true),
            ..Menu(repair+@"\shell\05Cleanup","Disk Cleanup","cleanmgr.exe","cleanmgr.exe"),..Menu(repair+@"\shell\06Optimize","Optimize drives","dfrgui.exe","dfrgui.exe",true),
            ..Menu(repair+@"\shell\07Memory","Memory test","MdSched.exe","MdSched.exe",true),..Menu(repair+@"\shell\08Icons","Refresh icons","shell32.dll,-16739","ie4uinit.exe -show")]);
        yield return T("MenuTrouble","Troubleshooting menu","Adds a desktop menu for restarts and network fixes. Restart items act at once, so save your work first.",Mid,0,[MS(trouble,"MUIVerb","Troubleshooting"),MS(trouble,"Icon","shell32.dll,-24"),MS(trouble,"SubCommands",""),
            ..Menu(trouble+@"\shell\01Explorer","Restart Explorer","explorer.exe","cmd.exe /d /c taskkill.exe /f /im explorer.exe & start explorer.exe"),..Menu(trouble+@"\shell\02Advanced","Restart to advanced startup","shell32.dll,-27",Elevated("shutdown.exe /r /o /t 5"),true),
            ..Menu(trouble+@"\shell\03Firmware","Restart to firmware settings","shell32.dll,-27",Elevated("shutdown.exe /r /fw /t 5"),true),..Menu(trouble+@"\shell\04Dns","Clear the DNS cache","shell32.dll,-14","cmd.exe /k ipconfig.exe /flushdns"),
            ..Menu(trouble+@"\shell\05Network","Reset Winsock and TCP/IP","shell32.dll,-14",Elevated("netsh.exe winsock reset & netsh.exe int ip reset"),true),..Menu(trouble+@"\shell\06Frozen","End apps that do not respond","taskmgr.exe","cmd.exe /k taskkill.exe /f /fi \"status eq not responding\""),
            ..Menu(trouble+@"\shell\07Store","Reset the Store cache","shell32.dll,-14","wsreset.exe"),..Menu(trouble+@"\shell\08Reliability","Reliability history","perfmon.exe","perfmon.exe /rel"),
            ..Menu(trouble+@"\shell\09Battery","Battery report","powercfg.cpl",Elevated("powercfg.exe /batteryreport /output C:\\battery-report.html"),true)]);

        group="Folders in File Explorer";
        const string spaces=MCV+@"\Explorer\MyComputer\NameSpace\",side=MCV+@"\Explorer\Desktop\NameSpace\";
        foreach(var (key,id,title) in new[]{("Desktop","{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}","Desktop"),("Documents","{d3162b92-9365-467a-956b-92703aca08af}","Documents"),("Downloads","{088e3905-0323-4b02-9826-5d99428e115f}","Downloads"),
            ("Music","{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}","Music"),("Pictures","{24ad3ad4-a569-4530-98e1-ab02f9417aa8}","Pictures"),("Videos","{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}","Videos")})
            yield return T("ThisPc"+key,$"Show {title} under This PC","For all accounts.",Low,0,M(spaces+id,"HiddenByDefault",0),Gone(spaces+id,"HideIfEnabled"));
        yield return T("Objects3D","Hide 3D Objects","For Windows versions that still show it.",Low,2,new TweakEdit(EditKind.KeyOff,spaces.TrimEnd('\\'),"{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}","s:Off"));
        yield return T("DuplicateDrives","No second entry for USB drives in the side panel","They stay under This PC.",Low,2,new TweakEdit(EditKind.KeyOff,side+"DelegateFolders","{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}","s:Off"));
        foreach(var (key,id,title) in new[]{("Desktop","{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}","Desktop"),("Documents","{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}","Documents"),("Downloads","{374DE290-123F-4565-9164-39C4925E467B}","Downloads"),
            ("Music","{1CF1260C-4DD0-4ebb-811F-33C572699FDE}","Music"),("Pictures","{3ADD1653-EB32-4cb0-BBD7-DFA0ABB5ACCA}","Pictures"),("Videos","{A0953C92-50DC-43bf-BE83-3742FED03C9C}","Videos")})
            yield return T("Side"+key,$"Hide {title} when the side panel shows all folders","The folder and its files stay.",Low,0,M(side+id,"HiddenByDefault",1));
        yield return T("LnkExtension","Show the .lnk ending of shortcuts","Needs file extensions shown.",Low,0,Gone(classes+"lnkfile","NeverShowExt"));
        yield return T("ClassicNotepad","Use classic Notepad","Opens the old Notepad even with the Store app installed.",Low,0,Gone(classes+@"Applications\notepad.exe","NoOpenWith"),M(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\notepad.exe","UseFilter",0));
        yield return T("ExplorerPreloadPolicy","Never preload File Explorer, all accounts","The first window opens a little slower.",Low,0,M(Pol+@"\Explorer","DisableFileExplorerPrelaunch",1));

        group="Sign-in and system";
        yield return T("RestartSignIn","No automatic sign-in after updates","Your apps start when you sign in, not hidden behind the lock screen.",Low,3,M(MCV+@"\Policies\System","DisableAutomaticRestartSignOn",1));
        yield return T("PasswordButton","No show password button","Hides the eye icon in password boxes.",Low,0,M(@"SOFTWARE\Policies\Microsoft\Windows\CredUI","DisablePasswordReveal",1));
        yield return T("WorkAccounts","No \"let my organization manage this device\"","Office sign-in no longer enrolls this PC by mistake.",Low,2,M(@"SOFTWARE\Policies\Microsoft\Windows\WorkplaceJoin","BlockAADWorkplaceJoin",1));
        yield return T("DeveloperMode","Developer mode","Allows unsigned app packages and links without administrator rights.",Mid,0,M(MCV+@"\AppModelUnlock","AllowDevelopmentWithoutDevLicense",1));
        yield return T("ScriptPolicy","Allow local PowerShell scripts","Downloaded scripts still need a signature.",Mid,0,MS(@"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell","ExecutionPolicy","RemoteSigned"));
        yield return T("AutoSignInOption","Show the automatic sign-in option","Adds the check box in netplwiz. Do not use automatic sign-in on a laptop.",Mid,0,M(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\PasswordLess\Device","DevicePasswordLessBuildVersion",0));
        yield return T("NoLock","Turn off locking the PC","Win+L stops working. Anyone nearby can use your PC.",High,0,M(MCV+@"\Policies\System","DisableLockWorkstation",1));
        yield return T("Utf8","Use UTF-8 for old programs","Fixes some garbled text and breaks other old programs.",High,0,MS(Ctl+@"\Nls\CodePage","ACP","65001"),MS(Ctl+@"\Nls\CodePage","OEMCP","65001"),MS(Ctl+@"\Nls\CodePage","MACCP","65001"));
        yield return T("TimeZoneAuto","Do not change the time zone by itself","Set it yourself when you travel.",Low,0,Off("tzautoupdate"));
        yield return T("RazerBlock","Stop Razer installing itself","Blocks the folder its installer uses. Existing Razer software stays.",Low,2,new TweakEdit(EditKind.Folder,"","Razer","s:Blocked"));
        yield return T("LogitechBlock","Stop the Logitech download assistant","Blocks its folder. G HUB and Options still work.",Low,2,new TweakEdit(EditKind.Folder,"","Logitech","s:Blocked"));

        group=ProtectionGroup;
        yield return T("NotifyUpdates","Ask before downloading updates","Nothing downloads until you agree.",Mid,0,M(Update+@"\AU","AUOptions",2));
        yield return T("ScheduleUpdates","Download updates and choose when to install","Windows installs at a set time.",Low,0,M(Update+@"\AU","AUOptions",4));
        yield return T("NoEarlyUpdates","Do not get updates as soon as they are available","You still get every security update.",Low,1,M(UX,"IsContinuousInnovationOptedIn",0));
        yield return T("MicrosoftUpdate","Update other Microsoft products too","For Office and similar programs.",Low,0,M(UX,"AllowMUUpdateService",1));
        yield return T("NoRushRestart","No restart as soon as possible","Windows waits for your active hours to end.",Low,1,M(UX,"IsExpedited",0));
        yield return T("RestartNotice","Tell me before an update restarts the PC","Shows a reminder.",Low,1,M(UX,"RestartNotificationsAllowed2",1));
        yield return T("MeteredUpdates","No updates over metered connections","Saves mobile data.",Low,1,M(UX,"AllowAutoWindowsUpdateDownloadOverMeteredNetwork",0));
        yield return T("NoUpdateNotices","Hide update notifications","You no longer see restart warnings.",High,0,M(Update,"SetUpdateNotificationLevel",1),M(Update,"UpdateNotificationLevel",2),M(Update,"NoUpdateNotificationsDuringActiveHours",1));
        yield return T("DefenderReports","Send no malware reports to Microsoft","Turns off cloud protection reports. New threats are found later.",High,0,M(Defender+@"\Spynet","SpynetReporting",0),M(@"SOFTWARE\Policies\Microsoft\MRT","DontReportInfectionInformation",1));
        yield return T("DefenderNotices","Fewer Windows Security notices","Hides summaries. Warnings about threats stay.",Mid,3,M(@"SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Notifications","DisableEnhancedNotifications",1));
        yield return T("RdpWarnings","No warnings for remote desktop files","These warnings protect against phishing.",High,0,M(@"SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services\Client","RedirectionWarningDialogVersion",1));
        yield return T("PromptNoDim","Ask for admin rights without dimming the screen","Other programs can click the question for you.",High,0,M(MCV+@"\Policies\System","ConsentPromptBehaviorAdmin",5),M(MCV+@"\Policies\System","PromptOnSecureDesktop",0));
        yield return T("PromptAlways","Always ask before admin changes","The strictest setting. More questions.",Low,0,M(MCV+@"\Policies\System","ConsentPromptBehaviorAdmin",2),M(MCV+@"\Policies\System","PromptOnSecureDesktop",1));
    }
}
