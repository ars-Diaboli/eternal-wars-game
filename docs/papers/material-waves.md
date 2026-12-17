# Shared environment finishes · First five trials

**Review decision** — Keep the ten paired pilots in the working tree. Use the
[distance measurements](material-range.md) and [batch criteria](master-material-library-plan.md#acceptance-and-reporting)
to review further conversions. These are the first two consumers per work package in
[Phase 4](master-material-library-plan.md#4-prove-visual-range-then-migrate-in-waves), with controls
left on their original paths. They do not establish that the wider families are interchangeable.

## Review sheets

Run the [development workflow](../technical/development.md#deadwood-finish) with seed 1 and the
`material-grove` and `material-quarry` smoke maps. The local comparison lives in
`.shots/material-waves/review.html`. Use the Low and greyscale toggles and expand the game camera for
each pair. The generator embeds unchanged frames. It does not need the checkout to display them.

| Trial and pack | Model stems in `models/nature` | Read at game distance and remaining exceptions |
|---|---|---|
| 1 · Broadleaf 01 | `tree_pedunculate_oak`, `tree_norway_maple` | Narrower tips open gaps between leaf groups. Cooler sheltered foliage separates the two adjacent maples beside the chest. Trunks retain the original grain. Scots pine is the unchanged neighbour. |
| 2 · Stone Obstacles I and IV | `obstacle_granite_erratic`, `obstacle_basalt_fall` | Cooler granite and broad lit planes on basalt distinguish broken faces from the shadow at ground level. The snow tor, chalk scree, tilted slate and passable granite pebbles retain their scale and fitting. |
| 3 · Temperate Understory | `shrub_common_hazel`, `shrub_black_elder` | Lifted upper leaf groups separate hazel from grass and leave shadow around the base. Flower clusters remain distinct next to the dog rose. Grass, reeds, dry thorns and alpine cover need separate silhouette reviews. |
| 4 · Desert Obstacles I and II | `obstacle_caravan_cart`, `obstacle_dry_well` | Rails and well coping stand out against dirt. The tilted cart still reads as debris beside a closed chest. The old millstone and mine are unchanged. Keep wall joins, bridges, collectible logs and ruins outside this recipe until reviewed at their actual seams. |
| 5 · Stone Obstacles I and II | `obstacle_moss_twins`, `obstacle_moss_basin` | The green already painted on upward faces separates growth from the rim and the basin interior. The ivy dolmen is unchanged. No general climate overlay. Named landmarks, snow, ash, wet margins and emission keep their existing finishes. |

**Palm exception.** All eight opaque-alpha candidates in the [audit](material-audit.md) use geometry
on the masked surface, from 3,744 to 6,210 triangles. African oil palm, for example, has narrow tapering
six-vertex strips with RGB shading. Opaque image alpha alone does not demonstrate a missing silhouette.
Keep the original fronds pending individual close views. Do not apply a broadleaf taper to palms.

## Conversion and recovery

Base checkout `d60faa9a` plus the uncommitted ADR-585 pilot. The isolated Windows snapshot excludes
concurrent pickup work. ADR-586 recipe version 1 uses the existing 1024/256 limits, original maps and
the existing wind shader. The tree pair uses only albedo with roughness 0.91. Both shrub slots retain
normal and ORM maps. The four leafy models use a 0.39 masked cutoff with double-sided leaves and
single-sided bark. The six other models retain double-sided opaque surfaces. The converter preserves
indices, UVs, normals, transforms, surface order and outside bounds. Its only position change is tapering
interior canopy fan tips while leaving roots and boundary vertices in place. Shading changes are baked
into vertex colour. No additional shader pass or map-format change.

The source packs were reconstructed from the existing normalized GLBs and PNGs plus the deadwood
pilot inputs. Compare original artist packs when available. Credit records remain in
[nature/CREDITS.md](../../src/Godot/EternalWars.Godot.Assets/models/nature/CREDITS.md). Repeating
staging produced zero differences. The intake check reproduced 13 models and 37 pictures.
The ten retired light GLBs matched their full copies byte for byte before conversion.

For each row above, recover both named GLBs, their `256/` copies and corresponding light
`.glb.import` files. Remove only the new finish pairs for those IDs as listed by
[bindings](../../src/Core/data/material-bindings.csv) and [finishes](../../src/Core/data/material-finishes.csv).
Restore the two tables at the same time. For this batch use
`python tools/material-build.py --restore .perf/materials/waves/backup` with both editors closed.
The backup manifest lists prior and published SHA-256 values for the whole generation. The original
paired assets also remain under `.perf/materials/waves/original`. Rebuild and reimport both apps.
The live checkout's invalid orphan import sidecars were moved to `.perf/materials/waves/invalid-sidecars`.

## Cost in bytes

| Trial | Source saved | Imported scene payload saved in export | Net packaged entries saved |
|---|---:|---:|---:|
| Crowns | 669,044 | 425,041 | 398,630 |
| Dry stone | 460,480 | 211,959 | 197,930 |
| Understory | 373,796 | 230,714 | 202,100 |
| Timber and masonry | 1,440,288 | 605,979 | 591,964 |
| Moss | 893,272 | 595,048 | 581,074 |
| **Total** | **3,836,880** | **2,068,741** | **1,971,698** |

Source compares GLBs plus new full and light finish resources. No PNG was retired. Packaged entries
include imported scenes, sidecars, remaps and compiled finishes. Whole pack size includes index and
alignment. The Windows PCK went from 2,247,401,215 to 2,245,433,320 bytes, saving **1,967,895**.
The complete standalone directory went from 2,450,004,029 to 2,448,041,238 bytes.
Imported scene files referenced by the ten assets fell from 4,047,097 to 1,978,365 bytes in Game
and from 4,047,093 to 1,978,359 in MapEditor. Totals exclude orphaned cache files and shared images.
No texture residency saving is claimed. The two tiers load different images and the performance probes report whole-view
video memory. The first two trials shared tooling and review time, so separate artist-hours and a
catalog-wide projection are unavailable.

## Verification

Godot 4.8 .NET, Windows Forward+, Radeon RX 7900 XT. At 1600 × 900 and 10 fixed fps, inspect the
normal view at frame 10, closer view at 21, turns at 28 and 41, and pan out at 51. The road bend,
reward, guard, rider and mine entrance remain distinguishable. At the positive rotation limit the
unchanged pine overlaps the lower hero ring. Keep that placement as a stress case. The quest shortcut
intercepted an initial Q script. The camera-only held key reached both limits in the final captures.
The 23 smoke cases include game High and Low, editor full and light, the earlier deadwood map,
scenery and landmark controls, route preview and movement, and the town approach.

Both apps passed the two binding orders and light/full/light preview checks. The snapshot audit checked
5,258 payloads, 889 models, 1,935 surfaces and all 23 protected identities. All 30 compiled finish
targets were distinct, with no missing package dependencies. Six fresh standalone runs loaded each
tier's 15 finishes and 37 maps without wrong-tier or duplicate loads. An earlier Low Movie Maker run
stalled at shutdown after saving its last frame. Its managed stack is under `.perf/materials/waves/`.
One headless probe reported two audio objects at shutdown. The separate live-checkout audit encountered
17 changed object payloads outside these trials. Keep those changes separate when reproducing costs.

## Performance

Use the seed-1 normal 256² and dense 192² maps. Reports under `.perf/materials/waves/` retain each
first run and three warm runs. First runs include existing driver and import caches. Times below are
milliseconds. FPS and idle render counters are medians across the warm runs. For editor dense use the
`isolated-editor-dense` repeat because publication overlapped the first after series.

| App and map | First open | Warm open | Idle fps | Pan or paint fps | Idle draws | Idle primitives | Video MB |
|---|---:|---:|---:|---:|---:|---:|---:|
| Game normal | 4570 → 3980 | 4891 → 4103 | 523 → 491 | 582 → 632 | 601 → 603 | 1,515,743 → 1,581,293 | 766 → 766 |
| Game dense | 3967 → 3984 | 3871 → 3866 | 431 → 454 | 569 → 608 | 1035 → 1035 | 3,308,082 → 3,308,082 | 777 → 773 |
| Editor normal | 3012 → 3076 | 3000 → 3043 | 241 → 212 | 70 → 75 | 3418 → 3418 | 9,224,179 → 9,249,981 | 1732 → 1750 |
| Editor dense | 2829 → 3435 | 2895 → 3134 | 167 → 160 | 67 → 61 | 3659 → 3659 | 10,851,003 → 10,860,007 | 1817 → 1827 |

Game switch worst-frame medians were 253 → 231 and 228 → 247. Idle shadow draws stayed at 308
and 613. Median nodes stayed at 9,988 and 7,656 in Game and 18,081 and 12,388 in MapEditor.
Pan p95 changed from 2.4 → 1.9 and 2.6 → 1.9. Paint p95 changed from 24.7 → 21.6 and 25.5 → 27.1.
All four normal game runs passed before and after. All four dense runs in both apps exceeded existing
draw budgets. Dense Game also exceeded the primitive limit. Three of four normal editor runs missed
a budget in each series. Dense paint sometimes dipped below 60 fps. Imported LOD and view-dependent
counts can change even with identical source triangle counts. Keep these cases open for profiling.

**Rollback control.** The disposable copy restored all 60 changed paths, rebuilt and reimported.
Four dense editor runs on the prior assets gave a warm median open of 3,466 ms, paint of 61.5 fps,
paint p95 of 26.9 ms and 3,659 idle draws. Compare the isolated new run at 3,134 ms, 61.2 fps,
27.1 ms and 3,659 draws. The larger initial timing shift did not repeat against the restored control.
The 9,004 extra median idle primitives did repeat. Reapplying all 60 changes and reimporting passed
the High game grove and light editor quarry checks.
