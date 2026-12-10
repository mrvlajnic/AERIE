# Third-party notices

## WebKit (not shipped)

AERIE no longer builds or ships the WebKit build. The WebKit engine source
remains in the tree for a future experiment. If you build it yourself, it links
WebKit's Windows port (WinCairo), as built by Microsoft's Playwright project,
unmodified, beside AERIE.exe. WebKit is licensed under the GNU LGPL 2.1
(WebCore) and BSD-style licenses (JavaScriptCore, WebKit). It is dynamically
linked; you may replace those DLLs with your own build of the same revision.

- WebKit source: https://github.com/WebKit/WebKit
- Playwright's WebKit build and patches: https://github.com/microsoft/playwright/tree/main/browser_patches/webkit
- The LGPL-2.1 and BSD-2-Clause texts are kept in `THIRD-PARTY-LICENSES/` in
  this repository.

The build also carries the libraries WebKit depends on (ICU, cairo, curl,
libxml2, libpng, libjpeg-turbo, libwebp, harfbuzz, OpenSSL/LibreSSL, sqlite,
nghttp2/3, brotli, and the Microsoft Visual C++ runtime), each under its own
license, as distributed in that archive.

## Search for Mac

AERIE for Windows is a port of Search by Office Commun (MIT); the reading
mode extraction script is theirs, unchanged.
