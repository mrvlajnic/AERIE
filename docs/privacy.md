# AERIE privacy

AERIE has no account, no telemetry, no analytics and no crash reporting. It
does not contact a server of its own.

## What stays on this PC

Everything AERIE keeps is in `%LOCALAPPDATA%\AERIE` (or the folder passed with
`--data`):

- `settings.json`, `session.json`, `history.json`, `bookmarks.json`,
  `hidden.json`, `extensions.json`, `webkit-extensions.json`
- downloaded extension packages under `Extensions\`
- the engine's own data under `Web\`, including cookies and site storage
- `errors.log` (managed exceptions, rotated at 1 MB) and, when asked with
  `--trace`, `trace.log`

Nothing in that folder is uploaded by AERIE.

## Network requests

- Pages, their subresources and their icons are fetched from the sites you
  visit, as in any browser.
- Installing an extension from the Chrome Web Store fetches its package from
  Google's Chrome Web Store service.
- **Check for Updates** (Settings) is an explicit action: it asks
  `https://api.github.com/repos/mrvlajnic/AERIE/releases/latest` for the latest
  release tag and, if you choose, opens the release page on GitHub. Nothing is
  checked in the background, and nothing is downloaded or installed by it.
- Extensions run in Microsoft WebView2's extension support and can make the
  network requests their permissions allow; the permission sheet shown before
  install lists their declared capabilities and sites.

The WebView2 runtime is Microsoft's and may perform its own component and
runtime maintenance according to Microsoft's terms and the Windows/Edge
settings on the PC.

## Clearing data

Settings has **Clear Browsing Data…** and controls to forget hidden elements
and site permissions. Removing an extension deletes its downloaded folder.
Deleting `%LOCALAPPDATA%\AERIE` removes all AERIE data.

## Changes

This statement is part of the repository; any change to what AERIE sends over
the network should change this file in the same commit.
