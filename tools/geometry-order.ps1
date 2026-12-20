#requires -Version 7.0
# Compare original and reordered authored LODs in one live grove. All generated resources stay in -Out.
param(
    [string]$Godot = $env:GODOT,
    [string]$Python = 'python',
    [string]$Library = $env:MESHOPTIMIZER,
    [string]$Out = ".shots/geometry-order-$(Get-Date -Format yyyyMMdd-HHmmss)",
    [string]$Source,
    [switch]$Explore,
    [switch]$NoBuild,
    [ValidateRange(0, 20)][int]$Runs = 4
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = "$root/src/Apps/EternalWars.Game"
if (!$Godot -or !(Test-Path -LiteralPath $Godot -PathType Leaf)) { throw 'Set -Godot to the Godot .NET console executable' }
if (!$Library -or !(Test-Path -LiteralPath $Library -PathType Leaf)) { throw 'Set -Library to the meshoptimizer shared library' }
if (Test-Path -LiteralPath $Out) { throw "Choose a fresh output directory: $Out" }
if ($Source) { $Source = (Resolve-Path -LiteralPath $Source).ProviderPath }
if (!$NoBuild) {
    dotnet build "$root/EternalWars.sln"
    if ($LASTEXITCODE) { throw 'Build failed' }
}
$Out = (New-Item -ItemType Directory -Path $Out).FullName
$candidate = (New-Item -ItemType Directory -Path "$Out/candidate").FullName

function Invoke-OrderGodot($dir, $script, $options) {
    Write-Host "Measuring $(Split-Path -Leaf $dir)"
    $log = "$dir/godot.log"
    & $Godot --path $game --audio-driver Dummy --log-file $log --script "$PSScriptRoot/$script.gd" @options > "$dir/console.log" 2>&1
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $log) -or
        (Select-String -LiteralPath $log,"$dir/console.log" -Pattern 'ERROR:|WARNING:')) {
        throw "Order probe failed. Check $log and $dir/console.log"
    }
}

function New-OrderedLevels {
    $dir = (New-Item -ItemType Directory -Path "$Out/inspect").FullName
    Invoke-OrderGodot $dir geometry-buffers @('--headless','--','inspect',$candidate,$Source)
    if ((Get-ChildItem -LiteralPath $candidate -File -Filter '*.buffers.json').Count -ne 9) { throw 'Expected eight pilots and Scarlet Hollow' }
    $argsOrder = @($candidate,'--library',$Library)
    if ($Explore) { $argsOrder += '--explore' }
    & $Python -B "$PSScriptRoot/geometry-order.py" @argsOrder > "$Out/order.log" 2>&1
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath "$candidate/locality.csv") -or
        !(Import-Csv -LiteralPath "$candidate/locality.csv")) { throw "Missing ordering results. Check $Out/order.log" }
    $dir = (New-Item -ItemType Directory -Path "$Out/reorder").FullName
    Invoke-OrderGodot $dir geometry-buffers @('--headless','--','reorder',$candidate,$Source)
    $resources = Get-ChildItem -LiteralPath $candidate -File -Filter '*.res' | Sort-Object Name
    if ($resources.Count -ne 8) { throw 'Expected eight candidate resources' }
    $sizes = foreach ($file in $resources) {
        $before = Get-Item -LiteralPath "$Source/$($file.Name)"
        if (!$before.Length -or !$file.Length) { throw "Empty resource for $($file.Name)" }
        [pscustomobject]@{
            model=$file.BaseName; stock_bytes=$before.Length; candidate_bytes=$file.Length
            stock_sha256=(Get-FileHash -LiteralPath $before.FullName).Hash
            candidate_sha256=(Get-FileHash -LiteralPath $file.FullName).Hash
        }
    }
    $sizes | Export-Csv -LiteralPath "$Out/sizes.csv"
}

function Get-OrderTiming($dir, $mode, $run, $first) {
    $samples = Import-Csv -LiteralPath "$dir/$mode-16.csv"
    if ($samples.Count -ne 240 -or ($samples | Where-Object { [double]$_.frame_ms -le 0 -or [double]$_.gpu_ms -le 0 -or [double]$_.cpu_ms -le 0 })) {
        throw "Incomplete timing for $mode in $dir"
    }
    $result = [ordered]@{mode=$mode; run=$run; distance=16; first=$first}
    foreach ($column in 'frame_ms','cpu_ms','gpu_ms','draws','raw_primitives') {
        $values = [double[]]$samples.$column
        [Array]::Sort($values)
        foreach ($p in 50,95) { $result["${column}_p$p"] = [Math]::Round($values[[Math]::Ceiling($p*$values.Length/100)-1], 3) }
    }
    $result.peak_video_bytes = ($samples | Measure-Object video_bytes -Maximum).Maximum
    [pscustomobject]$result
}

