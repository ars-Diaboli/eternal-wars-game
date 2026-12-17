# Static environment asset audit

**Baseline · 17 December 2026** · [Implementation plan](master-material-library-plan.md) · [Readability checks](../design/presentation.md#adventure-map-readability)

**Start with deadwood.** A chestnut conversion tests actual texture retirement on one opaque surface. A separate gold pile experiment would test geometry and draw cost. Combining the two would obscure the cause of any change. Keep the existing art until each comparison passes.

## Scope and evidence

The clean Windows Desktop export and captures used an isolated source snapshot based on `d60faa9a` with the working visual edits at capture time. This is a working baseline. A concurrent edit after the snapshot is outside the measurement. The local `.perf/materials/local.patch` records the source delta. Both apps built and imported from empty caches, Game first. The audit read full and light assets, with no asset conversion or deletion.

| Folder | Full GLBs | Light GLBs | Full PNGs | Light PNGs | Full geometry files MiB | Full PNG MiB | Light PNG MiB |
|---|---:|---:|---:|---:|---:|---:|---:|
| Nature | 435 | 435 | 1,465 | 1,445 | 302.17 | 856.04 | 108.31 |
| Scenery | 234 | 22 | 221 | 170 | 127.22 | 248.29 | 14.99 |
| Clutter | 185 | 107 | 243 | 230 | 29.97 | 88.49 | 18.19 |
| Static objects | 35 | 0 | 50 | 0 | 26.15 | 3.35 | 0 |

All 5,277 payload SHA-256 hashes matched LFS. All current GLB images are external. The report follows glTF bindings plus 924 channel/tier records from 387 override names including wall, rock, terrain, canopy, cypress and scree finishes. The four folders currently contain PNG and GLB assets with Godot sidecars. Other systems including terrain shaders, guards, heroes and UI contribute to frame and package costs but are outside the static asset totals.

| Windows export | Bytes |
|---|---:|
| Installed folder, including executable and .NET dependencies | 2,451,849,741 |
| Game PCK, 14,660 entries | 2,249,263,560 |
| Audited imported resources in PCK, excluding sidecars | 1,578,469,393 |
| Full / light scene payloads | 293,644,279 / 219,539,318 |
| Full / light image payloads | 959,719,874 / 105,565,922 |

The PCK index contains a sidecar and imported payload for every audited file. The Game preset includes all resources. Unused sources can still ship. Byte-identical source geometry can also have distinct imported scenes. The light scene total is an upper bound on the space to investigate for a single-geometry design. It includes materials and scene metadata. None of these figures measures resident VRAM.

## Order of work

1. **Visual triage first.** Eight full models request a masked surface with fully opaque albedo alpha. Inspect African oil, Chinese fan, betel nut, coconut and date palms, coastal pandanus, Joshua tree and Canary dragon tree. Check whether mesh edges or vertex alpha already supply the silhouette. No automatic alpha edits. Preserve all 23 protected originals even where another heuristic flags a surface.
2. **Deadwood pilot.** See below. After parity, test a common wood trio and retain a distinct finish if fork direction, pale ends or bark scale suffer.
3. **Low-effort image comparisons.** Ten full and six light groups match decoded RGBA, dimensions, channel use, tier and import parameters. Pine scour and bristlecone pine share equivalent albedo, normal and packed data. Curtain willow and mountain birch match albedo and packed data. Compare the fire rift and fire wall with emission enabled. For each group keep one canonical image, redirect every consumer including generation and overrides, then prove no references remain. The combined conditional ceiling is 3,457,100 PNG bytes or 3,061,008 imported bytes. Only 573,971 full source bytes qualify under the stricter single-model last-consumer rule with the current canonical ordering (alpine larch).
4. **Investigate independent costs.** 70 PNG paths (28 nature, 24 scenery, 18 clutter) have no detected direct or override consumer. These account for 39,925,450 source bytes and 33,912,326 exported payload bytes. Check generation inputs, retained original finishes and dynamic paths before retiring anything. Review the 159 full and 108 light scenery images at import compression mode 0, especially large normals. Compare normal orientation, mips, banding, exported bytes and residency before changing import policy. These sets can overlap. Do not add their figures.
5. **Profile repeated meshes.** Compare full and reduced representations of the gold pile first. Inspect the heap silhouette and glints beside a mine. Check conifer wind and cutouts on hemlock before LOD edits. For expensive multi-surface props inspect campfire (13 surfaces), corpse and traveler's wagon (12 each). Keep a unique mesh when simplification damages it.

| Mesh | Normal placements | Dense placements | Source triangles each | Surfaces | Both maps × triangles |
|---|---:|---:|---:|---:|---:|
| Gold pile | 868 | 455 | 13,404 | 5 | 17,733,492 |
| Eastern hemlock | 617 | 689 | 8,132 | 2 | 10,620,392 |
| Curtain willow | 262 | 497 | 10,250 | 3 | 7,779,750 |
| Glacial erratic | 597 | 854 | 5,186 | 1 | 7,524,886 |
| Medium rock | 334 | 449 | 9,150 | 1 | 7,164,450 |

The two maps contain 58,250 and 36,724 modeled placements, counting wall segments and ground clutter with full map knowledge. The separate pilot adds 177. These are exposure estimates before visibility, culling, LODs, shadows or instancing. Spruce bowl tops the individual list at 32,905 triangles but had zero placements in this sample. Of 889 full models, 208 were absent from all three fixtures. Absence does not imply disuse.

### Classification and uncertainty

The 1,248 full surfaces consist of 555 bespoke, 445 already shared, 122 atlas candidates, 64 potential tile users, 34 protected and 28 with at least one duplicate channel. No structural failure triggered automatic geometry repair or re-UV classification. No automatic test establishes grain direction, local lighting or artistic compatibility. The scanner flags UV ranges outside the unit square on 801 surfaces, vertex colour or AO on 1,066 and normal textures without explicit tangents on 843. Repetition can be intentional. Check tangent generation in the sidecar and sky shading in the source before rebaking.

The model table groups protected work last and puts structural and cutout review first. Within groups its exploratory priority is (exclusive MiB + placement-weighted triangles / 100,000) divided by effort. Effort uses 1 for a matching channel, 2 for tile review, 3 for atlas work, 4 for repair and 5 for other or already shared surfaces, taking the highest across the mesh. The score selects work to inspect. Exclusive bytes count only maps referenced entirely by that model's surfaces. Only redundant bytes compare equivalent replacements. Override paths and unresolved consumers block retirement. Use the visual findings above the numeric order.

## Fixed grove

[Fixture](../../tools/smoke/materials.ewmap.json) · Wasteland west, cursed lands east. Blue at (11,10), guard at (13,11), chest at (11,13), gold mine entry at (14,9). The road turns north to the tracks. Coordinates are zero-based, level 0.

| Model and source pack | Pilot tiles | Triangles | GLB bytes | Normal / dense uses |
|---|---|---:|---:|---:|
| Gnarled oak · Deadwood | (12,11) | 7,332 | 297,416 | 308 / 130 |
| Split ash · Deadwood II | (11,14), isolated (12,7) | 2,810 | 113,180 | 36 / 45 |
| Shattered chestnut · Deadwood II | (10,13) | 1,663 | 73,268 | 22 / 39 |
| Charred oak control · Deadwood | (10,12), (12,13) | 2,272 | 88,456 | 52 / 65 |

- Each tree has one surface. Both tiers use the gnarled oak trio for oak and ash, the chestnut trio solely for chestnut and the charred oak trio for the control. Burnt cedar also needs the control's packed map. The tree GLBs use the packed texture for G roughness and B metallic. Verify actual AO binding before interpreting red. Chestnut alone could release 1,944,856 PNG bytes across tiers, corresponding to 1,485,944 imported bytes before any replacement cost. All four use wrapped V coordinates (maxima 2.48, 3.56, 1.27 and 1.46 respectively). A simple atlas scale would cross region boundaries.
- The branch tangle at (10,12) and root plate at (11,14) come from Woodland Obstacles I and II. The gold mine uses `mine-models.py` and shared quarry maps. The chest uses the owner object pack. Ground clutter comes from the clutter catalog and procedural scatter. Follow the saved placement rows through the binding table and override report for each tier. The imp uses `guard_inferno_imp` outside the inventory. Keep the hero, guard, lighting, road and pickup effects fixed.

## Camera review and performance

Final captures are in `.shots/material-baseline/`. Four of four smoke scenarios passed and the exported game opened the same map and exited cleanly. Inspected frames 10 and 21 in Game High and Medium, editor 1024 and 256, and the standalone High export. The editor reported zero map errors and warnings. Default yaw and initial zoom show the entire group. Three wheel steps at frame 12 give the detail view. The editor Problems panel clips the southern root plate at this zoom, so use the initial view for that comparison.

- The blue rider, red guard, road bend and mine tracks can be located quickly. The gnarled oak beside the guard loses thin branches against the road shadow and the terrain boundary. The charred tree east of the chest merges with its own shadow on cursed ground. The western control retains a clearer outline. Test value separation at forks and a broader trunk midtone before increasing global brightness.
- At normal zoom the chest lid is close in value to the surrounding wood. The southern ash reaches its lower edge on screen. Keep the glint understated, test a lighter lid band and keep a gap above that branch. The chest stays visible in both tiers. The Medium view has softer shadows and a lighter approach to the mine, so a difference between the two graphics presets alone cannot isolate texture quality. Use the paired editor views for this.
- This is a fixed initial-view baseline. No route interaction, camera rotation sweep or per-model timing was tested. Static flags for the rest of the catalog are review leads.

Godot 4.8 .NET, Vulkan Forward+, Radeon RX 7900 XT. Generator v34, FFA-8 seed 1, two levels, normal 256 and dense 192. Default probe settings with game High and KeepLess, one completed run per case. These are reference observations for planning. Repeat warm runs before claiming a performance change.

| Probe | Start/open ms | Idle / pan or paint fps | Idle draws | Idle primitives | Idle video MB | Budget result |
|---|---:|---:|---:|---:|---:|---|
| Game normal | 4,594 | 511.4 / 635.5 | 600 | 1,581,293 | 762 | Passed |
| Game dense | 3,903 | 517.7 / 588.9 | 1,035 | 3,308,082 | 783 | Idle and pan over 1,000 draws and 2M primitives |
| Editor normal retry | 3,615 | 239.6 / 70.2 | 3,404 | 9,223,827 | 1,748 | Open over 3,000 ms |
| Editor dense | 2,777 | 177.0 / 64.6 | 3,647 | 10,850,695 | 1,831 | Idle and post-stroke (3,688) over 3,550 draws |

The first normal editor run stopped responding during map open. Two stack samples from the same run showed `GodotObject.Free` in `SceneryModels.Load` via `FindObject`. The isolated retry completed. Preserve the traces and investigate lifetime and loading separately. The samples do not establish the underlying cause. Dense Game shadows alone account for 613 calls and 2,326,956 primitives in the idle frame. Profile shadow casters and batch composition alongside material reuse. No budgets were relaxed.

## Reproduce

From the repository root with .NET 10, Git LFS, Python 3.10+ and Pillow. Use the [app setup and checks](../technical/development.md#choosing-checks). For release comparisons use an isolated matching source snapshot with the Windows Desktop preset. Keep old results by choosing fresh output folders. Benchmark probes can fail budgets and still write valid reports. Run them individually and inspect logs before continuing.

```powershell
$out = ".perf/materials"
./tools/perf-game.ps1 -Seed 1 -Out "$out/normal"
./tools/perf-editor.ps1 -Seed 1 -Out "$out/normal"
./tools/perf-game.ps1 -Dense -Seed 1 -Out "$out/dense"
./tools/perf-editor.ps1 -Dense -Seed 1 -Out "$out/dense"
./tools/smoke-godot.ps1 -Jobs 1 -Seed 1 -Only '*-materials*' -Png -Out .shots/material-baseline
$maps = (Get-ChildItem "$out/normal/*.ewmap.json","$out/dense/*.ewmap.json").FullName
dotnet run --file tools/material-usage.cs -- tools/smoke/materials.ewmap.json @maps > "$out/maps.tsv"
python tools/material-audit.py "$out/maps.tsv"
python tools/check-material-audit.py "$out/maps.tsv"
python tools/material-export.py "$out/export/EternalWars.pck"
```

The last command takes the path to the matching exported pack. The placement helper uses Core for map selection and mirrors the editor's 16-tile clutter choice. Keep that mirror synchronized with `ClutterModels.Select`. Stand-in primitives are excluded. `maps.tsv` starts with variant, mesh, finish and multiplicity bindings followed by map, x, y, level and selected ID. In `.perf/materials/audit/` use `models.csv` for ranking, `surfaces.csv` for slots and maps, `files.csv` for hashes, importer settings and consumers, `overrides.csv` for code selections and `package.csv` for actual installed resource paths and sizes. The inventory rejects embedded images and unresolved LFS payloads. Extend it before taking in a new storage format. See `normal/game-run1`, `dense/game-run1`, `retry/run1` and `dense/run1` under `.perf/materials/` for the recorded reports.
