# Adventure map catalog LOD review · 20 December 2026

The [eight-mesh pilot](geometry-outlines-2026-12-20.md) met the fixed-view geometry checkpoint.
ADR-713 makes the editor's painting rate advisory for LOD rollout. The [game and editor checks](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family)
still enforce the other budgets. The rollout covers the survey's 355 obstacle and 231 scenery
meshes, including the eight pilots. Separate tree, shrub and interactable families keep their own rules.

## New coverage

The [per-model results](geometry-catalog-2026-12-20.csv) exclude the original five obstacle
and three scenery pilots. Each row counts one unscaled copy of a source mesh. A texture cap still
changes when geometry stays at a finer level. These totals describe the catalog at fixed levels.
Actual frames depend on placements, visibility, projected sizes, material passes and shadows.

| Family | Added | Full | Medium | Low | Two reductions | Far only | Near only | Texture only |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Obstacles | 350 | 3,531,349 | 2,886,992 | 2,312,868 | 293 | 32 | 18 | 7 |
| Scenery | 228 | 1,542,780 | 956,041 | 659,057 | 208 | 13 | 0 | 7 |

The [builder](../../tools/geometry-catalog.py) starts both cuts at the imported mesh. It locks
projected edges and holes, skips cutouts and tests opaque triangle masks from eight oblique
angles and overhead at equivalent sides of 160 and 50 px. Each candidate must stay within one
pixel in both directions against full coverage and the preceding retained level. Rejected trials
can trigger a tighter second attempt. The CSV counts rejected candidates along the selected
build path, including replaced ones. The CPU masks do not measure texture alpha, shading or wind.

The [packer](../../tools/geometry-index.gd) read back all 578 resources. Full and available light
imports matched both fingerprints. Every reduced shadow index referenced the same position as
its visible counterpart. The compressed resources total 48,800,683 bytes. No source GLB, texture,
fitted size, generator, intake allowance or collision shape changed for this expansion.
The [source audit](../../tools/geometry-audit.cs) found 1,520 meshes, 734 identical light copies
and 798 existing over-cap meshes covered by the dated allowances.

## Rendered checks

The game and map editor ran on Godot 4.8 .NET `6b1d9928d`, Windows, Forward+.
Five obstacle smoke scenarios ran before adding scenery. All ten combined scenarios passed.
The game cameras showed the grove and quarry paths, lava formations, treetops and the remembered
sawmill. Full and light material views kept the road and entrance clear. Editor views covered
the shoreline and nature brush. These are sampled camera checks. The entire catalog received
the offline geometry checks above.

