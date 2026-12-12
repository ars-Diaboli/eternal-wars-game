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
  sun-stamped coins, the roped log pyramid, the rust-streaked ore, the rose-red crystals, the silver in glass, the yellow sulfur).
- **Model**: glTF binary, PBR metal-roughness, **800–3000 triangles** (the wagon up to 5000) *(proposal)*; one 1024 px texture set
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
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A low heap of thick,
worn gold coins stamped with a sun, spilling from a split leather pouch lying on its side, a few coins standing on edge and one short
stack beside the heap; warm yellow metal, brown leather, one bright glint. Small, fits inside a 1 by 1 tile square, about 0.8 units
wide and up to 0.6 units tall.
```

**`object_pile_lumber.glb`** · `pile.lumber`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A stack of thick cut
logs laid as a low pyramid, three below and two on top, bound with two coarse ropes, a hand axe stuck in the top log; dark bark, pale
end grain with rings showing at both ends. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6 units tall.
```

**`object_pile_ore.glb`** · `pile.ore`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A heap of fist-sized
lumps of dark grey iron ore with rust-brown streaks and glinting metallic flecks, half of them in a squat wooden mining cart's box
without wheels, the rest tumbled out beside it. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6 units tall.
```

**`object_pile_crystal.glb`** · `pile.crystal`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A cluster of five pale
rose-red crystals of different heights, the tallest leaning outward, growing from a broken grey rock, two loose crystals lying beside
it; sharp facets, a soft inner glow in the emissive map. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6
units tall.
```

**`object_pile_mercury.glb`** · `pile.mercury`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Three round-bellied glass
flasks with cork stoppers, full of liquid silver that mirrors the light, standing in an open wooden crate packed with straw, a fourth
flask lying on its side beside the crate with a small silver puddle. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and
up to 0.6 units tall.
```

**`object_pile_sulfur.glb`** · `pile.sulfur`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A low mound of rough,
powdery bright-yellow sulfur crystals spilling from a torn burlap sack, a few larger crusted lumps on top, the yellow vivid against the
brown sacking. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6 units tall.
```

**Avoid** on the piles: a single small piece (they must read as plenty), any piece outside the square.

## Chests and boxes

**`object_chest.glb`** · `chest` (the treasure chest: gold or experience, now and then a minor artifact)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A sturdy wooden treasure
chest with a domed lid, dark oak planks bound with three bands of dull iron, a heavy brass lock plate in front, the lid closed; a few gold
coins lying at its foot. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6 units tall.
```

**`object_loot_mages-chest.glb`** · `loot.mages-chest` (artifacts and gold)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A tall narrow chest of
dark blue-black lacquered wood on four clawed bronze feet, its flat lid and sides inlaid with silver star patterns and engraved runes
that glow faint blue in the emissive map, a bronze clasp shaped as a closed eye; an old leather-bound book lying on the lid. Small, fits
inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6 units tall.
```

**`object_pandoras-box.glb`** · `pandoras-box` (anything its author put in: a blessing or a trap)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A cube-shaped ornate box
of black wood and tarnished gold on a low four-footed stand, every face carved with a different face mask, the lid sealed by a ring of
wax seals and a thin chain, a narrow gap under the lid leaking a pale violet light in the emissive map. Small, fits inside a 1 by 1 tile
square, about 0.8 units wide and up to 0.6 units tall.
```

**Avoid**: an open chest (the contents are a surprise), the Mage's chest looking like the treasure chest (it must read as arcane at a
glance: tall, dark blue, silver), a jewellery box (the box is heavy and ominous).

## Artifacts on the map

An artifact lying on the map shows its **tier**, not the artifact (`artifact.<tier>`; the name is on its caption and its information):
three markers, from humble to legendary. Each is a thing worth stopping for, never a chest.

**`object_artifact_minor.glb`** · `artifact.minor`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A bundle of oiled
leather and dark red cloth tied with cord, lying on a flat grey stone, its fold open at one end to show the hilt of a fine sword and the
edge of a bronze shield; one bright glint on the bronze. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6
units tall.
```

**`object_artifact_major.glb`** · `artifact.major`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A short square stone
plinth with worn carvings, on it an ornate helm and a jewelled amulet laid on a folded deep blue cloth, the gold trim and a large green
gem catching the light; the gem glows faintly in the emissive map. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up
to 0.6 units tall.
```

**`object_artifact_relic.glb`** · `artifact.relic`

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A low round altar stone of
pale ancient marble ringed with three short broken pillars, on it a crown of white gold set with a single large amber stone that glows
warm gold in the emissive map, faint runes glowing around the altar's rim. Small, fits inside a 1 by 1 tile square, about 0.8 units wide
and up to 0.6 units tall.
```

**Avoid**: a weapon rack or a shop, the three tiers alike (each must be richer than the last), a figure wearing the items.

## Loot sites

Found by the first hero to come by (ADR-068): the campfire, the crates, the wagon and the Mage's chest vanish once taken; the corpse
stays.

**`object_loot_campfire.glb`** · `loot.campfire` (gold and one other resource)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A deserted camp's fire: a
ring of blackened stones around crossed burning logs on a round bed of grey ash, glowing orange embers in the emissive map, an iron pot
on a tripod over it, a bedroll and a small open coin purse left beside the ring. Small, fits inside a 1 by 1 tile square, about 0.8
units wide and up to 0.6 units tall.
```

**`object_loot_supply-crates.glb`** · `loot.supply-crates` (two resources)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Three stacked wooden
supply crates of different sizes with rope handles and stencilled burn marks, one lid pried half open showing straw and a glint of
metal, a small barrel and a tied grain sack leaning against them. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up
to 0.6 units tall.
```

**`object_loot_travelers-wagon.glb`** · `loot.travelers-wagon` (a minor artifact or a resource)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. A small abandoned
two-wheeled traveler's cart with a patched dull red canvas cover over hoops, one wheel broken and the cart tilted onto that side, its
shafts resting on the ground, a chest and bundles showing at the open back. Small, fits inside a 1 by 1 tile square, about 0.8 units
wide and up to 0.9 units tall.
```

**`object_loot_corpse.glb`** · `loot.corpse` (now and then a minor artifact; stays)

```text
Game-ready 3D model of a small treasure lying on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim
dark fantasy, realistic PBR materials, worn but precious, rich colour that stands out from the ground. Chunky readable shapes and a clear
outline from above, flat bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. The bones of a fallen
adventurer lying in rusted mail under a torn grey cloak, a dented helm rolled aside, a broken spear across the body and a small leather
satchel still strapped at the hip; only bones, no flesh. Small, fits inside a 1 by 1 tile square, about 0.8 units wide and up to 0.6
units tall.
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
