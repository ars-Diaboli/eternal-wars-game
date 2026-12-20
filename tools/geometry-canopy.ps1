#requires -Version 7.0
# Import the staged Spruce Bowl in isolation, then compare its foliage on the live grove.
param(
    [Parameter(Mandatory)][string]$Stage,
    [string]$Godot = $env:GODOT,
    [Parameter(Mandatory)][string]$Out,
    [ValidateRange(0, 20)][int]$Runs = 3,
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$nature = "$root/src/Godot/EternalWars.Godot.Assets/models/nature"
$game = "$root/src/Apps/EternalWars.Game"
$probe = "$PSScriptRoot/geometry-canopy.gd"
$model = 'obstacle_spruce_bowl.glb'
if (!$Godot -or !(Test-Path -LiteralPath $Godot -PathType Leaf)) { throw 'Set -Godot to the Godot console executable' }
if (Test-Path -LiteralPath $Out) { throw "Choose a fresh output directory to preserve previous runs: $Out" }

# The shared atlas includes textures with other model names. Read the actual GLB 2.0 image list.
$bytes = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath "$Stage/$model").Path)
if ($bytes.Length -lt 20 -or [Text.Encoding]::ASCII.GetString($bytes, 0, 4) -cne 'glTF' -or
    [BitConverter]::ToUInt32($bytes, 4) -ne 2 -or [BitConverter]::ToUInt32($bytes, 8) -ne $bytes.Length -or
    [Text.Encoding]::ASCII.GetString($bytes, 16, 4) -cne 'JSON') { throw "Invalid GLB header in $Stage/$model" }
$length = [BitConverter]::ToUInt32($bytes, 12)
if (!$length -or $length % 4 -or $length -gt $bytes.Length - 20) { throw 'Invalid GLB JSON chunk size' }
$gltf = [Text.Encoding]::UTF8.GetString($bytes, 20, $length) | ConvertFrom-Json
if (!$gltf.images -or ($gltf.buffers | Where-Object { $_.uri })) { throw 'Expected textures and embedded geometry' }
foreach ($image in $gltf.images) {
    if ($image.uri -isnot [string] -or $image.uri -cnotmatch '\Atextures/[a-zA-Z0-9_-]+\.png\z') {
        throw "Unexpected texture path in $model"
    }
}
if (!$NoBuild) {
    dotnet build "$root/EternalWars.sln"
    if ($LASTEXITCODE) { throw 'Build failed' }
}
$Out = (New-Item -ItemType Directory -Path $Out).FullName
$project = (New-Item -ItemType Directory -Path "$Out/project").FullName
$profileDir = (New-Item -ItemType Directory -Path "$Out/profile").FullName
$mesh = "$Out/candidate.res"
New-Item -ItemType Directory -Path "$project/textures" | Out-Null
Set-Content -LiteralPath "$project/project.godot" -Value 'config_version=5'
[IO.File]::WriteAllBytes("$project/$model", $bytes)

# Keep importer settings, leaving Godot to assign scratch UIDs and paths.
foreach ($file in @($model) + @($gltf.images.uri | Sort-Object -Unique)) {
    if ($file -ne $model) { Copy-Item -LiteralPath "$nature/$file" -Destination "$project/$file" }
    $import = Get-Content -LiteralPath "$nature/$file.import"
    $params = [array]::IndexOf($import, '[params]')
    $remap = @($import -match '^(importer|importer_version|type)=')
    if ($params -lt 0 -or $remap.Count -lt 2) { throw "Incomplete import settings for $file" }
    Set-Content -LiteralPath "$project/$file.import" -Value (@('[remap]', '') + $remap + '' + $import[$params..($import.Length - 1)])
}

function Invoke-CanopyGodot($path, $dir, $options) {
    $log = "$dir/godot.log"
    $console = "$dir/console.log"
    & $Godot --path $path --audio-driver Dummy --log-file $log @options > $console 2>&1
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $log) -or (Select-String -LiteralPath $log,$console -Pattern 'ERROR:|WARNING:')) {
        throw "Canopy probe failed. Check $log and $console"
    }
}

