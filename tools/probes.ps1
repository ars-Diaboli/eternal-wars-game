#!/usr/bin/env pwsh
# The scheduled probes (ADR-535, G11 of the code health plan): builds the solution once, then runs the game's timing (perf-game.ps1) with the default
# settings and again with the atmosphere off, the editor's timing (perf-editor.ps1) and, with -Smoke, the whole smoke suite (smoke-godot.ps1),
# one after another (never two Godot jobs at once) and always silent. A probe that fails does not stop the others.
#
#   ./tools/probes.ps1 -Godot "C:\path\Godot_v4.7.2-stable_mono_win64_console.exe"
#   ./tools/probes.ps1 -Godot "..." -Smoke                      # the smoke suite too (its frames stay in .shots/, only its output is kept)
#   ./tools/probes.ps1 -DryRun                                  # what would run, without running it (-WhatIf does the same)
#   ./tools/probes.ps1 -ParseOnly .perf/game-run1/report.txt    # the index's numbers read from one report
#   ./tools/probes.ps1 -CompareOnly                             # the index's last line against the previous line of the same machine
#
# Each run is kept under .perf/history/<yyyy-MM-dd_HHmm>_<short commit>[-dirty]/: run.txt (the machine, whether it was on mains power at the
# start and at the end, the graphics cards, the commit and the tree's changes, other Godot processes running), build.txt, a folder a probe
# with its report, godot.log, the script's output (output.txt) and its exit code (exit.txt), and probes.txt (this script's own output with
# the comparison). The saves, autosaves and caches the apps write are deleted. One line a run is appended to .perf/history/index.csv (the
# columns are $Columns below) and compared with the previous line of the same machine: a count that grew (draw calls, primitives, batches,
# orphan nodes, failed smoke scenarios; nodes by more than -NodeSlack; video memory by more than -VideoMarginPercent) is a regression; a time
# more than -TimeMarginPercent worse is listed as slower and fails nothing (a laptop's times vary several-fold). Counts and times are not
# compared when the map changed (a new generator version), times not when the power source did.
#
# Exit 1 when the build failed, a probe failed or missed a budget, a count regressed, or another run holds the lock; 0 otherwise.
# The timings need a GPU and a real window: a run in a locked or remote session measures nothing useful.

