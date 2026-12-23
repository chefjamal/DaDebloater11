using System.Collections.Immutable;

namespace DaDebloater11;

// Compiled list. Every value here comes from docs/debloat-comparison.md, one owner per value.
public static partial class TweakCatalog
{
    public const string ProtectionGroup="Protection and updates";
    const string CV=@"Software\Microsoft\Windows\CurrentVersion", Adv=CV+@"\Explorer\Advanced", Exp=CV+@"\Explorer", Start=CV+@"\Start",
        Cdm=CV+@"\ContentDeliveryManager", Note=CV+@"\Notifications\Settings", Desk=@"Control Panel\Desktop", Access=@"Control Panel\Accessibility",
        Clsid=@"Software\Classes\CLSID\", Pol=@"SOFTWARE\Policies\Microsoft\Windows", Edge=@"SOFTWARE\Policies\Microsoft\Edge",
        MCV=@"SOFTWARE\Microsoft\Windows\CurrentVersion", Ctl=@"SYSTEM\CurrentControlSet\Control", Svc=@"SYSTEM\CurrentControlSet\Services",
        Update=Pol+@"\WindowsUpdate", Defender=@"SOFTWARE\Policies\Microsoft\Windows Defender", Games=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    const string Low="Low", Mid="Moderate", High="High";

