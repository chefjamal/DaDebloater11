# Compared with other debloat tools

Reviewed on 22 December 2026 for version 0.40. For Win11Debloat, WinUtil, Winhance and Sparkle we read the public source code. O&O ShutUp10++ is closed source, so that column rests on its published feature list. No code was copied and none of the tools was run.

Risk describes what you could lose, not how likely an error is.

- **Low** · cosmetic or promotional. Undo restores it.
- **Moderate** · you may miss a reminder, feature or local data.
- **Higher** · may remove something you use every day.
- **High** · can weaken security, break Windows features or be hard to reverse. Never ticked by a preset, and confirmed separately.

## Added in 0.40

Every setting is for the current user only, saves the original value and has Undo.

| Setting | Risk | Light | Medium | Heavy | Also in |
|---|---|:-:|:-:|:-:|---|
| Lock screen fun facts | Low | ✓ | ✓ | ✓ | Win11Debloat, Winhance |
| Tips in Settings | Low | ✓ | ✓ | ✓ | Win11Debloat |
| Finish setting up your device | Low | ✓ | ✓ | ✓ | Win11Debloat, Winhance |
| Suggested notifications | Low | ✓ | ✓ | ✓ | Win11Debloat |
| Suggested apps when sharing | Low | ✓ | ✓ | ✓ | Win11Debloat, Winhance |
| Phone and PC suggestions | Low | | ✓ | ✓ | Win11Debloat |
| Search highlights | Low | | ✓ | ✓ | Winhance |
| Ask Copilot on the taskbar | Low | | ✓ | ✓ | Win11Debloat, Winhance |
| Office files in Explorer | Low | | | ✓ | Winhance |
| Snap suggestions | Low | | | ✓ | Win11Debloat, Winhance |
| Phone Link panel in Start | Low | | | ✓ | Win11Debloat |
| Preload File Explorer | Low | | | ✓ | Win11Debloat, Winhance |
| Taskbar animations | Low | | | ✓ | WinUtil, Winhance |
| Learn about this picture icon | Low | | | ✓ | Win11Debloat |
| Account notices in Start | Moderate | | | ✓ | Win11Debloat, Winhance |
| Account notices in Settings | Moderate | | | | Win11Debloat, Winhance |
| Windows Backup reminders | Moderate | | | | Win11Debloat |
| Controller button opens Game Bar | Low | | | ✓ | Win11Debloat, Winhance |

Account notices in Settings and Windows Backup reminders are never preselected, because they can hide a warning. Choose them yourself.

| Optional app | Risk | From |
|---|---|---|
| 3D Builder, Cortana, MSN Food & Drink, MSN Health & Fitness, MSN Sports, MSN Travel, Mixed Reality Portal, Bubble Witch 3 Saga | Low | Light |
| Translator, Microsoft PC Manager, Sway, Skype, Windows Maps, Network Speed Test, Mobile Plans, Print 3D | Moderate | Medium |
| Microsoft Lens, Microsoft Wallet, Paint 3D, Dev Home, Edge Game Assist | Moderate | Medium |
| Power BI, Mail and Calendar, Microsoft Bing search, Xbox Console Companion, old Phone app, Microsoft Family | Higher | Heavy |

Family names and Store IDs were checked against Microsoft's Store catalog. Discontinued apps may not be available to reinstall. Apps stay installed until you uncheck them.

## All tweaks

583 options on the **All tweaks** page. Every one saves the original and has Undo. The preset column shows the lightest preset that selects it there. 327 of them change the whole PC and need administrator rights. Those are locked in the public preview. Options that set the same value, such as two DNS providers, replace each other.

### Ads, Edge and other browsers

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Block suggested app installs | Low | Light | Stops Windows adding promoted apps, for all accounts. Windows Pro may ignore part of this. |
| No website recommendations in Start | Low | Light | Based on browsing history. |
| No web suggestions in search, all accounts | Low | Medium | Search shows local results. |
| Turn off Cortana | Low | Light | Cortana is retired. This cleans up what is left. |
| Turn off Widgets | Low |  | Newer Windows versions block this change. Removing the Widgets app works there. |
| Turn off game recording for everyone | Moderate | Heavy | Game Bar can no longer record on this PC. Windows also turns recording off for each account, and Undo does not turn that back on. |
| No automatic device companion apps | Low | Medium | Printers and keyboards no longer install their own app. |
| Turn off automatic Store app updates | High |  | Apps miss security fixes until you update them yourself. |
| Turn off OneDrive on this PC | High |  | OneDrive stops syncing for every account and leaves the side panel. Files kept only online become unreachable here. |
| Stop Edge running in the background | Low | Light | Edge opens a little slower the first time. |
| Remove promotions in Edge | Low | Light | Hides shopping, rewards, offers and campaign prompts. |
| Send less data from Edge | Low | Medium | Turns off browsing data for personalization and feedback. |
| Turn off AI in Edge | Low | Medium | Removes the Copilot side panel and AI writing. |
| Turn off AI in Chrome | Low | Medium | Chrome will say it is managed by your organization. |
| Remove extras in Brave | Low | Heavy | Turns off Rewards, Wallet, VPN, Talk, News, Tor windows, AI chat and usage reports. |
| Remove the Recommended section in Start | Low | Heavy | Uses an education setting. Windows can show "managed by your organization". |
| Empty Start pins | Moderate |  | New accounts start with no pins. While this is on, you cannot pin apps. |
| Remove All apps from Start | Low |  | Search still finds every app. |
| No Meet Now | Low | Light | For older Windows versions. |
| No News and interests | Low |  | For Windows 10. Windows 11 blocks it. |
| No Spotlight pictures on the desktop | Low | Medium | Your own wallpaper stays. |
| No Get Started and Copilot welcome screens | Low | Light | After big updates. |
| Remove the notification center | High |  | You cannot look back at notifications. The calendar panel can go too. |
| Allow apps from anywhere | Low | Medium | No hint to use the Store. |
| Edge does not ask to be the default browser | Low | Light | For all accounts. |
| No Edge shortcut on the desktop after updates | Low | Light | Existing shortcuts stay. |
| Turn off newer AI features in Chrome | Low | Medium | Autofill predictions, tab sharing with Gemini and voice typing. |
| Send less data from Brave | Low | Light | Safe Browsing keeps working with less reporting. |
| No settings sync with your Microsoft account | Moderate |  | Themes, passwords and preferences stay on this PC. |
| No OneDrive folder backup prompts | Low | Medium | Folders already backed up stay that way. |
| No OneDrive traffic before you sign in to it | Low | Medium | OneDrive works after you sign in. |
| Lock the taskbar position and size | Low |  | Stops changes in Settings. Newest Windows versions only. |
| Edge sends less while you type | Low | Medium | No suggestions, page guesses or preloading. Pages can open slower. |
| Edge saves no passwords, cards or addresses | Moderate |  | Saved ones stay but are not filled in. |
| No sign-in and sync in Edge | Moderate |  | Favorites and passwords stay on this PC. |
| No casting from Edge | Low | Heavy | Edge stops looking for TVs on your network. |
| No mistyped address warning in Edge | High |  | This warning protects against fake sites. |
| Suggest Store versions of apps | Low |  | Windows tells you when the Store has the app. |
| Warn before installing from outside the Store | Low |  | You can still continue. |
| Install apps from the Store only | Moderate |  | Installers from the web are blocked, also for this app's downloads. |

