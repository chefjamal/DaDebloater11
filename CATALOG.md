# Install apps

## 1.0.0

The 800 install entries are unchanged. The list is more compact, and Search everything finds apps from every page.

Windows apps that can be removed grew from 50 to 97. Light, Medium and Heavy offer up to 34, 67 and 97 of them, and every app is kept until you uncheck it. [Core/ProfileApps.cs](Core/ProfileApps.cs) is the source. Each app shows its risk. The Restore page brings an app back while Windows or the Microsoft Store still offers it.

## 0.39 preview

Under **Install apps**, choose **Uninstall** for the [356 supported IDs](Core/RemovalCatalog.cs). Use **Check installed** on selected entries first to make the optional **Last installed matches** filter available when there are compatible results. The list alone does not establish that anything is installed. Each removal triggers a new user-scope check after confirmation. No bulk uninstall, machine removals or automatic data recovery.

The 800 entries use 300 brand or publisher marks and 500 original line illustrations. Related releases can share a publisher mark. All artwork is embedded. No network icon downloads or generated initial badges are required.

## 0.38 local preview

[300 additional WinGet IDs](docs/catalog-038.md) bring the total to 800, including 622 tagged open source and 277 machine entries. The desktop uses local marks, illustrations and initials. Metadata review does not verify availability, installer safety or the price of connected services.

**App lists** offers Essentials, Gaming, Productivity, Development and Creative. Each stages five apps. Import and export use versioned JSON with catalog IDs only. Import replaces the selection after review. Retry stages incomplete items. Each queue still needs confirmation.

**Uninstall** is separate from optional Windows package recovery. The initial allowlist covers user installations of Discord, GitHub Desktop, Telegram Desktop and Visual Studio Code. One exact ID at a time, with an installed check and a separate confirmation. The vendor uninstaller can erase data. Decline elevation. There is no Undo for this operation.

## 0.34 artwork

The 500 install entries use 320 existing brand or publisher marks and 180 original illustrations in `Desktop/AppIllustrations.txt`. The app ships with this artwork and does not request icons over the network. The illustrations are visual identifiers only. Package ID and install scope remain the source of truth.

## 0.30 Install apps

[Browse all 500 apps](docs/catalog-030.md). The Open Source filter spans 322 entries across the existing categories. There are 219 machine-scope entries. Each installation still requires review. Brand and publisher symbols are bundled locally where available, with a category icon for the remaining rows. 320 of the 500 entries have a brand or publisher symbol.


## 0.26 local preview

The local catalog has 537 exact WinGet IDs, including 240 machine-scope entries. The 279 additions use cached and newly retrieved Microsoft WinGet installer metadata. The tests validate argument construction and queue behavior. Availability, installer behavior and rollback remain pending Windows 11 validation. See [the full 0.26 list](docs/catalog-026.md). The published 0.19 lists below remain available for the public download.


## 0.19 preview

Optimize shows individual settings. Customize, startup and Privacy use labeled status indicators where available. PC Info shows capacity and named hardware, with common generic device descriptions excluded. Tools groups shortcuts and manual guidance by task.

## 0.18 desktop controls
**App inventory → Startup and Start menu** manages recognized current-user Run approvals, separately from uninstalling software. [StartupCatalog](Core/ShellChanges.cs) has 39 exact registration names, including alternate names for some apps. Other sources remain read-only. App rows use Details for identity, publisher, dependency and risk information. Install apps displays scope on every row and exact IDs in search, tooltips and confirmation.

## Optional app removal · 0.16
The [fixed catalog](Core/ProfileApps.cs) lists exact identifiers, local data risks and Store links. A check in **Choose apps to keep** protects that app. All eligible packages are initially kept unless already selected for removal. Only healthy current-user Store packages with verified identity and dependencies qualify. Desktop installers, sign-in entries, Start pins and provisioned apps are separate. A reinstallation cannot restore local app data.

- **Light** includes Microsoft News, MSN Weather, Windows Tips, Microsoft 365 Copilot hub, MSN Money, TikTok, Instagram, Facebook, Netflix, Spotify, Prime Video, Disney+, LinkedIn, Pinterest, Candy Crush Saga, Candy Crush Soda Saga.
- **Medium additions** includes Microsoft Solitaire Collection, Feedback Hub, Microsoft Copilot, Get Help, Phone Link, 3D Viewer, Teams personal, Microsoft Teams, Quick Assist, Power Automate, Microsoft Journal, WhatsApp, Adobe Express, Adobe Photoshop Express, Microsoft Whiteboard, Microsoft Messaging.
- **Heavy additions** includes Microsoft To Do, Microsoft Clipchamp, Outlook for Windows, People, Sticky Notes, OneNote for Windows, Media Player, Movies & TV, Sound Recorder, Clock, Camera, Photos, Paint, Snipping Tool, Calculator, Notepad, Xbox app, Windows Scan.

