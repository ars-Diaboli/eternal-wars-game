# Scenery LOD hysteresis · 19 December 2026

The eight [pilot meshes](geometry-lod-2026-12-19.md) keep their current detail inside the
[two overlap bands](../technical/geometry.md#lod-targets-for-future-models). The game and map
editor share the selector. The [32 × 32 regions](geometry-regions-2026-12-19.md), Scarlet Hollow,
chest and guard remain unchanged. No new size culling or global LOD setting.

## What changed on screen

All **1,152** rendered selections matched the expected triangle counts. The
[probe](../../tools/geometry-pilots.gd) moves a live batch into an isolated viewport and
counts the primitives Godot submits, including surfaces kept at full detail. For each of eight
meshes it runs 48 steps in each of three configurations.

- A fixed 2560 × 1440 perspective view crosses both bands in both directions.
- A rotating perspective view changes between 1920 × 1080 and 2560 × 1440 and between
  75% and 100% render scale.
- A rotating orthographic view tests the editor's top-down projection.

The paths reverse within a quarter pixel of the thresholds, jump across both bands and restart
inside an overlap after hiding the batch or moving it outside the frustum. The
[unit tests](../../tests/EternalWars.Core.Tests/Domain/SceneryDetailTests.cs) check equality
at 45, 50, 150 and 160 px. These are calibrated batch sizes. The true projected silhouette of
an individual copy varies with its angle and neighbours.

The [32 switch pairs](geometry-hysteresis-2026-12-19/switches.csv) hold the previous and
new level at the same pose and wind phase. No far-cut pixel exceeded one pixel of deviation.
At 160.25 px, Stormfall, Rust Window and the large rock each had one mask pixel beyond one
pixel of the other outline. All stayed within two pixels. The separate 162 comparisons at
6, 16 and 40 m covered both native resolutions and three yaw angles. All 54 close views
matched full detail. Travel and overview masks stayed within one pixel.

Tumble Snare originally lost an isolated stem pixel beyond two pixels at the near switch.
Tightening the first simplification error limit from 0.0003 to 0.00015 retained 17,817
triangles, up from 17,703. All four switch pairs for that model then matched exactly.
LOD0 remains 17,993 and LOD2 remains 16,905. Only its
reviewed main and shadow index resource changed. The source GLB is intact.

In the game, a walk through fog grew the visible population from 13 to 22. Wheel zoom
then changed the local biases with membership fixed. The editor restored placements,
bounds and bias after paint, undo, redo, erase, hiding and showing layers, and mirroring.
The grove captures retained the chest, guard and paths. These checks cover sampled transitions.
They cannot rule out every lighting or temporal artifact on a moving camera.

## Fixed 1440p High travel views

| View | Original triangles | Pilot triangles | Visible draws |
|---|---:|---:|---:|
| Sparse | 177,408 | 137,255 | 16 |
| Crowded | 709,632 | 573,680 | 32 |
| Partial fog | 265,154 | 203,746 | 24 |
| **Total** | **1,152,194** | **914,681** | **72** |

Nature obstacles fell to 665,821 (16.24% fewer). Scenery fell to 248,860 (30.35% fewer).
Together they saved **20.61%**. The seven Tumble Snare copies account for the 798 additional
triangles relative to step 3. Draw counts held steady. See the [per-surface measurements](geometry-hysteresis-2026-12-19/batches.csv).
The 30% checkpoint still needs 108,146 fewer submissions. Keep the rollout limited and
prioritize stems and tree groups in [step 5](../technical/geometry-plan.md#step-5--normal-map-baking-and-source-reduction--high).

## Reproduce

Run the [paired comparison](../technical/geometry-plan.md#step-2--screen-space-adaptive-lod--critical)
with Godot 4.8 .NET Forward+ and a fresh output directory. Review `pilots/transitions.csv`,
the `*-switch-*.png` pairs, the zoom frames in `reveal` and the layer changes in `edit`.
The fixed-view totals exclude controls, depth and shadows. A single timing pass is a smoke
check. Repeat on an idle machine before attributing any frame-time gain to hysteresis.