### App permissions

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Block apps from camera | Moderate |  | Video calls in Store apps stop. Desktop programs are not affected. |
| Block apps from microphone | Moderate |  | Voice calls and dictation in Store apps stop. Desktop programs are not affected. |
| Block apps from location | Moderate |  | Maps and weather in Store apps lose your position. Desktop programs are not affected. |
| Block apps from contacts | Moderate | Heavy | Mail and People can lose names. Desktop programs are not affected. |
| Block apps from calendar | Moderate |  | Calendar apps and reminders can stop. Desktop programs are not affected. |
| Block apps from email | Moderate |  | Store mail apps stop. Desktop programs are not affected. |
| Block apps from messages | Moderate |  | Phone Link and SMS apps stop. Desktop programs are not affected. |
| Block apps from call history | Moderate | Heavy | Phone apps lose the list. Desktop programs are not affected. |
| Block apps from phone calls | Moderate |  | Phone Link calls stop. Desktop programs are not affected. |
| Block apps from your name and picture | Moderate | Heavy | Apps may ask you to sign in. Desktop programs are not affected. |
| Block apps from motion data | Moderate | Heavy | Fitness and rotation features stop. Desktop programs are not affected. |
| Block apps from Bluetooth and Wi-Fi switches | Moderate |  | Apps cannot turn radios on or off. Desktop programs are not affected. |
| Block apps from nearby devices | Moderate | Heavy | Apps cannot use beacons and similar devices. Desktop programs are not affected. |
| Block apps from connected devices | Moderate |  | Apps cannot use printers, cameras and similar on their own. Desktop programs are not affected. |
| Block apps from tasks | Moderate | Heavy | To-do apps lose access. Desktop programs are not affected. |
| Block apps from notifications of other apps | Moderate |  | Phone Link and watch apps stop mirroring. Desktop programs are not affected. |
| Block apps from information about other apps | Moderate | Heavy | Task tools from the Store show less. Desktop programs are not affected. |
| Block apps from eye tracking | Moderate | Heavy | Eye control stops. Desktop programs are not affected. |
| Block apps from mobile data | Moderate |  | Apps need Wi-Fi. Desktop programs are not affected. |
| Block apps from voice start | Moderate | Heavy | Apps no longer listen for a wake word. Desktop programs are not affected. |
| Turn off the camera for this PC | Moderate |  | All apps that respect Windows settings lose the camera, desktop ones too. |
| Turn off the microphone for this PC | Moderate |  | All apps that respect Windows settings lose the microphone, desktop ones too. |
| Block apps from the whole drive | Moderate |  | Store file managers stop working. |
| Block apps from Documents | Moderate |  | For Store apps. |
| Block apps from Pictures | Moderate |  | The Photos app stops working. |
| Block apps from Videos | Moderate |  | Store video players find nothing. |
| Block apps from Music | Moderate |  | Media Player finds nothing. |
| Block apps from Downloads | Moderate |  | For Store apps. |
| Block apps from capturing the screen | Moderate |  | Snipping Tool video and some meeting apps stop. |
| No voice activation | Low | Medium | The microphone no longer waits for a wake word. |
| No camera on the lock screen | Low | Medium | The camera works after sign-in. |

### Date and region

| Option | Risk | Preset | What to know |
|---|---|---|---|
| 24-hour clock | Low |  | For your account. |
| Dates as 2026-12-31 | Low |  | Some old programs expect the local order. |
| Weeks start on Monday | Low |  | In the calendar and apps that follow Windows. |
| Metric units | Low |  | In apps that follow Windows. |
| Point as decimal sign | Moderate |  | Spreadsheets saved with commas can be read wrongly. |
| Weeks start on Tuesday | Low |  | In the calendar and apps that follow Windows. |
| Weeks start on Wednesday | Low |  | In the calendar and apps that follow Windows. |
| Weeks start on Thursday | Low |  | In the calendar and apps that follow Windows. |
| Weeks start on Friday | Low |  | In the calendar and apps that follow Windows. |
| Weeks start on Saturday | Low |  | In the calendar and apps that follow Windows. |
| Weeks start on Sunday | Low |  | In the calendar and apps that follow Windows. |
| US units | Low |  | In apps that follow Windows. |
| Comma as decimal sign | Moderate |  | Spreadsheets saved with points can be read wrongly. |
| Apostrophe as decimal sign | Moderate |  | Few programs expect this. |
| Comma between list items | Moderate |  | Used in CSV files. |
| Semicolon between list items | Moderate |  | Used in CSV files. |

### File Explorer

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Open to This PC | Low | Medium | Explorer opens on your drives, not Home. |
| Classic right-click menu | Moderate | Heavy | Shows the full menu at once. Uses an unofficial setting that a Windows update may drop. |
| Hide Home in the side panel | Low | Heavy | Your files and favorites stay where they are. |
| Hide Gallery in the side panel | Low | Medium | Your pictures stay where they are. |
| Hide OneDrive in the side panel | Low | Heavy | OneDrive keeps syncing. Your files stay. |
| Hide recommended files in Home | Low | Medium | Your files stay. |
| Show drive letters first | Low |  | Shows (C:) before the drive name. |
| Show the full path in the title | Low |  | For tabs and the taskbar. |
| Compact spacing | Low |  | Fits more files on screen. |
| Show empty drives | Low |  | Card readers and similar drives appear even without media. |
| Warn when folders merge | Low | Medium | Asks before combining two folders with the same name. |
| Hide the status bar | Low |  | Hides the item count at the bottom. |
| Hide item check boxes | Low | Heavy | Select files with the mouse or keyboard as usual. |
| No folder size in tooltips | Low | Medium | Avoids reading folder contents on hover. |
| No descriptions on hover | Low | Heavy | Hides the pop-up for files and desktop items. |
| No file contents in the preview pane | Low |  | The preview pane stays blank. Can avoid slow or broken previews. |
| Icons in place of thumbnails | Moderate |  | Folders with many pictures open faster, but photos show no preview. |
| No type icon on thumbnails | Low | Heavy | Hides the small app icon in the corner. |
| Open folders in a separate process | Low |  | A crash in one window is less likely to close the taskbar. Uses more memory. |
| Reopen folders at sign-in | Low |  | Brings back the folders open when you signed out. |
| Color compressed and encrypted files | Low |  | Shows their names in blue or green. |
| Turn off the sharing wizard | Moderate |  | Opens advanced sharing directly. For experienced users. |
| Typing goes to the search box | Low |  | In place of jumping to a matching file. |
| Always show menus | Low |  | In older windows that still have a menu bar. |
| Follow the open folder in the side panel | Low |  | The tree expands to where you are. |
| Show all folders in the side panel | Low |  | Adds Control Panel, Recycle Bin and your profile. |
| Show sync status in the side panel | Low |  | For OneDrive and similar folders. |
| Show Libraries in the side panel | Low |  | Documents, Music, Pictures and Videos collections. |
| Show protected system files | High |  | Deleting one of these can stop Windows from starting. |
| Open to Downloads | Low |  | Explorer opens on your Downloads folder. |
| Open to OneDrive | Low |  | Explorer opens on your OneDrive folder. |
| Show drive letters last | Low |  | Shows the drive name before (C:). |
| Show drive letters first on network drives | Low |  | Other drives keep the name first. |
| Hide drive letters | Low |  | Shows only the drive name. |
| Open files with one click | Low |  | Hover to select. |
| Search inside every folder without an index | Low |  | Finds more, much slower. |
| This PC on the desktop | Low |  | Adds the icon. |
| Your folder on the desktop | Low |  | Adds the icon. |
| Network on the desktop | Low |  | Adds the icon. |
| Control Panel on the desktop | Low |  | Adds the icon. |
| No Recycle Bin on the desktop | Low |  | Deleted files still go there. |
| Wrap lines in classic Notepad | Low |  | The Store app has its own setting. |
| Offer the old Windows Photo Viewer | Low |  | Adds it to Open with. Choose it once for each picture type. |
| Open to Home | Low |  | Explorer opens on recent and pinned files. |
| Open each folder in its own window | Low |  | Many windows can pile up. |
| Recycle Bin in the side panel | Low |  | Adds it to the list. |
| No status bar in classic Notepad | Low |  | The Store app has its own setting. |
| Show new folders as extra large icons | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as large icons | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as medium icons | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as small icons | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as a list | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as details | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as tiles | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |
| Show new folders as content | Low |  | Folders you already opened keep their view. "Forget all folder views" below clears those. |

