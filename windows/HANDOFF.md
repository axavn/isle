# Where we left off

_Last updated: 2026-12-04 (Glass dark box was a stale exe from the retired folder; ce85f95 not pushed yet)_

This file replaces `SESSION.md` as the session handoff. Read it at the start of every session.

## What this is

**Isle for Windows** is a WPF / .NET 10 port of Matthew Hamilton's macOS Isle (a Dynamic Island).
The design source is the user's fork: https://github.com/axavn/isle. His code is on `main` (MIT, keep his
copyright notice). Our port lives on the **`windows-port`** branch, under `windows/`.

There are three faces: Home, Music and Claude.
- **Music:** Spotify and other players through Windows media controls (SMTC). The equalizer taps only the
  player's process (Windows process loopback; Spotify by default).
- **Claude Code:** session state from hooks; Approve/Deny, answer questions, and reply from the island.
  Replies are typed into the session's console with `WriteConsoleInput`. Desktop-app sessions show too.

Docs: `README.md`, `PROJECT_BRIEF.md`, `ROADMAP.md`, `docs/PROTOCOL.md`.

## Build / run / test

```sh
taskkill //IM IsleWin.exe //F            # the running app locks the DLLs
dotnet build IsleWindows.sln -v q -nologo
dotnet test tests/IsleWin.Tests          # 144 tests, all passing
(cd src/IsleWin/bin/Debug/net10.0-windows10.0.19041.0 && ./IsleWin.exe >/dev/null 2>&1 &)
```

- Hooks: `src/IsleCli/bin/Debug/net10.0/isle-cli.exe install`. It copies itself to `~/.isle/bin` and
  merges hooks into `~/.claude/settings.json`.
- State lives in:
  - `~/.isle/sessions/`, `~/.isle/requests/`
  - `~/.isle/island.json` (placement: top / floating / taskbar)
  - Logs: `~/.isle/islewin.log`, `~/.isle/isle-cli.log`
- Tray icon menu: **Show/Hide island**, **Settings…** (also a double-click on the icon), **Quit**. Placement,
  hooks, Pomodoro, sounds and the Spotify sign-in are in Settings. `IsleWin.exe --settings` opens it at launch.

## Where the project lives, and pushing

Since 2026-12-02 the project is a real git checkout of the fork: **`C:\Users\alexn\isle`**, branch
`windows-port`, Windows code in its `windows/` folder (work from there). Remotes: `origin` = axavn/isle,
`upstream` = matthewhamilton3141/isle. The old plain folder `C:\Users\alexn\isle-windows` is retired (left in
place, not deleted; nothing reads it). **Never run its `IsleWin.exe`**: it's a pre-ce85f95 build whose Glass draws
a dark box around the island (on 2026-12-04 that stale exe was what ran, and the "fixed" bug came back).
The windows-v0.1.0 zip (da9baa1) predates the fix too.
- Push: commit in small, buildable steps (end each message with the Co-Authored-By line), then
  `git push origin windows-port`.
- The fork's `main` mirrors Matthew's upstream (fast-forward only). `windows-port` is upstream main plus
  `windows/`, plus one note at the top of his root `README.md` pointing to the Windows port: keep it when
  merging his updates (`git merge upstream/main` on `windows-port`). Don't change his other root files.
- `windows-port` is the fork's default branch, so the repo's front page shows the note.
- Releases: `scripts/package.ps1 -Version x.y.z` builds `out/IsleForWindows-x.y.z-win-x64.zip`; publish with the
  GitHub CLI (`C:\Program Files\GitHub CLI\gh.exe`, installed 2026-12-02):
  `gh release create windows-vx.y.z out/IsleForWindows-x.y.z-win-x64.zip --target windows-port --prerelease`.
  Tags are `windows-v…` so they never collide with Matthew's `v…`.
- Released: **windows-v0.1.0** (pre-release, 2026-12-02, from da9baa1):
  https://github.com/axavn/isle/releases/tag/windows-v0.1.0

Only push when the user asks. Not pushed: ce85f95 (Glass's blur cut to the outline). Everything through session 4 is pushed: `windows-port` at 98915cb (session 4 as
four commits: activity line + countdown, hero clipping, Settings + looks, docs; each builds alone); `main` at
7c9c8cf = his 1.3.2, which is still his latest. His upstream also has an old, unmerged `feat/windows-update`
branch (an Electron port from 0.4.0) that uses a `windows/` folder too: it would clash if he ever merged it.

