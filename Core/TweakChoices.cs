namespace DaDebloater11;

// Options with several choices. Tweaks that share a value cannot be on together.
public static partial class TweakCatalog
{
    static IEnumerable<Tweak> Choices()
    {
        string group="";
        Tweak T(string key,string title,string detail,string risk,int level,params TweakEdit[] edits)=>new(key,group,title,detail,risk,level,[..edits]);
        const string UX=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",intl=@"Control Panel\International",mouse=@"Control Panel\Mouse",policies=MCV+@"\Policies\Explorer",
            sense=CV+@"\StorageSense\Parameters\StoragePolicy",slides=@"Control Panel\Personalization\Desktop Slideshow",view=@"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell\{5C4F28B5-F869-4E84-8E60-F11DB97C5CC7}";

        group="Taskbar";
        foreach(var (key,side,value) in new[]{("Top","top",1),("Left","left side",0),("Right","right side",2)})
            yield return T("Taskbar"+key,$"Taskbar on the {side}","Needs a Windows 11 version from late 2026.",Low,0,U(Adv,"TaskbarLocation",value));
        yield return T("TaskbarThin","Smaller taskbar","Needs a Windows 11 version from late 2026.",Low,0,U(Adv,"TaskbarSize",1));
        yield return T("TaskbarHide","Hide the taskbar until you need it","Move the pointer to the edge to see it.",Low,0,UB(Exp+@"\StuckRects3","Settings",8,1,true));
        yield return T("TaskbarOpaque","Solid taskbar","Some Windows versions ignore it.",Low,0,U(Adv,"TaskbarAcrylicOpacity",255));
        yield return T("ButtonsNeverSmall","Always use normal taskbar buttons","They no longer shrink when the taskbar is full.",Low,0,U(Adv,"IconSizePreference",1));
        const string tray=@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\TrayNotify";
        yield return T("TrayShowAll","Show every tray icon","For the icons Windows knows today. New ones start hidden.",Low,0,U(tray,"SystemTrayChevronVisibility",0),U(TrayIcons,"IsPromoted",1));
        yield return T("TrayHideAll","Hide every tray icon","They move behind the arrow.",Low,0,U(tray,"SystemTrayChevronVisibility",1),U(TrayIcons,"IsPromoted",0));
        const string search=@"Software\Microsoft\Windows\CurrentVersion\Search";
        yield return T("SearchBox","Search box on the taskbar","The wide box with text.",Low,0,U(search,"SearchboxTaskbarMode",2));
        yield return T("SearchLabel","Search icon with a label","Smaller than the box.",Low,0,U(search,"SearchboxTaskbarMode",3));
        foreach(var ms in new[]{1,10,50,200})
            yield return T("Hover"+ms,$"Hover previews after {ms} ms",ms<50 ? "Previews can pop up while you pass over them." : "For tooltips and taskbar previews.",Low,0,US(mouse,"MouseHoverTime",ms.ToString(System.Globalization.CultureInfo.InvariantCulture)),U(Adv,"ExtendedUIHoverTime",ms));

        group="File Explorer";
        yield return T("OpenHome","Open to Home","Explorer opens on recent and pinned files.",Low,0,U(Adv,"LaunchTo",2));
        yield return T("OwnWindow","Open each folder in its own window","Many windows can pile up.",Low,0,UB(Exp+@"\CabinetState","Settings",4,32,true));
        yield return T("BinInPanel","Recycle Bin in the side panel","Adds it to the list.",Low,0,U(Clsid+"{645FF040-5081-101B-9F08-00AA002F954E}","System.IsPinnedToNameSpaceTree",1));
        yield return T("NotepadStatus","No status bar in classic Notepad","The Store app has its own setting.",Low,0,U(@"Software\Microsoft\Notepad","StatusBar",0));
        foreach(var (key,title,mode,logical,size) in new[]{("Huge","extra large icons",1,3,256),("Large","large icons",1,3,96),("Medium","medium icons",1,3,48),("Small","small icons",1,3,16),
            ("List","a list",3,4,16),("Details","details",4,1,16),("Tiles","tiles",6,2,48),("Content","content",8,5,32)})
            yield return T("View"+key,$"Show new folders as {title}","Folders you already opened keep their view. \"Forget all folder views\" below clears those.",Low,0,U(view,"Mode",mode),U(view,"LogicalViewMode",logical),U(view,"IconSize",size));

        group="Wallpaper";
        foreach(var (key,title,style,tile) in new[]{("Fill","Fill the screen","10","0"),("Fit","Fit inside the screen","6","0"),("Stretch","Stretch to the screen","2","0"),("Tile","Repeat as tiles","0","1"),("Center","Center without scaling","0","0"),("Span","Span all displays","22","0")})
            yield return T("Wallpaper"+key,title,"How the wallpaper is placed. Sign out to see it.",Low,0,US(Desk,"WallpaperStyle",style),US(Desk,"TileWallpaper",tile));
        foreach(var (key,title,time) in new[]{("Minute","every minute",60000),("TenMinutes","every 10 minutes",600000),("Hour","every hour",3600000),("SixHours","every 6 hours",21600000),("Day","every day",86400000)})
            yield return T("Slides"+key,$"Change the slideshow picture {title}","Needs a desktop slideshow.",Low,0,U(slides,"Interval",time));
        yield return T("SlidesShuffle","Shuffle the slideshow","Needs a desktop slideshow.",Low,0,U(slides,"Shuffle",1));

        group="Start and windows";
        yield return T("StartMoreTips","More recommendations in Start","Fewer pins.",Low,0,U(Start,"Start_Layout",2));
        foreach(var (key,title,value) in new[]{("SignOut","Sign out",1),("Sleep","Sleep",16),("Switch","Switch user",256)})
            yield return T("AltF4"+key,$"Alt+F4 on the desktop offers {title} first","In place of Shut down.",Low,0,U(Adv,"Start_PowerButtonAction",value));

        group="Notifications and shortcuts";
        foreach(var (key,title,seconds) in new[]{("7","7 seconds",7),("30","30 seconds",30),("60","1 minute",60),("300","5 minutes",300)})
            yield return T("Notice"+key,$"Keep notifications on screen for {title}","More time to read them.",Low,0,U(Access,"MessageDuration",seconds));
        yield return T("NearbyMine","Nearby sharing with your own devices only","Uses Bluetooth and Wi-Fi.",Low,0,U(CV+@"\CDP","NearShareChannelUserAuthzPolicy",1),U(CV+@"\CDP\SettingsPage","NearShareChannelUserAuthzPolicy",1),U(CV+@"\CDP","CdpSessionUserAuthzPolicy",1));
        yield return T("NearbyEveryone","Nearby sharing with everyone","Anyone close by can offer you files.",Mid,0,U(CV+@"\CDP","NearShareChannelUserAuthzPolicy",2),U(CV+@"\CDP\SettingsPage","NearShareChannelUserAuthzPolicy",2),U(CV+@"\CDP","CdpSessionUserAuthzPolicy",2));
        yield return T("ClipboardOn","Turn on clipboard history","Win+V lists past copies, passwords too.",Low,0,U(@"Software\Microsoft\Clipboard","EnableClipboardHistory",1));
        yield return T("RdpConsent","Skip the first remote desktop warning","For your account.",Mid,0,U(@"Software\Microsoft\Terminal Server Client","RdpLaunchConsentAccepted",1));

        group="Storage Sense";
        yield return T("SenseTemp","Storage Sense keeps temporary files","It no longer deletes them.",Low,0,U(sense,"04",0));
        foreach(var (key,title,days) in new[]{("Daily","every day",1),("Weekly","every week",7),("Monthly","every month",30)})
            yield return T("Sense"+key,$"Run Storage Sense {title}","Only when Storage Sense is on.",Low,0,U(sense,"2048",days));
        yield return T("SenseBinNever","Storage Sense never empties the Recycle Bin","Deleted files stay until you empty it.",Low,0,U(sense,"08",0),U(sense,"256",0));
        foreach(var days in new[]{1,14,30,60})
        {
            var age=days==1 ? "1 day" : days+" days";
            yield return T("SenseBin"+days,$"Storage Sense empties the Recycle Bin after {age}","Those files cannot be restored.",Mid,0,U(sense,"08",1),U(sense,"256",days));
            yield return T("SenseDownloads"+days,$"Storage Sense deletes unopened downloads after {age}","Files in Downloads disappear for good. Undo does not bring them back.",High,0,U(sense,"32",1),U(sense,"512",days));
        }

        group="Date and region";
        foreach(var (key,day,value) in new[]{("Tuesday","Tuesday","1"),("Wednesday","Wednesday","2"),("Thursday","Thursday","3"),("Friday","Friday","4"),("Saturday","Saturday","5"),("Sunday","Sunday","6")})
            yield return T(key,$"Weeks start on {day}","In the calendar and apps that follow Windows.",Low,0,US(intl,"iFirstDayOfWeek",value));
        yield return T("UsUnits","US units","In apps that follow Windows.",Low,0,US(intl,"iMeasure","1"));
        yield return T("DecimalComma","Comma as decimal sign","Spreadsheets saved with points can be read wrongly.",Mid,0,US(intl,"sDecimal",","),US(intl,"sMonDecimalSep",","),US(intl,"sThousand","."),US(intl,"sMonThousandSep","."));
        yield return T("DecimalApostrophe","Apostrophe as decimal sign","Few programs expect this.",Mid,0,US(intl,"sDecimal","'"),US(intl,"sMonDecimalSep","'"));
        yield return T("ListComma","Comma between list items","Used in CSV files.",Mid,0,US(intl,"sList",","));
        yield return T("ListSemicolon","Semicolon between list items","Used in CSV files.",Mid,0,US(intl,"sList",";"));

        group="Visual effects";
        yield return T("BestAppearance","Mark visual effects as best appearance","Windows shows every effect.",Low,0,U(Exp+@"\VisualEffects","VisualFXSetting",1));
        yield return T("BestSpeed","Mark visual effects as best performance","Use it with the options above.",Low,0,U(Exp+@"\VisualEffects","VisualFXSetting",2));

        group="Performance";
        TweakEdit Flag(string name)=>new(EditKind.Graphics,@"Software\Microsoft\DirectX\UserGpuPreferences",name,"s:0");
        foreach(var tweak in Build().Where(t=>t.Key is "WindowedGames" or "VariableRefresh" or "AutoHdr"))
            yield return new(tweak.Key+"Off",tweak.Group,"Turn off: "+char.ToLowerInvariant(tweak.Title[0])+tweak.Title[1..],"For games that flicker or look wrong with it.",Low,0,[..tweak.Edits.Select(e=>Flag(e.Name))]);
        yield return T("GameBarLinks","No pop-up when a game asks for Game Bar","Stops the \"get an app\" message after you remove Game Bar.",Low,3,
            [..new[]{"ms-gamebar","ms-gamebarservices"}.SelectMany(x=>new[]{US(@"Software\Classes\"+x,"","URL:"+x),US(@"Software\Classes\"+x,"URL Protocol",""),US(@"Software\Classes\"+x,"NoOpenWith",""),US(@"Software\Classes\"+x+@"\shell\open\command","",@"%SystemRoot%\System32\systray.exe")})]);

        group="Privacy and search";
        yield return T("TextPrediction","No word suggestions while typing","For the physical keyboard.",Low,3,U(@"Software\Microsoft\Input\Settings","EnableHwkbTextPrediction",0),U(@"Software\Microsoft\Input\Settings","MultilingualEnabled",0));
        yield return T("MediaPlayerData","Old Media Player sends no usage data","The newer app has its own setting.",Low,1,U(@"Software\Microsoft\MediaPlayer\Preferences","UsageTracking",0));

        group="System performance";
        yield return T("GpuSchedulingOff","Turn off hardware-accelerated GPU scheduling","Can fix stutter with some drivers.",Mid,0,M(Ctl+@"\GraphicsDrivers","HwSchMode",1));
        yield return T("BackgroundFirst","Favor background services","For PCs used as a server. Games and apps feel slower.",Mid,0,M(Ctl+@"\PriorityControl","Win32PrioritySeparation",24));
        yield return T("IconCacheLarge","Largest icon cache","Uses a little more disk space.",Low,0,MS(MCV+@"\Explorer","MaxCachedIcons","8192"));
        yield return T("ColorManagementOn","Automatic color management on every display","More accurate colors. Can cost a little speed in games.",Low,0,M(Monitors,"AutoColorManagementEnabled",1));
        yield return T("ColorManagementOff","No automatic color management","Colors can look stronger than intended.",Low,0,M(Monitors,"AutoColorManagementEnabled",0));

        group="Telemetry and AI";
        yield return T("CopilotKey","The Copilot key does nothing","For keyboards that have one.",Low,2,MS(MCV+@"\Explorer\CopilotKey","SetCopilotHardwareKey",""));
        yield return T("DiagnosticLimits","Limit diagnostic logs and online settings","Windows no longer fetches diagnostic settings from Microsoft.",Low,2,M(Pol+@"\DataCollection","DisableOneSettingsDownloads",1),M(Pol+@"\DataCollection","LimitDiagnosticLogCollection",1),M(Pol+@"\DataCollection","LimitDumpCollection",1),M(Pol+@"\DataCollection","DisableEnterpriseAuthProxy",1));
        yield return T("ClipboardPolicy","Turn off clipboard history for everyone","Win+V stops for all accounts.",Mid,0,M(Pol+@"\System","AllowClipboardHistory",0));
        yield return T("OldWebSearch","No web search in older search","For older Windows versions.",Low,1,M(Pol+@"\Windows Search","DisableWebSearch",1),M(Pol+@"\Windows Search","ConnectedSearchUseWeb",0));
        yield return T("SettingsTips","No online tips in Settings","Settings no longer loads help from the web.",Low,1,M(policies,"AllowOnlineTips",0));
        yield return T("MediaDrm","No internet access for old media rights","Old protected music and video files stop playing.",Low,0,M(@"SOFTWARE\Policies\Microsoft\WMDRM","DisableOnline",1));

        group="Ads, Edge and other browsers";
        yield return T("TaskbarLock","Lock the taskbar position and size","Stops changes in Settings. Newest Windows versions only.",Low,0,M(Pol+@"\Explorer","DisableTaskbarPosition",1),M(Pol+@"\Explorer","DisableTaskbarSize",1));
        yield return T("EdgeSearch","Edge sends less while you type","No suggestions, page guesses or preloading. Pages can open slower.",Low,2,[..Policies(Edge,0,"SearchSuggestEnabled","LocalProvidersEnabled","AddressBarMicrosoftSearchInBingProviderEnabled","ResolveNavigationErrorsUseWebService","PaymentMethodQueryEnabled"),M(Edge,"NetworkPredictionOptions",2)]);
        yield return T("EdgeForms","Edge saves no passwords, cards or addresses","Saved ones stay but are not filled in.",Mid,0,Policies(Edge,0,"PasswordManagerEnabled","AutofillCreditCardEnabled","AutofillAddressEnabled"));
        yield return T("EdgeSignIn","No sign-in and sync in Edge","Favorites and passwords stay on this PC.",Mid,0,M(Edge,"BrowserSignin",0),M(Edge,"SyncDisabled",1));
        yield return T("EdgeCast","No casting from Edge","Edge stops looking for TVs on your network.",Low,3,M(Edge,"EnableMediaRouter",0));
        yield return T("EdgeTypos","No mistyped address warning in Edge","This warning protects against fake sites.",High,0,M(Edge,"TyposquattingCheckerEnabled",0));
        yield return T("StoreSuggest","Suggest Store versions of apps","Windows tells you when the Store has the app.",Low,0,MS(MCV+@"\Explorer","AicEnabled","Recommendations"));
        yield return T("StoreWarn","Warn before installing from outside the Store","You can still continue.",Low,0,MS(MCV+@"\Explorer","AicEnabled","PreferStore"));
        yield return T("StoreOnly","Install apps from the Store only","Installers from the web are blocked, also for this app's downloads.",Mid,0,MS(MCV+@"\Explorer","AicEnabled","StoreOnly"));

        group="Windows services";
        yield return T("BusinessServices","Turn off services for business and developers","App-V, UE-V, kiosk mode, keyboard filter, routing, SSH keys and shared PC mode.",Mid,3,Off("AppVClient","UevAgentService","AssignedAccessManagerSvc","MsKeyboardFilter","DialogBlockingService","RemoteAccess","NetTcpPortSharing","ssh-agent","shpamsvc","AJRouter"));
        yield return T("ManualServices","Start more services only when needed","Inventory, notifications, app setup, app permissions and Edge updates. Notifications can arrive late. Little speed gain.",Mid,0,Manual("InventorySvc","WpnService","camsvc","edgeupdate","AppXSvc","StateRepository"));
        yield return T("UpdateHealth","Turn off the update health service","Microsoft can no longer repair Windows Update by itself.",Mid,0,Off("uhssvc"));
        yield return T("SystemGuard","Turn off the System Guard monitor","A security check. Windows can refuse the change.",High,0,Off("SgrmBroker"));

        group="Optional Windows features";
        yield return T("Nfs","Turn on NFS network drives","For Linux and NAS shares.",Low,0,Feature("ServicesForNFS-ClientOnly",true),Feature("ClientForNFS-Infrastructure",true),Feature("NFS-Administration",true));
        yield return T("LegacyMedia","Turn on DirectPlay and old components","For games from before 2005.",Low,0,Feature("LegacyComponents",true),Feature("DirectPlay",true));

        group="Folders in File Explorer";
        foreach(var tweak in Extras().Where(t=>t.Key.StartsWith("ThisPc",StringComparison.Ordinal)))
            yield return T(tweak.Key+"Hide",tweak.Title.Replace("Show ","Hide ",StringComparison.Ordinal),"The folder and its files stay.",Low,0,M(tweak.Edits[0].Path,"HiddenByDefault",1));
        yield return T("ShortcutArrow","No arrow on shortcuts","Shortcuts look like the real file. Sign out to see it.",Mid,0,MS(MCV+@"\Explorer\Shell Icons","29",@"%SystemRoot%\System32\shell32.dll,-50"));

        group="Sign-in and system";
        yield return T("NumLockSignIn","Num Lock on at the sign-in screen","For PINs and passwords.",Low,0,new TweakEdit(EditKind.SignIn,@".DEFAULT\Control Panel\Keyboard","InitialKeyboardIndicators","s:2"));
        yield return T("AutoRun","No AutoRun on any drive","Blocks programs that start from USB drives and discs.",Low,2,M(policies,"NoDriveTypeAutoRun",255));
        yield return T("NoTimeSync","Do not sync the clock","The clock drifts. Sign-in and secure sites fail when it is far off.",High,0,[MS(Svc+@"\W32Time\Parameters","Type","NoSync"),..Off("W32Time")]);
        yield return T("HibernateOption","Hibernate in the power menu","Hibernation must be on.",Low,0,M(MCV+@"\Explorer\FlyoutMenuSettings","ShowHibernateOption",1));
        yield return T("RegistryBackup","Back up the registry regularly","Windows keeps a copy in System32\\config\\RegBack.",Low,1,M(Ctl+@"\Session Manager\Configuration Manager","EnablePeriodicBackup",1));
        const string shell=@"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell";
        yield return T("ScriptSigned","PowerShell runs signed scripts only","Your own scripts need a signature too.",Low,0,MS(shell,"ExecutionPolicy","AllSigned"));
        yield return T("ScriptUnrestricted","PowerShell runs all scripts with a warning","Downloaded scripts ask first.",High,0,MS(shell,"ExecutionPolicy","Unrestricted"));
        yield return T("ScriptBypass","PowerShell runs all scripts without asking","Any script can run unseen.",High,0,MS(shell,"ExecutionPolicy","Bypass"));

        group=ProtectionGroup;
        yield return T("PauseUpdates","Pause all updates until 2051","No security fixes arrive while this is on.",High,0,[..new[]{"PauseUpdatesStartTime","PauseFeatureUpdatesStartTime","PauseQualityUpdatesStartTime"}.Select(n=>MS(UX,n,"2025-01-01T00:00:00Z")),
            ..new[]{"PauseUpdatesExpiryTime","PauseFeatureUpdatesEndTime","PauseQualityUpdatesEndTime"}.Select(n=>MS(UX,n,"2051-12-31T00:00:00Z"))]);
        yield return T("PromptPassword","Ask for a password before admin changes","Stronger than a simple Yes.",Low,0,M(MCV+@"\Policies\System","ConsentPromptBehaviorAdmin",1),M(MCV+@"\Policies\System","PromptOnSecureDesktop",1));
        yield return T("MemoryIntegrity","Turn on memory integrity","Stops harmful drivers. Old drivers can stop working and some games run slower.",Mid,0,M(Ctl+@"\DeviceGuard","EnableVirtualizationBasedSecurity",1),M(Ctl+@"\DeviceGuard","RequirePlatformSecurityFeatures",1),
            M(Ctl+@"\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity","Enabled",1),M(Ctl+@"\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity","WasEnabledBy",2));
    }
}