### Folders in File Explorer

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Show Desktop under This PC | Low |  | For all accounts. |
| Show Documents under This PC | Low |  | For all accounts. |
| Show Downloads under This PC | Low |  | For all accounts. |
| Show Music under This PC | Low |  | For all accounts. |
| Show Pictures under This PC | Low |  | For all accounts. |
| Show Videos under This PC | Low |  | For all accounts. |
| Hide 3D Objects | Low | Medium | For Windows versions that still show it. |
| No second entry for USB drives in the side panel | Low | Medium | They stay under This PC. |
| Hide Desktop when the side panel shows all folders | Low |  | The folder and its files stay. |
| Hide Documents when the side panel shows all folders | Low |  | The folder and its files stay. |
| Hide Downloads when the side panel shows all folders | Low |  | The folder and its files stay. |
| Hide Music when the side panel shows all folders | Low |  | The folder and its files stay. |
| Hide Pictures when the side panel shows all folders | Low |  | The folder and its files stay. |
| Hide Videos when the side panel shows all folders | Low |  | The folder and its files stay. |
| Show the .lnk ending of shortcuts | Low |  | Needs file extensions shown. |
| Use classic Notepad | Low |  | Opens the old Notepad even with the Store app installed. |
| Never preload File Explorer, all accounts | Low |  | The first window opens a little slower. |
| Hide Desktop under This PC | Low |  | The folder and its files stay. |
| Hide Documents under This PC | Low |  | The folder and its files stay. |
| Hide Downloads under This PC | Low |  | The folder and its files stay. |
| Hide Music under This PC | Low |  | The folder and its files stay. |
| Hide Pictures under This PC | Low |  | The folder and its files stay. |
| Hide Videos under This PC | Low |  | The folder and its files stay. |
| No arrow on shortcuts | Moderate |  | Shortcuts look like the real file. Sign out to see it. |

### Graphics card

| Option | Risk | Preset | What to know |
|---|---|---|---|
| NVIDIA: prefer maximum performance | Moderate |  | More heat and power, also on the desktop. |
| NVIDIA: low latency mode | Low |  | One frame prepared ahead, also in VR. Some games lose frame rate. |
| NVIDIA: fastest texture filtering | Low | Heavy | Slightly blurrier textures. |
| NVIDIA: no forced smoothing | Low | Heavy | Turns off FXAA, MFAA, ambient occlusion and scaling in the driver. Games can still use their own. |
| NVIDIA: vertical sync off | Low |  | Lower delay, with possible tearing. Removes the driver frame limit too. |
| NVIDIA: unlimited shader cache | Low | Heavy | Less stutter, more disk space. |
| NVIDIA: old sharpening slider | Low |  | Only for older drivers. |
| AMD: keep the card fully awake | Moderate |  | Turns off the ultra low power state. More idle power. Mostly helps PCs with two cards. |
| AMD: Anti-Lag | Low | Heavy | Lower delay in games. Turns off Radeon Chill, which cannot run with it. |
| AMD: less surface detail | Low | Heavy | Limits tessellation to 8x. Faster in some older games. |
| AMD: no forced smoothing or scaling | Low | Heavy | Turns off morphological smoothing, forced texture filtering, Radeon Boost and Super Resolution. Games can still use their own. |
| AMD: vertical sync off | Low |  | Lower delay, with possible tearing. Turns off Enhanced Sync and the driver frame limit too. |
| AMD: sharper image | Low |  | Turns on Radeon Image Sharpening at its current strength. |
| Keep display overlays at low frame rates | Low |  | Can fix flicker in video players and games. |

### Mouse, keyboard and sound

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Turn off mouse acceleration | Low |  | The pointer moves the same distance at any speed. Takes a few days to get used to. |
| No Mouse Keys shortcut | Low | Medium | Left Alt+Shift+Num Lock no longer asks. |
| No high contrast shortcut | Moderate |  | Left Alt+Shift+Print Screen no longer asks. Leave this if anyone needs it. |
| No accessibility shortcut sounds | Low | Light | The shortcuts still work. |
| Keep other sounds loud during calls | Low | Medium | Windows no longer lowers music and games. |
| Keep other sounds loud with Narrator | Low |  | The screen reader can be harder to hear. |
| Windows does not control RGB lighting | Low | Medium | Leaves lights to the maker's own app. |
| Windows does not change the default printer | Low | Light | You choose the default printer. |
| Turn off AutoPlay | Low | Medium | Nothing starts when you plug in a drive. |

### Network

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Turn off network throttling during media | Moderate |  | Can help very fast connections. Can cause audio crackle. |
| Send small network packets at once | Moderate | Heavy | Can lower delay in a few older games that use TCP. Uses more bandwidth. |
| Prefer IPv4 over IPv6 | Moderate |  | IPv6 keeps working. Helps only when IPv6 is badly set up. |
| Turn off Teredo | Moderate |  | Some Xbox multiplayer and voice chat stop working. |
| Do not share updates with other PCs | Low | Light | Windows downloads updates only from Microsoft. |
| No network during sleep | Low | Heavy | Saves battery on newer laptops. Mail and updates wait until you wake it. |
| Turn off Remote Assistance | Low | Light | Others can no longer be invited to help through this old tool. |
| Turn off location for the whole PC | Moderate |  | Maps, weather, Find my device and automatic time zone stop working. |
| Turn off Find my device | Moderate |  | You can no longer locate a lost laptop. |
| No automatic map downloads | Low | Medium | For offline maps. |
| Use Cloudflare DNS | Moderate |  | Fast, no filtering. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use Cloudflare DNS with malware blocking | Moderate |  | Blocks known harmful sites. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use Cloudflare DNS for families | Moderate |  | Blocks harmful and adult sites. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use Google DNS | Moderate |  | Fast, no filtering. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use Quad9 DNS | Moderate |  | Blocks known harmful sites. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use OpenDNS | Moderate |  | Blocks some harmful sites. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use AdGuard DNS | Moderate |  | Blocks many ads and trackers. Some sites break. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Use AdGuard DNS for families | Moderate |  | Blocks ads, trackers and adult sites. Work networks and hotel sign-in pages can stop working. The provider sees the names you look up. |
| Encrypt DNS lookups when possible | Low | Medium | For DNS servers Windows knows, such as the ones above. |
| Turn off IPv6 | High |  | Microsoft advises against it. Some networks, Xbox and Store features stop working. |
| Turn on congestion signals | Moderate |  | Can help busy connections. Some old routers drop the traffic. |
| Use the older CTCP congestion control | Moderate |  | Windows 11's own default is usually faster. |
| Turn off network timestamps | Moderate |  | Saves a few bytes per packet. |
| No automatic connection to open hotspots | Low | Light | Also stops hotspot reports. |
| No internet connection test | High |  | Windows can show "No internet" while you are online, and hotel sign-in pages no longer open by themselves. |

