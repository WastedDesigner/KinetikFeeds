# Kinetik Feeds: RSS and Atom headlines widget for the Windows desktop

[![Latest release](https://img.shields.io/github/v/release/WastedDesigner/KinetikFeeds?label=download)](../../releases/latest)
[![License: GPL v3](https://img.shields.io/github/license/WastedDesigner/KinetikFeeds)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)

**Kinetik Feeds** is a free, open-source **RSS and Atom news widget for Windows 11 and Windows 10**. It puts the latest headlines from the sites you follow on your desktop. Feeds are fetched straight from their public links: no account, no API keys.

It's a small portable app with no installer. It's a companion to [Kinetik Stats](https://github.com/WastedDesigner/Kinetik), the taskbar system monitor, and [Kinetik Calendar](https://github.com/WastedDesigner/KinetikCalendar), and shares their look.

<p>
  <img src="screenshots/widget.png" alt="Kinetik Feeds in the Signal Dark theme, with headlines from four feeds" width="400">
  <img src="screenshots/widget-light.png" alt="Kinetik Feeds in the Signal Light theme" width="400">
</p>

> **About this project:** I made this for my own desktop and decided to share it in case anyone else finds it useful. If you run into a bug or have an idea for a feature, please [open an issue](../../issues).

## What's new in 3.0

- **The Signal look**, shared with Kinetik Stats, Notes, Hub and Calendar: Impact headings, square corners, one orange accent and a rule across the top. Signal Dark and Signal Light are the new default themes (your old theme stays selectable under Look). The first start after updating switches the widget to Signal Dark once.
- **A main window.** Click the tray icon or **Open in App**: a big unread count, a numbered headline list with search (Ctrl+F), feeds and Saved in the sidebar, and a reading rail with Open reader, Save and Browser buttons. Double-click or Enter opens the reader; right-click for the headline menu.
- **Reader view** restyled to match.

<p align="center">
  <img src="screenshots/main-window.png" alt="The Kinetik Feeds main window in Signal Dark" width="800">
</p>

## What's new in 2.1

- **New layout:** header with icon and buttons, underlined tabs with an unread count per feed, flat headline rows (dot and bold title while unread, time on the right), and a footer with the unread total and **Open in App**.
- **Right-click a headline** to read it here, open it in the browser, save it for later, mark it read or unread, or copy its link. Right-click while a feed's tab is selected to mark just that feed as read.
- **Reader view:** the article's text in its own window, without the page around it.
- **Saved tab and Notes:** saved headlines get a **Saved** tab and are added as a task to `Read later.md` in Kinetik Notes' folder (Settings → Headlines → Saved for later).
- **Keyword filters:** mute headlines by word, or tint the ones you care about (Settings → Headlines).
- **OPML import and export** (Settings → Feeds).
- **Tray badge:** the tray icon shows the unread count; feeds are checked in the background as often as you choose, from every 5 minutes.

## What's new in 2.0

Part of the Kinetik apps, with [Kinetik Stats](https://github.com/WastedDesigner/Kinetik) (the taskbar monitor, called just Kinetik until its v4.0), [Kinetik Hub](https://github.com/WastedDesigner/KinetikHub) and the other desktop widgets.

- **Settings in Kinetik Stats' layout:** rows join into cards with thin dividers, small-caps headings, and drop-downs, switches and buttons in the app theme.
- **App theme:** one theme and accent colour for every Kinetik app's windows and menus: Match Windows, Graphite, OLED black, Midnight, Nord, Mocha, Forest, Light or Paper, with a Sky, Violet, Mint, Amber, Rose or Coral accent or your Windows accent. Pick it in Settings → General, under **App theme** in the right-click menu, in Kinetik Hub or in Kinetik Stats, and every app follows.
- **Widget themes:** new **OLED black** and **Mocha**, and **Match app theme**, which uses the app theme and accent colour.
- **New icon** in the Kinetik apps' "Graphite glass" style.

<img src="screenshots/settings.png" alt="Kinetik Feeds' settings" width="600">

## Features

- **Any RSS or Atom feed**, each switchable on or off (starts with BBC News, The Verge and Hacker News)
- **One list of headlines** across your feeds, newest first; click one to open it in your browser
- **Compact news cards** with source badges, timestamps, subtle dividers and an updated-time header. The two newest stories per feed can show a thumbnail when an image is supplied; narrow widgets keep the full width for text.
- **Updating** on a schedule you choose, with a limit on how many headlines and how old they can be
- **Themes** in the Kinetik apps' style, custom accent, fonts, width, scale, opacity, rounding, shadow and border
- **Placement:** drag anywhere, snap to edges, lock position, run at startup
- **Settings backup** next to the exe, offered again on a fresh Windows

## Download and use

1. Download `KinetikFeeds.zip` from [Releases](../../releases/latest) and extract it anywhere.
2. Run `KinetikFeeds.exe`. Right-click the widget or the tray icon for Settings, where you add and remove feeds.

Settings are kept in `HKCU\Software\KinetikFeeds`. Network requests go to the feed links you add and the story images those feeds supply. Images have size and time limits; an unavailable image leaves the headline readable.

## Requirements

Windows 10 or 11 (64-bit) with the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64).

## Building from source

Needs the .NET 10 SDK: `dotnet publish -c Release -p:PublishSingleFile=true -p:DebugType=none -o .` writes `KinetikFeeds.exe` in this folder.

`KinetikFeeds.exe --demo` runs a separate copy with made-up feeds and headlines (nothing is fetched) that reads and saves no settings, which is how the screenshots were made. Add `--theme Light` (or any theme name) to pick its theme.

## Tests and packaging

`python tests/run-tests.py` runs the regression checks (no window opens). `powershell -File package.ps1 -App KinetikFeeds` (after the publish above) makes the release zip, checking every file in it against its SHA-256 hash. The shared support code (`SuiteSupport.cs`) is compiled into the exe, so there's no extra DLL.

For the feed image and layout checks on Windows, compile `tests\FeedsLayoutTests.cs` alongside the app with `/target:exe /main:FeedsLayoutTests` and the same references as `build.bat`. Run that test executable with an optional output directory to save sample renders.

## License

[GPL-3.0-or-later](LICENSE). Copyright © 2026 Akila Sella Hennedige.