## Code map

See `PROJECT_BRIEF.md`, section 4. New in session 2: `src/IsleWin/Media/ProcessLoopback.cs`,
`src/IsleWin.Claude/HoverGrow.cs`. New in session 3:
- Core: `Settings.cs` (`IsleSettings`, `~/.isle/settings.json`), `Pomodoro.cs` (state machine), `Shelf.cs`
  (`ShelfStore`, `~/.isle/shelf.json`), `ClaudeApproval.cs` (card wording, plan outline, "Always" review).
- Window partials: `IslandWindow.Toasts.cs`, `IslandWindow.Shelf.cs` (drop handling, Shelf face),
  `IslandWindow.ClaudeKeys.cs` (Claude shortcuts, sounds). The pager in `IslandWindow.Gestures.cs` is now a
  face list (`_order`, `SetFaceAvailable`), and `HomeView.ShowFaces`/`AddTile` lay out any number of tiles.
- Views: `PomodoroService/View/Ring/Pill.cs`, `ShelfView.cs`, `DropFaceView.cs`; `Shelf/ShellThumbnails.cs`,
  `Shelf/StartClaude.cs`; `Media/Sounds.cs` plus `Sounds/*.m4a` (his four files, copied to the output).
- Claude: `FitText.cs`; the approval card, "Always…", deny-with-reason and plan card in `ClaudeView.xaml`.

New in session 4: `src/IsleWin.Core/ClaudeActivity.cs` (tool call → friendly line), `tests/IsleWin.Tests/ActivityTests.cs`;
`src/IsleWin/SettingsWindow.xaml(.cs)`; `src/IsleWin/IslandLook.cs` (Prism's fill, the floating edge, `GlassBackdrop`);
`src/IsleWin.Core/IslandGlass.cs` (the blend numbers); `tests/IsleWin.Tests/LookTests.cs`.
`SpotifyConnectWindow.cs` became `SpotifyConnectPanel.cs` (shown on Settings › Music).

## Done

Session 1 (all on `windows-port` unless noted):
- Full port of his look and motion: sizes, notch, springs, taper, hover zones, proximity swell, palette,
  equalizer, dot matrix, faces, fonts and icons.
- Collapsed pill has a 140 pt centre gap; padding clears the corner flare.
- Slide between faces, detach/carry/dock, click-out, done summary, subagent count, usage-limit message.
- Drops clamped to the work area (`KeepOnScreen`). Taskbar mode. Mouse capture during a carry.

Session 2 (2026-11-25, pushed):
- **Taskbar, speed:** the icon row (Start, Search, Task View, apps) is read about 10 times a second off the
  UI thread with one cached UI Automation call (was every 5 s), so the pill reacts at once when apps open.
- **Taskbar, fit:** the pill shrinks to the free stretch beside the weather, moves to the stretch on the
  icons' other side (left of the tray) if that one is too small, and hides only when neither holds its
  content. It used to stop at 120 px and cover icons.
- **Taskbar, vanishing:** the island vanished when Search was clicked (and at random) because any
  screen-sized foreground window (Search, Start, Alt+Tab, Task View) counted as a full-screen app. Now it
  also needs Windows' own full-screen signal (`SHQueryUserNotificationState`: busy, D3D, presentation).
  And when the taskbar can't be found for a moment (explorer restarting) the island hides and waits; it
  used to jump to the top of the screen and save that as its place.
- **Top of screen:** content was misplaced at the top, or after switching from the taskbar, because taskbar
  mode moved the panel content down and top mode never moved it back (`Canvas.SetTop(ExpandedRoot, 0)`).
- **Faces:** Home and Music keep the standard 146 pt panel like Isle (only Claude grows, to 230). The home
  mark is restyled like his NotchCrumb (grid 0.55, chevron 0.35) and grows on hover.
- **Mouse:** back/forward side buttons and Alt+Left/Right (registered only while open) step faces. A quick
  sideways click-and-drag pages. Press-and-hold still detaches. Shift+wheel still pages.
- **Hover-grow** (his 1.3.2): `HoverGrow` attached property (2 pt a side, max 1.15x, 0.22 s spring) on
  Claude buttons and options, Home tiles, music keys, home mark.
- **Claude questions:** `AskUserQuestion` shows the question instead of Allow/Deny. Single-select click,
  multi-select checkboxes with Next/Done, several questions with "1 of N", option descriptions on one line,
  "Type something" free text.
- **Claude desktop-app sessions** are shown. Hook writes retry on "access denied" (seen 6 times in the log),
  and readers share the file.
- **Music:** the equalizer taps only the player's process via Windows process loopback (Spotify by default;
  re-aimed at the SMTC source; rebuilt on relaunch or a 5 s stall), not all system audio.