### Notifications and shortcuts

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Silence notification sounds | Low | Heavy | Notifications still appear. |
| No notifications on the lock screen | Low | Medium | Keeps message text private while locked. |
| No calls or reminders on the lock screen | Moderate |  | You can miss alarms, reminders and calls. |
| Turn off all notifications | High |  | You will miss messages, updates and security warnings. |
| No notice when an app adds itself to startup | Moderate |  | You no longer hear about new startup apps. |
| No notice about app permissions | Moderate |  | For camera, microphone and similar requests. |
| Hide security and maintenance notices | High |  | You no longer see warnings when protection is off. |
| No USB problem notices | Low |  | Problems with USB devices stay silent. |
| No clock change notices | Low | Heavy | For daylight saving time. |
| No Filter Keys shortcut | Low | Medium | Holding right Shift no longer asks. |
| No Toggle Keys shortcut | Low | Medium | Holding Num Lock no longer asks. |
| No Narrator shortcut | Moderate |  | Win+Ctrl+Enter no longer starts the screen reader. Leave this if anyone needs it. |
| No share panel while dragging files | Low | Light | Hides the panel that drops from the top of the screen. |
| No pop-up after copying a date or number | Low | Light | Windows no longer offers to call or make an appointment. |
| No notice about newly installed apps | Low | Medium | Stops "You have new apps that can open this type of file". |
| No Store search for unknown files | Low | Medium | Windows no longer offers to look for an app in the Store. |
| Keep notifications on screen for 15 seconds | Low |  | More time to read them. |
| Turn off nearby sharing | Low | Medium | Other PCs can no longer send files here. |
| Keep notifications on screen for 7 seconds | Low |  | More time to read them. |
| Keep notifications on screen for 30 seconds | Low |  | More time to read them. |
| Keep notifications on screen for 1 minute | Low |  | More time to read them. |
| Keep notifications on screen for 5 minutes | Low |  | More time to read them. |
| Nearby sharing with your own devices only | Low |  | Uses Bluetooth and Wi-Fi. |
| Nearby sharing with everyone | Moderate |  | Anyone close by can offer you files. |
| Turn on clipboard history | Low |  | Win+V lists past copies, passwords too. |
| Skip the first remote desktop warning | Moderate |  | For your account. |

### Optional Windows features

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Turn on Windows Sandbox | Low |  | A throwaway desktop for testing files. Only offered when virtualization is on in the BIOS. |
| Turn on Windows Subsystem for Linux | Low |  | Install a Linux version afterward. |
| Turn on Hyper-V | Moderate |  | Virtual machines. Some games and other VM programs dislike it. Only offered when virtualization is on in the BIOS. |
| Turn on .NET Framework 3.5 | Low |  | For old programs. Downloads files from Windows Update. |
| Turn off the old Windows Media Player | Low | Heavy | The newer Media Player app stays. |
| Turn on NFS network drives | Low |  | For Linux and NAS shares. |
| Turn on DirectPlay and old components | Low |  | For games from before 2005. |

### Performance

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Start sign-in apps without the delay | Low | Light | Windows waits before opening sign-in apps. Desktop loading can feel busier at first. |
| Turn off Game Bar recording | Low | Heavy | Stops background capture. Game Bar can no longer record clips. |
| Open menus faster | Low | Light | Shortens the pause before submenus open from 400 to 100 ms. |
| Show hover previews faster | Low | Medium | Shortens the hover pause for tooltips and taskbar previews to 100 ms. |
| Shortest key repeat delay | Low |  | Held keys start repeating sooner. You may get double letters. |
| No minimize and maximize animation | Low | Heavy | Windows appear and disappear at once. |
| No shadows under desktop icon names | Low | Heavy | Names can be harder to read on a bright wallpaper. |
| Plain selection rectangle | Low | Heavy | Shows an outline in place of the translucent box when you drag to select. |
| Turn off desktop peek | Low | Heavy | Hovering over the taskbar corner no longer makes windows transparent. |
| Stop guessing folder types | Low | Medium | Large folders can open faster because Explorer no longer scans them to pick a layout. Folders you already opened keep theirs. |
| Block Store apps from running in the background | Moderate | Heavy | Store apps may miss alarms, mail and messages. Windows 11 ignores this for some apps. |
| Optimizations for windowed games | Low | Medium | Lower delay in windowed and borderless games that use older DirectX. |
| Variable refresh rate for games | Low |  | Needs a compatible display. Some screens flicker. |
| Auto HDR | Low |  | Needs an HDR display. This is a look, and can cost some performance. |
| Turn off fullscreen optimizations | Moderate |  | Can help a few older games and make others worse. Test with your own games. |
| Keep wallpaper at full quality | Low | Light | Uses a little more memory for a sharper wallpaper. |
| Do not preload the touch keyboard and emoji panel | Moderate | Heavy | The emoji panel and touch keyboard open slower. |
| Let Game Mode turn on by itself | Low | Medium | Windows favors the game you play. Game Mode itself is under Settings. |
| Turn off background capture | Low | Heavy | Game Bar stops recording screenshots and clips for your account. |
| No Game Bar tips | Low | Light | Hides the panel that opens with a game. |
| Open menus with no delay | Low |  | Submenus open at once, which can feel jumpy. |
| Turn off desktop composition policy | Moderate |  | Ignored by most Windows 11 versions. Included for completeness. |
| Turn off: optimizations for windowed games | Low |  | For games that flicker or look wrong with it. |
| Turn off: variable refresh rate for games | Low |  | For games that flicker or look wrong with it. |
| Turn off: auto HDR | Low |  | For games that flicker or look wrong with it. |
| No pop-up when a game asks for Game Bar | Low | Heavy | Stops the "get an app" message after you remove Game Bar. |

### Power plan

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Processor never slows down when plugged in | Moderate |  | Lower delay, but more heat and power. Changes the active plan. |
| Allow full processor speed | Low | Medium | Removes a limit set by a PC maker. |
| Keep all processor cores awake when plugged in | Moderate |  | Can hurt boost speed on some processors. |
| Processor prefers speed when plugged in | Moderate | Heavy | Uses more power. |
| Aggressive processor boost | Moderate |  | More heat and fan noise. |
| Raise processor speed sooner | Moderate | Heavy | Reacts faster and stays fast longer when plugged in. |
| Speed up the fan before slowing down | Low | Medium | When plugged in. |
| No power saving on PCI Express | Moderate | Heavy | Can fix stutter. Uses more power. |
| No USB power saving when plugged in | Moderate | Heavy | Can fix devices that drop out. |
| Full Wi-Fi power when plugged in | Low | Medium | Can lower delay. |
| Never turn off drives when plugged in | Low | Heavy | Avoids a pause when a hard drive wakes. |
| Never sleep when plugged in | Low |  | Uses more power. |
| Turn the screen off after 15 minutes | Low |  | 5 minutes on battery. |
| No wake timers | Moderate | Heavy | Updates and tasks no longer wake the PC. Neither do alarms. |
| Hybrid sleep | Low |  | Keeps open work safe if a desktop loses power while asleep. |
| Pause the desktop slideshow | Low | Heavy | On battery and when plugged in. |
| Full speed script timers when plugged in | Low |  | Only for old web controls. |
| Best video quality when plugged in | Low |  | Also keeps the PC awake while it shares media. |
| Highest graphics power when plugged in | Moderate | Heavy | Covers the Intel, AMD and dual graphics entries this PC has. |
| Power button shuts down | Low |  | On battery too. |
| Sleep button sleeps | Low |  | On battery too. |
| Closing the lid does nothing when plugged in | Moderate |  | Do not put a running laptop in a bag. |
| Safe low battery behavior | Low | Medium | Warns at 10 percent and hibernates at 5. |
| Stronger energy saver on battery | Low |  | Starts at 30 percent and dims the screen to 70. |
| No Lock in the account menu | Low |  | Win+L still works. |
| No Sleep in the power menu | Low |  | The power button and timers still work. |

### Privacy and search

