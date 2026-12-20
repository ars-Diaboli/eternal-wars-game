#requires -Version 7.0
# Summarize the isolated Godot measurements from geometry-baseline.ps1 -CompareResidency.
param([Parameter(Mandatory)][string]$RunDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$frames = Import-Csv "$RunDirectory/frames.csv"
$poses = Import-Csv "$RunDirectory/sampling.csv"
if ($poses.Count -ne 144 -or ($poses | Where-Object { [int]$_.changed -ne 0 -or [int]$_.covered -le 0 }) -or
    $frames.Count -ne 1440 -or @($frames | Group-Object draws,triangles).Count -ne 1 -or
    ($frames | Where-Object { [double]$_.gpu_ms -le 0 -or [double]$_.cpu_ms -le 0 -or [long]$_.texture_bytes -le 0 })) {
    throw 'Incomplete sampling or residency measurements'
}
$summary = foreach ($mode in 'native','capped','resident','replace') {
    $samples = @($frames | Where-Object mode -eq $mode)
    foreach ($run in 0..2) {
        $framesInRun = @($samples | Where-Object run -eq $run)
        if ($framesInRun.Count -ne 120 -or (Compare-Object (0..119) ([int[]]$framesInRun.frame))) {
            throw "Incomplete $mode run $run"
        }
    }
    $record = [ordered]@{mode=$mode; draws=$samples[0].draws; triangles=$samples[0].triangles}
    foreach ($column in 'frame_ms','cpu_ms','gpu_ms') {
        $values = [double[]]$samples.$column
        [Array]::Sort($values)
        foreach ($p in 50,95,99) {
            $record["${column}_p$p"] = [Math]::Round($values[[Math]::Ceiling($p*$values.Length/100)-1], 3)
        }
    }
    foreach ($column in 'texture_bytes','video_bytes','load_submit_ms') {
        $record["peak_$column"] = ($samples | Measure-Object $column -Maximum).Maximum
    }
    foreach ($column in 'uploads','read_bytes') {
        $record[$column] = ($samples | Measure-Object $column -Sum).Sum
    }
    $record.peak_switch_ms = ($samples | Where-Object frame -ne '0' | Measure-Object load_submit_ms -Maximum).Maximum
    # Sample the last frame of each hold. Keep deferred releases in the peak above.
    foreach ($side in 256,512,1024) {
        $settled = $samples | Where-Object { [int]$_.frame % 20 -eq 19 -and [int]$_.side -in 0,$side }
        $record["settled_texture_bytes_$side"] = ($settled | Measure-Object texture_bytes -Maximum).Maximum
    }
    [pscustomobject]$record
}
$summary | Export-Csv "$RunDirectory/summary.csv"
