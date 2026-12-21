#requires -Version 7.0
# Compare one staged rock bake with its originals without reimporting either app.
param(
    [Parameter(Mandatory)][string]$Stage,
    [string]$Godot = $env:GODOT,
    [string]$Python = 'python',
    [Parameter(Mandatory)][string]$Library,
    [Parameter(Mandatory)][string]$Out
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assets = "$root/src/Godot/EternalWars.Godot.Assets"
$scenery = "$assets/models/scenery"
$Stage = (Resolve-Path -LiteralPath $Stage).Path
$Library = (Resolve-Path -LiteralPath $Library).Path
if (!$Godot -or !(Test-Path -LiteralPath $Godot -PathType Leaf)) { throw 'Set -Godot to the Godot console executable' }
if (Test-Path -LiteralPath $Out) { throw "Choose a fresh output directory to preserve previous runs: $Out" }
$Out = (New-Item -ItemType Directory -Path $Out).FullName
$project = (New-Item -ItemType Directory -Path "$Out/project").FullName
$indices = (New-Item -ItemType Directory -Path "$Out/indices").FullName
$profileDir = (New-Item -ItemType Directory -Path "$Out/profile").FullName

$game = Get-Content -Raw -LiteralPath "$root/src/Apps/EternalWars.Game/project.godot"
$globals = [regex]::Match($game, '(?ms)^\[shader_globals\].*?(?=^\[|\z)').Value
if (!$globals) { throw 'Missing game shader globals' }
Set-Content -LiteralPath "$project/project.godot" -Value "config_version=5`n`n$globals"

function Copy-RockShader($file) {
    $target = "$project/shared/shaders/$file"
    if (Test-Path -LiteralPath $target) { return }
    Copy-Item -LiteralPath "$assets/shaders/$file" -Destination $target
    $shader = Get-Content -Raw -LiteralPath $target
    foreach ($include in [regex]::Matches($shader, '(?m)^\s*#include\s+"([^"]+)"')) {
        Copy-RockShader $include.Groups[1].Value
    }
}

# Keep the actual importer settings. Godot assigns new UIDs and import paths in the scratch project.
function Copy-RockAsset($source, $target, $template) {
    Copy-Item -LiteralPath $source -Destination $target
    $import = Get-Content -LiteralPath "$template.import"
    # The scratch renderer compares directly bound materials on two independent
    # GLBs. Only the live game uses the tier script to detach their textures.
    if ($template.EndsWith('.glb')) {
        $import = $import -replace '^import_script/path=.*$', 'import_script/path=""'
    }
    $params = [array]::IndexOf($import, '[params]')
    $remap = @($import -match '^(importer|importer_version|type)=')
    if ($params -lt 0 -or $remap.Count -lt 2) { throw "Incomplete import settings for $template" }
    Set-Content -LiteralPath "$target.import" -Value (@('[remap]', '') + $remap + '' + $import[$params..($import.Length - 1)])
}

New-Item -ItemType Directory -Path "$project/shared/shaders" | Out-Null
Copy-RockShader 'foliage.gdshader'
foreach ($tier in '', '256/') {
    $candidate = "$project/shared/models/scenery/$tier"
    $original = "$project/original/$tier"
    $model = 'scenery_rock_large_rock.glb'
    New-Item -ItemType Directory -Path "$($candidate)textures", "$($original)textures" | Out-Null
    Copy-RockAsset "$Stage/$tier$model" "$candidate$model" "$scenery/$model"
    Copy-RockAsset "$Stage/originals/scenery/$tier$model" "$original$model" "$scenery/$model"
    $textures = "$scenery/$($tier)textures"
    foreach ($name in 'rock_albedo', 'rock_orm', 'baked_normal') {
        $file = "scenery_rock_large_$name.png"
        $template = $file.Replace('baked_normal', 'rock_normal')
        Copy-RockAsset "$Stage/$($tier)textures/$file" "$($candidate)textures/$file" "$textures/$template"
    }
    foreach ($finish in 'rock', 'cold', 'deep', 'dry', 'fire', 'green') {
        $source = if ($finish -eq 'rock') { "$Stage/originals/scenery/$($tier)textures" } else { $textures }
        $maps = @('albedo', 'normal', 'orm')
        if ($finish -eq 'fire') { $maps += 'emissive' }
        foreach ($map in $maps) {
            $file = "scenery_rock_large_$($finish)_$map.png"
            Copy-RockAsset "$source/$file" "$($original)textures/$file" "$textures/$file"
        }
    }
}

function Invoke-RockGodot($step, $options) {
    $log = "$Out/$step.log"
    $console = "$Out/$step-console.log"
    & $Godot --path $project --audio-driver Dummy --log-file $log @options > $console 2>&1
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $log) -or (Select-String -LiteralPath $log,$console -Pattern 'ERROR:|WARNING:')) {
        throw "Rock $step failed. Check $log and $console"
    }
}

$oldAppData = $env:APPDATA
$oldDataHome = $env:XDG_DATA_HOME
try {
    $env:APPDATA = $profileDir
    $env:XDG_DATA_HOME = $profileDir
    $index = "$PSScriptRoot/geometry-index.gd"
    Invoke-RockGodot import @('--headless', '--import')
    Invoke-RockGodot export @('--headless', '--script', $index, '--', 'export', $indices, 'rock')
    & $Python "$PSScriptRoot/geometry-simplify.py" $indices --library $Library --permissive --normal-weight 0.02 --uv-weight 0.01 > "$Out/simplify.log" 2>&1
    if ($LASTEXITCODE) { throw "Rock simplification failed. Check $Out/simplify.log" }
    Invoke-RockGodot pack @('--headless', '--script', $index, '--', 'pack', $indices, 'rock')
    Invoke-RockGodot render @('--disable-vsync', '--fixed-fps', 10, '--quit-after', 1500,
        '--script', "$PSScriptRoot/geometry-rock.gd", '--', $Out)
    $rows = Import-Csv -LiteralPath "$Out/rock.csv"
    $coverage = Import-Csv -LiteralPath "$Out/coverage.csv"
    if ($coverage.Count -ne 8 -or ($coverage | Where-Object { $_.level -eq 'LOD1' -and [int]$_.triangles -ge 6340 })) {
        throw "Missing projected areas or no improvement over the previous travel mesh"
    }
    if ($rows.Count -ne 264 -or ($rows | Where-Object {
        [int]$_.covered -le 0 -or [int]$_.selected -ge [int]$_.full -or
        [int]$_.outside_2px -gt 0 -or ($_.distance -ne 6 -and [int]$_.outside_1px -gt 0)
    })) {
        throw "Missing comparisons, no reduction or a silhouette outside tolerance. See $Out/rock.csv"
    }
    foreach ($tier in 'full','light') {
        $previous = [int]$rows[0].full
        foreach ($distance in 6,16,40) {
            $group = @($rows | Where-Object { $_.tier -eq $tier -and $_.finish -eq 'rock' -and $_.distance -eq $distance })
            $count = @($group.selected | Sort-Object -Unique)
            if ($count.Count -ne 1 -or [int]$count[0] -ge $previous -or
                ($group | Measure-Object baked_rmse -Average).Average -ge ($group | Measure-Object unbaked_rmse -Average).Average) {
                throw "No LOD reduction or shading improvement on the $tier rock at $distance m"
            }
            $previous = [int]$count[0]
        }
    }
    Write-Host "Rock comparison saved to $Out/rock.csv"
} finally {
    $env:APPDATA = $oldAppData
    $env:XDG_DATA_HOME = $oldDataHome
}