| Option | Risk | Preset | What to know |
|---|---|---|---|
| No web results in Start search | Low | Light | Search shows files, apps and settings. Windows may ignore this in some regions. |
| No Store suggestions in search | Low | Light | Search the Store app directly. |
| No online account content in search | Low | Heavy | Stops searching OneDrive, Outlook and work files from Start. |
| Stop promoted content and silent installs | Moderate | Heavy | Blocks new suggested apps. Spotlight pictures may stop. |
| Hide your language list from websites | Low | Medium | Some sites may open in another language. |
| Do not send typing and handwriting data | Low | Light | Applies to improvement data sent to Microsoft. |
| Do not learn from your typing | Low | Medium | Clears nothing, but suggestions get less personal. |
| Turn off online speech recognition | Moderate | Heavy | Voice typing and some dictation stop working. |
| Never ask for feedback | Low | Light | Stops Windows feedback requests. |
| No location requests from apps | Low | Medium | Apps without permission are refused quietly. |
| No online services for Narrator | Low | Medium | Picture descriptions stop. The screen reader still works. |
| Turn off clipboard history | Low | Heavy | Win+V no longer lists past copies. |
| No Cortana in search | Low | Light | For older Windows versions. |
| No typing insights | Low | Medium | Clears no saved data. |
| Mark Copilot as unavailable | Low | Medium | Hides older Copilot entry points. |
| No microphone for Copilot | Low | Medium | Voice chat with Copilot stops working. |
| Turn off Copilot in Word, Excel and OneNote | Low | Medium | For your account. Office can turn it back on for some plans. |
| No rotating lock screen pictures | Low | Medium | Turns off Windows Spotlight on the lock screen. |
| Keep classic Outlook | Low | Light | Stops the move to the new Outlook. |
| No word suggestions while typing | Low | Heavy | For the physical keyboard. |
| Old Media Player sends no usage data | Low | Light | The newer app has its own setting. |

### Protection and updates

| Option | Risk | Preset | What to know |
|---|---|---|---|
| No automatic restart while signed in | Low | Medium | Install updates and restart yourself. |
| Delay updates | Moderate | Heavy | Feature updates wait 365 days and security updates 4 days. |
| No drivers from Windows Update | Moderate |  | You must install and update drivers yourself. |
| Turn off automatic updates | High |  | This PC stops getting security fixes until you check for them yourself. |
| Turn off the Windows Update service | High |  | No security fixes at all. The Store and driver search stop too. Windows may turn it back on. |
| Do not send file samples to Microsoft Defender | Moderate | Heavy | New threats can be recognized later. |
| Turn off Microsoft Defender real-time protection | High |  | Malware is no longer stopped as it runs. Turn off Tamper Protection yourself first, or Windows ignores this. |
| Turn off SmartScreen | High |  | Windows no longer warns about unknown or harmful downloads. |
| Turn off Smart App Control | High |  | Unknown apps can run. Windows can switch it off again after an Undo, and then only a reset brings it back. |
| Turn off memory integrity | High |  | Can raise frame rates on some processors. Harmful drivers get past Windows more easily, and some anti-cheat tools need it on. |
| Turn off virtualization-based security | High |  | Can raise frame rates. Removes protection for passwords in memory, and some games refuse to start. |
| Never ask before admin changes | High |  | Any program can change Windows without asking you. |
| No automatic BitLocker encryption | High |  | New drives stay unencrypted, so a thief can read them. Drives already encrypted stay encrypted. |
| Ask before downloading updates | Moderate |  | Nothing downloads until you agree. |
| Download updates and choose when to install | Low |  | Windows installs at a set time. |
| Do not get updates as soon as they are available | Low | Light | You still get every security update. |
| Update other Microsoft products too | Low |  | For Office and similar programs. |
| No restart as soon as possible | Low | Light | Windows waits for your active hours to end. |
| Tell me before an update restarts the PC | Low | Light | Shows a reminder. |
| No updates over metered connections | Low | Light | Saves mobile data. |
| Hide update notifications | High |  | You no longer see restart warnings. |
| Send no malware reports to Microsoft | High |  | Turns off cloud protection reports. New threats are found later. |
| Fewer Windows Security notices | Moderate | Heavy | Hides summaries. Warnings about threats stay. |
| No warnings for remote desktop files | High |  | These warnings protect against phishing. |
| Ask for admin rights without dimming the screen | High |  | Other programs can click the question for you. |
| Always ask before admin changes | Low |  | The strictest setting. More questions. |
| Pause all updates until 2051 | High |  | No security fixes arrive while this is on. |
| Ask for a password before admin changes | Low |  | Stronger than a simple Yes. |
| Turn on memory integrity | Moderate |  | Stops harmful drivers. Old drivers can stop working and some games run slower. |

### Right-click menu

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Full right-click menu for up to 100 files | Low | Heavy | Windows hides Open and Print when more than 15 files are selected. |
| No Open in Terminal | Low |  | Terminal itself stays. |
| No Share in the classic menu | Low | Heavy | For all accounts. |
| No Give access to | Low | Heavy | Share folders from Properties. |
| No Include in library | Low | Heavy | For all accounts. |
| Compress to in the classic menu | Low |  | Adds ZIP, 7z and TAR. |
| Show or hide file extensions from the menu | Low |  | Adds a switch. |
| Take ownership | High |  | Gives you control of a file. Using it on Windows files can break Windows. |
| Block a program in Windows Firewall | Moderate |  | Adds a menu to EXE files. Remove a block in the firewall window. |
| Run or edit PowerShell scripts | Moderate |  | Adds a menu to PS1 files. Run only scripts you trust. |
| Repair and maintenance menu | Low |  | Adds a desktop menu with Windows' own repair tools. |
| Troubleshooting menu | Moderate |  | Adds a desktop menu for restarts and network fixes. Restart items act at once, so save your work first. |

### Sign-in and system

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Skip the lock screen picture | Low | Heavy | Goes straight to the password or PIN. |
| No blur on the sign-in screen | Low | Heavy | Shows the background clearly. |
| Show detailed start and shutdown messages | Low | Medium | Useful for finding what is slow. |
| Show details on blue screens | Low | Medium | Useful for finding a faulty driver. |
| No startup sound | Low | Medium | Windows starts silently. |
| Block software built into the firmware | Moderate | Heavy | Some PC makers use this to reinstall their tools. Anti-theft software can stop working. |
| Hide the Settings home page | Low | Heavy | Settings opens on System. |
| Keep the hardware clock in UTC | High |  | For PCs that also run Linux. The clock can be wrong until it syncs. |
| Classic F8 start menu | High |  | Press F8 during startup for Safe Mode. Changes how Windows starts. |
| Turn off reserved storage | Moderate |  | Frees about 7 GB after the next big update. Updates can fail when the drive is full. |
| Force classic sleep | High |  | Only for PCs whose firmware supports it. Others may not sleep or wake at all. |
| No automatic sign-in after updates | Low | Heavy | Your apps start when you sign in, not hidden behind the lock screen. |
| No show password button | Low |  | Hides the eye icon in password boxes. |
| No "let my organization manage this device" | Low | Medium | Office sign-in no longer enrolls this PC by mistake. |
| Developer mode | Moderate |  | Allows unsigned app packages and links without administrator rights. |
| Allow local PowerShell scripts | Moderate |  | Downloaded scripts still need a signature. |
| Show the automatic sign-in option | Moderate |  | Adds the check box in netplwiz. Do not use automatic sign-in on a laptop. |
| Turn off locking the PC | High |  | Win+L stops working. Anyone nearby can use your PC. |
| Use UTF-8 for old programs | High |  | Fixes some garbled text and breaks other old programs. |
| Do not change the time zone by itself | Low |  | Set it yourself when you travel. |
| Stop Razer installing itself | Low | Medium | Blocks the folder its installer uses. Existing Razer software stays. |
| Stop the Logitech download assistant | Low | Medium | Blocks its folder. G HUB and Options still work. |
| Num Lock on at the sign-in screen | Low |  | For PINs and passwords. |
| No AutoRun on any drive | Low | Medium | Blocks programs that start from USB drives and discs. |
| Do not sync the clock | High |  | The clock drifts. Sign-in and secure sites fail when it is far off. |
| Hibernate in the power menu | Low |  | Hibernation must be on. |
| Back up the registry regularly | Low | Light | Windows keeps a copy in System32\config\RegBack. |
| PowerShell runs signed scripts only | Low |  | Your own scripts need a signature too. |
| PowerShell runs all scripts with a warning | High |  | Downloaded scripts ask first. |
| PowerShell runs all scripts without asking | High |  | Any script can run unseen. |

