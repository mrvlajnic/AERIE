# AERIE roadmap

**Baseline (2026-12-10, after the docs refresh):** `dotnet build` 0 warnings /
0 errors, `dotnet test` 108/108 passing, UIA smoke OK (13 accessible buttons),
code audit 59/63 fixed — 0 blockers, 0 majors, 3 informational, 1 accepted
(unsigned releases).

**Decisions taken:**

- **1.0 ships unsigned.** Signing is accepted as a documented risk, not fixed.
- **WebKit is frozen.** Its binary is no longer built or shipped; the source
  remains for a future experiment.
- **Auto-update waits until after 1.0.** 1.0 gets a notify-only update check.

**Goal:** a stable, honest, unsigned 1.0 that a technical user can run daily.
Signing and auto-update come after the product is worth updating.

**Assumption:** one developer, part-time. WebView2 is the product engine;
WebKit is an experiment with no feature work.

**Status:** AERIE 1.0.0 released (unsigned) on 2026-12-17. CI passed the build,
memory benchmark, interaction/session suites, the 30-minute soak and the
release job. The manual 200% scaling/screen-reader pass and the fresh-VM
install/uninstall hand-test were not done before 1.0.0 and stay open;
screen-reader live announcements are a documented known limitation.

## Order of work

1. **Stability and tests** — no known crashes, no data loss.
2. **Daily-use gaps** — bookmarks, import, accessibility.
3. **Distribution** — unsigned installer, checksums, update check.
4. **Signing and auto-update** — after 1.0.
5. **Parity** — sync, Split View, passkeys, AI, much later.

## Phase 0 — Close the audit and make the docs true (2–4 days)

- [x] **Signing: accepted risk.** No certificate for 1.0. README and the audit
      record say "unsigned" plainly; the audit closes at 59/63 fixed, 3
      informational and 1 accepted risk. Revisit before auto-update.
- [x] **Stale docs.** README, port notes and the audit map now match the code:
      the feather icon, AERIE names, current WebKit status and the opt-in
      process/lean settings.
- [x] Re-ran build, tests and the UIA smoke: 0 warnings / 0 errors, 108/108
      tests, smoke OK with 13 accessible buttons.

**Exit:** the audit record is honest (59/63 + 3 informational + 1 accepted risk);
README and port notes match the code.

## Phase 1 — Stability and test coverage (2 weeks)

- [x] **WebKit: freeze.** Removed from the release assets, the default
      download and CI. The source remains; nothing is built or shipped.
- [x] **WebKit crash timebox.** Reproduced the crash with the six-site bench:
      exit `0xC0000005` and a WER minidump. It is a native WinCairo failure,
      not a 1.0 task, so the binary is no longer built.
- [x] **Interaction tests.** `tools/interaction.ps1` drives the accessibility
      tree through the address field, Ctrl+L/T/W/K, Ctrl+Tab, F5, Find, the tab
      switcher, a download through the Save dialog, a notification permission
      prompt, private-tab isolation and session restore. It runs on every push.
- [x] **Interaction tests, part 2.** The local server serves a download and a
      page that asks for notifications; the test clicks through both.
- [x] **Accessibility names.** The omnibox, tab switcher, history search and
      prompt fields now expose names to UIA and screen readers. The interaction
      suite fails if any button in the chrome has no accessible name.
- [x] **High contrast and DPI.** Theme follows the Windows high-contrast
      palette; the manifest is PerMonitorV2, so 200% scaling is not a blurry
      bitmap.
- [ ] **Accessibility polish.** A manual 200% scaling pass and screen-reader
      announcements for tab and page changes.
- [x] **Crash artifacts.** `errors.log` is bounded and rotated, background
      exceptions are logged, `--trace` writes `trace.log`, and WER dumps are
      documented (CI collects them for the benchmark).

**Exit:** the top shortcuts are covered by CI; a 30-minute soak with 20 tabs
has no crash; WebKit is either stable or its binary is no longer built.

**Progress (2026-12-11):** WebKit is no longer built or shipped after a
reproducible native crash; the interaction suite is green locally and wired
into CI, including downloads, a permission prompt and named buttons; crash
artifacts are documented and high contrast follows the Windows palette.
Remaining: the 200% scaling/screen-reader pass and the 30-minute soak.

