#requires -Version 7.0
[CmdletBinding(DefaultParameterSetName='Plan')]
param([Parameter(ParameterSetName='Plan')][switch]$Plan,
      [Parameter(ParameterSetName='Quick')][switch]$Quick,
      [Parameter(ParameterSetName='Full')][switch]$Full,
      [string[]]$Paths, [string]$Godot=$env:GODOT, [string]$Base='HEAD')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    if (!$Paths) {
        $Paths = @(git diff --name-only $Base --)
        if ($LASTEXITCODE) { throw 'Cannot inspect tracked changes.' }
        $Paths += @(git ls-files --others --exclude-standard)
        if ($LASTEXITCODE) { throw 'Cannot inspect new files.' }
    }
    if (!$Paths) { Write-Output 'No changed paths.'; return }
    $Paths = $Paths -replace '\\','/'
    $docs = $Paths -match '^(\.agents/|\.codex/|docs/|memory-bank/|tools/(memory|check_docs|adr))|\.md$'
    $source = $Paths -match '^(src|tests|tools)/|\.(cs|py|ps1|sln|csproj|props|targets|globalconfig|editorconfig)$|^global.json$'
    $core = $Paths -match '^src/Core/'
    $sim = $Paths -match 'Core|Sim|AI/|Network|Replay|Save'
    $render = $Paths -match '^src/(Godot|Apps)/|tools/smoke|src/Core/data/text/'
    $geometry = $Paths -match 'geometry|models/|\.glb$'
    $checks = [ordered]@{}
    if ($docs) { $checks.Docs = 'tools/adr.ps1 check' }
    if ($source) { $checks.Guard = 'sh tools/guard.sh' }
    if ($render -or $sim -or $Full) { $checks.Build = 'dotnet build EternalWars.sln' }
    $focus = @()
    if ($Paths -match 'Battle|Combat') { $focus += '*BattleAiTests' }
    if ($Paths -match '/AI/|AiTests') { $focus += '*AdventureAiTests','*WorkCountPinTests' }
    if ($Paths -match 'Network|LanGame|Fog') { $focus += '*LanGameTests','*FogInvarianceTests' }
    if ($Paths -match 'Replay|Save|Records') { $focus += '*ReplayTests' }
    if ($Paths -match 'src/Core/data/.*\.csv$') { $focus += '*DataTableSchemaTests' }
    if ($Paths -match 'Scenery') { $focus += '*SceneryTests' }
    if ($Paths -match 'Generation|templates/') { $focus += '*EditorMapGeneratorTests' }
    if ($focus -and !$Full -and !$core) { $checks.Focus = "Focused tests $($focus -join ', ')" }
    if ($focus -and ($core -or $Full)) { Write-Output "Covered by suite - $($focus -join ', ')" }
    if ($sim) { $checks.Sim = 'Release simulator selftest' }
    if ($Paths -match 'Generation|templates/') { $checks.Maps = 'Duel generation and deterministic replay' }
    if ($core -or $Full) { $checks.Tests = 'dotnet test --solution EternalWars.sln' }
    if ($geometry) { $checks.Geometry = 'dotnet run --file tools/geometry-audit.cs' }
    $only = @()
    if ($Paths -match 'Battle|Combat') { $only += 'game-battle-pad','game-siege-reload' }
    if ($Paths -match 'Hero|Exchange') { $only += 'game-hero-screen-controller','game-exchange-preview-720p' }
    if ($Paths -match 'Town') { $only += 'game-town-shell' }
    if ($Paths -match 'Map|Scenery|Assets') { $only += 'game-landmarks','editor-landmarks' }
    if ($render) {
        if (!$only) { $only = @('game-town-shell','editor-landmarks','harness-guard-battle') }
        $checks.Smoke = "Rendered ($($only -join ',')), inspect frames and logs"
    }
    if (!$checks.Count) { Write-Warning 'No mapped checks. Inspect the changed paths manually.' }
    foreach ($key in $checks.Keys) {
        $manual = $key -in 'Smoke','Geometry' -and !$Full
        Write-Output "$(if ($manual) {'Follow-up'} else {$key}) - $($checks[$key])"
        if ($manual -or !($Quick -or $Full)) { continue }
        switch ($key) {
            Docs { & ./tools/adr.ps1 check; continue }
            Guard {
                $sh = if (Get-Command sh -ErrorAction SilentlyContinue) { 'sh' } else { "$env:ProgramFiles/Git/bin/sh.exe" }
                & $sh tools/guard.sh
            }
            Build { dotnet build EternalWars.sln }
            Focus {
                foreach ($pattern in $focus) {
                    dotnet test --solution EternalWars.sln --filter-class $pattern
                    if ($LASTEXITCODE) { throw "Failed $pattern" }
                }
            }
            Sim { dotnet run --project tools/EternalWars.Tools.Sim -c Release -- selftest }
            Maps { dotnet run --project tools/EternalWars.Tools.Sim -c Release -- maps --template duel --seed 1 --maps 1 --days 14 }
            Tests { dotnet test --solution EternalWars.sln }
            Geometry { dotnet run --file tools/geometry-audit.cs }
            Smoke {
                & ./tools/smoke-godot.ps1 -Godot $Godot -Only ($only -join ',') -Jobs 1 -NoBuild -Out ".shots/verify-$(Get-Date -Format yyyyMMdd-HHmmss)"
                continue
            }
        }
        if ($LASTEXITCODE) { throw "$key failed ($LASTEXITCODE)" }
    }
    if ($render) { Write-Output 'Inspect affected interactions with godot-playtest. For frame or memory changes run matched live performance probes.' }
    if ($core) { Write-Output 'Review command and replay parity. Inspect changed pins and balance outcomes separately.' }
} finally { Pop-Location }
