#!/usr/bin/env pwsh
# Pictures of map files from the game's own camera, for judging how a map looks in play.
#
#   ./tools/map-pictures.ps1 -Godot <console exe> -Maps <folder with *.ewmap.json> -Views 'harvest-vale:24,20:4','deepdelve:32,34,1:3'
#
# A view is <file name>:x,y[,level][:wheel steps out] (negative steps go in). The tile is moved to the nearest free one, the maps' opening messages
# are left out and the fog is lifted. Each view starts one game on its own settings and saves; the last frame is kept as <Out>/<map>-x-y-level-wheel.jpg.
# Needs a display and built apps with imported assets, like smoke-godot.ps1. On Windows -Sheet also puts the pictures on one contact sheet.

param(
    [string]$Godot = $env:GODOT,
    # The folder of the map files; the maps that ship with the game when left out.
    [string]$Maps = (Join-Path (Split-Path -Parent $PSScriptRoot) 'src/Core/data/maps'),
    [Parameter(Mandatory)][string[]]$Views,
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) '.shots/maps'),
    # Low is quick and enough for layout and planting; light and ground cover need High.
    [ValidateSet('Low', 'Medium', 'High')][string]$Graphics = 'Low',
    # How many games run at the same time.
    [int]$Jobs = 4,
    # The day whose light the pictures show.
    [int]$Day = 4,
    # Keep the interface on the picture.
    [switch]$Hud,
    # Leave the fog as the first player has it.
    [switch]$Fog,
    # Write a contact sheet of all views to <Out>/sheet.jpg (Windows only).
    [switch]$Sheet,
    [int]$Columns = 2,
    # Skip the build (the solution is built already).
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot -or -not (Test-Path $Godot)) { throw 'Pass -Godot <path to the Godot .NET console executable> or set $env:GODOT.' }
if (-not $NoBuild) {
    & (Join-Path $PSScriptRoot 'link-shared-assets.ps1') | Out-Null
    dotnet build (Join-Path $root 'EternalWars.sln') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$copies = Join-Path $Out 'copies'
$free = @(dotnet run --project (Join-Path $PSScriptRoot 'EternalWars.Tools.Maps') --no-build -- views (Resolve-Path $Maps).Path $copies @Views)
if ($LASTEXITCODE -ne 0) { throw 'The views could not be prepared.' }

$free | ForEach-Object -ThrottleLimit $Jobs -Parallel {
    $map, $at, $wheel = $_ -split ':'
    $name = "$map-$($at -replace ',', '-')-$wheel"
    $dir = Join-Path $using:Out "run-$name"
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force (Join-Path $dir 'data') | Out-Null
    $settings = Join-Path $dir 'settings.json'
    Set-Content $settings "{`"interface`":{`"graphics`":`"$using:Graphics`",`"transitions`":`"Instant`"}}"
    $steps = [int]$wheel
    $script = @('6:key:Escape')
    if (-not $using:Hud) { $script += '10:key:F11' }
    if ($steps -gt 0) { $script += "12:wheel:down,$steps,800,450" } elseif ($steps -lt 0) { $script += "12:wheel:up,$(-$steps),800,450" }
    $start = [Diagnostics.ProcessStartInfo]::new($using:Godot)
    $start.CreateNoWindow = $true; $start.UseShellExecute = $false
    $start.Environment['APPDATA'] = Join-Path $dir 'data'
    $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $movie = Join-Path $dir 'frame.avi'
    $play = @('--player=1', '--others=off', "--start=$at", '--seed=42', "--light-day=$using:Day")
    if (-not $using:Fog) { $play += '--reveal' }
    foreach ($arg in @('--path', (Join-Path $using:root 'src/Apps/EternalWars.Game'), '--audio-driver', 'Dummy', '--write-movie', $movie, '--fixed-fps', 10, '--quit-after', 45, '--',
            "--autoinput=$($script -join ';')", "--settings=$settings", "--saves=$(Join-Path $dir 'saves')", "--map=$(Join-Path $using:copies "$map.ewmap.json")") + $play) {
        $start.ArgumentList.Add($arg)
    }

    $process = [Diagnostics.Process]::Start($start)
    $output = $process.StandardOutput.ReadToEndAsync(); $errors = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit(300000)) { $process.Kill($true); Write-Host "TIMEOUT $name" }
    $log = $output.Result + $errors.Result
    Set-Content (Join-Path $dir 'godot.log') $log
    $bad = @($log -split "`n" | Where-Object { $_ -cmatch 'ERROR|Exception' } | Select-Object -First 3)
    if ($bad) { Write-Host "ERRORS $name"; $bad | ForEach-Object { Write-Host "   $_" } }
    if (-not (Test-Path $movie)) { return }

    # The movie is a list of JPEG frames; the last one is the picture.
    $bytes = [IO.File]::ReadAllBytes($movie); $p = 12; $last = $null
    while ($p + 8 -le $bytes.Length) {
        $id = [Text.Encoding]::ASCII.GetString($bytes, $p, 4); $size = [BitConverter]::ToUInt32($bytes, $p + 4)
        if ($id -eq 'LIST' -and [Text.Encoding]::ASCII.GetString($bytes, $p + 8, 4) -eq 'movi') { $p += 12; continue }
        if ($id -in '00db', '00dc') { $last = @(($p + 8), $size) }
        $p += 8 + $size + $size % 2
    }

    if ($last) {
        $picture = [IO.File]::Create((Join-Path $using:Out "$name.jpg"))
        $picture.Write($bytes, $last[0], $last[1]); $picture.Dispose()
    }

    Remove-Item $movie
}

$pictures = @($free | ForEach-Object { $map, $at, $wheel = $_ -split ':'; Join-Path $Out "$map-$($at -replace ',', '-')-$wheel.jpg" } | Where-Object { Test-Path $_ })
if ($Sheet -and $IsWindows -and $pictures) {
    Add-Type -AssemblyName System.Drawing
    $width = 960; $height = 540
    $board = [Drawing.Bitmap]::new($Columns * $width, [int][Math]::Ceiling($pictures.Count / $Columns) * $height)
    $canvas = [Drawing.Graphics]::FromImage($board)
    $canvas.InterpolationMode = 'HighQualityBicubic'
    for ($i = 0; $i -lt $pictures.Count; $i++) {
        $picture = [Drawing.Image]::FromFile($pictures[$i])
        $canvas.DrawImage($picture, ($i % $Columns) * $width, [int][Math]::Floor($i / $Columns) * $height, $width, $height)
        $picture.Dispose()
    }

    $canvas.Dispose()
    $board.Save((Join-Path $Out 'sheet.jpg'), [Drawing.Imaging.ImageFormat]::Jpeg)
    $board.Dispose()
}

$pictures
if ($pictures.Count -ne $free.Count) { exit 1 }
