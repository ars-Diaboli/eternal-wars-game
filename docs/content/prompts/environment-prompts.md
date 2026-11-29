# Environment prompts (for a 3D- or material-generating model)

Prompts for the **static environment**: the adventure map's scenery (rocks, trees, ponds, ruins, ... from `scenery.csv`), the
battlefield's obstacles, small scattered debris, and the shared materials they are textured with. For a text-to-3D or image-to-3D model
(or a concept-art pass first), and a text-to-material model for the materials. The designs are original.

## Use a prompt

Every model and material below is **one ready block** under its file name: copy the block whole into the model, as it is, and where the
model takes a negative prompt paste `ENV-NEG` (`MAT-NEG` for a material). Save the result under that file name, to the footprint, height
and budget under [Output](#output). The **Avoid** notes are for checking the result; they are not pasted. Do not paraphrase the blocks.

Each scenery kind and battle obstacle is made once per **family** of grounds it stands on (the same rock is grey on highlands and black
basalt on lava), so it has one block a family; the block's label names the family's grounds.

**Shared wording**: every model prompt opens with the same style sentences ("Game-ready 3D model of a natural or ruined map feature…"),
and the scenery and obstacle prompts follow them with their family's look ("Temperate lowland look: …", see [Families](#families));
every material prompt opens with "Seamless tileable PBR material…". They are repeated verbatim so each block is ready to paste; a change
to one of them must be made in every block that has it (search for its first words).

## Negative prompt

**`ENV-NEG`** (every model):

```text
ground plane, terrain skirt, base slab, people, animals, text, logos, modern objects, cartoon, toy, low-poly flat shading, thin spindly
parts, floating parts, perfectly symmetric, another game's design
```

**`MAT-NEG`** (every material):

```text
perspective, horizon, cast shadows, visible seams, one large standout feature, text, logos, watermark, blurry, dull washed-out colour
```

## Families

The ground families and the look their prompts give a piece (the words after the style sentences):

| Family | Grounds | Look |
|---|---|---|
| `green` | grass, dirt, forest floor, highlands | Temperate lowland look: grey stone with green moss and yellow lichen, green and gold leaves, dark bark. |
| `cold` | snow, ice | Frozen look: blue-grey stone, snow lying on every upper surface, icicles, dark pine needles, frost. |
| `dry` | rough, wasteland, sand, beach | Dry badlands look: warm ochre and tan stone, orange lichen, sun-bleached wood, dust. |
| `wet` | swamp, shallow water | Drowned marsh look: dark wet stone with algae, black water stains, olive moss, hanging weed. |
| `dead` | cursed lands | Cursed look: violet-black ashen stone and wood, pale lilac ash, sickly pale-green mould, bone splinters. |
| `fire` | lava | Volcanic look: black basalt with glowing ember-orange cracks, cinders, yellow sulphur crust, charred wood. |
| `deep` | subterranean | Cavern look: wet blue-grey slate and flowstone, violet mineral veins, pale cave fungus. |
| `rock` | rocky ground | Ancient plateau look: dark blue-grey speckled granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. |

## Output

- **Footprint**: a piece fills the tiles its scenery row blocks (the footprint in its heading, from `scenery.csv`: `B` blocked, `.` free,
  `/` a new row), with the origin at the centre of that area on the ground, Y up, and stays inside it; a free corner stays free.
- **Height**: low, so heroes and objects behind it stay visible: at most the height in its prompt.
- **Readability**: the camera looks down 15–30° from vertical, so the **top-down outline** carries the piece; one piece reads as one
  shape at 30 px a tile.
- **Model**: glTF binary, PBR metal-roughness, **500–3000 triangles** for 1 tile, up to 8000 for 9 tiles *(proposal)*; one 1024 px
  texture set (albedo, normal, ORM), or the shared materials below. No animation (the game sways trees and ripples water itself).
- **Names**: `scenery_<kind>_<size>_<family>.glb` (`scenery_rock_small_green.glb`, `scenery_tree_grove_cold.glb`), with `<kind>` and
  `<size>` from the scenery id (`scenery.rock.small` → `rock_small`); `obstacle_<kind>_<family>.glb`; `scatter_<id>.glb`;
  `mat_<id>.png` and its maps (`mat_<id>_normal.png`, `..._roughness.png`, `..._ao.png`, `..._height.png`).
- **Colour**: as the terrains, rich in the model; the game's light and grading make the mood. A piece must stand apart from the ground
  it sits on (darker or lighter, never the same tone).

## Map scenery

Every scenery cell blocks the map. One model per row and family, each block labelled with its file; sizes are in map tiles, 1 tile = 1
Godot unit, about 2 m. The footprint comes from `scenery.csv` (`B` blocked, `.` free, `/` a new row).

**Avoid** on every piece: a scene (several kinds at once), anything taller than its size, a piece wider than its footprint.

### `scenery.rock.small` · footprint `B`

**`scenery_rock_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of weathered boulders of different sizes, cracked and rounded by
age, the largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A cluster of weathered boulders of different sizes, cracked and rounded by age, the
largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A cluster of weathered boulders of different sizes, cracked and rounded by age, the
largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A cluster of weathered boulders of different sizes, cracked and rounded by age,
the largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A cluster of weathered boulders of different sizes, cracked and
rounded by age, the largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_rock_small_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A cluster of weathered boulders of different sizes, cracked
and rounded by age, the largest leaning on the others. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.rock.medium` · footprint `BB`

**`scenery_rock_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of weathered boulders of different sizes, cracked and rounded by
age, the largest leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_rock_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A cluster of weathered boulders of different sizes, cracked and rounded by age, the
largest leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_rock_medium_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_rock_medium_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A cluster of weathered boulders of different sizes, cracked and
rounded by age, the largest leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2
units tall.
```

**`scenery_rock_medium_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_rock_medium_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A cluster of weathered boulders of different sizes, cracked
and rounded by age, the largest leaning on the others. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2
units tall.
```

### `scenery.rock.large` · footprint `BB/BB`

**`scenery_rock_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of weathered boulders of different sizes, cracked and rounded by
age, the largest leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_rock_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A cluster of weathered boulders of different sizes, cracked and rounded by age, the
largest leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_rock_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_rock_large_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A cluster of weathered boulders of different sizes, cracked and
rounded by age, the largest leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_rock_large_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of weathered boulders of different sizes, cracked and rounded by age, the largest
leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_rock_large_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A cluster of weathered boulders of different sizes, cracked
and rounded by age, the largest leaning on the others. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.rock.huge` · footprint `BBB/BBB/.B.`

**`scenery_rock_huge_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A jagged crag of fractured bedrock rising in stepped ledges, scree at its
foot, one sharp peak toward the back. Huge, fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_rock_huge_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A jagged crag of fractured bedrock rising in stepped ledges, scree at its foot, one sharp peak
toward the back. Huge, fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_rock_huge_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A jagged crag of fractured bedrock rising in stepped ledges, scree at
its foot, one sharp peak toward the back. Huge, fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_rock_huge_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A jagged crag of fractured bedrock rising in stepped ledges, scree at its foot, one sharp peak
toward the back. Huge, fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_rock_huge_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A jagged crag of fractured bedrock rising in stepped ledges,
scree at its foot, one sharp peak toward the back. Huge, fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

### `scenery.tree.small` · footprint `B`

**`scenery_tree_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single old tree with a thick gnarled trunk and a broad rounded crown of
dense foliage in clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single old tree with a thick gnarled trunk and a broad rounded crown of dense
foliage in clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single old tree with a thick gnarled trunk and a broad rounded crown of dense foliage in
clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single old tree with a thick gnarled trunk and a broad rounded crown of dense foliage in
clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.tree.pair` · footprint `BB`

**`scenery_tree_pair_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2
units tall.
```

**`scenery_tree_pair_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A close group of old trees of different heights with dense clumped crowns merging into
one canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_tree_pair_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A close group of old trees of different heights with dense clumped crowns merging into one
canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.tree.grove` · footprint `BB/BB`

**`scenery_tree_grove_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_tree_grove_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A close group of old trees of different heights with dense clumped crowns merging into
one canopy, trunks and roots at the edge. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.tree.wood` · footprint `BBB/BB.`

**`scenery_tree_wood_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2
units tall.
```

### `scenery.dead-tree.small` · footprint `B`

**`scenery_dead-tree_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.dead-tree.pair` · footprint `B/B`

**`scenery_dead-tree_pair_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_dead-tree_pair_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_dead-tree_pair_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units
tall.
```

**`scenery_dead-tree_pair_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.dead-tree.stand` · footprint `BB/BB`

**`scenery_dead-tree_stand_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.pond.small` · footprint `BB`

**`scenery_pond_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A small natural pond sunk into the ground, a dark still water surface with a
soft edge of wet stones, reeds and mud around it. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units
tall.
```

**`scenery_pond_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A small natural pond sunk into the ground, a dark still water surface with a soft edge of
wet stones, reeds and mud around it. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_pond_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A small natural pond sunk into the ground, a dark still water surface with a soft edge
of wet stones, reeds and mud around it. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.pond.medium` · footprint `BB/BB`

**`scenery_pond_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A small natural pond sunk into the ground, a dark still water surface with a
soft edge of wet stones, reeds and mud around it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_pond_medium_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A small natural pond sunk into the ground, a dark still water surface with a soft edge of
wet stones, reeds and mud around it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_pond_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A small natural pond sunk into the ground, a dark still water surface with a soft edge
of wet stones, reeds and mud around it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.pond.large` · footprint `BBB/BBB`

**`scenery_pond_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A small natural pond sunk into the ground, a dark still water surface with a
soft edge of wet stones, reeds and mud around it. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units
tall.
```

**`scenery_pond_large_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A small natural pond sunk into the ground, a dark still water surface with a soft edge of
wet stones, reeds and mud around it. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_pond_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A small natural pond sunk into the ground, a dark still water surface with a soft edge
of wet stones, reeds and mud around it. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

### `scenery.bush.small` · footprint `B`

**`scenery_bush_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A dense low thicket of rounded shrubs with small leaves and a few thorny
branches poking out. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bush_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dense low thicket of rounded shrubs with small leaves and a few thorny branches poking out.
Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.bush.row` · footprint `BB`

**`scenery_bush_row_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A dense low thicket of rounded shrubs with small leaves and a few thorny
branches poking out. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_bush_row_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dense low thicket of rounded shrubs with small leaves and a few thorny branches poking out.
Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.mushrooms.small` · footprint `B`

**`scenery_mushrooms_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of oversized mushrooms of different heights with broad pale caps and
thick stems, small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mushrooms_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A cluster of oversized mushrooms of different heights with broad pale caps and thick
stems, small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mushrooms_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of oversized mushrooms of different heights with broad pale caps and thick stems,
small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.mushrooms.ring` · footprint `BB/BB`

**`scenery_mushrooms_ring_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of oversized mushrooms of different heights with broad pale caps and
thick stems, small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mushrooms_ring_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A cluster of oversized mushrooms of different heights with broad pale caps and thick
stems, small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mushrooms_ring_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of oversized mushrooms of different heights with broad pale caps and thick stems,
small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.flowers.small` · footprint `B`

**`scenery_flowers_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low dense patch of wildflowers in white, yellow and violet among green
leaves, a few taller stems. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.flowers.bed` · footprint `BB`

**`scenery_flowers_bed_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low dense patch of wildflowers in white, yellow and violet among green
leaves, a few taller stems. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.fissure.short` · footprint `BB`

**`scenery_fissure_short_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_fissure_short_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A deep jagged crack split into the ground, broken raised edges and
loose rubble along it, darkness inside. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_fissure_short_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A deep jagged crack split into the ground, broken raised edges and loose rubble
along it, darkness inside. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_fissure_short_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_fissure_short_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A deep jagged crack split into the ground, broken raised
edges and loose rubble along it, darkness inside. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units
tall.
```

### `scenery.fissure.long` · footprint `BBB`

**`scenery_fissure_long_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_fissure_long_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A deep jagged crack split into the ground, broken raised edges and
loose rubble along it, darkness inside. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_fissure_long_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A deep jagged crack split into the ground, broken raised edges and loose rubble
along it, darkness inside. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_fissure_long_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_fissure_long_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A deep jagged crack split into the ground, broken raised
edges and loose rubble along it, darkness inside. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2 units
tall.
```

### `scenery.fissure.down` · footprint `B./.B`

**`scenery_fissure_down_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_fissure_down_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A deep jagged crack split into the ground, broken raised edges and
loose rubble along it, darkness inside. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_fissure_down_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A deep jagged crack split into the ground, broken raised edges and loose rubble
along it, darkness inside. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_fissure_down_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A deep jagged crack split into the ground, broken raised edges and loose rubble along it,
darkness inside. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_fissure_down_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A deep jagged crack split into the ground, broken raised
edges and loose rubble along it, darkness inside. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.mound.small` · footprint `B`

**`scenery_mound_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low rounded mound of earth and stones, grassed or bare as the ground, a few
stones poking out of it. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mound_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A low rounded mound of earth and stones, grassed or bare as the ground, a few stones poking out
of it. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mound_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A low rounded mound of earth and stones, grassed or bare as the ground, a few stones
poking out of it. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.mound.large` · footprint `BB/BB`

**`scenery_mound_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low rounded mound of earth and stones, grassed or bare as the ground, a few
stones poking out of it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mound_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A low rounded mound of earth and stones, grassed or bare as the ground, a few stones poking out
of it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mound_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A low rounded mound of earth and stones, grassed or bare as the ground, a few stones
poking out of it. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

### `scenery.ruins.small` · footprint `BB/BB`

**`scenery_ruins_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. The ruin of an old stone building of an earlier age, a small hut, broken walls
standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Large, fills a 2 by 2 tile
square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_ruins_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. The ruin of an old stone building of an earlier age, a small hut, broken walls standing at
different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Large, fills a 2 by 2 tile square, about 2
units wide and up to 1.6 units tall.
```

**`scenery_ruins_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. The ruin of an old stone building of an earlier age, a small hut, broken walls
standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Large, fills a 2 by 2 tile
square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_ruins_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. The ruin of an old stone building of an earlier age, a small hut, broken walls standing at
different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Large, fills a 2 by 2 tile square, about 2
units wide and up to 1.6 units tall.
```

### `scenery.ruins.medium` · footprint `BBB/BBB`

**`scenery_ruins_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. The ruin of an old stone building of an earlier age, a two-room house, broken
walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Very large, fills a 3 by 2
tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_ruins_medium_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. The ruin of an old stone building of an earlier age, a two-room house, broken walls standing at
different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Very large, fills a 3 by 2 tile area, about 3
units long, 2 wide and up to 2 units tall.
```

**`scenery_ruins_medium_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. The ruin of an old stone building of an earlier age, a two-room house, broken
walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Very large, fills a 3 by 2
tile area, about 3 units long, 2 wide and up to 2 units tall.
```

**`scenery_ruins_medium_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. The ruin of an old stone building of an earlier age, a two-room house, broken walls standing at
different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Very large, fills a 3 by 2 tile area, about 3
units long, 2 wide and up to 2 units tall.
```

### `scenery.ruins.large` · footprint `BBB/BBB/BBB`

**`scenery_ruins_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. The ruin of an old stone building of an earlier age, a square keep with one
broken tower, broken walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Huge,
fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_ruins_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. The ruin of an old stone building of an earlier age, a square keep with one broken tower, broken
walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Huge, fills a 3 by 3 tile
square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_ruins_large_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. The ruin of an old stone building of an earlier age, a square keep with one
broken tower, broken walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Huge,
fills a 3 by 3 tile square, about 3 units wide and up to 2.5 units tall.
```

**`scenery_ruins_large_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. The ruin of an old stone building of an earlier age, a square keep with one broken tower, broken
walls standing at different heights, a collapsed roof, fallen blocks and rubble inside, weeds in the cracks. Huge, fills a 3 by 3 tile
square, about 3 units wide and up to 2.5 units tall.
```

### `scenery.bones.small` · footprint `B`

**`scenery_bones_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. The bleached bones of a huge long-dead beast half sunk into the ground, a scattering of large
bones and a horned skull. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bones_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. The bleached bones of a huge long-dead beast half sunk into the ground, a
scattering of large bones and a horned skull. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bones_small_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. The bleached bones of a huge long-dead beast half sunk into the
ground, a scattering of large bones and a horned skull. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bones_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. The bleached bones of a huge long-dead beast half sunk into the ground, a scattering of large
bones and a horned skull. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bones_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. The bleached bones of a huge long-dead beast half sunk into the ground, a scattering of
large bones and a horned skull. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

### `scenery.bones.large` · footprint `BB`

**`scenery_bones_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. The bleached bones of a huge long-dead beast half sunk into the ground, curved ribs rising like
arches, a skull at one end. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_bones_large_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. The bleached bones of a huge long-dead beast half sunk into the ground, curved
ribs rising like arches, a skull at one end. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units
tall.
```

**`scenery_bones_large_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. The bleached bones of a huge long-dead beast half sunk into the
ground, curved ribs rising like arches, a skull at one end. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to
1.2 units tall.
```

**`scenery_bones_large_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. The bleached bones of a huge long-dead beast half sunk into the ground, curved ribs rising like
arches, a skull at one end. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_bones_large_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. The bleached bones of a huge long-dead beast half sunk into the ground, curved ribs rising
like arches, a skull at one end. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

### `scenery.wall.*` · one 1-unit section, lined up for every length

**`scenery_wall_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A straight 1-unit section of an old ruined castle wall of fitted stone blocks,
battlements broken here and there, about 1 unit tall, both ends cut clean to join the next section.
```

**`scenery_wall_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A straight 1-unit section of an old ruined castle wall of fitted stone blocks,
battlements broken here and there, about 1 unit tall, both ends cut clean to join the next section.
```

**`scenery_wall_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A straight 1-unit section of an old ruined castle wall of fitted stone blocks, battlements
broken here and there, about 1 unit tall, both ends cut clean to join the next section.
```

**`scenery_wall_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A straight 1-unit section of an old ruined castle wall of fitted stone blocks, battlements
broken here and there, about 1 unit tall, both ends cut clean to join the next section.
```

**`scenery_wall_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A straight 1-unit section of an old ruined castle wall of
fitted stone blocks, battlements broken here and there, about 1 unit tall, both ends cut clean to join the next section.
```

The castle walls are built from **one modular piece a family** (`scenery_wall_<family>.glb`, 1 unit long, ends that join) and a corner
post; the game lines them up for every length and the diagonals *(proposal)*.

### Large scenery (for the owner's review)

The large kinds the random map generator places first (ADR-416), drawn today as placeholder blocks over their footprint. One model per
row and family, as above. They are the map's landmarks: a strong silhouette from above matters more than detail, and the outline follows
the footprint's ragged shape, never a box. The heights are proposals *(proposal)* for the owner to confirm on the generated pictures
before the models are made; the triangle budget is the 9-tile one, up to 12000 for 16 tiles or more *(proposal)*.

#### `scenery.mountain.small` · footprint `.BB./BBBB/BBB.`

**`scenery_mountain_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A rugged mountain of fractured rock rising from a broad scree-covered base to
one jagged peak, steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with ragged corners, about 4
units long, 3 wide and up to 2 units tall.
```

**`scenery_mountain_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A rugged mountain of fractured rock rising from a broad scree-covered base to one
jagged peak, steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with ragged corners, about 4
units long, 3 wide and up to 2 units tall.
```

**`scenery_mountain_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A rugged mountain of fractured rock rising from a broad scree-covered base to one jagged peak,
steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with ragged corners, about 4 units long, 3
wide and up to 2 units tall.
```

**`scenery_mountain_small_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A rugged mountain of fractured rock rising from a broad scree-covered
base to one jagged peak, steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with ragged corners,
about 4 units long, 3 wide and up to 2 units tall.
```

**`scenery_mountain_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A rugged mountain of fractured rock rising from a broad scree-covered base to one jagged peak,
steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with ragged corners, about 4 units long, 3
wide and up to 2 units tall.
```

**`scenery_mountain_small_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A rugged mountain of fractured rock rising from a broad
scree-covered base to one jagged peak, steep cliffs on one side, ledges and gullies on the others. Huge, fills a 4 by 3 tile area with
ragged corners, about 4 units long, 3 wide and up to 2 units tall.
```

#### `scenery.mountain.medium` · footprint `..BB./BBBBB/BBBB.`

**`scenery_mountain_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A rugged mountain of fractured rock with two peaks of different heights joined
by a saddle, scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units long, 3 wide and
up to 2.5 units tall.
```

**`scenery_mountain_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A rugged mountain of fractured rock with two peaks of different heights joined by a
saddle, scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units long, 3 wide and up to
2.5 units tall.
```

**`scenery_mountain_medium_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A rugged mountain of fractured rock with two peaks of different heights joined by a saddle,
scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units long, 3 wide and up to 2.5
units tall.
```

**`scenery_mountain_medium_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A rugged mountain of fractured rock with two peaks of different
heights joined by a saddle, scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units
long, 3 wide and up to 2.5 units tall.
```

**`scenery_mountain_medium_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A rugged mountain of fractured rock with two peaks of different heights joined by a saddle,
scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units long, 3 wide and up to 2.5
units tall.
```

**`scenery_mountain_medium_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A rugged mountain of fractured rock with two peaks of
different heights joined by a saddle, scree fans and gullies down its sides. Huge, fills a 5 by 3 tile area with ragged corners, about 5
units long, 3 wide and up to 2.5 units tall.
```

#### `scenery.mountain.large` · footprint `..BB../.BBBB./BBBBBB/BBBB..`

**`scenery_mountain_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A short mountain range: a ridge of three jagged peaks of different heights in
a slight curve, deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with ragged corners,
about 6 units long, 4 wide and up to 3 units tall.
```

**`scenery_mountain_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A short mountain range: a ridge of three jagged peaks of different heights in a slight
curve, deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with ragged corners, about 6 units
long, 4 wide and up to 3 units tall.
```

**`scenery_mountain_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A short mountain range: a ridge of three jagged peaks of different heights in a slight curve,
deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with ragged corners, about 6 units long,
4 wide and up to 3 units tall.
```

**`scenery_mountain_large_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A short mountain range: a ridge of three jagged peaks of different
heights in a slight curve, deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with ragged
corners, about 6 units long, 4 wide and up to 3 units tall.
```

**`scenery_mountain_large_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A short mountain range: a ridge of three jagged peaks of different heights in a slight curve,
deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with ragged corners, about 6 units long,
4 wide and up to 3 units tall.
```

**`scenery_mountain_large_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A short mountain range: a ridge of three jagged peaks of
different heights in a slight curve, deep gullies between them, scree and fallen blocks at its foot. Huge, fills a 6 by 4 tile area with
ragged corners, about 6 units long, 4 wide and up to 3 units tall.
```

#### `scenery.forest.medium` · footprint `BBB./BBBB/.BBB`

**`scenery_forest_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A dense forest seen from above: many old trees of different heights packed
close, their crowns merging into one rolling canopy, a few darker conifers among them, trunks and roots only at the ragged edge. Huge,
fills a 4 by 3 tile area with ragged corners, about 4 units long, 3 wide and up to 1.6 units tall.
```

**`scenery_forest_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dense forest seen from above: many old trees of different heights packed close,
their crowns merging into one rolling canopy, a few darker conifers among them, trunks and roots only at the ragged edge. Huge, fills a
4 by 3 tile area with ragged corners, about 4 units long, 3 wide and up to 1.6 units tall.
```

**`scenery_forest_medium_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dense forest seen from above: many old trees of different heights packed close, their
crowns merging into one rolling canopy, a few darker conifers among them, trunks and roots only at the ragged edge. Huge, fills a 4 by 3
tile area with ragged corners, about 4 units long, 3 wide and up to 1.6 units tall.
```

#### `scenery.forest.large` · footprint `.BBB./BBBBB/BBBBB/.BB..`

**`scenery_forest_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A deep old forest seen from above: a broad rolling canopy of many trees of
different heights, a few taller giants breaking through it, a fallen trunk at one edge, the outline ragged and uneven. Huge, fills a 5
by 4 tile area with ragged corners, about 5 units long, 4 wide and up to 1.8 units tall.
```

**`scenery_forest_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A deep old forest seen from above: a broad rolling canopy of many trees of different
heights, a few taller giants breaking through it, a fallen trunk at one edge, the outline ragged and uneven. Huge, fills a 5 by 4 tile
area with ragged corners, about 5 units long, 4 wide and up to 1.8 units tall.
```

**`scenery_forest_large_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A deep old forest seen from above: a broad rolling canopy of many trees of different
heights, a few taller giants breaking through it, a fallen trunk at one edge, the outline ragged and uneven. Huge, fills a 5 by 4 tile
area with ragged corners, about 5 units long, 4 wide and up to 1.8 units tall.
```

#### `scenery.lake.medium` · footprint `.BB./BBBB/.BB.`

**`scenery_lake_medium_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A natural lake sunk into the ground, a still dark water surface in an
irregular rounded outline, a shore of wet stones, reeds and mud, a few boulders in the shallows; on cold ground frozen over with cracked
ice. Huge, fills a 4 by 3 tile area with ragged corners, about 4 units long and 3 wide, flat, the shore at most 0.2 units high.
```

**`scenery_lake_medium_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A natural lake sunk into the ground, a still dark water surface in an irregular rounded
outline, a shore of wet stones, reeds and mud, a few boulders in the shallows; on cold ground frozen over with cracked ice. Huge, fills
a 4 by 3 tile area with ragged corners, about 4 units long and 3 wide, flat, the shore at most 0.2 units high.
```

**`scenery_lake_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A natural lake sunk into the ground, a still dark water surface in an irregular
rounded outline, a shore of wet stones, reeds and mud, a few boulders in the shallows; on cold ground frozen over with cracked ice.
Huge, fills a 4 by 3 tile area with ragged corners, about 4 units long and 3 wide, flat, the shore at most 0.2 units high.
```

#### `scenery.lake.large` · footprint `.BBB./BBBBB/BBBBB/.BBB.`

**`scenery_lake_large_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A large natural lake sunk into the ground, a still dark water surface in an
irregular outline with one small rocky islet, a shore of wet stones, reeds and mud; on cold ground frozen over with cracked ice. Huge,
fills a 5 by 4 tile area with ragged corners, about 5 units long and 4 wide, flat, the shore at most 0.2 units high.
```

**`scenery_lake_large_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A large natural lake sunk into the ground, a still dark water surface in an irregular
outline with one small rocky islet, a shore of wet stones, reeds and mud; on cold ground frozen over with cracked ice. Huge, fills a 5
by 4 tile area with ragged corners, about 5 units long and 4 wide, flat, the shore at most 0.2 units high.
```

**`scenery_lake_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A large natural lake sunk into the ground, a still dark water surface in an irregular
outline with one small rocky islet, a shore of wet stones, reeds and mud; on cold ground frozen over with cracked ice. Huge, fills a 5
by 4 tile area with ragged corners, about 5 units long and 4 wide, flat, the shore at most 0.2 units high.
```

#### `scenery.crater.medium` · footprint `BB./BBB/.BB`

**`scenery_crater_medium_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. An old impact crater: a shallow bowl sunk into the ground with a raised broken rim of earth and
shattered stone, rubble and blackened debris inside. Huge, fills a 3 by 3 tile area with ragged corners, about 3 units wide, the rim at
most 0.4 units high.
```

**`scenery_crater_medium_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. An old impact crater: a shallow bowl sunk into the ground with a
raised broken rim of earth and shattered stone, rubble and blackened debris inside. Huge, fills a 3 by 3 tile area with ragged corners,
about 3 units wide, the rim at most 0.4 units high.
```

**`scenery_crater_medium_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. An old impact crater: a shallow bowl sunk into the ground with a raised broken
rim of earth and shattered stone, rubble and blackened debris inside. Huge, fills a 3 by 3 tile area with ragged corners, about 3 units
wide, the rim at most 0.4 units high.
```

#### `scenery.crater.large` · footprint `.BB./BBBB/BBBB/.BB.`

**`scenery_crater_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A great impact crater: a wide bowl sunk into the ground with a raised broken rim, a shattered
rock at its centre, rubble and blackened debris on its slopes. Huge, fills a 4 by 4 tile area with ragged corners, about 4 units wide,
the rim at most 0.5 units high.
```

**`scenery_crater_large_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A great impact crater: a wide bowl sunk into the ground with a raised
broken rim, a shattered rock at its centre, rubble and blackened debris on its slopes. Huge, fills a 4 by 4 tile area with ragged
corners, about 4 units wide, the rim at most 0.5 units high.
```

**`scenery_crater_large_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A great impact crater: a wide bowl sunk into the ground with a raised broken
rim, a shattered rock at its centre, rubble and blackened debris on its slopes. Huge, fills a 4 by 4 tile area with ragged corners,
about 4 units wide, the rim at most 0.5 units high.
```

#### `scenery.volcano.medium` · footprint `.BB./BBBB/BBBB/.BB.`

**`scenery_volcano_medium_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A volcano: a steep cone of black basalt and cinders with a broken
crater at the top glowing with lava, lava channels running down one side, smoke-stained rock. Huge, fills a 4 by 4 tile area with ragged
corners, about 4 units wide and up to 3 units tall.
```

#### `scenery.volcano.large` · footprint `.BBB./BBBBB/BBBBB/BBBBB/.BBB.`

**`scenery_volcano_large_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A great volcano: a broad cone of black basalt with a wide glowing
crater at the top, a smaller vent on its flank, rivers of lava running down between ridges of cooled rock. Huge, fills a 5 by 5 tile
area with ragged corners, about 5 units wide and up to 3.5 units tall.
```

#### `scenery.ice-ridge.medium` · footprint `BBB./.BBB`

**`scenery_ice-ridge_medium_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A ridge of pressed glacier ice: tilted blue-white slabs and shards pushed up in a long
uneven line, snow drifted against them, sharp edges catching the light. Huge, fills a 4 by 2 tile strip that steps once, about 4 units
long, 2 wide and up to 1.2 units tall.
```

#### `scenery.ice-ridge.large` · footprint `BBB../.BBBB/...BB`

**`scenery_ice-ridge_large_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A long ridge of pressed glacier ice: tilted blue-white slabs and shards in a winding
line, one tall spire, snow drifted against them, cracks of deep blue. Huge, fills a 5 by 3 tile strip that winds, about 5 units long, 3
wide and up to 1.5 units tall.
```

#### `scenery.dune.medium` · footprint `BBB../.BBBB`

**`scenery_dune_medium_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A ridge of wind-blown sand dunes: two crests in a long uneven line, one side a smooth slope, the
other a steep slip face, ripples on the surface. Huge, fills a 5 by 2 tile strip that steps once, about 5 units long, 2 wide and up to
0.8 units tall.
```

#### `scenery.dune.large` · footprint `BBB.../.BBBB./...BBB`

**`scenery_dune_large_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A long ridge of wind-blown sand dunes: three crests in a winding line, smooth windward slopes
and steep slip faces, ripples and a half-buried weathered stone. Huge, fills a 6 by 3 tile strip that winds, about 6 units long, 3 wide
and up to 1 unit tall.
```

#### `scenery.pillars.medium` · footprint `B.B/BBB/B.B`

**`scenery_pillars_medium_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of cave pillars: thick columns of flowstone where stalactites met stalagmites, of
different girths, joined at their feet by rough rock, a few broken stumps between them. Huge, fills a 3 by 3 tile area with gaps, about
3 units wide and up to 2 units tall.
```

**`scenery_pillars_medium_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A cluster of cave pillars: thick columns of flowstone where
stalactites met stalagmites, of different girths, joined at their feet by rough rock, a few broken stumps between them. Huge, fills a 3
by 3 tile area with gaps, about 3 units wide and up to 2 units tall.
```

#### `scenery.pillars.large` · footprint `B.BB/BBBB/BB.B`

**`scenery_pillars_large_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A grove of cave pillars: many columns of flowstone of different girths and heights, some broken
off, joined at their feet by rough rock and fallen stalactites. Huge, fills a 4 by 3 tile area with gaps, about 4 units long, 3 wide and
up to 2 units tall.
```

**`scenery_pillars_large_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A grove of cave pillars: many columns of flowstone of
different girths and heights, some broken off, joined at their feet by rough rock and fallen stalactites. Huge, fills a 4 by 3 tile area
with gaps, about 4 units long, 3 wide and up to 2 units tall.
```

#### `scenery.mire.medium` · footprint `.BBB/BBBB/BB..`

**`scenery_mire_medium_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A mire: a patch of black bog water and soft mud in an irregular outline, tussocks of
coarse grass, rotting stumps and a dead tree leaning over it, scum on the water. Huge, fills a 4 by 3 tile area with ragged corners,
about 4 units long, 3 wide, low, the stumps at most 0.6 units tall.
```

#### `scenery.mire.large` · footprint `.BBB./BBBBB/BB.BB`

**`scenery_mire_large_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A wide mire: pools of black bog water and soft mud joined by channels, tussocks of coarse
grass, rotting stumps, a half-sunk dead tree and bubbles on the water. Huge, fills a 5 by 3 tile area with ragged corners, about 5 units
long, 3 wide, low, the stumps at most 0.6 units tall.
```

## Battle obstacles

The battlefield places **small** (2 × 2 cells, 1 × 1 unit, 1/8 cover) and **big** (3 × 3 cells, 1.5 × 1.5 units, 1/4 cover) obstacles
and **cliffs** (2 cells wide, 6–12 cells long). The camera is much closer than on the map: more detail, and the same family look as the
ground the battle is fought on. One model per kind and family, named `obstacle_<kind>_<family>.glb`.

### `small` · 1 × 1 unit, up to 0.8 tall

**`obstacle_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a
thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick
tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree stump
or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree
stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a
thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A single battlefield obstacle filling a 1 by 1 unit square: a heavy
boulder, a thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree stump
or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A single battlefield obstacle filling a 1 by 1 unit square: a
heavy boulder, a thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

### `big` · 1.5 × 1.5 units, up to 1.2 tall

**`obstacle_big_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile
of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big
rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks, a
fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks,
a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of
big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A single large battlefield obstacle filling a 1.5 by 1.5 unit square:
a pile of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks, a
fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A single large battlefield obstacle filling a 1.5 by 1.5 unit
square: a pile of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

### `cliff` · 1 unit long, 1 wide, up to 1.5 tall

**`obstacle_cliff_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. One straight modular section of a low rock ridge, 1 unit long and 1 wide,
steep rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky
sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky sides,
both ends cut clean to join the next section.
```

**`obstacle_cliff_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky
sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep
rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. One straight modular section of a low rock ridge, 1 unit long and 1
wide, steep rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky sides,
both ends cut clean to join the next section.
```

**`obstacle_cliff_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. One straight modular section of a low rock ridge, 1 unit long
and 1 wide, steep rocky sides, both ends cut clean to join the next section.
```

### `crater` · 1.5 × 1.5 units, flat

**`obstacle_crater_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A shallow scorched crater in the ground, a raised broken rim of earth and
stones, charred debris inside, very low.
```

**`obstacle_crater_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A shallow scorched crater in the ground, a raised broken rim of earth and stones,
charred debris inside, very low.
```

**`obstacle_crater_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred debris
inside, very low.
```

**`obstacle_crater_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred
debris inside, very low.
```

**`obstacle_crater_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A shallow scorched crater in the ground, a raised broken rim of earth and
stones, charred debris inside, very low.
```

**`obstacle_crater_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A shallow scorched crater in the ground, a raised broken rim of earth
and stones, charred debris inside, very low.
```

**`obstacle_crater_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred debris
inside, very low.
```

**`obstacle_crater_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A shallow scorched crater in the ground, a raised broken rim
of earth and stones, charred debris inside, very low.
```

## Scatter debris

Small non-blocking props scattered over open ground for life, one model each, the same in every family. The map's ground clutter
(ADR-425) places `tufts`, `pebbles`, `flowers`, `reeds` and `bones` by terrain, tens of thousands on a large map, as placeholder shapes
today: about 0.1–0.5 units, **50–300 triangles**, in light neutral colours, since the game tints each piece to its ground. The others
may go on free tiles and the battlefield's edge *(proposal: not placed yet)*: about 0.3–0.6 units, 200–800 triangles.

**`scatter_pebbles.glb`** · ground clutter

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A small loose cluster of pebbles and two flat
stones. Light neutral colours: the game tints it to the ground it lies on.
```

**`scatter_tufts.glb`** · ground clutter

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A few clumps of tall wild grass and seed heads.
Light neutral colours: the game tints it to the ground it lies on.
```

**`scatter_flowers.glb`** · ground clutter

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A single small wildflower plant, a few leaves and
three open blossoms on short stems. Light neutral colours: the game tints it to the ground it lies on.
```

**`scatter_reeds.glb`** · ground clutter

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A small clump of tall thin reeds and two
cattails, leaning slightly. Light neutral colours: the game tints it to the ground it lies on.
```

**`scatter_bones.glb`** · ground clutter

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A single long bleached bone and a few small bone
splinters lying flat. Light neutral colours: the game tints it to the ground it lies on.
```

**`scatter_log.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A short moss-covered fallen log, split at one
end.
```

**`scatter_stump.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A low cut tree stump with axe marks and a few
mushrooms.
```

**`scatter_cart.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A broken wooden cart lying on its side, one wheel
off.
```

**`scatter_barrels.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Two old wooden barrels and a broken crate.
```

**`scatter_weapons.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A rusted sword stuck in the ground beside a
dented shield.
```

**`scatter_skull.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A large horned animal skull half sunk in the
ground.
```

**`scatter_stones.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Three weathered standing stones in a short row,
one fallen.
```

**`scatter_signpost.glb`** · free tiles and the battlefield's edge

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A leaning wooden signpost with two blank boards.
```

## Materials

Shared tileable materials for the models, so pieces of one family match; 2048 px, saved as `mat_<id>.png` and its maps.

**`mat_bark-oak.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: thick deeply furrowed dark grey-brown oak bark, green moss in the furrows.
```

**`mat_bark-pine.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: reddish-brown pine bark in flaking plates, resin streaks.
```

**`mat_bark-dead.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bark: bare silver-grey dead wood, cracked and split along the grain, a few peeling strips of dark bark.
```

**`mat_foliage.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Foliage: a dense mass of small green leaves in clumps with lighter sunlit tips, for a tree crown seen from above, with an
alpha mask at the leaf edges.
```

**`mat_rock-grey.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: weathered grey granite, rough and fractured, green moss and yellow lichen patches.
```

**`mat_rock-ochre.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: warm ochre and tan sandstone, layered, orange lichen crusts.
```

**`mat_rock-basalt.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: black basalt with a ropy surface, fine red-glowing cracks (also as an emissive map).
```

**`mat_rock-slate.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Rock: wet blue-grey slate with violet mineral veins and a slight sheen.
```

**`mat_masonry.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Masonry: old fitted grey stone blocks with worn edges, dark mortar joints, moss and stains running down.
```

**`mat_bone.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Bone: bleached weathered bone, fine cracks, yellowed in the hollows.
```

**`mat_ice-snow.png`**

```text
Seamless tileable PBR material seen straight on, evenly lit with flat ambient light, no shadows, no perspective, rich natural colour,
crisp detail, covering about 2 by 2 metres of surface. Albedo without lighting, with matching normal, roughness, ambient occlusion and
height maps. Snow cover: clean packed snow with blue shade, to lie on top surfaces.
```

## After generating

1. Look at each piece from above at the map's angle at 30 px a tile: one clear shape, readable against its family's grounds.
2. Check the footprint, the height and the triangle budget; check that a model of one family sits naturally on all its grounds.
3. Put the scenery of one kind side by side across families: the same shape, each in its family's look.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/models/scenery/` (the map draws a row's model as soon as its file is there, the
   nearest family's on grounds not drawn; pictures inside the file go beside it in `textures/`, at most 1024 px), `models/obstacles/` and
   `textures/materials/` *(proposal)*, and add a line to each folder's `CREDITS.md` with the tool and its licence terms.
