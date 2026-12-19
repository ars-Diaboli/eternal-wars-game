# Geometry target review · 19 December 2026

**Keep the three proposed detail levels. Treat 50–70% fewer submitted triangles as a stretch
goal for the combined work.** For nature obstacles and scenery together, the nominal levels
suggest **36–38%** at 1440p travel zoom. The result depends on zoom direction. We have measured
the current renderer. The reductions below are estimates for planning.

[Targets](../technical/geometry.md) · [Implementation plan](../technical/geometry-plan.md) · [All 1,334 playable meshes](geometry-targets-2026-12-19.csv)

## Measured baseline

Two Godot 4.8 .NET Forward+ runs on a Radeon RX 7900 XT each measured every playable mesh at
one resolution. Both finished with zero probe failures. Each mesh contributes one isolated copy
at 16 m. Counts exclude scene repetition, occlusion, shadows and extra passes.

| Group | Meshes | Travel at 1080p | Travel at 1440p | Below 2 px² at 1440p | Dense at 1440p |
|---|---:|---:|---:|---:|---:|
| Nature obstacles | 355 | 3,630,765 | 3,634,495 | 2,553,974 | 64 |
| Scenery and landmarks | 231 | 1,532,893 | 1,552,189 | 672,289 | 0 |
| **First two families** | **586** | **5,163,658** | **5,186,684** | **3,226,263** | **64** |
| All non-interactables, including those two | 858 | 5,748,767 | 5,786,422 | 3,647,694 | 217 |
| All interactables | 476 | 2,034,821 | 2,376,675 | 1,817,670 | 254 |
| **Whole catalog** | **1,334** | **7,783,588** | **8,163,097** | **5,465,364** | **471** |

At 1440p, 545 of the 586 pilot meshes draw at full detail. Pine Gate alone submits 30,316
triangles, including 21,005 below 2 px². It misses the 90% density flag despite leading both
families in absolute small-triangle count. Rank by both measures and by frequency in real views.

## What three levels can deliver

At 1440p the first appearance rule places 151 pilot meshes at LOD0, 410 at LOD1 and 25 at
LOD2. Of these, 21 sit in the upper overlap and 20 in the lower. Approaching from overview
produces 130, 411 and 45 respectively. The same 1440p thresholds applied to the smaller objects
in a 1080p view change the first selection for 179 of 586 meshes.

| Modeled reduction per step | Zooming out | Zooming in |
|---|---:|---:|
| 40% | 28.7% | 30.6% |
| 50% | 35.9% | 38.1% |
| 60% | 42.9% | 45.5% |

With 50% steps, obstacles alone project to 42.5–44.7% savings and scenery to 20.5–22.7%.
At first appearance 111 of the 231 scenery meshes exceed 150 px. Their full-detail silhouettes
limit savings from switching levels. The target for a dense forest can differ considerably from
the catalog average. No frame-rate change follows directly from this arithmetic.

For each mesh, start with the LOD0 triangle count multiplied by the fraction retained per step
raised to the proposed level. Keep at least the sum of the coarsest available surface counts
and at most the current travel submission. Sum these estimates, then divide the difference from
current submissions by that same baseline. This assumes intermediate counts are attainable.
Actual index buffers come in discrete steps and nearby copies can share a more detailed level.
The model excludes new source meshes, new culling, changes in population and shadow passes.

## Are the targets reasonable?

