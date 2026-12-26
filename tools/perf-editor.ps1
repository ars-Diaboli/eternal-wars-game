#!/usr/bin/env pwsh
# The map editor's timing (ADR-278): a 256 x 256 two-level map generated from the shipped eight-player template, then opened in the editor,
# painted with the Terrain tool and validated. Allow 3 s to open and 50 ms per validation frame.
# Target 30 fps painting and 90 fps in animated standby. With -Profile Rx7900Xt -LodRollout slow frame rates are advisory (ADR-776).
# -Dense times a 192 x 192 map of the same template with every zone's obstacles
# dense instead (thousands of scenery pieces and the ground clutter, ADR-425); -Template and -Obstacles pick another.
#
#   ./tools/perf-editor.ps1 -Godot "C:\path\Godot_v4.8-stable_mono_win64_console.exe"
#   ./tools/perf-editor.ps1 -Godot "..." -Dense
#   ./tools/perf-editor.ps1 -Godot "..." -GpuIndex 1            # choose a specific adapter, check run1/godot.log
#   ./tools/perf-editor.ps1 -Godot "..." -GpuIndex 0 -Profile Rx7900Xt -Quality Medium
#
# Runs in real time in a window (not under Movie Maker) with vsync off, so it needs a GPU and a display, and the frame times are this
# computer's. The map and the report go to .perf/; -Runs repeats the timing and keeps every report.

param(
    [string]$Godot = $env:GODOT,
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) '.perf'),
    # Skip the build (the solution is built already).
    [switch]$NoBuild,
    # Time this map instead of the generated one.
    [string]$Map,
    # How many times the editor is timed (the first run also pays for Godot's shader cache).
    [int]$Runs = 1,
    [int]$Size = 256,
    [ulong]$Seed = 1,
    # The shipped template the map is generated from, and an obstacle density for all its zones instead of their own.
    [string]$Template = 'ffa-8',
    [ValidateSet('', 'none', 'sparse', 'normal', 'dense')]
    [string]$Obstacles = '',
    # A dense 192 x 192 map: -Size 192 -Obstacles dense.
    [switch]$Dense,
    # Check input and a deferred terrain edit starting at the first drawn map frame instead of timing steady state.
    [switch]$OpeningInput,
    # How long one run may take before the editor is stopped and the run fails.
    [int]$TimeoutSeconds = 300,
    [ValidateSet('High', 'Medium')][string]$Quality = 'High',
    # Legacy selector for callers predating ADR-750. Both tiers now load 1024 px.
    [ValidateSet(1024, 256)]
    [int]$ModelTextures = 1024,
    [ValidateSet('Standard', 'Rx7900Xt')][string]$Profile = 'Standard',
    [switch]$LodRollout,
    # Play the editor's sound. Without it the run is silent (Godot's Dummy audio driver).
    [switch]$Sound,
    [ValidateRange(0, 31)][int]$GpuIndex,
    # Same-build geometry control, as in geometry-baseline.ps1 -Combined.
    [switch]$ImportedGeometry
)

$ErrorActionPreference = 'Stop'
$adapter = @()
if ($PSBoundParameters.ContainsKey('GpuIndex')) { $adapter = @('--gpu-index', "$GpuIndex") }
if ($Profile -eq 'Rx7900Xt' -and $OpeningInput) { throw 'Use the standard probe for opening input. The RX profile measures painting.' }
if ($LodRollout -and $Profile -ne 'Rx7900Xt') { throw '-LodRollout requires -Profile Rx7900Xt.' }
if ($Dense) {
    if (-not $PSBoundParameters.ContainsKey('Size')) { $Size = 192 }
    if (-not $Obstacles) { $Obstacles = 'dense' }
}
if ($PSBoundParameters.ContainsKey('ModelTextures')) {
    if ($PSBoundParameters.ContainsKey('Quality')) { throw 'Choose either -Quality or legacy -ModelTextures.' }
    $Quality = if ($ModelTextures -eq 256) { 'Medium' } else { 'High' }
}
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot -or -not (Test-Path $Godot)) {
    throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.'
}

