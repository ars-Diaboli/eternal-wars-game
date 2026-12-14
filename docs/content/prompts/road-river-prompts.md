# Road and river prompts (for an image- or 3D-generating model)

Road PNGs are reference art. The game draws roads procedurally (ADR-572). River strips and joints remain in use.

Prompts for the **roads** (dirt, gravel, cobblestone) and **rivers** (clear, icy, muddy, lava) of the adventure map, and the **bridges**
where a road crosses a river. The game bends a road's strip along a smooth line through its tiles, round at each turn and wavering a
little on straight stretches (ADR-482), and puts the road's round **joint** over every fork and end; a river's strip runs straight from
tile to tile with its joint over every bend, fork and end (ADR-428). So a strip is drawn straight: the game does the bending. Each road and river reads at a glance from the map's
camera, and sits on any terrain ([terrain-texture-prompts.md](terrain-texture-prompts.md)) without fighting it.

## Use a prompt

Every road, river, joint and bridge below is **one ready block** under its file name: copy the block whole into the model, as it is, and
where the model takes a negative prompt paste `PATH-NEG` (`JOINT-NEG` for a joint, `BRIDGE-NEG` for a bridge). Save the result under
that file name, as under [Output](#output). The **Signature** and **Avoid** notes are for checking the result; they are not pasted. Do
not paraphrase the blocks.

**Shared wording**: every road and river prompt opens with the same strip sentences ("Seamless strip texture for a strategy game map…"),
every joint prompt with the same patch sentences ("Round patch texture for a strategy game map…"), every bridge prompt with the same
model sentences ("Game-ready 3D model of a short bridge…"). They are repeated verbatim so each block is ready to paste; a change to them
must be made in every block of their kind.

## Negative prompt

**`PATH-NEG`** (every road and river):

```text
perspective, horizon, curve, bend, fork, crossing, straight ruler edges, visible seam at the top or bottom, cast shadows, sun glare,
grass verge, surrounding terrain, people, carts, animals, footprints in a line, text, logos, watermark, modern asphalt, tyre tracks,
road markings, pixel art, blurry, dull washed-out colour
```

**`JOINT-NEG`** (every joint):

```text
perspective, horizon, a straight path, a strip, stripes or rows running one way, wheel ruts in one direction, square outline, hard
circle edge, cast shadows, sun glare, grass verge, surrounding terrain, people, carts, animals, text, logos, watermark, pixel art,
blurry, dull washed-out colour
```

**`BRIDGE-NEG`** (every bridge):

```text
modern bridge, steel girders, suspension cables, railings with fine detail, tall arches, towers, water, terrain, people, cartoon, toy,
low-poly flat shading, thin spindly parts
```

## Output

- **Strips**: a tall picture (width across the path, length along it), PNG with alpha: albedo (sRGB) with the edges' transparency in its
  alpha. Seamless from top to bottom; check with three copies stacked. Cut to the strip's visible width (the transparent sides off, a
  little margin left) and scaled to **512 px wide**, keeping its proportions: the game spreads that width over the strip (0.65 of a tile
  for a road, a whole tile for a river) and repeats the picture along the path at its own length.
- **Joints**: 512 × 512 px, PNG with alpha, a round patch filling about 90 % of the square, drawn as wide as the strip over the tile's
  centre, a little above it.
- **Width inside the strip**: a road's solid part fills about the middle **85 %** of the cut width, a river's water and banks about
  **90 %**; the rest is the soft, fading edge (a road's trodden shoulder, a river's wet bank).
- **Rivers** also get a **flow map**: a second normal map of small ripples, tileable top to bottom, that the game scrolls along the
  river *(proposal)*; the lava river gets an emissive map of its glowing parts.
- **Bridges**: glTF binary, 1500–4000 triangles, one 1024 px texture set (albedo, normal, ORM); origin at the deck's centre at ground
  level, the deck along the X axis; Y up.
- **Names**: `road_<id>.png` and `road_<id>_joint.png`; `river_<id>.png` and `river_<id>_joint.png`; *(proposal)* normal and roughness
  maps (`road_<id>_normal.png`, …), `river_<id>_flow.png`, `river_lava_emissive.png`; `bridge_<id>.glb` (one per road type). The game
  makes the lava glow from its albedo today.
