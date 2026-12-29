# Last Exit for Windows

Build the portable Windows x64 application from the repository root.

```powershell
powershell -ExecutionPolicy Bypass -File .\desktop\build.ps1
```

The output is `dist/Last Exit.exe`. It bundles the current game, artwork, music,
and WebView2 SDK libraries. Copy this single file to another Windows 10 or 11
x64 computer and double-click it to play. The first build downloads Microsoft's
WebView2 SDK. Subsequent builds reuse the downloaded package.

The game uses .NET Framework 4.8 and the Microsoft Edge WebView2 Runtime.
If the runtime is missing, the application offers to open Microsoft's download
page. Building requires the .NET Framework C# compiler included with Windows.

Desktop saves and preferences live in `%LOCALAPPDATA%/Last Exit/Profile`.
Browser saves belong to the browser's origin and are separate. Extracted game
files live under `%LOCALAPPDATA%/Last Exit/Builds`. Updating the executable keeps
the desktop profile. The application allows one instance per Windows user.

The executable is unsigned, so Windows may display an unknown publisher prompt.
The package contains the WebView2 SDK license under `WebView2-LICENSE.txt`.
