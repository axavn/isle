# Isle for Windows

**A Dynamic Island for the Windows desktop, for Spotify and Claude Code.**

A WPF / .NET 10 port of [Isle](https://github.com/matthewhamilton3141/isle) by Matthew Hamilton, the macOS
Dynamic Island app. The look, the motion and the two faces come from his app. This port lives in the
`windows/` folder of the fork, on the `windows-port` branch.

Isle is MIT licensed. Copyright (c) 2026 Matthew Hamilton. His copyright notice stays in the repository.

## Download

1. Get `IsleForWindows-<version>-win-x64.zip` from [Releases](https://github.com/axavn/isle/releases) and
   unzip it anywhere. .NET is inside; nothing else to install.
2. Run `IsleWin.exe`. The app isn't code-signed, so Windows may say it protected your PC: click
   **More info**, then **Run anyway**.
3. For the Claude Code face: right-click the Isle icon in the tray (it may be under the ^ arrow),
   **Settings…** › **Claude Code** › **Install**.

It's a preview: some parts haven't been tried on many machines yet (see [HANDOFF.md](HANDOFF.md)).

---

## What it does

The island is a small black shape that sits on your screen. It shows what is playing and what Claude Code is
doing. It expands on hover and folds away when you leave.

### Music face

- Now playing: art, title, artist, scrolling title.
- Play, pause, next, previous, shuffle, repeat, and a scrubbable playbar.
- A six-bar equalizer that reacts to the audio. It taps only the player's own process (Spotify by default).
- Colours taken from the cover art.
- Works with Spotify and any other player that uses Windows media controls (SMTC).
- Optional: Spotify playing on another device (your phone, a speaker) through the Spotify Web API, with
  "Playing on <device>" above the title and the equalizer's idle animation. **Settings › Music**:
  make a free app at the [Spotify developer dashboard](https://developer.spotify.com/dashboard) (owning one
  needs Premium), add the redirect URI `http://127.0.0.1:43827/callback`, tick Web API, and paste its
  Client ID. Spotify limits such an app to its owner plus 5 people, so everyone uses their own. Controlling
  another device needs Premium. This PC's own playback always wins and needs none of this.

### Claude Code face

- Shows what each session is doing: working, needs approval, has a question, done, failed.
- Opens on its own when Claude needs you.
- Approve or Deny a permission request from the island.
- Answer `AskUserQuestion` from the island: single-select, multi-select, several questions in a row,
  and "Type something" for free text.
- Reply to a session by typing in the island (CLI sessions).
- Jump to the session's terminal window, or to the Claude desktop app.
- What it's doing in plain words: "Editing App.cs", "Running dotnet", "Searching “Foo”".
- A done line, a subagent line, and the usage limit with a live countdown to its reset ("Resets in 2h 14m").
- Sessions started by the Claude desktop app are shown too.
- Sounds for alerts and finished turns (off by default).

### Pomodoro face

- A focus timer (25/5/15 by default, a long break after 4), opt-in from **Settings › Pomodoro**. While it
  runs, the time left sits in the closed island.

### Shelf and drops

- Drag a file onto the island to keep it on the shelf (a reference, never a copy) or start Claude Code in its
  folder. Drag it back out of the shelf to use it.

### Settings and looks

- **Settings…** from the tray icon (or double-click it): General, Appearance, Claude Code, Music, Pomodoro.
  Changing something the island shows opens the island to show it.
- Backgrounds: **Black**, **Glass** (frosted, darkened so text stays readable) and **Prism** (a clear,
  darkened lens with its own shape).

### Placement

- **Taskbar:** a pill the size of the search box, beside the weather button. A panel pops up above it.
- **Top of screen:** top centre, like the notch.
- **Floating:** press and hold to pick it up, carry it anywhere, drop it. Drag it to the top to dock it again.

### Gestures

- Swipe sideways, Shift+wheel, or click and drag sideways to page between faces.
- Mouse back and forward buttons, or Alt+Left and Alt+Right (only while the island is open).
- Press and hold for 0.35 s to detach the island.
- Controls grow a little when you hover them.

---

## Requirements

- Windows 10 version 2004 (build 19041) or newer, or Windows 11.
- .NET 10 SDK to build. The .NET 10 desktop runtime to run.
- Claude Code, if you want the Claude face.

## Build, run, test

```sh
taskkill //IM IsleWin.exe //F            # a running app locks the DLLs
dotnet build IsleWindows.sln -v q -nologo
dotnet test tests/IsleWin.Tests
(cd src/IsleWin/bin/Debug/net10.0-windows10.0.19041.0 && ./IsleWin.exe)
```

## Install the Claude Code hooks

The Claude face needs hooks in Claude Code. Run:

```sh
src/IsleCli/bin/Debug/net10.0/isle-cli.exe install
```

This copies `isle-cli.exe` to `~/.isle/bin` and merges the hooks into `~/.claude/settings.json`. A backup is
kept. **Settings › Claude Code** installs and removes them too.

The hook helper never blocks Claude Code. If Isle is not running, Claude Code shows its own prompt.

## Where things live

- `~/.isle/sessions/`: one status file per Claude session.
- `~/.isle/requests/`: pending approvals and questions, and their responses.
- `~/.isle/island.json`: placement (taskbar, top, floating).
- `~/.isle/settings.json`: settings (his key names).
- `~/.isle/islewin.log` and `~/.isle/isle-cli.log`: logs.

The tray icon menu has **Show/Hide island**, **Settings…** and **Quit**.

## Make a release

```powershell
powershell -ExecutionPolicy Bypass -File scripts/package.ps1 -Version 0.1.0
```

This writes `out/IsleForWindows-0.1.0-win-x64.zip`: the app with .NET inside, and `isle-cli.exe` as one
standalone file (it runs from `~/.isle/bin`, away from the app's folder).

The file protocol is in [docs/PROTOCOL.md](docs/PROTOCOL.md).

---

## What's different from macOS

- **Taskbar mode** is new. macOS has no taskbar.
- **No notch.** The top-of-screen island has a fixed 140 pt gap in the middle.
- **Audio** uses Windows process loopback, not a system-wide tap.
- **Players** come from SMTC, not AppleScript, so more players work.
- **Replies** are typed into the session's console with `WriteConsoleInput`. No clipboard, no focus change.
- **Shortcuts:** Deny is Ctrl+Shift+' because Windows keeps Ctrl+Esc for Start. Approve (Ctrl+') and the
  options (Alt+1–4) are his.
- **Drop face:** no AirDrop target. The island reacts once a file drag reaches it.
- **Looks:** Prism can't bend what's behind it (that's Apple's Liquid Glass), and its darkening is even
  rather than only on bright things. The notch glow and Bleed need a camera notch, so they aren't drawn.
- **Not ported yet:** Agenda, the Shortcuts and Updates settings pages, battery and calendar toasts,
  output-device picker, updater. See [ROADMAP.md](ROADMAP.md).