### Start and windows

| Option | Risk | Preset | What to know |
|---|---|---|---|
| More pins in Start | Low | Medium | Gives pins more room than recommendations. Older Start design only. |
| All apps as a list | Low |  | On the newer Start design. |
| Hide the All section in Start | Low |  | On the newer Start design. Search still finds every app. |
| Hide most used apps in Start | Low | Medium | Apps stay installed. |
| Hide your name in Start | Low |  | Shows only the picture. |
| No Snap layouts on the maximize button | Low | Heavy | Win+Z still opens them. |
| No Snap bar at the top of the screen | Low | Heavy | Dragging to the edges still snaps. |
| Hide browser tabs in Alt+Tab | Low | Light | Alt+Tab shows windows only. |
| Turn off shake to minimize | Low | Light | Shaking a title bar no longer minimizes other windows. |
| Accent color on title bars | Low |  | Uses the color from Personalization. |
| Accent color on Start and taskbar | Low |  | Needs the dark Windows theme. |
| All apps as a grid | Low |  | On the newer Start design. |
| All apps by category | Low |  | On the newer Start design. |
| Small Start menu | Low |  | On the newer Start design. |
| Large Start menu | Low |  | On the newer Start design. |
| Hide the pinned section in Start | Low |  | Pins come back with Undo. |
| No suggested files in Start | Low | Medium | Your files stay. |
| Alt+F4 on the desktop offers Restart first | Low |  | In place of Shut down. |
| Three recent browser tabs in Alt+Tab | Low |  | More tabs stay hidden. |
| Five recent browser tabs in Alt+Tab | Low |  | More tabs stay hidden. |
| Twenty recent browser tabs in Alt+Tab | Low |  | Alt+Tab gets crowded. |
| Turn off window snapping | Low |  | Dragging to an edge or Win+arrow no longer arranges windows. |
| No Snap groups on the taskbar and Alt+Tab | Low | Heavy | Windows show one by one. |
| Snap only at the very edge | Low |  | Drag all the way to the edge before windows snap. |
| Open Store apps maximized | Low |  | For apps that support it. |
| Plain black desktop | Low |  | Removes the wallpaper. Undo brings it back. |
| More recommendations in Start | Low |  | Fewer pins. |
| Alt+F4 on the desktop offers Sign out first | Low |  | In place of Shut down. |
| Alt+F4 on the desktop offers Sleep first | Low |  | In place of Shut down. |
| Alt+F4 on the desktop offers Switch user first | Low |  | In place of Shut down. |

### Storage Sense

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Storage Sense keeps temporary files | Low |  | It no longer deletes them. |
| Run Storage Sense every day | Low |  | Only when Storage Sense is on. |
| Run Storage Sense every week | Low |  | Only when Storage Sense is on. |
| Run Storage Sense every month | Low |  | Only when Storage Sense is on. |
| Storage Sense never empties the Recycle Bin | Low |  | Deleted files stay until you empty it. |
| Storage Sense empties the Recycle Bin after 1 day | Moderate |  | Those files cannot be restored. |
| Storage Sense deletes unopened downloads after 1 day | High |  | Files in Downloads disappear for good. Undo does not bring them back. |
| Storage Sense empties the Recycle Bin after 14 days | Moderate |  | Those files cannot be restored. |
| Storage Sense deletes unopened downloads after 14 days | High |  | Files in Downloads disappear for good. Undo does not bring them back. |
| Storage Sense empties the Recycle Bin after 30 days | Moderate |  | Those files cannot be restored. |
| Storage Sense deletes unopened downloads after 30 days | High |  | Files in Downloads disappear for good. Undo does not bring them back. |
| Storage Sense empties the Recycle Bin after 60 days | Moderate |  | Those files cannot be restored. |
| Storage Sense deletes unopened downloads after 60 days | High |  | Files in Downloads disappear for good. Undo does not bring them back. |

### System performance

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Do not record when files were last opened | Low | Medium | Fewer small disk writes. Some backup tools use this date. |
| Give games and media more processor time | Low | Medium | Reserves 10 percent for background work in place of 20. Gains are usually small. |
| Raise priority for games | Moderate | Heavy | Changes scheduling for games that register with Windows. Background work can slow down. |
| Favor the window you are using | Moderate | Heavy | Short, variable time slices with a strong foreground boost. |
| Hardware-accelerated GPU scheduling | Moderate | Heavy | Needs a supported graphics card and driver. Helps some games and hurts others. |
| Turn off multiplane overlays | Moderate |  | Can fix flicker or black screens. Can raise video power use. |
| Turn off power throttling | Moderate | Heavy | Background apps run at full speed. Laptops lose battery life. |
| Turn off Fast Startup | Low | Heavy | Every shutdown is complete, which avoids driver problems. Starting takes longer. |
| Turn off hibernation | Moderate |  | Frees several GB. Removes Hibernate and Fast Startup. A laptop with an empty battery loses open work. |
| Turn off SysMain preloading | Moderate |  | Less background disk use. Apps can open slower, most of all on hard drives. |
| Turn off prefetch | High |  | Windows and apps usually start slower. Rarely useful. |
| Turn off search indexing | High |  | Less background work, but searches in Start, Explorer and Outlook are slower and can miss results. |
| Group Windows services together | High |  | Fewer processes and slightly less memory. One failing service can take others down with it. |
| Turn off automatic maintenance | High |  | Stops scheduled drive optimization, scans and cleanup. Drives can get slower over time. |
| Turn off the dynamic timer tick | High |  | Changes how Windows starts. Raises power use, and gains are unproven. |
| Close hung services sooner at shutdown | Moderate | Heavy | Waits 2 seconds in place of 5. A slow service can lose unsaved data. |
| Allow long file paths | Low | Medium | For apps that support paths over 260 characters. |
| Stop creating short 8.3 file names | Moderate | Heavy | New files only. Very old programs can fail. |
| Larger icon cache | Low | Medium | Icons reload less often. |
| Keep thumbnails during disk cleanup | Low | Medium | Folders with pictures stay fast. |
| Fail slow services after 30 seconds | Moderate |  | Windows normally waits longer for some. Slow PCs can lose a service at startup. |
| No web view in Start search | Moderate |  | Uses a hidden Windows switch. An update can drop it. |
| Previous Start menu design | Moderate |  | Uses a hidden Windows switch. Only some versions still have the old one. |
| Do not archive unused apps | Low | Medium | Windows no longer removes apps you rarely open. |
| Block background Store apps for everyone | Moderate | Heavy | Mail, alarms and messages can arrive late. |
| Turn off Storage Sense for everyone | Low |  | Windows no longer cleans up by itself. |
| Turn off Adobe background services | Moderate |  | Adobe apps no longer update by themselves. |
| Turn off hardware-accelerated GPU scheduling | Moderate |  | Can fix stutter with some drivers. |
| Favor background services | Moderate |  | For PCs used as a server. Games and apps feel slower. |
| Largest icon cache | Low |  | Uses a little more disk space. |
| Automatic color management on every display | Low |  | More accurate colors. Can cost a little speed in games. |
| No automatic color management | Low |  | Colors can look stronger than intended. |

