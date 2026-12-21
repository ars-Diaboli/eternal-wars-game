#requires -Version 7.0
param([string]$Godot=$env:GODOT, [string]$ModelPacks=$env:EW_MODEL_PACKS)
$root = Split-Path -Parent $PSScriptRoot
. "$PSScriptRoot/project-python.ps1"
function Show-Capability($name, $value, $hint) {
    [pscustomobject]@{ Capability=$name; Found=[bool]$value; Detail=if ($value) { "$value" } else { $hint } }
}
function Find-Executable($name, $fallback) {
    $cmd = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd) { return $cmd.Source }
    if ($fallback) { (Get-Item $fallback -ErrorAction SilentlyContinue | Select-Object -Last 1).FullName }
}
$sdk = if (Get-Command dotnet -ErrorAction SilentlyContinue) { dotnet --list-sdks | Where-Object { $_ -match '^10\.' } }
Show-Capability '.NET 10 SDK' $sdk 'Install the .NET 10 SDK'
if (!$Godot) { $Godot = Find-Executable godot "$HOME/Desktop/Godot_v4.8*/*console.exe" }
$version = if ($Godot -and (Test-Path -LiteralPath $Godot)) { & $Godot --version }
Show-Capability 'Godot 4.8 .NET' ($version -match '^4\.8(\.|$).*mono' ? "$Godot $version" : '') "Set GODOT to a 4.8 .NET console binary (found $version)"
$templates = if ($IsWindows) { "$env:APPDATA/Godot/export_templates" } elseif ($IsMacOS) { "$HOME/Library/Application Support/Godot/export_templates" } else { "$HOME/.local/share/godot/export_templates" }
Show-Capability 'Windows release template' (Test-Path "$templates/4.8.stable.mono/windows_release_x86_64.exe") 'Install matching .NET templates for exports'
try {
    Show-Capability 'Python' (Invoke-ProjectPython -c 'import sys; print(sys.executable,sys.version.split()[0])') 'Set EW_PYTHON'
    foreach ($module in 'PIL','numpy','scipy') {
        Show-Capability $module (Invoke-ProjectPython -c "from importlib.util import find_spec; print('$module' if find_spec('$module') else '')") 'Optional art dependency missing'
    }
} catch { Show-Capability 'Python' $false $_ }
Show-Capability 'Blender' (Find-Executable blender "$env:ProgramFiles/Blender Foundation/Blender */blender.exe") 'Install Blender for modeling'
Show-Capability 'gltfpack' (Find-Executable gltfpack) 'Add gltfpack to PATH'
Show-Capability 'Git LFS' (Find-Executable git-lfs) 'Install Git LFS'
Show-Capability 'Guard shell' (Find-Executable sh "$env:ProgramFiles/Git/bin/sh.exe") 'Install sh or Git for Windows'
Show-Capability 'Source model packs' ($ModelPacks -and (Test-Path -LiteralPath $ModelPacks -PathType Container)) 'Set EW_MODEL_PACKS to the extracted source directory'
foreach ($app in Get-ChildItem "$root/src/Apps" -Directory) {
    if (!(Test-Path "$app/project.godot")) { continue }
    $link = Get-Item "$app/shared" -Force -ErrorAction SilentlyContinue
    $target = if ($link.LinkType) { $link.ResolveLinkTarget($true).FullName }
    Show-Capability "$($app.Name) shared" ($target -eq [IO.Path]::GetFullPath("$root/src/Godot/EternalWars.Godot.Assets")) 'Check tools/link-shared-assets.ps1'
    Show-Capability "$($app.Name) import cache" (Get-ChildItem "$app/.godot/imported" -File -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Name) 'Import this app'
}
try {
    $gpu = if ($IsWindows) { Get-CimInstance Win32_VideoController -ErrorAction Stop | Select-Object -ExpandProperty Name }
    elseif (Get-Command lspci -ErrorAction SilentlyContinue) { lspci | Select-String 'VGA|3D controller' }
    Show-Capability 'Display adapters' ($gpu -join ', ') 'Inspect the Godot renderer log'
} catch { Show-Capability 'Display adapters' $false 'Adapter query unavailable, inspect the Godot renderer log' }