- **Spotify on other devices**: the Web API, opt-in from Settings › Music, formerly the tray's
  **Connect Spotify…** (each user's own Client ID; Spotify caps dev-mode apps at owner + 5 and needs Premium to
  own one). Used only when this PC's Spotify isn't playing (polling is suspended while it is): every 2 s while
  playing elsewhere (1 s while open), 10 s otherwise. Shows "Playing on <device>" above the title at the
  artist's size (it rises into the band, so the panel stays 146), the equalizer's idle animation (empty tap
  target), and routes the controls to the API. Refresh token in the Windows credential vault ("Isle.Spotify"),
  client id in `~/.isle/spotify.json`. Redirect URI `http://127.0.0.1:43827/callback`.
- **Tests:** 55 passing (8 in `QuestionTests.cs`, 14 in `SpotifyApiTests.cs`).
- **Docs:** README, PROJECT_BRIEF, ROADMAP, this file, and an update to `docs/PROTOCOL.md`.

Session 3 (2026-11-25, pushed as 6c923ac; built by three agents in isolated copies, merged and wired by hand):
- **Faces are a list** in his `availableTabs` order: Home, Music, Claude, Pomodoro (when on), Shelf (while
  it holds something). Swipe, Alt+arrows, side buttons and the Home row all walk it; a face that goes while
  open falls back to Home.
