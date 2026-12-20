#requires -Version 7.0
# Ground-cover controls and trial. -Runs 0 captures the density and camera checks only.
param(
    [string]$Godot = $env:GODOT,
    [string]$Out = ".shots/geometry-density-$(Get-Date -Format yyyyMMdd-HHmmss)",
    [ValidateRange(0, 20)][int]$Runs = 3,
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = "$root/src/Apps/EternalWars.Game"
if (!$Godot -or !(Test-Path -LiteralPath $Godot -PathType Leaf)) { throw 'Set -Godot to the Godot .NET console executable' }
if (Test-Path -LiteralPath $Out) { throw "Choose a fresh output directory: $Out" }
if (!$NoBuild) {
    dotnet build "$root/EternalWars.sln"
    if ($LASTEXITCODE) { throw 'Build failed' }
}
$Out = (New-Item -ItemType Directory -Path $Out).FullName
# The original grove has forest floor only under obstacles. Leave the stored map and all placements intact.
$map = Get-Content -Raw -LiteralPath "$PSScriptRoot/smoke/geometry-grove.ewmap.json" | ConvertFrom-Json
foreach ($y in 3..29) {
    $row = $map.terrain[0][$y].ToCharArray()
    foreach ($x in (12..21 + 40..49)) {
        if ($row[$x] -eq 'g') { $row[$x] = 'f' }
    }
    $map.terrain[0][$y] = -join $row
}
$map | ConvertTo-Json -Depth 20 | Set-Content "$Out/density.ewmap.json"

function Invoke-DensityProbe($mode, $view, $run = 0) {
    $name = "$mode-$view"
    if ($run) { $name += "-$run" }
    Write-Host "Measuring $name"
    $dir = (New-Item -ItemType Directory -Path "$Out/$name").FullName
    $log = "$dir/godot.log"
    $size = if ($view -eq 'default') { '1920x1080' } else { '2560x1440' }
    $tier = if ($view -eq 'low') { 'Low' } else { 'High' }
    @{interface=@{graphics=$tier}} | ConvertTo-Json | Set-Content "$dir/settings.json"
    $options = @('--geometry-reference-camera', "--map=$Out/density.ewmap.json", "--geometry-dir=$dir", "--geometry-size=$size", "--geometry-tier=$tier",
        "--settings=$dir/settings.json", "--saves=$dir/saves", '--seed=42','--player=1','--others=off','--reveal')
    if ($mode -eq 'full') { $options += '--geometry-full-cover' }
    if ($run) {
        $flags = @('--quit-after',6000)
        $options += '--geometry-timing'
        if ($run % 2 -eq 0) { $options += '--thin-first' }
    } else {
        $flags = @('--fixed-fps',10,'--quit-after',1500)
    }
    & $Godot --path $game --script "$PSScriptRoot/geometry-density.gd" --audio-driver Dummy --disable-vsync --log-file $log @flags -- @options > "$dir/console.log"
    if ($LASTEXITCODE -or !(Test-Path $log) -or !(Select-String -Path $log -Pattern "graphics $tier,") -or
        (Select-String -Path "$dir/console.log",$log -Pattern 'ERROR:|WARNING:')) {
        throw "Check the Godot logs in $dir"
    }
}

$buffers = @{}
$controlTriangles = @{}
$families = 'grass','clutter_bramble_runner','clutter_daisies','other'
$distances = 6,16,20,24,28,32,40
function Test-DensityCapture($mode, $view) {
    $dir = "$Out/$mode-$view"
    $rows = Import-Csv "$dir/counts.csv"
    $chunks = Import-Csv "$dir/chunks.csv"
    if ($rows.Count -ne 120 -or (Get-ChildItem "$dir/*.png").Count -ne 24) { throw "Incomplete capture in $dir" }
    $batches = 0
    $reduced = $false
    foreach ($family in $families) {
        $group = @($rows | Where-Object family -eq $family)
        if ($group.Count -ne 30 -or [int]$group[0].instances -le 0) { throw "Missing $family in $dir" }
        if (!$buffers.ContainsKey($family)) { $buffers[$family] = $group[0].buffer_hash }
        $poses = @{}
        foreach ($row in $group) {
            $poses.Add($row.pose, $row)
            if ($row.buffer_hash -ne $buffers[$family] -or $row.instances -ne $group[0].instances -or
                (($mode -eq 'full' -or $family -eq 'other') -and $row.visible -ne $row.instances)) {
                throw "Changed $family transforms or control count in $dir"
            }
        }
        if ($family -eq 'other') { continue }
        $batches += [int]$group[0].batches
        $last = [int]$group[0].instances
        foreach ($distance in $distances) {
            $row = $poses["out-$distance"]
            if (!$row -or [int]$row.visible -gt $last -or [int]$row.submitted -gt [int]$row.visible -or
                ($distance -lt 40 -and $row.visible -ne $poses["in-$distance"].visible)) {
                throw "Invalid zoom or reversal for $family at $distance m in $dir"
            }
            $key = "$view/$family/$distance"
            if ($mode -eq 'full') {
                $controlTriangles[$key] = [int]$row.triangles
            } elseif ([int]$row.visible -lt [int]$row.instances -and [int]$row.triangles -lt $controlTriangles[$key]) {
                $reduced = $true
            }
            $last = [int]$row.visible
        }
        if (!$poses.ortho -or [int]$poses['out-24'].submitted -le 0) {
            throw "Missing orthographic check or no $family submitted at 24 m in $dir"
        }
    }
    if ($mode -eq 'thin' -and !$reduced) { throw "No measured reduction before range culling in $dir" }
    if ($chunks.Count -ne 30 * $batches) { throw "Incomplete chunk measurements in $dir" }
    # Repeated poses must choose the very same patches even when the camera travels in reverse.
    foreach ($group in ($chunks | Group-Object chunk)) {
        $poses = @{}
        foreach ($row in $group.Group) { $poses.Add($row.pose, $row.prefix_hash) }
        foreach ($distance in $distances[0..5]) {
            if ($poses["in-$distance"] -ne $poses["out-$distance"]) { throw "Changed zoom prefix in $dir" }
        }
        foreach ($step in 1..16) {
            if ($poses[('pan-{0:D2}' -f $step)] -ne $poses['out-24']) { throw "Unstable pan in $dir" }
        }
    }
    $rows | Select-Object @{n='mode';e={$mode}},@{n='view';e={$view}},* | Export-Csv "$Out/counts.csv" -Append
}

function Get-DensityTiming($mode, $run, $distance) {
    $samples = Import-Csv "$Out/paired-high-$run/$mode-$distance.csv"
    if ($samples.Count -ne 240 -or ($samples | Where-Object { [double]$_.gpu_ms -le 0 -or [double]$_.cpu_ms -le 0 })) {
        throw "Incomplete timing for $mode run $run"
    }
    $result = [ordered]@{mode=$mode; run=$run; distance=$distance}
    foreach ($column in 'frame_ms','cpu_ms','gpu_ms','draws','raw_primitives') {
        $values = [double[]]$samples.$column
        [Array]::Sort($values)
        foreach ($p in 50,95) { $result["${column}_p$p"] = [Math]::Round($values[[Math]::Ceiling($p*$values.Length/100)-1], 3) }
    }
    $result.peak_video_bytes = ($samples | Measure-Object video_bytes -Maximum).Maximum
    [pscustomobject]$result
}

$oldAppData = $env:APPDATA
try {
    $env:APPDATA = (New-Item -ItemType Directory "$Out/profile").FullName
    foreach ($view in 'high','default','low') {
        foreach ($mode in 'full','thin') {
            Invoke-DensityProbe $mode $view
            Test-DensityCapture $mode $view
        }
    }
    for ($run = 1; $run -le $Runs; $run++) {
        Invoke-DensityProbe paired high $run
        foreach ($mode in 'full','thin') {
            foreach ($distance in 16,24,28,32) {
                Get-DensityTiming $mode $run $distance | Export-Csv "$Out/timings.csv" -Append
            }
        }
    }
    Write-Host "Ground-cover comparison complete at $Out"
} finally {
    $env:APPDATA = $oldAppData
}