- **Colour**: clearly coloured and a little brighter than the terrains, so a road or river reads on any ground: the game darkens it with
  its light and grading.

## Roads

Roads are faster the better they are built (dirt, gravel, cobblestone); the player should see the difference at a glance.

### Dirt road (`road_dirt`)

- **Signature**: a pale packed earth track with two worn wheel ruts.
- **Avoid**: mud and puddles (the dirt terrain's), stones, a dark colour that vanishes on dirt ground.

**`road_dirt.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Dirt road: a pale sandy-brown packed earth track, trodden hard and dry,
two shallow worn wheel ruts running its whole length, a strip of sparse short grass between the ruts, small dust-coloured pebbles, the
edges frayed into the ground.
```

### Gravel road (`road_gravel`)

- **Signature**: light grey crushed stone, raked and even.
- **Avoid**: big stones, cobbles, a dark wet look.

**`road_gravel.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Gravel road: a light grey and warm white crushed-stone road, small
angular gravel packed even, slightly raised in the middle, a thin line of larger stones along each edge, a few bare patches, clean and
bright.
```

### Cobblestone road (`road_cobblestone`)

- **Signature**: rounded grey-blue setts in curved rows, with a kerb.
- **Avoid**: a modern brick pattern, square tiles, a dirt surface.

**`road_cobblestone.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Cobblestone road: an old paved road of rounded blue-grey and warm grey
stone setts laid in gently curved rows, worn smooth in the middle, moss and dark soil in the joints, a kerb of larger long stones along
each edge, a few stones missing.
```

## Rivers

A river crosses many terrains; its banks stay narrow and neutral so the ground around it shows.

### Clear river (`river_clear`)

- **Signature**: clear blue-green water over a pebble bed.
- **Avoid**: deep blue (the water terrain's), foam everywhere, a muddy colour.

**`river_clear.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Clear river: a narrow fresh stream of clear blue-green water, a bed of
rounded golden and grey pebbles visible through it, a few small white ripples over stones, narrow banks of wet dark earth and pebbles.
```

### Icy river (`river_icy`)

- **Signature**: pale cyan water half covered by cracked white ice.
- **Avoid**: plain white snow, a frozen solid sheet with no water showing.

**`river_icy.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Icy river: a narrow cold stream of dark cyan water, plates of cracked
white and pale blue ice along both banks and drifting floes in the middle, frost on the bank stones, snow dust on the ice.
```

### Muddy river (`river_muddy`)

- **Signature**: opaque ochre-brown water with reed banks.
- **Avoid**: black swamp water, clear water, grass on the water.

**`river_muddy.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Muddy river: a narrow slow stream of opaque ochre-brown water swirling
with silt, banks of soft wet mud with a few reed clumps, small floating twigs and leaves.
```

### Lava river (`river_lava`)

- **Signature**: molten orange-yellow lava between black crusted banks.
- **Avoid**: flames above the surface, smoke, a lava lake.

**`river_lava.png`**

```text
Seamless strip texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single path running straight from the top edge to the bottom edge of a tall picture, tileable from top to bottom,
centred, its two long edges irregular and natural, fading into full transparency at the sides. Covers about 2 metres across and 4 metres
along. Rich clear colour, crisp detail, albedo without lighting. Lava river: a narrow channel of molten orange and bright yellow lava
with darker cooling crusts drifting on it, banks of black ropy basalt crust with glowing red cracks, scattered cinders.
```

## Joints

A round patch a kind, drawn over the tile's centre wherever its road or river bends, forks, ends or stands alone; a straight stretch
shows the strip alone. Optional: without its joint a kind's pieces simply overlap at the corner, and an end is cut square.

**`road_dirt_joint.png`** · Dirt road

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Dirt
road joint: a pale sandy-brown patch of packed earth, trodden hard and dry, shallow wheel marks curving across it in several directions,
a few tufts of sparse short grass, small dust-coloured pebbles, the edge frayed into the ground.
```

**`road_gravel_joint.png`** · Gravel road

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Gravel
road joint: a light grey and warm white patch of crushed stone, small angular gravel packed even, slightly raised in the middle, a few
larger stones scattered near the edge, a few bare patches, clean and bright.
```

**`road_cobblestone_joint.png`** · Cobblestone road

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting.
Cobblestone road joint: a small round paved square of rounded blue-grey and warm grey stone setts laid in concentric curved rows, worn
smooth in the middle, moss and dark soil in the joints, a few stones missing at the edge, no kerb.
```

**`river_clear_joint.png`** · Clear river

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Clear
river joint: a round pool of clear blue-green water, a bed of rounded golden and grey pebbles visible through it, a few small white
ripples swirling round, a narrow rim of wet dark earth and pebbles.
```

**`river_icy_joint.png`** · Icy river

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Icy
river joint: a round pool of dark cyan water, plates of cracked white and pale blue ice all round its rim and a few drifting floes in
the middle, frost on the rim stones, snow dust on the ice.
```

**`river_muddy_joint.png`** · Muddy river

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Muddy
river joint: a round pool of opaque ochre-brown water swirling slowly with silt, a rim of soft wet mud with a few reed clumps, small
floating twigs and leaves.
```

**`river_lava_joint.png`** · Lava river

```text
Round patch texture for a strategy game map, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. A single roughly round patch of one surface centred in a square picture, filling about 90 % of its width, its edge
irregular and natural, fading into full transparency all round. The pattern has no direction, so the patch joins strips coming from any
side: a bend, a fork or an end of the path. Covers about 2 by 2 metres. Rich clear colour, crisp detail, albedo without lighting. Lava
river joint: a round pool of molten orange and bright yellow lava with darker cooling crusts drifting on it, a rim of black ropy basalt
crust with glowing red cracks, scattered cinders.
```
## Bridges

A road over a river is a bridge (the rules ignore the river there); one bridge model per road type, placed by the game on each road tile
that crosses a river *(proposal)*.

**`bridge_dirt.glb`**

```text
Game-ready 3D model of a short bridge for a turn-based strategy game, seen from above at a steep angle, grim dark fantasy, realistic PBR
materials, weathered and worn. Spans a narrow river of about 1.6 metres between two banks, about 2 metres long and 1 metre wide,
straight, flat deck, the two ends level with the ground. Chunky readable shapes, flat bottom ends, no ground, no water, no characters.
Dirt road bridge: a rough plank bridge of split grey timber on two log beams, the planks uneven and lashed with rope, two short leaning
posts at each end.
```

**`bridge_gravel.glb`**

```text
Game-ready 3D model of a short bridge for a turn-based strategy game, seen from above at a steep angle, grim dark fantasy, realistic PBR
materials, weathered and worn. Spans a narrow river of about 1.6 metres between two banks, about 2 metres long and 1 metre wide,
straight, flat deck, the two ends level with the ground. Chunky readable shapes, flat bottom ends, no ground, no water, no characters.
Gravel road bridge: a sturdy timber bridge with a squared plank deck, a low plank rail on each side, iron-strapped posts, gravel spilled
at both ends.
```

**`bridge_cobblestone.glb`**

```text
Game-ready 3D model of a short bridge for a turn-based strategy game, seen from above at a steep angle, grim dark fantasy, realistic PBR
materials, weathered and worn. Spans a narrow river of about 1.6 metres between two banks, about 2 metres long and 1 metre wide,
straight, flat deck, the two ends level with the ground. Chunky readable shapes, flat bottom ends, no ground, no water, no characters.
Cobblestone road bridge: a low single-arch stone bridge of grey weathered blocks, a cobbled deck, a low stone parapet on each side, moss
in the joints.
```

## After generating

1. Stack three copies of each strip: no seam, no feature that repeats as a pattern.
2. Lay each road and each river over the terrains it may cross at the map's zoom: it reads on all of them, and the three roads are
   told apart at a glance.
3. Check that, once cut to its visible width, the solid part of a road fills about the middle 85 % and a river's water and banks about
   90 %.
4. Lay each joint over a bend of its strip: it covers the corner and its colour matches the strip's.
5. Put the strips and joints in `src/Godot/EternalWars.Godot.Assets/textures/paths/` (mipmaps on in their import settings) and the
   bridges in `models/bridges/` *(proposal)*, and add a line to each folder's `CREDITS.md` with the tool and its licence terms.
