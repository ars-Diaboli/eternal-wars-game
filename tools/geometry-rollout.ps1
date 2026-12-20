#requires -Version 7.0
# Review a completed geometry-baseline.ps1 -Combined run. Never change asset selection here.
param([Parameter(Mandatory)][string]$RunDirectory, [ValidateRange(3,20)][int]$ExpectedRuns = 3, [switch]$RequireCheckpoint)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$papers = "$PSScriptRoot/../docs/papers"
$baseline = Import-Csv "$papers/geometry-grove-2026-12-19/families.csv"
$results = Import-Csv "$RunDirectory/families.csv"
$timings = Import-Csv "$RunDirectory/timings.csv"
$views = 'sparse','crowded','fog'

# Keep the original full-detail coverage at every camera, even after reviewing new
# reduced index buffers. Compare parsed values so a checkout with CRLF works too.
$originalPoses = Import-Csv "$papers/geometry-rock-2026-12-19/pilots.csv"
$poses = Import-Csv "$RunDirectory/pilots/pilots.csv"
if (Compare-Object $originalPoses $poses -Property mesh,height,yaw,distance,side_px,full,covered -CaseSensitive) {
    throw 'Full-detail geometry, camera or silhouette coverage changed. Review the affected materials before rollout.'
}

# A report must reproduce one entire reviewed set. Never mix approvals by pose,
# mesh or switch, or accept a new mask merely because its deviation is small.
function Test-ReviewedMasks($study) {
    foreach ($file in 'pilots','switches') {
        $expected = Import-Csv "$papers/$study/$file.csv"
        $observed = Import-Csv "$RunDirectory/pilots/$file.csv"
        if (Compare-Object $expected $observed -Property @($expected[0].PSObject.Properties.Name) -CaseSensitive) {
            return $false
        }
    }
    return $true
}
if (!(Test-ReviewedMasks 'geometry-outlines-2026-12-20') -and !(Test-ReviewedMasks 'geometry-rock-2026-12-19')) {
    throw 'Pilot or switch masks changed since review. Inspect the affected silhouettes before rollout.'
}

function Get-FamilyRow($rows, $view, $family) {
    $match = @($rows | Where-Object { $_.view -eq $view -and $_.family -eq $family })
    if ($match.Count -ne 1) { throw "Expected one $family row in $view" }
    foreach ($field in 'instances','triangles','visible_draws','shadow_triangles','shadow_draws') {
        if ($match[0].$field -notmatch '^[1-9][0-9]*$') { throw "Invalid $field for $family in $view" }
    }
    return $match[0]
}

function Get-Median($values) {
    $sorted = [double[]]$values
    [Array]::Sort($sorted)
    $middle = $sorted.Length -shr 1
    if ($sorted.Length % 2) { return $sorted[$middle] }
    return ($sorted[$middle-1] + $sorted[$middle]) / 2
}

function Get-Copies($meta) {
    foreach ($batch in $meta.batches) {
        foreach ($transform in $batch.transforms) { "$($batch.mesh)@$transform" }
    }
}

