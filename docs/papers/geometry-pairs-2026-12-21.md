# Completing the single-reduction models, 21 December 2026

All 130 remaining models in the [catalog follow-up](map-detail-2026-12-21.md#geometry)
now have distinct near, middle and far triangle counts. The 1,327 catalog entries in
that survey include 1,322 with two cuts and five with texture changes only.

## Geometry

The [level counts](geometry-pairs-2026-12-21/levels.csv) use one copy per model.
The inputs come from the catalog, woodland, interactive, refinement and desert surveys,
taking the latest row per model. The same source vertices, original full geometry,
texture limits and switch distances apply on both sides of this comparison.

| Family | Models | Full | Previous middle | Middle | Previous far | Far |
|---|---:|---:|---:|---:|---:|---:|
| Artifacts | 2 | 22,480 | 11,240 | 11,240 | 11,240 | 5,618 |
| Ground cover | 36 | 29,299 | 28,428 | 27,555 | 26,727 | 25,639 |
| Dead trees | 6 | 33,801 | 32,595 | 32,331 | 29,919 | 31,848 |
| Obstacles | 42 | 464,900 | 400,424 | 360,214 | 286,133 | 271,660 |
| Pickups | 1 | 700 | 696 | 660 | 696 | 612 |
| Scenery | 19 | 120,025 | 111,264 | 87,812 | 55,335 | 55,311 |
| Shrubs | 2 | 5,880 | 5,827 | 5,803 | 5,827 | 5,686 |
| Sites | 2 | 3,216 | 3,216 | 3,138 | 3,130 | 2,834 |
| Trees | 20 | 125,240 | 118,392 | 120,265 | 118,392 | 116,272 |
| Total | 130 | 805,541 | 712,082 | 649,018 | 537,399 | 515,480 |

Middle geometry falls by 63,064 triangles (8.9%) and far geometry by 21,919 (4.1%).
Individual tradeoffs include 37 heavier middle meshes and 23 heavier far meshes.
Thin dead branches were particularly sensitive to silhouette loss. Burr fragments
allow only a small reduction from 900 to 898 to 894 triangles. The additional index
buffers increase the compressed resources from 4,135,110 to 8,992,591 bytes.
Actual frame cost depends on placements, zoom and GPU. This pass did not retime dense play.

Five other ground covers had no geometry reduction to begin with. Retrying the
archived exports for horsetail, iron nodules, sea thrift, soft rush and wood chips
produced no acceptable pair. They retain full geometry and adaptive texture sampling.

## Verification

The offline nine-view masks missed fine edges on 47 models. After protecting the
affected triangles, all [780 rendered comparisons](geometry-pairs-2026-12-21/coverage.csv)
passed on a Radeon RX 7900 XT with Godot 4.8 .NET. The probe draws adjacent packed
levels with imported materials at −45°, 0° and 45°, with 26.5° camera tilt. The
160 px comparisons had no silhouette errors beyond two pixels. The 50 px comparisons
had none beyond one. These isolated views test geometry at fixed screen sizes.
The game and editor smoke scenes exercise the normal camera and material paths.

After sequential imports, Game, MapEditor and Harness2D each verified 1,111 meshes
in the affected families, including full and light imports and matching shadow
indices. A fresh reduction reproduced the index files for all 130 models byte for byte.

Inspected the game and editor views of vegetation, deadwood, scenery, pickups,
grove and quarry at the fixture camera positions and after zooming. Checked gaps
in crowns, trunks against mixed terrain, building edges, crystal facets and silhouettes
near the hero. All ten smoke cases passed with no engine warnings or errors. Some
editor fixtures show map validation messages about player starts and armies.

## Reproduction

Use the [catalog build](../technical/geometry.md#map-pilot-levels) with an empty
scratch directory. The regular reducer reads the checked-in recipe. To restrict
the run to these 130 meshes, pass the comma-separated model stems for each family
to both export and pack. Use one directory for all exports and run the reducer once.

```powershell
$rows = (Resolve-Path docs/papers/geometry-pairs-2026-12-21/levels.csv).Path
$sets = Import-Csv $rows | Group-Object family
$app = 'src/Apps/EternalWars.Game'
$dir = (New-Item -ItemType Directory ".shots/pairs-$(Get-Date -Format yyyyMMdd-HHmmss)").FullName
foreach ($action in 'export','pack') {
    foreach ($set in $sets) {
        & $env:GODOT --headless --path $app --script "$PWD/tools/geometry-index.gd" -- $action $dir $set.Name ($set.Group.model -join ',')
        if ($LASTEXITCODE) { throw "$action failed for $($set.Name)" }
    }
    if ($action -eq 'export') {
        python -B tools/geometry-catalog.py $dir --library $env:MESHOPTIMIZER
        if ($LASTEXITCODE) { throw 'Reduction failed' }
    }
}
$review = (New-Item -ItemType Directory "$dir/review").FullName
& $env:GODOT --path $app --script "$PWD/tools/geometry-pairs.gd" --disable-vsync --audio-driver Dummy -- $dir $rows $review
if ($LASTEXITCODE) { throw 'Check coverage.csv and misses.csv' }
```

For new static candidates, use `--complete-pairs` on their exports and repeat with
`--misses <review directory>/misses.csv` to protect failed pixel locations.
Review the saved pairs before keeping new coordinates in the recipe.
