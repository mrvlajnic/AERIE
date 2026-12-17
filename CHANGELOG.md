# Changelog

## 1.0.0 — 2026-12-17

The first AERIE release, unsigned.

### Added

- **Bookmarks** — a star in the address chip (`Ctrl+Shift+D`), a bookmarks bar
  above the page, and a searchable manager (`Ctrl+Shift+B`) with import.
- **Import** — Chromium `Bookmarks` JSON and exported HTML; Chrome/Edge
  `History` SQLite; Firefox `places.sqlite` history and bookmarks. Merged by
  URL identity, with databases copied before reading.
- **Extension permission sheet** — before an extension is installed, its
  manifest is explained in plain language (capabilities and the sites it can
  read or change). Settings › Extensions can review permissions, enable or
  disable, and remove (revoke) an extension.
- **Notify-only update check** — Settings › Check for Updates asks GitHub for
  the latest release and opens its page; nothing is downloaded or installed.
- **High contrast** — the chrome follows the Windows high-contrast palette;
  every button, tab, pin and field exposes an accessibility name.
- **Tests** — an interaction suite (address field, shortcuts, find, downloads,
  permission prompt, bookmarks, private tabs, session restore) and a session
  suite (100 tabs, a pin, two spaces, forced-kill restore) run in CI.

### Changed

- WebKit is no longer built or shipped. The source remains, but the Playwright
  WinCairo build reproduced a native access violation (`0xC0000005`) on a real
  page. WebView2 is the only release engine.
- The audit's remaining minor (release signing) is accepted: 1.0 is unsigned.
- A download no longer leaves the tab on the file's URL.
- The portable zip adds the standalone x64 exe with `README.md`, `LICENSE` and
  `THIRD-PARTY-NOTICES.md`.

### Fixed

- Downloading a file and restarting no longer reopens the download URL.
- Background exceptions are recorded in `errors.log` alongside UI exceptions.
- Audit fixes carried in this release include typing/focus, page-focused
  shortcuts, private-tab omnibox isolation, omnibox focus, top-tabs address
  field, history ranking and identity, crash recovery, per-site permissions,
  download dialog, space profile deletion, memory bounds, popup gating,
  extension package verification, hidden-element host scoping, CI checks and
  honest status documentation.

### Known limitations

- The release is unsigned, so Windows SmartScreen warns on first run.
- No automatic updates; the update check only reports and opens a page.
- WebKit is not built or shipped.
- Passwords are WebView2-only and cannot be imported.
- Split View, sync, passkeys/Windows Hello, translate and the Mac app's AI
  features are not ported yet.
- Screen-reader live announcements for tab/page changes are not implemented;
  controls and fields expose accessible names.
