# Run on a disposable, linked, imported project copy. Keep probe code out of releases.
param([Parameter(Mandatory)][string]$CopyRoot, [Parameter(Mandatory)][string]$Godot, [switch]$Rendered)
$ErrorActionPreference = 'Stop'
if ((Resolve-Path $CopyRoot).Path -eq (Resolve-Path "$PSScriptRoot/../..").Path) { throw 'Use an isolated copy' }
$target = "$CopyRoot/src/Godot/EternalWars.Godot.Shared/Map/MaterialProbe.cs"
if (Test-Path $target) { throw "Probe already exists" }
$inject = @'
        if (global::Godot.OS.GetCmdlineUserArgs().Contains("--material-probe"))
        {
            global::Godot.Callable.From(() =>
            {
                var exitCode = 0;
                try
                {
                    global::EternalWars.Godot.Shared.Map.MaterialProbe.Run();
                }
                catch (System.Exception ex)
                {
                    global::Godot.GD.PrintErr(ex.ToString());
                    exitCode = 1;
                }
                PROBE_QUIT(exitCode);
            }).CallDeferred();
        }
'@
$originals = @{}
try {
    Copy-Item "$PSScriptRoot/MaterialProbe.cs" $target
    foreach ($app in 'Game','MapEditor') {
        $path = "$CopyRoot/src/Apps/EternalWars.$app/Main.cs"
        $originals[$path] = [IO.File]::ReadAllBytes($path)
        $before = [IO.File]::ReadAllText($path)
        # Even the Dummy driver needs mixer time to retire the game's menu playback.
        $quit = if ($app -eq 'Game') { '_parts.Audio.Quit' } else { 'GetTree().Quit' }
        $after = $before -replace 'public override void _Ready\(\)\s*\{', ('$&' + [Environment]::NewLine + $inject.Replace('PROBE_QUIT', $quit))
        if ($after -eq $before) { throw "Missing entry point in $app" }
        [IO.File]::WriteAllText($path,$after)
    }
    dotnet build "$CopyRoot/EternalWars.sln" --no-restore
    if ($LASTEXITCODE) { throw 'Build failed' }
    foreach ($app in 'Game','MapEditor') {
        $display = if ($Rendered) { @("--resolution", "1280x720", "--windowed") } else { @("--headless", "--verbose") }
        # The probe requests shutdown on success and failure. The frame limit only guards a missing callback.
        $log = & $Godot @display --audio-driver Dummy --path "$CopyRoot/src/Apps/EternalWars.$app" --quit-after 3600 -- --material-probe 2>&1
        $log | Select-String 'Material probe|reflected variants|ERROR:|WARNING:|Leaked instance|Exception'
        $errors = $log | Select-String 'ERROR:|WARNING: .* (?:was|were) leaked\b|^Leaked instance:'
        if ($LASTEXITCODE -or $errors -or @($log | Select-String 'Material probe passed').Count -ne 6) { throw "$app probe failed" }
    }
} finally {
    foreach ($path in $originals.Keys) { [IO.File]::WriteAllBytes($path,$originals[$path]) }
    Remove-Item -LiteralPath $target
}
