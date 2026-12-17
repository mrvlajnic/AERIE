# AERIE 1.0.0

A small, quiet Windows browser built on Microsoft WebView2: tabs that stay out
of the way, one field, spaces, no account, no telemetry.

This is the first AERIE release. It is **unsigned**.

## Downloads

| File | What it is |
|---|---|
| `AERIE-setup.exe` | Per-user installer. Needs the .NET 8 Desktop Runtime (Windows offers it on first launch). |
| `AERIE-win-x64.exe` / `AERIE-win-arm64.exe` | Single-file exe. Needs the .NET 8 Desktop Runtime. |
| `AERIE-win-x64-standalone.exe` / `AERIE-win-arm64-standalone.exe` | Self-contained single-file exe; nothing else to install. |
| `AERIE-portable-win-x64.zip` | Self-contained x64 exe with `README.md`, `LICENSE` and `THIRD-PARTY-NOTICES.md`. |

All builds need Microsoft's WebView2 Evergreen Runtime, which Windows 10 and 11
already have.

## Unsigned build

Windows SmartScreen shows **"Windows protected your PC"** on first run. Choose
**More info → Run anyway**. The executables and installer are not code-signed
yet; this is the audit's one accepted risk.

**Verify the download.** Compare each file with `SHA256SUMS.txt`:

```powershell
Get-FileHash .\AERIE-setup.exe -Algorithm SHA256
```

or on Linux/macOS:

```sh
sha256sum -c SHA256SUMS.txt
```

## In this release

- **Bookmarks** — star in the address chip (`Ctrl+Shift+D`), bookmarks bar,
  searchable manager (`Ctrl+Shift+B`), import from Chromium `Bookmarks` JSON or
  exported HTML.
- **Import** — Chrome/Edge history and Firefox `places.sqlite` history and
  bookmarks through the History panel (`Ctrl+H`); databases are copied before
  reading and merged by URL identity.
- **Extensions** — a plain-language permission sheet before install; Settings ›
  Extensions can show permissions again, enable/disable, or remove an extension.
- **Notify-only update check** — Settings › Check for Updates opens the release
  page if a newer release exists; nothing installs itself.
- **Privacy** — no account, no telemetry, no crash reporting. See
  `docs/privacy.md` in the repository.
- **Accessibility** — high contrast follows Windows; buttons, tabs, pins and
  fields expose accessible names; the interaction suite fails if a chrome
  button is unnamed.
- **Tests** — 122 unit tests, a UIA interaction suite and a 100-tab/forced-kill
  session suite run in CI, plus a memory benchmark with regression limits.

## Fixed

- Downloading a file no longer leaves the tab on the file's URL (and a restart
  no longer reopens the Save dialog).
- Background exceptions are written to `errors.log`; the log is bounded and
  rotated.
- The inherited audit's typing/focus, shortcut, private-tab, history, crash,
  permissions, popup, extension package and storage findings are fixed.

## Known limitations

- No automatic updates; the update check only reports and opens the release
  page.
- WebKit is not built or shipped. The Playwright WinCairo build reproduced a
  native access violation (`0xC0000005`) on a real page; the source remains for
  a future experiment.
- Passwords are saved by WebView2 only; password import is not supported.
- Split View, sync, passkeys/Windows Hello, translate, site styles and the Mac
  app's AI features are not ported yet.
- Screen-reader live announcements for tab/page changes are not implemented;
  all controls and fields expose accessible names.
- Chromium's extension host decides runtime site access from the extension's
  manifest; AERIE shows the declared permissions and can disable or remove the
  extension.

## Privacy

AERIE does not contact a server of its own. The only automatic requests are for
pages and icons you ask for; **Check for Updates** contacts
`api.github.com` only when you click it. All profiles, history, bookmarks and
settings stay in `%LOCALAPPDATA%\AERIE`. Full statement:
[`docs/privacy.md`](https://github.com/mrvlajnic/AERIE/blob/main/docs/privacy.md).

## Source

AERIE is an independent, unofficial Windows port inspired by Search for Mac by
Office Commun (MIT). See `LICENSE` and `THIRD-PARTY-NOTICES.md`.
