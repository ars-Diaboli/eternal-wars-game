# Scenery models

glTF models generated for this project by the owner (2026-11-29) from the prompts in `docs/content/prompts/environment-prompts.md`,
one per scenery row and ground family: `scenery_<kind>_<size>_<family>.glb`. The map draws a row's model on its family's grounds and the
nearest family's elsewhere (`EternalWars.Godot.Shared.Map.SceneryModels`, ADR-429); a row without one keeps its stand-in boxes.

Each model keeps its geometry and material; its pictures were taken out of the file into `textures/` (scaled to at most 1024 px, one file
for a picture two models share: the huge rocks of the deep, dry, fire and rock families use the large ones'), imported compressed with mipmaps, the normal maps as normal maps. `256/` holds the light texture set (ADR-552), made by
`tools/model-textures.py`: each model copied as it is, its pictures in `256/textures/` at most 256 px.

| Files | Row | Families |
|---|---|---|
| scenery_rock_small_*.glb | `scenery.rock.small` (Rock, 1 tile) | green, cold, dry, wet, dead, deep, rock (fire shows dry) |
| scenery_rock_medium_*.glb | `scenery.rock.medium` (Rocks, 2 × 1) | green, cold, dry, fire, deep, rock |
| scenery_rock_large_*.glb | `scenery.rock.large` (Boulders, 2 × 2) | green, cold, dry, fire, deep, rock |
| scenery_rock_huge_*.glb | `scenery.rock.huge` (Crag, 3 × 3 less two corners) | green, dry, fire, deep, rock |

The trees, forests and dead trees are drawn from the nature models (`../nature/`, ADR-554).

## Landscape variants

The landscape and regional landmark sets are original work from `tools/landscapes.py` and `tools/landmarks.py`.
The catalog also includes the existing family rock models.
They share three 256 px `setpiece_stone_*` maps in `textures/` with vertex colours. Every model uses
the corresponding base footprint. Some walls have gaps so diagonal segments leave open cells clear.
No external art is required. The script uses NumPy for generation.