The [catalog camera sample](../technical/geometry-plan.md#step-2--screen-space-adaptive-lod--critical) covers five
obstacles and four scenery meshes. Compare the [paired 6, 16 and 40 m measurements](geometry-catalog-2026-12-20/pilots.csv) at 1080p and 1440p,
with yaw −45°, 0° and +45°. Larch Hollow initially lost a pixel beyond the travel tolerance at
1080p. Protecting bark alone left it unchanged. Keeping the ground at full detail until the far
switch fixed it. The final 54 close comparisons had identical coverage, all 54 travel comparisons
stayed within one pixel, and all [36 switch pairs](geometry-catalog-2026-12-20/switches.csv) passed in both directions. Two 1440p overview
poses of Tarn Rim each had one pixel outside the one-pixel band at 40 m. Its silhouette remained
recognizable and the far switch itself stayed inside the band.

All 1,296 transition checks and [270 saved-distance checks](geometry-catalog-2026-12-20/quality.csv)
matched the requested native triangle count and texture limit. The [18 coloured-mip observations](geometry-catalog-2026-12-20/mips.csv)
matched. Creosote kept all 16,043
triangles while changing the sampled texture limit. The probe checks the shader cap separately
from the resident texture set.

## Game

The [run data](geometry-catalog-timings-2026-12-20.csv) use the same seed 1 version 40 normal
256 × 256 and dense 192 × 192 maps as the [pilot](geometry-performance-2026-12-20.md#hardware-targets).
Each game measurement used normal sight at 1920 × 1080 with 120 idle frames, 300 panning frames
and eight handovers. Both profiles passed all three runs per map. Compare the minimum of the
three mean rates with the hardware target. P95 reports the slowest run's 95th percentile.

| Profile | Map | Min idle FPS | Min pan FPS | Pan p95 ms | Slowest handover ms | Median idle primitives, pilot → catalog | Median catalog shadow primitives |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Zen 4 Low | Normal | 33.3 | 39.9 | 51.0 | 228.8 | 1,186,510 → 1,139,756 | 492,629 |
| Zen 4 Low | Dense | 32.9 | 43.5 | 42.4 | 268.7 | 1,043,429 → 939,247 | 413,332 |
| RX 7900 XT High | Normal | 379.1 | 648.4 | 2.0 | 224.0 | 1,265,391 → 1,219,074 | 564,533 |
| RX 7900 XT High | Dense | 417.0 | 697.5 | 1.9 | 252.7 | 1,372,469 → 1,280,881 | 733,349 |

The obstacle-only stage measured 1,230,884 and 1,282,823 idle primitives on High.
The shared desktop was also doing preparation during part of the pilot control, including
a build overlapping a 457 ms dense Low handover. Use the controls for geometry counts.
The runs do not establish an isolated FPS gain. The integrated GPU still has panning frames
over 33.3 ms even where the mean clears 30 FPS.

The normal map has no Larch Hollow. The dense map includes nine, so the `check` rows repeat
the dense measurements after protecting its ground. All three Low runs passed. One High run
missed the 400 ms handover budget at switch six (419.7 ms, including 363.3 ms in the map
object view). Three further High runs after a rebuild (`confirm`) passed with worst handovers
of 360.4, 275.4 and 337.8 ms. Switch six took 111.5–122.5 ms. The miss did not reproduce.
Keep monitoring it. These runs used a shared development machine with other rendering work
in progress, so they cannot isolate the cause of the outlier.

## Editor

High initially exceeded the 1,900 MB video budget on the dense map at the obstacle stage.
Using a batch material override for single surfaces and reusing compatible shaders removed
the extra mesh copies. The same 1,903 draws and 2,704,631 primitives after painting took
1,794 MB instead of 1,952 MB. Adding scenery reduced that to 2,588,194 primitives and
1,795 MB in the first combined check. Protecting Larch Hollow's ground brought the final dense
stroke to 2,594,494 primitives at the same memory cost. The original pilot used 2,855,479 primitives.

The [editor probe](../technical/development.md#editor-timing) used the RX 7900 XT at 1600 × 900,
with `-Profile Rx7900Xt -LodRollout`. A separate build had replaced the optimized binaries, so
the editor was rebuilt with `-t:Rebuild -p:Optimize=true`. The timing set below used that build.
All twelve runs met the required budgets. Six reached the advisory mean painting target.

| Tier | Map | Mean painting FPS, three runs | Slowest opening ms | Worst validation frame ms | End video MB |
| --- | --- | --- | ---: | ---: | ---: |
| High | Normal | 86.8, 88.2, 116.0 | 1,608 | 22.5 | 1,672 |
| High | Dense | 113.0, 114.9, 127.5 | 982 | 17.3 | 1,795 |
| Medium | Normal | 123.7, 108.0, 125.6 | 1,066 | 16.7 | 1,014 |
| Medium | Dense | 124.7, 137.7, 135.5 | 915 | 16.1 | 1,005 |

In the run data, `before` is the eight-model pilot, `obstacle` is the first expansion,
`fixed` checks the material override, and `catalog` is the combined game run. `optimized`
identifies the final editor runs. The game uses adapter 0 for RX and 1 for Zen 4. In editor
names 1024 and 256 are the High and Medium texture tiers. Active frame statistics cover
panning in game or painting in the editor. Editor reports have no separate shadow count.

## Regional ground cover check

With [environmental motion](../design/ground-cover-plan.md#6-environmental-motion) and the six
regional plants enabled, the 192² dense map passed all required budgets in three normal-sight
game runs per adapter at 1920 × 1080. The ranges below are run means. The p95 column reports
the slowest run's 95th percentile.

| Profile | Idle FPS | Pan FPS | Pan p95 ms | After handovers FPS |
|---|---:|---:|---:|---:|
| Zen 4 Low | 33.0–33.2 | 43.6–44.2 | 43.5 | 30.5–34.0 |
| RX 7900 XT High | 331.5–379.0 | 663.0–722.6 | 2.0 | 366.3–462.1 |

On the integrated GPU, 33–36 of 300 pan frames exceeded 33.33 ms per run. One frame after
a handover took 482 ms. The averages meet the target but leave little headroom after a switch.
One additional RX editor stroke per tier on the shared desktop reached 74.4 FPS on High and
66.9 FPS on Medium. Both passed the required budgets at 1,907 draws and 2,593,940 primitives
after painting, using 1,795 and 1,006 MB respectively. Treat these as spot checks.

A separate revealed 64 × 60 test map at seed 42 exercised all six regional plants and 66
floating plants. Its High view contained 13 butterfly, seven leaf and 39 midge instances.
Low and High with Atmosphere off showed no airborne instances. The camera check used
paired frames nine ticks apart at 30 Hz over each type of patch.
