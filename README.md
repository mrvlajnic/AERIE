# AERIE

**Status: AERIE 1.0.0 — unsigned release.**
[Release notes](docs/release-1.0.0.md) · [changelog](CHANGELOG.md) ·
[privacy](docs/privacy.md) · [roadmap](docs/roadmap.md)

AERIE is a Windows-first browser built on Microsoft WebView2. It starts from
**Search**, the open-source browser for macOS by
[Office Commun](https://officecommun.com): the same philosophy — tabs that stay
out of the way, one field, no account, no telemetry — reimplemented for Windows
in C#/.NET.

This repository holds the former **Search for Windows** prototype, now AERIE.
The binary, namespaces, settings folder and installer are AERIE's; the code
still follows the inherited port's layout while the architecture is being
established.

![AERIE code audit treemap](docs/windows-port-audit.svg)

*Audit of the current prototype — 63 findings: **59 fixed (94%)**, no blockers,
no majors, 3 informational notes and 1 accepted risk (unsigned releases).
Section percentages show how much of each area is fixed. Tiles are coloured by
severity and sized by impact; the full map is
[docs/windows-port-audit.svg](docs/windows-port-audit.svg).*

## Installing 1.0

Download the assets from the [v1.0.0 release](https://github.com/mrvlajnic/AERIE/releases/tag/v1.0.0).
The build is **unsigned**: Windows SmartScreen shows "Windows protected your PC" on
first run; choose **More info → Run anyway**. Compare each file with
`SHA256SUMS.txt` (`Get-FileHash .\AERIE-setup.exe -Algorithm SHA256` or
`sha256sum -c SHA256SUMS.txt`). The release notes explain the installer,
portable exe, standalone exe and portable zip.

## What works today

- One field for addresses and searches, with completion from local history
- Tabs down the side or across the top, pins, spaces, session restore
- Reading mode, element hiding, network-level ad blocking
- History, settings, private tabs, spaces with their own sign-ins
- Bookmarks: the star, the bar, the manager, and import from Chromium's
  `Bookmarks` JSON or an exported HTML file
- Import history and bookmarks from Chrome, Edge and Firefox through the
  History panel
- Chrome extensions through WebView2's extension support, with a plain-language
  permission sheet before install
- A notify-only update check in Settings; nothing installs itself

## Known issues

The audit found 63 issues; **59 are fixed (94%), with no blockers and no majors
left.** Three findings are informational, and one is accepted: **1.0 ships
unsigned**, so Windows SmartScreen will warn until a code-signing certificate is
bought.

The largest remaining items:

- **Unsigned releases** — accepted for 1.0. Every executable and the installer
  are signed only when `WINDOWS_CERT_BASE64` and `WINDOWS_CERT_PASSWORD` are set
  as repository secrets; otherwise Windows shows "More info → Run anyway".
- **Interaction tests** — CI runs a UIA startup smoke and an interaction suite
  (address field, Ctrl+L/T/W/K, Ctrl+Tab, F5, find, downloads, a notification
  permission prompt, bookmarks, private tabs, session restore). High contrast
  follows the Windows palette; a 200% scaling and screen-reader pass is still
  manual.
- **Distribution** — a per-user installer is built and Settings checks for a
  newer release, but there is no auto-update yet.
- **WebKit** — not built or shipped. The source remains, but the Playwright
  WinCairo build crashed with a native access violation on a real page;
  fixing that is a native-engine project, not a 1.0 task.

Fixed in this batch, each verified against the running build:

- **Typing** — `InvariantGlobalization` made every WPF text box read-only.
- **Page-focused shortcuts** — Ctrl+L/T/W/K/R, Ctrl+Tab, F5, F6 and Alt+arrows
  now reach the window through an injected key bridge.
- **Top-tabs layout** — it had no address field at all; it does now.
- **Private tabs** — the omnibox no longer shows history or completions there.
- **Focus** — selecting a tab or dismissing a sheet no longer steals focus from
  an open panel.
- **Omnibox** — no longer dismisses on the activation bounce while opening,
  follows the browser window when it moves, and retries focus if Windows refuses
  activation.
- **Small input fixes** — the placeholder no longer covers a filled URL, typing
  in the empty state opens the field, Tab walks the suggestions, a bad custom
  engine no longer crashes, and horizontal wheel scrolling over the tabs works.
- **WebKit** — callbacks are marshalled to the UI thread and the eval map is
  concurrent.
- **Performance** — background tabs are frozen once per rest instead of every
  10 seconds (the WebKit GC storm), and minimise no longer runs a blocking GC.
- **Rendering** — the chrome is rebuilt only when its structure changes; titles,
  icons, audio and the address update in place, and a tab switch touches only
  the two pages involved.
- **History** — snapshots (2,000-entry cap) are serialized on a worker and
  flushed on exit, so a large history no longer blocks the UI thread.
- **Orphans** — a kill-on-close job object ties WebView2/WebKit children to the
  app, and the single-instance mutex and pipe are keyed by data folder.
- **Shield** — a compact public-suffix list replaces the two-letter heuristic.
- **Crashes** — two silent retries a minute, then a crash page with Ctrl+R;
  WebKit gets the same treatment instead of an endless reload.
- **Permissions** — camera, microphone, location and notifications ask once per
  site and are remembered; private tabs ask every time, and Settings can forget.
- **Downloads** — a Save dialog per download and a completion toast.
- **Space deletion** — a fresh space's profile and cookies are deleted with it.
- **History** — URL identity dedupes fragments and strips credentials; ranking
  is match quality × log(2 + frecency); one letter finishes a front door; a
  typo within one edit still finds the page.
- **Hidden elements** — a document receives only its own host's selectors; a
  cross-host link gets the new host's CSS once it commits.
- **Memory** — at most **10** background pages stay awake (`maxAwakeTabs` in
  settings.json), least-recently-used first, and Windows' low-memory signal
  sleeps three more. Per-tab controllers remain, but what stays resident is
  bounded instead of growing with the tab count.
- **Isolation** — Chromium's `--process-per-site` is **off by default**; it
  shares one renderer between same-site pages, which saves memory but weakens
  the walls between them. The Settings toggle (`processPerSite`) opts in.
- **Pop-ups** — a window a page opens without a click is refused and reported;
  a clicked one becomes a tab.
- **Lean mode** — opt-in (`lean`): a smaller disk cache, a capped JavaScript
  heap and no GPU shader cache. It no longer uses Chromium's
  `--enable-low-end-device-mode`, which on some Windows GPUs dropped the
  compositor to 4-bit colour and posterised every photo.
- **WebKit extensions** — `permissions` answers from the manifest instead of
  "yes" to everything, and alarms persist to `alarms.json` and re-arm after a
  restart.
- **Installer** — Inno Setup builds a per-user installer in CI. It is signed
  when the certificate secrets are configured; otherwise it is unsigned.
- **Find** — Ctrl+F asks for text and uses the engine's own highlighter
  (`WKPageFindString` on WebKit, `window.find` on WebView2).
- **Tests** — the tautological history cap test now asserts LRU eviction, and
  the `^` DNR case no longer codifies over-blocking.
- **Storage** — a damaged JSON file is moved aside as
  `*.unreadable-<time>-<id>` (and logged) instead of being overwritten; reads
  accept any property casing, and every write uses a unique temp file.
- **WebKit loopback** — origins are compared exactly (scheme, 127.0.0.1/localhost,
  exact port), `__search/runtime.js` is self-only, the background page needs a
  per-run token, and web-accessible files honour their `matches`. Dormant while
  the WebKit extension host stays disabled, but safe if it is ever re-enabled.
- **Extension popups** — focused when they open, and a 300 ms grace stops the
  activation bounce from closing them immediately.
- **CI and packaging** — releases wait for the memory benchmark, and every
  build runs a UIA smoke plus interaction and session suites: window, page
  title, accessible buttons, the address field, shortcuts, downloads, a
  permission prompt, bookmarks, private tabs, session restore and an empty
  `errors.log`.
- **Lifecycle** — page-init failures are visible, links arriving during startup
  are queued, and DevTools are off in release unless enabled in settings.
- **Accessibility** — every button, tab, pin and toggle is now Tab-reachable,
  activates with Enter or Space, shows a focus glow, and exposes a real UIA
  Button with an Invoke pattern (checked through the accessibility tree).
  High contrast follows the Windows palette.
- **CRX3** — the signature and extension id are verified over the signed
  header and archive before anything is unpacked; tampered, wrong-id, CRX2 and
  zip-traversal packages are rejected (108 tests).
- **WebKit extensions** — the page-world runtime is disabled: any page could
  act as an installed extension. The menu and settings explain it; WebView2
  remains the supported extension path.
- **Core parser** — `search:` is no longer treated as a URL, any IPv6 literal
  parses, file URLs may contain spaces, and titles decode their paths; a parser
  regression corpus brings the suite to 108 tests.
- **Cosmetic blocking** — the ad-slot CSS is emitted one rule per selector, so
  one selector the engine stops understanding cannot disable the rest.
- **CI** — the benchmark job now fails when the WebView2 run crashes or writes
  no report.

## Building

Requirements: Windows 10/11, the .NET 8 SDK or newer, and the WebView2
Evergreen Runtime (present on Windows 10 and 11 by default).

```
dotnet build AERIE.sln
dotnet test AERIE.sln
dotnet publish src/AERIE -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o out
```

Run `out\AERIE.exe`. The framework-dependent build needs the .NET 8 Desktop
Runtime; a self-contained build is available with `--self-contained true`.

CI also runs a UIA startup smoke and the interaction suite in
`tools/interaction.ps1`: the address field, Ctrl+L/T/W/K, Ctrl+Tab, F5, Find,
the tab switcher, a download through the Save dialog, a notification
permission prompt, bookmarks (star, bar, manager, restart), private-tab
isolation and session restore. `tools/session.ps1` restores 100 tabs, a pin and
two spaces after a clean close and after a forced kill. The release-gate soak is
`tools/soak.ps1 -Exe out\AERIE.exe -Data <folder> -Minutes 30 -Tabs 20`.

## Troubleshooting

`errors.log` in the settings folder (`%LOCALAPPDATA%\AERIE`, or the `--data`
folder) keeps managed exceptions; it is rotated to `errors.log.old` at 1 MB.
`--trace` writes `trace.log` step by step, and `--bench` always does. A hard
native crash is collected as a Windows Error Reporting dump by the CI benchmark
job; locally, enable WER LocalDumps for `AERIE.exe` if you need one.

## A note on the name and icon

The binary (`AERIE.exe`), namespaces, settings folder (`%LOCALAPPDATA%\AERIE`),
installer and the feather icon are AERIE's. On first start, an existing `Search`
profile is moved across.

## Attribution

Search for Mac is by [Office Commun](https://officecommun.com), MIT-licensed —
see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
AERIE is an independent, unofficial Windows implementation; it is not affiliated
with or endorsed by Office Commun. "Search" remains Office Commun's name; the
AERIE feather icon is AERIE's own.

The inherited port's own notes — feature table, memory measurements, WebKit
caveats — are kept in [docs/port-README.md](docs/port-README.md).
