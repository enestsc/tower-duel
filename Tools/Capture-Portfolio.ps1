param([string]$EditorPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Open-Unity.ps1') -EditorPath $EditorPath -PrepareOnly
if (-not $EditorPath) {
    $version = ((Get-Content (Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt') -First 1) -split ': ')[1]
    foreach ($editorRoot in @('C:\Program Files\Unity\Hub\Editor', 'D:\Unity\Hub\Editor')) {
        $candidate = Join-Path $editorRoot "$version\Editor\Unity.exe"
        if (Test-Path -LiteralPath $candidate) { $EditorPath = $candidate; break }
    }
}
if (-not $EditorPath) { throw 'Provide the installed Unity executable through -EditorPath.' }
$logs = Join-Path $projectRoot 'Logs'
$screenshots = Join-Path $projectRoot 'docs\screenshots'
New-Item -ItemType Directory -Path $logs, $screenshots -Force | Out-Null
$buildLog = Join-Path $logs 'PortfolioBuild.log'
$buildArguments = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $projectRoot + '"'),
    '-executeMethod', 'TowerDuel.Editor.BattleSceneSetup.BuildPortfolioPlayer', '-logFile', ('"' + $buildLog + '"'))
$buildProcess = Start-Process -FilePath $EditorPath -ArgumentList $buildArguments -WindowStyle Hidden -PassThru
if (-not $buildProcess.WaitForExit(600000)) { throw "Unity build is still running. Inspect $buildLog before retrying." }
if ($buildProcess.ExitCode -ne 0) { throw "Unity build failed. Inspect $buildLog" }
$player = Join-Path $projectRoot 'Builds\Portfolio\TowerDuel.exe'
$playerLog = Join-Path $logs ('PortfolioPlayer-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
$playerArguments = @('-force-d3d11', '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0',
    '-logFile', ('"' + $playerLog + '"'), '--portfolio-capture', ('"' + $screenshots + '"'))
$captureProcess = Start-Process -FilePath $player -ArgumentList $playerArguments -WindowStyle Normal -PassThru
if (-not $captureProcess.WaitForExit(180000)) { throw "Capture is still running. Inspect $playerLog before retrying." }
if ($captureProcess.ExitCode -ne 0) { throw "Capture failed. Inspect $playerLog" }
# Some Windows player launchers hand rendering to a child process. Wait for its completion marker.
$deadline = (Get-Date).AddSeconds(120)
while ((Get-Date) -lt $deadline) {
    if ((Test-Path -LiteralPath $playerLog) -and
        (Select-String -LiteralPath $playerLog -SimpleMatch 'TOWERDUEL_CAPTURE_PASS' -Quiet)) { break }
    if ((Test-Path -LiteralPath $playerLog) -and
        (Select-String -LiteralPath $playerLog -Pattern 'Exception:|Failed to capture' -Quiet)) {
        throw "Runtime capture failed. Inspect $playerLog"
    }
    Start-Sleep -Milliseconds 500
}
if (-not (Select-String -LiteralPath $playerLog -SimpleMatch 'TOWERDUEL_CAPTURE_PASS' -Quiet)) {
    throw "Capture did not report completion. Inspect $playerLog"
}
foreach ($name in @('01-briefing.png', '02-battlefield.png', '03-final-push.png', '04-result.png')) {
    if (-not (Test-Path -LiteralPath (Join-Path $screenshots $name))) { throw "Missing screenshot: $name" }
}
Write-Output "PASS: Windows player build and scripted match screenshots: $screenshots"
