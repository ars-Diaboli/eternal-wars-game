# Render the mounted heroes in an isolated studio, without importing into an app.
[CmdletBinding()]
param(
    [string] $Godot = $env:GODOT,
    [string] $Output = "$PSScriptRoot/../../../artifacts/mounted-heroes"
)
$ErrorActionPreference = 'Stop'
if (!$Godot) { throw 'Set GODOT or supply -Godot with the Godot console executable.' }
. "$PSScriptRoot/../../project-python.ps1"
$root = (Resolve-Path -LiteralPath $Output).Path
$studio = (New-Item -ItemType Directory -Force -Path "$PSScriptRoot/../../../.shots/hero-studio").FullName
Invoke-ProjectPython "$PSScriptRoot/check.py" --root $root --motion
foreach ($tier in 'combat','lod0','portraits','motion') {
    $folder = switch ($tier) { 'combat' {'previews'} 'lod0' {'travel'} default { $tier } }
    $source = if ($tier -in 'portraits','motion') { 'combat' }
              elseif ($tier -eq 'lod0' -and (Test-Path "$root/map")) { 'map' }
              else { $tier }
    $arguments = @('--path', "`"$studio`"", '--audio-driver', 'Dummy', '--rendering-method', 'forward_plus',
                   '--resolution', '48x48', '--position', '-3000,-3000', '--disable-vsync',
                   '--script', "`"$PSScriptRoot/preview.gd`"", '--', "`"$root/$source`"", "`"$root/$folder`"")
    if ($tier -eq 'lod0') { $arguments += '--travel' }
    if ($tier -eq 'portraits') { $arguments += '--portrait' }
    if ($tier -eq 'motion') { $arguments += '--motion' }
    $process = Start-Process -FilePath $Godot -WindowStyle Hidden -ArgumentList $arguments -PassThru -Wait `
        -RedirectStandardOutput "$studio/$tier.out" -RedirectStandardError "$studio/$tier.err"
    if ($process.ExitCode -or !(Select-String -LiteralPath "$studio/$tier.out" -SimpleMatch 'Rendered 36 mounted hero models' -Quiet)) {
        Get-Content -LiteralPath "$studio/$tier.err" -Tail 16
        throw "Failed to render $tier. See $studio/$tier.out"
    }
    Get-Content -LiteralPath "$studio/$tier.out" -Tail 1
}
Invoke-ProjectPython "$PSScriptRoot/gallery.py" --root $root --offline
