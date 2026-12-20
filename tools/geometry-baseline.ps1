#requires -Version 7.0
# Compare unchanged inputs before testing geometry changes. See docs/technical/geometry-plan.md.
param(
    [string]$Godot = $env:GODOT,
    [string]$Out = ".shots/geometry-$(Get-Date -Format yyyyMMdd-HHmmss)",
    [ValidateRange(1, 20)][int]$Runs = 3,
    [switch]$CompareOpening,
    [string]$OpeningMap,
    [ValidateRange(240, 2000)][int]$OpeningSettleFrame = 600,
    [switch]$CompareImported,
    [switch]$CompareResidency,
    [switch]$CatalogSample,
    [switch]$WoodlandSample,
    [switch]$InteractiveSample,
    [switch]$RefinementSample,
    [switch]$DesertSample,
    [switch]$ComparePresets,
    [switch]$Combined,
    [ValidateRange(0, 31)][int]$GpuIndex,
    [switch]$CompareShadows,
    [ValidateSet(8, 16)][int]$CompareRegions,
    [string[]]$SplitMeshes,
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
if (@($CatalogSample,$WoodlandSample,$InteractiveSample,$RefinementSample,$DesertSample | Where-Object { $_ }).Count -gt 1) {
    throw 'Choose one catalog sample'
}
$namedSample = $WoodlandSample -or $InteractiveSample -or $RefinementSample -or $DesertSample
if ($namedSample) { $CatalogSample = $true }
if ($CatalogSample -and ($CompareOpening -or $Combined -or $CompareShadows -or $CompareRegions -or $CompareImported -or $CompareResidency -or $ComparePresets)) {
    throw 'Run the catalog sample separately'
}
$adapter = if ($PSBoundParameters.ContainsKey('GpuIndex')) { @('--gpu-index', $GpuIndex) } else { @() }
if ($ComparePresets -and ($CompareOpening -or $Combined -or $CompareShadows -or $CompareRegions -or $CompareImported -or $CompareResidency -or $Runs -lt 3)) {
    throw 'Compare graphics presets separately with at least three runs per preset'
}
if ($CompareResidency -and ($CompareOpening -or $Combined -or $CompareShadows -or $CompareRegions -or $CompareImported -or $PSBoundParameters.ContainsKey('Runs'))) {
    throw 'Run the texture residency comparison separately with its fixed three pairs'
}
if ($Combined) {
    if ($CompareRegions -or $CompareShadows -or $Runs -lt 3) { throw 'Combined verification requires at least three runs and no other comparison mode' }
    $CompareImported = $true
}
if ($CompareOpening -and (!$OpeningMap -or $CompareImported -or $Combined -or $CompareShadows -or $CompareRegions)) {
    throw 'Opening comparison requires -OpeningMap and cannot be combined with another comparison mode'
}
if ($CompareOpening -and !(Test-Path -LiteralPath $OpeningMap -PathType Leaf)) { throw "Opening map not found: $OpeningMap" }
if (!$CompareOpening -and $OpeningMap) { throw 'Use -OpeningMap only with -CompareOpening' }
if ($CompareShadows -and ($CompareImported -or $CompareRegions)) { throw 'Run the shadow comparison separately' }
$root = Split-Path -Parent $PSScriptRoot
$game = "$root/src/Apps/EternalWars.Game"
$editor = "$root/src/Apps/EternalWars.MapEditor"
$smoke = "$PSScriptRoot/smoke"
$reference = '2560x1440'
$pilots = 'obstacle_pine_gate','obstacle_spruce_bowl','obstacle_stormfall','obstacle_tumble_snare','obstacle_rust_window',
    'scenery_landmark_sootthorn_brake','scenery_landmark_heather_court','scenery_landmark_scarlet_hollow','scenery_rock_large_rock'
$controls = 'object_chest','guard_inferno_imp'
if (!$SplitMeshes) { $SplitMeshes = $pilots }
if ($SplitMeshes | Where-Object { $_ -notin $pilots }) { throw 'Split only named pilot meshes' }
if (!$Godot -or !(Test-Path -LiteralPath $Godot -PathType Leaf)) { throw 'Set -Godot to the Godot .NET console executable' }
if (Test-Path -LiteralPath $Out) { throw "Choose a fresh output directory to preserve previous runs: $Out" }
if (!$NoBuild) {
    dotnet build "$root/EternalWars.sln"
    if ($LASTEXITCODE) { throw 'Build failed' }
}
$Out = (New-Item -ItemType Directory -Path $Out).FullName
$grove = "$smoke/geometry-grove.ewmap.json"
$sparse = Get-Content -Raw -LiteralPath $grove | ConvertFrom-Json
$sparse.objects = @($sparse.objects | Where-Object id -lt 20)
if ($DesertSample) {
    $sparse.terrain[0] = @(1..36 | ForEach-Object { 's'*64 })
    $plants = 'salt-tamarisk','creosote','desert-sage','silver-saltbush','dune-rose',
        'ivory-thorn','creosote-ring','fan-palm','striped-agave','yucca-bells'
    $guards = 'dungeon.shadow-horror','swamp-bestiary.chaos-hydra','swamp-bestiary.hydra','sylvan.phoenix',
        'inferno.lacerator','swamp-bestiary.mantis','necropolis.dark-knight','swamp-bestiary.wyvern-monarch'
    $pilots = @($plants | ForEach-Object { 'obstacle_' + $_.Replace('-','_') })
    $pilots += @($guards | ForEach-Object { 'guard_' + $_.Replace('.','_') })
    $controls = @()
    $sparse.objects = @(for ($i = 0; $i -lt $pilots.Count; $i++) {
        $item = @{id=11+$i; x=26+2*($i%6); y=13+3*[int][math]::Floor($i/6); level=0}
        if ($i -lt $plants.Count) {
            $item + @{kind='scenery';definition="scenery.scrub.$($plants[$i])"}
        } else {
            $item + @{kind='monster';definition='monster';creature=$guards[$i-$plants.Count];count=3;disposition='Savage'}
        }
    })
} elseif ($RefinementSample) {
    # The snow stand selects these three species by tile. Wet set pieces
    # on the right use their swamp meshes, including the pond shoreline.
    $sparse.terrain[0] = @(1..36 | ForEach-Object { 'n'*30 + 'g'*5 + 'w'*29 })
    $sparse.objects = @(
        @{kind='scenery';id=11;definition='scenery.tree.small';x=26;y=16;level=0},
        @{kind='scenery';id=12;definition='scenery.tree.small';x=28;y=14;level=0},
        @{kind='scenery';id=13;definition='scenery.tree.small';x=24;y=13;level=0},
        @{kind='scenery';id=14;definition='scenery.scrub.dune-rose';x=32;y=13;level=0},
        @{kind='scenery';id=15;definition='scenery.scrub.gale-cedar';x=28;y=19;level=0},
        @{kind='scenery';id=16;definition='scenery.mire.medium';x=36;y=15;level=0},
        @{kind='scenery';id=17;definition='scenery.pond.large';x=36;y=19;level=0},
        @{kind='monster';id=18;definition='monster';x=33;y=16;creature='inferno.imp';count=9;disposition='Savage'},
        @{kind='monster';id=19;definition='monster';x=33;y=20;creature='necropolis.bone-dragon';count=2;disposition='Savage'}
    )
    $pilots = 'tree_eastern_hemlock','tree_subalpine_fir','tree_engelmann_spruce','obstacle_dune_rose',
        'obstacle_gale_cedar','scenery_mire_medium_wet','scenery_pond_large_wet','guard_inferno_imp','guard_necropolis_bone-dragon'
    $controls = @()
} elseif ($InteractiveSample) {
    $towns = Get-Content "$smoke/towns.ewmap.json" -Raw | ConvertFrom-Json
    $sites = Get-Content "$smoke/sites.ewmap.json" -Raw | ConvertFrom-Json
    $sparse.objects = @($towns.objects | Where-Object { $_.id -in 1,2,4,7 })
    $sparse.objects += @($sites.objects | Where-Object { $_.id -in 1,6 } | ForEach-Object {
        $_.id += 40
        $_.x += 36
        $_.y = 12
        $_
    })
    $sparse.objects += @(
        @{kind='monster';id=51;definition='monster';x=33;y=16;creature='inferno.imp';count=9;disposition='Savage'},
        @{kind='monster';id=52;definition='monster';x=33;y=20;creature='necropolis.bone-dragon';count=2;disposition='Savage'},
        @{kind='artifact';id=53;definition='artifact.major';x=30;y=16;artifact='pendant-of-courage'}
    )
    $pilots = 'object_town_haven','object_town_inferno','object_mine_gold','object_mine_ore',
        'object_university','object_sphinx','guard_inferno_imp','guard_necropolis_bone-dragon','object_artifact_pendant-of-courage'
    $controls = @()
} elseif ($WoodlandSample) {
    $grove = "$smoke/material-grove.ewmap.json"
    $sparse = Get-Content -Raw -LiteralPath $grove | ConvertFrom-Json
    $sparse.objects = @($sparse.objects | Where-Object { $_.id -in 9,11,14,17 })
    $sparse.objects += [pscustomobject]@{kind='scenery';id=43;definition='scenery.dead-tree.small';level=0;x=3;y=4}
    foreach ($pile in (Get-Content "$smoke/pickups.ewmap.json" -Raw | ConvertFrom-Json).objects | Where-Object { $_.id -in 1,3,5,7 }) {
        $pile.x = 2 + $pile.id
        $pile.y = 16
        $pile.id += 60
        $sparse.objects += $pile
    }
    $pilots = 'tree_scots_pine','tree_pedunculate_oak','shrub_common_barberry','deadtree_charred_oak',
        'object_chest','object_pile_gold','object_pile_lumber','object_pile_ore','object_pile_mercury'
    $controls = @()
} elseif ($CatalogSample) {
    # Keep one copy of each. Include far-only, multi-material and mirrored-capable art.
    $sample = [ordered]@{
        obstacle_larch_hollow = 'scenery.treeline.larch-hollow'
        obstacle_tarn_rim = 'scenery.treeline.tarn-rim'
        obstacle_salt_tamarisk = 'scenery.scrub.salt-tamarisk'
        obstacle_creosote = 'scenery.scrub.creosote'
        scenery_landmark_bearberry_bank = 'scenery.mound.art-landmark-bearberry-bank'
        scenery_landmark_ashen_chimneys = 'scenery.rock.art-landmark-ashen-chimneys'
        scenery_landmark_bramble_cleft_boulders = 'scenery.rock.art-landmark-bramble-cleft-boulders'
        scenery_landmark_scarlet_hollow = 'scenery.ruins.art-landmark-scarlet-hollow'
        building_ivy_shell = 'scenery.hamlet.ivy-shell'
    }
    $pilots = @($sample.Keys)
    foreach ($object in $sparse.objects | Where-Object kind -eq scenery) {
        $object.definition = $sample[[int]$object.id - 11]
    }
}
$sparse | ConvertTo-Json -Depth 20 | Set-Content "$Out/sparse.ewmap.json"

function Invoke-GeometryProbe($name, $project, $script, $engineArgs, $userArgs) {
    Write-Host "Measuring $name"
    $dir = (New-Item -ItemType Directory -Path "$Out/$name").FullName
    $log = "$dir/godot.log"
    # Keep Scarlet Hollow as the fixed control in the historical pilot comparisons.
    if (!$CatalogSample -and $script -in 'geometry-pilots','geometry-grove','geometry-residency') { $userArgs += '--geometry-pilot-lods' }
    if ($namedSample) { $userArgs += "--geometry-sample=$($pilots -join ',')" }
    & $Godot --path $project --script "$PSScriptRoot/$script.gd" --audio-driver Dummy --log-file $log @adapter @engineArgs -- @userArgs > "$dir/console.log"
    if ($LASTEXITCODE -or !(Test-Path $log) -or (Select-String -Path "$dir/console.log",$log -Pattern 'ERROR:|WARNING:')) {
        throw "Renderer failure or warning, see $dir"
    }
}

# The rock has a new source mesh. Keep the original survey and intake limits immutable.
$rockStudy = "$root/docs/papers/geometry-rock-2026-12-19"
$source = @(Import-Csv "$root/docs/papers/geometry-2026-12-19.csv" | Where-Object {
    [IO.Path]::GetFileNameWithoutExtension($_.model) -in ($pilots + $controls) -and $_.model -ne 'scenery/scenery_rock_large_rock.glb'
})
if (!$CatalogSample) { $source += @(Import-Csv "$rockStudy/audit.csv") }
if ($source.Count -ne $pilots.Count + $controls.Count) { throw 'Expected all sample models and controls in the dated audit' }
$inputs = foreach ($row in $source) {
    $levels = "$game/shared/models/lods/$([IO.Path]::GetFileNameWithoutExtension($row.model)).res"
    if (Test-Path -LiteralPath $levels) { $levels }
    foreach ($set in '','256/') {
        $path = "$game/shared/models/" + $row.model.Replace('/', "/$set")
        if ($set -and !(Test-Path $path)) { continue }
        $path
        "$path.import"
        $match = Select-String -LiteralPath "$path.import" -Pattern '^path="res://(.+)"'
        if (!$match) { throw "Missing import for $path" }
        "$game/" + $match.Matches[0].Groups[1].Value
    }
}
$inputs += $grove, "$smoke/nature.ewmap.json", "$smoke/shores.ewmap.json", "$smoke/scenery-models.ewmap.json",
    "$game/project.godot", "$editor/project.godot", "$game/shared/shaders/foliage.gdshader", "$game/shared/shaders/scenery_detail.gdshader",
    "$game/shared/shaders/guard_idle.gdshader", "$game/shared/shaders/artifact.gdshader", "$game/shared/shaders/coin_gold.gdshader", "$game/shared/shaders/chest_jewels.gdshader",
    "$game/shared/shaders/meadow_wind.gdshaderinc", "$game/shared/shaders/regional_finish.gdshaderinc"
foreach ($tierPath in '','256/') {
    $normal = "$game/shared/models/scenery/${tierPath}textures/scenery_rock_large_baked_normal.png"
    $inputs += $normal, "$normal.import"
}
if (Select-String -Quiet -LiteralPath "$game/shared/shaders/foliage.gdshader" -SimpleMatch 'foliage_surface.gdshaderinc') {
    $inputs += "$game/shared/shaders/foliage_surface.gdshaderinc"
}
foreach ($shader in 'foliage_cutout.gdshaderinc','model_mip.gdshaderinc','mine_mineral.gdshader','foliage_motion.gdshaderinc','tree_wood_shadow.gdshader','tree_leaf_shadow.gdshader','cloud_shadows.gdshaderinc','map_gtao.glsl','map_gtao_resolve.glsl','map_detail.gdshader','water.gdshader','map_irradiance.gdshaderinc','terrain_splat.gdshaderinc') {
    $path = "$game/shared/shaders/$shader"
    if (Test-Path -LiteralPath $path) { $inputs += $path }
}
function Get-GeometryHashes {
    Get-FileHash -LiteralPath $inputs -Algorithm SHA256 | Select-Object @{n='path';e={[IO.Path]::GetRelativePath($root, $_.Path).Replace('\','/')}},Hash
}
Get-GeometryHashes | Export-Csv "$Out/inputs.csv"

function Measure-TextureResidency {
    $dir = "$Out/residency"
    $options = @("--map=$Out/sparse.ewmap.json", "--geometry-dir=$dir", "--settings=$dir/settings.json",
        "--saves=$dir/saves", '--seed=42','--player=1','--others=off','--reveal')
    Invoke-GeometryProbe residency $game geometry-residency @('--disable-vsync','--quit-after',5000) $options
    & "$PSScriptRoot/geometry-residency.ps1" -RunDirectory $dir
}

function Measure-ImportedLevels {
    $columns = $source[0].PSObject.Properties.Name[0..20]
    $rows = foreach ($width in 1920,2560) {
        foreach ($row in $source) {
            $row.width = $width
            $row.height = $width * 9 / 16
            $row | Select-Object $columns
        }
    }
    $rows | Export-Csv "$Out/input.csv"
    Invoke-GeometryProbe imports $game geometry-lod @('--disable-vsync') @("$Out/input.csv", "$Out/levels.csv")
    if ((Import-Csv "$Out/levels.csv").Count -ne 22) { throw 'Incomplete isolated measurements' }
}

function Measure-SceneryPilots {
    $dir = "$Out/pilots"
    $options = @("--map=$Out/sparse.ewmap.json", "--geometry-dir=$dir", "--settings=$dir/settings.json",
        "--saves=$dir/saves", '--seed=42','--player=1','--others=off','--reveal')
    Invoke-GeometryProbe pilots $game geometry-pilots @('--fixed-fps',10,'--disable-vsync','--quit-after',(2000 * [math]::Ceiling($pilots.Count / 9))) $options
    $steps = Import-Csv "$dir/transitions.csv"
    $adaptive = if ($CatalogSample) { $pilots.Count } else { 8 }
    if ($steps.Count -ne 144 * $adaptive -or ($steps | Where-Object { $_.expected -ne $_.submitted })) { throw 'Incomplete or incorrect LOD sweep' }
    if ((Import-Csv "$dir/mips.csv").Count -ne 18) { throw 'Incomplete texture sampling check' }
    if ($RefinementSample) {
        $cards = Import-Csv "$dir/overdraw.csv"
        if ($cards.Count -ne 54 -or ($cards | Where-Object { [int]$_.reduced_samples -ge [int]$_.full_samples })) {
            throw 'Check conifer overdraw in both reduced levels'
        }
    }
    foreach ($quality in 'High','Medium','Low') {
        $check = "$Out/distance-$quality"
        $settings = "$Out/distance-$quality.json"
        @{interface=@{graphics='High';sceneryLod=$quality}} | ConvertTo-Json | Set-Content $settings
        $argsForQuality = @("--map=$Out/sparse.ewmap.json", "--geometry-dir=$check", "--geometry-quality=$quality",
            "--settings=$settings", "--saves=$check/saves", '--seed=42','--player=1','--others=off','--reveal')
        Invoke-GeometryProbe "distance-$quality" $game geometry-pilots @('--fixed-fps',10,'--disable-vsync','--quit-after',300) $argsForQuality
        $checks = Import-Csv "$check/quality.csv"
        if ($checks.Count -ne 10 * $adaptive -or ($checks | Where-Object { $_.expected -ne $_.submitted -or [int]$_.texture_side -ne (1024 -shr [int]$_.level) })) {
            throw "Geometry and texture LOD diverge at $quality"
        }
    }
    if ((Import-Csv "$dir/switches.csv").Count -ne 4 * $adaptive) { throw 'Missing LOD transition comparisons' }
    $results = Import-Csv "$dir/pilots.csv"
    if ($results.Count -ne 18 * $pilots.Count) { throw 'Incomplete pilot comparison' }
    foreach ($mesh in $pilots) {
        # A creosote ring and a single creosote have a shared prefix.
        $longer = @($pilots | Where-Object { $_.StartsWith($mesh + '_') })
        $group = @($results | Where-Object {
            $key = $_.mesh
            $key.StartsWith($mesh + '_') -and !($longer | Where-Object { $key.StartsWith($_ + '_') })
        })
        if ($group.Count -ne 18) { throw "Missing angles or resolutions for $mesh" }
        $unchanged = if (!$CatalogSample) { 'scenery_landmark_scarlet_hollow' }
        $draws = if ($CatalogSample) { $steps | Where-Object mesh -eq $group[0].mesh } else { $group }
        if ($DesertSample -and (@($draws | Select-Object -ExpandProperty submitted -Unique).Count -ne 3 -or
                ($draws | Where-Object { [int]$_.texture_side -ne (1024 -shr [int]$_.level) }))) {
            throw "Expected two distinct cuts and matching texture levels for $mesh"
        }
        if ($mesh -ne $unchanged -and !($draws | Where-Object { [int]$_.submitted -lt [int]$group[0].full })) {
            throw "No reduced level drawn for $mesh"
        }
    }
}

function Measure-ReferenceViews($pass, $name, $project, $map, $frames, $inputEvents) {
    $dir = "$Out/$name-$pass"
    $options = @("--map=$smoke/$map.ewmap.json", "--geometry-size=$reference", "--geometry-dir=$dir",
        "--geometry-frames=$($frames -join ',')", "--settings=$dir/settings.json", "--saves=$dir/saves", '--seed=42', "--autoinput=$inputEvents")
    if ($project -eq $game) { $options += '--new-game','--geometry-reference-camera' }
    Invoke-GeometryProbe "$name-$pass" $project geometry-frame @('--fixed-fps',10,'--quit-after',($frames[-1] + 4)) $options
    foreach ($frame in $frames) {
        $scene = Import-Csv "$dir/$frame.csv"
        $line = Select-String -Path "$dir/godot.log" -Pattern "^Geometry $frame .* primitives=(\d+) draws=(\d+) visible=(\d+) shadow=(\d+) pose=(.+)"
        if (!$line -or !$scene -or !(Test-Path "$dir/$frame.png")) { throw "Missing $name frame $frame" }
        [pscustomobject]@{
            view=$name; frame=$frame; lod0_in_view=($scene | Measure-Object in_view -Sum).Sum
            under_2=($scene | Measure-Object under_2 -Sum).Sum
            raw_primitives=$line.Matches[0].Groups[1].Value; draws=$line.Matches[0].Groups[2].Value
            visible=$line.Matches[0].Groups[3].Value; shadow=$line.Matches[0].Groups[4].Value; pose=$line.Matches[0].Groups[5].Value
        }
    }
}

function Measure-Grove($view, $run, $timed, $imported = $false, $split = $false, $caster = '') {
    $label = if ($split) { "tiles$CompareRegions-$view" } else { $view }
    if ($imported) { $label = "imported-$label" }
    if ($caster) { $label = "$caster-$label" }
    $name = "$label-$run"
    $dir = "$Out/$name"
    $size = if ($view -eq 'default') { '1920x1080' } else { $reference }
    $tier = switch ($view) { 'low' {'Low'} 'medium' {'Medium'} default {'High'} }
    $map = if ($view -eq 'sparse') { "$Out/sparse.ewmap.json" } else { $grove }
    $settings = "$Out/$tier.json"
    if (!(Test-Path $settings)) { @{interface=@{graphics=$tier}} | ConvertTo-Json | Set-Content $settings }
    $options = @('--geometry-reference-camera', "--map=$map", "--geometry-size=$size", "--geometry-dir=$dir", "--geometry-tier=$tier",
        "--settings=$settings", "--saves=$dir/saves", '--seed=42','--player=1','--others=off')
    if ($view -ne 'fog') { $options += '--reveal' }
    if ($CompareShadows) {
        if ($timed) {
            $options += "--geometry-timing=$caster"
            $flags = @('--disable-vsync','--quit-after',3200)
        } else {
            $flags = @('--fixed-fps',10,'--disable-vsync','--quit-after',900)
        }
        Invoke-GeometryProbe $name $game geometry-shadows $flags $options
        if (!(Select-String -Path "$dir/godot.log" -Pattern "graphics $tier,")) { throw "Incorrect tier in $name" }
        if ($timed) {
            Get-GroveTiming $dir $label $run
        } else {
            $counts = Import-Csv "$dir/counts.csv"
            $contacts = Import-Csv "$dir/contacts.csv"
            $copies = if ($view -eq 'sparse') { 1 } elseif ($view -eq 'fog') { 2 } else { 4 }
            if (($counts | Measure-Object copies -Sum).Sum -ne $copies -or $contacts.Count -ne 6) {
                throw "Incomplete shadow comparison in $name"
            }
            $counts | Select-Object @{n='view';e={$view}},* | Export-Csv "$Out/shadows.csv" -Append
            $contacts | Select-Object @{n='view';e={$view}},* | Export-Csv "$Out/contacts.csv" -Append
        }
        return
    }
    if ($imported) { $options += '--geometry-imported-lods' }
    if ($Combined -and $imported) { $options += '--geometry-full-cover' }
    if ($split) { $options += "--geometry-tiles=$CompareRegions","--geometry-meshes=$($SplitMeshes -join ',')" }
    if ($timed) {
        $options += '--geometry-timing'
        $flags = @('--disable-vsync','--quit-after',3000)
    } else {
        $flags = @('--fixed-fps',10,'--gpu-profile','--quit-after',300)
    }
    Invoke-GeometryProbe $name $game geometry-grove $flags $options
    $meta = Get-Content "$dir/view.json" -Raw | ConvertFrom-Json
    if (!(Select-String -Path "$dir/godot.log" -Pattern "graphics $tier,")) { throw "Incorrect tier in $name" }
    $expected = Get-Content "$Out/$label-a/view.json" -Raw | ConvertFrom-Json
    $current = Get-Content "$Out/$view-a/view.json" -Raw | ConvertFrom-Json
    if (($meta.placements -join '|') -ne ($current.placements -join '|') -or $meta.render -ne $current.render -or
        (!$timed -and $meta.camera -ne $current.camera) -or $meta.fov -ne $current.fov) {
        throw "Different placements, camera or render size in $name"
    }
    if (!$timed) {
        if (!(Select-String -Path "$dir/console.log" -SimpleMatch -Pattern 'Render Depth Pre-Pass') -or
            !(Select-String -Path "$dir/godot.log" -SimpleMatch -Pattern 'Intact ') -or !(Test-Path "$dir/grove.png")) {
            throw "Incomplete pass evidence in $name"
        }
        $surfaces = Import-Csv "$dir/batches.csv"
        foreach ($mesh in $pilots + $controls) {
            $want = if ($mesh -in $controls -or $view -eq 'sparse') { 1 }
                    elseif ($view -ne 'fog') { 4 }
                    elseif ($mesh -in 'obstacle_pine_gate','obstacle_stormfall','obstacle_tumble_snare','scenery_rock_large_rock') { 2 }
                    else { 1 }
            $actual = ($surfaces | Where-Object { $_.mesh.StartsWith($mesh) -and $_.surface -eq 0 } | Measure-Object instances -Sum).Sum
            if ($want -ne $actual) { throw "$name expected $want copies of $mesh, got $actual" }
        }
        if ($meta.scene -ne $expected.scene -or $meta.camera -ne $expected.camera -or
            (Get-FileHash "$dir/batches.csv").Hash -ne (Get-FileHash "$Out/$label-a/batches.csv").Hash) {
            throw "Unstable submissions in $name"
        }
        if (!$split -and ($imported -or $CompareRegions)) {
            $sourceRun = if ($imported) { 'grove' } else { 'hysteresis' }
            $baseline = @(Import-Csv "$root/docs/papers/geometry-$sourceRun-2026-12-19/batches.csv" | Where-Object {
                $_.view -eq $view -and !$_.mesh.StartsWith('scenery_rock_large_rock_')
            })
            $baseline += @(Import-Csv "$rockStudy/rock-batches.csv" | Where-Object view -eq $label)
            if (Compare-Object $baseline $surfaces -Property mesh,batch,surface,material,instances,indices,triangles,visible_draws,shadow_triangles,shadow_draws) {
                throw "Control $label differs from the frozen baseline"
            }
        }
        return
    }
    Get-GroveTiming $dir $label $run $meta.first_map_ms
}

function Get-GroveTiming($dir, $label, $run, $firstMap = $null) {
    $samples = Import-Csv "$dir/times.csv"
    if ($samples.Count -ne 240 -or ($samples | Where-Object { [double]$_.gpu_ms -le 0 -or [double]$_.cpu_ms -le 0 })) {
        throw "Incomplete timing in $dir"
    }
    $record = [ordered]@{view=$label; run=$run; first_map_ms=$firstMap}
    foreach ($column in 'frame_ms','cpu_ms','gpu_ms','draws','raw_primitives') {
        $values = [double[]]$samples.$column
        [Array]::Sort($values)
        foreach ($p in 50,95) { $record["${column}_p$p"] = [Math]::Round($values[[Math]::Ceiling($p*$values.Length/100)-1], 3) }
    }
    $record.peak_video_bytes = ($samples | Measure-Object video_bytes -Maximum).Maximum
    [pscustomobject]$record
}

function Get-GeometrySummary($view) {
    $rows = Import-Csv "$Out/$view-a/batches.csv"
    $batches = (Get-Content "$Out/$view-a/view.json" -Raw | ConvertFrom-Json).batches
    foreach ($family in 'obstacle','scenery','control') {
        $group = @($rows | Where-Object {
            if ($family -eq 'control') { $_.mesh -match '^(guard|object)_' } else { $_.mesh.StartsWith($family + '_') }
        })
        $result = [ordered]@{view=$view; family=$family; instances=($group | Where-Object surface -eq 0 | Measure-Object instances -Sum).Sum}
        foreach ($column in 'triangles','visible_draws','depth_inferred','shadow_triangles','shadow_draws','raw_visible') {
            $result[$column] = ($group | Measure-Object $column -Sum).Sum
        }
        if ($CompareRegions) {
            # CellBatch uploads all allocated slots once for the initial population (16 floats per slot).
            $ids = @($group | Where-Object surface -eq 0 | ForEach-Object { [int]$_.batch - 1 })
            $result.batches = $ids.Count
            $result.buffer_bytes = 64 * ($batches[$ids] | Measure-Object capacity -Sum).Sum
        }
        [pscustomobject]$result
    }
}

function Test-RegionEdits {
    $cases = @(
        @{ name='edit'; project=$editor; frames=@(5,38,46,54,61,78,85,100,109,123,131)
            counts=@(36,37,36,37,36,35,36,0,36,36,36)
            events='6:click:180,451;10:text:pine gate;24:click:@Pine gate;29:click:1425,1016;34:move:240,520;40:key:Ctrl+Z;48:key:Ctrl+Y;56:key:Ctrl+Z;63:key:E;68:click:866,870;74:move:240,520;80:key:Ctrl+Z;84:key:V;87:click:@Layers;93:click:2020,290;102:click:@Show and unlock all;112:click:810,588;117:key:Ctrl+M;125:key:Ctrl+Z' },
        @{ name='reveal'; project=$game; frames=@(13,33,54,94,115,140); counts=@(13,16,19,22,22,22)
            events='16:key:Left;22:key:Left;28:key:Left;36:key:Up;42:key:Up;48:key:Up;56:key:Down;62:key:Down;68:key:Down;74:key:Right;80:key:Right;86:key:Right;99:wheel:up,7,1280,640;119:wheel:down,24,1280,640' }
    )
    foreach ($case in $cases) {
        $dir = "$Out/$($case.name)"
        $argsForApp = @("--map=$grove", "--geometry-dir=$dir", "--geometry-size=$reference", '--geometry-inspect-batches', '--geometry-pilot-lods',
            "--geometry-frames=$($case.frames -join ',')", "--settings=$dir/settings.json", "--saves=$dir/saves", '--seed=42',
            "--autoinput=$($case.events)")
        if ($CompareRegions) { $argsForApp += "--geometry-tiles=$CompareRegions","--geometry-meshes=$($SplitMeshes -join ',')" }
        # Inspect every remembered slot, including copies outside the camera and its shadow reach.
        if ($case.project -eq $game) { $argsForApp += '--player=1','--others=off','--geometry-reference-camera','--geometry-full-batches' }
        Invoke-GeometryProbe $case.name $case.project geometry-frame @('--fixed-fps',10,'--quit-after',($case.frames[-1]+4)) $argsForApp
        for ($i = 0; $i -lt $case.frames.Count; $i++) {
            $frame = $case.frames[$i]
            $live = @(Import-Csv "$dir/$frame.csv")
            if ($live.Count -ne $case.counts[$i] -or !(Test-Path "$dir/$frame.png")) { throw "Unexpected population at $dir/$frame" }
            if ($case.name -eq 'reveal') {
                $positions = @($live | ForEach-Object { "$($_.mesh)@$($_.transform)" })
                if (($positions | Sort-Object -Unique).Count -ne $live.Count -or
                    ($i -gt 0 -and ($previous | Where-Object { $_ -notin $positions }))) {
                    throw "Duplicate or missing remembered instance at $frame"
                }
                $previous = $positions
                # Exercise the game's camera notification with unchanged membership and viewport size.
                if ($frame -gt 94 -and !(Compare-Object $priorView $live -Property mesh,transform,bias)) {
                    throw "Zoom did not update any scenery bias at $frame"
                }
                $priorView = $live
            } else {
                if ($frame -eq 123 -and @($live | Where-Object mirrored -EQ 'true').Count -ne 1) { throw 'Mirror failed' }
                if ($frame -in 46,61,85,109,131 -and (Compare-Object (Import-Csv "$dir/5.csv") $live -Property mesh,transform,bounds,bias)) {
                    throw "Failed to restore the initial groups at $frame"
                }
            }
        }
    }
}

function Compare-GroveRegions {
    $views = 'sparse','crowded','fog'
    $SplitMeshes | Set-Content "$Out/split-meshes.txt"
    # Two independent captures, then rotate the four configurations between timing rounds.
    foreach ($pass in 'a','b') {
        foreach ($view in $views) {
            foreach ($case in 0..3) {
                Measure-Grove $view $pass $false ($case % 2) ($case -ge 2)
            }
        }
    }
    foreach ($view in $views) {
        $referenceView = Get-Content "$Out/$view-a/view.json" -Raw | ConvertFrom-Json
        $referenceCopies = Get-GroveCopies $referenceView
        foreach ($label in $view,"imported-$view","tiles$CompareRegions-$view","imported-tiles$CompareRegions-$view") {
            $candidate = Get-Content "$Out/$label-a/view.json" -Raw | ConvertFrom-Json
            if (Compare-Object $referenceCopies (Get-GroveCopies $candidate)) { throw "Different transforms in $label" }
            Get-GeometrySummary $label | Export-Csv "$Out/families.csv" -Append
            Import-Csv "$Out/$label-a/batches.csv" | Select-Object @{n='view';e={$label}},* | Export-Csv "$Out/batches.csv" -Append
        }
    }
    foreach ($run in 1..$Runs) {
        foreach ($view in $views) {
            foreach ($position in 0..3) {
                $case = ($position + $run - 1) % 4
                Measure-Grove $view $run $true ($case % 2) ($case -ge 2) | Export-Csv "$Out/timings.csv" -Append
            }
        }
    }
}

function Get-GroveCopies($meta) {
    foreach ($batch in $meta.batches) {
        foreach ($transform in $batch.transforms) { "$($batch.mesh)@$transform" }
    }
}

$oldAppData = $env:APPDATA
try {
    $env:APPDATA = (New-Item -ItemType Directory "$Out/profile").FullName
    if ($CatalogSample) {
        Measure-SceneryPilots
        return
    }
    if ($ComparePresets) {
        # All three use the crowded fixture at the same output size. Warm each profile with
        # an untimed capture, then rotate the first tier to spread cache and thermal effects.
        $views = 'crowded','medium','low'
        foreach ($view in $views) {
            Measure-Grove $view a $false
            Get-GeometrySummary $view | Export-Csv "$Out/families.csv" -Append
        }
        $high = Get-Content "$Out/crowded-a/view.json" -Raw | ConvertFrom-Json
        $copies = @(Get-GroveCopies $high)
        foreach ($run in 1..$Runs) {
            for ($offset = 0; $offset -lt $views.Count; $offset++) {
                $view = $views[($run - 1 + $offset) % $views.Count]
                $row = Measure-Grove $view $run $true
                $meta = Get-Content "$Out/$view-$run/view.json" -Raw | ConvertFrom-Json
                if ($meta.gpu -ne $high.gpu -or $meta.cpu -ne $high.cpu -or $meta.engine -ne $high.engine -or
                    $meta.size -ne $high.size -or (Compare-Object $copies @(Get-GroveCopies $meta))) {
                    throw "Mismatched hardware, output or transforms in $view-$run"
                }
                $row | Select-Object @{n='tier';e={$meta.tier}},@{n='render';e={$meta.render}},* |
                    Export-Csv "$Out/timings.csv" -Append
            }
        }
        if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
        Write-Host "Preset comparison complete at $Out"
        return
    }
    if ($CompareResidency) {
        Measure-TextureResidency
        if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
        Write-Host "Texture comparison complete at $Out/residency"
        return
    }
    if ($CompareOpening) {
        $OpeningMap = (Resolve-Path -LiteralPath $OpeningMap).Path
        $openingMapHash = (Get-FileHash -LiteralPath $OpeningMap).Hash
        $frames = @(24,60,120,($OpeningSettleFrame - 40),$OpeningSettleFrame)
        $dir = "$Out/editor-opening"
        $options = @("--map=$OpeningMap", "--geometry-size=$reference", "--geometry-dir=$dir",
            "--geometry-frames=$($frames -join ',')", '--geometry-inspect-opening', "--settings=$dir/settings.json", "--saves=$dir/saves")
        Invoke-GeometryProbe editor-opening $editor geometry-frame @('--fixed-fps',10,'--quit-after',($frames[-1] + 4)) $options

        $captures = foreach ($frame in $frames) {
            $path = "$dir/$frame.csv"
            if (!(Test-Path $path) -or !(Test-Path "$dir/$frame.png")) { throw "Missing opening snapshot at frame $frame" }
            [pscustomobject]@{ frame=$frame; count=@(Import-Csv $path).Count }
        }
        $opening = $captures | Where-Object { $_.frame -ne $frames[-1] -and $_.count -gt 0 } | Select-Object -First 1
        if (!$opening) { throw 'No editor objects were visible in the opening snapshots' }
        $before = @(Get-Content "$dir/$($frames[-2]).csv" | Select-Object -Skip 1)
        $settled = @(Get-Content "$dir/$($frames[-1]).csv" | Select-Object -Skip 1)
        if (Compare-Object $before $settled) { throw 'The visible editor population was still changing at the final samples; capture a longer run' }
        $initial = @(Get-Content "$dir/$($opening.frame).csv" | Select-Object -Skip 1)
        $difference = @(Compare-Object $initial $settled)
        $summary = [pscustomobject]@{
            opening_frame=$opening.frame
            opening_visible_instances=$opening.count
            settled_frame=$frames[-1]
            settled_visible_instances=$settled.Count
            added=@($difference | Where-Object SideIndicator -eq '=>').Count
            removed=@($difference | Where-Object SideIndicator -eq '<=').Count
        }
        $summary | Export-Csv "$Out/opening-population.csv"
        $summary | Format-List | Out-String | Write-Host
        if ((Get-FileHash -LiteralPath $OpeningMap).Hash -ne $openingMapHash) { throw 'The editor map changed during the run' }
        if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
        Write-Host "Editor opening comparison complete at $Out"
        return
    }
    if ($CompareShadows) {
        foreach ($view in 'sparse','crowded','fog','default','low') {
            Measure-Grove $view 'capture' $false
        }
        foreach ($run in 1..$Runs) {
            $order = if ($run % 2) { 'stock','candidate' } else { 'candidate','stock' }
            foreach ($view in 'sparse','crowded') {
                foreach ($caster in $order) {
                    Measure-Grove $view $run $true -caster $caster | Export-Csv "$Out/timings.csv" -Append
                }
            }
        }
        if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
        Write-Host "Shadow comparison complete at $Out"
        return
    }
    if ($CompareRegions) {
        Compare-GroveRegions
        Test-RegionEdits
        if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
        Write-Host "Spatial comparison complete at $Out"
        return
    }
    Measure-ImportedLevels
    Measure-SceneryPilots
    Test-RegionEdits
    $views = 'sparse','crowded','fog','default','medium','low'
    $paired = if ($CompareImported) { @('sparse','crowded','fog') }
    foreach ($pass in 'a','b') {
        foreach ($view in $views) { Measure-Grove $view $pass $false }
        foreach ($view in $paired) { Measure-Grove $view $pass $false $true }
        $scenes = @(
            Measure-ReferenceViews $pass nature $game nature @(28,42,60) '3:key:Enter;32:wheel:up,7,1280,640;47:wheel:down,24,1280,640'
            Measure-ReferenceViews $pass scenery $game scenery-models @(28) '3:key:Enter'
            # Park the brush over the palette so the cursor cannot add four boxes to a reference frame.
            Measure-ReferenceViews $pass editor $editor nature @(12) '10:move:240,520'
            Measure-ReferenceViews $pass shores $editor shores @(10) '4:wheel:down,4,1088,592;8:move:240,520'
            Measure-ReferenceViews $pass grove-editor $editor geometry-grove @(12) '10:move:240,520'
        )
        $scenes | Export-Csv "$Out/references-$pass.csv"
    }
    # Canvas text and hover indicators can change whole-frame totals independently of the 3D map.
    if (Compare-Object (Import-Csv "$Out/references-a.csv") (Import-Csv "$Out/references-b.csv") -Property view,frame,lod0_in_view,under_2,visible,shadow,pose) {
        throw 'Reference 3D scenes changed between runs'
    }
    $reports = if ($Combined) { $views + @($paired | ForEach-Object { "imported-$_" }) } else { $views }
    foreach ($view in $reports) {
        Get-GeometrySummary $view | Export-Csv "$Out/families.csv" -Append
        Import-Csv "$Out/$view-a/batches.csv" | Select-Object @{n='view';e={$view}},* | Export-Csv "$Out/batches.csv" -Append
    }
    $timedViews = if ($Combined) { 'sparse','crowded' } else { $views }
    foreach ($run in 1..$Runs) {
        foreach ($view in $timedViews) {
            if ($view -in $paired -and $run % 2 -eq 1) {
                Measure-Grove $view $run $true $true | Export-Csv "$Out/timings.csv" -Append
            }
            Measure-Grove $view $run $true | Export-Csv "$Out/timings.csv" -Append
            if ($view -in $paired -and $run % 2 -eq 0) {
                Measure-Grove $view $run $true $true | Export-Csv "$Out/timings.csv" -Append
            }
        }
    }
    if (Compare-Object (Import-Csv "$Out/inputs.csv") (Get-GeometryHashes) -Property path,Hash) { throw 'Inputs changed during the run' }
    if ($Combined) { & "$PSScriptRoot/geometry-rollout.ps1" -RunDirectory $Out -ExpectedRuns $Runs }
    Write-Host "Geometry baseline complete at $Out"
} finally {
    $env:APPDATA = $oldAppData
}
