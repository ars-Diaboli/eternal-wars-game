# Instrument an imported disposable copy only. Reports are diagnostic, never acceptance timings.
param([Parameter(Mandatory)][string]$CopyRoot, [Parameter(Mandatory)][string]$Godot,
      [Parameter(Mandatory)][string]$Map, [Parameter(Mandatory)][string]$Out,
      [ValidateSet("game","editor")][string[]]$Apps = @("game","editor"))
$ErrorActionPreference = 'Stop'
$CopyRoot = (Resolve-Path $CopyRoot).Path
if ($CopyRoot -eq (Resolve-Path "$PSScriptRoot/../..").Path) { throw 'Use an isolated copy' }
$ui = "$CopyRoot/src/Godot/EternalWars.Godot.UI"
$probe = "$ui/RangeProbe.cs"
if (Test-Path $probe) { throw "Probe already installed" }
$originals = @{}
New-Item -ItemType Directory -Path $Out | Out-Null
try {
    Copy-Item "$PSScriptRoot/RangeProbe.cs" -Destination $probe
    foreach ($rel in 'Hud/GamePerfProbe.cs','Editor/Shell/EditorPerfProbe.cs') {
        $path = "$ui/$rel"
        $originals[$path] = [IO.File]::ReadAllBytes($path)
        $before = [IO.File]::ReadAllText($path)
        $after = $before.Replace('public override void _Process(double delta)', 'private readonly RangeProbe _range = new();
    public override void _Process(double delta)').Replace('case Phase.Idle:', 'case Phase.Idle:
                if (_range.Measuring(GetViewport())) break;')
        if (!$after.Contains('_range.Measuring') -or !$after.Contains('RangeProbe _range')) { throw "Missing hook $rel" }
        [IO.File]::WriteAllText($path, $after)
    }
    dotnet build "$CopyRoot/EternalWars.sln" --no-restore > "$Out/build.log"
    if ($LASTEXITCODE) { Get-Content "$Out/build.log" -Tail 10; throw 'Probe build failed' }
    foreach ($app in $Apps) {
        & pwsh -NoProfile -File "$CopyRoot/tools/perf-$app.ps1" -NoBuild -Godot $Godot -Map $Map -Out "$Out/$app" -TimeoutSeconds 90 *> "$Out/$app.log"
        $log = Get-Item "$Out/$app/*/godot.log"
        $lines = Select-String -Path $log -Pattern '^RANGE |^ERROR:'
        $lines.Line
        if (($lines.Line -match '^ERROR:') -or !($lines.Line -match '^RANGE restored')) { throw "Incomplete $app probe" }
    }
} finally {
    foreach ($path in $originals.Keys) { [IO.File]::WriteAllBytes($path, $originals[$path]) }
    Remove-Item -LiteralPath $probe
    dotnet build "$CopyRoot/EternalWars.sln" --no-restore > "$Out/clean.log"
    if ($LASTEXITCODE) { throw 'Clean rebuild failed' }
}
