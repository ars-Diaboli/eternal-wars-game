#!/usr/bin/env pwsh
# The game's timing (ADR-472): a 256 x 256 two-level map generated from the shipped eight-player template, started with every colour played by a
# person here (hot-seat), against the budgets: start within 7 s, idle and panning frames at 60 fps, a turn's hand-over to the next person within
# 400 ms. The probe times idle frames, a pan of the camera round the map, then eight turns ended one after another (each switch to the end of the
# frame that shows the next person's map, and the frames after it) and reports how many objects the switches kept and drew again. Fails when a
# budget is missed. -Dense times a 192 x 192 map of the same template with every zone's obstacles dense instead (ADR-425); -Template and
# -Obstacles pick another.
#
#   ./tools/perf-game.ps1 -Godot "C:\path\Godot_v4.8-stable_mono_win64_console.exe"
#   ./tools/perf-game.ps1 -Godot "..." -Dense
#   ./tools/perf-game.ps1 -Godot "..." -GpuIndex 1 -Profile Zen4Low -Zoom 15  # 20 fps at 1280 x 720 output
#   ./tools/perf-game.ps1 -Godot "..." -GpuIndex 0 -Profile Rx7900XtHigh  # 120 fps at 1080p output
#   ./tools/perf-game.ps1 -Godot "..." -Battle Siege -Restarts 3 -Profile Rx7900XtHigh
#   ./tools/perf-game.ps1 -Godot "..." -Settings no-atmosphere.json   # the same run with these settings, to compare (the mood off, say)
#   ./tools/perf-game.ps1 -Godot "..." -Memory KeepMore -Switches 16  # the town layouts kept (ADR-558): a second round of switches finds them built
#
# The budgets are checked with the memory setting's Keep less (ADR-558, -Memory): one town layout kept, so the video memory is the map's and a
# switch loads the next person's layout as it would on a machine with little memory. A -Settings file without a memory setting gets it too.
#
# Runs in real time in a window (not under Movie Maker) with vsync off, so it needs a GPU and a display, and the frame times are this
# computer's. The map and the report go to .perf/ (the maps are perf-editor.ps1's); -Runs repeats the timing and keeps every report.

param(
    [string]$Godot = $env:GODOT,
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) '.perf'),
    # Skip the build (the solution is built already).
    [switch]$NoBuild,
    # Time this map instead of the generated one.
    [string]$Map,
    [ValidateSet('Field', 'Siege', 'Deployment', 'Spells')][string]$Battle,
    # Local verification only. The probe plays the commands while a read-only camera follows.
    # Frame readback makes these runs unsuitable for timing comparisons.
    [switch]$BattleViews,
    # Leave from the selected phase to isolate retained resources across restarts.
    [ValidateSet('Map', 'Entry', 'Shot', 'Restore', 'Result', 'Return')][string]$BattleExit,
    # How many times the game is timed (the first run also pays for Godot's shader cache).
    [int]$Runs = 1,
    [int]$Size = 256,
    [ulong]$Seed = 1,
    # The shipped template the map is generated from, and an obstacle density for all its zones instead of their own.
    [string]$Template = 'ffa-8',
    [ValidateSet('', 'none', 'sparse', 'normal', 'dense')]
    [string]$Obstacles = '',
    # A dense 192 x 192 map: -Size 192 -Obstacles dense.
    [switch]$Dense,
    # How long one run may take before the game is stopped and the run fails.
    [int]$TimeoutSeconds = 300,
    # A settings file each run starts from instead of the defaults (a copy of it: the run's own changes stay in its folder).
    [string]$Settings,
    # The memory setting the runs play with (ADR-558): Keep less by default, so the budgets hold the map's own cost and the slowest switch.
    [ValidateSet('KeepLess', 'Auto', 'KeepMore')]
    [string]$Memory = 'KeepLess',
    # How many turns are handed over (8, a round of the eight people; 16 a second round as well).
    [int]$Switches = 8,
    # Optional sustained phases, repeated Leave/start cycles and a separate fully visible stress case.
    [ValidateRange(0, 120)][int]$Seconds = 0,
    [ValidateRange(1, 10)][int]$Restarts = 1,
    [switch]$Reveal,
    # More arguments for the game (--pipelines logs the render pipelines each frame compiled).
    [string[]]$GameArguments = @(),
    # Play the game's sound. Without it the run is silent (Godot's Dummy audio driver).
    [switch]$Sound,
    [ValidateRange(0, 31)][int]$GpuIndex,
    [ValidateSet('vulkan','d3d12')][string]$RenderingDriver,
    [ValidateSet(7, 15, 28)][int]$Zoom,
    [ValidateSet('Standard', 'Zen4Low', 'Rx7900XtHigh')][string]$Profile = 'Standard'
)

