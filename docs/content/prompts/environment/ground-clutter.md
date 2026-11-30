# Ground clutter

Prompts for the **walkable terrain clutter**: the tiny pieces the map scatters over open ground for life (RMG-20, ADR-425), grass,
flowers, litter, ash, shells and the like. They never block: heroes walk over them, and nothing of them is kept in the map or the game.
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

The five kinds `GroundClutter` places today, by terrain, as placeholder shapes (a cone, a flat stone, a cup, a stalk, a bar): `tufts`,
`pebbles`, `flowers`, `reeds` and `bones`. One model each, the same on every ground, tinted by the game.

**`clutter_tufts.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few clumps of tall wild grass and seed heads. Tiny, within a 0.3 by 0.3 unit
square and at most 0.3 units tall. Light neutral colours: the game tints it to the ground it lies on.
```

**`clutter_pebbles.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small loose cluster of pebbles and two flat stones. Tiny, within a 0.3 by 0.3
unit square and at most 0.08 units tall. Light neutral colours: the game tints it to the ground it lies on.
```

**`clutter_flowers.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A single small wildflower plant, a few leaves and three open blossoms on short
stems. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall. Light neutral colours: the game tints it to the ground it lies
on.
```

**`clutter_reeds.glb`**

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small clump of tall thin reeds and two cattails, leaning slightly. Tiny, within
a 0.3 by 0.3 unit square and at most 0.5 units tall. Light neutral colours: the game tints it to the ground it lies on.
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

Three or four pieces of its own for each walkable terrain with clutter, made for that ground's look ([terrain-texture-
prompts.md](../terrain-texture-prompts.md)) *(proposal: the view does not place them yet)*. Each would join its terrain's kinds in
`GroundClutter.Look` and take most of the share the shared pieces have there, the shared pebbles above all on grass, forest floor,
dirt, sand and swamp, whose textures keep stone-free. Water and rock have no clutter.