| Target | Assessment and action |
|---|---|
| Shared 1440p art reference | **Keep.** Compare both roles together. Also check the 1080p game window and Low at 75% render scale. The 1080p High run isolates resolution and does not simulate Low materials or shadows. |
| Size bands and hard limits | **Keep intake unchanged.** Moving scenery caps to the larger reference would raise 612 caps and make 221 existing overages pass without editing the geometry. Leave the 799 current overages and the dated allowances visible. |
| Travel counts and role detail | **Use as guidance.** Of 586 pilot meshes, 423 exceed the 1440p travel targets today and 339 still would on the nominal outward path. The 1.5–2× interactive allowance applies at matched size and level. Reduce surrounding noise or use finish detail where the cap binds. Judge recognition from the camera. |
| Three levels and 40–60% steps | **Reasonable starting point.** Halving twice yields 25%. A 50% step has precedent in [Epic's prop presets](https://dev.epicgames.com/documentation/en-us/unreal-engine/static-mesh-automatic-lod-generation-in-unreal-engine). Preserve cheaper existing far levels. Rust Window, Sandstone Wave and Granite Erratic lack simpler imported surfaces. Ram also cannot reach its nominal count with current indices alone. |
| 150–160 and 45–50 px switching bands | **Trial both directions.** The gaps guard against repeated switches. They cannot hide a large silhouette change. Test the 41 pilot meshes in either overlap while panning and rotating. [Godot visibility margins](https://docs.godotengine.org/en/stable/tutorials/3d/visibility_ranges.html) use world distance. |
| Decorative culling below 3 px | **Conservative.** No nominal travel mesh falls below 3 px. Expect gains only for smaller placements, distant views or lower resolution. Never hide blockers or information. |
| Triangle coverage and density | **Diagnostic.** At 1440p, 62.2% of pilot triangles fall below 2 px². At the lower edge of the 12–20 px band, even a solid 12 × 12 px face has space for only 72 disjoint 2 px² triangles against a 128 target. Overlap, backs and narrow tips make a universal minimum misleading. |
| ≤1 px travel and ≤2 px close, no visible popping | **Use as review gates.** Compare matched opaque contours at 16 and 6 m. Inspect thin branches, holes, animated edges and zoom transitions separately. A baseline alone cannot prove equivalence. |
| 1–2 materials per prop | **Good default.** 545 of 586 pilot meshes use one or two source material slots. The remaining 41 use three, including Pine Gate and Spruce Bowl. Preserve necessary opaque, cutout and wind separation. Count actual draws after material overrides. |

## Whole-scene checks

Six additional native 2560 × 1440 captures used seed 42, High and the [frame probe](../technical/geometry.md#check-an-actual-scene).
The game and editor logs were clean. The editor displayed the fixtures' existing map setup warnings.
These totals include every role present. The first pair count projected source triangles before
occlusion or vertex motion. The renderer columns include its own LOD selection and other passes.

| Fixture and frame | In view at LOD0 | Below 2 px² | Renderer primitives | Draws |
|---|---:|---:|---:|---:|
| Game nature close 42 | 265,207 | 72,420 | 652,253 | 445 |
| Game nature travel 28 | 433,765 | 254,052 | 513,173 | 379 |
| Game nature overview 60 | 455,352 | 357,937 | 473,473 | 352 |
| Game scenery models 28 | 148,666 | 78,853 | 326,892 | 279 |
| Editor nature 12 | 1,434,787 | 962,758 | 742,821 | 602 |
| Editor shores 10 | 1,309,458 | 1,208,171 | 1,053,111 | 534 |

Use the nature command as written. For scenery models, enter at frame 3. Editor nature has no
input. For editor shores use `4:wheel:down,4,1088,592`. Fog obscures much of the game map.
Include a known grove with the pilot models visible before judging any change.

## Reproducing the catalog comparison

1. Run the [source audit](../technical/geometry.md#check-generation). Preserve its source CSV
   and the [dated intake inventory](geometry-2026-12-19.csv). All source rows and placements in
   this review matched the inventory for the playable set.
2. In two scratch copies of the input CSV set only `width,height` to `1920,1080` and `2560,1440`
   respectively for every row. Run the [imported probe](../technical/geometry.md#measure-imported-levels)
   separately on both files. Join the measured columns by model, excluding bake inputs. The results
   at each mesh's intake resolution matched the dated measurements.
3. Keep the original cap and intake height. For the estimated equivalent side multiply the source
   three-yaw `side_px` by 1440 divided by its original height. The source rounds to 0.01 px. Use the
   original geometry for any boundary closer than that. Choose the 1440p travel goal from the
   authoring bands. Count distinct material indices used by the source mesh's GLB primitives.
4. In the [comparison CSV](geometry-targets-2026-12-19.csv), `travel_*`, `close_1440`, `far_1440`
   and `under_2_*` come from the renderer probe. `lod_out_1440` and `lod_in_1440` use the proposed
   bands. The two `estimate_*` columns use 50% steps and retain fractional counts for aggregation.
   Filter on `group` equal to `obstacle` or `scenery` for the first pilots. The CSV is evidence
   for planning and grants no intake exceptions.