### Taskbar

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Show seconds in the clock | Low |  | Uses slightly more power. |
| Never combine taskbar buttons | Low |  | Shows a label for each window. |
| Small taskbar buttons | Low |  | Only on Windows versions that have this option. |
| Taskbar on the main display only | Low |  | Hides the taskbar on other displays. |
| Show buttons only where the window is open | Low |  | For more than one display. |
| No window sharing from the taskbar | Low | Light | Removes the Teams share button from previews. |
| Hide unread badges | Low | Heavy | Apps no longer show message counts on their buttons. |
| Hide the notification bell | Low |  | Notifications still work. Open them with Win+N. |
| Hide Copilot and Recall buttons | Low | Light | Removes promoted buttons. Installed apps stay. |
| Hide the Chat button | Low | Light | Only appears on older Windows 11 versions. |
| Click a group to open its last window | Low |  | A click goes straight to the last window you used. |
| Combine taskbar buttons when full | Low |  | Labels until there is no more room. |
| Always combine taskbar buttons | Low |  | One icon for each app. |
| Show buttons on the main taskbar and where the window is | Low |  | For more than one display. |
| Show windows from all virtual desktops on the taskbar | Low |  | Not only from the current one. |
| Show windows from all virtual desktops in Alt+Tab | Low |  | Not only from the current one. |
| See-through taskbar | Low |  | Needs transparency effects. Some Windows versions ignore it. |
| Small taskbar on older versions | Low |  | Windows 10 style. Newer versions ignore it. |
| Show all tray icons on older versions | Low |  | Newer versions ignore it. |
| No Copilot prompts on the taskbar | Low | Light | Hides suggestions to try Copilot. |
| Taskbar on the top | Low |  | Needs a Windows 11 version from late 2026. |
| Taskbar on the left side | Low |  | Needs a Windows 11 version from late 2026. |
| Taskbar on the right side | Low |  | Needs a Windows 11 version from late 2026. |
| Smaller taskbar | Low |  | Needs a Windows 11 version from late 2026. |
| Hide the taskbar until you need it | Low |  | Move the pointer to the edge to see it. |
| Solid taskbar | Low |  | Some Windows versions ignore it. |
| Always use normal taskbar buttons | Low |  | They no longer shrink when the taskbar is full. |
| Show every tray icon | Low |  | For the icons Windows knows today. New ones start hidden. |
| Hide every tray icon | Low |  | They move behind the arrow. |
| Search box on the taskbar | Low |  | The wide box with text. |
| Search icon with a label | Low |  | Smaller than the box. |
| Hover previews after 1 ms | Low |  | Previews can pop up while you pass over them. |
| Hover previews after 10 ms | Low |  | Previews can pop up while you pass over them. |
| Hover previews after 50 ms | Low |  | For tooltips and taskbar previews. |
| Hover previews after 200 ms | Low |  | For tooltips and taskbar previews. |

### Telemetry and AI

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Send only required diagnostic data | Low | Light | Windows Pro cannot turn this off completely. |
| Turn off the diagnostic data services | Moderate | Medium | Some Microsoft support tools stop working. |
| Turn off data collection tasks | Moderate | Medium | Compatibility checks before a Windows upgrade can be less accurate. |
| Turn off app usage collection | Low | Medium | Stops the application telemetry engine and inventory. |
| Turn off error reporting | Moderate | Heavy | Crash details are no longer sent, so problems are harder to diagnose. |
| Turn off activity history | Low | Light | Windows stops storing and sending the apps and files you open. |
| Turn off Recall and Click to Do | Moderate | Medium | Stops screen snapshots. Windows deletes snapshots it already saved, and Undo cannot bring those back. |
| Turn off Windows Copilot | Low | Light | For the older built-in Copilot. Remove the newer app under Apps. |
| Turn off AI agents in Windows | Low | Medium | Blocks agent connectors, workspaces and the Settings agent. |
| Block apps from built-in AI models | Moderate | Heavy | Apps that use on-device AI lose those features. |
| Turn off the Windows AI service | Moderate | Heavy | AI features in Windows and apps stop. |
| Turn off AI in Paint | Low | Medium | Removes Cocreator, generative fill and erase, and background removal. |
| Turn off AI in Notepad | Low | Medium | Removes rewrite and summarize. |
| Turn off Steps Recorder data | Low | Medium | The old problem recorder stops. |
| PowerShell 7 sends no usage data | Low | Light | Windows PowerShell never sends any. |
| Leave the PC name out of diagnostic data | Low | Light | Windows sends no device name. |
| No extra activation data | Low | Medium | Activation still works. |
| Do not share handwriting data | Low | Light | Handwriting recognition stays. |
| No clipboard sync between devices | Low | Medium | Copy and paste on this PC still works. |
| Turn off online speech for everyone | Moderate | Heavy | Voice typing stops. Also stops speech model updates. |
| No advertising ID for everyone | Low | Light | For all accounts. |
| No Bluetooth advertising | Low | Light | Beacons can no longer send offers. |
| Turn off the Copilot runtime | Low | Medium | For AI features that use it. |
| No Ask Copilot in the right-click menu | Low | Light | Copilot itself stays. |
| Turn off Windows AI tasks | Low |  | Newer Windows versions refuse this. The other AI options still apply. |
| Turn off more background tasks | Moderate | Heavy | Family Safety refresh, energy reports and Office agent tasks. |
| Turn off the Recall feature | Moderate | Heavy | Takes the Recall component out of use. |
| Turn off online AI features in Office | Moderate | Heavy | For your account. Editor suggestions, translations and similar tools stop. |
| The Copilot key does nothing | Low | Medium | For keyboards that have one. |
| Limit diagnostic logs and online settings | Low | Medium | Windows no longer fetches diagnostic settings from Microsoft. |
| Turn off clipboard history for everyone | Moderate |  | Win+V stops for all accounts. |
| No web search in older search | Low | Light | For older Windows versions. |
| No online tips in Settings | Low | Light | Settings no longer loads help from the web. |
| No internet access for old media rights | Low | Medium | Old protected music and video files stop playing. |

### Visual effects

| Option | Risk | Preset | What to know |
|---|---|---|---|
| No menu animation | Low | Heavy | Menus appear at once. |
| No drop-down animation | Low | Heavy | Lists open at once. |
| No smooth scrolling in lists | Low | Heavy | Older list boxes jump line by line. |
| No fade after clicking a menu item | Low | Heavy | Menus close at once. |
| No tooltip animation | Low | Heavy | Tooltips appear at once. |
| No shadow under the pointer | Low | Heavy | Only the pointer changes. |
| No shadows under windows | Low | Heavy | Window edges can be harder to see. |
| Drag windows as an outline | Low |  | Shows a frame while you move a window. |
| Turn off font smoothing | Moderate |  | Text looks jagged. Rarely worth it. |
| Mark visual effects as custom | Low | Heavy | Stops Windows choosing effects by itself. Use it with the options above. |
| Do not keep taskbar previews | Low | Heavy | Saves a little memory. |
| Mark visual effects as best appearance | Low |  | Windows shows every effect. |
| Mark visual effects as best performance | Low |  | Use it with the options above. |

### Wallpaper

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Fill the screen | Low |  | How the wallpaper is placed. Sign out to see it. |
| Fit inside the screen | Low |  | How the wallpaper is placed. Sign out to see it. |
| Stretch to the screen | Low |  | How the wallpaper is placed. Sign out to see it. |
| Repeat as tiles | Low |  | How the wallpaper is placed. Sign out to see it. |
| Center without scaling | Low |  | How the wallpaper is placed. Sign out to see it. |
| Span all displays | Low |  | How the wallpaper is placed. Sign out to see it. |
| Change the slideshow picture every minute | Low |  | Needs a desktop slideshow. |
| Change the slideshow picture every 10 minutes | Low |  | Needs a desktop slideshow. |
| Change the slideshow picture every hour | Low |  | Needs a desktop slideshow. |
| Change the slideshow picture every 6 hours | Low |  | Needs a desktop slideshow. |
| Change the slideshow picture every day | Low |  | Needs a desktop slideshow. |
| Shuffle the slideshow | Low |  | Needs a desktop slideshow. |