$machine = Get-Content "$RunDirectory/sparse-a/view.json" -Raw | ConvertFrom-Json
$issues = [Collections.Generic.List[string]]::new()
$counts = foreach ($view in $views) {
    $reference = Get-Content "$RunDirectory/$view-a/view.json" -Raw | ConvertFrom-Json
    $copies = @(Get-Copies $reference)
    foreach ($label in $view,"imported-$view") {
        $runs = @('a','b')
        if ($view -ne 'fog') { $runs += 1..$ExpectedRuns }
        foreach ($run in $runs) {
            $meta = Get-Content "$RunDirectory/$label-$run/view.json" -Raw | ConvertFrom-Json
            $actual = @(Get-Copies $meta)
            if ($meta.tier -ne 'High' -or $meta.render -ne '(2560, 1440)' -or
                $meta.cpu -ne $machine.cpu -or $meta.gpu -ne $machine.gpu -or $meta.engine -ne $machine.engine -or
                $meta.fov -ne $reference.fov -or (Compare-Object $copies $actual)) {
                throw "Mismatched hardware, camera settings or transforms in $label-$run"
            }
        }
    }
    foreach ($family in 'obstacle','scenery','control') {
        $before = Get-FamilyRow $baseline $view $family
        $after = Get-FamilyRow $results $view $family
        $control = Get-FamilyRow $results "imported-$view" $family
        if ($before.instances -ne $after.instances -or $control.instances -ne $after.instances) {
            throw "Population changed in $view for $family"
        }
        if ($family -eq 'control') {
            foreach ($key in 'triangles','visible_draws','shadow_triangles','shadow_draws') {
                if ($before.$key -ne $after.$key -or $before.$key -ne $control.$key) { throw "Control $key changed in $view" }
            }
            continue
        }
        foreach ($key in 'triangles','visible_draws','shadow_triangles','shadow_draws') {
            if ([long]$after.$key -gt [long]$before.$key) { $issues.Add("$family $view increased $key") }
        }
        [pscustomobject]@{view=$view; family=$family; original=[long]$before.triangles
            imported=[long]$control.triangles; candidate=[long]$after.triangles
            original_shadow=[long]$before.shadow_triangles; candidate_shadow=[long]$after.shadow_triangles}
    }
}
$original = ($counts | Measure-Object original -Sum).Sum
if ($original -ne 1152194) { throw 'Unexpected step 1 reference total' }
$candidate = ($counts | Measure-Object candidate -Sum).Sum
$limit = [math]::Floor($original * 0.70)
if ($candidate -gt $limit) { $issues.Add("Visible submissions exceed the 30% checkpoint by $($candidate - $limit)") }

# Compare distributions of warmed runs. Range separation prompts investigation,
# never a claim of statistical significance or an automatic deployment.
$n = $ExpectedRuns
if ($timings.Count -ne 4 * $n) { throw "Expected $n complete timing pairs per map" }
$performance = foreach ($view in 'sparse','crowded') {
    $before = @($timings | Where-Object view -eq "imported-$view")
    $after = @($timings | Where-Object view -eq $view)
    foreach ($pair in $before,$after) {
        if ($pair.Count -ne $n -or (Compare-Object (1..$n) ([int[]]$pair.run))) { throw "Incomplete pairs for $view" }
    }
    foreach ($metric in 'frame_ms_p50','frame_ms_p95','cpu_ms_p50','cpu_ms_p95','gpu_ms_p50','gpu_ms_p95',
            'draws_p50','draws_p95','first_map_ms','peak_video_bytes') {
        foreach ($row in ($before + $after)) {
            $value = [double]$row.$metric
            if (![double]::IsFinite($value) -or $value -le 0) { throw "Invalid $metric in $view" }
        }
        $upper = ($before | Measure-Object $metric -Maximum).Maximum
        $lower = ($after | Measure-Object $metric -Minimum).Minimum
        if ($lower -gt $upper -and $metric -match '^(cpu|gpu|frame)_') { $issues.Add("Repeat $view $metric") }
        [pscustomobject]@{view=$view; metric=$metric; imported_median=(Get-Median $before.$metric)
            candidate_median=(Get-Median $after.$metric); imported_max=$upper; candidate_min=$lower}
    }
}
$counts | Export-Csv "$RunDirectory/checkpoint.csv"
$performance | Export-Csv "$RunDirectory/performance.csv"
Write-Host "$original -> $candidate visible triangles ($([math]::Round(100*(1-$candidate/$original),2))% reduction)"
if ($issues.Count) {
    Write-Host "HOLD — $($issues -join ', ')"
    if ($RequireCheckpoint) { throw 'Geometry rollout checks failed' }
} else {
    Write-Host 'Ready for manual image, budget and lower-end hardware review. No automatic expansion.'
}
