# Scenery models

glTF models generated for this project by the owner (2026-11-29) from the prompts in `docs/content/prompts/environment-prompts.md`,
one per scenery row and ground family: `scenery_<kind>_<size>_<family>.glb`. The map draws a row's model on its family's grounds and the
nearest family's elsewhere (`EternalWars.Godot.Shared.Map.SceneryModels`, ADR-429); a row without one keeps its stand-in boxes.

Each model keeps its geometry and material; its pictures were taken out of the file into `textures/` (scaled to at most 1024 px, one file
for a picture two models share: the huge rocks of the deep, dry, fire and rock families use the large ones', the dead trees one atlas a
family with one normal map), imported compressed with mipmaps, the normal maps as normal maps. `256/` holds the light texture set (ADR-552), made by
`tools/model-textures.py`: each model copied as it is, its pictures in `256/textures/` at most 256 px.

| Files | Row | Families |
|---|---|---|
| scenery_rock_small_*.glb | `scenery.rock.small` (Rock, 1 tile) | green, cold, dry, wet, dead, deep, rock (fire shows dry) |
| scenery_rock_medium_*.glb | `scenery.rock.medium` (Rocks, 2 × 1) | green, cold, dry, fire, deep, rock |
| scenery_rock_large_*.glb | `scenery.rock.large` (Boulders, 2 × 2) | green, cold, dry, fire, deep, rock |
| scenery_rock_huge_*.glb | `scenery.rock.huge` (Crag, 3 × 3 less two corners) | green, dry, fire, deep, rock |
| scenery_dead-tree_pair_*.glb | `scenery.dead-tree.pair` (Dead trees, 1 × 2) | cold, dry, wet, dead |
| scenery_dead-tree_stand_*.glb | `scenery.dead-tree.stand` (Dead stand, 2 × 2) | cold, dry, wet, dead |

The tree models below were supplied from `S:/Dev/Assets/trees`. The pine and twisted tree variants share textures.
The five trees in `Trees.glb` were arranged into a cluster for the forest footprint.

| Source | Scenery rows | Family |
|---|---|---|
| Pine.glb and Pine (1–4).glb | `scenery.tree.small` and `scenery.tree.pine-1` through `scenery.tree.pine-4` | green |
| Pine Trees.glb | `scenery.tree.grove` | green |
| Trees.glb | `scenery.forest.large` | green |
| Dead Tree.glb | `scenery.dead-tree.small` | dead |
| Twisted Tree.glb and Twisted Tree (1–4).glb | `scenery.dead-tree.twisted` and `scenery.dead-tree.twisted-1` through `scenery.dead-tree.twisted-4` | wet |