### Windows services

| Option | Risk | Preset | What to know |
|---|---|---|---|
| Turn off rarely used services | Moderate | Medium | Fax, retail demo, media sharing, Wallet, Insider and SMS routing. |
| Turn off remote registry | Low | Light | Other PCs can no longer read this registry. Usually already off. |
| Turn off Offline Files | Moderate | Heavy | For company network shares. |
| Start the storage service on demand | Low | Heavy | It still starts when needed. |
| Turn off the compatibility assistant | Moderate | Heavy | Windows no longer offers fixes for old programs. |
| Turn off phone services | Moderate | Heavy | Phone Link calls and dial-up modems stop working. |
| Turn off sensors | Moderate |  | Automatic brightness and screen rotation stop. |
| Turn off tap to pay | Low | Heavy | For NFC payments. |
| Turn off parental controls | High |  | Family Safety limits stop working on this PC. |
| Turn off Xbox services | High |  | Xbox app, Game Pass, cloud saves and Xbox sign-in in games stop working. |
| Turn off Remote Desktop | High |  | You can no longer connect to this PC. Enhanced Hyper-V sessions stop too. |
| Turn off printing | High |  | Printers and Print to PDF stop working. |
| Turn off fingerprint and face sign-in | High |  | Make sure you know your PIN or password first. |
| Turn off VPN and hotspot services | High |  | Many VPNs, the mobile hotspot, WSL and some virtual machines lose network. |
| Turn off the text input service | High |  | Typing in Start, search and Store apps can stop working. |
| Turn off connected devices | Moderate |  | Nearby sharing, Phone Link and cross-device features stop. |
| Turn off smart cards | High |  | Work badges and card readers stop. |
| Turn off the spot verifier | Moderate |  | Windows no longer checks suspected bad spots on a drive. |
| Turn off mail and contacts sync | High |  | Mail, Calendar and People stop updating. |
| Turn off services for business and developers | Moderate | Heavy | App-V, UE-V, kiosk mode, keyboard filter, routing, SSH keys and shared PC mode. |
| Start more services only when needed | Moderate |  | Inventory, notifications, app setup, app permissions and Edge updates. Notifications can arrive late. Little speed gain. |
| Turn off the update health service | Moderate | Heavy | Microsoft can no longer repair Windows Update by itself. |
| Turn off the System Guard monitor | High |  | A security check. Windows can refuse the change. |

## Removal and cleanup

37 actions at the end of the same page. These have **no Undo**. Each runs on its own, asks again and is never in a preset. Deleting all restore points and turning off System Restore are left out on purpose.

| Action | Risk | Needs administrator | What to know |
|---|---|---|---|
| Empty the Recycle Bin | Moderate | No | Deletes everything in it for good, on every drive. |
| Delete your temporary files | Moderate | No | Files in use stay. Close programs first, some keep unsaved work there. |
| Delete the thumbnail cache | Low | No | Folders with pictures load slower once. |
| Delete crash files | Low | No | Error dumps of programs in your account. |
| Forget all folder views | Low | No | Every folder goes back to the default layout. |
| Clear your Start pins | Moderate | No | Keeps a copy next to the original file. Sign out to finish. |
| Clear your taskbar pins | Moderate | No | Removes every pinned app from the taskbar. Sign out to finish. |
| Open Terminal with PowerShell 7 | Low | No | Needs PowerShell 7 and Windows Terminal. Keeps a copy of your Terminal settings. |
| Delete Windows temporary files | Low | Yes | Files in use stay. |
| Delete prefetch files | Low | Yes | Programs start slower until Windows learns again. No speed gain. |
| Delete downloaded update files | Low | Yes | Windows downloads them again when needed. |
| Delete Windows error reports | Low | Yes | Problems from the past are harder to look up. |
| Remove replaced Windows components | Low | Yes | Takes several minutes. |
| Remove every replaced component | High | Yes | You can no longer uninstall updates that are installed now. Takes several minutes. |
| Run Disk Cleanup | High | Yes | Also removes the previous Windows version, so you cannot go back. Leaves your downloads and the Recycle Bin alone. |
| Free reserved storage now | Moderate | Yes | Updates can fail when the drive is full. Not possible while an update is pending. |
| Turn on System Restore | Low | Yes | Protects the Windows drive, so you can go back after a problem. |
| Decrypt the Windows drive | High | Yes | Turns off BitLocker. Anyone with the drive can read your files. Runs for hours in the background. |
| Remove Microsoft Edge | High | Yes | Deletes its profile, passwords and bookmarks on this PC. Links in some apps stop working and an update can bring it back. Install another browser first. Many Windows versions refuse this. |
| Remove OneDrive | High | Yes | Files kept only online stay online, but you cannot open them here. Check that syncing is finished first. |
| Remove Windows AI components | High | Yes | Copilot, Recall and AI packages. Windows can refuse some, and an update can bring them back. |
| Remove Xbox sign-in and overlays | High | Yes | Game Pass and many games can no longer sign in. Some AMD X3D processors need Game Bar for full speed. |
| Remove the Microsoft Store | High | Yes | Store apps stop updating and new ones cannot be installed. Hard to get back. |
| Remove Windows Terminal | Moderate | Yes | The old console window stays. |
| Remove smaller Windows apps | High | Yes | Dev Home, Family, Paint 3D, Surface Hub and cross-device features. Family Safety limits stop. |
| Remove more sponsored apps | Moderate | Yes | Games and trials some PCs come with, such as Asphalt 8, Cooking Fever and TuneIn. |
| Remove HP apps | High | Yes | Support, warranty, printer and firmware tools go too. |
| Remove Dell apps | High | Yes | Support, driver and warranty tools go too. |
| Remove Lenovo apps | High | Yes | Vantage controls battery limits, fan modes and firmware updates. |
| Remove ASUS apps | High | Yes | MyASUS controls battery limits and fan modes. |
| Remove Acer apps | High | Yes | Support and registration tools. |
| Remove MSI apps | High | Yes | MSI Center controls fans and lights. |
| Remove Samsung apps | High | Yes | Notes, gallery and device tools. Sync notes first. |
| Remove LG apps | High | Yes | The LG monitor app. |
| Remove old optional tools | Moderate | Yes | Steps Recorder, Quick Assist, WordPad, PowerShell ISE, Internet Explorer mode and the old Media Player. Add them back under Optional features if Windows still offers them. |
| Remove the classic Notepad | Moderate | Yes | The Store version stays, if you have it. |
| Remove the OpenSSH client and server | Moderate | Yes | Developer tools that use SSH stop. Add it back under Optional features. |

## Personal choices

Time zone, language, keyboard, region, wallpaper, accent color and lock screen picture open the matching page in Windows Settings.

## Still left out

| Method | Tools | Why |
|---|---|---|
| Block Adobe's activation servers | WinUtil | Mostly used to run Adobe apps without a license, and it downloads a list from the internet. Adobe's background services can be turned off above. |
| Build a custom Windows setup file | Winhance | It makes an installer and does not change a running PC. |
| Type in your own DNS address | Sparkle, Winhance | Eight tested providers are above. |
| Apply settings again after every Windows update | O&O ShutUp10++ Premium | Needs a program that always runs. |
| Run scripts from the internet | Several | The app only runs what is built into it. |
| Repair buttons inside the app | WinUtil | The repair and troubleshooting menus above open the tools Windows has. |

O&O ShutUp10++ is closed source. We matched its published feature list and cannot rule out a switch we do not know about.

## Sources

[Win11Debloat](https://github.com/Raphire/Win11Debloat) · [WinUtil](https://github.com/ChrisTitusTech/winutil) · [Winhance](https://github.com/memstechtips/Winhance) · [O&O ShutUp10++](https://www.oo-software.com/en/shutup10/features) · [Sparkle](https://github.com/thedogecraft/sparkle)
