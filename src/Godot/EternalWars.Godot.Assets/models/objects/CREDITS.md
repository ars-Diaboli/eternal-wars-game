# Map object models

glTF models generated for this project by the owner (2026-11-30) from the prompts in `docs/content/prompts/map-object-prompts.md`, one
per object definition and the same on every ground: `object_<id>.glb`, the id's dots as underscores. The map draws an object as its model
when the file is here (`EternalWars.Godot.Shared.Map.SceneryModels.FindObject`, ADR-437); an object without one keeps its stand-in boxes.

Each model keeps its geometry and material (the corpse and the wagon simplified by `tools/simplify-models.py`, ADR-563);
its pictures were taken out of the file into `textures/` as `object_<material>.png` (256 px,
one file for a picture several models share: 47 pictures for the 16 models), imported compressed with mipmaps.

| File | Object | Triangles |
|---|---|---|
| object_pile_gold.glb | `pile.gold` (Gold pile) | 13,404 |
| object_pile_lumber.glb | `pile.lumber` (Lumber pile) | 2,880 |
| object_pile_ore.glb | `pile.ore` (Ore pile) | 2,392 |
| object_pile_crystal.glb | `pile.crystal` (Crystal pile) | 848 |
| object_pile_mercury.glb | `pile.mercury` (Mercury pile) | 5,624 |
| object_pile_sulfur.glb | `pile.sulfur` (Sulfur pile) | 8,116 |
| object_chest.glb | `chest` (Treasure chest) | 4,716 |
| object_loot_mages-chest.glb | `loot.mages-chest` (Mage's chest) | 4,608 |
| object_pandoras-box.glb | `pandoras-box` (Pandora's box) | 30,354 |
| object_artifact_minor.glb | `artifact.minor` (Minor artifact) | 7,656 |
| object_artifact_major.glb | `artifact.major` (Major artifact) | 20,101 |
| object_artifact_relic.glb | `artifact.relic` (Relic) | 17,248 |
| object_loot_campfire.glb | `loot.campfire` (Campfire) | 7,714 |
| object_loot_supply-crates.glb | `loot.supply-crates` (Supply crates) | 9,196 |
| object_loot_travelers-wagon.glb | `loot.travelers-wagon` (Traveler's wagon) | 14,202 (simplified from 16,136, ADR-563) |
| object_loot_corpse.glb | `loot.corpse` (Corpse) | 26,752 (simplified from 29,756, ADR-563) |

## Resource sites and obelisk

The six working mines, six abandoned mines, six deposits and obelisk are original models from
`tools/mine-models.py`. The models share three 256 px `object_quarry_*` textures in `textures/`.
No external art is required. The script uses NumPy for generation.
