#requires -Version 7.0
param([string]$Feature='', [Alias('Input')][ValidateSet('controller','keyboard','mouse','touch','any')][string]$Device='any',
      [string]$Resolution='*', [string]$Only='*', [string]$History)
$ErrorActionPreference = 'Stop'
$verbs = @{controller='joy'; keyboard='key'; mouse='click|rclick|drag|move'; touch='touch'; any='[^:]+'}
foreach ($s in (& "$PSScriptRoot/smoke-godot.ps1" -List -Only $Only)) {
    $size = if ($s.Resolution) { $s.Resolution } else { 'startup' }
    $map = if ($s.Map) { Split-Path -Leaf $s.Map }
    if ($size -notlike $Resolution -or "$($s.Name) $map $($s.Scene)" -notmatch [regex]::Escape($Feature)) { continue }
    if ($Device -ne 'any' -and $s.Input -notmatch "(?:^|;)\d+:(?:$($verbs[$Device])):") { continue }
    $steps = @($s.Input -split ';' | Where-Object { $_ -match '^\d+:' })
    $inspect = @($steps | ForEach-Object { [int]($_ -split ':',2)[0] })
    $timing = if ($History) {
        $log = Join-Path $History "$($s.Name)/godot.log"
        if (Test-Path -LiteralPath $log) {
            (Select-String -LiteralPath $log -Pattern 'recorded in|recording took' | Select-Object -Last 1).Line
        }
    }
    [pscustomobject]@{
        Name=$s.Name; App=$s.App; Fixture=$map; Resolution=$size; Seed=$s.Seed
        Frames=$s.Frames; Input=$s.Input; ActionFrames=$inspect
        Expectations=@($s.ExpectedLog; $s.ExpectedField; $steps -match '^\d+:expect(?:-focus|3d|-no3d)?:') | Where-Object { $_ }
        Variant=@($s.GroundCode; $s.TownStyle; $s.CastSpell; $s.Roster) | Where-Object { $_ }
        RecordedTiming=$timing
    }
}
