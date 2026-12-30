param([ValidateSet('Open', 'Build', 'Test')][string]$Action = 'Open')
$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot 'LastExit'
$versionLine = Get-Content (Join-Path $projectPath 'ProjectSettings/ProjectVersion.txt') | Select-Object -First 1
$editorVersion = ($versionLine -split ': ', 2)[1]
$editorPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe"
if (!(Test-Path -LiteralPath $editorPath)) {
    throw "Unity $editorVersion was not found at $editorPath. Open Unity Hub and install that Editor version."
}
if ($Action -eq 'Open') {
    Start-Process -FilePath $editorPath -ArgumentList @('-projectPath', ('"' + $projectPath + '"')) -WindowStyle Normal
    exit 0
}
$logPath = Join-Path $projectPath 'Logs'
New-Item -ItemType Directory -Path $logPath -Force | Out-Null
function Run-Unity([string[]]$unityArguments) {
    $process = Start-Process -FilePath $editorPath -ArgumentList $unityArguments -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Unity exited with code $($process.ExitCode). See $logPath." }
}
$baseArguments = @('-batchmode', '-projectPath', ('"' + $projectPath + '"'))
if ($Action -eq 'Build') {
    Run-Unity ($baseArguments + @('-quit', '-executeMethod', 'MigrationSetup.BuildWindows', '-logFile', ('"' + (Join-Path $logPath 'build.log') + '"')))
    Write-Output (Join-Path $projectPath 'Builds/Windows/LastExit.exe')
} else {
    foreach ($platform in @('EditMode', 'PlayMode')) {
        Run-Unity ($baseArguments + @('-runTests', '-testPlatform', $platform,
            '-testResults', ('"' + (Join-Path $logPath "$platform-results.xml") + '"'),
            '-logFile', ('"' + (Join-Path $logPath "$platform-tests.log") + '"')))
    }
    Write-Output "Unity tests passed. Results: $logPath"
}
