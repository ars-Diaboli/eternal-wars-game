# Map object prompts (for a 3D-generating model)

Prompts for the adventure map's **pickups and one-time loot**: the six resource piles, the treasure chest, the Mage's chest, Pandora's
box, the artifacts lying on the map, the campfire, the supply crates, the traveler's wagon and the corpse; all one-tile objects from
`BuiltInMapObjects`. For a text-to-3D or image-to-3D model (or a concept-art pass first). The designs are original.

## Use a prompt

Every model below is **one ready block** under its file name: copy the block whole into the model, as it is, and where the model takes
a negative prompt paste `OBJ-NEG`. Save the result under that file name, to the size and budget under [Output](#output). The **Avoid**
notes are for checking the result; they are not pasted. Do not paraphrase the blocks.

A pickup looks the same on every ground, so each has **one model** (no ground families, unlike the scenery in
[environment-prompts.md](environment-prompts.md)).

**Shared wording**: every block opens with the same style sentences ("Game-ready 3D model of a small treasure lying on the adventure
map…") and ends with the same size sentence ("Small, fits inside a 1 by 1 tile square…"). They are repeated verbatim so each block is
ready to paste; a change to one of them must be made in every block that has it (search for its first words).

## Negative prompt

**`OBJ-NEG`** (every model):

```text
ground plane, terrain skirt, base slab, grass around it, people, animals, text, logos, modern objects, cartoon, toy, chibi, low-poly flat
shading, plastic, thin spindly parts, floating parts, perfectly symmetric, another game's design
```

## Output

- **Footprint**: one tile; the piece stays inside a **0.8 × 0.8 unit square** centred on the tile (1 tile = 1 Godot unit, about 2 m),
  origin at that centre on the ground, Y up, the bottom flat at Y = 0. No ground of its own, except where a block names it (the
  campfire's ash ring).
- **Height**: at most **0.6 units** (the wagon 0.9), so a hero beside it and the tiles behind stay in sight.
- **Readability**: the camera looks down 15–30° from vertical and turns ±45°, so the **top-down outline and colour** carry the piece; it
  reads as one shape at 30 px a tile. A pickup must tell itself apart from the scenery at a glance: **warmer, brighter and more
  saturated** than the land and the rocks around it, with one small bright highlight (a coin's glint, a crystal's facet, a lock).
- **Same family as the icons**: each resource pile is the 3D heap of its icon in [icon-prompts.md](icon-prompts.md#resources) (the
  sun-stamped coins, the six-log pyramid, the rust-streaked ore, the rose-red crystals, the silver in glass, the yellow sulfur).
- **Model**: state the [triangle cap at the final pickup scale](../../technical/geometry.md#authoring-limits)
  at 2560 × 1440. Review triangles below 2 px² at travel zoom.
  Use glTF binary, PBR metal-roughness and one 1024 px texture set
  (albedo, normal, ORM) and an **emissive** map only where a block asks for a glow (embers, crystal, runes, a relic's light). No
  animation: the game adds fire, smoke, sparkle and bobbing.
- **Names**: `object_<id>.glb`, the definition id with its dots as underscores: `object_pile_gold.glb`, `object_chest.glb`,
  `object_loot_campfire.glb`, `object_artifact_minor.glb`, `object_pandoras-box.glb`.

**Avoid** on every piece: a scene (several objects at once), anything over the height, a piece wider than its square, a ground disc.

## Resource piles

A pile is picked up whole by the first hero to step on it (`pile.<resource>`, ADR-068). Each is a generous heap, clearly more than one
icon's worth, low and wide.

**`object_pile_gold.glb`** · `pile.gold`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Several uneven stacks rising out of a spill of overlapping coins. A worn eight-ray sun stands proud of each recessed field. Warm yellow gold with soft amber reflections and restrained rim highlights. No pouch.
```

**`object_pile_lumber.glb`** · `pile.lumber`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Six unbound logs in three tiers of three, two and one. Stagger the saw cuts. Show rough bark, broken branch collars, pale sapwood and eccentric growth rings.
```

**`object_pile_ore.glb`** · `pile.ore`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A jagged heap of fractured iron ore. Follow a fresh silver seam across the broken crown, with dull dark rock and rusty inclusions on either side.
```

**`object_pile_crystal.glb`** · `pile.crystal`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A glassy ruby-red crystal cluster with one leaning main shard, a tall shoulder and uneven offshoots growing from a dark mineral base. Keep cloudy fractures and red light inside the facets with narrow reflections.
```

**`object_pile_mercury.glb`** · `pile.mercury`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A round glass bottle of mirror-silver mercury with a chipped cork stopper and narrow brass bands. Leave clear glass above a dark liquid line. No handle.
```

**`object_pile_sulfur.glb`** · `pile.sulfur`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Uneven masses of sulfur with chipped faces. Break the lemon-yellow crust into porous chalk, ochre seams and a few small fragments around the base.
```

**Avoid** on the piles: a single small piece (they must read as plenty), any piece outside the square.

## Chests and boxes

**`object_chest.glb`** · `chest` (the treasure chest: gold or experience, now and then a minor artifact)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Half-open oak treasure chest with a domed lid, teal crest and worn brass fittings. Show individual coins and a few faceted jewels in shadow under the lid.
```

**`object_loot_mages-chest.glb`** · `loot.mages-chest` (artifacts and gold)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Half-open hexagonal midnight blue coffer with worn silver edges. Centre a cut blue stone on the lid's metal star. Show tied scrolls, a stoppered vial and a leather-bound book. Face the viewer like the treasure chest.
```

**`object_pandoras-box.glb`** · `pandoras-box` (anything its author put in: a blessing or a trap)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A sealed black faceted vessel with aged gold ribs and a solemn sculpted mask. A single red eye with a dark slit pupil fills the raised bezel on top. Keep the silhouette closed.
```

Keep both chests half open and Pandora’s Box sealed.

## Artifacts on the map

Match named items to their inventory art. For the [solid models](../../technical/asset-pipeline.md#named-artifacts),
keep the open ends of parchment rolls and vary the ribbons, seals and rods by spell level.
Let light catch the ridge of a blade, the wrapped grip and the lip of the axe head.
Keep the centre of a ring open under its raised setting. A glass orb sits between metal
claws or above the feet of a tripod. Check the sides of each part at both camera turns.

The shapes below are fallbacks for items without individual models. The renderer applies the
hero screen palette of treasure silver-white, minor blue, major yellow, relic orange and set
piece green. Keep the ground clear.

**`object_artifact_minor.glb`** · `artifact.minor`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A silver medallion with raised wings and a suspension loop.
```

**`object_artifact_major.glb`** · `artifact.major`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A blue orb held in intersecting metallic rings like a miniature armillary sphere.
```

**`object_artifact_relic.glb`** · `artifact.relic`

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A winged gold diadem with a large central red jewel.
```

**Avoid**: a weapon rack or a shop, the three tiers alike (each must be richer than the last), a figure wearing the items.

## Loot sites

Found by the first hero to come by (ADR-068): the campfire, the crates, the wagon and the Mage's chest vanish once taken; the corpse
stays.

**`object_loot_campfire.glb`** · `loot.campfire` (gold and one other resource)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Tall orange flames with bright cores, rising sparks and glowing embers between split, blackened logs. Build the low ring from uneven heat-stained stones with ash in the gaps. Keep the perimeter empty.
```

**`object_loot_supply-crates.glb`** · `loot.supply-crates` (two resources)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
Three square plank crates in a triangle, with iron corner straps and visible wood grain. Show separate heaps of red crystal, yellow sulfur and grey ore. One loose lid lies across the three inner rims.
```

**`object_loot_travelers-wagon.glb`** · `loot.travelers-wagon` (a minor artifact or a resource)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A weathered four-wheel wagon with twin wooden shafts. Sag the stained canvas between the hoops and tear the leading edge. Leave the barrel and rolled bedding visible through the opening.
```

**`object_loot_corpse.glb`** · `loot.corpse` (now and then a minor artifact; stays)

```text
One dark fantasy 3D map pickup, steep overhead view, weathered PBR materials, clear silhouette within a single tile.
No ground plane, pedestal, text or baked glow.
A fallen adventurer slumped diagonally on a torn burgundy cloak. Turn the helmeted skull to one side. Rest one skeletal hand on the cuirass and let the other arm fall loose. Bend one knee outwards. Leave a single rusting greave, worn boots and scraps of cloth on the bones.
```

**Avoid**: horses or oxen at the wagon, a person at the fire, gore on the corpse (bones and gear only), a tent (the lean-to is a
separate, two-tile object).

## After generating

1. Look at each piece from above at the map's angle at 30 px a tile, on grass, snow, sand and lava: one clear shape, told apart from
   the scenery and from the other pickups at a glance.
2. Check the square, the height and the triangle budget; check the emissive glow is small.
3. Put the six piles side by side beside their icons: the same material and colour each.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/models/objects/` (pictures inside the file go beside it in `textures/`, at most
   1024 px) and add a line to the folder's `CREDITS.md` with the tool and its licence terms. The map draws an object as its model as
   soon as the file is there (ADR-437); one without keeps its boxes. Then run `python tools/model-textures.py`: a model with a picture over
   256 px gets its light copy (ADR-552; [development.md](../../technical/development.md#model-texture-sets)).
