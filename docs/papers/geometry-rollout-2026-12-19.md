# Combined nature and scenery verification · 19 December 2026

**Hold expansion.** Keep the current eight adaptive assets and the unchanged Scarlet Hollow
comparison. No new model gets a resource or an intake exception from this run. The two
families together missed the 30% checkpoint by **87,580** visible triangles. A lower-end
GPU run is still required.

## Fixed travel cameras

The [six scored rows](geometry-rollout-2026-12-19/checkpoint.csv) sum actual submissions
across sparse, crowded and partially revealed views at 2560 × 1440 High, seed 42. Each row
counts all copies, including those that stayed at full detail. Use the
[original measurements](geometry-grove-2026-12-19/families.csv) for the denominator.

| Family | Original | Current | Saved | Decision |
| --- | ---: | ---: | ---: | --- |
| Nature obstacles | 794,886 | 665,821 | 16.24% | Prioritize a new obstacle trial |
| Scenery | 357,308 | 228,294 | 36.11% | Keep the current selection |
| Combined | 1,152,194 | 894,115 | 22.40% | Limit is 806,535 |

[Visible draws](geometry-rollout-2026-12-19/families.csv) stayed at 72. Shadow submissions
fell from 2,304,388 to 1,788,230. The inferred depth pass, shadows, decorative ground cover,
chest and guard contribute nothing to the score. Both controls retained their costs.
The [surface breakdown](geometry-rollout-2026-12-19/batches.csv) puts Spruce Bowl
(175,794) and Pine Gate (151,613) first among remaining obstacle costs. Try the opaque
parts of one model at a time. Preserve the [tested canopy](geometry-cover-2026-12-19.md)
and check thin branches before accepting savings. Revert any failing asset independently
by restoring its previous resource and matching source pair if changed.

## Same-build comparison

Godot 4.8 .NET, Forward+, Ryzen 7 7700X, Radeon RX 7900 XT. The live control selects
imported LODs and full decorative cover. Both sides use the current 8,000-triangle
boulder source. Its live control contributes to a total of 1,119,434 visible triangles,
so timing measures only the differences switchable in this build. The original source
remains in the fixed comparison above. See [input hashes](geometry-rollout-2026-12-19/inputs.csv).

Three alternating pairs per map, each with 240 warmed frames. Values are medians of
run percentiles in milliseconds, control → pilot. [Raw runs](geometry-rollout-2026-12-19/timings.csv)
and [summary](geometry-rollout-2026-12-19/performance.csv) include first map and video memory.

| View | Frame p50 | Frame p95 | Render CPU p50 / p95 | GPU p50 / p95 |
| --- | --- | --- | --- | --- |
| Sparse | 3.459 → 3.438 | 3.664 → 3.664 | 0.500 / 0.666 → 0.510 / 0.727 | 3.306 / 3.504 → 3.286 / 3.450 |
| Crowded | 3.841 → 3.736 | 4.109 → 3.946 | 0.583 / 0.814 → 0.503 / 0.682 | 3.685 / 3.908 → 3.592 / 3.759 |

Sparse CPU ranges overlapped. Crowded p95 improved by 0.163 ms here. Draw counts
stayed at 445 and 482. Peak video memory grew by 723,616 bytes per map. Median time
to first map moved from 1,662 to 1,622 ms and 1,645 to 1,677 ms respectively.
These small scenes cannot establish the cost of loading or editing a large map.

## Visual and content checks

Both captures agreed on [reference poses and 3D counts](geometry-rollout-2026-12-19/references-a.csv).
Inspected the game and editor cameras, both travel resolutions, lower graphics tiers,
fog reveal, zoom, mirrored placement and undo. The hero, chest and guard stayed
distinct in the grove. All 1,152 runtime choices matched. All 162
[mask measurements](geometry-rock-2026-12-19/pilots.csv) and 32
[switch comparisons](geometry-rock-2026-12-19/switches.csv) matched the reviewed values.
Recheck the single far Tumble Snare pixel and near switches on Stormfall, Rust Window
and the rock before expanding. No new continuous wind or winter sweep was performed.

Intake checked 1,520 meshes, including 734 identical light copies. The 798 existing
allowances stayed fixed. Ground cover and texture checks passed. Original pack GLBs
and gltfpack were unavailable for source regeneration. No assets changed.

## Larger scenes

All 12 smoke scenarios passed, including map and town triangle, draw and memory limits.
The rapid town cycle logged CPU frame times over 16.7 ms even without recording.
Holding Haven open for 3,600 frames instead gave 2.5–3.2 ms across the last 100 budget
samples. Check town switching separately from steady rendering.

[Game and editor reports](geometry-rollout-2026-12-19/budgets.txt) use seed 1 on normal
256² and dense 192² two-level maps (False and True denote the dense flag). The game
met both budgets. The editor missed its 3 s open and 60 fps paint budgets on both maps.

| Map | Initial open | Warm open | Initial paint | Warm paint |
| --- | ---: | ---: | ---: | ---: |
| Normal | 11.925 s | 5.020 s | 46.4 fps | 49.1 fps |
| Dense | 7.316 s | 5.305 s | 50.1 fps | 50.5 fps |

Repeat with a matched editor control and profile object creation and paint updates before
assigning a cause. The paired grove timings apply only to the game. The editor repeats
used the same generated maps and profile. Other development work was active on this
machine. Run the [verification procedure](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family)
again on an idle system before any expansion.
