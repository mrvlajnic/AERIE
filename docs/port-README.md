# Search for Windows — inherited port notes

> **Historical notes.** This file is inherited from the Search for Windows
> prototype and is kept for its feature table, memory measurements and WebKit
> caveats. Product and download names have since changed to AERIE, and some
> status lines are outdated. The current state is in
> [../README.md](../README.md) and [roadmap.md](roadmap.md).

AERIE began as a Windows port of [Search](https://searchbrowser.app), the small,
fast, quiet browser for the Mac by
[Office Commun](https://officecommun.com) ([source](https://github.com/driceroland/Search), MIT).
This was an unofficial port: Office Commun does not make or support it.

A row of tabs, down the left or across the top, and the page. No toolbar, no start page,
no account, no telemetry.

## Two engines

**WebView2** is Microsoft Edge's Chromium engine. Every Windows 10 and 11 PC already has it, so AERIE is a single ~3.8 MB exe. **This is the default, and the one that uses the least memory.**

**WebKit** is the engine Search uses on the Mac, through WebKit's own Windows port (WinCairo, as built by Microsoft's Playwright project). AERIE no longer builds or ships it: the source remains, but the WinCairo build crashed with a native access violation on a real page. The notes below are historical.

### What the measurements say

CI ran the same six sites in both engines on the same Windows machine before WebKit was demoted. It added up the private memory of every process the browser started:

| Private MB (processes) | Empty window | 6 tabs open | Background tabs frozen | Background tabs asleep |
|---|---:|---:|---:|---:|
| WebView2 | 46 (1) | 680–707 (13–14) | 580–621 (13) | 266–295 (7) |
| WebKit, GPU compositing on | 310 (1) | 3,493 (17) | 3,553 (17) | 1,656 (7) |

The WebView2 figures span several runs. WebKit completed the benchmark once.

**This WebKit build uses about five times WebView2's memory with the same tabs open,** and freezing background tabs doesn't bring it down. Pages loaded about as fast in both.

**WebKit on Windows is an experiment, not a recommendation:**
- **Security:** it's built for testing, not shipped in any browser. It gets security fixes only when Playwright rebuilds it, and its Windows sandboxing is weaker than Edge's.
- **Stability:** the six-site benchmark reproduced a native access violation (`0xC0000005`) on a real page; the binary is no longer built.
- **No content blocker:** this build can't compile content rules at all, so network-level ad blocking and extensions' `declarativeNetRequest` rules can't work on it. The ad blocker falls back to hiding empty ad slots on the page.
- **Missing for now:** downloads and fullscreen handling. Find, print and picture-in-picture work; password saving is a WebView2 feature.

## Download

Get the builds from the **Actions** tab (artifact `AERIE-windows`), or from Releases once a `v*` tag is pushed:

| File | Size | Needs |
|---|---|---|
| `AERIE-win-x64.exe` / `AERIE-win-arm64.exe` | ~3.8 MB | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows offers to install it the first time) |
| `AERIE-win-x64-standalone.exe` / `…arm64-standalone.exe` | ~60 MB | nothing |
| `AERIE-setup.exe` | ~3 MB | the .NET 8 Desktop Runtime; per-user install |
| `AERIE-portable-win-x64.zip` | standalone + docs | nothing; unzip and run `AERIE-win-x64-standalone.exe` |

The 1.0 builds are **unsigned**: Windows SmartScreen shows "More info → Run anyway" on first run. Verify against `SHA256SUMS.txt` on the release page.

The experimental WebKit build is no longer built or shipped; the source remains in the tree for a future experiment.

The WebView2 builds need WebView2, which Windows 10 and 11 already have. If it's missing, AERIE links to the installer.

## Memory

AERIE is built to use as little RAM as it can, whichever engine draws the pages.

**Both engines:**
- **Restored tabs cost nothing.** Tabs from your last session come back as addresses only until you click one.
- **Background tabs are frozen after 20 seconds.** A tab you leave is told to use as little memory as it can, then frozen. With WebView2 that's `TrySuspendAsync`. With WebKit the page is taken out of the window and its timers are throttled.
- **Idle tabs sleep after 10 minutes.** The page is closed and the tab is just an address until you click it.
- **Tabs playing sound are left alone.**
- **Minimising the window** freezes every page and compacts the app's own memory.

**WebView2 only:**
- **Same-site tabs can share a process** (`--process-per-site`). It is off by default because sharing a renderer weakens isolation; opt in in Settings › Memory.
- **Lean mode** is opt-in: a smaller disk cache and a capped JavaScript heap. It does not use Chromium's `--enable-low-end-device-mode`, which could drop the compositor to 4-bit colour.

**WebKit only:**
- **No idle processes:** no prewarmed or cached spare processes.
- **Small caches:** the smallest cache model, and no back-forward cache in lean mode.
- **No GPU compositing in lean mode:** pages are drawn in software instead.
- **Optional shared process (experimental, currently crashes):** *all tabs of a space share one page process*. One crash takes every tab down, and sites aren't kept apart.

**Measured, not guessed.** CI runs `AERIE.exe --bench` on the WebView2 build. The WebKit figures above come from the older two-engine runs, whose per-process breakdown is in the job summary of that *Build* run's log.

## What carries over

