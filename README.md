# TF Download Manager

An IDM-inspired Windows download manager built with C# and .NET 8.

## Project status

The repository now contains an initial WinForms application foundation. This is an early starter build, not yet a full IDM replacement.

## Requirements

- Windows 10 or Windows 11
- .NET 8 SDK
- Visual Studio 2022 or the .NET CLI

## Build and run

From the repository root:

```powershell
dotnet restore
dotnet build
dotnet run --project src/TFDownloadManager/TFDownloadManager.csproj
```

## Implemented in this starter

- WinForms desktop application with a dark purple/cyan interface
- Add a direct HTTP or HTTPS download URL
- Choose the destination file
- Show transfer progress, received size, and approximate transfer rate
- Cancel an active transfer
- Write to a temporary `.tfdownload` file and move it to the final destination when complete

## Not implemented yet

- Pause/resume and restart recovery
- Persistent download history or queue
- Segmented/multi-connection downloads
- Scheduling and speed limits
- Browser extensions and Native Messaging for Chrome, Edge, Brave, Opera, and Firefox
- Media detection or video grabbing

## Technical notes

The starter uses a normal HTTP response stream. Download speed depends on your connection and the remote server. Range-based segmented downloads require the server to support byte ranges. DRM-protected media is outside the scope of this project.

## License

MIT. See [LICENSE](LICENSE).
