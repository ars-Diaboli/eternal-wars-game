# Terrain texture prompts (for an image- or material-generating model)

Prompts for the **ground textures** of the adventure map and the battlefield: original, seamless PBR materials, one per terrain;
one texture serves both (ADR-473). Four rules carry every prompt (ADR-244, ADR-458):

1. **Each terrain is recognisable at a glance**: its own colour and its own surface structure (see [Tell them apart](#tell-them-apart)).
   Two terrains that differ only in a few details are a failed result, however good each looks alone.
2. **Rich, saturated, fairly bright colour in the texture.** The game's light, fog and grading make the dim mood and can always take
   colour away; a faded texture cannot be made to read again. Cursed lands is the one exception: Necropolis' ground is grey by design.
3. **The real scale of the map**: one texture is painted as about **120 × 120 m** of ground; the adventure map lays it over 8 × 8
   tiles (ADR-415), so it reads much finer there than life size.
   Plants, stones and leaves merge into the ground's grain and colour. The surface looks **even** across the whole picture: its
   variation is small soft patches spread evenly, never waves, streaks or large blotches.
4. **The surface, not what lies on it**: no scattered flowers, loose leaves, single stones, twigs, shells or bones. Those details are
   separate ground clutter models ([ground-clutter.md](environment/ground-clutter.md)); in the texture they only add noise.

Two pictures belong to no terrain (ADR-478): the [cliff](#cliff-cliff) face, shown from the side on steep ground of every terrain, and
the [lake bed](#lake-bed-lake_bed) under deep water. They follow the same rules, the cliff seen from the side instead of from above.

## Use a prompt

Each terrain section below ends with its own block, `TERRAIN-<id>` (the id is the texture's file name). A prompt is a lead block and
the terrain's block, each copied exactly and joined with a space:

```text
PROMPT   = MAP-LEAD + TERRAIN-<id>   (the adventure map and the battlefield)
PROMPT   = CLIFF-LEAD + TERRAIN-cliff   (the cliff face only)
NEGATIVE = TERRAIN-NEG   (only where the tool takes a negative prompt)
OUTPUT   = <id>.png and its maps, as under "Output for every terrain"
```

The **Signature**, **Look** and **Avoid** notes in each section explain the block and are for checking the result; they are not pasted.
The terrain's block starts with its signature on purpose: the model weighs the first words most. If a result shows something on the
Avoid list, add those words to the negative prompt for that terrain. Do not paraphrase the blocks.

## Blocks

**`MAP-LEAD`** (style and scale, first in every prompt):

```text
Seamless tileable PBR ground material, perfectly top-down orthographic view, evenly lit with flat ambient light, no shadows, no
perspective. Rich saturated natural colour, vivid and clean, bright and clear like a sunny high-resolution aerial survey photo, strong
colour identity, crisp detail. Albedo without lighting, with matching normal, roughness, ambient occlusion and height maps. Covers a
very large area of about 120 by 120 metres of ground, seen from high above like an aerial survey photo; at this scale single plants,
stones and leaves are too small to see and merge into one continuous surface of fine grain and colour; nothing scattered on top of
it, no flowers, no loose leaves, no single stones; an even, uniform look across the whole picture, the same density and tone
everywhere, variation only as small soft patches spread evenly with low contrast between them, no waves, no streaks, no directional
flow, no large blotches; fine bright raised parts and darker hollows.
```

**`CLIFF-LEAD`** (style and scale for the cliff face, in place of `MAP-LEAD`):

```text
Seamless tileable PBR rock face material, a vertical cliff wall seen straight from the front, orthographic, flat to the viewer, evenly
lit with flat ambient light, no shadows, no perspective, no sky, no top edge and no foot: the rock fills the whole picture. Natural
rock colour, clean and clear, crisp detail. Albedo without lighting, with matching normal, roughness, ambient occlusion and height
maps. Covers a very large rock face about 120 metres wide and 120 metres high, so single cracks and pebbles are too small to see and
the face reads as beds of rock; the beds run level across the picture from left to right; an even look across the whole picture, the
same density and tone everywhere, no large blotches; bright raised ledges and blocks, darker joints and cracks.
```

**`TERRAIN-NEG`** (negative prompt, every terrain; for sand and snow leave out "wave-like bands", their ripples are their signature;
for cursed lands leave out "dull", "desaturated" and "greyish cast", its grey is its signature; for beach leave out "isolated pebbles";
for the cliff leave out "streaks" and "directional flow", its level beds are its signature; for the lake bed leave out "low contrast"
and "muddy colours", the water's colour lies over it):

```text
dull, faded, washed out, desaturated, greyish cast, brownish haze, sepia, low contrast, muddy colours, overcast, perspective, horizon,
sky, cast shadows, sun glare, specular highlights, vignette, visible seams, tiled pattern, repeated identical objects, single large
standout object, oversized plants, close-up macro, text, logos, signatures, watermark, people, animals, footprints in a line, man-made
modern objects, plastic, cartoon outlines, cel shading, pixel art, low resolution, blurry, neon, pure black, pure white, scattered
flowers, loose leaves, isolated pebbles, twigs, debris, clutter, wave-like bands, streaks, swirls, directional flow, large blotches,
uneven patchy colour, another game's art.
```

## Tell them apart

Every terrain owns a hue and a structure no neighbour shares. Check a new texture against this table and against the textures already
made, side by side at thumbnail size (64 px): each must still be named correctly.

| Terrain | Signature colour | Signature structure | Value |
|---|---|---|---|
| grass | lush emerald and spring green | dense unbroken carpet of grass clumps, nothing else | medium-bright |
| highlands | cool bottle and pine green, blue cast, moderate saturation | even dense turf with small moss cushions, rare heather and stone specks | medium-dark |
| forest floor | decayed leaf brown (tawny, umber, muted copper), bright moss green | even leaf litter with moss mats | medium-dark |
| dirt | deep dark coffee-brown loam, matte | even crumbly fertile soil, fine soft clods, nothing growing | medium-dark |
| rough | pale cream, buff and warm light-grey limestone | angular broken limestone packed edge to edge, chalky grit joints | medium-bright |
| wasteland | pale bone-yellow and cream, white salt | flat hardpan in big polygon cracks, nearly bare | bright |
| cursed lands | charcoal black and neutral ash grey, nearly colourless | dead powdery ash soil, mats of withered black grass | dark |
| sand | natural warm golden beige and light tan | even, clearly readable wind ripples, nothing else | bright |
| beach | pale grey, beige and white with slate-grey pebbles | even bed of small rounded pebbles and gravel, nothing else | medium-bright |
| swamp | muted olive and dark teal, dark water | even fine mix of duckweed and dark water, small reed tufts | dark |
| water | deep teal and blue | near-uniform depth, soft murk | dark |
| shallow water | clear amber and green over golden sand | sand and gravel bottom with weed beds under clear water | medium |
| lake bed (under deep water) | dark greenish brown and olive umber | even silt with small gravel and weed patches | medium-dark |
| snow | white with soft blue shade | wind ripples and drifts | brightest |
| ice | pale cyan-blue | smooth sheets with a white crack web | bright |
| lava | black and charcoal crust, orange-red glow, a faint glassy sheen | even basalt plates in a network of thin glowing cracks | dark, hot accents |
| subterranean | blue-grey slate, violet minerals | smooth wet flowstone, mineral veins | dark |
| rock | dark slate grey | fractured blocks and ledges | medium-dark |
| rocky ground | dark blue-grey speckled granite, rusty ochre stains | wide smooth slabs with grit joints | medium-dark |
| cliff (seen from the side) | neutral grey-brown | level rock beds cut by vertical joints | medium |

Stones belong to rough, rocky ground, rock, beach (shingle) and highlands (slabs) only, and there they are the surface itself, packed
into one material, never single stones lying on another ground. Grey stones scattered on every ground are what made the first set look
alike.

## Output for every terrain

- **Seamless and tileable** on both axes, square; verify with a 3 × 3 repeat: no visible seam, no single feature that repeats as a
  pattern (one big skull, one odd stone, one dark puddle are the usual giveaways).
- **Straight top-down, orthographic** (the cliff straight from the front): no perspective, no horizon, no cast shadows, no baked
  highlight or specular glint, no vignette.
  Soft ambient occlusion in crevices only. **Evenly lit, no large-scale gradient**: the game adds its own broad light and dark patches.
- **Even**: the same density and tone across the whole picture; no waves, streaks, directional flow or blotches larger than about a
  tenth of the picture (the splat's variation cells already vary the ground over many tiles, ADR-212).
- **Sizes**: generate at **2048 px**; the game's files are **1024 px** (its layer size, ADR-473), downsized with the edges wrapped so
  the picture stays seamless. One map tile and one battlefield cell each get about 128 px: a feature that should read must span
  several pixels.
- **Real-world scale**: about **120 × 120 m**, on the map and on the battlefield alike. A result in which a single plant, leaf or stone
  can be picked out is at the wrong scale.
- **Colour**: the dominant tone clearly coloured (saturation roughly 35–70 % for the living and earthy grounds; snow, ice and rock may be
  paler; cursed lands nearly colourless), not grey-brown.
- **Value range**: albedo between about **30 and 225 of 255** (snow and ice up to 240), each terrain at its row's value in the table.
  Contrast in the fine grain and the small patches; low contrast at the large scale (no big light or dark areas).
- **Maps**: albedo (sRGB, no lighting), normal (OpenGL, Y+), roughness, ambient occlusion, height (16-bit grey, **bright = raised**;
  neighbouring terrains blend by height, raised parts first, and the albedo's brightness stands in for a missing height map, so keep the
  albedo's light parts on the raised parts). Packed ORM (R occlusion, G roughness, B metallic = 0) is fine.
- **Names**: `<id>.png` (`forest_floor.png`, `cursed_lands.png`, `shallow_water.png`, `rocky_ground.png`, ...); the other maps
  `<id>_normal.png`, `<id>_roughness.png`, `<id>_ao.png`, `<id>_height.png`; battlefield variants `battle_<id>.png` *(proposal)*.
- **Light motifs only**: the world is dying (the Waning Eye, the Wheel of Ash), but the texture carries it only in each terrain's own way
  (the forest's grey rot, the cursed lands' ash, the wasteland's burn scars); no ash film, charcoal or sherds on every ground.

## Grass (`grass`)

The common lowland of the living kingdoms; the ground seen most, so it sets the map's tone.

- **Signature**: lush saturated green, dense and unbroken.
- **Look**: a thick wild meadow seen from high above: a dense grass carpet with no soil showing, in several greens (emerald, spring
  green, a little yellow-green on the tops), fine lighter and darker variation spread evenly, the same everywhere.
- **Avoid**: bare earth, stones, flowers, straw-yellow dead grass, single large leaves or blades, a mown lawn's stripes, waves or
  streaks of light (a wind-combed look).

**`TERRAIN-grass`** (subject):

```text
Grass: lush saturated emerald and spring green, a dense thick wild meadow, an even unbroken carpet of grass so no soil shows, fine
evenly spread variation of yellow-green tops and deep green hollows, upright and not wind-combed, healthy and vivid.
```

## Dirt (`dirt`)

Bare earth: fallow fields, tracks and the ground around camps.

- **Signature**: dark fertile soil, crumbly and matte.
- **Look**: generic rich fertile loam in deep coffee and dark earth brown, only just moist (matte, roughness high), loose and crumbly,
  an even fine texture of small soft clods and crumbs with slightly lighter dry tops and darker hollows.
- **Avoid**: mud, puddles, a wet glossy sheen, ruts and hoof prints, dry cracked earth (wasteland's), red, orange or terracotta clay,
  stones, straw, grass tufts, ploughed furrows in straight lines, a black swamp (swamp's).

**`TERRAIN-dirt`** (subject):

```text
Dirt: rich dark fertile soil, generic loamy earth in deep coffee and dark earth brown, only just moist and matte, loose and crumbly,
an even fine texture of small soft clods and crumbs, slightly lighter dry tops and darker hollows, no mud, no puddles, no grass and no
stones.
```

## Rough (`rough`)

Broken stony ground of the badlands; Stronghold's home.

- **Signature**: pale cream and buff limestone, broken and packed edge to edge.
- **Look**: an even, dense mosaic of angular broken limestone in pale cream, buff and warm light grey, its weathered faces finely
  pitted and grooved by rain, packed close with chalky cream grit and gravel in the joints, faint patches of pale grey-green and
  honey-buff lichen. Clearly walkable, not a cliff.
- **Avoid**: ochre, orange or rust stone; orange lichen; dark grey stones (rock's) or dark speckled granite (rocky ground's); round
  pebbles (beach's); a flat cracked hardpan (wasteland's); glaring pure-white chalk; single standout boulders; shrubs; a solid rock
  face; green grass.

**`TERRAIN-rough`** (subject):

```text
Rough: pale cream, buff and warm light-grey limestone broken stony ground, an even dense mosaic of angular limestone pieces packed
edge to edge, their weathered faces finely pitted and grooved by rain, chalky cream grit and gravel in the joints, faint patches of
pale grey-green and honey-buff lichen, dry and sunlit.
```

## Highlands (`highlands`)

Upland moor and hill pasture; Haven's heartland. Must never be mistaken for grass.

- **Signature**: cool bottle-green turf with a slight blue cast and small lighter moss cushions.
- **Look**: an even, dense, short moorland turf in cool bottle green and pine green with a slight blue cast, moderately saturated, a
  fine matted grain all over; small soft cushions of a lighter cool green (still blue-leaning, never yellow-green) spread evenly; only a
  rare trace of heather as tiny dusky mauve specks, and rare tiny light-grey stone specks. Darker, cooler and less saturated than
  grass, nothing larger than a few metres, the same everywhere.
- **Colour check** (the owner's reference): average about `#285830` (hue about 130°, saturation about 38 %), dark parts about
  `#1c4623`, light parts about `#396e41`. A result near hue 100° (yellow-green) or above 50 % saturation is too warm.
- **Avoid**: warm yellow-green, olive or emerald (grass's), visible purple or magenta, heather patches, rock slabs, bare earth, large
  light or dark areas, brown dead heather.

**`TERRAIN-highlands`** (subject):

```text
Highlands: an even, dense, short moorland turf in cool bottle green and pine green with a slight blue cast, moderately saturated, no
yellow-green, a fine matted grain, small soft cushions of a lighter cool green spread evenly across it, only a rare trace of tiny dusky
mauve heather specks and tiny light-grey stone specks, all details small, the same everywhere, cool upland colours.
```

## Forest floor (`forest_floor`)

The floor of the old forests; Sylvan's home. Its forest is dying from the root.

- **Signature**: natural decayed-leaf brown litter with bright moss.
- **Look**: an even deep litter of old fallen leaves, half decomposed, in natural browns (tawny, umber, warm hazel, a little muted
  copper and ochre), small mats of bright green moss spread evenly between, small patches of dark humus and of pale grey rot. No single
  leaf, twig or root reads.
- **Avoid**: red or bright orange autumn leaves, stones, single large leaves, twigs, ferns, big mushrooms (Dungeon's), large blotches
  of one colour, chocolate mud (dirt's).

**`TERRAIN-forest_floor`** (subject):

```text
Forest floor: an even deep litter of old half-decomposed fallen leaves in natural tawny, umber and warm hazel brown with a little
muted copper, small mats of bright green moss spread evenly between them, small patches of dark humus, a few small patches of pale
grey rot, no red leaves.
```

## Wasteland (`wasteland`)

Burned-out land between the kingdoms; Stronghold's second home.

- **Signature**: pale bone-yellow hardpan in big polygon cracks.
- **Look**: flat, almost bare cracked earth in pale bone, cream and straw-yellow, large polygon cracks with darker edges, small
  crusts of white salt along the cracks, a faint orange dust tint in small patches, a few small black burn scars. The brightest dry
  ground.
- **Avoid**: brown soil (dirt's), stones (rough's), sand dunes (sand's), grass, large orange streaks.

**`TERRAIN-wasteland`** (subject):

```text
Wasteland: pale bone-yellow and cream cracked hardpan, a flat sun-baked plain split into large polygon cracks with darker edges,
small crusts of bright white salt along the cracks, a faint orange dust tint in small patches, a few small black burn scars, even,
bare, dry and glaring.
```

## Cursed lands (`cursed_lands`)

Necropolis' ground, where the dead rule.

- **Signature**: charcoal-black dead soil under pale grey ash; nearly colourless, as Necropolis' art is near black to grey
  ([faction-art.md](../faction-art.md#necropolis)).
- **Look**: dry dead soil in charcoal and near black under an even powdery cover of ash grey and pale bone-grey ash, small evenly spread
  mats of withered black-grey grass, faint rust-brown stains. A neutral grey, not blue (rock's, rocky ground's and subterranean's
  greys are blue and stony). Cyan is Necropolis' magic and stays off the ground.
- **Avoid**: purple, violet, lilac, green mould or slime (Halloween colours), glow or cyan light (the town's), bones, skulls, stone
  slabs, a wet sheen, plain flat black.

**`TERRAIN-cursed_lands`** (subject):

```text
Cursed lands: a dead ashen plain, dry charcoal-black soil under an even powdery cover of ash grey and pale bone-grey ash, small evenly
spread mats of withered black-grey grass, faint rust-brown stains, matte, nearly colourless, cold and lifeless, no purple and no green.
```

## Snow (`snow`)

Academy's peaks.

- **Signature**: white with soft blue shade, wind ripples.
- **Look**: clean wind-packed snow in soft curving ripples and drifts, blue in the hollows, a broken crust here and there.
- **Value**: the brightest ground in the game, under about 240 of 255 so it still shows relief.

**`TERRAIN-snow`** (subject):

```text
Snow: clean bright wind-packed mountain snow, soft curving wind ripples and drifts, light blue shade in the hollows, a broken crust in
places, crisp and cold.
```

## Ice (`ice`)

Frozen lakes and glacier tongues.

- **Signature**: pale cyan-blue sheets with a white crack web.
- **Look**: smooth ice in pale cyan and blue, deeper blue where it is thick, a natural web of white pressure cracks,
  frosted matte patches between polished ones (roughness map: polished low, frosted high), snow dust in the cracks.
- **Avoid**: white like snow, a glass-clear rink, neon cyan.

**`TERRAIN-ice`** (subject):

```text
Ice: smooth frozen lake ice in pale cyan and clear blue, deeper blue where it is thick, a natural web of white pressure cracks with
snow dust in them, frosted matte patches between polished ones.
```

## Lava (`lava`)

Inferno's ground: cooled flows of slag over the ash of burned cities.

- **Signature**: black basalt plates in a network of thin glowing cracks, a faint obsidian sheen.
- **Look**: an even field of black and charcoal basalt crust in cracked plates with a fine rough surface; a clear, evenly spread
  network of thin orange-red glowing cracks between the plates (about a tenth of the area), visible across the whole picture but never
  wide rivers of glow; here and there a few small flat streaks of black obsidian glass flush with the crust, only a slight glassy
  sheen (roughness a little lower there, high on the crust).
- **Emissive**: the glowing cracks also as an emissive map (`lava_emissive.png`) *(proposal: the shader does not read it yet)*.
- **Avoid**: sulphur or any yellow crust (the sulfur resource's colour), wide bright molten seams, a lake of lava (it must be walkable
  ground), raised glossy obsidian lumps or a wet plastic look, ropy swirls and flow waves, flames, smoke.

**`TERRAIN-lava`** (subject):

```text
Lava: walkable cooled lava field, an even crust of black and charcoal basalt in cracked plates with a fine rough surface, a clear evenly
spread network of thin orange-red glowing cracks between the plates, a few small flat streaks of black obsidian glass flush with the
crust with only a slight glassy sheen, dark, hot and still, no yellow.
```

## Subterranean (`subterranean`)

The cavern floors of the underground level; Dungeon's home.

- **Signature**: wet blue-grey slate with violet mineral veins.
- **Look**: smooth wet flowstone and worn rock in blue-grey and slate, a wet sheen in the hollows (roughness: wet low), veins and
  streaks of violet and teal minerals, drifts of pale cave silt.
- **Avoid**: brown or warm tones, big mushrooms, glow, lava.

**`TERRAIN-subterranean`** (subject):

```text
Subterranean: a wet cavern floor of smooth blue-grey and slate flowstone, a wet sheen in the hollows, veins and streaks of violet and
teal minerals, drifts of pale cave silt, cold and deep.
```

## Sand (`sand`)

Dunes and sandy flats.

- **Signature**: natural golden-beige sand in even, clearly readable wind ripples.
- **Look**: fine natural desert sand in warm golden beige, light tan and soft honey, paler on the crests; soft wind ripples a few
  metres apart (roughly 30 to 50 across the picture), clearly readable with darker troughs, irregular and evenly spread, gently
  curving and changing direction; nothing else.
- **Avoid**: orange or saturated yellow, large dunes or broad waves across the picture, deep high-contrast ripples, a flat almost
  featureless surface or a fine crinkled-paper grain, pale grey sand (beach's), pale bone-yellow cracked hardpan (wasteland's), stones,
  shells, grass, perfectly parallel ripples.

**`TERRAIN-sand`** (subject):

```text
Sand: fine natural desert sand in warm golden beige, light tan and soft honey, covered evenly with soft wind ripples a few metres
apart, a few dozen across the picture, irregular and gently curving, paler crests and darker troughs, clearly readable but soft
relief, no large dunes, no orange, clean and sunlit.
```

## Beach (`beach`)

The strip between land and water.

- **Signature**: an even bed of small rounded pebbles and gravel in mixed greys.
- **Look**: a dry, even, uniform bed of small rounded pebbles and fine gravel, mostly pale grey, beige and white with a scattering of
  darker slate-grey pebbles mixed evenly through it, the same density everywhere (no shore line in the texture: the blend makes it).
- **Avoid**: seaweed, grass or moss, wet sand patches or bands, waves, curving bands or any wavy look, golden sand (sand's), angular
  cream stone (rough's), a tropical white beach, foam lines, a tide line, shells, driftwood.

**`TERRAIN-beach`** (subject):

```text
Beach: an even, uniform bed of small rounded pebbles and fine gravel on a northern shore, mostly pale grey, beige and white with
darker slate-grey pebbles mixed evenly through it, dry, the same density everywhere, no seaweed, no wet bands, fresh and bright.
```

## Swamp (`swamp`)

The drowned lowlands; the Bestiary's home.

- **Signature**: muted olive duckweed on dark teal water, evenly mixed.
- **Look**: an even, uniform marsh: dark teal-black water and dark olive mud under a fine, evenly broken cover of muted olive-green
  duckweed and algae with a slight teal cast, small reed and sedge tufts in dull olive spread evenly; every patch small, the same mix
  everywhere. Darker and less saturated than grass. Wet sheen everywhere (roughness low).
- **Avoid**: bright lime or yellow-green, large duckweed mats or open pools, big grass clumps, swirls and flow lines, brown soil without
  plants (dirt's), clear blue water, neon slime, logs.

**`TERRAIN-swamp`** (subject):

```text
Swamp: a drowned marsh, an even fine mix of dark teal-black water and dark olive mud under evenly broken muted olive-green duckweed
and algae with a slight teal cast, small dull olive reed and sedge tufts spread evenly, every patch small, the same everywhere, dim,
wet and glossy.
```

## Water (`water`)

Deep water: impassable to walkers, crossed by boats.

- **Signature**: deep teal and blue.
- **Look**: the **water's depth**, not its surface: a deep teal to sapphire blue field with soft depth variation and faint drifting
  silt; no waves, no reflections (the water's surface adds them, see [below](#the-surfaces-waves-water_normal)).
- **Avoid**: a visible bottom, foam, sky reflections, near-black.

**`TERRAIN-water`** (subject):

```text
Water: deep clear water seen from above, rich teal and sapphire blue depth with soft variation in tone, faint drifting silt, calm, no
waves, no reflections, no visible bottom.
```

### The surface's waves (`water_normal`)

The water is a surface of its own over the bed (ADR-478; deep water's bed is the [lake bed](#lake-bed-lake_bed)), and it reads water's
files differently from the other terrains:

- **`water.png`** (the block above) drifts slowly on the surface, one repeat about every 7 tiles, mixed in at about a quarter as faint
  colour variation; so it stays as the block asks, soft and low in contrast, with nothing that shows as it drifts.
- **`water_normal.png`** makes the waves, not the picture's relief (a calm depth has none): the shader reads it twice, one repeat about
  every 3 tiles and about every 2 tiles, drifting apart, and the sun glitters on it. Make it from the `WATER-WAVES` block as a height
  map and turn that into a normal map (OpenGL, Y+, as the other normal maps), or with a tool that makes a water normal map directly.
  It replaces whatever normal map came with the picture; the surface reads no other map.
- **Look**: gentle wind ripples on open water, the same in every direction: medium wavelets (about 30 to 60 across the picture) with
  fine ripples over them, even all over, soft and rounded.
- **Avoid**: swell, long parallel waves or crests that run one way, ring ripples, wakes, foam (the shader adds foam at the shore), a
  single standout wave, a hammered-metal look.

**`WATER-WAVES`** (the whole prompt, no lead; no negative):

```text
Seamless tileable height map of gentle wind ripples on calm open water, perfectly top-down orthographic, greyscale, bright crests and
dark troughs, soft rounded wavelets of mixed sizes running every way with no main direction, about thirty to sixty medium wavelets
across the picture with finer ripples over them, the same density everywhere, no large waves, no swell, no foam, no rings, no wakes,
no objects, no lighting.
```

## Shallow water (`shallow_water`)

Fords and shoals: walkable water.

- **Signature**: clear amber-green water over golden sand.
- **Look**: a visible bottom of golden sand, patches of fine gravel and beds of green water weed under a thin clear layer of amber-green
  water, soft ripple caustics.
- **Avoid**: deep blue (water's), murky brown, a tropical turquoise lagoon.

**`TERRAIN-shallow_water`** (subject):

```text
Shallow water: a shallow ford seen from above, a visible bottom of golden sand, patches of fine gravel and beds of green water weed
under a thin layer of clear amber-green water, soft ripple light patterns, fresh and clear.
```

## Lake bed (`lake_bed`)

The bed under deep water, seen through the water's surface (ADR-478); not a terrain of its own. A missing file falls back to shallow water's
picture.

- **Signature**: dark greenish-brown silt, nearly even.
- **Look**: fine silt and soft mud in dark greenish brown and olive umber, seen from above with the water taken away; small evenly
  spread patches of fine gravel and pebbles half sunk in the silt, small darker patches of sunken leaf litter and dark green waterweed,
  all low in contrast. The water colours it and hides it with depth, so it shows mostly near the shore, where it meets shallow water's
  sand.
- **Avoid**: a water surface, waves, reflections, caustics or ripple light patterns (the water draws its own), golden sand (shallow
  water's), blue or teal (the water's colour lies over it), bright green weed beds, single large stones, shells, bones, black mud.

**`TERRAIN-lake_bed`** (subject):

```text
Lake bed: the floor of a deep lake seen from above with the water taken away, fine silt and soft mud in dark greenish brown and olive
umber, small evenly spread patches of fine gravel and pebbles half sunk in the silt, small darker patches of sunken leaf litter and
dark green waterweed, low contrast, soft and still, no water surface, no ripples, no light patterns.
```

## Rock (`rock`)

The impassable rock masses, seen mostly from above: their steep sides take the [cliff](#cliff-cliff) picture (ADR-478), rock's own
only until that exists, and the shader still reads rock from the side on its slopes.

- **Signature**: dark slate-grey fractured blocks.
- **Look**: dark slate-grey bedrock in fractured blocks and ledges, wavy strata, green moss and yellow-green lichen in the cracks,
  scree in the hollows. Must work from the side as well as from above (no top-down-only features such as puddles).
- **Avoid**: smooth speckled granite slabs (rocky ground's), a pebble field, round boulders, a man-made wall.

**`TERRAIN-rock`** (subject):

```text
Rock: dark slate-grey fractured mountain bedrock, irregular blocks and ledges, wavy strata lines, green moss and yellow-green lichen
in the cracks, loose scree in the hollows, reads as a cliff face from any side, heavy and ancient.
```

## Rocky ground (`rocky_ground`)

Walkable bare rock; Dragon Utopia's ground.

- **Signature**: dark speckled granite slabs with rusty stains (Dragon Utopia's crag, ADR-284).
- **Look**: wide smooth slabs of dark charcoal and blue-grey coarse-grained granite, speckled with pale feldspar, rusty ochre mineral
  stains and patches of pale lichen, worn and pitted by wind, grit in the joints; even, with no single dark or burnt spot.
- **Avoid**: red or pink sandstone; fractured slate with strata and green moss (rock's), broken stones (rough's), loose scree, dry
  tufts, scorch marks or any single dark spot, a cliff.

**`TERRAIN-rocky_ground`** (subject):

```text
Rocky ground: ancient bedrock plateau of wide smooth slabs of dark charcoal and blue-grey coarse-grained granite speckled with pale
feldspar, rusty ochre mineral stains and patches of pale lichen, worn and pitted by wind, fine grit in the joints, even all over.
```

## Cliff (`cliff`)

The face of a cliff, not a terrain (ADR-478): the shader lays it from the side (triplanar) over steep ground of every terrain, from a
slope of about 40° and all cliff past 60°, and over the sides of the impassable rock masses; a missing file falls back to rock's picture.
Its prompt opens with `CLIFF-LEAD`, not `MAP-LEAD`.

- **Signature**: level grey-brown rock beds cut by vertical joints, seen from the side.
- **Look**: a weathered vertical face of neutral grey-brown rock (warm grey granite and dun sandstone, between the grounds' colours so
  it sits next to grass, snow, sand, lava and swamp alike), level beds of uneven thickness running across the picture from left to
  right, vertical joints and cracks that break each bed and are offset from the next, a few narrow ledges and blocks that jut a little,
  grit on the ledges, moss only deep in a few crevices.
- **Scale**: one repeat over 8 tiles on every axis, as the grounds, so painted as about 120 m wide and high. A cliff on the map rises
  about 2.5 tiles at its first step, a third of the picture's height: about 20 beds from top to bottom shows six to eight on a face.
- **Upright**: the picture's top is the cliff's top; the beds stay level (never tilted or folded) along the picture's horizontal axis,
  which the shader lays along the ground. Where a slope is only fairly steep the picture is read from above as well, so the beds and
  joints must also read as broken rock from there.
- **Maps**: height with the ledges and jutting blocks bright and the joints and cracks dark; normal with green toward the picture's top
  (the cliff's top).
- **Value**: medium; the shader darkens the faces by up to a fifth, and a face stands apart from snow above it and lava below it.
- **Avoid**: a moss carpet, hanging plants, grass or shrubs on the ledges, sky, a top edge or a foot, perspective or a tilted view,
  baked sunlight and shadows under the ledges, tilted or folded strata, masonry or a man-made wall, columnar basalt, dark slate
  (rock's), red or ochre sandstone, snow, ice, glow.

**`TERRAIN-cliff`** (subject):

```text
Cliff: a weathered rock cliff face of neutral grey-brown granite and dun sandstone, level beds of rock of uneven thickness, about twenty
from top to bottom, broken by vertical joints and cracks offset from bed to bed, a few narrow ledges and slightly jutting blocks, fine
grit on the ledges, a little dark moss only deep in a few crevices, dry, solid and ancient, no plants and no sky.
```

## On the battlefield

The battlefield shows the map's texture, one repeat over 8 × 8 cells (ADR-473). A thin white cell grid and the units are drawn on top,
so the texture must also hold up close:

- **No high-contrast speckle at cell size** and no straight lines.
- **Variation from small clusters**, never from one large feature.
- **No obstacles** in the texture: stones, trees and craters are separate models ([environment-prompts.md](environment-prompts.md)).

## After generating

1. Check the 3 × 3 repeat for seams and repeating features; regenerate rather than paint over seams.
2. Put all the terrains made so far side by side at 64 px: each must still be named at a glance. Regenerate the one closest to another.
3. Check the scale (on the map texture, 2048 px over 120 m, no single plant, leaf or stone can be picked out and nothing lies scattered
   on the surface), that it looks even (no waves, streaks or big blotches), the colour and value range, and that the light parts match
   the height map's raised parts.
4. Downsize the picture and its maps to 1024 px (edges wrapped, normal maps renormalised, the 16-bit height cut to 8 bits), put them in
   `src/Godot/EternalWars.Godot.Assets/textures/terrain/` (adventure-only pictures in `textures/terrain/adventure/`, ADR-240), imported
   lossless without mipmaps like the others (the map reads that imported file straight, ADR-534; another import is read through video
   memory, slower), add a line to `CREDITS.md` with the tool and its licence terms, and look at them in the `game-weeks` and `game-battle-3d`
   smoke scenarios. If the map then looks too loud, tone it down in the game's light and grading, not in the texture.
