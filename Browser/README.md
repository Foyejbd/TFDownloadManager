# Browser integration package (prototype)

- `Chromium/` is a Manifest V3 extension for Chrome, Edge, Brave and Opera where Chromium extension APIs and Native Messaging are supported.
- `Firefox/` is a Firefox WebExtension using Native Messaging.
- The native host forwards captured HTTP/HTTPS URLs to the desktop app over a local Windows named pipe.

## Important prototype limitations

This is an integration scaffold, not yet production-safe browser interception. It observes `downloads.onCreated`, sends the URL to the native host and then attempts to cancel the browser download. The handoff is best-effort and not a reliable delivery acknowledgement. The desktop app named-pipe receiver and installer wiring must be tested before enabling cancellation in a public release.

Some browser downloads cannot be captured reliably: blob URLs, browser-internal downloads, protected streams, DRM content, POST-backed downloads, and downloads requiring browser cookies or authentication state. These require specialized handling and are not universally supported.