    static TweakEdit U(string path,string name,int value)=>new(EditKind.User,path,name,"d:"+value);
    static TweakEdit US(string path,string name,string value)=>new(EditKind.User,path,name,"s:"+value);
    static TweakEdit M(string path,string name,int value)=>new(EditKind.Machine,path,name,"d:"+value);
    static TweakEdit MS(string path,string name,string value)=>new(EditKind.Machine,path,name,"s:"+value);
    static TweakEdit G(string name)=>new(EditKind.Graphics,@"Software\Microsoft\DirectX\UserGpuPreferences",name,"s:1");
    static TweakEdit Task(string path)=>new(EditKind.Task,@"\Microsoft\Windows\"+path,"","s:Off");
    static TweakEdit[] Off(params string[] services)=>[..services.Select(s=>new TweakEdit(EditKind.Service,s,"Start","d:4"))];
    static TweakEdit[] Manual(params string[] services)=>[..services.Select(s=>new TweakEdit(EditKind.Service,s,"Start","d:3"))];
    static TweakEdit[] Policies(string path,int value,params string[] names)=>[..names.Select(n=>M(path,n,value))];

    static IEnumerable<Tweak> Build()
    {
        string group="";
        Tweak T(string key,string title,string detail,string risk,int level,params TweakEdit[] edits)=>new(key,group,title,detail,risk,level,[..edits]);

        group="Performance";
        yield return T("StartupDelay","Start sign-in apps without the delay","Windows waits before opening sign-in apps. Desktop loading can feel busier at first.",Low,1,
            U(Exp+@"\Serialize","StartupDelayInMSec",0),U(Exp+@"\Serialize","WaitForIdleState",0));
        // One option on purpose. With only the second value off, Windows seems to turn the first one off at the next start, and then nobody has its original.
        yield return T("GameRecording","Turn off Game Bar recording","Stops background capture. Game Bar can no longer record clips or take screenshots.",Low,3,
            U(@"System\GameConfigStore","GameDVR_Enabled",0),U(CV+@"\GameDVR","AppCaptureEnabled",0));
        yield return T("MenuDelay","Open menus faster","Shortens the pause before submenus open from 400 to 100 ms.",Low,1,US(Desk,"MenuShowDelay","100"));
        yield return T("HoverDelay","Show hover previews faster","Shortens the hover pause for tooltips and taskbar previews to 100 ms.",Low,2,US(@"Control Panel\Mouse","MouseHoverTime","100"),U(Adv,"ExtendedUIHoverTime",100));
        yield return T("KeyRepeat","Shortest key repeat delay","Held keys start repeating sooner. You may get double letters.",Low,0,US(@"Control Panel\Keyboard","KeyboardDelay","0"));
        yield return T("WindowAnimation","No minimize and maximize animation","Windows appear and disappear at once.",Low,3,US(Desk+@"\WindowMetrics","MinAnimate","0"));
        yield return T("IconShadows","No shadows under desktop icon names","Names can be harder to read on a bright wallpaper.",Low,3,U(Adv,"ListviewShadow",0));
        yield return T("Selection","Plain selection rectangle","Shows an outline in place of the translucent box when you drag to select.",Low,3,U(Adv,"ListviewAlphaSelect",0));
        yield return T("Peek","Turn off desktop peek","Hovering over the taskbar corner no longer makes windows transparent.",Low,3,U(@"Software\Microsoft\Windows\DWM","EnableAeroPeek",0));
        yield return T("FolderDetection","Stop guessing folder types","Large folders can open faster because Explorer no longer scans them to pick a layout. Folders you already opened keep theirs.",Low,2,
            US(@"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell","FolderType","NotSpecified"));
        yield return T("BackgroundApps","Block Store apps from running in the background","Store apps may miss alarms, mail and messages. Windows 11 ignores this for some apps.",Mid,3,
            U(CV+@"\BackgroundAccessApplications","GlobalUserDisabled",1),U(CV+@"\Search","BackgroundAppGlobalToggle",0));
        yield return T("WindowedGames","Optimizations for windowed games","Lower delay in windowed and borderless games that use older DirectX.",Low,2,G("SwapEffectUpgradeEnable"));
        yield return T("VariableRefresh","Variable refresh rate for games","Needs a compatible display. Some screens flicker.",Low,0,G("VRROptimizeEnable"));
        yield return T("AutoHdr","Auto HDR","Needs an HDR display. This is a look, and can cost some performance.",Low,0,G("AutoHDREnable"));
        yield return T("Fullscreen","Turn off fullscreen optimizations","Can help a few older games and make others worse. Test with your own games.",Mid,0,
            U(@"System\GameConfigStore","GameDVR_FSEBehaviorMode",2),U(@"System\GameConfigStore","GameDVR_HonorUserFSEBehaviorMode",1),
            U(@"System\GameConfigStore","GameDVR_DXGIHonorFSEWindowsCompatible",1),U(@"System\GameConfigStore","GameDVR_EFSEFeatureFlags",0));
        yield return T("WallpaperQuality","Keep wallpaper at full quality","Uses a little more memory for a sharper wallpaper.",Low,1,U(Desk,"JPEGImportQuality",100));
        yield return T("InputPreload","Do not preload the touch keyboard and emoji panel","The emoji panel and touch keyboard open slower.",Mid,3,U(@"Software\Microsoft\input","IsInputAppPreloadEnabled",0));

        group="Taskbar";
        yield return T("ClockSeconds","Show seconds in the clock","Uses slightly more power.",Low,0,U(Adv,"ShowSecondsInSystemClock",1));
        yield return T("NeverCombine","Never combine taskbar buttons","Shows a label for each window.",Low,0,U(Adv,"TaskbarGlomLevel",2),U(Adv,"MMTaskbarGlomLevel",2));
        yield return T("SmallButtons","Small taskbar buttons","Only on Windows versions that have this option.",Low,0,U(Adv,"IconSizePreference",0));
        yield return T("OneTaskbar","Taskbar on the main display only","Hides the taskbar on other displays.",Low,0,U(Adv,"MMTaskbarEnabled",0));
        yield return T("TaskbarWhereOpen","Show buttons only where the window is open","For more than one display.",Low,0,U(Adv,"MMTaskbarMode",2));
        yield return T("TaskbarShare","No window sharing from the taskbar","Removes the Teams share button from previews.",Low,1,U(Adv,"TaskbarSn",0));
        yield return T("TaskbarBadges","Hide unread badges","Apps no longer show message counts on their buttons.",Low,3,U(Adv,"TaskbarBadges",0));
        yield return T("BellIcon","Hide the notification bell","Notifications still work. Open them with Win+N.",Low,0,U(Adv,"ShowNotificationIcon",0));
        yield return T("CopilotButtons","Hide Copilot and Recall buttons","Removes promoted buttons. Installed apps stay.",Low,1,U(Adv,"ShowCopilotButton",0),U(Adv,"CopilotPWAPin",0),U(Adv,"RecallPin",0));
        yield return T("ChatButton","Hide the Chat button","Only appears on older Windows 11 versions.",Low,1,U(Adv,"TaskbarMn",0));
        yield return T("LastActive","Click a group to open its last window","A click goes straight to the last window you used.",Low,0,U(Adv,"LastActiveClick",1));

        group="File Explorer";
        yield return T("OpenThisPc","Open to This PC","Explorer opens on your drives, not Home.",Low,2,U(Adv,"LaunchTo",1));
        yield return T("ClassicMenu","Classic right-click menu","Shows the full menu at once. Uses an unofficial setting that a Windows update may drop.",Mid,3,US(Clsid+@"{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32","",""));
        yield return T("HideHome","Hide Home in the side panel","Your files and favorites stay where they are.",Low,3,U(Clsid+"{f874310e-b6b7-47dc-bc84-b9e6b38f5903}","System.IsPinnedToNameSpaceTree",0));
        yield return T("HideGallery","Hide Gallery in the side panel","Your pictures stay where they are.",Low,2,U(Clsid+"{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}","System.IsPinnedToNameSpaceTree",0));
        yield return T("HideOneDrive","Hide OneDrive in the side panel","OneDrive keeps syncing. Your files stay.",Low,3,U(Clsid+"{018D5C66-4533-4307-9B53-224DE2ED1FE6}","System.IsPinnedToNameSpaceTree",0));
        yield return T("HomeRecommendations","Hide recommended files in Home","Your files stay.",Low,2,U(Exp,"ShowRecommendations",0));
        yield return T("DriveLetters","Show drive letters first","Shows (C:) before the drive name.",Low,0,U(Exp,"ShowDriveLettersFirst",4));
        yield return T("FullPath","Show the full path in the title","For tabs and the taskbar.",Low,0,U(Exp+@"\CabinetState","FullPath",1));
        yield return T("CompactRows","Compact spacing","Fits more files on screen.",Low,0,U(Adv,"UseCompactMode",1));
        yield return T("EmptyDrives","Show empty drives","Card readers and similar drives appear even without media.",Low,0,U(Adv,"HideDrivesWithNoMedia",0));
        yield return T("MergeWarnings","Warn when folders merge","Asks before combining two folders with the same name.",Low,2,U(Adv,"HideMergeConflicts",0));
        yield return T("StatusBar","Hide the status bar","Hides the item count at the bottom.",Low,0,U(Adv,"ShowStatusBar",0));
        yield return T("ItemCheckboxes","Hide item check boxes","Select files with the mouse or keyboard as usual.",Low,3,U(Adv,"AutoCheckSelect",0));
        yield return T("FolderSizeTips","No folder size in tooltips","Avoids reading folder contents on hover.",Low,2,U(Adv,"FolderContentsInfoTip",0));
        yield return T("ItemTips","No descriptions on hover","Hides the pop-up for files and desktop items.",Low,3,U(Adv,"ShowInfoTip",0));
        yield return T("PreviewHandlers","No file contents in the preview pane","The preview pane stays blank. Can avoid slow or broken previews.",Low,0,U(Adv,"ShowPreviewHandlers",0));
        yield return T("Thumbnails","Icons in place of thumbnails","Folders with many pictures open faster, but photos show no preview.",Mid,0,U(Adv,"IconsOnly",1));
        yield return T("TypeOverlay","No type icon on thumbnails","Hides the small app icon in the corner.",Low,3,U(Adv,"ShowTypeOverlay",0));
        yield return T("SeparateProcess","Open folders in a separate process","A crash in one window is less likely to close the taskbar. Uses more memory.",Low,0,U(Adv,"SeparateProcess",1));
        yield return T("RestoreFolders","Reopen folders at sign-in","Brings back the folders open when you signed out.",Low,0,U(Adv,"PersistBrowsers",1));
        yield return T("CompressedColor","Color compressed and encrypted files","Shows their names in blue or green.",Low,0,U(Adv,"ShowEncryptCompressedColor",1));
        yield return T("SharingWizard","Turn off the sharing wizard","Opens advanced sharing directly. For experienced users.",Mid,0,U(Adv,"SharingWizardOn",0));
        yield return T("TypeToSearch","Typing goes to the search box","In place of jumping to a matching file.",Low,0,U(Adv,"TypeAhead",1));
        yield return T("MenuBar","Always show menus","In older windows that still have a menu bar.",Low,0,U(Adv,"AlwaysShowMenus",1));
        yield return T("ExpandFolder","Follow the open folder in the side panel","The tree expands to where you are.",Low,0,U(Adv,"NavPaneExpandToCurrentFolder",1));
        yield return T("AllFolders","Show all folders in the side panel","Adds Control Panel, Recycle Bin and your profile.",Low,0,U(Adv,"NavPaneShowAllFolders",1));
        yield return T("CloudStates","Show sync status in the side panel","For OneDrive and similar folders.",Low,0,U(Adv,"NavPaneShowAllCloudStates",1));
        yield return T("Libraries","Show Libraries in the side panel","Documents, Music, Pictures and Videos collections.",Low,0,U(Clsid+"{031E4825-7B94-4dc3-B131-E946B44C8DD5}","System.IsPinnedToNameSpaceTree",1));
        yield return T("ProtectedFiles","Show protected system files","Deleting one of these can stop Windows from starting.",High,0,U(Adv,"ShowSuperHidden",1));

        group="Start and windows";
        yield return T("StartPins","More pins in Start","Gives pins more room than recommendations. Older Start design only.",Low,2,U(Adv,"Start_Layout",1));
        yield return T("StartAllList","All apps as a list","On the newer Start design.",Low,0,U(Start,"AllAppsViewMode",2));
        yield return T("StartNoAll","Hide the All section in Start","On the newer Start design. Search still finds every app.",Low,0,U(Start,"ShowAllAppsSection",0));
        yield return T("StartFrequent","Hide most used apps in Start","Apps stay installed.",Low,2,U(Start,"ShowFrequentList",0));
        yield return T("StartName","Hide your name in Start","Shows only the picture.",Low,0,U(Start,"HideUserInformation",1));
        yield return T("SnapFlyout","No Snap layouts on the maximize button","Win+Z still opens them.",Low,3,U(Adv,"EnableSnapAssistFlyout",0));
        yield return T("SnapBar","No Snap bar at the top of the screen","Dragging to the edges still snaps.",Low,3,U(Adv,"EnableSnapBar",0));
        yield return T("AltTab","Hide browser tabs in Alt+Tab","Alt+Tab shows windows only.",Low,1,U(Adv,"MultiTaskingAltTabFilter",3));
        yield return T("NoShake","Turn off shake to minimize","Shaking a title bar no longer minimizes other windows.",Low,1,U(Adv,"DisallowShaking",1));
        yield return T("AccentTitle","Accent color on title bars","Uses the color from Personalization.",Low,0,U(@"Software\Microsoft\Windows\DWM","ColorPrevalence",1));
        yield return T("AccentTaskbar","Accent color on Start and taskbar","Needs the dark Windows theme.",Low,0,U(CV+@"\Themes\Personalize","ColorPrevalence",1));

        group="Notifications and shortcuts";
        yield return T("NotifySounds","Silence notification sounds","Notifications still appear.",Low,3,U(Note,"NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND",0));
        yield return T("LockNotices","No notifications on the lock screen","Keeps message text private while locked.",Low,2,U(Note,"NOC_GLOBAL_SETTING_ALLOW_TOASTS_ABOVE_LOCK",0),U(CV+@"\PushNotifications","LockScreenToastEnabled",0));
        yield return T("LockCalls","No calls or reminders on the lock screen","You can miss alarms, reminders and calls.",Mid,0,U(Note,"NOC_GLOBAL_SETTING_ALLOW_CRITICAL_TOASTS_ABOVE_LOCK",0));
        yield return T("AllNotices","Turn off all notifications","You will miss messages, updates and security warnings.",High,0,U(CV+@"\PushNotifications","ToastEnabled",0));
        yield return T("StartupNotice","No notice when an app adds itself to startup","You no longer hear about new startup apps.",Mid,0,U(Note+@"\Windows.SystemToast.StartupApp","Enabled",0));
        yield return T("CapabilityNotice","No notice about app permissions","For camera, microphone and similar requests.",Mid,0,U(Note+@"\Windows.SystemToast.CapabilityAccess","Enabled",0));
        yield return T("SecurityNotice","Hide security and maintenance notices","You no longer see warnings when protection is off.",High,0,U(Note+@"\Windows.SystemToast.SecurityAndMaintenance","Enabled",0));
        yield return T("UsbNotice","No USB problem notices","Problems with USB devices stay silent.",Low,0,U(@"Software\Microsoft\Shell\USB","NotifyOnUsbErrors",0));
        yield return T("ClockNotice","No clock change notices","For daylight saving time.",Low,3,U(Desk,"DstNotification",0));
        yield return T("FilterKeys","No Filter Keys shortcut","Holding right Shift no longer asks.",Low,2,US(Access+@"\Keyboard Response","Flags","122"));
        yield return T("ToggleKeys","No Toggle Keys shortcut","Holding Num Lock no longer asks.",Low,2,US(Access+@"\ToggleKeys","Flags","58"));
        yield return T("NarratorKey","No Narrator shortcut","Win+Ctrl+Enter no longer starts the screen reader. Leave this if anyone needs it.",Mid,0,U(@"Software\Microsoft\Narrator\NoRoam","WinEnterLaunchEnabled",0));

        group="Privacy and search";
        yield return T("BingSearch","No web results in Start search","Search shows files, apps and settings. Windows may ignore this in some regions.",Low,1,U(CV+@"\Search","BingSearchEnabled",0),U(CV+@"\SearchSettings","IsWebSuggestionsEnabled",0));
        yield return T("StoreSearch","No Store suggestions in search","Search the Store app directly.",Low,1,U(CV+@"\SearchSettings","IsStoreSuggestionsEnabled",0));
        yield return T("CloudSearch","No online account content in search","Stops searching OneDrive, Outlook and work files from Start.",Low,3,U(CV+@"\SearchSettings","IsMSACloudSearchEnabled",0),U(CV+@"\SearchSettings","IsAADCloudSearchEnabled",0));
        yield return T("PromotedContent","Stop promoted content and silent installs","Blocks new suggested apps. Spotlight pictures may stop.",Mid,3,
            U(Cdm,"ContentDeliveryAllowed",0),U(Cdm,"SubscribedContentEnabled",0),U(Cdm,"PreInstalledAppsEverEnabled",0),U(Cdm,"FeatureManagementEnabled",0),U(Cdm,"SubscribedContent-353698Enabled",0));
        yield return T("LanguageList","Hide your language list from websites","Some sites may open in another language.",Low,2,U(@"Control Panel\International\User Profile","HttpAcceptLanguageOptOut",1));
        yield return T("TypingData","Do not send typing and handwriting data","Applies to improvement data sent to Microsoft.",Low,1,U(@"Software\Microsoft\Input\TIPC","Enabled",0));
        yield return T("TypingLearning","Do not learn from your typing","Clears nothing, but suggestions get less personal.",Low,2,U(@"Software\Microsoft\InputPersonalization","RestrictImplicitInkCollection",1),
            U(@"Software\Microsoft\InputPersonalization","RestrictImplicitTextCollection",1),U(@"Software\Microsoft\InputPersonalization\TrainedDataStore","HarvestContacts",0),U(@"Software\Microsoft\Personalization\Settings","AcceptedPrivacyPolicy",0));
        yield return T("OnlineSpeech","Turn off online speech recognition","Voice typing and some dictation stop working.",Mid,3,U(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy","HasAccepted",0));
        yield return T("Feedback","Never ask for feedback","Stops Windows feedback requests.",Low,1,U(@"Software\Microsoft\Siuf\Rules","NumberOfSIUFInPeriod",0),new TweakEdit(EditKind.User,@"Software\Microsoft\Siuf\Rules","PeriodInNanoSeconds",null));
        yield return T("LocationPrompts","No location requests from apps","Apps without permission are refused quietly.",Low,2,U(CV+@"\CapabilityAccessManager\ConsentStore\location","ShowGlobalPrompts",0));
        yield return T("NarratorOnline","No online services for Narrator","Picture descriptions stop. The screen reader still works.",Low,2,U(@"Software\Microsoft\Narrator\NoRoam","OnlineServicesEnabled",0),U(@"Software\Microsoft\Narrator\NoRoam","ScriptingEnabled",0));
        yield return T("ClipboardHistory","Turn off clipboard history","Win+V no longer lists past copies.",Low,3,U(@"Software\Microsoft\Clipboard","EnableClipboardHistory",0));

        group="System performance";
        yield return T("LastAccess","Do not record when files were last opened","Fewer small disk writes. Some backup tools use this date.",Low,2,M(Ctl+@"\FileSystem","NtfsDisableLastAccessUpdate",unchecked((int)0x80000001)));
        yield return T("Responsiveness","Give games and media more processor time","Reserves 10 percent for background work in place of 20. Gains are usually small.",Low,2,M(Games,"SystemResponsiveness",10));
        yield return T("GamePriority","Raise priority for games","Changes scheduling for games that register with Windows. Background work can slow down.",Mid,3,
            M(Games+@"\Tasks\Games","GPU Priority",8),M(Games+@"\Tasks\Games","Priority",6),MS(Games+@"\Tasks\Games","Scheduling Category","High"),MS(Games+@"\Tasks\Games","SFIO Priority","High"));
        yield return T("Foreground","Favor the window you are using","Short, variable time slices with a strong foreground boost.",Mid,3,M(Ctl+@"\PriorityControl","Win32PrioritySeparation",38));
        yield return T("GpuScheduling","Hardware-accelerated GPU scheduling","Needs a supported graphics card and driver. Helps some games and hurts others.",Mid,3,M(Ctl+@"\GraphicsDrivers","HwSchMode",2));
        yield return T("Overlays","Turn off multiplane overlays","Can fix flicker or black screens. Can raise video power use.",Mid,0,M(@"SOFTWARE\Microsoft\Windows\Dwm","OverlayTestMode",5),M(Ctl+@"\GraphicsDrivers","DisableOverlays",1));
        yield return T("PowerThrottling","Turn off power throttling","Background apps run at full speed. Laptops lose battery life.",Mid,3,M(Ctl+@"\Power\PowerThrottling","PowerThrottlingOff",1));
        yield return T("FastStartup","Turn off Fast Startup","Every shutdown is complete, which avoids driver problems. Starting takes longer.",Low,3,M(Ctl+@"\Session Manager\Power","HiberbootEnabled",0));
        yield return T("Hibernation","Turn off hibernation","Frees several GB. Removes Hibernate and Fast Startup. A laptop with an empty battery loses open work.",Mid,0,
            new TweakEdit(EditKind.Hibernate,"","","s:Off"),M(MCV+@"\Explorer\FlyoutMenuSettings","ShowHibernateOption",0));
        yield return T("SysMain","Turn off SysMain preloading","Less background disk use. Apps can open slower, most of all on hard drives.",Mid,0,Off("SysMain"));
        yield return T("Prefetch","Turn off prefetch","Windows and apps usually start slower. Rarely useful.",High,0,M(Ctl+@"\Session Manager\Memory Management\PrefetchParameters","EnablePrefetcher",0));
        yield return T("SearchIndex","Turn off search indexing","Less background work, but searches in Start, Explorer and Outlook are slower and can miss results.",High,0,Off("WSearch"));
        yield return T("ServiceGroups","Group Windows services together","Fewer processes and slightly less memory. One failing service can take others down with it.",High,0,M(Ctl,"SvcHostSplitThresholdInKB",0x7fffffff));
        yield return T("Maintenance","Turn off automatic maintenance","Stops scheduled drive optimization, scans and cleanup. Drives can get slower over time.",High,0,M(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance","MaintenanceDisabled",1));
        yield return T("DynamicTick","Turn off the dynamic timer tick","Changes how Windows starts. Raises power use, and gains are unproven.",High,0,new TweakEdit(EditKind.Boot,"","disabledynamictick","s:Yes"));
        yield return T("FastShutdown","Close hung services sooner at shutdown","Waits 2 seconds in place of 5. A slow service can lose unsaved data.",Mid,3,MS(Ctl,"WaitToKillServiceTimeout","2000"));
        yield return T("LongPaths","Allow long file paths","For apps that support paths over 260 characters.",Low,2,M(Ctl+@"\FileSystem","LongPathsEnabled",1));

        group="Telemetry and AI";
        yield return T("Telemetry","Send only required diagnostic data","Windows Pro cannot turn this off completely.",Low,1,M(Pol+@"\DataCollection","AllowTelemetry",1),M(Pol+@"\DataCollection","DoNotShowFeedbackNotifications",1));
        yield return T("TelemetryServices","Turn off the diagnostic data services","Some Microsoft support tools stop working.",Mid,2,Off("DiagTrack","dmwappushservice"));
        yield return T("TelemetryTasks","Turn off data collection tasks","Compatibility checks before a Windows upgrade can be less accurate.",Mid,2,
            Task(@"Application Experience\Microsoft Compatibility Appraiser"),Task(@"Application Experience\ProgramDataUpdater"),Task(@"Application Experience\MareBackup"),Task(@"Application Experience\StartupAppTask"),
            Task(@"Autochk\Proxy"),Task(@"Customer Experience Improvement Program\Consolidator"),Task(@"Customer Experience Improvement Program\UsbCeip"),Task(@"DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector"),
            Task(@"Feedback\Siuf\DmClient"),Task(@"Feedback\Siuf\DmClientOnScenarioDownload"));
        yield return T("AppTelemetry","Turn off app usage collection","Stops the application telemetry engine and inventory.",Low,2,M(Pol+@"\AppCompat","AITEnable",0),M(Pol+@"\AppCompat","DisableInventory",1));
        yield return T("ErrorReports","Turn off error reporting","Crash details are no longer sent, so problems are harder to diagnose.",Mid,3,[M(Pol+@"\Windows Error Reporting","Disabled",1),..Off("WerSvc"),Task(@"Windows Error Reporting\QueueReporting")]);
        yield return T("ActivityHistory","Turn off activity history","Windows stops storing and sending the apps and files you open.",Low,1,Policies(Pol+@"\System",0,"EnableActivityFeed","PublishUserActivities","UploadUserActivities"));
        yield return T("Recall","Turn off Recall and Click to Do","Stops screen snapshots. Windows deletes snapshots it already saved, and Undo cannot bring those back.",Mid,2,
            M(Pol+@"\WindowsAI","AllowRecallEnablement",0),M(Pol+@"\WindowsAI","DisableAIDataAnalysis",1),M(Pol+@"\WindowsAI","TurnOffSavingSnapshots",1),M(Pol+@"\WindowsAI","DisableClickToDo",1));
        yield return T("Copilot","Turn off Windows Copilot","For the older built-in Copilot. Remove the newer app under Apps.",Low,1,M(Pol+@"\WindowsCopilot","TurnOffWindowsCopilot",1));
        yield return T("Agents","Turn off AI agents in Windows","Blocks agent connectors, workspaces and the Settings agent.",Low,2,Policies(Pol+@"\WindowsAI",1,"DisableSettingsAgent","DisableAgentConnectors","DisableAgentWorkspaces","DisableRemoteAgentConnectors"));
        yield return T("AiModels","Block apps from built-in AI models","Apps that use on-device AI lose those features.",Mid,3,M(Pol+@"\AppPrivacy","LetAppsAccessGenerativeAI",2),M(Pol+@"\AppPrivacy","LetAppsAccessSystemAIModels",2),MS(MCV+@"\CapabilityAccessManager\ConsentStore\generativeAI","Value","Deny"),MS(MCV+@"\CapabilityAccessManager\ConsentStore\systemAIModels","Value","Deny"),M(MCV+@"\CapabilityAccessManager\ConsentStore\systemAIModels","RecordUsageData",0));
        yield return T("AiService","Turn off the Windows AI service","AI features in Windows and apps stop.",Mid,3,Off("WSAIFabricSvc"));
        yield return T("PaintAi","Turn off AI in Paint","Removes Cocreator, generative fill and erase, and background removal.",Low,2,Policies(MCV+@"\Policies\Paint",1,"DisableCocreator","DisableGenerativeFill","DisableGenerativeErase","DisableImageCreator","DisableRemoveBackground"));
        yield return T("NotepadAi","Turn off AI in Notepad","Removes rewrite and summarize.",Low,2,M(@"SOFTWARE\Policies\WindowsNotepad","DisableAIFeatures",1));

        group="Ads, Edge and other browsers";
        yield return T("ConsumerApps","Block suggested app installs","Stops Windows adding promoted apps, for all accounts. Windows Pro may ignore part of this.",Low,1,Policies(Pol+@"\CloudContent",1,"DisableWindowsConsumerFeatures","DisableConsumerAccountStateContent","DisableCloudOptimizedContent","DisableSoftLanding"));
        yield return T("WebRecommendations","No website recommendations in Start","Based on browsing history.",Low,1,M(Pol+@"\Explorer","HideRecommendedPersonalizedSites",1));
        yield return T("WebSearch","No web suggestions in search, all accounts","Search shows local results.",Low,2,M(Pol+@"\Explorer","DisableSearchBoxSuggestions",1));
        yield return T("Cortana","Turn off Cortana","Cortana is retired. This cleans up what is left.",Low,1,M(Pol+@"\Windows Search","AllowCortana",0));
        yield return T("Widgets","Turn off Widgets","Newer Windows versions block this change. Removing the Widgets app works there.",Low,0,M(@"SOFTWARE\Policies\Microsoft\Dsh","AllowNewsAndInterests",0));
        yield return T("GameBarPolicy","Turn off game recording for everyone","Game Bar can no longer record on this PC. Windows also turns recording off for each account, and Undo does not turn that back on.",Mid,0,M(Pol+@"\GameDVR","AllowGameDVR",0));
        yield return T("DeviceApps","No automatic device companion apps","Printers and keyboards no longer install their own app.",Low,2,M(Pol+@"\Device Metadata","PreventDeviceMetadataFromNetwork",1),M(MCV+@"\Device Installer","DisableCoInstallers",1));
        yield return T("StoreUpdates","Turn off automatic Store app updates","Apps miss security fixes until you update them yourself.",High,0,M(@"SOFTWARE\Policies\Microsoft\WindowsStore","AutoDownload",2));
        yield return T("OneDriveSync","Turn off OneDrive on this PC","OneDrive stops syncing for every account and leaves the side panel. Files kept only online become unreachable here.",High,0,M(Pol+@"\OneDrive","DisableFileSyncNGSC",1));
        yield return T("EdgeBackground","Stop Edge running in the background","Edge opens a little slower the first time.",Low,1,Policies(Edge,0,"StartupBoostEnabled","BackgroundModeEnabled"));
        yield return T("EdgeAds","Remove promotions in Edge","Hides shopping, rewards, offers and campaign prompts.",Low,1,[..Policies(Edge,0,"ShowRecommendationsEnabled","EdgeShoppingAssistantEnabled","ShowMicrosoftRewards","WalletDonationEnabled",
            "DefaultBrowserSettingsCampaignEnabled","SpotlightExperiencesAndRecommendationsEnabled","ShowAcrobatSubscriptionButton","MicrosoftEdgeInsiderPromotionEnabled","NewTabPageContentEnabled","WebWidgetAllowed","TabServicesEnabled","AlternateErrorPagesEnabled","EdgeCollectionsEnabled"),
            M(Edge,"HideFirstRunExperience",1),M(Edge,"NewTabPageHideDefaultTopSites",1)]);
        yield return T("EdgeData","Send less data from Edge","Turns off browsing data for personalization and feedback.",Low,2,[..Policies(Edge,0,"PersonalizationReportingEnabled","DiagnosticData","UserFeedbackAllowed","EdgeAssetDeliveryServiceEnabled"),M(Edge,"ConfigureDoNotTrack",1)]);
        yield return T("EdgeAi","Turn off AI in Edge","Removes the Copilot side panel and AI writing.",Low,2,[..Policies(Edge,0,"HubsSidebarEnabled","AIGenThemesEnabled","BuiltInAIAPIsEnabled","ComposeInlineEnabled","CopilotCDPPageContext","CopilotPageContext",
            "EdgeEntraCopilotPageContext","EdgeHistoryAISearchEnabled","Microsoft365CopilotChatIconEnabled","NewTabPageBingChatEnabled","ShareBrowsingHistoryWithCopilotSearchAllowed"),M(Edge,"GenAILocalFoundationalModelSettings",1)]);
        const string chrome=@"SOFTWARE\Policies\Google\Chrome";
        yield return T("ChromeAi","Turn off AI in Chrome","Chrome will say it is managed by your organization.",Low,2,[..Policies(chrome,1,"AIModeSettings","GeminiSettings","GenAILocalFoundationalModelSettings","SearchContentSharingSettings"),
            ..Policies(chrome,2,"CreateThemesSettings","DevToolsGenAiSettings","HelpMeWriteSettings","HistorySearchSettings","TabCompareSettings")]);
        const string brave=@"SOFTWARE\Policies\BraveSoftware\Brave";
        yield return T("Brave","Remove extras in Brave","Turns off Rewards, Wallet, VPN, Talk, News, Tor windows, AI chat and usage reports.",Low,3,[..Policies(brave,1,"BraveRewardsDisabled","BraveWalletDisabled","BraveVPNDisabled","BraveNewsDisabled","BraveTalkDisabled","TorDisabled"),
            ..Policies(brave,0,"BraveAIChatEnabled","BraveStatsPingEnabled","BraveP3AEnabled")]);

        group="Network";
        yield return T("NetworkThrottling","Turn off network throttling during media","Can help very fast connections. Can cause audio crackle.",Mid,0,M(Games,"NetworkThrottlingIndex",-1));
        yield return T("Nagle","Send small network packets at once","Can lower delay in a few older games that use TCP. Uses more bandwidth.",Mid,3,M(Svc+@"\Tcpip\Parameters\Interfaces\*","TcpAckFrequency",1),M(Svc+@"\Tcpip\Parameters\Interfaces\*","TCPNoDelay",1));
        yield return T("PreferIPv4","Prefer IPv4 over IPv6","IPv6 keeps working. Helps only when IPv6 is badly set up.",Mid,0,M(Svc+@"\Tcpip6\Parameters","DisabledComponents",32));
        yield return T("Teredo","Turn off Teredo","Some Xbox multiplayer and voice chat stop working.",Mid,0,MS(Pol+@"\TCPIP\v6Transition","Teredo_State","Disabled"));
        yield return T("PeerUpdates","Do not share updates with other PCs","Windows downloads updates only from Microsoft.",Low,1,M(Pol+@"\DeliveryOptimization","DODownloadMode",0));
        yield return T("StandbyNetwork","No network during sleep","Saves battery on newer laptops. Mail and updates wait until you wake it.",Low,3,M(@"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9","ACSettingIndex",0),M(@"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9","DCSettingIndex",0));
        yield return T("RemoteAssistance","Turn off Remote Assistance","Others can no longer be invited to help through this old tool.",Low,1,M(Ctl+@"\Remote Assistance","fAllowToGetHelp",0));
        yield return T("Location","Turn off location for the whole PC","Maps, weather, Find my device and automatic time zone stop working.",Mid,0,[M(Pol+@"\LocationAndSensors","DisableLocation",1),M(Pol+@"\LocationAndSensors","DisableWindowsLocationProvider",1),M(Pol+@"\LocationAndSensors","DisableLocationScripting",1),M(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Sensor\Overrides\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}","SensorPermissionState",0),..Off("lfsvc")]);
        yield return T("FindDevice","Turn off Find my device","You can no longer locate a lost laptop.",Mid,0,M(@"SOFTWARE\Policies\Microsoft\FindMyDevice","AllowFindMyDevice",0));
        yield return T("MapUpdates","No automatic map downloads","For offline maps.",Low,2,[M(@"SYSTEM\Maps","AutoUpdateEnabled",0),..Manual("MapsBroker"),Task(@"Maps\MapsUpdateTask")]);

        group="Windows services";
        yield return T("UnusedServices","Turn off rarely used services","Fax, retail demo, media sharing, Wallet, Insider and SMS routing.",Mid,2,Off("Fax","RetailDemo","WMPNetworkSvc","WalletService","wisvc","SmsRouter","MixedRealityOpenXRSvc"));
        yield return T("RemoteRegistry","Turn off remote registry","Other PCs can no longer read this registry. Usually already off.",Low,1,Off("RemoteRegistry"));
        yield return T("OfflineFiles","Turn off Offline Files","For company network shares.",Mid,3,Off("CscService"));
        yield return T("StorageService","Start the storage service on demand","It still starts when needed.",Low,3,Manual("StorSvc"));
        yield return T("CompatAssistant","Turn off the compatibility assistant","Windows no longer offers fixes for old programs.",Mid,3,Off("PcaSvc"));
        yield return T("PhoneServices","Turn off phone services","Phone Link calls and dial-up modems stop working.",Mid,3,Off("PhoneSvc","TapiSrv"));
        yield return T("Sensors","Turn off sensors","Automatic brightness and screen rotation stop.",Mid,0,Off("SensorDataService","SensrSvc"));
        yield return T("Payments","Turn off tap to pay","For NFC payments.",Low,3,Off("SEMgrSvc"));
        yield return T("ParentalControls","Turn off parental controls","Family Safety limits stop working on this PC.",High,0,Off("WpcMonSvc"));
        yield return T("XboxServices","Turn off Xbox services","Xbox app, Game Pass, cloud saves and Xbox sign-in in games stop working.",High,0,Off("XblAuthManager","XblGameSave","XboxNetApiSvc"));
        yield return T("RemoteDesktop","Turn off Remote Desktop","You can no longer connect to this PC. Enhanced Hyper-V sessions stop too.",High,0,Off("TermService","UmRdpService","SessionEnv"));
        yield return T("Printing","Turn off printing","Printers and Print to PDF stop working.",High,0,Off("Spooler"));
        yield return T("Biometrics","Turn off fingerprint and face sign-in","Make sure you know your PIN or password first.",High,0,Off("WbioSrvc"));
        yield return T("Vpn","Turn off VPN and hotspot services","Many VPNs, the mobile hotspot, WSL and some virtual machines lose network.",High,0,Off("RasAuto","RasMan","SharedAccess","icssvc"));
        yield return T("TouchInput","Turn off the text input service","Typing in Start, search and Store apps can stop working.",High,0,Off("TabletInputService","TextInputManagementService"));

        group="Sign-in and system";
        yield return T("LockScreen","Skip the lock screen picture","Goes straight to the password or PIN.",Low,3,M(Pol+@"\Personalization","NoLockScreen",1));
        yield return T("SignInBlur","No blur on the sign-in screen","Shows the background clearly.",Low,3,M(Pol+@"\System","DisableAcrylicBackgroundOnLogon",1));
        yield return T("VerboseStatus","Show detailed start and shutdown messages","Useful for finding what is slow.",Low,2,M(MCV+@"\Policies\System","VerboseStatus",1));
        yield return T("BlueScreen","Show details on blue screens","Useful for finding a faulty driver.",Low,2,M(Ctl+@"\CrashControl","DisplayParameters",1),M(Ctl+@"\CrashControl","DisableEmoticon",1));
        yield return T("StartupSound","No startup sound","Windows starts silently.",Low,2,M(MCV+@"\Authentication\LogonUI\BootAnimation","DisableStartupSound",1),M(MCV+@"\EditionOverrides","UserSetting_DisableStartupSound",1));
        yield return T("VendorSoftware","Block software built into the firmware","Some PC makers use this to reinstall their tools. Anti-theft software can stop working.",Mid,3,M(Ctl+@"\Session Manager","DisableWpbtExecution",1));
        yield return T("SettingsHome","Hide the Settings home page","Settings opens on System.",Low,3,MS(MCV+@"\Policies\Explorer","SettingsPageVisibility","hide:home"));
        yield return T("UtcClock","Keep the hardware clock in UTC","For PCs that also run Linux. The clock can be wrong until it syncs.",High,0,new TweakEdit(EditKind.Machine,Ctl+@"\TimeZoneInformation","RealTimeIsUniversal","q:1"));
        yield return T("LegacyBoot","Classic F8 start menu","Press F8 during startup for Safe Mode. Changes how Windows starts.",High,0,new TweakEdit(EditKind.Boot,"","bootmenupolicy","s:Legacy"));
        yield return T("ReservedStorage","Turn off reserved storage","Frees about 7 GB after the next big update. Updates can fail when the drive is full.",Mid,0,M(MCV+@"\ReserveManager","ShippedWithReserves",0));
        yield return T("ClassicSleep","Force classic sleep","Only for PCs whose firmware supports it. Others may not sleep or wake at all.",High,0,M(Ctl+@"\Power","PlatformAoAcOverride",0));

        group=ProtectionGroup;
        yield return T("NoAutoRestart","No automatic restart while signed in","Install updates and restart yourself.",Low,2,M(Update+@"\AU","NoAutoRebootWithLoggedOnUsers",1));
        yield return T("DelayUpdates","Delay updates","Feature updates wait 365 days and security updates 4 days.",Mid,3,M(Update,"DeferFeatureUpdates",1),M(Update,"DeferFeatureUpdatesPeriodInDays",365),M(Update,"DeferQualityUpdates",1),M(Update,"DeferQualityUpdatesPeriodInDays",4));
        yield return T("NoDriverUpdates","No drivers from Windows Update","You must install and update drivers yourself.",Mid,0,M(Update,"ExcludeWUDriversInQualityUpdate",1),M(MCV+@"\DriverSearching","SearchOrderConfig",0));
        yield return T("NoAutoUpdate","Turn off automatic updates","This PC stops getting security fixes until you check for them yourself.",High,0,M(Update+@"\AU","NoAutoUpdate",1));
        yield return T("NoUpdateService","Turn off the Windows Update service","No security fixes at all. The Store and driver search stop too. Windows may turn it back on.",High,0,Off("wuauserv","UsoSvc"));
        yield return T("NoSamples","Do not send file samples to Microsoft Defender","New threats can be recognized later.",Mid,3,M(Defender+@"\Spynet","SubmitSamplesConsent",2));
        yield return T("NoRealtime","Turn off Microsoft Defender real-time protection","Malware is no longer stopped as it runs. Turn off Tamper Protection yourself first, or Windows ignores this.",High,0,M(Defender+@"\Real-Time Protection","DisableRealtimeMonitoring",1),M(Defender+@"\Real-Time Protection","DisableBehaviorMonitoring",1));
        yield return T("NoSmartScreen","Turn off SmartScreen","Windows no longer warns about unknown or harmful downloads.",High,0,M(Pol+@"\System","EnableSmartScreen",0));
        yield return T("NoSmartAppControl","Turn off Smart App Control","Unknown apps can run. Windows can switch it off again after an Undo, and then only a reset brings it back.",High,0,M(Ctl+@"\CI\Policy","VerifiedAndReputablePolicyState",0));
        yield return T("NoMemoryIntegrity","Turn off memory integrity","Can raise frame rates on some processors. Harmful drivers get past Windows more easily, and some anti-cheat tools need it on.",High,0,M(Ctl+@"\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity","Enabled",0),M(Ctl+@"\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity","Locked",0),M(Ctl+@"\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity","WasEnabledBy",0));
        yield return T("NoVbs","Turn off virtualization-based security","Can raise frame rates. Removes protection for passwords in memory, and some games refuse to start.",High,0,M(Ctl+@"\DeviceGuard","EnableVirtualizationBasedSecurity",0),M(Ctl+@"\DeviceGuard","RequirePlatformSecurityFeatures",0),M(Ctl+@"\DeviceGuard","Locked",0));
        yield return T("NoAdminPrompt","Never ask before admin changes","Any program can change Windows without asking you.",High,0,M(MCV+@"\Policies\System","ConsentPromptBehaviorAdmin",0),M(MCV+@"\Policies\System","PromptOnSecureDesktop",0));
        yield return T("NoDeviceEncryption","No automatic BitLocker encryption","New drives stay unencrypted, so a thief can read them. Drives already encrypted stay encrypted.",High,0,M(Ctl+@"\BitLocker","PreventDeviceEncryption",1));
    }
    public static ImmutableArray<Tweak> Items { get; }=[..Build(),..Extras(),..Choices()];

    public static string[] Preset(GameProfile profile)
    {
        int level=profile switch { GameProfile.Light=>1,GameProfile.Medium=>2,GameProfile.Heavy=>3,_=>throw new ArgumentOutOfRangeException(nameof(profile)) };
        return [..Items.Where(t=>t.Level>0 && t.Level<=level).Select(t=>t.Key)];
    }

    // Listed next to Heavy, never ticked by the app. Each one gains something but costs a feature, comfort or protection, so the person decides.
    static readonly ImmutableDictionary<string,string> optional=new (string Topic,string[] Keys)[]
    {
        ("Speed",["NoMemoryIntegrity","NoVbs","PlanMinCpu","PlanBoost","PlanParking","NvidiaPower","NvidiaLatency","NvidiaSync","AmdPower","AmdSync","NetworkThrottling",
            "SysMain","SearchIndex","Hibernation","ServiceGroups","DynamicTick","Maintenance","ManualServices","ReservedStorage","AdobeServices"]),
        ("Privacy",["Location","FindDevice","SettingsSync","EdgeForms","EdgeSignIn","ClipboardPolicy","DefenderReports","AccessCamera","AccessMicrophone","AccessLocation","AccessCalendar","AccessEmail",
            "AccessMessages","AccessPhone","AccessRadios","AccessTrustedDevices","AccessNoticeAccess","AccessCellular","ConsentWebcam","ConsentMic","ConsentFiles","ConsentDocuments","ConsentPictures",
            "ConsentVideos","ConsentMusic","ConsentDownloads","ConsentCapture"]),
        ("Features you may not use",["OneDriveSync","NotificationCenter","EmptyStart","NoAllApps","Sensors","ConnectedDevices","SyncService","XboxServices","RemoteDesktop","Printing","Biometrics","SmartCards",
            "ParentalControls","Vpn","Teredo","NoIpv6","SpotVerifier","NoDriverUpdates","StoreUpdates","GameBarPolicy"])
    }.SelectMany(x=>x.Keys.Select(k=>(Key:k,x.Topic))).ToImmutableDictionary(x=>x.Key,x=>x.Topic);
    public static ImmutableDictionary<string,string> Optional(GameProfile profile)=>profile==GameProfile.Heavy ? optional : ImmutableDictionary<string,string>.Empty;
}
