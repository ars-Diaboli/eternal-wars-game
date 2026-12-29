# Environment prompts (for a 3D- or material-generating model)

Prompts for the **static environment**: the adventure map's scenery (rocks, ponds, ruins, ... from `scenery.csv`; trees, shrubs, plants and the nature obstacles are the owner's nature packs, ADR-554), the
battlefield's obstacles, the clutter scattered over walkable ground, small props, and the shared materials they are textured with. For
a text-to-3D or image-to-3D model (or a concept-art pass first), and a text-to-material model for the materials. The designs are
original.

This file holds what every environment prompt shares; the prompt blocks are in one file a category under `environment/`.

## Files

| File | Holds | Negative |
|---|---|---|
| [rocks.md](environment/rocks.md) | `scenery.rock.*`: boulder clusters, small to huge; the cliffs' foot and rim rocks | `ENV-NEG` |
| [water-and-ground.md](environment/water-and-ground.md) | `scenery.pond.*`, `fissure.*`, `mound.*` | `ENV-NEG` |
| [ruins-and-bones.md](environment/ruins-and-bones.md) | `scenery.ruins.*`, `bones.*`, `wall.*` | `ENV-NEG` |
| [large-scenery.md](environment/large-scenery.md) | the large kinds (mountains, lakes, craters, volcanoes, ice ridges, dunes, cave pillars, mires), with original height proposals | `ENV-NEG` |
| [battle-obstacles.md](environment/battle-obstacles.md) | the battlefield's small and big obstacles, cliffs and craters | `ENV-NEG` |
| [ground-clutter.md](environment/ground-clutter.md) | the walkable ground's stony clutter: pebbles, bones and each terrain's own | `CLUTTER-NEG` (in the file) |
| [scatter-props.md](environment/scatter-props.md) | props for free tiles and the battlefield's edge (logs, carts, barrels, ...) | `ENV-NEG` |
| [materials.md](environment/materials.md) | the shared tileable materials | `MAT-NEG` |

## Use a prompt