function Measure-Canopy($name, $size, $tier, $mode = '', $run = 0) {
    Write-Host "Measuring $name"
    $dir = (New-Item -ItemType Directory -Path "$Out/$name").FullName
    @{interface=@{graphics=$tier}} | ConvertTo-Json | Set-Content -LiteralPath "$dir/settings.json"
    $options = @('--geometry-reference-camera', "--map=$PSScriptRoot/smoke/geometry-grove.ewmap.json", '--seed=42', '--player=1', '--others=off', '--reveal',
        "--settings=$dir/settings.json", "--saves=$dir/saves", "--geometry-dir=$dir", "--geometry-size=$size",
        "--geometry-tier=$tier", "--canopy-mesh=$mesh")
    $flags = @('--disable-vsync', '--script', $probe)
    if ($mode) {
        $flags += '--quit-after', 3000
        $options += "--geometry-timing=$mode"
    } else {
        $flags += '--fixed-fps', 10, '--quit-after', 2000
    }
    Invoke-CanopyGodot $game $dir ($flags + '--' + $options)
    if (!(Select-String -LiteralPath "$dir/godot.log" -Pattern "graphics $tier,")) { throw "Incorrect tier in $name" }
    if (!$mode) {
        $rows = Import-Csv -LiteralPath "$dir/canopy.csv"
        if ($rows.Count -ne 27 -or (Import-Csv "$dir/counts.csv").Count -ne 6 -or
            ($rows | Where-Object { [int]$_.stock_pixels -eq 0 -or [int]$_.trim_pixels -eq 0 })) {
            throw "Incomplete canopy comparison in $name"
        }
        return
    }
    $samples = Import-Csv -LiteralPath "$dir/times.csv"
    if ($samples.Count -ne 240 -or ($samples | Where-Object { [double]$_.gpu_ms -le 0 -or [double]$_.cpu_ms -le 0 })) {
        throw "Incomplete timing in $name"
    }
    $record = [ordered]@{mode=$mode; run=$run}
    foreach ($column in 'frame_ms','cpu_ms','gpu_ms','draws','raw_primitives') {
        $values = [double[]]$samples.$column
        [Array]::Sort($values)
        foreach ($p in 50,95) { $record["${column}_p$p"] = [Math]::Round($values[[Math]::Ceiling($p*$values.Length/100)-1], 3) }
    }
    $record.peak_video_bytes = ($samples | Measure-Object video_bytes -Maximum).Maximum
    [pscustomobject]$record | Export-Csv -LiteralPath "$Out/timings.csv" -Append
}

$oldAppData = $env:APPDATA
$oldDataHome = $env:XDG_DATA_HOME
try {
    $env:APPDATA = $profileDir
    $env:XDG_DATA_HOME = $profileDir
    New-Item -ItemType Directory -Path "$Out/import","$Out/export" | Out-Null
    Invoke-CanopyGodot $project "$Out/import" @('--headless', '--import')
    Invoke-CanopyGodot $project "$Out/export" @('--headless', '--script', $probe, '--', 'export', $mesh)
    if (!(Test-Path -LiteralPath $mesh -PathType Leaf)) { throw 'Missing exported canopy mesh' }
    Measure-Canopy high 2560x1440 High
    Measure-Canopy default 1920x1080 High
    Measure-Canopy low 2560x1440 Low
    # Rotate first launch and warm-cache positions over each set of three runs.
    $modes = 'stock','trim','opaque'
    for ($run = 1; $run -le $Runs; $run++) {
        for ($i = 0; $i -lt $modes.Count; $i++) {
            $mode = $modes[($run - 1 + $i) % $modes.Count]
            Measure-Canopy "$mode-$run" 2560x1440 High $mode $run
        }
    }
} finally {
    $env:APPDATA = $oldAppData
    $env:XDG_DATA_HOME = $oldDataHome
}
