# Install apps

[Back to the download and setup guide](README.md) · [How to install a batch](README.md#install-apps)

The portable preview includes 223 apps. Search by app name, category, format or package ID. Select multiple apps for one queue confirmation or install just one. All requests use user scope. Decline any elevation prompt. WinGet may reject a package if its installer has changed. See [test coverage](QA.md) for the limits of validation.

| Browse by category | | |
|---|---|---|
| [AI tools (18)](#ai-tools-18) | [Browsers (14)](#browsers-14) | [Communication (17)](#communication-17) |
| [Design & photos (16)](#design--photos-16) | [Desktop tools (13)](#desktop-tools-13) | [Development (44)](#development-44) |
| [Files (18)](#files-18) | [Gaming (18)](#gaming-18) | [Music & video (13)](#music--video-13) |
| [Passwords (4)](#passwords-4) | [Productivity (22)](#productivity-22) | [Terminal & CLI (26)](#terminal--cli-26) |

Select an ID below to inspect Microsoft's package metadata. To install, open **Install apps** in DaDebloater11 and search for the name or ID. The expected host is where the publisher usually provides the download. Redirects and package versions can change.

## AI tools (18)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Antigravity|[Google.Antigravity](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/Antigravity)|User setup|storage.googleapis.com|
|ChatGPT|[OpenAI.ChatGPT](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenAI/ChatGPT)|MSIX|persistent.oaistatic.com|
|Cherry Studio|[kangfenmao.CherryStudio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/kangfenmao/CherryStudio)|User setup|github.com|
|Claude|[Anthropic.Claude](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anthropic/Claude)|User setup|downloads.claude.ai|
|Claude Code|[Anthropic.ClaudeCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anthropic/ClaudeCode)|Portable|downloads.claude.ai|
|Cline|[Cline.ClineDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Cline/ClineDesktop)|User setup|github.com|
|Codex CLI|[OpenAI.Codex](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenAI/Codex)|Portable|github.com|
|Cursor|[Anysphere.Cursor](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anysphere/Cursor)|User setup|downloads.cursor.com|
|GitHub Copilot CLI|[GitHub.Copilot](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/Copilot)|Portable|github.com|
|Jan|[Jan.Jan](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/Jan/Jan)|User setup|github.com|
|Kiro|[Amazon.Kiro](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Amazon/Kiro)|User setup|prod.download.desktop.kiro.dev|
|LM Studio|[ElementLabs.LMStudio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/ElementLabs/LMStudio)|User setup|installers.lmstudio.ai|
|Msty|[CloudStack.Msty](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CloudStack/Msty)|User setup|assets.msty.app|
|Ollama|[Ollama.Ollama](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Ollama/Ollama)|User setup|github.com|
|OpenCode|[Anomaly.OpenCode.Desktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode/Desktop)|User setup|opencode.ai|
|OpenCode CLI|[Anomaly.OpenCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode)|Portable|github.com|
|Tabby AI|[TabbyML.Tabby](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TabbyML/Tabby)|Portable|github.com|
|Trae|[ByteDance.Trae](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/ByteDance/Trae)|User setup|lf-cdn.trae.ai|

## Browsers (14)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Arc|[TheBrowserCompany.Arc](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TheBrowserCompany/Arc)|MSIX|releases.arc.net|
|Brave|[Brave.Brave](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Brave/Brave)|User setup|github.com|
|Chromium|[Hibbiki.Chromium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hibbiki/Chromium)|User setup|github.com|
|DuckDuckGo|[DuckDuckGo.DesktopBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DuckDuckGo/DesktopBrowser)|MSIX|windows-cdn.duck.com|
|Firefox|[Mozilla.Firefox.MSIX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Mozilla/Firefox/MSIX)|MSIX|download-installer.cdn.mozilla.net|
|Google Chrome|[Google.Chrome.EXE](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/Chrome/EXE)|User setup|dl.google.com|
|Helium|[ImputNet.Helium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/ImputNet/Helium)|User setup|github.com|
|Mullvad Browser|[MullvadVPN.MullvadBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MullvadVPN/MullvadBrowser)|User setup|github.com|
|Opera|[Opera.Opera](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Opera/Opera)|User setup|get.geo.opera.com|
|Opera GX|[Opera.OperaGX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Opera/OperaGX)|User setup|get.geo.opera.com|
|Thorium Browser|[Alex313031.Thorium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Alex313031/Thorium)|User setup|github.com|
|Tor Browser|[TorProject.TorBrowser](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TorProject/TorBrowser)|User setup|archive.torproject.org|
|ungoogled-chromium|[eloston.ungoogled-chromium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eloston/ungoogled-chromium)|User setup|github.com|
|Vivaldi|[Vivaldi.Vivaldi](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Vivaldi/Vivaldi)|User setup|downloads.vivaldi.com|

## Communication (17)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Beeper|[Beeper.Beeper](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Beeper/Beeper)|User setup|beeper-desktop.download.beeper.com|
|Caprine|[Caprine.Caprine](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Caprine/Caprine)|User setup|github.com|
|DeltaChat|[DeltaChat.DeltaChat](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DeltaChat/DeltaChat)|User setup|download.delta.chat|
|Discord|[Discord.Discord](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Discord/Discord)|User setup|stable.dl2.discordapp.net|
|Element|[Element.Element](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/Element/Element)|User setup|packages.element.io|
|eM Client|[eMClient.eMClient](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eMClient/eMClient)|MSIX|cdn-dist.emclient.com|
|Franz|[StefanMalzner.Franz](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/StefanMalzner/Franz)|User setup|github.com|
|Mailspring|[Foundry376.Mailspring](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Foundry376/Mailspring)|User setup|github.com|
|Microsoft Teams|[Microsoft.Teams](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Teams)|Portable|teamsinstaller.public.onecdn.static.microsoft|
|Proton Mail|[Proton.ProtonMail](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonMail)|User setup|proton.me|
|Session|[Session.Session](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Session/Session)|User setup|github.com|
|Signal|[OpenWhisperSystems.Signal](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenWhisperSystems/Signal)|User setup|updates.signal.org|
|Slack|[SlackTechnologies.Slack](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SlackTechnologies/Slack)|User setup|downloads.slack-edge.com|
|TeamSpeak 3 Client|[TeamSpeakSystems.TeamSpeakClient](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TeamSpeakSystems/TeamSpeakClient)|User setup|files.teamspeak-services.com|
|Telegram Desktop|[Telegram.TelegramDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/Telegram/TelegramDesktop)|User setup|github.com|
|Wire|[wire.wire](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/wire/wire)|User setup|github.com|
|Zulip|[Zulip.Zulip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/Zulip/Zulip)|User setup|github.com|

## Design & photos (16)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Affinity|[Canva.Affinity](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Canva/Affinity)|MSIX|affinity-update.serif.com|
|Canva|[Canva.Canva](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Canva/Canva)|User setup|desktop-release.canva.com|
|darktable|[darktable.darktable](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/darktable/darktable)|User setup|github.com|
|Figma|[Figma.Figma](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Figma/Figma)|User setup|desktop.figma.com|
|FreeCAD|[FreeCAD.FreeCAD](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/FreeCAD/FreeCAD)|User setup|github.com|
|G'MIC-Qt for GIMP|[GreycLab.GMIC-Qt.GIMP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GreycLab/GMIC-Qt/GIMP)|User setup|gmic.eu|
|GIMP|[GIMP.GIMP.3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GIMP/GIMP/3)|User setup|download.gimp.org|
|Greenshot|[Greenshot.Greenshot](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Greenshot/Greenshot)|User setup|github.com|
|ImageGlass|[DuongDieuPhap.ImageGlass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DuongDieuPhap/ImageGlass)|MSIX|github.com|
|KiCad|[KiCad.KiCad](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KiCad/KiCad)|User setup|github.com|
|paint.net|[dotPDN.PaintDotNet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dotPDN/PaintDotNet)|Portable|github.com|
|PhotoDemon|[tannerhelland.PhotoDemon](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/tannerhelland/PhotoDemon)|Portable|github.com|
|PicPick|[NGWIN.PicPick](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/NGWIN/PicPick)|Portable|download.picpick.net|
|ShareX|[ShareX.ShareX](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/ShareX/ShareX)|User setup|github.com|
|Snipaste|[liule.Snipaste](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/liule/Snipaste)|Portable|download.snipaste.com|
|XnView MP|[XnSoft.XnViewMP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/XnSoft/XnViewMP)|Portable|download.xnview.com|

## Desktop tools (13)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AltSnap|[AltSnap.AltSnap](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AltSnap/AltSnap)|User setup|github.com|
|AutoHotkey|[AutoHotkey.AutoHotkey](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AutoHotkey/AutoHotkey)|User setup|github.com|
|Cinebench R23|[Maxon.CinebenchR23](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Maxon/CinebenchR23)|Portable|installer.maxon.net|
|f.lux|[flux.flux](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/flux/flux)|User setup|justgetflux.com|
|fastfetch|[Fastfetch-cli.Fastfetch](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Fastfetch-cli/Fastfetch)|Portable|github.com|
|Flow Launcher|[Flow-Launcher.Flow-Launcher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Flow-Launcher/Flow-Launcher)|User setup|github.com|
|ModernFlyouts (Preview)|[ModernFlyouts.ModernFlyouts](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/ModernFlyouts/ModernFlyouts)|User setup|github.com|
|PowerToys|[Microsoft.PowerToys](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/PowerToys)|User setup|github.com|
|Process Explorer|[Microsoft.Sysinternals.ProcessExplorer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Sysinternals/ProcessExplorer)|Portable|download.sysinternals.com|
|Process Monitor|[Microsoft.Sysinternals.ProcessMonitor](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/Sysinternals/ProcessMonitor)|Portable|download.sysinternals.com|
|TranslucentTB|[CharlesMilette.TranslucentTB](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CharlesMilette/TranslucentTB)|MSIX|github.com|
|Twinkle Tray|[xanderfrangos.twinkletray](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/xanderfrangos/twinkletray)|User setup|github.com|
|ueli|[OliverSchwendener.ueli](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OliverSchwendener/ueli)|User setup|github.com|

## Development (44)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Anaconda3|[Anaconda.Anaconda3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anaconda/Anaconda3)|User setup|repo.anaconda.com|
|Beekeeper Studio|[beekeeper-studio.beekeeper-studio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/beekeeper-studio/beekeeper-studio)|User setup|github.com|
|Bruno|[Bruno.Bruno](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bruno/Bruno)|User setup|github.com|
|Bun|[Oven-sh.Bun](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Oven-sh/Bun)|Portable|github.com|
|CMake|[Kitware.CMake](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/Kitware/CMake)|Portable|github.com|
|DBeaver|[DBeaver.DBeaver.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DBeaver/DBeaver/Community)|User setup|github.com|
|delta|[dandavison.delta](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dandavison/delta)|Portable|github.com|
|Deno|[DenoLand.Deno](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/DenoLand/Deno)|Portable|github.com|
|Fast Node Manager|[Schniz.fnm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Schniz/fnm)|Portable|github.com|
|Fork|[Fork.Fork](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Fork/Fork)|User setup|cdn.fork.dev|
|GitHub CLI|[GitHub.cli](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/cli)|Portable|github.com|
|GitHub Desktop|[GitHub.GitHubDesktop](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GitHub/GitHubDesktop)|User setup|desktop.githubusercontent.com|
|GitKraken|[Axosoft.GitKraken](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Axosoft/GitKraken)|User setup|api.gitkraken.dev|
|Helix|[Helix.Helix](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Helix/Helix)|Portable|github.com|
|Hugo (Extended)|[Hugo.Hugo.Extended](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hugo/Hugo/Extended)|Portable|github.com|
|Insomnia|[Insomnia.Insomnia](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/Insomnia/Insomnia)|User setup|github.com|
|IntelliJ IDEA Community Edition|[JetBrains.IntelliJIDEA.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/IntelliJIDEA/Community)|User setup|download.jetbrains.com|
|JetBrains Rider|[JetBrains.Rider](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/Rider)|User setup|download.jetbrains.com|
|JetBrains Toolbox|[JetBrains.Toolbox](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/Toolbox)|User setup|download.jetbrains.com|
|Just|[Casey.Just](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Casey/Just)|Portable|github.com|
|Kate|[KDE.Kate](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Kate)|User setup|cdn.kde.org|
|lazygit|[JesseDuffield.lazygit](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JesseDuffield/lazygit)|Portable|github.com|
|Meld|[Meld.Meld](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Meld/Meld)|User setup|gitlab.gnome.org|
|Miniconda3|[Anaconda.Miniconda3](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anaconda/Miniconda3)|User setup|repo.anaconda.com|
|Node.js|[OpenJS.NodeJS](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenJS/NodeJS)|Portable|nodejs.org|
|Notepad++|[Notepad++.Notepad++](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notepad++/Notepad++)|Portable|github.com|
|NuGet|[Microsoft.NuGet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/NuGet)|Portable|dist.nuget.org|
|pgAdmin 4|[PostgreSQL.pgAdmin](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PostgreSQL/pgAdmin)|User setup|ftp.postgresql.org|
|pnpm|[pnpm.pnpm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/pnpm/pnpm)|Portable|github.com|
|Postman|[Postman.Postman](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Postman/Postman)|User setup|dl.pstmn.io|
|PyCharm Community Edition|[JetBrains.PyCharm.Community](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/PyCharm/Community)|User setup|download.jetbrains.com|
|Python 3.13|[Python.Python.3.13](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Python/Python/3/13)|User setup|www.python.org|
|Python 3.14|[Python.Python.3.14](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Python/Python/3/14)|User setup|www.python.org|
|Ruby 4.0|[RubyInstallerTeam.Ruby.4.0](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RubyInstallerTeam/Ruby/4/0)|User setup|github.com|
|Sourcetree|[Atlassian.Sourcetree](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Atlassian/Sourcetree)|User setup|product-downloads.atlassian.com|
|SQLite|[SQLite.SQLite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SQLite/SQLite)|Portable|www.sqlite.org|
|Sublime Merge|[SublimeHQ.SublimeMerge.Portable](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SublimeHQ/SublimeMerge/Portable)|Portable|download.sublimetext.com|
|uv|[astral-sh.uv](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/astral-sh/uv)|Portable|github.com|
|Vim|[vim.vim](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/vim/vim)|User setup|github.com|
|Visual Studio Code|[Microsoft.VisualStudioCode](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VisualStudioCode)|User setup|vscode.download.prss.microsoft.com|
|VSCodium|[VSCodium.VSCodium](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/VSCodium/VSCodium)|User setup|github.com|
|WebStorm|[JetBrains.WebStorm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JetBrains/WebStorm)|User setup|download.jetbrains.com|
|Zed|[ZedIndustries.Zed](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/ZedIndustries/Zed)|User setup|github.com|
|Zig|[zig.zig](https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/zig/zig)|Portable|ziglang.org|

## Files (18)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AB Download Manager|[amir1376.ABDownloadManager](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/amir1376/ABDownloadManager)|User setup|github.com|
|aria2|[aria2.aria2](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/aria2/aria2)|Portable|github.com|
|Everything|[voidtools.Everything](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/voidtools/Everything)|Portable|www.voidtools.com|
|Files|[FilesCommunity.Files](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/FilesCommunity/Files)|MSIX|cdn.files.community|
|Free Download Manager|[SoftDeluxe.FreeDownloadManager](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SoftDeluxe/FreeDownloadManager)|User setup|files2.freedownloadmanager.org|
|Microsoft OneDrive|[Microsoft.OneDrive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/OneDrive)|User setup|oneclient.sfx.ms|
|NanaZip|[M2Team.NanaZip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/M2Team/NanaZip)|MSIX|github.com|
|PeaZip|[Giorgiotani.Peazip](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Giorgiotani/Peazip)|Portable|github.com|
|Proton Drive|[Proton.ProtonDrive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonDrive)|User setup|proton.me|
|QuickLook|[QL-Win.QuickLook](https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/QL-Win/QuickLook)|User setup|github.com|
|Rclone|[Rclone.Rclone](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/Rclone/Rclone)|Portable|github.com|
|restic|[restic.restic](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/restic/restic)|Portable|github.com|
|SpaceSniffer|[UderzoSoftware.SpaceSniffer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/u/UderzoSoftware/SpaceSniffer)|Portable|www.uderzo.it|
|Syncthing|[Syncthing.Syncthing](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Syncthing/Syncthing)|Portable|github.com|
|SyncthingTray|[itsnateai.SyncthingTray](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/itsnateai/SyncthingTray)|Portable|github.com|
|Total Commander|[Ghisler.TotalCommander](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Ghisler/TotalCommander)|User setup|totalcommander.ch|
|WinMerge|[WinMerge.WinMerge](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinMerge/WinMerge)|User setup|github.com|
|WinSCP|[WinSCP.WinSCP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinSCP/WinSCP)|User setup|sourceforge.net|

## Gaming (18)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|0 A.D.|[WildfireGames.0AD](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WildfireGames/0AD)|User setup|releases.wildfiregames.com|
|ATLauncher|[ATLauncher.ATLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/ATLauncher/ATLauncher)|User setup|atlauncher.com|
|Cemu|[Cemu.Cemu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/Cemu/Cemu)|Portable|github.com|
|CurseForge|[Overwolf.CurseForge](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Overwolf/CurseForge)|User setup|curseforge.overwolf.com|
|DuckStation|[Stenzek.DuckStation](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Stenzek/DuckStation)|Portable|github.com|
|GDLauncher|[GorillaDevs.GDLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GorillaDevs/GDLauncher)|User setup|github.com|
|Heroic Games Launcher|[HeroicGamesLauncher.HeroicGamesLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/HeroicGamesLauncher/HeroicGamesLauncher)|User setup|github.com|
|itch.io|[ItchIo.Itch](https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/ItchIo/Itch)|User setup|broth.itch.zone|
|Modrinth App|[Modrinth.ModrinthApp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Modrinth/ModrinthApp)|User setup|launcher-files.modrinth.com|
|MultiMC|[MultiMC.MultiMC](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MultiMC/MultiMC)|Portable|files.multimc.org|
|NVIDIA GeForce NOW|[Nvidia.GeForceNow](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Nvidia/GeForceNow)|User setup|ota-downloads.nvidia.com|
|osu! (lazer)|[ppy.osu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/ppy/osu)|User setup|github.com|
|Parsec|[Parsec.Parsec](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Parsec/Parsec)|User setup|builds.parsec.app|
|Playnite|[Playnite.Playnite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Playnite/Playnite)|User setup|github.com|
|PPSSPP|[PPSSPPTeam.PPSSPP](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PPSSPPTeam/PPSSPP)|Portable|github.com|
|Prism Launcher|[PrismLauncher.PrismLauncher](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PrismLauncher/PrismLauncher)|User setup|github.com|
|Roblox Player|[Roblox.Roblox](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/Roblox/Roblox)|Portable|setup.rbxcdn.com|
|RuneLite|[RuneLite.RuneLite](https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RuneLite/RuneLite)|User setup|github.com|

## Music & video (13)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Deezer|[Deezer.Deezer](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Deezer/Deezer)|User setup|www.deezer.com|
|EarTrumpet|[File-New-Project.EarTrumpet](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/File-New-Project/EarTrumpet)|APPX|install.eartrumpet.app|
|FFmpeg|[Gyan.FFmpeg](https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Gyan/FFmpeg)|Portable|github.com|
|Kdenlive|[KDE.Kdenlive](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Kdenlive)|User setup|download.kde.org|
|Kodi|[XBMCFoundation.Kodi](https://github.com/microsoft/winget-pkgs/tree/master/manifests/x/XBMCFoundation/Kodi)|User setup|mirrors.kodi.tv|
|LosslessCut|[ch.LosslessCut](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/ch/LosslessCut)|Portable|github.com|
|MPC-QT|[mpc-qt.mpc-qt](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/mpc-qt/mpc-qt)|Portable|github.com|
|Qobuz|[Qobuz.Qobuz](https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/Qobuz/Qobuz)|User setup|desktop.qobuz.com|
|Spotify|[Spotify.Spotify](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Spotify/Spotify)|User setup|download.scdn.co|
|Stremio|[Stremio.Stremio](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Stremio/Stremio)|User setup|dl.strem.io|
|TIDAL|[TIDALMusicAS.TIDAL](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TIDALMusicAS/TIDAL)|User setup|download.tidal.com|
|VLC media player|[VideoLAN.VLC](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/VideoLAN/VLC)|Portable|download.videolan.org|
|yt-dlp|[yt-dlp.yt-dlp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/y/yt-dlp/yt-dlp)|Portable|github.com|

## Passwords (4)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|Bitwarden|[Bitwarden.Bitwarden](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bitwarden/Bitwarden)|User setup|github.com|
|Bitwarden CLI|[Bitwarden.CLI](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Bitwarden/CLI)|Portable|github.com|
|NordPass|[NordSecurity.NordPass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/NordSecurity/NordPass)|User setup|downloads.npass.app|
|Proton Pass|[Proton.ProtonPass](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/Proton/ProtonPass)|MSIX|proton.me|

## Productivity (22)

|App|WinGet ID|Expected format|Expected host|
|---|---|---|---|
|AFFiNE|[ToEverything.AFFiNE](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/ToEverything/AFFiNE)|User setup|github.com|
|Asana|[Asana.Asana](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Asana/Asana)|User setup|desktop-downloads.asana.com|
|ClickUp|[ClickUp.ClickUp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/ClickUp/ClickUp)|User setup|download.todesktop.com|
|Freeplane|[Freeplane.Freeplane](https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Freeplane/Freeplane)|User setup|sourceforge.net|
|Joplin|[Joplin.Joplin](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/Joplin/Joplin)|User setup|github.com|
|Logseq|[Logseq.Logseq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/Logseq/Logseq)|User setup|github.com|
|MarkText|[MarkText.MarkText](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MarkText/MarkText)|User setup|github.com|
|Notepads|[JackieLiu.NotepadsApp](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JackieLiu/NotepadsApp)|MSIX|github.com|
|Notesnook|[Streetwriters.Notesnook](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Streetwriters/Notesnook)|User setup|github.com|
|Notion|[Notion.Notion](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notion/Notion)|User setup|desktop-release.notion-static.com|
|Notion Calendar|[Notion.NotionCalendar](https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notion/NotionCalendar)|User setup|calendar-desktop-release.notion-static.com|
|Obsidian|[Obsidian.Obsidian](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Obsidian/Obsidian)|User setup|github.com|
|Okular|[KDE.Okular](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KDE/Okular)|User setup|cdn.kde.org|
|PDF Arranger|[PDFArranger.PDFArranger](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PDFArranger/PDFArranger)|User setup|github.com|
|QOwnNotes|[pbek.QOwnNotes](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/pbek/QOwnNotes)|Portable|github.com|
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
|bat|[sharkdp.bat](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/sharkdp/bat)|Portable|github.com|
|cURL|[cURL.cURL](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/cURL/cURL)|Portable|curl.se|
|Dust|[bootandy.dust](https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/bootandy/dust)|Portable|github.com|
|eza|[eza-community.eza](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/eza-community/eza)|Portable|github.com|
|fd|[sharkdp.fd](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/sharkdp/fd)|Portable|github.com|
|fzf|[junegunn.fzf](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/junegunn/fzf)|Portable|github.com|
|HashiCorp Terraform|[Hashicorp.Terraform](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Hashicorp/Terraform)|Portable|releases.hashicorp.com|
|Helm|[Helm.Helm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/Helm/Helm)|Portable|get.helm.sh|
|Hyper|[Vercel.Hyper](https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Vercel/Hyper)|User setup|github.com|
|jq|[jqlang.jq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/jqlang/jq)|Portable|github.com|
|k9s|[Derailed.k9s](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Derailed/k9s)|Portable|github.com|
|Kubernetes CLI|[Kubernetes.kubectl](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/Kubernetes/kubectl)|Portable|dl.k8s.io|
|Lazydocker|[JesseDuffield.Lazydocker](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JesseDuffield/Lazydocker)|Portable|github.com|
|Oh My Posh|[JanDeDobbeleer.OhMyPosh](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JanDeDobbeleer/OhMyPosh)|APPX|github.com|
|OpenTofu|[OpenTofu.Tofu](https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenTofu/Tofu)|Portable|github.com|
|procs|[dalance.procs](https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dalance/procs)|Portable|github.com|
|PuTTY|[PuTTY.PuTTY](https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PuTTY/PuTTY)|Portable|the.earth.li|
|starship|[Starship.Starship](https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/Starship/Starship)|Portable|github.com|
|Tabby Terminal|[Eugeny.Tabby](https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/Eugeny/Tabby)|User setup|github.com|
|Termius|[Termius.Termius](https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/Termius/Termius)|User setup|autoupdate.termius.com|
|watchexec|[watchexec.watchexec](https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/watchexec/watchexec)|Portable|github.com|
|Wget|[JernejSimoncic.Wget](https://github.com/microsoft/winget-pkgs/tree/master/manifests/j/JernejSimoncic/Wget)|Portable|eternallybored.org|
|Windows Terminal|[Microsoft.WindowsTerminal](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/WindowsTerminal)|User setup|github.com|
|WindTerm|[kingToolbox.WindTerm](https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/kingToolbox/WindTerm)|Portable|github.com|
|yq|[MikeFarah.yq](https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/MikeFarah/yq)|Portable|github.com|
|zoxide|[ajeetdsouza.zoxide](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/ajeetdsouza/zoxide)|Portable|github.com|