| Search for Mac | AERIE | Shortcut |
|---|---|---|
| One field for addresses and searches, finished from your own history | ✓ | Ctrl+L, Ctrl+T, F6, Alt+D |
| Tabs down the side or across the top | ✓ | Ctrl+Shift+S |
| Fold the sidebar away; the left edge brings it back | ✓ | Ctrl+S |
| Pins: a letter or favicon, kept across restarts; closing one puts it to sleep | ✓ | Ctrl+D pins / unpins |
| Spaces, each with its own icon; "signed in" or "fresh" (own cookies and sign-ins) | ✓ (fresh spaces use their own WebView2 profile) | Ctrl+Alt+← / →, two-finger swipe over the tabs |
| Search open tabs | ✓ | Ctrl+K |
| Reading mode (the same extraction script as the Mac app) | ✓ | Ctrl+Shift+R |
| Floating video above every app | ✓ (Chromium picture-in-picture) | Ctrl+Shift+P |
| Ad blocker that runs before the page | ✓ (network-level request blocking plus the same short cosmetic list) | per site from the lock icon |
| Hide anything, for good, on that site | ✓ | Ctrl+Shift+H; review with Ctrl+Shift+U |
| Private tabs | ✓ (InPrivate) | Ctrl+Shift+N |
| Reopen closed tab | ✓ | Ctrl+Shift+T |
| Copy clean link (tracking parameters removed) | ✓ | Ctrl+Alt+C |
| History panel | ✓ | Ctrl+H |
| Bookmarks: star, bar, manager, import | ✓ (internal Chromium JSON or exported HTML) | Ctrl+Shift+D / Ctrl+Shift+B |
| Import history and bookmarks | ✓ Chrome/Edge History, Firefox `places.sqlite` | |
| Web Inspector and console | ✓ (Edge DevTools) | F12, Ctrl+Shift+I, Ctrl+Shift+J |
| Chrome extensions from the Chrome Web Store | ✓ see below | |
| Passwords | ✓ saved by WebView2, encrypted with your Windows account (not Windows Hello-gated) | |
| Light, dark, or as the system is | ✓ | |
| Default browser | ✓ Settings › This PC | |
| Notify-only update check | ✓ Settings › Check for Updates (opens the release page) | |
| Rename, duplicate, mute, drag to reorder, middle-click to close | ✓ | |
| Find, print, zoom | the engine's own dialog | Ctrl+F, Ctrl+P, Ctrl+ + / − / 0 |

**Not ported yet:** Split View, Sync, automatic updates (Settings has a
notify-only update check), password import, the AI features, passkeys via
Windows Hello, Translate, site styles, and the many smaller features in the Mac
app's 117k lines. Extension popups open in a small window rather than anchored
to a toolbar button.

## Chrome extensions

Open an extension's page in the Chrome Web Store, then use the puzzle button › *Add This Extension*. Or paste the link in Settings › Extensions, or load an unpacked folder.

Before an extension is added, AERIE reads its manifest and shows a permission sheet: plain-language capabilities and the sites the extension asks to read or change. Settings › Extensions shows the same sheet again, an Enable toggle and Remove to revoke it.

- **On WebView2,** extensions run in Edge's own extension support.
- **On WebKit,** extension support is **disabled** in the current build: its page-world bridge let any page act as an installed extension. The notes below describe the implementation, kept for a possible re-enable. AERIE's own extension engine stands in for Safari's:
  - **Its own origin:** each extension's files are served on a private loopback port (`http://127.0.0.1:port/`), standing in for `chrome-extension://id/`.
  - **Background:** a hidden page stands in for the background service worker (`importScripts` works).
  - **Content scripts** run in every page they match, with their CSS, at their `run_at` time.
  - **APIs:** `runtime` (messages, ports, `onInstalled`), `storage` (local, sync, session, `onChanged`), `tabs`, `scripting`, `i18n`, `alarms`, `action` (badge, popup), `webNavigation`, `notifications`, `permissions`.
  - **Network rules:** the runtime can compile `declarativeNetRequest` static, dynamic and session rules to WebKit's content blocker, but this WinCairo build cannot compile content rules at all, and extension support is disabled. Redirect and header-changing rules are skipped.
  - **Not yet:**
    - `webRequest` blocking, which WebKit's API can't intercept. So classic uBlock Origin won't work; uBlock Origin Lite will.
    - Showing context menus.
    - `identity`, `offscreen` beyond a stub, and native messaging.
  - **Known gap:** content scripts share the page's JavaScript world rather than an isolated one. The page can't reach `chrome.*`, but unlike in Chrome it can see the DOM changes and prototypes a content script touches.

## Where things are kept

Everything is in `%LOCALAPPDATA%\AERIE` (an existing `Search` profile is moved there on first start): `settings.json`, `session.json`, `history.json`,
`bookmarks.json`, `hidden.json`, `extensions.json`, and the engine's data in `Web\`. Nothing leaves the PC except
the pages you ask for and their icons.

## Building

```
dotnet test AERIE.sln
dotnet publish src/AERIE -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o out
```

The window is built in C# without XAML and references WPF directly, so it builds from Windows,
macOS or Linux (`EnableWindowsTargeting`). It only runs on Windows.

- `src/AERIE.Core`: platform-free logic (address parsing, search engines, the ad blocker,
  clean links, history, hidden elements, Chrome Web Store packages) plus the injected scripts. Unit tested.
- `src/AERIE`: the WPF window, panels, settings, and `Engines/` (the WebView2 engine, the WebKit engine through WebKit's C API, and the extension runtime host).

`dotnet build` works anywhere. The WebKit engine source remains, but CI no
longer builds or ships it: to try it, place the Playwright WinCairo files beside
a published `AERIE.exe`. See `.github/workflows/build.yml` for how the
WebView2 build is produced.
