# Scenery models

glTF models generated for this project by the owner (2026-11-29) from the prompts in `docs/content/prompts/environment-prompts.md`,
one per scenery row and ground family: `scenery_<kind>_<size>_<family>.glb`. The map draws a row's model on its family's grounds and the
nearest family's elsewhere (`EternalWars.Godot.Shared.Map.SceneryModels`, ADR-429); a row without one keeps its stand-in boxes.

The [large boulder](../../../../../docs/technical/geometry.md#boulder-bake) uses a reduced mesh and a private
512 px baked normal for the rock finish. The huge crag retains the original normal. The
[rock and mineral fitting pass](../../../../../tools/weathered_props.py) reshapes eleven
existing models and adds weathering in vertex colours. Pictures live in `textures/` (scaled to at most 1024 px, one file
for a picture two models share: the huge rocks of the deep, dry, fire and rock families use the large ones'), imported compressed with mipmaps, the normal maps as normal maps. `256/` holds the light texture set (ADR-552), made by
`tools/model-textures.py`. The fitted rocks share one mesh across texture tiers.

| Files | Row | Families |
|---|---|---|
| scenery_rock_small_rock.glb | `scenery.rock.small` (Rock, 1 tile) | green, cold, dry, wet, dead, deep, rock (fire shows dry) |
| scenery_rock_medium_rock.glb | `scenery.rock.medium` (Rocks, 2 × 1) | green, cold, dry, fire, deep, rock |
| scenery_rock_large_rock.glb | `scenery.rock.large` (Boulders, 2 × 2) | green, cold, dry, fire, deep, rock |
| scenery_rock_huge_rock.glb | `scenery.rock.huge` (Crag, 3 × 3 less two corners) | green, dry, fire, deep, rock |

`RockArt` maps each family to its original texture set and a rotation of the shared mesh. The asymmetric crag uses reflection instead.
`ScreeArt` fits `../nature/obstacle_obsidian_scree.glb` to four kinds of rubble and the sulphur throat, broken caldera and ochre erratic field, each with its own finish.
Salt ridge keeps its original badlands textures and placement scale on the shared `scenery_talus.glb` mesh.

The trees, forests and dead trees are drawn from the nature models (`../nature/`, ADR-554).

## Landscape variants

The landscape and regional landmark sets are original work from `tools/landscapes.py` and `tools/landmarks.py`.
The catalog also includes the existing family rock models.
The sets include three shared 256 px `setpiece_stone_*` maps in `textures/` with vertex colours.
`tools/drift_landscapes.py`, `tools/rift_landscapes.py` and `tools/megalith_landscapes.py` generate
the eroded landforms and standing stones. Their finishes include the rock and soil atlases from
`tools/crag_materials.py` and `tools/drift_materials.py`, using grain from the existing terrain and
stone library. The source texture credits apply to these derivatives.
Every model uses the corresponding base footprint. The 80 wall choices use one segment per blocked cell and eight mineral
finishes. Rotated tors, arches, talus, fins, waves and terraces use the same mineral finishes or their
own root, frost, lava and mineral deposit textures. All finishes are generated with the models.
No external art is required. The script uses NumPy for generation.
