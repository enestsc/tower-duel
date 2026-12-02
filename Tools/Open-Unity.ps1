param([string]$EditorPath, [switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot

if (-not $EditorPath) {
    $candidates = @(
        'C:\Program Files\Unity\Hub\Editor',
        'D:\Unity\Hub\Editor'
    ) | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object {
        Get-ChildItem -LiteralPath $_ -Directory | ForEach-Object {
            Join-Path $_.FullName 'Editor\Unity.exe'
        } | Where-Object { Test-Path -LiteralPath $_ }
    }
    if (@($candidates).Count -ne 1) {
        throw 'Pass the installed Unity 6 editor explicitly: .\Tools\Open-Unity.ps1 -EditorPath "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"'
    }
    $EditorPath = @($candidates)[0]
}
$EditorPath = (Resolve-Path -LiteralPath $EditorPath).Path
if ((Split-Path -Leaf $EditorPath) -ne 'Unity.exe') { throw 'EditorPath must point to Unity.exe.' }
$versionOutput = (& $EditorPath -version 2>&1 | Out-String)
if ($LASTEXITCODE -ne 0 -or $versionOutput -notmatch '(6000\.\d+\.\d+[abfp]\d+)') {
    throw "Could not verify an installed Unity 6 version. Editor output: $versionOutput"
}
$verifiedVersion = $Matches[1]
$settings = Join-Path $projectRoot 'ProjectSettings'
$packages = Join-Path $projectRoot 'Packages'
$versionFile = Join-Path $settings 'ProjectVersion.txt'
if (Test-Path -LiteralPath $versionFile) {
    $existingVersion = Get-Content -LiteralPath $versionFile -Raw
    if ($existingVersion -notmatch "m_EditorVersion: $([regex]::Escape($verifiedVersion))\s") {
        throw "Project already pins another editor version. Review ProjectSettings/ProjectVersion.txt before migrating to $verifiedVersion."
    }
}
New-Item -ItemType Directory -Path $settings, $packages -Force | Out-Null
# Read actual built-in module versions from this editor; never guess package versions.
$manifestPath = Join-Path $packages 'manifest.json'
$manifest = if (Test-Path -LiteralPath $manifestPath) {
    Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
} else { [pscustomobject]@{ dependencies = [pscustomobject]@{} } }
if (-not $manifest.dependencies) { $manifest | Add-Member -NotePropertyName dependencies -NotePropertyValue ([pscustomobject]@{}) -Force }
$manifestChanged = -not (Test-Path -LiteralPath $manifestPath)
foreach ($moduleName in @('com.unity.modules.imgui', 'com.unity.modules.audio', 'com.unity.modules.screencapture')) {
    $metadataPath = Join-Path (Split-Path -Parent $EditorPath) "Data\Resources\PackageManager\BuiltInPackages\$moduleName\package.json"
    if (-not (Test-Path -LiteralPath $metadataPath)) { throw "Built-in module metadata not found: $metadataPath" }
    $metadata = Get-Content -LiteralPath $metadataPath -Raw | ConvertFrom-Json
    if ($metadata.name -ne $moduleName -or -not $metadata.version) { throw "Invalid module metadata: $moduleName" }
    if (-not $manifest.dependencies.PSObject.Properties[$moduleName]) {
        $manifest.dependencies | Add-Member -NotePropertyName $moduleName -NotePropertyValue $metadata.version
        $manifestChanged = $true
    }
}
if ($manifestChanged) { $manifest | ConvertTo-Json -Depth 32 | Set-Content -LiteralPath $manifestPath -Encoding utf8 }
"m_EditorVersion: $verifiedVersion" | Set-Content -LiteralPath $versionFile -Encoding utf8
if ($PrepareOnly) { Write-Output "Prepared TowerDuel for verified Unity $verifiedVersion"; return }
Write-Output "Opening TowerDuel with verified Unity $verifiedVersion"
Start-Process -FilePath $EditorPath -ArgumentList @('-projectPath', ('"' + $projectRoot + '"')) -WindowStyle Hidden
