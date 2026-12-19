# Large boulder geometry and shadows · 19 December 2026

Use the reduced boulder and baked rock normal. Keep ordinary shadow casting. The change saves
**20,566 visible triangles** across the three fixed travel views relative to
[step 4](geometry-hysteresis-2026-12-19.md). The combined pilot now saves **22.40%**
against [step 1](geometry-grove-2026-12-19.md). The 30% checkpoint needs another 87,580
triangles. No other source mesh or map placement changed in this pilot.

## Source reduction and normal map

| Large boulder | Step 4 | Reviewed | Reduction |
|---|---:|---:|---:|
| LOD0 | 12,680 | 8,000 | 36.91% |
| LOD1 at travel | 6,340 | 3,402 | 46.34% |
| LOD2 | 3,170 | 1,600 | 49.53% |
| Source vertices | 7,139 | 4,799 | 32.78% |
| GLB bytes per tier | 420,596 | 280,268 | 33.36% |

The [source audit](geometry-rock-2026-12-19/audit.csv) puts the rock below its 10,000-triangle
ceiling. Some smaller candidates lost edge pixels at close range or on the rotated dry finish.
Locking the convex hull, UV boundaries and ground rim retained the outline. The reviewed
travel mesh stops at the error limit, 202 triangles above the 3,200 target. It drops 57.5%
from LOD0, followed by another 53.0% at LOD2.

At 16 m in the nominal fire placement the [projected areas](geometry-rock-2026-12-19/coverage.csv)
include both sides and hidden triangles. The 2 px² target guides the distribution. Individual
triangles still fall below it, especially on edges seen at an angle.

| Resolution | Original below 2 px² | Reviewed travel below 2 px² | Median projected area at travel |
|---|---:|---:|---:|
| 1920 × 1080 | 11,251 / 12,680 | 1,489 / 3,402 | 2.324 px² |
| 2560 × 1440 | 7,754 / 12,680 | 881 / 3,402 | 4.132 px² |

The [bake](../technical/geometry.md#boulder-bake) transfers the original shading through the
shared UV atlas, compensating for the material's normal strength. Of 593,344 covered texels,
307,332 benefited from correction. RMS angular error fell from 4.05° to 1.58° before resizing.
The 512 px map costs about 0.33 MiB with BC5 mipmaps, or 0.08 MiB at 256 px, if resident alongside
the original crag normal. Full and light GLBs are byte-identical. Both keep one opaque material.
The five alternate finishes keep their own normals.

All [264 rendered comparisons](geometry-rock-2026-12-19/rock.csv) against the original stayed
within two pixels at 6 m and one pixel at 16 and 40 m. The rock finish covers day, grazing
light and snow at both resolutions, both texture sizes and three camera angles. Full-size
daylight adds a complete turn in 15° steps. The other finishes use their catalog rotations
under grazing light at 1440p. These unscaled draws stress the outline. The live checks use
the fitted mesh. Over the common three angles, mean travel RGB error on shared pixels
fell from 10.26 to 9.78 on the full set and 10.21 to 9.73 on light (RMSE in 8-bit values).

## Fixed travel views

| High 1440p | Step 1 | Step 4 | With reduced rock | Visible draws |
|---|---:|---:|---:|---:|
| Sparse | 177,408 | 137,255 | 134,317 | 16 |
| Crowded | 709,632 | 573,680 | 561,928 | 32 |
| Partial fog | 265,154 | 203,746 | 197,870 | 24 |
| **Total** | **1,152,194** | **914,681** | **894,115** | **72** |

[Family submissions](geometry-rock-2026-12-19/families.csv) total 665,821 for obstacles
(−16.24%) and 228,294 for scenery (−36.11%). The seven [rock copies](geometry-rock-2026-12-19/rock-batches.csv)
draw 3,402 triangles each. Godot's automatic import draws 8,000 each on the new source.
The original 12,680 remains the historical comparison. Controls, depth and shadow draws
are excluded from visible totals.

Both capture passes agreed. All 1,152 live selections matched. The
[162 comparisons](geometry-rock-2026-12-19/pilots.csv) stayed within the travel limit and
matched LOD0 at close range. At 40 m an unchanged Tumble Snare had one pixel outside the
one-pixel band at −45° and 1440p. Recheck that stem before extending the pilot. At the two
near [rock switches](geometry-rock-2026-12-19/switches.csv), one pixel per mask exceeded
one pixel of displacement and both stayed within two. Both far switches stayed within one.
The paired run also covered editor changes and undo, mirrored placement, fog reveal and zoom.
All ten [smoke scenarios](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family)
passed. The reviewed game and editor frames preserved the rock clusters, entrances and paths.

## Shadow casting

The [experiment](../technical/geometry-plan.md#step-6--shadow-lod--high) disables casting on the
visible boulder and adds a shadow-only child using the same MultiMesh and LOD2 indices.
Hiding each batch in turn verified the draw counts. Disabling both casters removed the rock
shadow. Restoring ordinary casting restored the counts.

Across the three scoring views, [rock shadow submissions](geometry-rock-2026-12-19/shadows.csv)
fell from 47,628 to 22,400 with the same ten shadow draws. This saves only **1.41%** of the
1,788,230 pilot shadow triangles. The [contact crops](geometry-rock-2026-12-19/contacts.csv)
cover five views at travel, low sun, on either side of a cascade split, on the split and at
6 m. The shadows remained attached in the inspected frames. Some self-shadowing and ground
detail changed. The mask counts darkening of at least 8/255 against a no-caster frame and
excludes unstable pixels. It includes shaded grass and interior detail as well as the outline.

Godot 4.8 .NET Forward+ on a Radeon RX 7900 XT. Each value is the median of
[three alternating runs](geometry-rock-2026-12-19/timings.csv) with 120 warmup frames and 240
timed frames per run. All times are milliseconds, ordinary casting followed by the candidate.

| View | GPU p50 | GPU p95 | Frame p50 | Frame p95 |
|---|---:|---:|---:|---:|
| Sparse | 3.233 → 3.223 | 3.327 → 3.324 | 3.463 → 3.477 | 3.668 → 3.695 |
| Crowded | 3.521 → 3.531 | 3.616 → 3.612 | 3.778 → 3.791 | 4.007 → 4.028 |

The separate caster gave no consistent timing gain. It stays in the test tool only.
The original rock also showed no consistent gain in its own [timings](geometry-rock-2026-12-19/timings-before.csv),
[counts](geometry-rock-2026-12-19/shadows-before.csv) and [contact checks](geometry-rock-2026-12-19/contacts-before.csv).
Other rendering work changed the surrounding scene between builds, so compare caster modes
within each build. These results establish triangle savings. A lower-end GPU and matched
whole-frame timings are still needed before wider rollout.
