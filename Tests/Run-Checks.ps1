$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sources = @(
    (Join-Path $projectRoot 'Assets\TowerDuel\Scripts\Simulation\BattleSimulation.cs'),
    (Join-Path $PSScriptRoot 'SimulationChecks.cs')
)
Add-Type -Path $sources
[SimulationChecks]::Run()
$syntaxProblems = @()
Get-ChildItem (Join-Path $projectRoot 'Assets\TowerDuel') -Filter *.cs -Recurse | ForEach-Object {
    $syntaxTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($_.FullName))
    $syntaxProblems += @($syntaxTree.GetDiagnostics() | Where-Object Severity -eq Error)
}
if ($syntaxProblems.Count) { throw ($syntaxProblems | Out-String) }
'PASS: Unity-facing C# syntax (Roslyn parser only; not Unity compilation).'