- **Pomodoro** (his `PomodoroTimer`): 25/5/15, long break after 4, a break starts itself after a focus, the
  next focus waits paused. Face with a 114 pt ring, Home tile glance ("Focus · 2 of 4"), and a seat on the
  pill from first start until reset (22 pt ring + clock alone; 16 pt ring + clock after Claude or opposite
  music; the clock slot is sized from a fixed template so it never jitters). Opt-in from
  Settings › Pomodoro, as his is off by default. Not persisted (his isn't either).
- **Shelf:** references only (the file is never copied or moved), 10 at most, oldest first, de-duplicated,
  saved to `~/.isle/shelf.json`, pruned when the panel opens, and a FileSystemWatcher drops moved or deleted
  files. 1 row of 5 (56 pt thumbnails, panel 186) or 2 rows (44 pt, panel 226). Shell thumbnails via
  `IShellItemImageFactory`. Drag out is Copy or Link, never Move, and the item stays.
- **Drop face:** the island reacts when a file drag reaches it (no global mouse hook), opens on the drop
  face at 146 with **Keep on shelf** (then shows the Shelf face) and **Start Claude here** (one folder only;
  `wt.exe -w new -d <folder> cmd /k claude`, else `cmd /k claude`). No AirDrop/Share target. Ignored while
  a Claude alert is up and for drags out of the shelf.
- **Toasts** (his `IslandToast`): borrow the collapsed pill for 4 s, same kind replaces, queue of 2, hidden
  by a live Claude alert, 0.25 s cross-fade. Kind `shortcut` has its own 2.5 s slot shown even over an alert.
  Only shortcut decisions produce toasts so far (no battery / calendar sources on Windows yet).
- **Sounds:** his four `.m4a` files via NAudio (restart, never layer). Claude alert and Claude done (off by
  default), Pomodoro interval end (on). Settings (was a tray submenu); switching one on plays it.
- **Claude approval extras:** plan approval answers `allow` + `updatedInput` (it used to fail); his deny
  wording plus " and said: <words>"; his 2-line mono card; **Always…** with a Confirm/Back review that sends
  the suggestions verbatim as `updatedPermissions`; deny with a typed reason (bubble pill → field); "Plan
  ready" card.
- **Claude shortcuts** (held only while a request waits, 0.5 s after it appears, not while a field is
  typing): Approve **Ctrl+'**, Deny **Ctrl+Shift+'** (his Ctrl+Esc, but Windows holds that for Start: error
  1409; the code tries Ctrl+Esc first), options **Alt+1–4**, Approve = Next/Done on multi-select. A press
  while the Claude face isn't in view only reveals it (Deny always denies); the review needs 0.5 s in view.
- **Tests:** 93 passing (12 Pomodoro, 8 Shelf, 18 approval). The test project now targets Windows + WPF.

Session 4 (2026-12-02, pushed as 94dece3..98915cb):
- **Friendly activity line** (his `ClaudeActivity`): the working face's line under the headline, and the Home
  tile's second line while one session works, read "Editing App.cs", "Running dotnet", "Searching “Foo”",
  "Browsing example.com", "Delegating a task", "Using search files" (MCP). It used to be "Bash · <whole command>".
  The target is narrowed in the app, so the hook is unchanged: a path's file name, a URL's host, a command's
  program (past `cd`, `export`, `for … in`, `NAME=x`, PowerShell `$x = …`, `sudo`/`env`/…; backtick escapes for
  the PowerShell tool, backslash for Bash; `.exe` dropped). A target the hook cut at 120 characters
  (`ClaudeActivity.TargetCap`, now shared with `HookHandler`) never shows a part name: "Editing a file".
- **Usage-limit countdown** (his `ClaudeLimit`): the exact reset comes from the limit's transcript record
  (`quotaLimits.resetsAt`, else `apiErrorParams.rate_limit_info.resetsAt`, epoch seconds; every real limit in
  this PC's transcripts has it). The face's "3s ago" becomes "in 2h 14m" (to the minute, rounded up, ticks with
  the 5 s refresh); the pill reads "Limit · 9:30pm"; the detail line tells the reset in this PC's clock, as
  "Reset at …" once passed; the Home tile reads "5-hour limit" / "Resets in 2h 14m". With no exact reset it
  falls back to Claude's words as before, with no countdown.
- **Hero clipping fix:** the Pomodoro ring (and the Music art and the Claude marker) is 114 pt in a 104 pt content
  box (146 − band 32 − gap 2 − bottom 8), overflowing it by 5 above and below as his SwiftUI frame does. WPF
  clipped it to the box, cutting off the ring's top and bottom. `IsleStyle.HeroOverflow` (0,−5,0,−5) makes it take
  only the box in layout. The plain Claude face is now 146 tall like his, not 156. Checked live on the taskbar panel.
- **Settings window** (his `SettingsView`): 720 × 500, a 185 sidebar, his page order for what the port has:
  General, Appearance, then under Features Claude Code, Music, Pomodoro. WPF's Windows 11 theme
  (`ThemeMode.System`, follows light/dark). His row titles, captions, ranges and messages word for word.
  - General: Position (Top of screen / Taskbar; floating shows neither). His General (Isle shows, Show on,
    haptics, battery) has nothing behind it on Windows yet.
  - Appearance: Background Black / Glass / Prism with his subtitles; "Glow from the notch" only for Glass, with
    his no-notch caption (stored, never drawn). With Windows' Transparency effects off it says the island stays black.
  - Claude Code: the hook row (Install / Remove, his messages), Sounds (Alerts, Turn finished). Not ported:
    keep awake, the "In the notch" switches, guarded commands, the accent swatches.
  - Music: the Spotify sign-in (his page's waveform source and scrubber/shuffle switches aren't settings here).
  - Pomodoro: the switch; Intervals (Focus 1–90, Short 1–30, Long 1–60, sessions 1–8, the sound) and his footer.
  - Live preview (his `SettingsPreview`): a background change opens the island where it is, a Pomodoro change
    opens it on the Pomodoro face, held until the pointer has visited and left, or Settings closes or loses
    focus. Never over a drop or typing; a Claude request keeps its face. Checked live (taskbar panel).
- **Looks** (his `PanelBackground`; `panelBackground` / `panelNotchGlow` in settings.json; "smoked"/"fade" read
  as Glass):
  - Glass: Windows 11's blur of what's behind a window (the host backdrop, Windows.UI.Composition) in a
    click-through window just under the island (`GlassBackdrop.cs`). The island draws the material's shade
    (`IslandLook.GlassFill`: grey #1C1C1E at 55%) and his 25% tint over it; black covers it while closed and gives
    way between 0.1 and 0.6 of the open (smoothstep). Off the notch: glass closed too, his 0.12 hairline.
    The first try (acrylic via SetWindowCompositionAttribute, trimmed with SetWindowRgn) drew a dark box the size
    of the whole island window: Windows ignores a window region for that blur, and for the host backdrop too. So
    the blur is cut to the outline with bands (`GlassBands`, tested): one per pixel row where the edge curves, one
    per straight stretch, each a full-window visual with an inset clip. Before Windows 11 there's no host
    backdrop: Glass is then its shade alone, no blur (logged once). Checked live on the taskbar; not yet docked at
    the top or floating.
  - Prism: his shape (12 lip each side and below, top flare 6, bottom radius 32; 32 all round floating) and his
    shade (edge tint 0.12 to the horizon, lip tint 0.08 below, scrim 0.10 inset 17 with a 6 feather). No ribbon
    (off in his 1.3.2). His cap darkens only what's lighter than grey 0.34; Windows can't, so it's an even
    black that takes white to his 0.459. No refraction (Liquid Glass) and no blur (his has none either).
  - Black floating: his 0.2 hairline and soft shadow (0.42, 12, drop 5).
  - Not drawn on Windows: the notch glow, Prism's notch shade, Bleed (all need a camera notch in his code).
  - Taskbar mode: the pop-up wears the background; the pill stays black.
- **Tests:** 144 passing (29 in `ActivityTests.cs`, 17 in `LookTests.cs`, 5 in `GlassBandsTests.cs`).

## Open / next

- Not verified live (session 4): the countdown on a real limit (needs one to happen); the activity line was
  checked against a live hook record only; Glass and Prism on screen (top, floating and taskbar), the backdrop
  following the outline while it springs, and the floating rim/shadow. The Settings window and the Pomodoro
  preview were checked on the taskbar.
- Known gaps from session 4: his glass legibility lifts (secondary text lifted 0.42 on glass, text shades) are
  not ported, so captions on Glass/Prism over a bright window may read faint. His v1.3.2 Claude face uses
  `ClaudePanelLayout` (a 468 pt column, wings in the band); the port's still has the 114 pt marker layout.
- Not verified live (session 3: only "starts with no errors" was checked):
  - Pomodoro face, ring and pill layouts, the interval-end sound.
  - Shelf face, thumbnails, drag out; the drop face and both targets; WPF drag-leave handling (a leave
    with no enter behind it ends the drop). Drags from an elevated app can't reach Isle (UIPI).
  - Toast fade and widths on the pill and the taskbar capsule.
  - The approval card, Always… review, deny field, plan card; the shortcuts and their toasts.
  - Claude alert/done sounds.
- Not verified live (earlier):
  - Spotify Web API: sign-in, polling, remote controls, the device line, this-PC detection (by machine name).
  - Process loopback with music actually playing.
  - Desktop-window Jump.
  - Taskbar shrink / move / hide with many apps.
  - Full-screen hide with a real full-screen app.
  - Alt+Left/Right and drag paging.
  - The question UI with real `AskUserQuestion` calls.
  - Question panel height for 4 options with descriptions: it may clip at 230. Isle's `ClaudePanelLayout`
    fitting is not ported.
  - From session 1: a real touchpad swipe (tune `SwipeGain`), hover-open on a floating pill, taskbar
    auto-hide, left-aligned icons, top taskbar, reply injection, the done / subagent / limit lines.
- **Next, in order:** live-verify sessions 3 and 4; the glass legibility lifts; Agenda face; toast sources (battery, Bluetooth devices, session done); shortcut hints on the
  buttons; track-change crossfade. Full gap list in `ROADMAP.md`.
- Known small deviations: Fluent glyphs for his SF Symbols; no 0.2 s crossfades on Pomodoro text or the
  shelf fan; shelf thumbnails don't refresh when a file's contents change; the approval card's stroke is
  fixed amber; no guarded-command chip.
- Possible: a longer hold time (0.35 s to 0.6 s) if accidental pick-ups happen.
- Ideas offered, not started: step trail (`ClaudeActivity` has no past-tense phrase yet; his `pastPhrase` is the model); iPad audio (show the equalizer whenever audio plays without SMTC
  track info, or a mic-input mode).

## User preferences

- They want a plan in chat first for bigger features ("tell me if it's possible and how before executing").
- Keep screenshots to a minimum to save usage, and prefer build + tests.
- Use Edit, not Python/sed heredocs, for C# lines with backslashes (escaping broke builds several times).
- **Update this file at the end of every session**, or after any big change.
