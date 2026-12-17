# Master material library and environment rework · Production review

**Accepted · 17 December 2026 · ADR-593**

The library covers 19 distinct meshes, 23 surfaces and 20 named finishes. Each quality tier
has 20 external resources and 48 distinct images. Game and MapEditor use the same assignments.
This completes the [deadwood pilot](master-material-library-plan.md#2-prove-the-binding-path-with-deadwood),
[five paired trials](material-waves.md), [camera trials](material-range.md) and a six-model production batch.
Keep the 23 protected originals and the remaining unconverted art on their existing paths.
Apply the [review criteria](master-material-library-plan.md#acceptance-and-reporting) to future additions.

## Production choices

All six models use the `wood` recipe and the single `ew_bark_dead` slot. Counts are base triangles
and placements across the two benchmark maps. Positions refer to the seed 1 `material-deadwood` fixture.

| Model in nature/ | Position | Triangles | Placements | Finish | Decision |
|---|---|---:|---:|---|---|
| deadtree_marsh_willow | 9,11 | 6,172 | 369 | bark_willow | Keep its original trio. |
| deadtree_hanging_crown | 8,9 | 2,739 | 261 | bark_hanging | Preserve its albedo and existing willow detail. |
| deadtree_winter_elm | 10,8 | 7,484 | 91 | bark_winter | Keep its original trio. |
| deadtree_windthrow | 11,12 | 3,971 | 101 | bark_winter | Match the fallen trunk to elm grain. Keep the two-cell footprint. |
| deadtree_dry_spruce | 13,7 | 6,354 | 67 | bark_spruce | Keep its original trio. |
| deadtree_silver_poplar | 9,13 | 5,176 | 207 | bark_poplar | Keep the pale albedo and use spruce relief with the already shared ORM. |

The only new image sharing is the windthrow albedo and poplar normal. The old full and light
copies had one consumer apiece. Both pairs could retire. The meshing cost is unchanged.
Binary geometry buffers, nodes, meshes, accessors and buffer views match the inputs. No new
material pass, collision, gameplay entry, placement change or generator pin was needed.

## Camera review

Compare Game High and Low at frames 10, 21 and 28 using
`python tools/material-sheets.py .shots/material-close/before .shots/material-close/after .shots/material-close/review.html --deadwood`.
At the road bend the fallen tree reads as weathered wood beside the other trunks. It still lies
above the chest, with the original forks and ground contact. Poplar keeps a lighter silhouette
against the grass. No new seams or obvious tiling appeared at the sampled distances. The twin
birch and charred oak are unchanged controls. The rider, guard, road and mine entrance remain
distinct on the snow and ash boundary. MapEditor frame 21 has the same placements in both tiers.

The grove pan, rotations and 6–40 m zoom sweep showed no new detached shadow or sudden loss of a
crown. The pine still crosses part of the hero ring at one rotation limit. The extreme editor
scenery zoom can still put the camera inside foliage. Neither observation justified changing
geometry in this batch. The review also covered atmosphere, fog memory, route and town-route frames.

## Cost of this batch

All figures below are bytes. The control is the isolated pre-conversion build based on
`feba8a74`. Use the same Windows Desktop preset on both sides.

| Cost | Control | Production | Reduction |
|---|---:|---:|---:|
| Unique GLB payloads | 1,307,720 | 1,305,460 | 2,260 |
| Retired PNG payloads, both tiers | 1,750,202 | 0 | 1,750,202 |
| Changed source files including tables, finishes and sidecars, deduplicated | 3,073,269 | 1,317,007 | 1,756,262 |
| Live Game imports for the changed GLBs and PNGs | 3,171,022 | 1,027,334 | 2,143,688 |
| Live MapEditor imports for the same files | 3,171,020 | 1,027,335 | 2,143,685 |
| Attributable PCK payload including imported resources, sidecars and finish remaps | 3,174,262 | 1,064,102 | 2,110,160 |
| Whole PCK | 2,242,800,180 | 2,240,674,727 | 2,125,453 |
| Whole unpacked Windows folder | 2,445,411,146 | 2,443,286,717 | 2,124,429 |

The source comparison counts the identical light GLBs once, includes ten new finish files
(7,392 bytes) and excludes unrelated files and unchanged maps. Cache counts follow the active
import paths in each app. Orphaned cache files can remain on disk. The pack comparison charges
35,676 bytes for the new finish targets and remaps. Use **2,110,160 bytes** as the saving
attributable to this batch. The whole-build delta also includes alignment, regenerated files
and an unrelated cached object texture that used the committed compression setting in the final build.
No working-tree change to that object is part of this batch. These counts do not measure texture
residency or artist time. No catalog-wide projection was made.

## Performance

Godot 4.8 .NET, Forward+ Vulkan, Radeon RX 7900 XT. Run the two
[benchmark scripts and seed 1 maps](material-range.md#measurements) serially with the same settings,
Game High and the editor default. Results live in `.perf/materials/close/{before,verified}-{game,editor}-{normal,dense}`.
Separate the first process from the median of the next three. Timing outliers and the editor target
stay visible in the probe results.

The first table reports start or open time in ms. Frame rates and p95 times pair idle with pan
in Game and idle with painting in MapEditor. The switch column uses each run’s worst switch.

| Scene | First ms | Warm ms | FPS | p95 ms | Switch ms |
|---|---:|---:|---:|---:|---:|
| Game normal | 4071 → 4886 | 4,154 → 4,742 | 575 / 592.2 → 497.2 / 615.6 | 2 / 2 → 2.3 / 1.8 | 240.5 → 232.2 |
| Game dense | 4035 → 3952 | 3,935 → 3,921 | 552.6 / 596.3 → 550.4 / 590.3 | 2.1 / 1.9 → 2.1 / 2 | 249.3 → 266 |
| Editor normal | 2904 → 3005 | 3,616 → 3,385 | 372.2 / 66.2 → 381.1 / 79.2 | 3.6 / 26.8 → 3.3 / 23.4 | 74.3 → 81.9 |
| Editor dense | 3468 → 3113 | 3,191 → 2,887 | 348.5 / 85.7 → 317.2 / 82.4 | 3.5 / 20.9 → 4.2 / 22.2 | 64.7 → 72.2 |

Idle counters are warm medians. Nodes and batches are production counts. Video memory includes
the entire view. Tier-specific loading is checked separately in the standalone logs.

| Scene | Draws | Primitives | Shadow primitives | GPU ms | Video MB | Nodes / batches |
|---|---:|---:|---:|---:|---:|---:|
| Game normal | 425 → 419 | 960,174 → 994,997 | 370,759 → 331,342 | 1.5 → 1.5 | 758 → 762 | 9,986 / 27 |
| Game dense | 654 → 641 | 1,967,457 → 1,890,172 | 1,056,745 → 979,460 | 1.5 → 1.5 | 773 → 777 | 7,648 / 81 |
| Editor normal | 1,258 → 1,258 | 3,758,956 → 3,758,956 | Off | 2 → 2 | 1,686 → 1,692 | 17,842 / 8,703 |
| Editor dense | 1,313 → 1,313 | 4,356,183 → 4,356,183 | Off | 2.6 → 2.5 | 1,785 → 1,805 | 12,254 / 6,854 |

At 16 m focus, the four sun cascades reach 32 m instead of 36 m. The floor is 24 m. The 40 m
view reaches 80 m. The two-cascade preset and the editor light retain their original settings.
One control run submitted 2,032,828 dense idle primitives, above the 2,000,000 cap. Production
peaked at 1,895,589. All eight final game runs passed, with starts from 3,881 to 5,936 ms.
An earlier dense start with stale imports took 12,531 ms. It did not repeat in either subsequent series.

The normal game view took 2.0 ms per idle frame versus 1.7 ms. The median of its worst idle
frames rose from 2.6 to 11.6 ms over the 120-frame sample. Mean render CPU and GPU times
remained 0.5 and 1.5 ms. Panning p95 fell from 2.0 to 1.8 ms. Both builds showed occasional
slower idle frames. The cause of that spread is unresolved. Keep it visible in later comparisons.

| Scene | Control open ms | Production open ms | Misses above 3 s |
|---|---|---|---:|
| Editor normal | 2904, 3855, 3616, 3088 | 3005, 3805, 3313, 3385 | 3 → 4 |
| Editor dense | 3468, 3191, 3313, 2790 | 3113, 3135, 2887, 2626 | 3 → 2 |

Opening missed the three-second target six times in each series. Warm medians fell on both
maps. These probes correctly returned failure on open time. Editing and frame budgets held,
with a maximum main-thread validation copy of 30.1 ms against 50 ms. The two intermediate
diagnostic series also had opening misses (3,024, 5,017 and 3,133 ms with stale imports,
then 3,658, 3,280, 3,467, 3,375 and 3,451 ms before the final settings check).
Keep the target and report the misses under ADR-590. There is no repeatable slowdown attributable
to this batch. The editor can have a higher hardware requirement. A single machine cannot
establish minimum specifications for either app.

## Verification and rollback

Use the [development workflow](../technical/development.md#deadwood-finish) with the packs listed
in the [credits](../../src/Godot/EternalWars.Godot.Assets/models/nature/CREDITS.md). The validation
inputs were reconstructed from the normalized assets. The original authoring archives were unavailable.
The 19 models and 48 pictures reproduced with zero changes, including a clean second stage. The
validator checks indexed UV area and the actual byte ranges and finite values of all vertex attributes,
including wood that skips colour grading. The probe checks both loading orders, preview reuse,
wind and light/full/light transitions without editing shared resources.

- The release audit verified 5,249 files, 889 models and 1,854 surfaces including the light tier.
  All 14 pipeline tests passed. The solution passed 5,070 tests and 112 guard checks. No map
  pins changed. The rendered probe passed all 12 tier and ordering cases in both apps combined.
  One short probe reported two objects still live at shutdown.
- The 20 smoke scenarios passed. An incremental import initially reported stale IDs for two
  retired images. Six scenes logged a stale stone reference. After rebuilding the cached scenes
  those six passed without log warnings. A later conversion check caught reset texture settings
  in the disposable copy. Restoring the committed settings and importing sequentially gave clean
  scans in both apps. The final timing runs and release check use those settings.
- Eight fresh standalone Windows processes opened the four fixtures in High and Low with no
  source assets in the export directory. The pack had 40 distinct finish targets and zero
  missing model or image dependencies. Logs covered 68 declared paths per tier, without
  cross-tier or duplicate loads. All eight frame 21 images were inspected. Verbose Vulkan
  startup also reported a missing Social Club layer manifest and a duplicate AMD layer on the
  host. Neither involved game resources.

To undo the batch, restore the two CSVs, six full models, six light pairs, four PNGs with imports
and ten finish files as a unit. The local backup is `.perf/materials/close/backup` for
`python tools/material-build.py --restore`. Use the pre-conversion revision if the backup is absent.
Keep the accompanying shadow range and its tests together on a renderer rollback. Rebuild, import
both apps in sequence and repeat the texture, fixture and standalone checks.
