$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$packageRoot = Join-Path $PSScriptRoot 'packages'
$sdkVersion = '1.0.4443.33'
$sdkRoot = Join-Path $packageRoot 'webview2'
$outputRoot = Join-Path $projectRoot 'dist'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'

if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Building requires Windows x64 with .NET Framework 4.8.'
}
New-Item -ItemType Directory -Path $packageRoot,$outputRoot -Force | Out-Null
if (-not (Test-Path -LiteralPath (Join-Path $sdkRoot 'lib/net462/Microsoft.Web.WebView2.Core.dll'))) {
    $archive = Join-Path $packageRoot 'webview2.zip'
    Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$sdkVersion/microsoft.web.webview2.$sdkVersion.nupkg" -OutFile $archive
    Expand-Archive -LiteralPath $archive -DestinationPath $sdkRoot -Force
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$payload = Join-Path $packageRoot 'game.zip'
$fileStream = [IO.File]::Create($payload)
$zip = New-Object IO.Compression.ZipArchive($fileStream, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in 'index.html','app.js','tour.js','tracks.js','style.css','viewport.css','ui.js') {

        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $projectRoot $name), $name) | Out-Null
    }
    $assetRoot = Join-Path $projectRoot 'assets'
    Get-ChildItem -LiteralPath $assetRoot -File -Recurse |
        Where-Object {
            $_.Extension -in '.png','.jpg','.svg','.wav','.mp3' -and
            -not ($_.Extension -eq '.wav' -and (Test-Path -LiteralPath ([IO.Path]::ChangeExtension($_.FullName,'.mp3'))))
        } |
        ForEach-Object {
            $relative = $_.FullName.Substring($projectRoot.Length + 1).Replace('\','/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $relative) | Out-Null
        }
    foreach ($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll') {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $sdkRoot "lib/net462/$name"), $name) | Out-Null
    }
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $sdkRoot 'runtimes/win-x64/native/WebView2Loader.dll'), 'WebView2Loader.dll') | Out-Null
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $sdkRoot 'LICENSE.txt'), 'WebView2-LICENSE.txt') | Out-Null
}
finally {
    $zip.Dispose()
    $fileStream.Dispose()
}

# Use the game's lightning mark as the Windows application icon.
$iconPath = Join-Path $packageRoot 'game.ico'
$bitmap = New-Object Drawing.Bitmap(64,64)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
try {
    $graphics.Clear([Drawing.Color]::FromArgb(255,105,54))
    $points = [Drawing.Point[]]@(
        (New-Object Drawing.Point(39,5)), (New-Object Drawing.Point(14,36)),
        (New-Object Drawing.Point(31,36)), (New-Object Drawing.Point(24,59)),
        (New-Object Drawing.Point(52,25)), (New-Object Drawing.Point(34,25))
    )
    $graphics.FillPolygon([Drawing.Brushes]::Black,$points)
    $icon = [Drawing.Icon]::FromHandle($bitmap.GetHicon())
    $iconStream = [IO.File]::Create($iconPath)
    try { $icon.Save($iconStream) } finally { $iconStream.Dispose() }
}
finally {
    $graphics.Dispose()
    $bitmap.Dispose()
}

$executable = Join-Path $outputRoot 'Last Exit.exe'
$manifest = Join-Path $PSScriptRoot 'app.manifest'
$source = Join-Path $PSScriptRoot 'Program.cs'
$coreAssembly = Join-Path $sdkRoot 'lib\net462\Microsoft.Web.WebView2.Core.dll'
$formsAssembly = Join-Path $sdkRoot 'lib\net462\Microsoft.Web.WebView2.WinForms.dll'
$compileArgs = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$executable", "/win32icon:$iconPath",
    "/win32manifest:$manifest",
    "/resource:$payload,LastExit.Payload",
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
    '/reference:System.IO.Compression.dll', '/reference:System.IO.Compression.FileSystem.dll',
    "/reference:$coreAssembly",
    "/reference:$formsAssembly",
    $source
)
& $compiler @compileArgs
if ($LASTEXITCODE -ne 0) { throw 'The Windows build failed.' }
Get-Item -LiteralPath (Join-Path $outputRoot 'Last Exit.exe') | Select-Object FullName,Length