& (Join-Path $PSScriptRoot 'link-shared-assets.ps1') | Out-Null
if (-not $NoBuild) {
    # Rebuild dependencies too: an incremental Debug build can retain unoptimized brush code.
    $buildOptions = @()
    if ($Profile -eq 'Rx7900Xt') { $buildOptions = @('-t:Rebuild', '-p:Optimize=true') }
    dotnet build (Join-Path $root 'EternalWars.sln') --nologo -v quiet @buildOptions
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
if ($Map) {
    $Map = (Resolve-Path $Map).Path # Godot runs in the app's folder: a path relative to here would not be found there
}
else {
    # Named by the generator version too, so a map of an older generator is not timed again unawares.
    $version = (Select-String -Path (Join-Path $root 'src/Core/EternalWars.Core.Generation/MapGenerator.cs') -Pattern 'public const int Version = (\d+);').Matches[0].Groups[1].Value
    $name = if ($Obstacles) { "$Template-$Size-$Obstacles-seed$Seed" } else { "generated-$Size-seed$Seed" }
    if ($Template -ne 'ffa-8' -and -not $Obstacles) { $name = "$Template-$Size-seed$Seed" }
    $name += "-v$version"
    $Map = Join-Path $Out "$name.ewmap.json"
    if (-not (Test-Path $Map)) {
        # ffa-8 is the shipped template with an underground: two levels.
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
    $dir = Join-Path $Out "run$run"
    Remove-Item $dir -Recurse -ErrorAction SilentlyContinue # the default settings and layout, no autosaves to offer
    New-Item -ItemType Directory -Force $dir | Out-Null
    if ($Quality -eq 'Medium') { # the editor's preferences beside the run's settings (its data folder)
        Set-Content (Join-Path $dir 'editor-settings.cfg') "[preferences]`n`ngraphics=1"
    }
    $report = Join-Path $dir 'report.txt'
    # Started as a process of its own (its arguments quoted one by one), so a run that hangs is stopped after the timeout.
    $start = [Diagnostics.ProcessStartInfo]::new($Godot)
    $audio = if ($Sound) { @() } else { @('--audio-driver', 'Dummy') }
    foreach ($argument in @('--path', (Join-Path $root 'src/Apps/EternalWars.MapEditor'), '--disable-vsync') + $audio + $adapter + @('--',
            "--settings=$(Join-Path $dir 'settings.json')", "--map=$Map", "--perf=$report")) { $start.ArgumentList.Add($argument) }
    if ($OpeningInput) { $start.ArgumentList.Add('--opening-input') }
    if ($Profile -eq 'Rx7900Xt') { $start.ArgumentList.Add('--perf-editor-rx7900xt') }
    if ($LodRollout) { $start.ArgumentList.Add('--perf-editor-lod-rollout') }
    if ($ImportedGeometry) {
        $start.ArgumentList.Add('--geometry-imported-lods')
        $start.ArgumentList.Add('--geometry-full-cover')
    }
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $process = [Diagnostics.Process]::Start($start)
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        $process.Kill($true)
        $process.WaitForExit()
        Set-Content (Join-Path $dir 'godot.log') ($stdout.Result + $stderr.Result)
        throw "Run $run took longer than $TimeoutSeconds s and was stopped; see $dir/godot.log."
    }

    $log = $stdout.Result + $stderr.Result
    $exit = $process.ExitCode
    Set-Content (Join-Path $dir 'godot.log') $log
    Write-Host "run $run"
    if (-not (Test-Path $report)) {
        Write-Host $log
        throw "The editor wrote no report (exit $exit); see $dir/godot.log."
    }

    $rows = Get-Content $report
    $rows | ForEach-Object { Write-Host "  $_" }
    if ($Profile -eq 'Rx7900Xt' -and (
            $log -notmatch '(?m)Forward\+ - Using Device #\d+: AMD - AMD Radeon RX 7900 XT\s*$' -or
            -not ($rows -match '^profile\s+Rx7900Xt,') -or -not ($rows -match "graphics=$Quality, textures=1024, viewport=\(1600, 900\)"))) {
        throw "Wrong adapter, profile, graphics tier or viewport. Check $dir/godot.log and report.txt."
    }
    if ($OpeningInput -and (
            -not ($rows -match ' PASS settled terrain texel \d+$') -or
            -not ($rows -match ' PASS undo restored terrain texel \d+$') -or
            -not ($rows -match ' PASS surface terrain texel \d+$'))) {
        throw "Opening input probe did not verify settled painting, undo, and surface terrain; see $report and $dir/godot.log."
    }
    # Godot warning traces include the parameter type godot_variant_call_error.
    $errors = @($log -split "`n" | Where-Object { $_ -match '\bERROR\b|Unhandled exception|Exception:' })
    $errors | ForEach-Object { Write-Host "  $_" }
    if ($exit -ne 0 -or $errors) { $failed++ }
}

if ($failed) { throw "$failed of $Runs run(s) missed a budget or reported an error." }
