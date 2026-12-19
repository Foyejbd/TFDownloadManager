# TF Download Manager

An IDM-inspired Windows download manager built with C# and .NET 8.

## Project status

This repository is at the initial source-code stage. The current commit establishes the application structure and a working desktop download queue foundation. Browser extensions, Native Messaging, media detection, scheduling, and advanced segmented downloading are planned and are not yet implemented.

## Requirements

- Windows 10 or Windows 11
- .NET 8 SDK
- Visual Studio 2022 (or the .NET CLI)

## Build

```powershell
dotnet restore
dotnet build
dotnet run --project src/TFDownloadManager
```

## Current foundation

- Windows desktop application using WinForms
- Add a download URL and choose an output folder
- Download progress, transfer rate, pause, resume, and cancel controls
- Persistent download queue using a local JSON store

## Roadmap

- Reliable HTTP range-based segmented downloads where supported by the server
- Restart recovery and download history
- Queue scheduling and speed limits
- Chrome, Edge, Brave, Opera, and Firefox integration through browser extensions and a Native Messaging host
- Media URL detection for non-DRM media where legally permitted

## Limitations

Download speed depends on the network, remote server, and server-side throttling. Segmented downloading requires server support for byte ranges. DRM-protected streams are not supported. Browser integration is not included in this initial foundation.

## License

MIT. See [LICENSE](LICENSE).
