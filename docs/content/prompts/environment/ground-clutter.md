# Ground clutter

Prompts for the **walkable terrain clutter**: the tiny pieces the map scatters over open ground for life (RMG-20, ADR-425), pebbles,
bones, ash, shells and the like (the plants are the nature packs', ADR-554). They never block: heroes walk over them, and nothing of them is kept in the map or the game.
Part of the [environment prompts](../environment-prompts.md): read its [Use a prompt](../environment-prompts.md#use-a-prompt) first;
the clutter has its own negative prompt, style sentences and output below, since it must read as part of the ground and not as a piece
of scenery.

## Negative prompt

**`CLUTTER-NEG`** (every clutter piece):

```text
ground plane, terrain skirt, base slab, water surface, people, animals, text, logos, modern objects, cartoon, toy, low-poly flat
shading, floating parts, tall upright shape, large solid mass, glowing, shiny metal, gold, gems, crystals, coins, chest, crate, weapon,
tool, another game's design
```

## Shared wording

Every clutter prompt opens with the same style sentences ("Game-ready 3D model of one tiny piece of ground clutter…") and closes with
one of four size sentences ("Tiny, within a 0.3 by 0.3 unit square and at most 0.08 / 0.2 / 0.3 / 0.5 units tall."); the shared pieces
add the tint sentence ("Light neutral colours…"). They are repeated verbatim so each block is ready to paste; a change to one is made
in every block that has it (search for its first words).

## Output

- **Size**: within **0.3 × 0.3 units** (a tile is 1 unit) and at most the height its size sentence gives: 0.08 for what lies
  flat, 0.2 or 0.3 for low plants, 0.5 only for reeds, rushes and cattails. `GroundClutter` puts a piece up to 0.3 tiles from its
  tile's centre and sizes it 0.7–1.3, so a 0.3-unit piece at its largest stays on its tile.
- **Origin** at the centre of its base on the ground, Y up. The game turns every piece at random about Y: no front, right from every
  side.
- **Model**: glTF binary, **50–300 triangles**, one material; one 256 px texture set (albedo, normal, ORM) or vertex colours. Blades,
  petals, fronds and needles may be a few alpha-cut cards. No animation.
- **Drawn** tens of thousands a map, only near the camera and **without shadows**: occlusion baked in, nothing that needs a cast
  shadow to read.
- **Readability**: at 30 px a tile a piece is 5–10 px, a fleck of colour and texture, so its look from above carries it. It must
  never read as a map object: nothing shiny, golden or gem-like (resources and treasure are objects), nothing tall or solid enough to
  look like it blocks.
- **Colour**: the shared pieces in light neutral colours (the game tints them to the ground, `Palette.ForClutter`); a terrain's own
  pieces in their natural colour, a shade apart from the ground (lighter or darker, never its tone) and never brighter or more
  saturated than the map objects. The game varies each piece's brightness a little.
- **Stones** only on grounds whose texture has them (rough, highlands, beach, shallow water's bottom, rocky ground; see
  [Tell them apart](../terrain-texture-prompts.md#tell-them-apart)): elsewhere the pieces are plants, litter, ash, shells and the like.
- **Names**: the shared pieces `clutter_<id>.glb` (`clutter_tufts.glb`); a terrain's own `clutter_<terrain>_<piece>.glb`, the
  terrain id with hyphens (`clutter_forest-floor_fern.glb`, `clutter_shallow-water_rushes.glb`). Files go in
  `src/Godot/EternalWars.Godot.Assets/models/clutter/` *(proposal)*, with a line in its `CREDITS.md`.

## Shared pieces

The stony kinds `GroundClutter` places where a ground has no piece of its own: `pebbles` and `bones`, one model each, the same on every
ground, tinted by the game. The plants (tufts, flowers, reeds and litter) are the nature packs' models, chosen by ground from the
nature catalog (ADR-554; [development.md](../../../technical/development.md#nature-models)), and have no prompt here.

**`clutter_pebbles.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small loose cluster of pebbles and two flat stones. Tiny, within a 0.3 by 0.3
unit square and at most 0.08 units tall. Light neutral colours: the game tints it to the ground it lies on.
```

**`clutter_bones.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A single long bleached bone and a few small bone splinters lying flat. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall. Light neutral colours: the game tints it to the ground it lies on.
```

## Pieces by terrain

The stony and mineral pieces of each ground that has them, made for that ground's look ([terrain-texture-
prompts.md](../terrain-texture-prompts.md)); the view draws them among the ground's pebbles. Grass, forest floor and swamp have only
plants. Water and rock have no clutter.

| Terrain | Pieces |
|---|---|
| [Highlands](#highlands) | `slab` |
| [Dirt](#dirt) | `clods`, `molehill` |
| [Rough](#rough) | `stones`, `gravel` |
| [Wasteland](#wasteland) | `salt`, `charred` |
| [Cursed lands](#cursed-lands) | `ash` |
| [Snow](#snow) | `crust` |
| [Ice](#ice) | `shards`, `snow-dust`, `hoarfrost` |
| [Lava](#lava) | `cinders`, `obsidian`, `slag` |
| [Subterranean](#subterranean) | `silt` |
| [Sand](#sand) | `shells` |
| [Beach](#beach) | `driftwood`, `shells`, `shingle` |
| [Shallow water](#shallow-water) | `stone` |
| [Rocky ground](#rocky-ground) | `grit` |

### Highlands

Cool colours, never grass's warm yellow-green; grey slabs are the highlands' own stone.

**`clutter_highlands_slab.glb`** · cool blue-green moorland turf

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat light-grey stone slab barely rising above the turf, rounded worn edges,
spots of pale lichen and a fringe of blue-green turf around it. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Dirt

No stones, no grass and no water: what bare fertile soil shows.

**`clutter_dirt_clods.glb`** · dark crumbly fertile soil

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few crumbly clods of dark coffee-brown loam turned up by a hoof, matte and
just moist. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_dirt_molehill.glb`** · dark crumbly fertile soil

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small low molehill of fresh crumbly dark brown loam, a soft round heap of fine
crumbs, matte. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Rough

Pale cream and buff limestone, never dark grey (rock's) nor ochre.

**`clutter_rough_stones.glb`** · pale limestone broken stony ground

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Three angular broken limestone pieces in pale cream and buff, their faces
finely pitted by rain, the largest with a faint patch of pale grey-green lichen, chalky cream grit at their feet. Tiny, within a
0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_rough_gravel.glb`** · pale limestone broken stony ground

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small fan of chalky cream limestone gravel and grit with two flat buff stone
chips.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Wasteland

Almost bare ground: sparse, dry and burnt pieces, no stones.

**`clutter_wasteland_salt.glb`** · pale bone-yellow cracked hardpan

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat crust of bright white salt curling up at the edges in thin flaky plates.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_wasteland_charred.glb`** · pale bone-yellow cracked hardpan

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. The charred black stump of a burnt shrub with a few burnt twigs, a little grey
ash at its foot. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

### Cursed lands

Cold, dead and nearly colourless like Necropolis' art: never glowing (the town's), no purple or green, no cartoon skulls.

**`clutter_cursed-lands_ash.glb`** · charcoal ashen soil under grey ash

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small drift of pale ash-grey ash with one splinter of bleached bone half
buried in it. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Snow

Each piece shows dark against the brightest ground, or casts a blue-shaded shape on it.

**`clutter_snow_crust.glb`** · bright wind-packed snow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few broken plates of wind crust, tilted against each other, light blue shade in
the cracks. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Ice

Matte and frosted, never glass-clear or shiny.

**`clutter_ice_shards.glb`** · pale cyan lake ice

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few flat shards of pale cyan ice pushed up along a pressure crack, frosted
matte edges, snow dust at their feet. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_ice_snow-dust.glb`** · pale cyan lake ice

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A thin wind-blown streak of white snow dust lying on the ice, thicker at one end.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_ice_hoarfrost.glb`** · pale cyan lake ice

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small rosette of white hoarfrost feathers grown on a frozen brown dead leaf.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Lava

The ground's cracks glow faintly; the pieces hardly do (a dull ember at most), no flames, no smoke and no yellow.

**`clutter_lava_cinders.glb`** · black basalt crust with obsidian and faint glowing cracks

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small heap of black porous cinders, one with a faint dull ember-orange core.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_lava_obsidian.glb`** · black basalt crust with obsidian and faint glowing cracks

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few flat chips of glossy black obsidian volcanic glass half sunk in the crust,
sharp glassy edges, dark and not sparkling. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_lava_slag.glb`** · black basalt crust with obsidian and faint glowing cracks

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A twisted drip of cooled black slag, ropy and wrinkled, a dull red glint deep in
one crack. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

### Subterranean

Cold blue-greys and pale fungus, no warm tones, no crystals (a resource) and no glow.

**`clutter_subterranean_silt.glb`** · wet blue-grey cavern flowstone

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat fan of pale grey cave silt with a few thin flakes of slate lying on it.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Sand

Almost nothing else on the sand: sparse pieces, no stones and no grass carpet.

**`clutter_sand_shells.glb`** · golden wind-rippled desert sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few tiny pale shell fragments and one spiral snail shell half buried in sand.
Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Beach

A northern shore, never tropical: wrack, driftwood, shells and its own shingle.

**`clutter_beach_driftwood.glb`** · pale grey shingle and wet slate sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A short stick of bleached grey driftwood, smoothed and rounded by the sea. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_beach_shells.glb`** · pale grey shingle and wet slate sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few white cockle shells and two slate-blue mussel shells lying open. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_beach_shingle.glb`** · pale grey shingle and wet slate sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small heap of rounded shingle pebbles in pale grey, beige and white, one darker
slate one. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Shallow water

Plants rise from the bottom and stand out of the water; the model has no water surface of its own.

**`clutter_shallow-water_stone.glb`** · clear amber-green water over golden sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A smooth rounded golden-brown stone, its lower half wet and darker with a fringe
of green water weed. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

### Rocky ground

Dragon Utopia's plateau: grit, lichen and sparse dry tufts on bare stone.

**`clutter_rocky-ground_grit.glb`** · dark speckled granite slabs

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small fan of fine grit and dark granite chips gathered in a joint, flecks of
pale feldspar. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

## After generating

1. Look at each piece from above at the map's angle at 30 px a tile, scattered on its terrain's texture: a fleck that belongs to
   the ground, never an object to click.
2. Check the size, the height and the triangle budget; turn it about Y: no side looks wrong.
3. Put a terrain's pieces and the shared ones it gets side by side on that ground: one look, none brighter than the ground's objects.
