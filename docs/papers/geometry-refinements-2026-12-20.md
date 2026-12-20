# Conifer overdraw, moving guards and thin scenery · 20 December 2026

This pass updates 211 index resources. It retains the full meshes, texture sets, zoom
thresholds and independent shadow budget. The [per-model counts](geometry-refinements-2026-12-20/levels.csv)
include five ground-cover models that stayed unchanged. Counts below use one copy per model.

| Group | Models | Previous middle | New middle | Previous far | New far |
|---|---:|---:|---:|---:|---:|
| Conifers | 3 | 22,074 | 20,970 | 21,821 | 17,933 |
| Guards | 189 | 2,943,904 | 2,068,370 | 2,848,742 | 1,119,150 |
| Protected obstacles | 7 | 78,749 | 71,747 | 78,749 | 60,619 |
| Protected scenery | 7 | 42,851 | 34,088 | 42,851 | 30,297 |
| Protected ground cover | 10 | 8,140 | 8,073 | 8,140 | 7,914 |

## Conifer coverage

The dense 192² seed 1 editor view at 1600 × 900 contained 84 eastern hemlocks, 85 subalpine
firs and 24 Engelmann spruces. All 141 measured batches matched the
[previous population](geometry-woodland-2026-12-20/candidate.csv) by model and count.
[Weighted submissions](geometry-refinements-2026-12-20/instances.csv) for all 234 trees
fell from 1,663,591 to 1,520,055 triangles, down 8.6%. Each batch uses its measured single
draw times the visible copy count to account for how Godot reports MultiMesh LODs.

The [additive probe](geometry-refinements-2026-12-20/overdraw.csv) counted card samples
before depth rejection at 160 and 50 projected pixels, with yaw −45°, 0° and +45° and
bend factors 0, +0.05 and −0.05. Each comparison kept the same orthographic projection and
bend on both sides. All 54 comparisons drew fewer samples.

| Species | Middle decrease | Far decrease |
|---|---:|---:|
| Eastern hemlock | 9.5% | 19.4% |
| Subalpine fir | 1.3% | 6.7% |
| Engelmann spruce | 7.3% | 14.7% |
| Combined samples | 6.4% | 14.0% |

These measurements isolate geometry and potential fragment work. They do not establish an
FPS change or replace the [game and editor timing checks](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family).

## Cuts retained after review

The guard pass reduced middle and far triangle totals by 29.7% and 60.7%. The beholder
and bone dragon gained 364 and 112 middle triangles respectively while both far meshes
became smaller. The imp and bone dragon needed additional front outline locks in the live
camera. The imp now uses 13,522 and 12,170 triangles, the bone dragon 22,446 and 21,126.

The first shoreline candidates passed silhouette checks but showed triangular patches of
bank material across the water. Pinning texture seams and rejecting large new UV spans
kept the pond and mire clear. Creosote waits until the far switch. Dune rose retains its
middle mesh through the far switch. Horsetail, iron nodules, sea thrift, soft rush and wood
chips retain full geometry with adaptive sampling.

## Verification

Run the [catalog checks](../technical/geometry.md#regenerate-the-catalog-buffers) with
`-RefinementSample`, `-InteractiveSample` and `-CatalogSample` separately. On the RX 7900 XT
the refinement set passed [162 camera comparisons](geometry-refinements-2026-12-20/pilots.csv)
at 1080p and 1440p, [36 switch pairs](geometry-refinements-2026-12-20/switches.csv),
[1,296 zoom steps](geometry-refinements-2026-12-20/transitions.csv) and
[270 saved distance checks](geometry-refinements-2026-12-20/quality.csv). Both directions
of the 1024 / 512 / 256 px sampling changes matched the selected geometry levels.
The other two sets passed separately. The reference draw copies the live winter and
grounding flags so snow coverage matches across the comparison.

Full and light fingerprints and shadow indices passed for all five affected families
in the game, map editor and 2D harness. Fourteen smoke scenarios covered nature, materials,
the grove, quarry, shores, fog and scenery. The camera checks sample representative models.
The offline generator checks every changed guard and protected mesh.