$ErrorActionPreference = 'Stop'
$adapter = @()
if ($BattleExit -and !$Battle) { throw '-BattleExit requires -Battle.' }
if ($Battle -eq 'Deployment') {
    if ($BattleExit -and $BattleExit -ne 'Entry') { throw 'Deployment measures entry through the width prompt.' }
    $BattleExit = 'Entry'
}
if ($BattleViews) {
    if ($Battle -eq 'Spells') { throw 'The spell probe needs the acting player camera.' }
    if (!$Battle -or ($BattleExit -and $BattleExit -ne 'Return')) { throw '-BattleViews needs a full -Battle run.' }
    $GameArguments += '--perf-battle-views'
}
if ($Battle) {
    if ($Map -or $Zoom -or $Dense -or $Reveal) { throw 'Battle timing uses its own fixed map, camera and sight.' }
    $fixture = if ($Battle -in 'Siege','Spells') { 'siege-magic' } else { 'battle' }
    $Map = Join-Path $PSScriptRoot "smoke/$fixture.ewmap.json"
    if (!$PSBoundParameters.ContainsKey('Seed')) { $Seed = 42 }
    $GameArguments += "--perf-battle=$Battle"
    if ($BattleExit) { $GameArguments += "--perf-battle-exit=$BattleExit" }
}
if ($PSBoundParameters.ContainsKey('GpuIndex')) { $adapter = @('--gpu-index', "$GpuIndex") }
if ($RenderingDriver) { $adapter += @('--rendering-driver', $RenderingDriver.ToLowerInvariant()) }
if ($Profile -ne 'Standard') {
    if ($Settings) { throw 'Use the standard probe for custom settings. Named profiles supply their own graphics preset.' }
    if ($Profile -eq 'Zen4Low') {
        $outputSize = '(1280, 720)'
        $graphics = 'Low'
        $device = 'AMD Radeon(TM) Graphics'
    } else {
        $graphics = 'High'
        $outputSize = '(1920, 1080)'
        $device = 'AMD Radeon RX 7900 XT'
    }
    $GameArguments += "--perf-profile=$Profile"
}
if ($Zoom) { $GameArguments += "--perf-zoom=$Zoom" }
if ($Seconds) { $GameArguments += "--perf-seconds=$Seconds" }
if ($Restarts -gt 1) { $GameArguments += "--perf-restarts=$Restarts" }
if ($Reveal) { $GameArguments += '--perf-reveal' }
if ($Dense) {
    if (-not $PSBoundParameters.ContainsKey('Size')) { $Size = 192 }
    if (-not $Obstacles) { $Obstacles = 'dense' }
}
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot -or -not (Test-Path $Godot)) {
    throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.'
}

