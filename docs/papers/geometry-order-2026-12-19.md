# Scenery mesh ordering · 19 December 2026

The pilot reorders **12 reduced index buffers on five meshes**. It keeps the original
triangles, orientations, material boundaries, vertex streams and LOD thresholds. There
is no runtime processing step. Estimated shadow vertex work falls by **8.17–11.46%**
across the authored reduced buffers, depending on cache size. The whole-scene GPU
timings show no reliable gain on the reference card.

| Model | Changed levels | Pass | Compressed size change |
|---|---|---|---:|
| Pine Gate | 1 and 2, ground | Shadow | +127 B |
| Rust Window | 1 and 2 | Shadow | +10,682 B |
| Spruce Bowl | 1 and 2, ground | Shadow | −133 B |
| Stormfall | 1 and 2, ground | Shadow | −245 B |
| Large boulder | 1 and 2 | Main and shadow | +1,336 B |

Tumble Snare, Heather Court and Sootthorn Brake retain their original buffers.
Scarlet Hollow is the importer-only control. The eight [installed resources](geometry-order-2026-12-19/sizes.csv)
grow from 1,405,847 to 1,417,614 bytes (+0.84%). The GLBs and uncompressed vertex
and index byte counts stay unchanged. The [fixed triangle checkpoint](geometry-rock-2026-12-19.md)
therefore remains at **22.40%** saved.

## What the importer left

The [audit](../../tools/geometry-buffers.gd) reads Godot's packed position, normal/tangent
and attribute streams with their individual strides. It checks full and light imports
against the reviewed signatures, including the separate shadow geometry. The game,
editor and a fresh regeneration produced identical exported streams for all nine meshes.

The [80 surface and level records](geometry-order-2026-12-19/locality.csv) include both
passes and the control. Vertex counts repeat across levels sharing one buffer. No exact
zero-area triangles remained. Across the eight authored models, 8,839 main-pass records
were byte-identical to another record on the same surface. Heather Court accounted for
4,442 and Sootthorn Brake for 4,279. Welding all matches would retire 176,852 bytes.
Do not merge positions across UVs, hard edges, colours, tangents or materials.

Two experiments remain offline. The `compact` columns simulate welding followed by
cache ordering. The `remapped_fetch_bytes` column tests a single first-use vertex order
across levels, coarsest first, verifying every referenced attribute byte. Estimated
fetch traffic fell 20.78% for reduced main buffers and 26.95% for reduced shadow buffers.
It rose 0.22% and 0.41% respectively at full detail. Deploying either experiment requires
changing the shared full-detail vertex streams and every referencing level. Measure
loading, memory and rendered cost before taking that step.

## Why these buffers

The [ordering tool](../../tools/geometry-order.py) compares the original, cache-optimized
and cache-then-overdraw orders for each opaque reduced draw. A candidate may not increase
estimated fetch bytes or either cache count. Allow 0.25% variation in estimated overdraw.
Prefer opaque ordering when it cuts overdraw by more than 1% and stays within 1% of the
best eligible 16-entry cache result. Leave cutout cards and LOD0 alone.

The wide trial accepts a cache reduction over 1% or a qualifying overdraw improvement.
It changes 34 buffers and adds 48,357 compressed bytes. The selected trial additionally
requires at least 5% fewer transforms with a 16-entry FIFO cache and 2% with a 32-entry
cache. It retains 88% of the wider trial's modeled 16-entry shadow saving at about a
quarter of its storage increase. Rust Window has the largest individual saving. Its
first shadow level goes from 12,867 to 7,515 estimated transforms in the 16-entry model.

| Estimated vertex transforms | Original | Wide | Selected | Selected saving |
|---|---:|---:|---:|---:|
| Main, FIFO 16 | 308,298 | 303,454 | 307,927 | 0.12% |
| Main, FIFO 32 | 305,847 | 302,569 | 305,669 | 0.06% |
| Shadow, FIFO 16 | 159,580 | 138,777 | 141,287 | 11.46% |
| Shadow, FIFO 32 | 148,133 | 135,429 | 136,030 | 8.17% |

These are [meshoptimizer estimates](../../tools/geometry_locality.py) with each of the
20 reduced buffers per pass drawn once. Fetch uses an equivalent combined vertex stride.
Actual draws depend on LOD selection, repeated instances and whether a material uses
the shadow mesh. The table cannot predict hardware invocations or frame times.

## Render checks

The [live comparison](../../tools/geometry-order.gd) tested 32 placements in 16 batches
in the revealed grove, seed 42. It verifies the complete multiset of oriented triangle
triples for each level, preserving repeated faces and applying the game's winding swap
for reflections. Both trials preserved the [visible and shadow counters](geometry-order-2026-12-19/counts.csv)
at 6, 16 and 40 m. These are raw Godot counters, used only for equality.

After installation, all 1,152 expected LOD selections matched. The
[162 silhouette comparisons](geometry-rock-2026-12-19/pilots.csv) and
[32 switch comparisons](geometry-rock-2026-12-19/switches.csv) reproduced the
previous measurements, including the existing edge differences at the transitions.

At High 2560×1440, High 1920×1080 and Low 2560×1440 with 75% render scale, the maximum
RGB change outside the FPS digits was two values out of 255 per channel across all nine
[selected pairs](geometry-order-2026-12-19/pixels.csv) and nine [wide pairs](geometry-order-2026-12-19/explore-pixels.csv).
The CSV keeps the unmasked result too. Inspection covered the hero, chest, guard, routes,
canopy tips, ground contact and shadows. Eleven game and editor smoke scenarios passed,
including the grove, quarry, shores, fog, scenery finishes and map budget.

| Trial at 16 m | GPU p50 / p95, ms | Frame p50 / p95, ms |
|---|---:|---:|
| Wide control | 3.5625 / 3.753 | 3.7225 / 3.9615 |
| Wide order | 3.561 / 3.744 | 3.7185 / 3.936 |
| Selective control | 3.5645 / 3.739 | 3.718 / 3.907 |
| Selective order | 3.5665 / 3.738 | 3.7205 / 3.9135 |

Godot 4.8 .NET Forward+ on a Radeon RX 7900 XT at High 1440p. Each trial took six
same-process pairs with alternating first mode, 120 warmup frames and 240 samples per
mode. The table gives medians of the per-run percentiles. GPU p50 improved in three
pairs and worsened in three for both [selective](geometry-order-2026-12-19/timings.csv)
and [wide](geometry-order-2026-12-19/explore-timings.csv) runs. Use the
[regeneration procedure](../technical/geometry.md#regenerate-the-pilot-buffers) for repeat
measurements, including a lower-end GPU before wider rollout.
