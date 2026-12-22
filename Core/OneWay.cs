using System.Collections.Immutable;

namespace DaDebloater11;

// Things that cannot be undone from the app. Never in a preset, one at a time, each with its own confirmation.
// Packages are exact package names, or the part after the publisher when it starts with a dot.
public sealed record OneWayAction(string Key,string Title,string Detail,string Risk,bool Admin,ImmutableArray<string> Packages);

public static class OneWay
{
    static OneWayAction A(string key,string title,string detail,string risk,bool admin,params string[] packages)=>new(key,title,detail,risk,admin,[..packages]);
    const string Hp="AD2F1837.",SamsungA="SAMSUNGELECTRONICSCO.LTD.",SamsungB="SAMSUNGELECTRONICSCoLtd.";
    public static ImmutableArray<OneWayAction> Items { get; }=
    [
        A("EmptyBin","Empty the Recycle Bin","Deletes everything in it for good, on every drive.","Moderate",false),
        A("UserTemp","Delete your temporary files","Files in use stay. Close programs first, some keep unsaved work there.","Moderate",false),
        A("Thumbnails","Delete the thumbnail cache","Folders with pictures load slower once.","Low",false),
        A("CrashFiles","Delete crash files","Error dumps of programs in your account.","Low",false),
        A("FolderViews","Forget all folder views","Every folder goes back to the default layout.","Low",false),
        A("ClearPins","Clear your Start pins","Keeps a copy next to the original file. Sign out to finish.","Moderate",false),
        A("ClearTaskbar","Clear your taskbar pins","Removes every pinned app from the taskbar. Sign out to finish.","Moderate",false),
        A("TerminalDefault","Open Terminal with PowerShell 7","Needs PowerShell 7 and Windows Terminal. Keeps a copy of your Terminal settings.","Low",false),
        A("WindowsTemp","Delete Windows temporary files","Files in use stay.","Low",true),
        A("PrefetchFiles","Delete prefetch files","Programs start slower until Windows learns again. No speed gain.","Low",true),
        A("UpdateFiles","Delete downloaded update files","Windows downloads them again when needed.","Low",true),
        A("ErrorFiles","Delete Windows error reports","Problems from the past are harder to look up.","Low",true),
        A("OldComponents","Remove replaced Windows components","Takes several minutes.","Low",true),
        A("OldComponentsAll","Remove every replaced component","You can no longer uninstall updates that are installed now. Takes several minutes.","High",true),
        A("DiskCleanup","Run Disk Cleanup","Also removes the previous Windows version, so you cannot go back. Leaves your downloads and the Recycle Bin alone.","High",true),
        A("ReservedOff","Free reserved storage now","Updates can fail when the drive is full. Not possible while an update is pending.","Moderate",true),
        A("RestoreOn","Turn on System Restore","Protects the Windows drive, so you can go back after a problem.","Low",true),
        A("Decrypt","Decrypt the Windows drive","Turns off BitLocker. Anyone with the drive can read your files. Runs for hours in the background.","High",true),
        A("RemoveEdge","Remove Microsoft Edge","Deletes its profile, passwords and bookmarks on this PC. Links in some apps stop working and an update can bring it back. Install another browser first. Many Windows versions refuse this.","High",true),
        A("RemoveOneDrive","Remove OneDrive","Files kept only online stay online, but you cannot open them here. Check that syncing is finished first.","High",true),
        A("RemoveAi","Remove Windows AI components","Copilot, Recall and AI packages. Windows can refuse some, and an update can bring them back.","High",true,"Microsoft.Copilot","Microsoft.Windows.Ai.Copilot.Provider","MicrosoftWindows.Client.CoPilot","MicrosoftWindows.Client.CoreAI","MicrosoftWindows.Client.AIX","Microsoft.Windows.AIHub","Microsoft.WritingAssistant","Microsoft.Office.ActionsServer","aimgr"),
        A("RemoveXbox","Remove Xbox sign-in and overlays","Game Pass and many games can no longer sign in. Some AMD X3D processors need Game Bar for full speed.","High",true,"Microsoft.XboxIdentityProvider","Microsoft.Xbox.TCUI","Microsoft.XboxGameOverlay","Microsoft.XboxGamingOverlay","Microsoft.XboxSpeechToTextOverlay","Microsoft.Edge.GameAssist"),
        A("RemoveStore","Remove the Microsoft Store","Store apps stop updating and new ones cannot be installed. Hard to get back.","High",true,"Microsoft.WindowsStore"),
        A("RemoveTerminal","Remove Windows Terminal","The old console window stays.","Moderate",true,"Microsoft.WindowsTerminal"),
        A("RemoveExtras","Remove smaller Windows apps","Dev Home, Family, Paint 3D, Surface Hub and cross-device features. Family Safety limits stop.","High",true,"Microsoft.Windows.DevHome","MicrosoftCorporationII.MicrosoftFamily","Microsoft.MSPaint","Microsoft.SurfaceHub","MicrosoftWindows.CrossDevice","Microsoft.PCManager"),
        A("RemoveSponsored","Remove more sponsored apps","Games and trials some PCs come with, such as Asphalt 8, Cooking Fever and TuneIn.","Moderate",true,".ACGMediaPlayer",".ActiproSoftwareLLC",".Asphalt8Airborne",".CaesarsSlotsFreeCasino",".COOKINGFEVER",".CyberLinkMediaSuiteEssentials",".FarmVille2CountryEscape",".HiddenCity",".NYTCrossword",".OneCalendar",".PhototasticCollage",".PolarrPhotoEditorAcademicEdition",".RoyalRevolt",".LiveWallpaper",".SlingTV",".TuneInRadio",".Twitter",".TwitterUniversal",".YouTube",".Plex",".Viber",".XING",".Shazam",".Fitbit"),
        A("RemoveHp","Remove HP apps","Support, warranty, printer and firmware tools go too.","High",true,[..new[]{"HPAIExperienceCenter","HPConnectedMusic","HPConnectedPhotopoweredbySnapfish","HPDesktopSupportUtilities","HPEasyClean","HPFileViewer","HPJumpStarts","HPPCHardwareDiagnosticsWindows","HPPowerManager","HPPrinterControl","HPPrivacySettings","HPQuickDrop","HPQuickTouch","HPRegistration","HPSupportAssistant","HPSureShieldAI","HPSystemInformation","HPWelcome","HPWorkWell","myHP","OMENCommandCenter"}.Select(n=>Hp+n)]),
        A("RemoveDell","Remove Dell apps","Support, driver and warranty tools go too.","High",true,"DellInc.DellSupportAssistforPCs","DellInc.DellDigitalDelivery","DellInc.DellMobileConnect"),
        A("RemoveLenovo","Remove Lenovo apps","Vantage controls battery limits, fan modes and firmware updates.","High",true,"E046963F.LenovoCompanion","LenovoCompanyLimited.LenovoVantageService","E0469640.SmartAppearance"),
        A("RemoveAsus","Remove ASUS apps","MyASUS controls battery limits and fan modes.","High",true,"B9ECED6F.ASUSPCAssistant","B9ECED6F.Glidex","B9ECED6F.ScreenPadMaster"),
        A("RemoveAcer","Remove Acer apps","Support and registration tools.","High",true,"AcerIncorporated.AcerCareCenterS","AcerIncorporated.AcerRegistration"),
        A("RemoveMsi","Remove MSI apps","MSI Center controls fans and lights.","High",true,"9426MICRO-STARINTERNATION.MSICenter","9426MICRO-STARINTERNATION.BusinessCenter"),
        A("RemoveSamsung","Remove Samsung apps","Notes, gallery and device tools. Sync notes first.","High",true,[..new[]{"PCGallery","SamsungStudio","SamsungScreenRecording","Bixby","SamsungWelcome","SmartThingsWindows","PENUP"}.Select(n=>SamsungA+n),..new[]{"SamsungQuickShare","SamsungFlux","SamsungNotes","MultiControl","SecondScreen"}.Select(n=>SamsungB+n)]),
        A("RemoveLg","Remove LG apps","The LG monitor app.","High",true,"LGElectronics.LGMonitorApp"),
        A("OldTools","Remove old optional tools","Steps Recorder, Quick Assist, WordPad, PowerShell ISE, Internet Explorer mode and the old Media Player. Add them back under Optional features if Windows still offers them.","Moderate",true),
        A("OldNotepad","Remove the classic Notepad","The Store version stays, if you have it.","Moderate",true),
        A("RemoveSsh","Remove the OpenSSH client and server","Developer tools that use SSH stop. Add it back under Optional features.","Moderate",true)
    ];

    public static bool Takes(OneWayAction action,string package) => action.Packages.Any(p=>p[0]=='.' ? package.EndsWith(p,StringComparison.OrdinalIgnoreCase) : package.Equals(p,StringComparison.OrdinalIgnoreCase));
}