48 Store IDs matched Microsoft catalog metadata. The two Teams variants use family links and may require manual recovery from Store Library. Reinstalling a different family does not fulfill the original receipt.

## Software installation

0.15 includes 146 catalog matches with locally bundled brand or publisher artwork from [Simple Icons](https://github.com/simple-icons/simple-icons) versions 11.15.0, 13.21.0 and 16.41.0 ([CC0 and brand rights](https://github.com/simple-icons/simple-icons/blob/develop/DISCLAIMER.md)). Other entries use letter tiles. The installed inventory also requests local Store package logos from Windows. Check the package ID and installation scope before confirming.


[Back to setup](README.md) · [Queue instructions](README.md#whats-inside)

In 0.14 choose **Check installed** for a [WinGet list](https://learn.microsoft.com/en-us/windows/package-manager/winget/list) query or **Update** for a [WinGet upgrade](https://learn.microsoft.com/en-us/windows/package-manager/winget/upgrade) of selected entries. A different installation scope may prevent a match. Updates can contact publishers and run installers. Profile Undo cannot reverse them.

The 0.19 preview includes 258 entries, up from 223 in 0.11. Steam and portable VLC appear first. All 35 additions were checked against Microsoft package metadata only. Each ID links to the corresponding WinGet manifests. Versions and hosts can change.

**All users** indicates machine scope. Review the extra confirmation, then check Windows prompts yourself. Decline unexpected requests. Removing software is a separate action in Windows Settings.

| Browse by category | | |
|---|---|---|
| [AI tools (18)](#ai-tools-18) | [Browsers (14)](#browsers-14) | [Communication (18)](#communication-18) |
| [Design & photos (19)](#design--photos-19) | [Desktop tools (19)](#desktop-tools-19) | [Development (51)](#development-51) |
| [Files (21)](#files-21) | [Gaming (26)](#gaming-26) | [Music & video (17)](#music--video-17) |
| [Passwords (5)](#passwords-5) | [Productivity (24)](#productivity-24) | [Terminal & CLI (26)](#terminal--cli-26) |

## AI tools (18)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Antigravity|[Google.Antigravity](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/Antigravity)|User setup|storage.googleapis.com|
|ChatGPT|[OpenAI.ChatGPT](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenAI/ChatGPT)|msix|persistent.oaistatic.com|
|Cherry Studio|[kangfenmao.CherryStudio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/kangfenmao/CherryStudio)|User setup|github.com|
|Claude|[Anthropic.Claude](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anthropic/Claude)|User setup|downloads.claude.ai|
|Claude Code|[Anthropic.ClaudeCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anthropic/ClaudeCode)|portable|downloads.claude.ai|
|Cline|[Cline.ClineDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Cline/ClineDesktop)|User setup|github.com|
|Codex CLI|[OpenAI.Codex](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenAI/Codex)|portable|github.com|
|Cursor|[Anysphere.Cursor](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anysphere/Cursor)|User setup|downloads.cursor.com|
|GitHub Copilot CLI|[GitHub.Copilot](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/Copilot)|portable|github.com|
|Jan|[Jan.Jan](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/Jan/Jan)|User setup|github.com|
|Kiro|[Amazon.Kiro](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Amazon/Kiro)|User setup|prod.download.desktop.kiro.dev|
|LM Studio|[ElementLabs.LMStudio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/ElementLabs/LMStudio)|User setup|installers.lmstudio.ai|
|Msty|[CloudStack.Msty](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CloudStack/Msty)|User setup|assets.msty.app|
|Ollama|[Ollama.Ollama](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Ollama/Ollama)|User setup|github.com|
|OpenCode|[Anomaly.OpenCode.Desktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode/Desktop)|User setup|opencode.ai|
|OpenCode CLI|[Anomaly.OpenCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode)|portable|github.com|
|Tabby AI|[TabbyML.Tabby](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TabbyML/Tabby)|portable|github.com|
|Trae|[ByteDance.Trae](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/ByteDance/Trae)|User setup|lf-cdn.trae.ai|

## Browsers (14)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Arc|[TheBrowserCompany.Arc](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TheBrowserCompany/Arc)|msix|releases.arc.net|
|Brave|[Brave.Brave](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Brave/Brave)|User setup|github.com|
|Chromium|[Hibbiki.Chromium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hibbiki/Chromium)|User setup|github.com|
|DuckDuckGo|[DuckDuckGo.DesktopBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DuckDuckGo/DesktopBrowser)|msix|windows-cdn.duck.com|
|Firefox|[Mozilla.Firefox.MSIX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Mozilla/Firefox/MSIX)|msix|download-installer.cdn.mozilla.net|
|Google Chrome|[Google.Chrome.EXE](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/Chrome/EXE)|User setup|dl.google.com|
|Helium|[ImputNet.Helium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/ImputNet/Helium)|User setup|github.com|
|Mullvad Browser|[MullvadVPN.MullvadBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MullvadVPN/MullvadBrowser)|User setup|github.com|
|Opera|[Opera.Opera](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Opera/Opera)|User setup|get.geo.opera.com|
|Opera GX|[Opera.OperaGX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Opera/OperaGX)|User setup|get.geo.opera.com|
|Thorium Browser|[Alex313031.Thorium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Alex313031/Thorium)|User setup|github.com|
|Tor Browser|[TorProject.TorBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TorProject/TorBrowser)|User setup|archive.torproject.org|
|ungoogled-chromium|[eloston.ungoogled-chromium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eloston/ungoogled-chromium)|User setup|github.com|
|Vivaldi|[Vivaldi.Vivaldi](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Vivaldi/Vivaldi)|User setup|downloads.vivaldi.com|

## Communication (18)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Beeper|[Beeper.Beeper](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Beeper/Beeper)|User setup|beeper-desktop.download.beeper.com|
|Caprine|[Caprine.Caprine](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Caprine/Caprine)|User setup|github.com|
|DeltaChat|[DeltaChat.DeltaChat](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DeltaChat/DeltaChat)|User setup|download.delta.chat|
|Discord|[Discord.Discord](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Discord/Discord)|User setup|stable.dl2.discordapp.net|
|Element|[Element.Element](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/Element/Element)|User setup|packages.element.io|
|eM Client|[eMClient.eMClient](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eMClient/eMClient)|msix|cdn-dist.emclient.com|
|Franz|[StefanMalzner.Franz](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/StefanMalzner/Franz)|User setup|github.com|
|Mailspring|[Foundry376.Mailspring](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Foundry376/Mailspring)|User setup|github.com|
|Microsoft Teams|[Microsoft.Teams](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Teams)|portable|teamsinstaller.public.onecdn.static.microsoft|
|Proton Mail|[Proton.ProtonMail](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonMail)|User setup|proton.me|
|Session|[Session.Session](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Session/Session)|User setup|github.com|
|Signal|[OpenWhisperSystems.Signal](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenWhisperSystems/Signal)|User setup|updates.signal.org|
|Slack|[SlackTechnologies.Slack](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SlackTechnologies/Slack)|User setup|downloads.slack-edge.com|
|TeamSpeak 3 Client|[TeamSpeakSystems.TeamSpeakClient](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TeamSpeakSystems/TeamSpeakClient)|User setup|files.teamspeak-services.com|
|Telegram Desktop|[Telegram.TelegramDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/Telegram/TelegramDesktop)|User setup|github.com|
|Thunderbird|[Mozilla.Thunderbird](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Mozilla/Thunderbird)|All users · Admin|download-installer.cdn.mozilla.net|
|Wire|[wire.wire](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/wire/wire)|User setup|github.com|
|Zulip|[Zulip.Zulip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/Zulip/Zulip)|User setup|github.com|

## Design & photos (19)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Affinity|[Canva.Affinity](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Canva/Affinity)|msix|affinity-update.serif.com|
|Blender|[BlenderFoundation.Blender](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/BlenderFoundation/Blender)|All users · Admin|download.blender.org|
|Canva|[Canva.Canva](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Canva/Canva)|User setup|desktop-release.canva.com|
|darktable|[darktable.darktable](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/darktable/darktable)|User setup|github.com|
|Figma|[Figma.Figma](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Figma/Figma)|User setup|desktop.figma.com|
|FreeCAD|[FreeCAD.FreeCAD](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/FreeCAD/FreeCAD)|User setup|github.com|
|G'MIC-Qt for GIMP|[GreycLab.GMIC-Qt.GIMP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GreycLab/GMIC-Qt/GIMP)|User setup|gmic.eu|
|GIMP|[GIMP.GIMP.3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GIMP/GIMP/3)|User setup|download.gimp.org|
|Greenshot|[Greenshot.Greenshot](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Greenshot/Greenshot)|User setup|github.com|
|ImageGlass|[DuongDieuPhap.ImageGlass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DuongDieuPhap/ImageGlass)|msix|github.com|
|Inkscape|[Inkscape.Inkscape](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/Inkscape/Inkscape)|All users · Admin|media.inkscape.org|
|KiCad|[KiCad.KiCad](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KiCad/KiCad)|User setup|github.com|
|Krita|[KDE.Krita](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Krita)|All users · Admin|download.kde.org|
|paint.net|[dotPDN.PaintDotNet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dotPDN/PaintDotNet)|portable|github.com|
|PhotoDemon|[tannerhelland.PhotoDemon](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/tannerhelland/PhotoDemon)|portable|github.com|
|PicPick|[NGWIN.PicPick](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/NGWIN/PicPick)|portable|download.picpick.net|
|ShareX|[ShareX.ShareX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/ShareX/ShareX)|User setup|github.com|
|Snipaste|[liule.Snipaste](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/liule/Snipaste)|portable|download.snipaste.com|
|XnView MP|[XnSoft.XnViewMP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/XnSoft/XnViewMP)|portable|download.xnview.com|

## Desktop tools (19)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AltSnap|[AltSnap.AltSnap](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AltSnap/AltSnap)|User setup|github.com|
|AutoHotkey|[AutoHotkey.AutoHotkey](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AutoHotkey/AutoHotkey)|User setup|github.com|
|Cinebench R23|[Maxon.CinebenchR23](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Maxon/CinebenchR23)|portable|installer.maxon.net|
|CPU-Z|[CPUID.CPU-Z](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CPUID/CPU-Z)|All users · Admin|download.cpuid.com|
|CrystalDiskInfo|[CrystalDewWorld.CrystalDiskInfo](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CrystalDewWorld/CrystalDiskInfo)|All users · Admin|sourceforge.net|
|CrystalDiskMark|[CrystalDewWorld.CrystalDiskMark](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CrystalDewWorld/CrystalDiskMark)|All users · Admin|sourceforge.net|
|f.lux|[flux.flux](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/flux/flux)|User setup|justgetflux.com|
|fastfetch|[Fastfetch-cli.Fastfetch](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Fastfetch-cli/Fastfetch)|portable|github.com|
|Flow Launcher|[Flow-Launcher.Flow-Launcher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Flow-Launcher/Flow-Launcher)|User setup|github.com|
|GPU-Z|[TechPowerUp.GPU-Z](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TechPowerUp/GPU-Z)|All users · Admin|us1-dl.techpowerup.com|
|HWiNFO|[REALiX.HWiNFO](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/REALiX/HWiNFO)|All users · Admin|www.sac.sk|
|HWMonitor|[CPUID.HWMonitor](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CPUID/HWMonitor)|All users · Admin|download.cpuid.com|
|ModernFlyouts (Preview)|[ModernFlyouts.ModernFlyouts](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/ModernFlyouts/ModernFlyouts)|User setup|github.com|
|PowerToys|[Microsoft.PowerToys](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/PowerToys)|User setup|github.com|
|Process Explorer|[Microsoft.Sysinternals.ProcessExplorer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Sysinternals/ProcessExplorer)|portable|download.sysinternals.com|
|Process Monitor|[Microsoft.Sysinternals.ProcessMonitor](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Sysinternals/ProcessMonitor)|portable|download.sysinternals.com|
|TranslucentTB|[CharlesMilette.TranslucentTB](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CharlesMilette/TranslucentTB)|msix|github.com|
|Twinkle Tray|[xanderfrangos.twinkletray](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/xanderfrangos/twinkletray)|User setup|github.com|
|ueli|[OliverSchwendener.ueli](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OliverSchwendener/ueli)|User setup|github.com|

## Development (51)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|.NET 10 SDK|[Microsoft.DotNet.SDK.10](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/DotNet/SDK/10)|All users · Admin|download.microsoft.com|
|Anaconda3|[Anaconda.Anaconda3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anaconda/Anaconda3)|User setup|repo.anaconda.com|
|Beekeeper Studio|[beekeeper-studio.beekeeper-studio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/beekeeper-studio/beekeeper-studio)|User setup|github.com|
|Bruno|[Bruno.Bruno](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bruno/Bruno)|User setup|github.com|
|Bun|[Oven-sh.Bun](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Oven-sh/Bun)|portable|github.com|
|CMake|[Kitware.CMake](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/Kitware/CMake)|portable|github.com|
|DBeaver|[DBeaver.DBeaver.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DBeaver/DBeaver/Community)|User setup|github.com|
|delta|[dandavison.delta](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dandavison/delta)|portable|github.com|
|Deno|[DenoLand.Deno](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DenoLand/Deno)|portable|github.com|
|Docker Desktop|[Docker.DockerDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Docker/DockerDesktop)|All users · Admin|desktop.docker.com|
|Fast Node Manager|[Schniz.fnm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Schniz/fnm)|portable|github.com|
|Fork|[Fork.Fork](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Fork/Fork)|User setup|cdn.fork.dev|
|Git for Windows|[Git.Git](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Git/Git)|User setup|github.com|
|GitHub CLI|[GitHub.cli](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/cli)|portable|github.com|
|GitHub Desktop|[GitHub.GitHubDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/GitHubDesktop)|User setup|desktop.githubusercontent.com|
|GitKraken|[Axosoft.GitKraken](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Axosoft/GitKraken)|User setup|api.gitkraken.dev|
|Helix|[Helix.Helix](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Helix/Helix)|portable|github.com|
|Hugo (Extended)|[Hugo.Hugo.Extended](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hugo/Hugo/Extended)|portable|github.com|
|Insomnia|[Insomnia.Insomnia](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/Insomnia/Insomnia)|User setup|github.com|
|IntelliJ IDEA Community Edition|[JetBrains.IntelliJIDEA.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/IntelliJIDEA/Community)|User setup|download.jetbrains.com|
|JetBrains Rider|[JetBrains.Rider](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/Rider)|User setup|download.jetbrains.com|
|JetBrains Toolbox|[JetBrains.Toolbox](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/Toolbox)|User setup|download.jetbrains.com|
|Just|[Casey.Just](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Casey/Just)|portable|github.com|
|Kate|[KDE.Kate](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Kate)|User setup|cdn.kde.org|
|lazygit|[JesseDuffield.lazygit](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JesseDuffield/lazygit)|portable|github.com|
|Meld|[Meld.Meld](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Meld/Meld)|User setup|gitlab.gnome.org|
|Miniconda3|[Anaconda.Miniconda3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anaconda/Miniconda3)|User setup|repo.anaconda.com|
|Node.js|[OpenJS.NodeJS](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenJS/NodeJS)|portable|nodejs.org|
|Node.js LTS|[OpenJS.NodeJS.LTS](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenJS/NodeJS/LTS)|All users · Admin|nodejs.org|
|Notepad++|[Notepad++.Notepad++](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notepad++/Notepad++)|portable|github.com|
|NuGet|[Microsoft.NuGet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/NuGet)|portable|dist.nuget.org|
|pgAdmin 4|[PostgreSQL.pgAdmin](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PostgreSQL/pgAdmin)|User setup|ftp.postgresql.org|
|pnpm|[pnpm.pnpm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/pnpm/pnpm)|portable|github.com|
|Postman|[Postman.Postman](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Postman/Postman)|User setup|dl.pstmn.io|
|PyCharm Community Edition|[JetBrains.PyCharm.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/PyCharm/Community)|User setup|download.jetbrains.com|
|Python 3.13|[Python.Python.3.13](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Python/Python/3/13)|User setup|www.python.org|
|Python 3.14|[Python.Python.3.14](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Python/Python/3/14)|User setup|www.python.org|
|Ruby 4.0|[RubyInstallerTeam.Ruby.4.0](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RubyInstallerTeam/Ruby/4/0)|User setup|github.com|
|Sourcetree|[Atlassian.Sourcetree](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Atlassian/Sourcetree)|User setup|product-downloads.atlassian.com|
|SQLite|[SQLite.SQLite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SQLite/SQLite)|portable|www.sqlite.org|
|Sublime Merge|[SublimeHQ.SublimeMerge.Portable](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SublimeHQ/SublimeMerge/Portable)|portable|download.sublimetext.com|
|uv|[astral-sh.uv](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/astral-sh/uv)|portable|github.com|
|Vim|[vim.vim](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/vim/vim)|User setup|github.com|
|VirtualBox|[Oracle.VirtualBox](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Oracle/VirtualBox)|All users · Admin|download.virtualbox.org|
|Visual Studio 2022 Community|[Microsoft.VisualStudio.2022.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VisualStudio/2022/Community)|All users · Admin|download.microsoft.com|
|Visual Studio Code|[Microsoft.VisualStudioCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VisualStudioCode)|User setup|vscode.download.prss.microsoft.com|
|VSCodium|[VSCodium.VSCodium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/VSCodium/VSCodium)|User setup|github.com|
|WebStorm|[JetBrains.WebStorm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/WebStorm)|User setup|download.jetbrains.com|
|Wireshark|[WiresharkFoundation.Wireshark](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WiresharkFoundation/Wireshark)|All users · Admin|2.na.dl.wireshark.org|
|Zed|[ZedIndustries.Zed](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/ZedIndustries/Zed)|User setup|github.com|
|Zig|[zig.zig](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/zig/zig)|portable|ziglang.org|

## Files (21)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|7-Zip|[7zip.7zip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/7/7zip/7zip)|All users · Admin|github.com|
|AB Download Manager|[amir1376.ABDownloadManager](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/amir1376/ABDownloadManager)|User setup|github.com|
|aria2|[aria2.aria2](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/aria2/aria2)|portable|github.com|
|Everything|[voidtools.Everything](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/voidtools/Everything)|portable|www.voidtools.com|
|Files|[FilesCommunity.Files](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/FilesCommunity/Files)|msix|cdn.files.community|
|Free Download Manager|[SoftDeluxe.FreeDownloadManager](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SoftDeluxe/FreeDownloadManager)|User setup|files2.freedownloadmanager.org|
|Microsoft OneDrive|[Microsoft.OneDrive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/OneDrive)|User setup|oneclient.sfx.ms|
|NanaZip|[M2Team.NanaZip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/M2Team/NanaZip)|msix|github.com|
|PeaZip|[Giorgiotani.Peazip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Giorgiotani/Peazip)|portable|github.com|
|Proton Drive|[Proton.ProtonDrive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonDrive)|User setup|proton.me|
|qBittorrent|[qBittorrent.qBittorrent](https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/qBittorrent/qBittorrent)|All users · Admin|sourceforge.net|
|QuickLook|[QL-Win.QuickLook](https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/QL-Win/QuickLook)|User setup|github.com|
|Rclone|[Rclone.Rclone](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/Rclone/Rclone)|portable|github.com|
|restic|[restic.restic](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/restic/restic)|portable|github.com|
|SpaceSniffer|[UderzoSoftware.SpaceSniffer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/u/UderzoSoftware/SpaceSniffer)|portable|www.uderzo.it|
|Syncthing|[Syncthing.Syncthing](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Syncthing/Syncthing)|portable|github.com|
|SyncthingTray|[itsnateai.SyncthingTray](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/itsnateai/SyncthingTray)|portable|github.com|
|Total Commander|[Ghisler.TotalCommander](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Ghisler/TotalCommander)|User setup|totalcommander.ch|
|WinMerge|[WinMerge.WinMerge](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinMerge/WinMerge)|User setup|github.com|
|WinRAR|[RARLab.WinRAR](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RARLab/WinRAR)|All users · Admin|www.rarlab.com|
|WinSCP|[WinSCP.WinSCP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinSCP/WinSCP)|User setup|sourceforge.net|

## Gaming (26)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|0 A.D.|[WildfireGames.0AD](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WildfireGames/0AD)|User setup|releases.wildfiregames.com|
|ATLauncher|[ATLauncher.ATLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/ATLauncher/ATLauncher)|User setup|atlauncher.com|
|Cemu|[Cemu.Cemu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Cemu/Cemu)|portable|github.com|
|CurseForge|[Overwolf.CurseForge](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Overwolf/CurseForge)|User setup|curseforge.overwolf.com|
|DuckStation|[Stenzek.DuckStation](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Stenzek/DuckStation)|portable|github.com|
|EA app|[ElectronicArts.EADesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/ElectronicArts/EADesktop)|All users · Admin|origin-a.akamaihd.net|
|Epic Games Launcher|[EpicGames.EpicGamesLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/EpicGames/EpicGamesLauncher)|All users · Admin|epicgames-download1.akamaized.net|
|GDLauncher|[GorillaDevs.GDLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GorillaDevs/GDLauncher)|User setup|github.com|
|GOG Galaxy|[GOG.Galaxy](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GOG/Galaxy)|All users · Admin|content-system.gog.com|
|Heroic Games Launcher|[HeroicGamesLauncher.HeroicGamesLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/HeroicGamesLauncher/HeroicGamesLauncher)|User setup|github.com|
|itch.io|[ItchIo.Itch](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/ItchIo/Itch)|User setup|broth.itch.zone|
|Logitech G HUB|[Logitech.GHUB](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/Logitech/GHUB)|All users · Admin|download01.logi.com|
|Modrinth App|[Modrinth.ModrinthApp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Modrinth/ModrinthApp)|User setup|launcher-files.modrinth.com|
|MultiMC|[MultiMC.MultiMC](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MultiMC/MultiMC)|portable|files.multimc.org|
|NVIDIA GeForce NOW|[Nvidia.GeForceNow](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Nvidia/GeForceNow)|User setup|ota-downloads.nvidia.com|
|osu! (lazer)|[ppy.osu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/ppy/osu)|User setup|github.com|
|Paradox Launcher|[ParadoxInteractive.ParadoxLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/ParadoxInteractive/ParadoxLauncher)|User setup|launcher.paradoxinteractive.com|
|Parsec|[Parsec.Parsec](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Parsec/Parsec)|User setup|builds.parsec.app|
|Playnite|[Playnite.Playnite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Playnite/Playnite)|User setup|github.com|
|PPSSPP|[PPSSPPTeam.PPSSPP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PPSSPPTeam/PPSSPP)|portable|github.com|
|Prism Launcher|[PrismLauncher.PrismLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PrismLauncher/PrismLauncher)|User setup|github.com|
|Roblox Player|[Roblox.Roblox](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/Roblox/Roblox)|portable|setup.rbxcdn.com|
|RuneLite|[RuneLite.RuneLite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RuneLite/RuneLite)|User setup|github.com|
|Steam|[Valve.Steam](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Valve/Steam)|All users · Admin|cdn.akamai.steamstatic.com|
|SteelSeries GG|[SteelSeries.GG](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SteelSeries/GG)|All users · Admin|engine.steelseriescdn.com|
|Ubisoft Connect|[Ubisoft.Connect](https://github.com/microsoft/winget-pkgs/tree/master/manifests/u/Ubisoft/Connect)|All users · Admin|static3.cdn.ubi.com|

## Music & video (17)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AIMP|[AIMP.AIMP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AIMP/AIMP)|All users · Admin|aimp.ru|
|Deezer|[Deezer.Deezer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Deezer/Deezer)|User setup|www.deezer.com|
|EarTrumpet|[File-New-Project.EarTrumpet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/File-New-Project/EarTrumpet)|appx|install.eartrumpet.app|
|FFmpeg|[Gyan.FFmpeg](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Gyan/FFmpeg)|portable|github.com|
|foobar2000|[PeterPawlowski.foobar2000](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PeterPawlowski/foobar2000)|All users · Admin|www.foobar2000.org|
|HandBrake|[HandBrake.HandBrake](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/HandBrake/HandBrake)|All users · Admin|github.com|
|Kdenlive|[KDE.Kdenlive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Kdenlive)|User setup|download.kde.org|
|Kodi|[XBMCFoundation.Kodi](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/XBMCFoundation/Kodi)|User setup|mirrors.kodi.tv|
|LosslessCut|[ch.LosslessCut](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/ch/LosslessCut)|portable|github.com|
|MPC-QT|[mpc-qt.mpc-qt](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/mpc-qt/mpc-qt)|portable|github.com|
|OBS Studio|[OBSProject.OBSStudio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OBSProject/OBSStudio)|All users · Admin|github.com|
|Qobuz|[Qobuz.Qobuz](https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/Qobuz/Qobuz)|User setup|desktop.qobuz.com|
|Spotify|[Spotify.Spotify](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Spotify/Spotify)|User setup|download.scdn.co|
|Stremio|[Stremio.Stremio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Stremio/Stremio)|User setup|dl.strem.io|
|TIDAL|[TIDALMusicAS.TIDAL](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TIDALMusicAS/TIDAL)|User setup|download.tidal.com|
|VLC media player|[VideoLAN.VLC](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/VideoLAN/VLC)|portable|download.videolan.org|
|yt-dlp|[yt-dlp.yt-dlp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/y/yt-dlp/yt-dlp)|portable|github.com|

## Passwords (5)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Bitwarden|[Bitwarden.Bitwarden](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bitwarden/Bitwarden)|User setup|github.com|
|Bitwarden CLI|[Bitwarden.CLI](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bitwarden/CLI)|portable|github.com|
|KeePass|[DominikReichl.KeePass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DominikReichl/KeePass)|All users · Admin|sourceforge.net|
|NordPass|[NordSecurity.NordPass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/NordSecurity/NordPass)|User setup|downloads.npass.app|
|Proton Pass|[Proton.ProtonPass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonPass)|msix|proton.me|

## Productivity (24)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AFFiNE|[ToEverything.AFFiNE](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/ToEverything/AFFiNE)|User setup|github.com|
|Asana|[Asana.Asana](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Asana/Asana)|User setup|desktop-downloads.asana.com|
|ClickUp|[ClickUp.ClickUp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/ClickUp/ClickUp)|User setup|download.todesktop.com|
|Foxit PDF Reader|[Foxit.FoxitReader](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Foxit/FoxitReader)|All users · Admin|cdn01.foxitsoftware.com|
|Freeplane|[Freeplane.Freeplane](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Freeplane/Freeplane)|User setup|sourceforge.net|
|Joplin|[Joplin.Joplin](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/Joplin/Joplin)|User setup|github.com|
|LibreOffice|[TheDocumentFoundation.LibreOffice](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TheDocumentFoundation/LibreOffice)|All users · Admin|download.documentfoundation.org|
|Logseq|[Logseq.Logseq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/Logseq/Logseq)|User setup|github.com|
|MarkText|[MarkText.MarkText](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MarkText/MarkText)|User setup|github.com|
|Notepads|[JackieLiu.NotepadsApp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JackieLiu/NotepadsApp)|msix|github.com|
|Notesnook|[Streetwriters.Notesnook](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Streetwriters/Notesnook)|User setup|github.com|
|Notion|[Notion.Notion](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notion/Notion)|User setup|desktop-release.notion-static.com|
|Notion Calendar|[Notion.NotionCalendar](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notion/NotionCalendar)|User setup|calendar-desktop-release.notion-static.com|
|Obsidian|[Obsidian.Obsidian](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Obsidian/Obsidian)|User setup|github.com|
|Okular|[KDE.Okular](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Okular)|User setup|cdn.kde.org|
|PDF Arranger|[PDFArranger.PDFArranger](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PDFArranger/PDFArranger)|User setup|github.com|
|QOwnNotes|[pbek.QOwnNotes](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/pbek/QOwnNotes)|portable|github.com|
|SiYuan|[B3log.SiYuan](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/B3log/SiYuan)|User setup|github.com|
|Sumatra PDF|[SumatraPDF.SumatraPDF](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SumatraPDF/SumatraPDF)|User setup|www.sumatrapdfreader.org|
|Thorium Reader|[EDRLab.Thorium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/EDRLab/Thorium)|User setup|github.com|
|Todoist|[Doist.Todoist](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Doist/Todoist)|User setup|electron-dl.todoist.net|
|Xmind|[Xmind.Xmind](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/Xmind/Xmind)|User setup|www.xmind.app|
|Xournal++|[Xournal++.Xournal++](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/Xournal++/Xournal++)|User setup|github.com|
|Zettlr|[Zettlr.Zettlr](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/Zettlr/Zettlr)|User setup|github.com|

## Terminal & CLI (26)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|bat|[sharkdp.bat](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/sharkdp/bat)|portable|github.com|
|cURL|[cURL.cURL](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/cURL/cURL)|portable|curl.se|
|Dust|[bootandy.dust](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/bootandy/dust)|portable|github.com|
|eza|[eza-community.eza](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eza-community/eza)|portable|github.com|
|fd|[sharkdp.fd](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/sharkdp/fd)|portable|github.com|
|fzf|[junegunn.fzf](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/junegunn/fzf)|portable|github.com|
|HashiCorp Terraform|[Hashicorp.Terraform](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hashicorp/Terraform)|portable|releases.hashicorp.com|
|Helm|[Helm.Helm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Helm/Helm)|portable|get.helm.sh|
|Hyper|[Vercel.Hyper](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Vercel/Hyper)|User setup|github.com|
|jq|[jqlang.jq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/jqlang/jq)|portable|github.com|
|k9s|[Derailed.k9s](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Derailed/k9s)|portable|github.com|
|Kubernetes CLI|[Kubernetes.kubectl](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/Kubernetes/kubectl)|portable|dl.k8s.io|
|Lazydocker|[JesseDuffield.Lazydocker](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JesseDuffield/Lazydocker)|portable|github.com|
|Oh My Posh|[JanDeDobbeleer.OhMyPosh](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JanDeDobbeleer/OhMyPosh)|appx|github.com|
|OpenTofu|[OpenTofu.Tofu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenTofu/Tofu)|portable|github.com|
|procs|[dalance.procs](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dalance/procs)|portable|github.com|
|PuTTY|[PuTTY.PuTTY](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PuTTY/PuTTY)|portable|the.earth.li|
|starship|[Starship.Starship](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Starship/Starship)|portable|github.com|
|Tabby Terminal|[Eugeny.Tabby](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/Eugeny/Tabby)|User setup|github.com|
|Termius|[Termius.Termius](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/Termius/Termius)|User setup|autoupdate.termius.com|
|watchexec|[watchexec.watchexec](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/watchexec/watchexec)|portable|github.com|
|Wget|[JernejSimoncic.Wget](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JernejSimoncic/Wget)|portable|eternallybored.org|
|Windows Terminal|[Microsoft.WindowsTerminal](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/WindowsTerminal)|User setup|github.com|
|WindTerm|[kingToolbox.WindTerm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/kingToolbox/WindTerm)|portable|github.com|
|yq|[MikeFarah.yq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MikeFarah/yq)|portable|github.com|
|zoxide|[ajeetdsouza.zoxide](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/ajeetdsouza/zoxide)|portable|github.com|
