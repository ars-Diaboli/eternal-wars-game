# Run after building the solution and importing the game. Outputs are isolated from player saves.
param(
    [Parameter(Mandatory)][string]$Godot,
    [string]$Out = '.shots/landscapes',
    [string]$Reference,
    # One revealed Low forest at travel zoom on the 7700X integrated Radeon (ADR-748).
    [ValidateRange(0, 31)][int]$IntegratedGpuIndex,
    [string[]]$Scenes = @('atlas','mill','pass','oasis','forest','settlement')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$Out = (New-Item -ItemType Directory -Force $Out).FullName
if ($Reference -and (Resolve-Path $Reference).Path -eq $Out) { throw 'Reference must be a separate folder.' }
$fixtures = "$PSScriptRoot/smoke/landscapes"
$codes = Get-Content "$root/src/Core/EternalWars.Core.Data/Maps/TerrainCodes.cs" | ForEach-Object {
    if ($_ -match "\[TerrainType\.(\w+)\] = '(.)'") { [pscustomobject]@{Name=$Matches[1]; Code=$Matches[2]} }
}
if ($codes.Count -ne 21) { throw 'Update the seven by three atlas for the current terrain catalog.' }

function New-LandscapeFixture($scene) {
    $source = "$fixtures/$scene.ewmap.json"
    if (Test-Path $source) { return $source }
    if ($scene -notin 'atlas','forest','settlement') { throw "Unknown scene $scene" }
    $map = Get-Content -Raw "$fixtures/mill.ewmap.json" | ConvertFrom-Json
    foreach ($field in 'roads','rivers','heights','atmospheres') { $map.PSObject.Properties.Remove($field) }
    $map.name = $scene
    $map.objects = @()
    if ($scene -eq 'atlas') {
        $map.width = 112
        $map.height = 48
        $map.heroes[0].x = $map.heroes[0].y = 8
        $map.heroes[1].x = 2
        $rows = foreach ($row in 0..2) {
            $line = -join (0..6 | ForEach-Object { $codes[7*$row+$_].Code * 16 })
            foreach ($i in 1..16) { $line }
        }
        $map.terrain = ,$rows
        # A bent escarpment in every dry swatch exposes the cliff shader. Keep
        # shared corners at sea level and depress both types of water bed.
        $heights = foreach ($y in 0..48) {
            -join $(foreach ($x in 0..112) {
                if ($x % 16 -eq 0 -or $y % 16 -eq 0) { '0'; continue }
                $kind = $rows[$y][$x]
                if ($kind -eq '~') { ')'; continue }
                if ($kind -eq '=') { '@'; continue }
                if ($kind -eq '#') { 'e'; continue }
                if ($y % 16 -lt 6 + [Math]::Sin($x % 16)) { 'R' } else { '8' }
            })
        }
        $map | Add-Member -NotePropertyName heights -NotePropertyValue (,$heights)
    } else {
        $map.terrain = ,(@('g' * 38) * 32)
        $forest = $scene -eq 'forest'
        $stride = if ($forest) { 1 } else { 4 }
        $id = 0
        $map.objects = @(for ($y=3; $y -le 28; $y+=$stride) {
            for ($x=3; $x -le 33; $x+=$stride) {
                if ([Math]::Abs($x-18) -le 2 -or [Math]::Abs($y-15) -le 2) { continue }
                $id++
                $model = if ($forest) { 'tree.small' } elseif ($id % 3) { 'hamlet.hearth-cottage' } else { 'hamlet.brook-mill' }
                @{kind='scenery';id=$id;definition="scenery.$model";x=$x;y=$y;level=0}
            }
        })
    }
    $map | ConvertTo-Json -Depth 30 | Set-Content -Encoding utf8 "$Out/$scene.ewmap.json"
    return "$Out/$scene.ewmap.json"
}

$previous = $env:APPDATA
try {
    $env:APPDATA = (New-Item -Force -ItemType Directory "$Out/profile").FullName
    $env:LANDSCAPE_BIOMES = $codes.Name -join ','
    if ($PSBoundParameters.ContainsKey('IntegratedGpuIndex')) {
        if ($Reference -or $PSBoundParameters.ContainsKey('Scenes')) { throw 'The integrated check uses only the forest fixture.' }
        $map = New-LandscapeFixture forest
        $dir = (New-Item -Force -ItemType Directory "$Out/Zen4Low").FullName
        $log = "$dir/forest.log"
        '{"interface":{"graphics":"Low","scaling":"Auto","showObjectLabels":false}}' | Set-Content "$dir/settings.json"
        & $Godot --path "$root/src/Apps/EternalWars.Game" --script "$PSScriptRoot/map-adaptive.gd" `
            --audio-driver Dummy --fixed-fps 24 --disable-vsync --gpu-index $IntegratedGpuIndex --log-file $log `
            -- --low --integrated-auto --output-720p --travel-only "--geometry-dir=$dir" "--map=$map" --light-day=4 --player=1 --reveal `
            --others=ai "--settings=$dir/settings.json" "--saves=$Out/saves" --seed=42 --autoinput=7:key:Enter
        $lines = Get-Content $log
        if ($LASTEXITCODE -or ($lines -match 'ERROR:') -or !($lines -match 'graphics Low,') -or
            !($lines -match 'Forward\+ - Using Device #\d+: AMD - AMD Radeon\(TM\) Graphics\s*$')) {
            throw "Check the integrated adapter, preset and errors in $log"
        }
        $rows = @(Import-Csv "$dir/times.csv")
        if ($rows.Count -ne 1 -or $rows[0].distance -ne '15' -or !(Test-Path "$dir/15.png")) {
            throw "Missing forest sample or capture in $dir"
        }
        $ms = [double]$rows[0].mean_ms
        if (!($ms -gt 0 -and $ms -le 250)) { throw "Forest mean $ms ms missed 4 FPS. See $dir/times.csv" }
        Write-Host "Forest mean $ms ms, target 4 FPS. Inspect $dir/15.png"
        return
    }
    $quality = 0
    foreach ($tier in 'High','Medium','Low') {
        $dir = (New-Item -Force -ItemType Directory "$Out/$tier").FullName
        $env:LANDSCAPE_OUTPUT = $dir
        @{interface=@{graphics=$quality;showObjectLabels=$false}} | ConvertTo-Json | Set-Content "$dir/settings.json"
        foreach ($scene in $Scenes) {
            $map = New-LandscapeFixture $scene
            $env:LANDSCAPE_SCENE = $scene
            $budget = @()
            if ($scene -in 'forest','settlement') { $budget = @('--budget=2560x1440') }
            $log = "$dir/$scene.log"
            & $Godot --path "$root/src/Apps/EternalWars.Game" --script "$PSScriptRoot/landscape-capture.gd" --audio-driver Dummy --fixed-fps 24 --quit-after 400 --log-file $log -- "--map=$map" --light-day=4 --player=1 --reveal --others=ai "--settings=$dir/settings.json" "--saves=$Out/saves" --seed=42 --autoinput=7:key:Enter @budget
            $lines = Get-Content $log
            if ($LASTEXITCODE -or ($lines -match 'ERROR:')) { throw "Render failed. See $log" }
            if (!($lines -match "graphics $tier,")) { throw "Unexpected graphics preset in $log" }
            $labels = if ($scene -eq 'atlas') { $codes.Name } else { $scene }
            foreach ($label in $labels) {
                if (!($lines -match "^Landscape $label camera ") -or !(Test-Path "$dir/$label.png")) { throw "Missing $label in $log" }
            }
            if ($budget.Count) {
                if (!($lines -match '^Landscape mean frame ms ')) { throw "Missing frame timing in $log" }
                $samples = $lines -match '^Budget \['
                if (!($samples -match 'triangles [1-9]') -or ($samples -match '(triangles|draw calls|video memory)[^;]* OVER')) {
                    throw "Missing or exceeded scene budget. See $log"
                }
            }
        }
        $quality++
    }
    $labels = foreach ($scene in $Scenes) { if ($scene -eq 'atlas') { $codes.Name } else { $scene } }
    & "$PSScriptRoot/compare-landscapes.ps1" -Out $Out -Reference $Reference -Labels $labels
} finally {
    $env:APPDATA = $previous
    $env:LANDSCAPE_OUTPUT = $env:LANDSCAPE_BIOMES = $env:LANDSCAPE_SCENE = $null
}
