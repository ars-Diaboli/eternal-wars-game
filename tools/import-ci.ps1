#!/usr/bin/env pwsh
# Godot can report script and import errors even when the process succeeds.
$ErrorActionPreference = 'Stop'
foreach ($app in 'Game', 'MapEditor', 'Harness2D') {
    $lines = & $env:GODOT --headless --audio-driver Dummy --path "$PSScriptRoot/../src/Apps/EternalWars.$app" --import 2>&1
    $errors = @($lines | Where-Object { "$_" -cmatch 'ERROR|Unhandled exception|Exception:' })
    if ($LASTEXITCODE -ne 0 -or $errors) {
        $lines | Select-Object -Last 40 | Write-Host
        $errors | Write-Host
        throw "Import failed for $app."
    }
    Write-Host "Imported $app."
}