## Phase 2 — Daily-driver gaps (4–6 weeks)

- [x] **Bookmarks.** The star in the address chip, a bar above the page and a
      Ctrl+Shift+B manager, written to `bookmarks.json` through the atomic
      `Store`. The interaction suite covers add, bar, manager, restart and
      remove.
- [x] **Import bookmarks.** Chromium's internal `Bookmarks` JSON and an
      exported HTML file; dedupe by URL identity and report the count.
- [x] **Import history and Firefox.** Chrome/Edge History SQLite and Firefox
      `places.sqlite` (history and bookmarks). The database is copied to a temp
      file before reading; no password import.
- [x] **Extension permission review.** Before install a sheet lists what the
      manifest asks for in plain sentences and the sites it covers; Settings ›
      Extensions shows it again with Enable and Remove (revoke). Chromium's
      extension host still decides runtime site access from the manifest.
- [x] **Session robustness.** `tools/session.ps1` restores a session with 100
      tabs, a pin and two spaces, survives a forced kill, and keeps the pin,
      spaces and selection after a clean close.
- [x] **Update check, notify only.** Settings › Check for Updates asks GitHub
      for the latest release tag and opens the release page (or says no release
      exists). Nothing is downloaded or installed.

**Exit:** bookmarks survive a restart; import produces the right counts; a
100-tab session restores; extension permissions are visible and revocable.

**Progress (2026-12-17):** Phase 2 is complete: bookmarks, Chromium/HTML and
Chrome/Edge/Firefox import, the extension permission sheet with review,
disable and remove, the 100-tab/crash session suite, and the notify-only update
check. Next: Phase 3 release work.

## Phase 3 — 1.0 release (done 2026-12-17)

- [x] Release checklist: unsigned installer and portable zip, SHA-256 hashes,
      changelog, SmartScreen "More info → Run anyway" note, privacy statement.
      WebKit is not a release asset.
- [x] Regression gates: 122 unit tests, UIA interaction and session suites,
      memory benchmark thresholds, and the 30-minute 20-tab soak all passed in
      the `v1.0.0` CI run; `errors.log` stayed empty.
- [x] Tag 1.0.0 and publish — assets, `SHA256SUMS.txt` and curated release
      notes are on the GitHub release.

**Exit:** 1.0 is published. A hand-test of install, update-by-hand and
uninstall on a fresh Windows VM, and the manual 200% scaling/screen-reader
pass, remain open follow-ups.

## Phase 4 — After 1.0

- [ ] **Signing, then auto-update.** SignPath Foundation (free for open
      source), Certum or Azure Trusted Signing. Only then Velopack or a signed
      update feed. Never ship silent unsigned updates.
- [ ] **WebKit re-evaluation.** Either invest in a production-grade engine —
      the native crash, sandbox, updates, content blocker, isolated extensions
      — or archive it.
- [ ] Parity in value order: Split View, sync (end-to-end encrypted),
      passkeys/Windows Hello, translate, AI features.
- [ ] Localization if there is demand.

## 1.0 scope

**In:**

- Stability, session restore, crash recovery.
- Bookmarks: star, bar, manager.
- Import bookmarks and history from Chrome, Edge and Firefox.
- Accessibility pass.
- UIA suite for the top shortcuts.
- Unsigned installer and portable zip, checksums, SmartScreen note.
- Notify-only update check.
- Honest README, port notes, audit record and privacy statement.

**Out:**

- Signing and auto-update.
- WebKit in the release.
- Sync, Split View, passkeys, translate, AI.
- Password import.
- Extension work beyond what WebView2 provides.

If the schedule slips, postpone the tag rather than cutting the manual
accessibility pass, the soak or the import tests.

## Next five tasks

1. Hand-test install, update-by-hand and uninstall on a fresh Windows VM.
2. Finish the manual 200% scaling and screen-reader pass; consider live
   announcements for tab/page changes.
3. Evaluate code signing (SignPath Foundation, Certum, Azure Trusted Signing),
   then auto-update.
4. Collect 1.0 feedback and plan 1.0.1/1.1 fixes.
5. Re-evaluate WebKit or archive the experiment.