function Measure-Order($view, $run = 0) {
    $name = if ($run) { "paired-high-$run" } else { $view }
    $dir = (New-Item -ItemType Directory -Path "$Out/$name").FullName
    $size = if ($view -eq 'default') { '1920x1080' } else { '2560x1440' }
    $tier = if ($view -eq 'low') { 'Low' } else { 'High' }
    @{interface=@{graphics=$tier}} | ConvertTo-Json | Set-Content -LiteralPath "$dir/settings.json"
    $options = @('--geometry-reference-camera', '--geometry-pilot-lods', "--map=$PSScriptRoot/smoke/geometry-grove.ewmap.json", '--seed=42','--player=1','--others=off','--reveal',
        "--geometry-dir=$dir", "--geometry-size=$size", "--geometry-tier=$tier", "--levels=$candidate", "--source=$Source",
        "--settings=$dir/settings.json", "--saves=$dir/saves")
    $modes = 'stock','candidate'
    $flags = @('--disable-vsync')
    if ($run) {
        $flags += '--quit-after', 4000
        $options += '--geometry-timing'
        if ($run % 2 -eq 0) {
            $options += '--thin-first'
            [Array]::Reverse($modes)
        }
    } else {
        $flags += '--fixed-fps', 10, '--quit-after', 300
    }
    Invoke-OrderGodot $dir geometry-order ($flags + '--' + $options)
    if (!(Select-String -LiteralPath "$dir/godot.log" -Pattern "graphics $tier,")) { throw "Incorrect tier in $name" }
    if ($run) {
        foreach ($mode in $modes) { Get-OrderTiming $dir $mode $run $modes[0] | Export-Csv -LiteralPath "$Out/timings.csv" -Append }
        return
    }
    $rows = Import-Csv -LiteralPath "$dir/counts.csv"
    if ($rows.Count -ne 6) { throw "Incomplete comparison in $dir" }
    foreach ($distance in 6,16,40) {
        foreach ($mode in $modes) {
            $row = @($rows | Where-Object { $_.mode -eq $mode -and $_.distance -eq $distance })
            if ($row.Count -ne 1 -or $row[0].copies -ne 32 -or !(Get-Item -LiteralPath "$dir/$mode-$distance.png").Length) {
                throw "Missing pilot copies or capture for $mode at $distance m in $dir"
            }
        }
    }
    $rows | Select-Object @{n='view';e={$view}},* | Export-Csv -LiteralPath "$Out/counts.csv" -Append
}

$oldAppData = $env:APPDATA
$oldDataHome = $env:XDG_DATA_HOME
try {
    $env:APPDATA = (New-Item -ItemType Directory "$Out/profile").FullName
    $env:XDG_DATA_HOME = $env:APPDATA
    # Always start from the simplifier's order, even after deploying ordered resources.
    if (!$Source) {
        $Source = (New-Item -ItemType Directory "$Out/original").FullName
        $export = (New-Item -ItemType Directory "$Out/export").FullName
        $pack = (New-Item -ItemType Directory "$Out/pack").FullName
        Invoke-OrderGodot $export geometry-index @('--headless','--','export',$Source)
        & $Python -B "$PSScriptRoot/geometry-simplify.py" $Source --library $Library --permissive --normal-weight 0.02 --uv-weight 0.01 > "$Out/simplify.log" 2>&1
        if ($LASTEXITCODE) { throw "Level generation failed. Check $Out/simplify.log" }
        Invoke-OrderGodot $pack geometry-index @('--headless','--','pack',$Source)
    }
    New-OrderedLevels
    foreach ($view in 'high','default','low') { Measure-Order $view }
    & $Python -B "$PSScriptRoot/geometry-order.py" $Out --frames
    if ($LASTEXITCODE) { throw 'Frame comparison failed' }
    if (Import-Csv "$Out/pixels.csv" | Where-Object { [int]$_.scene_above_2 -gt 0 }) {
        Write-Warning 'Inspect pixels.csv and the captures for changes outside the FPS readout.'
    }
    for ($run = 1; $run -le $Runs; $run++) { Measure-Order high $run }
    Write-Host "Mesh order comparison complete at $Out"
} finally {
    $env:APPDATA = $oldAppData
    $env:XDG_DATA_HOME = $oldDataHome
}