| Terrain | Pieces |
|---|---|
| [Grass](#grass) | `clover`, `dandelions`, `seedheads` |
| [Forest floor](#forest-floor) | `fern`, `twigs`, `toadstools`, `root` |
| [Highlands](#highlands) | `heather`, `slab`, `harebells`, `thistle` |
| [Dirt](#dirt) | `clods`, `straw`, `molehill` |
| [Rough](#rough) | `stones`, `shrub`, `gravel` |
| [Wasteland](#wasteland) | `stubble`, `salt`, `charred`, `tumbleweed` |
| [Cursed lands](#cursed-lands) | `stalks`, `mould`, `ash` |
| [Snow](#snow) | `grass-tips`, `crust`, `twig` |
| [Ice](#ice) | `shards`, `snow-dust`, `hoarfrost` |
| [Lava](#lava) | `cinders`, `obsidian`, `slag` |
| [Subterranean](#subterranean) | `fungus`, `stumps`, `silt` |
| [Sand](#sand) | `shells`, `succulent`, `branch` |
| [Beach](#beach) | `wrack`, `driftwood`, `shells`, `shingle` |
| [Swamp](#swamp) | `sedge`, `cattails`, `rotwood`, `pitchers` |
| [Shallow water](#shallow-water) | `rushes`, `lily-pads`, `arrowhead`, `stone` |
| [Rocky ground](#rocky-ground) | `grit`, `lichen`, `tuft` |

### Grass

No stones and no dead grass: the meadow's own flowers and seed heads.

**`clutter_grass_clover.glb`** · lush emerald meadow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A low patch of clover, round trefoil leaves a shade lighter and bluer green than
the meadow, two small white clover heads. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_grass_dandelions.glb`** · lush emerald meadow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat rosette of toothed dandelion leaves with two bright yellow flower heads
and one white seed puff on short stems. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_grass_seedheads.glb`** · lush emerald meadow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Three slender stems of wild meadow grass with feathery seed heads bowing in the
wind, straw-gold tips over fresh green stalks. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

### Forest floor

No stones and no large mushrooms (Dungeon's): litter, moss, ferns and the grey rot of the dying forest.

**`clutter_forest-floor_fern.glb`** · russet leaf litter and bright moss

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A young fern of four arching fronds, bright fresh green, one frond still curled
tight at its tip. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

**`clutter_forest-floor_twigs.glb`** · russet leaf litter and bright moss

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few fallen twigs and one pine cone lying on a small heap of russet and copper
leaves. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_forest-floor_toadstools.glb`** · russet leaf litter and bright moss

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Three small toadstools with brown caps on a cushion of bright green moss, the
smallest grey and rotting. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_forest-floor_root.glb`** · russet leaf litter and bright moss

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A short arch of gnarled tree root breaking the surface, dark bark under a coat of
bright green moss, pale grey rot with fine fungal threads at one end. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units
tall.
```

### Highlands

Cool colours, never grass's warm yellow-green; grey slabs are the highlands' own stone.

**`clutter_highlands_heather.glb`** · cool blue-green moorland turf

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small round cushion of flowering heather, muted dusky mauve blossoms on wiry
woody stems, a little rust-brown at the base. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_highlands_slab.glb`** · cool blue-green moorland turf

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat light-grey stone slab barely rising above the turf, rounded worn edges,
spots of pale lichen and a fringe of blue-green turf around it. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_highlands_harebells.glb`** · cool blue-green moorland turf

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A tuft of fine cool blue-green grass with three pale blue bellflowers nodding on
thin stems. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

**`clutter_highlands_thistle.glb`** · cool blue-green moorland turf

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A low spiny thistle rosette, silvery blue-green leaves and one purple flower
head. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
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

**`clutter_dirt_straw.glb`** · dark crumbly fertile soil

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A trampled wisp of golden straw pressed into the soil, a few loose stalks lying
across it. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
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

**`clutter_rough_shrub.glb`** · pale limestone broken stony ground

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A wiry thorny dry shrub of grey-brown twigs with a few tiny dusty olive leaves.
Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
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

**`clutter_wasteland_stubble.glb`** · pale bone-yellow cracked hardpan

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few short broken stalks of dead stubble, pale straw-yellow, bent at different
angles. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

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

**`clutter_wasteland_tumbleweed.glb`** · pale bone-yellow cracked hardpan

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small dry tumbleweed, a loose open ball of pale tan twiggy stems resting on the
ground, see-through between its stems. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

### Cursed lands

Cold, dead and nearly colourless like Necropolis' art: never glowing (the town's), no purple or green, no cartoon skulls.

**`clutter_cursed-lands_stalks.glb`** · charcoal ashen soil under grey ash

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A clump of withered black plant stalks, bent and broken, their tips ash-grey.
Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

**`clutter_cursed-lands_mould.glb`** · charcoal ashen soil under grey ash

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A low ragged crust of dead grey-white mould with tiny dry fungus cups. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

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

**`clutter_snow_grass-tips.glb`** · bright wind-packed snow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few dark dry grass tips poking up through a small soft snow drift, frost on the
blades. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_snow_crust.glb`** · bright wind-packed snow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A few broken plates of wind crust, tilted against each other, light blue shade in
the cracks. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_snow_twig.glb`** · bright wind-packed snow

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A fallen pine twig with dark green needles, frost and a little snow on top. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall.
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

**`clutter_subterranean_fungus.glb`** · wet blue-grey cavern flowstone

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A cluster of small pale cave fungus on thin stems, the caps a faint lilac white.
Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_subterranean_stumps.glb`** · wet blue-grey cavern flowstone

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Two worn stubby stalagmite stumps of wet blue-grey flowstone, rounded tops, a
thin violet mineral streak. Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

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

**`clutter_sand_succulent.glb`** · golden wind-rippled desert sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A low spiny desert succulent rosette, dusty grey-green, its leaf tips reddish.
Tiny, within a 0.3 by 0.3 unit square and at most 0.2 units tall.
```

**`clutter_sand_branch.glb`** · golden wind-rippled desert sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A sun-bleached dead branch, silver-grey and cracked, half buried in sand. Tiny,
within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

### Beach

A northern shore, never tropical: wrack, driftwood, shells and its own shingle.

**`clutter_beach_wrack.glb`** · pale grey shingle and wet slate sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A tangle of dark green-brown seaweed wrack, wet and glossy, with a few air
bladders. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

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

### Swamp

Marsh plants and rot; no neon slime.

**`clutter_swamp_sedge.glb`** · dark teal water, olive mud and muted olive duckweed

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A clump of olive and yellow-green sedge with arching blades, the tips bent over.
Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

**`clutter_swamp_cattails.glb`** · dark teal water, olive mud and muted olive duckweed

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Three cattails on tall stems with dark brown velvet heads and a few long olive
leaves. Tiny, within a 0.3 by 0.3 unit square and at most 0.5 units tall.
```

**`clutter_swamp_rotwood.glb`** · dark teal water, olive mud and muted olive duckweed

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small rotting branch half sunk in mud, covered in olive moss with two pale
bracket fungus shelves. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_swamp_pitchers.glb`** · dark teal water, olive mud and muted olive duckweed

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small cluster of carnivorous pitcher plants, green tubes veined in dark red,
their lids open. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

### Shallow water

Plants rise from the bottom and stand out of the water; the model has no water surface of its own.

**`clutter_shallow-water_rushes.glb`** · clear amber-green water over golden sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A clump of round dark green rushes standing straight up, brown seed tufts near
the tips, wet and dark at the base. Tiny, within a 0.3 by 0.3 unit square and at most 0.5 units tall.
```

**`clutter_shallow-water_lily-pads.glb`** · clear amber-green water over golden sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. Two or three round water-lily pads lying flat, glossy green with notched edges,
one closed white flower bud. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_shallow-water_arrowhead.glb`** · clear amber-green water over golden sand

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A small water plant with arrow-shaped leaves on thick stems and a short spike of
small white three-petalled flowers. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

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

**`clutter_rocky-ground_lichen.glb`** · dark speckled granite slabs

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A flat round rosette of pale grey-green lichen on a low chip of speckled dark
granite, a rusty ochre stain beside it. Tiny, within a 0.3 by 0.3 unit square and at most 0.08 units tall.
```

**`clutter_rocky-ground_tuft.glb`** · dark speckled granite slabs

```text
Game-ready 3D model of one tiny piece of ground clutter for a turn-based strategy game's map, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, rich natural colour. Low and loose with a soft irregular outline from above, it lies on open
walkable ground and reads as part of the ground, never as an obstacle or an item to pick up; flat bottom sitting on the ground, no
ground plane, no base slab, no characters, no lights. A sparse wiry tuft of dry grass growing out of a crack, pale straw blades
windswept to one side. Tiny, within a 0.3 by 0.3 unit square and at most 0.3 units tall.
```

## After generating

1. Look at each piece from above at the map's angle at 30 px a tile, scattered on its terrain's texture: a fleck that belongs to
   the ground, never an object to click.
2. Check the size, the height and the triangle budget; turn it about Y: no side looks wrong.
3. Put a terrain's pieces and the shared ones it gets side by side on that ground: one look, none brighter than the ground's objects.