& (Join-Path $PSScriptRoot 'link-shared-assets.ps1') | Out-Null
if (-not $NoBuild) {
    dotnet build (Join-Path $root 'EternalWars.sln') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
if ($Settings) { $Settings = (Resolve-Path $Settings).Path }
if ($Map) {
    $Map = (Resolve-Path $Map).Path # Godot runs in the app's folder: a path relative to here would not be found there
    if ($Battle -eq 'Spells') {
        . "$PSScriptRoot/smoke/battle-roster.ps1"
        $field = Get-Content -Raw -LiteralPath $Map | ConvertFrom-Json -AsHashtable
        Set-BattleRoster $field $crowdedRoster
        $hero = $field.heroes[0]
        $hero.warMachines = @('Offensive','Tent','Cart')
        $hero.spells = @('chaos.meteor-shower','nature.summon-pack','chaos.fire-wall','nature.thornwall','shadow.darkness')
        $hero.skills['magic.inferno.spells'] = 'Master'
        $hero.skills['magic.dungeon.spells'] = 'Master'
        $Map = Join-Path $Out 'spells.ewmap.json'
        $field | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $Map
    }
    if ($Battle -eq 'Deployment') {
        $field = Get-Content -Raw -LiteralPath $Map | ConvertFrom-Json -AsHashtable
        $field.heroes[0].skills = @{ 'tactics.tactics' = 'Expert' }
        $Map = Join-Path $Out 'deployment.ewmap.json'
        $field | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $Map
    }
}
else {
    # Named as perf-editor.ps1 names them, by the generator version too, so both time the same file and an older generator's map is not reused.
    $version = (Select-String -Path (Join-Path $root 'src/Core/EternalWars.Core.Generation/MapGenerator.cs') -Pattern 'public const int Version = (\d+);').Matches[0].Groups[1].Value
    $name = if ($Obstacles) { "$Template-$Size-$Obstacles-seed$Seed" } else { "generated-$Size-seed$Seed" }
    if ($Template -ne 'ffa-8' -and -not $Obstacles) { $name = "$Template-$Size-seed$Seed" }
    $name += "-v$version"
    $Map = Join-Path $Out "$name.ewmap.json"
    if (-not (Test-Path $Map)) {
        $generate = @('generate', $Template, '--size', $Size, '--seed', $Seed, '--out', $Map)
        if ($Obstacles) { $generate += @('--obstacles', $Obstacles) }
        dotnet run --project (Join-Path $PSScriptRoot 'EternalWars.Tools.Sim') --no-build -- @generate
        # 1: the map is saved but has problems (its attempts all had some); it is timed all the same.
        if ($LASTEXITCODE -eq 1) { Write-Warning 'The generated map has problems (see above); timing it anyway.' }
        elseif ($LASTEXITCODE -ne 0) { Remove-Item $Map -ErrorAction SilentlyContinue; throw 'Generating the map failed.' }
    }
}

$failed = 0
for ($run = 1; $run -le $Runs; $run++) {
    $dir = Join-Path $Out "game-run$run"
    Remove-Item $dir -Recurse -ErrorAction SilentlyContinue # the default settings, no saves of an earlier run
    New-Item -ItemType Directory -Force $dir | Out-Null
    $report = Join-Path $dir 'report.txt'
    # The memory setting (ADR-558) put into the run's settings, unless the file given sets one.
    $document = if ($Settings) { Get-Content $Settings -Raw | ConvertFrom-Json -AsHashtable } else { @{} }
    if (-not $document.ContainsKey('interface')) { $document['interface'] = @{} }
    if ($Profile -ne 'Standard') { $document['interface']['graphics'] = $graphics }
    if (-not $document['interface'].ContainsKey('memory')) { $document['interface']['memory'] = $Memory }
    $document | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $dir 'settings.json')
    # Started as a process of its own (its arguments quoted one by one), so a run that hangs is stopped after the timeout.
    $start = [Diagnostics.ProcessStartInfo]::new($Godot)
    $audio = if ($Sound) { @() } else { @('--audio-driver', 'Dummy') }
    foreach ($argument in @('--path', (Join-Path $root 'src/Apps/EternalWars.Game'), '--disable-vsync') + $audio + $adapter + @('--',
            "--settings=$(Join-Path $dir 'settings.json')", "--saves=$(Join-Path $dir 'saves')", "--map=$Map", "--seed=$Seed", "--perf=$report", "--perf-switches=$Switches") + $GameArguments) {
        $start.ArgumentList.Add($argument)
    }
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    # Concurrent battle probes distort both GPU time and cold-load latency even on different adapters.
    $gate = if ($Battle) { [Threading.Mutex]::new($false, 'EternalWars.BattlePerf') }
    $held = $false
    try {
        if ($gate) {
            try { $held = $gate.WaitOne() }
            catch [Threading.AbandonedMutexException] { $held = $true }
        }
        $process = [Diagnostics.Process]::Start($start)
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            $process.Kill($true)
            $process.WaitForExit()
            Set-Content (Join-Path $dir 'godot.log') ($stdout.Result + $stderr.Result)
            throw "Run $run took longer than $TimeoutSeconds s and was stopped; see $dir/godot.log."
        }
    } finally {
        if ($held) { $gate.ReleaseMutex() }
        if ($gate) { $gate.Dispose() }
    }

    $log = $stdout.Result + $stderr.Result
    $exit = $process.ExitCode
    Set-Content (Join-Path $dir 'godot.log') $log
    Write-Host "run $run"
    if (-not (Test-Path $report)) {
        Write-Host $log
        throw "The game wrote no report (exit $exit); see $dir/godot.log."
    }

    Get-Content $report | ForEach-Object { Write-Host "  $_" }
    if ($Zoom -and !(Select-String -Quiet -Path $report -Pattern "^map\s+.*zoom $Zoom m$")) {
        throw "Expected camera distance $Zoom m. Check $report."
    }
    if ($Profile -ne 'Standard') {
        $adapterPattern = '(?m)Forward\+ - Using Device #\d+: AMD - ' + [regex]::Escape($device) + '\s*$'
        if ($log -notmatch $adapterPattern -or $log -notmatch "graphics $graphics," -or
            !(Select-String -Quiet -Path $report -Pattern "^profile\s+$Profile,") -or
            !(Select-String -Quiet -Path $report -SimpleMatch $outputSize)) {
            throw "Wrong adapter, preset, profile or output size for $Profile. Check $dir/godot.log and report.txt."
        }
    }
    # Each switch and what the views' handlers took of it (HandlerTimes, ADR-521).
    $log -split "`n" | Where-Object { $_ -match "^switch \d+:|^  views' handlers|^pipelines:|^Memory \(|^Town layout " } | ForEach-Object { Write-Host "  $($_.TrimEnd())" }
    # Case matters: a warning's backtrace has frames named ..._error.
    $errors = @($log -split "`n" | Where-Object { $_ -cmatch 'ERROR|SCRIPT ERROR|Unhandled exception|Exception:' })
    $errors += @(& "$PSScriptRoot/check-render-device.ps1" -Log $log -Adapter $adapter)
    if ($BattleViews -and !(Select-String -Quiet -Path $report -SimpleMatch 'read-only camera verification')) {
        $errors += 'The game did not run the battle view checks.'
    }
    $errors | ForEach-Object { Write-Host "  $_" }
    if ($exit -ne 0 -or $errors) { $failed++ }
}

if ($failed) { throw "$failed of $Runs run(s) missed a budget or reported an error." }
