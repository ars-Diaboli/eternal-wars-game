# Terrain textures

Ground textures for each `TerrainType`.
The adventure map blends them in `shaders/terrain_splat.gdshader` (`TerrainSplat` puts them into one texture array,
1024 px a layer; other sizes are resized); the battlefield uses one with world-space triplanar UVs. A missing file
falls back to the flat `Palette` colour.

| File | Source | Licence |
|---|---|---|
| grass.png, grass_normal/roughness/ao/height.png | grass_uniform_pbr, a PBR set supplied by the owner (2026-11-20); the AO map lightened to 0.75–1 (it was 0.07–0.89 and darkened the grass to near black) | supplied by the owner: **record the source and licence** |
| dirt.png, dirt_normal/roughness/ao/height.png | dirt_pbr_maps, a PBR set supplied by the owner (2026-11-20), 512 px (the game scales it to 1024); made tileable by blending its edges with the middle (it was not seamless), the AO map lightened to 0.75–1 | supplied by the owner: **record the source and licence** |
| rough.png, rough_normal/roughness/ao/height.png | limestone_pbr_material, a PBR set supplied by the owner (2026-11-20); its left and right edges blended with the middle (the albedo had a bright left band, a dark right one and a hard seam) | supplied by the owner: **record the source and licence** |
| highlands.png, highlands_normal/roughness/ao/height.png | highlands_cyan_pbr, a PBR set supplied by the owner (2026-11-20); the maps' bright 5 px border blended with the middle (it drew a raised grid), the AO map lightened to 0.75–1 | supplied by the owner: **record the source and licence** |
| forest_floor.png, forest_floor_normal/roughness/ao/height.png | forest_floor_pbr, a PBR set supplied by the owner (2026-11-20); its mirrored 48 px edges replaced by a blend with the middle (they showed as kaleidoscope strips) | supplied by the owner: **record the source and licence** |
| wasteland.png, wasteland_normal/roughness/ao/height.png | wasteland_pbr_improved, a PBR set supplied by the owner (2026-11-20); its smeared 30 px edges replaced by a blend with the middle | supplied by the owner: **record the source and licence** |
| lava.png, lava_normal/roughness/ao/height.png | inferno_folded_lava_pbr_2048, a PBR set supplied by the owner (2026-12-04), resized to 1024 px | supplied by the owner: **record the source and licence** |
| subterranean.png | rocks_ground_06 (Poly Haven, via the earlier sandbox project) | CC0 |
| rock.png | rock_pitted_mossy (Poly Haven, via the earlier sandbox project) | CC0 |
| snow.png, ice.png, shallow_water.png, swamp.png, water.png, sand.png, beach.png, cursed_lands.png, rocky_ground.png | Generated with OpenAI ImageGen for Eternal Wars, tiled and resized to 1024 px | Project asset |
| ice, shallow_water and water height and roughness maps | Constant surface values authored for the adventure map | Project asset |

A picture's optional `_normal`, `_roughness`, `_ao` and `_height` maps lie beside it. The adventure map reads them, the
battlefield only the picture. Pictures in an `adventure/` folder here (none yet) are the adventure map's in place of the shared ones of
the same name (the battlefield keeps those), with their maps beside them (ADR-240).

Water, shallow water and ice use flat height maps so their ripples and cracks do not act as raised terrain at biome borders.