Every model and material is **one ready block** under its file name: copy the block whole into the model, as it is, and where the
model takes a negative prompt paste the one its file names (see [Files](#files)). Save the result under that file name, to the
footprint, height and budget under [Output](#output) (the ground clutter has its own output rules). The **Avoid** notes are for checking
the result; they are not pasted. Do not paraphrase the blocks.

Each scenery kind and battle obstacle is made once per **family** of grounds it stands on (the same rock is grey on highlands and black
basalt on lava), so it has one block a family; the block's label names the family's grounds. The ground clutter is made once per piece
(shared) or per terrain.

**Shared wording**: every scenery, obstacle and prop prompt opens with the same style sentences ("Game-ready 3D model of a natural or
ruined map feature…"), and the scenery and obstacle prompts follow them with their family's look ("Temperate lowland look: …", see
[Families](#families)); every clutter prompt opens with its own ("Game-ready 3D model of one tiny piece of ground clutter…"); every
material prompt opens with "Seamless tileable PBR material…". They are repeated verbatim so each block is ready to paste; a change to
one of them must be made in every block that has it, in every file of `environment/` (search for its first words).

## Negative prompt

**`ENV-NEG`** (every scenery, obstacle and prop model):

```text
ground plane, terrain skirt, base slab, people, animals, text, logos, modern objects, cartoon, toy, low-poly flat shading, thin spindly
parts, floating parts, perfectly symmetric, another game's design
```

**`MAT-NEG`** (every material):

```text
perspective, horizon, cast shadows, visible seams, one large standout feature, text, logos, watermark, blurry, dull washed-out colour
```

**`CLUTTER-NEG`** (every ground clutter piece) is in [ground-clutter.md](environment/ground-clutter.md#negative-prompt).

## Families

The ground families and the look their prompts give a piece (the words after the style sentences):

| Family | Grounds | Look |
|---|---|---|
| `green` | grass, dirt, forest floor, highlands | Temperate lowland look: grey stone with green moss and yellow lichen, green and gold leaves, dark bark. |
| `cold` | snow, ice | Frozen look: blue-grey stone, snow lying on every upper surface, icicles, dark pine needles, frost. |
| `dry` | rough, wasteland, sand, beach | Dry badlands look: warm ochre and tan stone, orange lichen, sun-bleached wood, dust. |
| `wet` | swamp, shallow water | Drowned marsh look: dark wet stone with algae, black water stains, olive moss, hanging weed. |
| `dead` | cursed lands | Cursed look: charcoal-black ashen stone and wood, pale grey ash, dead grey lichen, bone splinters. |
| `fire` | lava | Volcanic look: black basalt with glowing ember-orange cracks, cinders, glossy black obsidian, charred wood. |
| `deep` | subterranean | Cavern look: wet blue-grey slate and flowstone, violet mineral veins, pale cave fungus. |
| `rock` | rocky ground | Ancient plateau look: dark blue-grey speckled granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. |

## Output

For the [converted deadwood family](../../technical/development.md#deadwood-finish), request one static
mesh part with the exact source material name in `material-bindings.csv`, ordered opaque triangles,
untransformed UV0 wrapping along the grain, normals and vertex colour. Preserve the silhouette and
author a neutral tint without baked lighting. Supply embedded PNGs for pack intake. The converter writes
the `ew_` slots and strips the pictures. Keep high-resolution masters outside the shipping folders.

For [living crowns and shrubs](../../papers/material-waves.md), keep the opaque bark and masked leaves
in separate ordered slots. Preserve the uncoloured trunk, vertex-shaded leaf clusters and the mapped
cutout. Keep quiet gaps between clusters and clear ground at the trunk. For stone and relics, preserve
Y-up geometry, authored colour masks and existing UV scale. Supply matching albedo, normal and ORM
maps only where the registered recipe uses them. Keep dedicated regional silhouettes and effects.

For the scenery, the obstacles and the props; the ground clutter's are in [its file](environment/ground-clutter.md#output).

- **Scenery blocks**: every scenery cell blocks the map. Sizes are in map tiles, 1 tile = 1 Godot unit, about 2 m.
- **Footprint**: a piece fills the tiles its scenery row blocks (the footprint in its heading, from `scenery.csv`: `B` blocked, `.` free,
  `/` a new row), with the origin at the centre of that area on the ground, Y up, and stays inside it; a free corner stays free.
- **Height**: low, so heroes and objects behind it stay visible: at most the height in its prompt.
- **Readability**: the camera looks down 15–30° from vertical, so the **top-down outline** carries the piece; one piece reads as one
  shape at 30 px a tile.
- **Model**: follow the [scenery budget and intake cap](../../technical/geometry.md#authoring-limits).
  Check the silhouette and triangles below 2 px² at 1440p travel zoom.
  State the numeric cap in the generation request. Use glTF binary, PBR metal-roughness and one 1024 px
  texture set (albedo, normal, ORM), or the shared materials. No animation (the game sways trees and ripples water itself).
- **Names**: `scenery_<kind>_<size>_<family>.glb` (`scenery_rock_small_green.glb`), with `<kind>` and
  `<size>` from the scenery id (`scenery.rock.small` → `rock_small`); `obstacle_<kind>_<family>.glb`; `scatter_<id>.glb`;
  `cliff_<piece>.glb`; `clutter_<id>.glb` and `clutter_<terrain>_<piece>.glb`; `mat_<id>.png` and its maps (`mat_<id>_normal.png`,
  `..._roughness.png`, `..._ao.png`, `..._height.png`).
- **Colour**: as the terrains, rich in the model; the game's light and grading make the mood. A piece must stand apart from the ground
  it sits on (darker or lighter, never the same tone).

## After generating

1. Look at each piece from above at the map's angle at 30 px a tile: one clear shape, readable against its family's grounds.
2. Check the footprint, the height and the triangle budget; check that a model of one family sits naturally on all its grounds.
3. Put the scenery of one kind side by side across families: the same shape, each in its family's look.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/models/scenery/` (the map draws a row's model as soon as its file is there, the
   nearest family's on grounds not drawn; pictures inside the file go beside it in `textures/`, at most 1024 px), `models/obstacles/`,
   `models/clutter/` and `textures/materials/` *(proposal)*, and add a line to each folder's `CREDITS.md` with the tool and its licence
   terms.
5. Run `python tools/model-textures.py` for the light texture set (`256/`, ADR-552; [development.md](../../technical/development.md#model-texture-sets)).