[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$Godot = $env:GODOT,
    # Run the whole smoke suite after the timings.
    [switch]$Smoke,
    # The smoke scenarios to run (smoke-godot.ps1's -Only).
    [string]$SmokeOnly = '*',
    # How many smoke scenarios run side by side (0: smoke-godot.ps1's default).
    [int]$SmokeJobs = 0,
    # Skip the game's timing with the atmosphere off.
    [switch]$SkipAtmosphereOff,
    # Skip the build (the solution is built already).
    [switch]$NoBuild,
    # Build with --no-restore (when a package feed is unreachable).
    [switch]$NoRestore,
    # A time (start, open, a switch, a frame rate) worse than the previous run's by more than this per cent is listed as slower.
    [int]$TimeMarginPercent = 100,
    # Video memory over the previous run's by more than this per cent is a regression (it moves by a few per cent from run to run).
    [int]$VideoMarginPercent = 5,
    # A node count may grow by this many before it is a regression (one or two come and go between runs).
    [int]$NodeSlack = 2,
    # How long one timing run may take (the perf scripts' -TimeoutSeconds).
    [int]$TimeoutSeconds = 300,
    # Where the runs and the index are kept.
    [string]$History = (Join-Path (Split-Path -Parent $PSScriptRoot) '.perf/history'),
    # Print what would run, and run nothing.
    [switch]$DryRun,
    # Print the index's numbers read from this report (a game's or an editor's) and stop.
    [string]$ParseOnly,
    # Compare the index's last line with the previous line of the same machine and stop (exit 1 when a count regressed).
    [switch]$CompareOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$inv = [Globalization.CultureInfo]::InvariantCulture
if ($WhatIfPreference) { $DryRun = $true }

# The index's columns, in order, each with how it is compared: 'count' must not grow, 'nodes' not by more than -NodeSlack, 'video' not by more
# than -VideoMarginPercent; 'time' (higher is worse) and 'fps' (lower is worse) are listed when worse by more than -TimeMarginPercent; 'info'
# is not compared. A probe's own column (build, game, noatm, editor, smoke) holds ok, missed (it ran and missed a budget), failed or
# skipped, and is empty when it did not run. The renderer's numbers are the last idle frame's; game_end_* are after the eight switches.
$Columns = [ordered]@{
    date = 'info'; machine = 'info'; commit = 'info'; dirty = 'info'; on_mains = 'info'; map = 'info'; build = 'info'
    game = 'info'; game_missed = 'info'; game_start_s = 'time'; game_idle_fps = 'fps'; game_pan_fps = 'fps'
    game_switch_mean_ms = 'time'; game_switch_worst_ms = 'time'
    game_draw_calls = 'count'; game_primitives = 'count'; game_video_mb = 'video'; game_nodes = 'nodes'; game_orphans = 'count'
    game_batches = 'count'; game_end_nodes = 'nodes'; game_end_batches = 'count'
    noatm = 'info'; noatm_missed = 'info'; noatm_start_s = 'time'; noatm_idle_fps = 'fps'; noatm_pan_fps = 'fps'
    noatm_switch_mean_ms = 'time'; noatm_switch_worst_ms = 'time'; noatm_draw_calls = 'count'; noatm_primitives = 'count'
    editor = 'info'; editor_missed = 'info'; editor_open_s = 'time'; editor_idle_fps = 'fps'; editor_paint_fps = 'fps'
    editor_paint_worst_ms = 'time'; editor_draw_calls = 'count'; editor_primitives = 'count'; editor_video_mb = 'video'
    editor_nodes = 'nodes'; editor_batches = 'count'
    smoke = 'info'; smoke_passed = 'info'; smoke_failed = 'count'
    folder = 'info'
}

function ConvertTo-Number([string]$Text) {
    if (-not $Text) { return $null }
    $value = 0.0
    if ([double]::TryParse(($Text -replace ',', ''), [Globalization.NumberStyles]::Float, $inv, [ref]$value)) { return $value }
    $null
}

function Format-Number($Value) {
    if ($null -eq $Value) { return '' }
    if ($Value -is [double] -or $Value -is [single] -or $Value -is [decimal]) { return $Value.ToString('0.###', $inv) }
    "$Value"
}

# A table's entry, or $null when the table is.
function Get-Entry($Table, [string]$Key) { if ($null -eq $Table) { $null } else { $Table[$Key] } }

# Reads a report of GameTimings or EditorTimings (their Text()): the map line, start or open, the frame lines, the switches, the renderer's
# load lines and the misses. A line it does not know is passed over, and a number an older report lacks stays $null.
function Read-ProbeReport([string]$Path) {
    if (-not $Path -or -not (Test-Path $Path)) { return $null }
    $report = @{ Kind = $null; Map = $null; StartMs = $null; OpenMs = $null; Frames = @{}; Switches = $null; Loads = @{}; Missed = @(); Met = $false }
    foreach ($line in Get-Content $Path) {
        if ($line -match '^map\s+(?<map>.*)$') { $report.Map = $Matches.map.Trim() }
        elseif ($line -match '^start\s+(?<ms>[\d.,]+) ms') { $report.Kind = 'game'; $report.StartMs = ConvertTo-Number $Matches.ms }
        elseif ($line -match '^open\s+(?<ms>[\d.,]+) ms') { $report.Kind = 'editor'; $report.OpenMs = ConvertTo-Number $Matches.ms }
        elseif ($line -match '^(?<name>idle|panning|painting|validating|after)\s+(?<fps>[\d.,]+) fps\s+mean\s+(?<mean>[\d.,]+) ms\s+p95\s+(?<p95>[\d.,]+) ms\s+worst\s+(?<worst>[\d.,]+) ms') {
            $report.Frames[$Matches.name] = @{ Fps = ConvertTo-Number $Matches.fps; Mean = ConvertTo-Number $Matches.mean; P95 = ConvertTo-Number $Matches.p95; Worst = ConvertTo-Number $Matches.worst }
        }
        elseif ($line -match '^switches\s+(?<count>\d+)\s+mean\s+(?<mean>[\d.,]+) ms\s+p95\s+(?<p95>[\d.,]+) ms\s+worst\s+(?<worst>[\d.,]+) ms') {
            $report.Switches = @{ Count = ConvertTo-Number $Matches.count; Mean = ConvertTo-Number $Matches.mean; P95 = ConvertTo-Number $Matches.p95; Worst = ConvertTo-Number $Matches.worst }
        }
        elseif ($line -match '^(?<name>idle frame|pan peak|at the end)\s+(?<draws>[\d,]+) draw calls\s+(?<prims>[\d,]+) primitives\s+(?<video>[\d,]+) MB video\s+(?<nodes>[\d,]+) nodes \((?<orphans>[\d,]+) orphans\)\s+(?<batches>[\d,]+) batches') {
            $report.Loads[$Matches.name] = @{
                DrawCalls = ConvertTo-Number $Matches.draws; Primitives = ConvertTo-Number $Matches.prims; VideoMb = ConvertTo-Number $Matches.video
                Nodes = ConvertTo-Number $Matches.nodes; Orphans = ConvertTo-Number $Matches.orphans; Batches = ConvertTo-Number $Matches.batches
            }
        }
        elseif ($line -match '^MISSED: (?<what>.*)$') { $report.Missed += $Matches.what.Trim() }
        elseif ($line -match '^every budget met') { $report.Met = $true }
    }
    $report
}

# The index's columns of a game report, under its prefix (game, noatm); the atmosphere-off run keeps its times and two counts.
function Get-GameColumns($Report, [string]$Prefix) {
    $values = [ordered]@{}
    if (-not $Report) { return $values }
    $idle = Get-Entry $Report.Loads 'idle frame'
    $end = Get-Entry $Report.Loads 'at the end'
    $values["${Prefix}_missed"] = $Report.Missed.Count
    $values["${Prefix}_start_s"] = if ($null -ne $Report.StartMs) { [Math]::Round($Report.StartMs / 1000, 2) } else { $null }
    $values["${Prefix}_idle_fps"] = Get-Entry (Get-Entry $Report.Frames 'idle') 'Fps'
    $values["${Prefix}_pan_fps"] = Get-Entry (Get-Entry $Report.Frames 'panning') 'Fps'
    $values["${Prefix}_switch_mean_ms"] = Get-Entry $Report.Switches 'Mean'
    $values["${Prefix}_switch_worst_ms"] = Get-Entry $Report.Switches 'Worst'
    $values["${Prefix}_draw_calls"] = Get-Entry $idle 'DrawCalls'
    $values["${Prefix}_primitives"] = Get-Entry $idle 'Primitives'
    if ($Prefix -eq 'game') {
        $values['game_video_mb'] = Get-Entry $idle 'VideoMb'
        $values['game_nodes'] = Get-Entry $idle 'Nodes'
        $values['game_orphans'] = Get-Entry $idle 'Orphans'
        $values['game_batches'] = Get-Entry $idle 'Batches'
        $values['game_end_nodes'] = Get-Entry $end 'Nodes'
        $values['game_end_batches'] = Get-Entry $end 'Batches'
    }
    $values
}

function Get-EditorColumns($Report) {
    $values = [ordered]@{}
    if (-not $Report) { return $values }
    $idle = Get-Entry $Report.Loads 'idle frame'
    $painting = Get-Entry $Report.Frames 'painting'
    $values['editor_missed'] = $Report.Missed.Count
    $values['editor_open_s'] = if ($null -ne $Report.OpenMs) { [Math]::Round($Report.OpenMs / 1000, 2) } else { $null }
    $values['editor_idle_fps'] = Get-Entry (Get-Entry $Report.Frames 'idle') 'Fps'
    $values['editor_paint_fps'] = Get-Entry $painting 'Fps'
    $values['editor_paint_worst_ms'] = Get-Entry $painting 'Worst'
    $values['editor_draw_calls'] = Get-Entry $idle 'DrawCalls'
    $values['editor_primitives'] = Get-Entry $idle 'Primitives'
    $values['editor_video_mb'] = Get-Entry $idle 'VideoMb'
    $values['editor_nodes'] = Get-Entry $idle 'Nodes'
    $values['editor_batches'] = Get-Entry $idle 'Batches'
    $values
}

# smoke-godot.ps1's output: its summary line ("N scenario(s), M failed, Ss"), else its ok and FAIL lines counted; the failed scenarios' names.
function Read-SmokeOutput([string]$Path) {
    if (-not $Path -or -not (Test-Path $Path)) { return $null }
    $lines = @(Get-Content $Path)
    $names = @($lines | ForEach-Object { if ($_ -match '^FAIL\s+[\d.,]+s(?: \(second start\))?\s+(?<name>\S+)') { $Matches.name } })
    $ok = @($lines | Where-Object { $_ -match '^ok\s+[\d.,]+s' }).Count
    $summary = @($lines | Where-Object { $_ -match '^[\d,]+ scenario\(s\), [\d,]+ failed' }) | Select-Object -Last 1
    if ($summary -and $summary -match '^(?<total>[\d,]+) scenario\(s\), (?<failed>[\d,]+) failed') {
        $total = ConvertTo-Number $Matches.total
        $failed = ConvertTo-Number $Matches.failed
        return @{ Passed = $total - $failed; Failed = $failed; Names = $names }
    }
    @{ Passed = $ok; Failed = $names.Count; Names = $names }
}

# Whether the computer runs on mains power: $true on a desktop (no battery) or with the charger in, $false on battery, $null if unknown.
function Test-OnMains {
    try {
        $batteries = @(Get-CimInstance Win32_Battery -ErrorAction Stop)
        if ($batteries.Count -eq 0) { return $true }
        # BatteryStatus 1 (discharging), 4 (low) and 5 (critical) are on battery; 2 (on AC), 3 (full), 6 to 9 and 11 (charging) on mains.
        return @($batteries | Where-Object { $_.BatteryStatus -in 1, 4, 5 }).Count -eq 0
    }
    catch { return $null }
}

# Compares two index lines (Import-Csv rows) by $Columns: one entry a number that moved past its rule, with Column, Was, Now and Verdict
# (regression, slower, better).
function Compare-IndexLine($Previous, $Current) {
    $sameMap = $Previous.map -eq $Current.map
    $samePower = $Previous.on_mains -eq $Current.on_mains
    $sameSmoke = (ConvertTo-Number $Previous.smoke_passed) + (ConvertTo-Number $Previous.smoke_failed) -eq (ConvertTo-Number $Current.smoke_passed) + (ConvertTo-Number $Current.smoke_failed)
    foreach ($name in $Columns.Keys) {
        $kind = $Columns[$name]
        $was = ConvertTo-Number $Previous.$name
        $now = ConvertTo-Number $Current.$name
        $comparable = switch ($kind) {
            'info' { $false; break }
            { $null -eq $was -or $null -eq $now -or $was -eq $now } { $false; break }
            { $name -eq 'smoke_failed' } { $sameSmoke; break }
            { $kind -in 'time', 'fps' } { $sameMap -and $samePower; break }
            default { $sameMap }
        }
        if (-not $comparable) { continue }
        $grow = 1 + $TimeMarginPercent / 100
        $verdict = switch ($kind) {
            'count' { if ($now -gt $was) { 'regression' } else { 'better' } }
            'nodes' { if ($now -gt $was + $NodeSlack) { 'regression' } elseif ($now -lt $was - $NodeSlack) { 'better' } }
            'video' { if ($now -gt $was * (1 + $VideoMarginPercent / 100)) { 'regression' } elseif ($now -lt $was * (1 - $VideoMarginPercent / 100)) { 'better' } }
            'time' { if ($now -gt $was * $grow) { 'slower' } elseif ($now * $grow -lt $was) { 'better' } }
            'fps' { if ($now * $grow -lt $was) { 'slower' } elseif ($now -gt $was * $grow) { 'better' } }
        }
        if ($verdict) { [pscustomobject]@{ Column = $name; Was = $was; Now = $now; Verdict = $verdict } }
    }
}

# The comparison of the index's last line with the previous line of the same machine, as lines of text, and whether a count regressed.
function Get-Comparison([string]$Index) {
    if (-not (Test-Path $Index)) { return @{ Lines = @("No index at $Index."); Regressed = $false } }
    $rows = @(Import-Csv $Index)
    if ($rows.Count -eq 0) { return @{ Lines = @("The index $Index has no runs."); Regressed = $false } }
    $current = $rows[-1]
    $previous = @($rows | Select-Object -SkipLast 1 | Where-Object { $_.machine -eq $current.machine }) | Select-Object -Last 1
    if (-not $previous) { return @{ Lines = @("No earlier run on $($current.machine) to compare with."); Regressed = $false } }
    $lines = @("Compared with $($previous.date) ($($previous.commit)$(if ($previous.dirty -eq 'true') { ', dirty' })) on $($current.machine):")
    if ($previous.map -ne $current.map) { $lines += "  the map changed ($($previous.map) -> $($current.map)): counts and times not compared" }
    if ($previous.on_mains -ne $current.on_mains) { $lines += "  the power source changed (on mains: $($previous.on_mains) -> $($current.on_mains)): times not compared" }
    $differences = @(Compare-IndexLine $previous $current)
    $titles = [ordered]@{ regression = 'REGRESSION (a count grew)'; slower = "slower by more than $TimeMarginPercent % (fails nothing)"; better = 'better' }
    foreach ($verdict in $titles.Keys) {
        $found = @($differences | Where-Object Verdict -EQ $verdict)
        if (-not $found) { continue }
        $lines += "  $($titles[$verdict]):"
        $found | ForEach-Object { $lines += '    {0,-24} {1,14} -> {2}' -f $_.Column, (Format-Number $_.Was), (Format-Number $_.Now) }
    }
    if (-not $differences) { $lines += '  nothing compared moved past its rule' }
    @{ Lines = $lines; Regressed = @($differences | Where-Object Verdict -EQ 'regression').Count -gt 0 }
}

function Format-Command([string]$Program, [object[]]$Arguments) {
    ((@($Program) + $Arguments) | ForEach-Object { $text = "$_"; if (-not $text -or $text -match '\s') { "`"$text`"" } else { $text } }) -join ' '
}

# The arguments without a parameter and its value (-Map when there is no map to pass).
function Remove-Parameter([object[]]$Arguments, [string]$Name) {
    $kept = @()
    for ($i = 0; $i -lt $Arguments.Count; $i++) {
        if ($Arguments[$i] -eq $Name) { $i++; continue }
        $kept += $Arguments[$i]
    }
    $kept
}

if ($ParseOnly) {
    $report = Read-ProbeReport $ParseOnly
    if (-not $report) { throw "No report at $ParseOnly." }
    if (-not $report.Kind) { throw "$ParseOnly is neither a game's nor an editor's report (no start or open line)." }
    $values = if ($report.Kind -eq 'game') { Get-GameColumns $report 'game' } else { Get-EditorColumns $report }
    Write-Host "$($report.Kind) report: $($report.Map)"
    foreach ($key in $values.Keys) { Write-Host ('  {0,-24} {1}' -f $key, (Format-Number $values[$key])) }
    $report.Missed | ForEach-Object { Write-Host "  MISSED: $_" }
    if ($report.Met) { Write-Host '  every budget met' }
    exit 0
}

$index = Join-Path $History 'index.csv'
if ($CompareOnly) {
    $comparison = Get-Comparison $index
    $comparison.Lines | ForEach-Object { Write-Host $_ }
    exit ($comparison.Regressed ? 1 : 0)
}

# The run: what it times and where it goes. The map is perf-game.ps1's and perf-editor.ps1's default one, named as they name it.
$pwsh = (Get-Process -Id $PID).Path
$commit = git -C $root rev-parse --short HEAD 2>$null
if (-not $commit) { $commit = 'unknown' }
$changes = @(git -C $root status --porcelain 2>$null)
$dirty = $changes.Count -gt 0
$started = Get-Date
$folderName = '{0}_{1}{2}' -f $started.ToString('yyyy-MM-dd_HHmm', $inv), $commit, ($dirty ? '-dirty' : '')
$runDir = Join-Path $History $folderName
# A second run in the same minute gets a folder of its own.
for ($n = 2; Test-Path $runDir; $n++) { $runDir = Join-Path $History "$folderName-$n" }
$folderName = Split-Path -Leaf $runDir
$version = (Select-String -Path (Join-Path $root 'src/Core/EternalWars.Core.Generation/MapGenerator.cs') -Pattern 'public const int Version = (\d+);').Matches[0].Groups[1].Value
$mapName = "generated-256-seed1-v$version"
$map = Join-Path (Join-Path $root '.perf') "$mapName.ewmap.json"
$noAtmosphere = Join-Path $runDir 'no-atmosphere.json'
$common = @('-Godot', $Godot, '-NoBuild', '-TimeoutSeconds', $TimeoutSeconds, '-Map', $map)
$probes = @(@{ Name = 'game'; Script = 'perf-game.ps1'; Args = $common + @('-Out', (Join-Path $runDir 'game')); Report = 'game/game-run1/report.txt' })
if (-not $SkipAtmosphereOff) {
    $probes += @{ Name = 'noatm'; Script = 'perf-game.ps1'; Args = $common + @('-Out', (Join-Path $runDir 'noatm'), '-Settings', $noAtmosphere); Report = 'noatm/game-run1/report.txt' }
}
$probes += @{ Name = 'editor'; Script = 'perf-editor.ps1'; Args = $common + @('-Out', (Join-Path $runDir 'editor')); Report = 'editor/run1/report.txt' }
if ($Smoke) {
    $smokeArgs = @('-Godot', $Godot, '-NoBuild', '-Only', $SmokeOnly)
    if ($SmokeJobs -gt 0) { $smokeArgs += @('-Jobs', $SmokeJobs) }
    $probes += @{ Name = 'smoke'; Script = 'smoke-godot.ps1'; Args = $smokeArgs }
}
$build = @('build', (Join-Path $root 'EternalWars.sln'), '--nologo', '-v', 'quiet') + ($NoRestore ? @('--no-restore') : @())
$generate = @('run', '--project', (Join-Path $PSScriptRoot 'EternalWars.Tools.Sim'), '--no-build', '--', 'generate', 'ffa-8', '--size', '256', '--seed', '1', '--out', $map)

if ($DryRun) {
    Write-Host "Would keep this run in $runDir (commit $commit$($dirty ? ', dirty' : ''); on mains now: $(Test-OnMains)) and append a line to $index."
    if (-not $Godot -or -not (Test-Path $Godot)) { Write-Host '  (no Godot: pass -Godot <console exe> or set $env:GODOT; a real run stops here)' }
    $step = 1
    if (-not $NoBuild) { Write-Host "  $step. $(Format-Command 'dotnet' $build)"; $step++ }
    if (Test-Path $map) { Write-Host "  $step. the map $map (there already)" }
    else { Write-Host "  $step. the map: $(Format-Command 'dotnet' $generate)" }
    $step++
    foreach ($probe in $probes) {
        Write-Host "  $step. $($probe.Name): $(Format-Command $pwsh (@('-NoProfile', '-File', (Join-Path $PSScriptRoot $probe.Script)) + $probe.Args))"
        if ($probe.Name -eq 'noatm') { Write-Host "     $noAtmosphere holding {`"interface`":{`"atmosphere`":false}}" }
        $step++
    }
    Write-Host "  $step. compare with the previous run on $([Environment]::MachineName): counts exactly (nodes by $NodeSlack, video memory by $VideoMarginPercent %), times by $TimeMarginPercent %"
    exit 0
}

if (-not $Godot -or -not (Test-Path $Godot)) {
    throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.'
}

# One run at a time: a second (the timer while a run by hand goes on) would time Godot beside Godot.
New-Item -ItemType Directory -Force $History | Out-Null
$lockPath = Join-Path $History 'probes.lock'
try { $lock = [IO.File]::Open($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
catch {
    Write-Host "Another run of probes.ps1 holds $lockPath; nothing run."
    exit 1
}

$verdict = 1
try {
    New-Item -ItemType Directory -Force $runDir | Out-Null
    $log = Join-Path $runDir 'probes.txt'
    function Say([string]$Text) { Write-Host $Text; Add-Content -Path $log -Value $Text }

    $mainsAtStart = Test-OnMains
    $otherGodots = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -like 'Godot*' })
    $battery = @(Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue) | Select-Object -First 1
    $run = [ordered]@{
        date = $started.ToString('yyyy-MM-ddTHH:mm:ss', $inv); machine = [Environment]::MachineName; user = [Environment]::UserName
        commit = (git -C $root rev-parse HEAD 2>$null) ?? 'unknown'; dirty = $dirty; on_mains_at_start = $mainsAtStart
        battery_percent = if ($battery) { $battery.EstimatedChargeRemaining } else { '' }
        gpus = (@(Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue) | ForEach-Object { $_.Name }) -join '; '
        cpu = (@(Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue) | Select-Object -First 1 | ForEach-Object { $_.Name })
        os = [Environment]::OSVersion.VersionString; godot = $Godot; map = $map
        other_godot_processes = ($otherGodots | ForEach-Object { "$($_.ProcessName) ($($_.Id))" }) -join ', '
    }
    Say "Probes on $($run.machine), commit $commit$($dirty ? ' (dirty)' : ''), on mains: $mainsAtStart -> $runDir"
    if ($otherGodots) { Say "  warning: Godot is running already ($($run.other_godot_processes)): the times are shared with it" }
    if ($mainsAtStart -eq $false) { Say '  warning: on battery: the times are not comparable with a run on mains' }

    $row = [ordered]@{}
    foreach ($name in $Columns.Keys) { $row[$name] = $null }
    $row['date'] = $started.ToString('yyyy-MM-ddTHH:mm', $inv)
    $row['machine'] = $run.machine
    $row['commit'] = $commit
    $row['dirty'] = $dirty.ToString().ToLowerInvariant()
    $row['map'] = $mapName
    $row['folder'] = $folderName

    # The build, once for every probe.
    $buildOk = $true
    if ($NoBuild) { $row['build'] = 'skipped' }
    else {
        Say "build: $(Format-Command 'dotnet' $build)"
        & dotnet @build *> (Join-Path $runDir 'build.txt')
        $buildOk = $LASTEXITCODE -eq 0
        $row['build'] = $buildOk ? 'ok' : 'failed'
        if (-not $buildOk) { Say '  the build failed (see build.txt): no probe runs' }
    }

    if ($buildOk -and -not (Test-Path $map)) {
        Say "map: $(Format-Command 'dotnet' $generate)"
        & dotnet @generate *> (Join-Path $runDir 'generate.txt')
        # 1: the map is saved with problems (all its attempts had some); the perf scripts time it with a warning.
        if ($LASTEXITCODE -notin 0, 1) { Say '  generating the map failed (see generate.txt)'; Remove-Item $map -ErrorAction SilentlyContinue }
    }

    $failed = -not $buildOk
    if ($buildOk) {
        Set-Content $noAtmosphere '{"interface":{"atmosphere":false}}'
        foreach ($probe in $probes) {
            $dir = Join-Path $runDir $probe.Name
            New-Item -ItemType Directory -Force $dir | Out-Null
            $output = Join-Path $dir 'output.txt'
            # Without the map (its generation failed) a perf script generates it into its own folder.
            $arguments = if (Test-Path $map) { $probe.Args } else { Remove-Parameter $probe.Args '-Map' }
            Say "$($probe.Name): $($probe.Script)"
            $watch = [Diagnostics.Stopwatch]::StartNew()
            # A process of its own, so a probe that throws (a failure, a missed budget) ends with exit 1 and the next one still runs.
            & $pwsh -NoProfile -File (Join-Path $PSScriptRoot $probe.Script) @arguments 2>&1 | ForEach-Object { "$_" } | Tee-Object -FilePath $output | Out-Host
            $exit = $LASTEXITCODE
            Set-Content (Join-Path $dir 'exit.txt') $exit
            $seconds = [Math]::Round($watch.Elapsed.TotalSeconds)
            # What the apps leave beside the report (saves, autosaves, caches) is not kept: megabytes a run.
            Get-ChildItem $dir -Recurse -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -in 'saves', 'autosave', 'cache', 'template-autosave', 'maps', 'stamps', 'templates' } |
                Remove-Item -Recurse -Force -ErrorAction SilentlyContinue

            if ($probe.Name -eq 'smoke') {
                $result = Read-SmokeOutput $output
                if ($result) { $row['smoke_passed'] = $result.Passed; $row['smoke_failed'] = $result.Failed }
                $row['smoke'] = ($exit -eq 0) ? 'ok' : 'failed'
                # The failed scenarios' logs (their frames stay in .shots/, which the next smoke run overwrites).
                foreach ($name in @(if ($result) { $result.Names })) {
                    $scenarioLog = Join-Path $root ".shots/$name/godot.log"
                    if (Test-Path $scenarioLog) {
                        New-Item -ItemType Directory -Force (Join-Path $dir 'failed') | Out-Null
                        Copy-Item $scenarioLog (Join-Path $dir "failed/$name.log")
                    }
                }
                Say "  $($row['smoke']): $($row['smoke_passed']) passed, $($row['smoke_failed']) failed (exit $exit, ${seconds}s)"
            }
            else {
                $report = Read-ProbeReport (Join-Path $runDir $probe.Report)
                $values = if ($probe.Name -eq 'editor') { Get-EditorColumns $report } else { Get-GameColumns $report $probe.Name }
                foreach ($key in $values.Keys) { $row[$key] = $values[$key] }
                $row[$probe.Name] = if ($exit -eq 0) { 'ok' } elseif ($report -and $report.Missed.Count) { 'missed' } else { 'failed' }
                Say "  $($row[$probe.Name]) (exit $exit, ${seconds}s)$(if (-not $report) { ': no report' })"
                if ($report) { $report.Missed | ForEach-Object { Say "    MISSED: $_" } }
            }
            if ($exit -ne 0) { $failed = $true }
        }
    }

    $mainsAtEnd = Test-OnMains
    $row['on_mains'] = if ($null -eq $mainsAtStart -or $null -eq $mainsAtEnd) { 'unknown' } else { ($mainsAtStart -and $mainsAtEnd).ToString().ToLowerInvariant() }
    $run.on_mains_at_end = $mainsAtEnd
    $run.finished = (Get-Date).ToString('yyyy-MM-ddTHH:mm:ss', $inv)
    $run.changes = if ($changes) { "`n" + ($changes -join "`n") } else { 'none' }
    Set-Content (Join-Path $runDir 'run.txt') ($run.GetEnumerator() | ForEach-Object { '{0,-22} {1}' -f $_.Key, $_.Value })

    # The index: a new file, or one whose columns differ from these (kept aside under the date), starts with the header.
    $header = $Columns.Keys -join ','
    if ((Test-Path $index) -and (Get-Content $index -TotalCount 1) -ne $header) {
        $aside = Join-Path $History ('index-until-{0}.csv' -f $started.ToString('yyyy-MM-dd_HHmm', $inv))
        Move-Item $index $aside
        Say "The index's columns changed: the old one is now $aside."
    }
    if (-not (Test-Path $index)) { Set-Content $index $header }
    Add-Content $index (($Columns.Keys | ForEach-Object { (Format-Number $row[$_]) -replace ',', ';' }) -join ',')

    $comparison = Get-Comparison $index
    $comparison.Lines | ForEach-Object { Say $_ }
    $reasons = @()
    if ($failed) { $reasons += 'the build or a probe failed, or a probe missed a budget' }
    if ($comparison.Regressed) { $reasons += 'a count regressed' }
    $verdict = $reasons ? 1 : 0
    Say ($reasons ? "FAILED: $($reasons -join '; ')" : 'ok')
}
finally {
    $lock.Dispose()
    Remove-Item $lockPath -ErrorAction SilentlyContinue
}
exit $verdict
