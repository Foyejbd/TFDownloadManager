# TF Download Manager v0.3

IDM-inspired Windows download manager prototype built with C# and .NET 8 WinForms.

## Included

- HTTP/HTTPS downloads with a segmented range-download engine (up to 32 segments when the server supports byte ranges; desktop UI currently uses 16).
- Segment checkpoint metadata stored beside incomplete files as `.tfpart` and `.tfpart.json`.
- Resume support by re-adding the same URL and selecting the same destination, subject to matching URL, server validators, file length, and segment count.
- Browser Native Messaging host and extension scaffolds for Chromium browsers and Firefox.
- Browser media URL detection for direct audio/video sources and matching resource URLs.
- Dark neon desktop UI, download queue display, progress, speed, pause/cancel, and Video Grabber handoff.

## Build the desktop app

Requires Windows 10/11 and the .NET 8 SDK.

```powershell
dotnet restore
dotnet build -c Release
dotnet run
```

Build the Native Messaging host separately:

```powershell
dotnet build NativeHost/TFDownloadManager.NativeHost.csproj -c Release
```

## Browser integration

- Chromium extension: `Browser/Chromium` (Chrome, Edge, Brave, Opera)
- Firefox extension: `Browser/Firefox`
- Native host name: `com.tfunlocker.tfdownloadmanager`
- Installer script: `Installer/install-native-host.ps1`

The installer requires the published native-host executable path and the actual extension IDs. Load the extension in browser developer mode for testing.

## Important limitations

This is an evolving prototype and has not been compiled or tested on Windows in this environment. Browser handoff is best-effort and needs thorough testing before public use. Browser downloads requiring cookies, authorization headers, POST bodies, signed URL renewal, or protected streams may not work. DRM and access-control bypass are not supported.

The browser integration code can attempt to cancel a browser download after native-host acknowledgement. Test with non-critical downloads first. Do not rely on it for important files until the handoff protocol is validated.

The desktop queue is currently in memory. SQLite history, automatic queue restoration after restart, scheduler, global bandwidth limiting, and production-grade authenticated browser request capture are not included yet.

## License

MIT. See [LICENSE](LICENSE).
