# Terrain textures

Ground textures, one per `TerrainType`, shared by the adventure map and the battlefield (ADR-473). The adventure map blends them in
`shaders/terrain_splat.gdshader` (`TerrainSplat` puts them into texture arrays, 1024 px a layer); the battlefield shows one with
world-space triplanar UVs (`AdventureMapView.TerrainMaterial`). Both read the same maps with the same strengths. A missing file falls
back to the flat `Palette` colour.

| File | Source | Licence |
|---|---|---|
| grass, dirt, rough, highlands, forest_floor, wasteland, cursed_lands, snow, ice, subterranean, sand, beach, swamp, water, shallow_water, rock, rocky_ground, tundra, stone_circles, coal_mine (each `.png` with `_normal`, `_roughness`, `_ao`, `_height`) | the owner's terrain PBR sets, v2 (2026-12-01; tundra from `autumn_tundra`, stone_circles from `frost_sorted_stone_circles` and coal_mine of 2026-12-03), made from [terrain-texture-prompts.md](../../../../../docs/content/prompts/terrain-texture-prompts.md); downsized from 2048 to 1024 px with the edges wrapped (still seamless), the normal maps renormalised (OpenGL convention), the 16-bit height cut to 8 bits | supplied by the owner: **record the source and licence** |
| cliff (`.png` with `_normal`, `_roughness`, `_ao`, `_height`): the cliff face on steep ground, not a terrain (ADR-478) | the owner's `cliff_pbr_120m` set (2026-12-05), made from the Cliff prompt of [terrain-texture-prompts.md](../../../../../docs/content/prompts/terrain-texture-prompts.md); downsized to 1024 px as above | supplied by the owner: **record the source and licence** |
| lake_bed (`.png` only; its height read from its brightness): the bed under deep water, not a terrain (ADR-478) | the owner's `lake_bed.png` (2026-12-05), made from the Lake bed prompt; downsized to 1024 px as above | supplied by the owner: **record the source and licence** |
| water_normal (replaces the v2 set's flat one): the water surface's waves, read twice drifting apart by `shaders/water_surface` | the owner's `water_normal.png` (2026-12-05), made from the `WATER-WAVES` block; downsized to 1024 px as above, renormalised | supplied by the owner: **record the source and licence** |
| lava (`.png` with `_normal`, `_roughness`, `_ao`, `_height`, `_emissive`) | the owner's `folded_lava_continuous_fissures_2048` set (2026-12-04), which replaced the v2 lava; downsized to 1024 px as above | supplied by the owner: **record the source and licence** |

Beside a picture, `_normal`, `_roughness`, `_ao` and `_height` give its relief, roughness, occlusion and the height the splat blends
by; `_emissive` the light it gives off (lava's cracks). Pictures in an `adventure/` folder here (none yet) are the adventure map's in
place of the shared ones of the same name (the battlefield keeps those), with their maps beside them (ADR-240).

A terrain whose own picture is missing borrows a related one with a tint (`AdventureMapView.Tint`): shallow water water's, rocky ground
rough's, cursed lands wasteland's, ice snow's, tundra highlands', stone circles rocky ground's, coal mine subterranean's. Every terrain
has its own picture now, so none borrows, and no picture is tinted.
