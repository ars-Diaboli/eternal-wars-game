# Geometry optimization plan

**[The pilot meets the triangle checkpoint](../papers/geometry-outlines-2026-12-20.md).
Both game profiles pass.** Track [editor painting](development.md#editor-timing) separately (ADR-713).
The three fixed views total 805,317 visible triangles, a
30.11% reduction. [Decorative cover](../papers/geometry-cover-2026-12-19.md) is scored separately.
Require passing performance checks on representative hardware before expansion. Keep the
[authoring targets](geometry.md#authoring-limits), [priority order](geometry.md#optimization-priorities)
and current automated intake caps. The [target review](../papers/geometry-targets-2026-12-19.md)
and [per-model comparison](../papers/geometry-targets-2026-12-19.csv) provide the starting measurements.
See the [obstacle and scenery results](../papers/geometry-catalog-2026-12-20.md) for the expanded catalog.

## How to judge progress

- **First checkpoint.** Aim for at least 30% fewer visible-pass triangle submissions across
  the two pilot families in matched, representative 1440p travel views. Report each family
  separately as well. The nominal catalog model suggests 36–38% from LOD selection.
- **Combined stretch goal.** Keep 50–70% for these families after all applicable improvements.
  Review what remains if gains level off. Preserve readability and frame stability ahead of the
  percentage. Quieter shadows, less overdraw and fewer draws have separate measures.
- **Measure like for like.** Sum actual submissions for the same families across the same
  predetermined views, then divide the reduction by the baseline sum. Include unchanged objects
  in both runs. Benchmark all other passes separately and compare complete frames. Never add
  percentage savings from different experiments or use the catalog sum as a frame budget.

## Step 1 · Establish the comparison set

The [frozen measurements and protocol](../papers/geometry-grove-2026-12-19.md) cover the nine pilots
and two readability controls. Reproduce them from the repository root with the game and editor
assets linked and imported. Use a fresh output directory and leave the machine idle during timing.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Out .shots/geometry-before
```

Use the three High 1440p grove views in `families.csv` for the first checkpoint. Sum the
`triangles` column for `obstacle` and `scenery`, including unchanged models, once per view.
The baseline totals 1,152,194. A 30% reduction requires at most 806,535 across these views.
Keep the other views, controls, shadow counts and inferred depth counts separate.

1. Preserve the current models, imports, settings, hardware, engine version, placements and seeds.
   Record the actual 3D render size. Use 2560 × 1440 High as the art reference, 1920 × 1080 High
   for the game default, and Low for reduced resolution and light textures. Check Medium for
   texture differences at native resolution. Leave the intake reference and legacy allowances intact.
2. Use Pine Gate, Spruce Bowl and Stormfall for dense vegetation, Tumble Snare for thin detail,
   Sootthorn Brake and Heather Court for medium landmarks, and a large rock for opaque surfaces.
   Keep Scarlet Hollow at full detail at its nominal 183 px as a control. Include Rust Window
   to test an asset with no imported LOD. Add a visible chest and guard as readability controls.
3. Reproduce the [six baseline views](../papers/geometry-targets-2026-12-19.md#whole-scene-checks).
   Add a fixed grove with groups of near and far copies straddling a region boundary. Include a
   sparse view, a crowded view and one with partial fog. Verify the intended models are visible.
   Lock these views before choosing settings.
4. Use the [isolated probe](geometry.md#measure-imported-levels) for selected indices.
   In a frame capture, identify the pilot draws by mesh and material, count indices divided by
   three times drawn instances for triangle lists, and separate color, depth and shadow passes.
   Record draws, CPU and GPU time, frame-time percentiles, memory and first-load cost without
   readbacks. The [scene probe](geometry.md#check-an-actual-scene) locates source geometry only.

**Exit check.** Repeat the baseline until the same scene contents and camera produce stable
counts. Record the spread in timings. Defer performance claims for any view without attributable
submitted counts.

## Step 2 · Screen-space adaptive LOD — critical

The [implementation](geometry.md#map-pilot-levels) and [measured comparison](../papers/geometry-lod-2026-12-19.md)
cover the game and editor. Run the following from the root to compare with Godot's automatic levels
on the same source meshes and build. Use the frozen step 1 numbers to measure cumulative savings
after a source replacement. The additional control launches apply to the three scoring views.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Out .shots/geometry-paired -CompareImported
```

The [pilot probe](../../tools/geometry-pilots.gd) compares simultaneous full and adaptive draws
on transparent backgrounds. Check all 162 combinations of model, resolution, yaw and zoom.
Use `./tools/geometry-baseline.ps1 -Godot $env:GODOT -CatalogSample -Out .shots/catalog-sample` for
five additional obstacles and four scenery meshes. This also covers a retained silhouette and
surfaces that reduce only at the far switch. The original pilot keeps Scarlet Hollow as its control.
Use the following criteria when extending the pilot.

- Start with one visible copy of each pilot using its actual scale, rotation, materials and
  wind bounds. Compare Godot's imported levels with the [three target bands](geometry.md#lod-targets-for-future-models).
  Use the projected equivalent side in rendered pixels for a particular view. The three-yaw
  average serves authoring and catalog estimates.
- Try local LOD bias on the relevant scenery batches in `MapObjectsView.AddModel` and `AddArt`.
  Preserve the global viewport threshold and unrelated objects. Inspect actual surface indices
  after import. A bias adjusts switching behavior without guaranteeing exact ratios or pixel
  thresholds. Use authored levels for assets with missing levels or unsafe jumps.
  [Godot mesh LOD](https://docs.godotengine.org/en/stable/tutorials/3d/mesh_lod.html)
- Start at 100%, 50%, 25%. Keep cheaper existing levels where they pass review. A 10,000-triangle
  example describes retention at each level, not a budget for every object. If a level still
  overshoots its travel goal, flag the mesh for a source pass in step 5.

**Exit check.** Keep full detail at close inspection, verify savings at travel and overview,
and document exceptions per mesh. Reject global settings that damage a different family.

## Step 3 · Spatial instancing — critical

The [grouping comparison](../papers/geometry-regions-2026-12-19.md) uses the same grove with
both imported and adaptive levels. From a debug build, run the four configurations together.
Choose a fresh output directory for each experiment.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Out .shots/regions -CompareRegions 16 -Runs 4
```

Use `-SplitMeshes obstacle_spruce_bowl` to isolate the tree split, or `-CompareRegions 8
-SplitMeshes obstacle_rust_window` to inspect the remaining full-detail pair. The runner compares
both controls to frozen per-surface submissions, verifies transforms across the configurations
and checks the expected group for each copy. Review the frames before accepting a new grid.

- Use the existing [region batches](../../src/Godot/EternalWars.Godot.Shared/Map/RegionBatches.cs)
  and [fitted bounds](../../src/Godot/EternalWars.Godot.Shared/Map/CellBatch.cs) as the control.
  Godot selects one LOD for a MultiMesh from the nearest point of its bounds.
  [Godot MultiMesh behavior](https://docs.godotengine.org/en/stable/tutorials/3d/mesh_lod.html#using-mesh-lod-with-multimesh-and-particles)
- Test the current 32 × 32 tile regions against 16 × 16 for the pilot families. Try 8 × 8 only
  where large groups still force nearby detail onto distant copies. Compare four cases on identical
  placements — original, LOD change alone, smaller groups alone and both together.
- Retain tight bounds after removals, include maximum sway and mirrored scale, and preserve
  material, snow and fog separation. Exercise editor paint, undo, layer visibility and fog reveals.
  Keep ground cover on its existing 16 × 16 chunks for this experiment.

**Exit check.** Choose the coarsest grouping that meets the visual and performance checks. Reject
extra draws, uploads or CPU work that erase GPU savings. Evaluate the first checkpoint here.

## Step 4 · LOD hysteresis — high

The [transition checks](../papers/geometry-hysteresis-2026-12-19.md) exercise the
[overlap rules](geometry.md#lod-targets-for-future-models) on eight meshes. Run the paired
command in step 2. Compare `pilots/transitions.csv` with the expected triangle counts and
inspect the before/after images alongside `pilots/switches.csv`.

**Exit check.** Verify first appearance, slow crossings in both directions, repeated reversals,
large jumps, changing render sizes, rotation and the top-down editor projection. Reject rapid
switching and visible popping. A switch that changes the silhouette too much needs a better mesh.

## Step 5 · Normal-map baking and source reduction — high

The [large boulder](geometry.md#boulder-bake) is the first source replacement. Repeat the
isolated bake comparison and live paired checks before expanding beyond this mesh.

Start with opaque rock facets, bark grooves and carved relief on landmarks that still miss their
travel target. Keep the original with the [simplification workflow](development.md#model-simplification).
Bake fine surface relief into [normal maps](https://docs.godotengine.org/en/stable/tutorials/3d/standard_material_3d.html#normal-map).
Preserve outlines, openings, root contact, cutout leaves, UV seams, vertex colors, tangents and wind
weights. Compare grazing light and snow at both texture sizes. Reimport one pilot before expanding.
Accept only if the selected level also gets cheaper and the new maps fit the texture budget.

## Step 6 · Shadow LOD — high

Run the [shadow experiment](../../tools/geometry-shadows.gd) separately. It compares normal
casting, disabled casting and a shadow-only copy with shared transforms. It leaves the game and
editor unchanged. Review the crops and compare warmed timings within the same build.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Out .shots/geometry-shadows -CompareShadows -Runs 3
```

Measure shadow draws and GPU time first. Skip ground cover, which already disables casting.
[ArrayMesh.shadow_mesh](https://docs.godotengine.org/en/stable/classes/class_arraymesh.html#class-arraymesh-property-shadow-mesh)
requires matching vertex positions for every level. Use it for compatible vertex sharing.
For a genuinely coarser silhouette, test a separate
[shadow-only caster](https://docs.godotengine.org/en/stable/classes/class_geometryinstance3d.html#enum-geometryinstance3d-shadowcastingsetting)
on a large opaque rock and disable casting on its visible counterpart. Check low sun, cascade
edges, fog and contact shadows. Reject double casting, detached shadows or extra cost.

## Step 7 · Density scaling — high

The [cover selector](geometry.md#decorative-density) applies to decorative grass, bramble runners
and daisies. Run the paired probe in a fresh directory. Compare the same camera in each
`full-*` and `thin-*` folder, including the 16 pan frames. The original fixture stays unchanged.

```powershell
./tools/geometry-density.ps1 -Godot $env:GODOT -Out .shots/cover-density -Runs 4
```

Measure decorative ground cover separately from the obstacle and scenery goal. Each timing pair
uses the same process, camera and instance buffers. Alternate which mode runs first. Keep the
existing grass and clutter visibility cutoffs in
[GroundClutterView](../../src/Godot/EternalWars.Godot.Shared/Map/GroundClutterView.cs) as controls.
Restrict size-based culling below 3 px to purely decorative objects. Preserve gameplay generation,
picking, routes and blocking silhouettes. Compare instance counts and pan footage for abrupt losses
or shimmering.

## Step 8 · Overdraw optimization — high

Keep the original Spruce Bowl cards. To [repeat the comparison](../papers/geometry-cover-2026-12-19.md#spruce-bowl),
stage a temporary copy with NumPy and Pillow. Use fresh directories and run separately from other
GPU tests. Compare the live grove, the isolated layer counts and the opaque control.

```powershell
python tools/geometry-canopy.py .shots/spruce-cards
if ($LASTEXITCODE) { throw 'Card staging failed' }
./tools/geometry-canopy.ps1 -Stage .shots/spruce-cards -Godot $env:GODOT -Out .shots/spruce-comparison -Runs 3
```

Use a GPU capture to identify overlapping foliage cards and expensive cutout passes.
Trim empty card edges and overlap on one canopy. Compare opaque and cutout cost, fragment work,
and canopy coverage in still air and wind. Keep additional triangles only if the
[fill-rate tradeoff](https://docs.godotengine.org/en/stable/tutorials/performance/optimizing_3d_performance.html)
improves the measured frame and the image holds up.

## Step 9 · Mesh optimization — medium

The [outline-aware comparison](../papers/geometry-outlines-2026-12-20.md) selects 14 reduced
index buffers on five meshes for reordering. [Regenerate the pilot buffers](geometry.md#regenerate-the-pilot-buffers)
to compare the original order with the selective order. Add `-Explore` in a fresh directory
to measure the wider candidate. Keep full-detail vertices and cutout geometry unchanged.

Inspect the final imported buffers. Where there is opportunity, weld vertices with identical
attributes, remove degenerate faces, optimize index locality, test opaque overdraw ordering,
then reorder vertex fetches consistently across LODs. Follow the
[meshoptimizer pipeline](https://meshoptimizer.org/#core-pipeline). Preserve hard edges, mirrored
winding, UVs and material boundaries. Compare final buffer sizes, vertex work and timings. Drop
redundant processing if import already delivers the result.

## Step 10 · Verify and roll out by family

Apply these checks after each pilot and again after combining successful changes.

Run on an idle machine with a fresh output directory. The combined run checks the two
capture passes and alternates the current pilot with imported LODs and full ground cover.
It writes `checkpoint.csv` against step 1 and `performance.csv` against the live control.
For a blocking check, rerun the report with `-RequireCheckpoint` on the same directory.
Use `-ExpectedRuns` on the report if changing the default three timing pairs per map.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Combined -Out .shots/combined
./tools/geometry-rollout.ps1 -RunDirectory .shots/combined -RequireCheckpoint
```

Changing the reviewed mask measurements, losing a timing pair or changing control costs
invalidates the comparison. Investigate higher per-family costs and non-overlapping
slower timing ranges. A pass permits manual review only. The tool never enables assets.

For a matched graphics comparison use `-ComparePresets` on each adapter. This keeps the crowded
grove, camera and 2560 × 1440 output fixed. The native High and Medium renders and the 1920 × 1080
Low render each get an untimed capture followed by three 240-frame samples in rotating order.
Check actual sizes in `timings.csv` and compare the tier captures with `families.csv`. Keep the
Low observations separate from the High geometry score. Verify the adapter in each log.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -GpuIndex 0 -ComparePresets -Out .shots/geometry-presets
```

For the [large maps](development.md#editor-timing), use the same seed 1 `ffa-8` files in both apps.
Run the normal map and `-Dense` separately. Use fresh `-Out` directories,
one warm-up if caches are cold, then `-Runs 3` or more. Retain every report including budget misses.
Use both [game profiles](development.md#game-timing) at normal sight (ADR-705). Keep the fully
revealed stress case separate. Check both supported editor tiers on the RX 7900 XT against the
[editor budgets](development.md#editor-timing). Low-end hardware is outside editor support.
Repeat with the [imported geometry control](development.md#editor-timing) before attributing a
difference to the pilot. Use the real-time probes for frame rates and the recorded smoke scenarios
for images and resource counts.

```powershell
# Replace the adapter indices with those reported by Godot on the test host.
dotnet build EternalWars.sln -t:Rebuild -p:Optimize=true
foreach ($kind in 'normal','dense') {
    $map = @{ Dense = $kind -eq 'dense'; Runs = 3; NoBuild = $true }
    foreach ($zoom in 7,15,28) {
        ./tools/perf-game.ps1 @map -Profile Zen4Low -GpuIndex 1 -Zoom $zoom -Out ".perf/zen4-$kind-$zoom"
    }
    ./tools/perf-game.ps1 @map -Profile Rx7900XtHigh -GpuIndex 0 -Out ".perf/rx-$kind"
    foreach ($side in 1024,256) {
        ./tools/perf-editor.ps1 @map -Profile Rx7900Xt -LodRollout -GpuIndex 0 -ModelTextures $side -Out ".perf/editor-$side-$kind"
    }
}
```

1. **Image.** Compare identical cameras at 6, 16 and 40 m and yaw −45°, 0° and +45°. Freeze motion
   for silhouette masks, then inspect animation in motion. Compare opaque contour displacement in
   both directions against the [quality targets](geometry.md#model-quality-targets). Check canopy gaps,
   thin tips, wind extremes, mirrored variants, winter materials, shadow edges and transitions.
   Preserve reward recognition, paths and entry tiles. Reject regressions even if counts improve.
2. **Content.** Check full and light geometry, material slots, UVs, winding, pivots, collision and
   pack membership. Reimport changed assets sequentially. Run the existing intake checks and
   compare the loaded levels. Keep generator outputs and map pins stable.
3. **Play.** Inspect `game-nature`, `editor-nature`, `game-scenery-models`, `game-material-grove`,
   `game-material-quarry`, their light variants where available, `editor-shores` and `game-fog-sites`.
   Use explicit 1440p and 1080p captures alongside the fixed-size [smoke tests](development.md#godot-smoke-tests).
4. **Performance.** Compare at least three warmed runs of the same normal and dense maps, seed,
   graphics settings and hardware. Include a lower-end device before general rollout. Keep first-run
   shader costs separate. Check median and p95 CPU/GPU timings, draw calls, triangle counts per pass,
   memory, loading and the [game](development.md#game-timing), [editor](development.md#editor-timing)
   and [scene budgets](development.md#town-scene-budget). Repeat ambiguous results. Reject any
   reproducible frame-time regression beyond baseline variation or a new budget failure.
5. **Release decision.** Record baseline, candidate, images, measurements and exceptions per family.
   Revert failing changes independently. See the [obstacle and scenery results](../papers/geometry-catalog-2026-12-20.md)
   and [woodland and pickup results](../papers/geometry-woodland-2026-12-20.md).
   See the [interactive and ground-cover checks](../papers/geometry-interactive-2026-12-20.md)
   for map creatures, artifacts, buildings and the baked cover pack. Assess procedural shapes separately.
   Keep the dated intake allowances unchanged.

## Editor opening population capture

Compare the editor's visible object instances while a large map is opening and after deferred
construction settles (ADR-670). Use the same 256 × 256, two-level map as the editor timing check and a fresh
output directory. Run `perf-editor.ps1` first if the generated map is missing:

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -Out .shots/editor-opening -CompareOpening -OpeningMap .perf/generated-256-seed1-v40.ewmap.json
```

The capture records the first non-empty sample among frames 24, 60 and 120, then checks that the
visible mesh/transform population matches at frames 560 and 600. If the last two samples differ,
increase `-OpeningSettleFrame` (for example, to 1200) rather than treating an incomplete build as
settled. Inspect the saved PNGs from both the opening and settled frames. This is a population
comparison, not a frame-time, triangle-submission or texture-residency measurement.

## Step 11 · Texture resolution by mesh LOD

**Implemented for the adventure map model catalog (ADR-673, ADR-713, ADR-720, ADR-721).** New models follow the
[family rollout checks](#step-10--verify-and-roll-out-by-family).
The [batch selector](geometry.md#map-pilot-levels) sets the native mesh bias and each batch's
texture limit from the same projected size and hysteresis state. The saved scenery distance
setting is independent of the graphics preset. Guards and artifacts use the same sampling function as scenery.
An opaque building atlas that already fits the smallest cap keeps its original material. Vertex-coloured
ground cover has no model textures to sample.

| Mesh level | Maximum texture side | First eligible mip of a 1024 px source |
| --- | ---: | ---: |
| LOD0 | 1024 px | 0 |
| LOD1 | 512 px | 1 |
| LOD2 | 256 px | 2 |

The full or light model set still bounds the source (ADR-552). For each albedo, normal
and roughness map, use the first eligible mip only if native filtering would fetch finer
detail. Smaller sources and coarser native samples retain their own resolution. All levels
remain resident. No extra texture copies are required.

The pilot pass in `geometry-baseline.ps1` checks the saved High, Medium and Low distances
on the game viewport (`distance-*/quality.csv`), comparing actual submitted triangles and
the instance limit. `pilots/transitions.csv` checks both at the overlap boundaries.
`pilots/mips.csv` uses colour-coded mip chains on three simultaneous instances sharing one
material to distinguish the sampled mip from the requested limit. See the
[mip checks](../papers/geometry-followup-2026-12-20.md) and
[cutout coverage comparison](../papers/geometry-outlines-2026-12-20.md).

Repeat the [mixed batch and residency comparison](../papers/geometry-residency-2026-12-20.md)
on an idle machine with a fresh output directory. Select another adapter with `-GpuIndex`.

```powershell
./tools/geometry-baseline.ps1 -Godot $env:GODOT -CompareResidency -Out .shots/texture-study
```

In `residency/`, inspect the native and capped pairs at 6, 16 and 40 m alongside
`sampling.csv`. Review the shared materials in `mixed.png` and `winter.png`. A distant
copy must never blur a nearby one. Compare the compressed sizes in `textures.csv` with
the renderer counters in `frames.csv` and `summary.csv`. The two sampling modes keep
the same textures. The two upload modes compare a resident copy with synchronous
replacement from cached files. Never infer residency savings from a sampled mip.

Before expansion, repeat the frozen comparisons and check normal strength, roughness
sparkle, atlas padding, winter variants and moving shadow cutouts at both switches.
Review item and entrance recognition before extending to interactables.
Before adopting streaming, test rapid zoom reversals, pans, minimap jumps, fog reveals
and level switches in play with cold and warm caches. Record time to sharp detail,
upload spikes, peak and settled VRAM, p95 and p99 frame time and eviction churn.
Require a measured benefit and no visible blur, shimmer, delayed detail or new budget failure.
