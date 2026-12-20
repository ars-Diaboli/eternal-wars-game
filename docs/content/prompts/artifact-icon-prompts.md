# Artifact icon prompts (for an image-generating model)

Prompts for the **artifact icons**: the paper doll and the backpack of the hero screen, the exchange, the artifact merchant, the
tooltips and the messages of a find. One icon for each artifact in `artifacts.csv` (117), generated as **sheets of 6 (2 × 3) or 4 (2 ×
2)** and cut into one file each. A sheet holds items that should come out matching: the parts of a combination with the relic they
make, the pieces of a set together, the rest by slot. Sections 25 to 27 cover empty slot glyphs and paper doll costumes. The
designs are original: the prompts never imitate another game's artifact icons.

## Use a prompt

1. Copy the sheet's **Prompt** block whole.
2. Where the model takes a negative prompt, paste the one on the Prompt line ([Negative prompts](#negative-prompts)).
3. Generate at the size on the Prompt line, cut the sheet and save each cell as the **File** its table gives (`<File>.png`).
4. Do not paraphrase a prompt or a cell.

## Shared wording

Every artifact prompt repeats its style paragraph ("Game artifact icon sheet in a realistic painterly…") and the grid sentence ("6
separate icons…" or "4 separate icons…") word for word, so that each is ready to paste; a combination's prompt also repeats "The four
items are one relic and its parts…" ("The six items…" for the Angelic Alliance, of five pieces). A change to one of them is made in
every prompt that holds it. The slot glyphs (sheets 25 and 26) use the aluminium glyph paragraph of [icon-prompts.md](icon-prompts.md)
as it stands there, so a change to it there is made here too.

## Negative prompts

**`NEG-ARTIFACT`** (sheets 1 to 24):

```text
text, letters, numbers, readable runes, labels, frames, borders, grid lines, cell dividers, background, scenery, table, cloth under
the item, ground shadow, drop shadow, hands, living people, animals, photograph, plastic CGI render, pixel art, blurry, cropped
subject, item cut off at the cell's edge, subjects touching or overlapping, two items in one cell, cartoon, comic book, anime, chibi,
cute, toy-like, childish, cel shading, flat colours, vector art, clip art, sticker, emoji, mobile game icon, casual game art, thick
black outlines, ink line art, glossy plastic, bubbly rounded shapes, oversaturated colours, candy colours, neon, aura, glow around the
item, magic sparkles, lens flare, smoke clouds, coloured backdrop, card frame, inventory slot, another game's artifact designs
```

**`NEG-ALU`** (sheets 25 and 26): the one in [icon-prompts.md](icon-prompts.md#negative-prompts).

**`NEG-DOLL`** (neutral fallback only):

```text
text, letters, numbers, labels, frames, borders, background, scenery, ground, floor, ground shadow, drop shadow, face, eyes, hair,
clothes, armour, weapons, jewellery, muscles, anatomy detail, nudity, gender, action pose, photograph, plastic CGI render, pixel art,
cartoon, anime, glossy plastic, bright colours, glow, rim light
```

## Output for every artifact icon

- **Sheet**: 2 × 3 at 1536 × 1024 or 2 × 2 at 1024 × 1024, every cell 512 × 512, listed in reading order (top row left to right, then
  the bottom row), transparent background. Keep the sheets as the masters.
- **File**: `icon_artifact_<artifact id>.png` with the id from `artifacts.csv` (`icon_artifact_iron-band.png`), 32-bit RGBA, 512 ×
  512, the item centred and filling about nine tenths of the square, in `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/game/colour/artifacts/`
  (`ArtifactLook.Icon`, ADR-421). A scroll with a spell written in it shows its blank scroll's icon.
- **Size**: the game shows them on tiles of 56 px and smaller, and draws the rarity's tint, rim and corner mark itself (ADR-407);
  every item must read at 32 px by its silhouette.
- **Telling apart**: items of one slot differ by shape, not only by colour: two rings, two shields or two pouches must be told apart
  in silhouette or by one large feature.
- **Spare cell**: where a sheet has fewer artifacts than cells, the free cell is a second take of the hardest item on it. Keep the
  better one.
- **Cutting**: split at the empty gap between the cells, crop each item to its edges and centre it on the 512 square.

## Sheets

| # | Sheet | Cells |
|---|---|---|
| 1 | Weapons | 2 × 3 |
| 2 | Relic weapons and shields | 2 × 3 |
| 3 | Helms and crowns | 2 × 3 |
| 4 | Armour | 2 × 3 |
| 5 | Cloaks and boots | 2 × 3 |
| 6 | Amulets | 2 × 3 |
| 7 | Rings | 2 × 2 |
| 8 | Elemental orbs | 2 × 2 |
| 9 | Income | 2 × 3 |
| 10 | Instruments | 2 × 3 |
| 11 | Relics | 2 × 3 |
| 12 | Spell scrolls and the Grail | 2 × 3 |
| 13 | Sets: Pilgrim's Road and the Armor of the Dawn Covenant | 2 × 3 |
| 14 | Sets: the Ashen Court Regalia and the Unbound's Trophies | 2 × 3 |
| 15 | Set: the Regalia of the Firstborn | 2 × 2 |
| 16 | Combination: the Wizard's Well | 2 × 2 |
| 17 | Combination: the Statue of Legion | 2 × 2 |
| 18 | Combination: the Shackles of War | 2 × 2 |
| 19 | Combination: the Elixir of Life | 2 × 2 |
| 20 | Combination: the Ring of the Magi | 2 × 2 |
| 21 | Combination: the Cornucopia | 2 × 2 |
| 22 | Combination: the Angelic Alliance | 2 × 3 |
| 23 | Combination: the Regalia of the Undead King | 2 × 2 |
| 24 | Combination: the Bow of the Sharpshooter | 2 × 2 |
| 25 | Slot glyphs: worn places | 2 × 3 |
| 26 | Slot glyphs: rings, boots, misc | 2 × 2 |
| 27 | [Paper doll costumes](#27--paper-doll-costumes) | four pictures and a fallback |

## Arms and armour

### 1 · Weapons (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 an old straight arming sword lying on the diagonal, the hilt at the lower left, the blade
pitted with brown rust and nicked along the edge but bright where the rust has flaked away, a plain iron cross-guard, a grip of worn
dark leather, a dull iron pommel; 2 a long-hafted war axe standing upright, a broad crescent blade of dark hammered iron with a crude
notch in it, the haft of pale ash wood wrapped in rawhide, two horsehair tassels and a red-painted bone bead hanging below the head; 3
a slender curved single-edged blade shaped like a long leaf, pale silver steel with a faint vein pattern etched along it, a guard of
two carved wooden leaves, a grip wound with green cord, an empty ring on the pommel where its twin once hung; 4 a swamp flail: a short
haft of black bog oak bound in green-scaled hide, a heavy chain with wet green weed in its links, and a round head of dark bone
studded with long curved reptile teeth for spikes; 5 a huge crude club: a raw log with its bark half stripped, a heavy grey boulder
lashed to the thick end with ropes and two iron bands, a rough leather grip at the thin end; 6 a long two-handed sword of black iron
with a wavy flame-shaped edge, cracks of molten orange glowing down the blade from the hilt, a cross-guard of two curled black horns,
a dark ruby pommel; the glow only inside the cracks
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_rusted-blade` | Rusted Blade |
| 2 | `icon_artifact_centaurs-ax` | Centaur's Axe |
| 3 | `icon_artifact_wardens-edge` | Warden's Edge |
| 4 | `icon_artifact_lizard-warriors-flail` | Lizard Warrior's Flail |
| 5 | `icon_artifact_ogres-club-of-havoc` | Ogre's Club of Havoc |
| 6 | `icon_artifact_sword-of-hellfire` | Sword of Hellfire |

### 2 · Relic weapons and shields (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a long dagger made of one huge curved dragon fang, old yellowed bone cracked with age, its
root wrapped in black leather for a grip and capped with a ring of tarnished silver, a faint cold green light deep in the fang; 2 an
ancient double-bitted axe, two wide flaring blades of black knapped stone bound to a thick dark haft with sinew, the haft cut with
many notches, a braid of black hair and a bear's claw hanging from it; 3 a small round wooden shield, dented and scraped, its paint
worn through in three layers, white over red over blue, an iron rim with one rivet missing, a plain iron boss; 4 a heavy square shield
of thick grey steel, its face carved in deep angular knotwork around a stern bearded face in relief, the corners reinforced with
bronze plates and big round rivets; 5 a small round buckler made of one great domed scale, dark teal-green and glistening wet as if
alive, ringed with smaller scales and a rim of black bone, a few drops of water running off its edge; 6 a huge rough shield cut from a
city gate: heavy oak planks with old iron hinges and a broken bolt still on them, splintered at the edges, a faded white sun painted
on it and smeared over with a red handprint
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_bone-dragons-fang` | Bone Dragon's Fang |
| 2 | `icon_artifact_orcs-first-axe` | Orcs' First Axe |
| 3 | `icon_artifact_squires-shield` | Squire's Shield |
| 4 | `icon_artifact_shield-of-the-dwarven-lords` | Shield of the Dwarven Lords |
| 5 | `icon_artifact_buckler-of-the-lizard-king` | Buckler of the Lizard King |
| 6 | `icon_artifact_targ-of-the-rampaging-ogre` | Targ of the Rampaging Ogre |

### 3 · Helms and crowns (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a soft square-topped scholar's cap of dark blue felt, worn shiny at the edge, a small brass
button on top and a short faded tassel, a goose quill tucked into its band; 2 a slender open helm of polished white alabaster carved
like a unicorn's head, a long spiral horn rising from the brow, the cheek guards carved as a flowing mane, fine silver edging; 3 a
thin circlet of dark silver set with one large moonstone at the front, the stone half covered by a curved silver lid like a waning
moon, a pale cold light inside the stone; 4 a closed helm of black iron with a narrow T-shaped visor, two horns twisting unevenly, one
up and one back, its plates riveted in a restless crooked pattern, a dull red glow inside the visor slit; 5 a jagged crown of
blackened iron spikes like a ring of burnt branches, orange embers glowing in the cracks of the metal, a large dark red stone at the
front like a smouldering coal; 6 a second take of the helm of chaos (cell 4)
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_scholars-cap` | Scholar's Cap |
| 2 | `icon_artifact_helm-of-the-alabaster-unicorn` | Helm of the Alabaster Unicorn |
| 3 | `icon_artifact_crown-of-the-waning-eye` | Crown of the Waning Eye |
| 4 | `icon_artifact_helm-of-chaos` | Helm of Chaos |
| 5 | `icon_artifact_ember-crown` | Ember Crown |
| 6 | (spare) | A second take of the helm of chaos (cell 4) |

### 4 · Armour (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a breastplate of grey-brown petrified bark, the grain of the wood turned to stone, shaped to
a chest, fastened with green leather straps and carved wooden buckles, a few patches of living moss on it; 2 a coat of heavy
overlapping scales, deep teal-green with pale grey edges, sewn onto dark leather with coarse thread, the collar made of the basilisk's
spiked neck frill; 3 a crude sleeveless tunic of thick grey hide crossed by many mismatched leather straps and buckles of every size,
one large round eye painted in ochre on the chest; 4 a heavy breastplate of red-black iron, a yellow crust of sulphur in its seams and
a dull orange heat glowing in its cracks, a snarling demon's face moulded on the chest; 5 a cuirass of large dragon scales in deep
bronze and dark red overlapping like roof tiles, a high collar of bigger scales, the edges trimmed with dark gold; 6 a second take of
the tunic of the cyclops king (cell 3)
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_breastplate-of-petrified-wood` | Breastplate of Petrified Wood |
| 2 | `icon_artifact_scales-of-the-greater-basilisk` | Scales of the Greater Basilisk |
| 3 | `icon_artifact_tunic-of-the-cyclops-king` | Tunic of the Cyclops King |
| 4 | `icon_artifact_breastplate-of-brimstone` | Breastplate of Brimstone |
| 5 | `icon_artifact_dragon-scale-armor` | Dragon Scale Armor |
| 6 | (spare) | A second take of the tunic of the cyclops king (cell 3) |

### 5 · Cloaks and boots (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a hooded mantle woven of thick green moss and grey lichen, small dry leaves and tiny white
flowers in it, its hem fraying into fine roots, laid open; 2 a short cape of light grey-blue cloth billowing to one side as if caught
in a strong wind, a silver clasp shaped like a swift's wings at the collar; 3 a long hooded cloak of deep black cloth that seems to
swallow the light, its folds barely visible, its edges fraying into thin threads of darkness, a clasp of dull violet stone; 4 a pair
of tall light running boots of spotted tawny beast hide laced up the front, flexible soles, small bronze spurs shaped like turning
wheels at the heels; 5 a pair of tall supple riding boots of brown leather, small silver wings at the ankles, the dust of the road on
the toes; 6 a second take of the recanter's cloak (cell 3)
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_mantle-of-the-last-grove` | Mantle of the Last Grove |
| 2 | `icon_artifact_cape-of-velocity` | Cape of Velocity |
| 3 | `icon_artifact_recanters-cloak` | Recanter's Cloak |
| 4 | `icon_artifact_boots-of-the-wheel-runner` | Boots of the Wheel-Runner |
| 5 | `icon_artifact_boots-of-speed` | Boots of Speed |
| 6 | (spare) | A second take of the recanter's cloak (cell 3) |

## Jewellery

### 6 · Amulets (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a round badge of black coal set in a bronze rim, a faint warm orange glow deep in the coal,
hanging from a short red ribbon; 2 a silver reliquary pendant on a chain, a small glass window in it showing a pale finger bone, a
lion engraved on the silver around it; 3 a smooth grey river pebble on a plain leather cord, a single polished bronze gear tooth set
into it, its surface oddly slick; 4 a large murky green-gold gem like an eye with a vertical slit pupil, set in a ring of black bog
wood and small teeth, on a cord of braided reeds; 5 an amulet of blackened silver shaped like a spider's web, a single pale blue
crystal in its centre like a drop of daylight, on a fine black chain; 6 a second take of the pendant of free will (cell 3)
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_badge-of-courage` | Badge of Courage |
| 2 | `icon_artifact_pendant-of-courage` | Pendant of Courage |
| 3 | `icon_artifact_pendant-of-free-will` | Pendant of Free Will |
| 4 | `icon_artifact_eye-of-the-swamp` | Eye of the Swamp |
| 5 | `icon_artifact_amulet-of-the-deep` | Amulet of the Deep |
| 6 | (spare) | A second take of the pendant of free will (cell 3) |

### 7 · Rings (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a plain heavy ring of dark iron, slightly rough, worn smooth on one side, no stone; 2 a slim
silver ring set with a small compass rose of mother-of-pearl, a tiny feather engraved on either side of it; 3 a gold ring holding a
clear crystal dome, a small pale white-violet flame burning inside the dome; 4 a ring of pale blue-white stone carved as water rising
in a spiral around the finger, a clear drop-shaped sapphire on top
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_iron-band` | Iron Band |
| 2 | `icon_artifact_ring-of-the-wayfarer` | Ring of the Wayfarer |
| 3 | `icon_artifact_ring-of-pale-fire` | Ring of Pale Fire |
| 4 | `icon_artifact_ring-of-the-wellspring` | Ring of the Wellspring |

## Wondrous items

### 8 · Elemental orbs (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four orbs are one kind of item: the same size,
each a clear glass sphere held in the same cradle of three old bronze claws on a short round stand, its element sealed inside the
glass. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no
numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 air: pale grey-white clouds
swirling inside the glass with tiny threads of lightning; 2 earth: layers of brown and ochre silt and small stones settling inside the
glass, a tiny green sprout on top; 3 fire: churning orange and red flames inside the glass; 4 water: dark blue water inside the glass,
whipped by slanting rain, a wave curling
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_orb-of-the-firmament` | Orb of the Firmament |
| 2 | `icon_artifact_orb-of-silt` | Orb of Silt |
| 3 | `icon_artifact_orb-of-tempestuous-fire` | Orb of Tempestuous Fire |
| 4 | `icon_artifact_orb-of-driving-rain` | Orb of Driving Rain |

### 9 · Income (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a woodcutter's felling axe, a long worn hickory handle and a plain wedge-shaped steel head,
the edge freshly ground, a few wood chips stuck to it; 2 a miner's brass oil lamp with a hook on top, its glass chimney sooty, a small
bright steady yellow flame inside, raindrops on the glass; 3 a small drawstring pouch of dark violet leather stitched with silver,
open, chunks of raw grey-black iron ore spilling from it; 4 a stout pouch of green-dyed leather, open, short neat logs and sticks of
windfall wood poking out of it, a dry oak leaf on the flap; 5 a small coin purse of white leather embroidered with a gold sun, its
clasp open, a few gold coins spilling out; 6 a big heavy money bag of worn brown canvas tied with rope, stuffed full, old gold coins
of many different mints pouring from its mouth
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_woodcutters-axe` | Woodcutter's Axe |
| 2 | `icon_artifact_miners-lamp` | Miner's Lamp |
| 3 | `icon_artifact_endless-pouch-of-ore` | Endless Pouch of Ore |
| 4 | `icon_artifact_endless-pouch-of-lumber` | Endless Pouch of Lumber |
| 5 | `icon_artifact_endless-purse-of-gold` | Endless Purse of Gold |
| 6 | `icon_artifact_endless-bag-of-gold` | Endless Bag of Gold |

### 10 · Instruments (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a pair of long riding gauntlets of tan leather with flared cuffs, a small horseshoe stamped
on the back of each; 2 a short brass spyglass drawn out to its full length, green verdigris on the brass as if from the sea, a glint
on the lens; 3 a round hand-held lens of several rings of ground glass in a brass frame engraved with measuring marks, a folding brass
handle, like a small astrolabe with glass in it; 4 a leather satchel with its flap open, three corked glass vials standing in it: red
crystals, silver quicksilver and yellow sulphur powder; 5 a tall ornate hourglass in a gilded frame of twisted columns, gold sand
trickling down, the lower bulb never quite full; 6 a round hand mirror in a frame of black twisted iron like roots, its glass pure
black and reflecting nothing, a faint violet sheen along its edge
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_equestrians-gloves` | Equestrian's Gloves |
| 2 | `icon_artifact_spyglass` | Spyglass |
| 3 | `icon_artifact_speculum` | Speculum |
| 4 | `icon_artifact_alchemists-satchel` | Alchemist's Satchel |
| 5 | `icon_artifact_gilded-hourglass` | Gilded Hourglass |
| 6 | `icon_artifact_mirror-of-the-lightless` | Mirror of the Lightless |

### 11 · Relics (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and
2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 a broken-off curved piece of a vast bronze gear wheel, its teeth worn, warm orange light
pulsing from a crack inside it like a heartbeat; 2 a war banner on a short pole, the white cloth torn and scorched along its edge, a
rising sun in pale gold on it, the pole topped with a gilded spear point; 3 a gnarled twisted piece of ancient root, dark heartwood
with soil still on it, small green shoots growing from its knots; 4 a thick old book lying open, bound in pale leather with brass
corners, its pages blank, faint golden lines appearing on one page like writing that is not yet there; 5 a huge bulging sack of heavy
cloth, its neck torn open by a claw, a mound of gold coins, gems and a small crown spilling out, one great red dragon scale lying on
top; 6 a large seed the size of a fist, polished like walnut wood, a branching tree pattern of fine gold veins on its shell, cracked
at the top where a tiny green sprout pushes out
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_heart-of-the-wheel` | Heart of the Wheel |
| 2 | `icon_artifact_dawn-banner` | Dawn Banner |
| 3 | `icon_artifact_root-of-the-oldest-tree` | Root of the Oldest Tree |
| 4 | `icon_artifact_unwritten-codex` | Unwritten Codex |
| 5 | `icon_artifact_endless-sack-of-gold` | Endless Sack of Gold |
| 6 | `icon_artifact_seed-of-the-world-tree` | Seed of the World Tree |

### 12 · Spell scrolls and the Grail (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. Cells 1 to 4 are one kind of item, a spell scroll,
growing grander from cell to cell. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a
small rolled scroll of plain parchment tied with string, sealed with a plain brown wax seal; 2 a rolled parchment scroll on two short
wooden rods, tied with a blue ribbon, a red wax seal pressed with a star; 3 a larger scroll of fine vellum on dark wooden rods with
silver caps, half unrolled to show faint glowing arcane patterns, a violet wax seal; 4 a grand scroll on rods of gold, the vellum
edged with gold leaf, three wax seals in black, red and gold on ribbons, a soft white glow at the edges of the roll; 5 a simple
ancient chalice of old gold, worn and dented, set with a few rough uncut gems, a soft warm golden light rising from inside the cup; 6
a second take of the grail (cell 5)
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_spell-scroll-1` | Spell Scroll I |
| 2 | `icon_artifact_spell-scroll-2` | Spell Scroll II |
| 3 | `icon_artifact_spell-scroll-3` | Spell Scroll III |
| 4 | `icon_artifact_spell-scroll-4` | Spell Scroll IV |
| 5 | `icon_artifact_grail` | Grail |
| 6 | (spare) | A second take of the grail (cell 5) |

## Sets

### 13 · Sets: Pilgrim's Road and the Armor of the Dawn Covenant (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. Two sets, each of three pieces that share one
material and one mark: cells 1 to 3 are Pilgrim's Road, worn travel gear of brown leather and undyed wool, each marked with a small
pilgrim's scallop shell of tin; cells 4 to 6 are the Armor of the Dawn Covenant, white steel and gold, each marked with a small gold
sunburst. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels,
no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a pair of old pilgrim's boots
of brown leather, cracked and patched, the soles worn thin, the straps knotted, a tin scallop badge on one; 2 a heavy travelling cloak
of undyed wool stained with mud, dust and salt, its hem torn, a tin scallop clasp; 3 a single old gold coin worn smooth with a hole
through it, hung on a leather thong beside a small tin scallop; 4 a thick white wax candle in a gold holder with a sunburst dish, wax
running down its side, a small steady flame; 5 a heavy polished breastplate of white steel with gold-trimmed edges, rows of rivets, a
gold sunburst on the chest; 6 a kite shield of white steel blackened by fire, ash grey over its lower half, the gold sunburst on it
scorched but still showing
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_pilgrims-boots` | Pilgrim's Boots |
| 2 | `icon_artifact_weathered-cloak` | Weathered Cloak |
| 3 | `icon_artifact_hearth-charm` | Hearth Charm |
| 4 | `icon_artifact_candle-of-the-pious` | Candle of the Pious |
| 5 | `icon_artifact_plate-of-the-faithful` | Plate of the Faithful |
| 6 | `icon_artifact_aegis-of-ash` | Aegis of Ash |

### 14 · Sets: the Ashen Court Regalia and the Unbound's Trophies (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. Two sets, each of three pieces that share one
material and one mark: cells 1 to 3 are the Ashen Court Regalia, blackened silver and ash grey, each set with a small ember-red gem;
cells 4 to 6 are the Unbound's Trophies, a hunter's raw bone, teeth, hide and sinew. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a heavy signet ring of blackened silver, its flat face engraved with a pair of
balance scales, a small ember-red gem beside them; 2 a short sceptre of black iron, its head a cage of curled iron claws holding an
ember-red gem that glows like a coal; 3 a thick closed ledger bound in grey leather with blackened silver corners and a lock, a small
ember-red gem on the clasp; 4 a talisman of teeth strung on braided reeds around a polished river stone, green moss growing on the
stone; 5 a flat round token of white bone with a hole through it, an arrowhead carved on its face, on a sinew thong with two feathers;
6 a squat war drum of hide stretched over a hollowed log, painted with red clan marks, laced with sinew, two bone drumsticks tucked
into its cords
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_ring-of-reckoning` | Ring of Reckoning |
| 2 | `icon_artifact_sceptre-of-cinders` | Sceptre of Cinders |
| 3 | `icon_artifact_ledger-of-debts` | Ledger of Debts |
| 4 | `icon_artifact_marsh-talisman` | Marsh Talisman |
| 5 | `icon_artifact_hunters-mark` | Hunter's Mark |
| 6 | `icon_artifact_war-drum` | War-Drum |

### 15 · Set: the Regalia of the Firstborn (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four pieces are one set: massive and ancient,
grey stone and old bronze green with patina, each carved with the same mark, a great wheel with eight spokes. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with
the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a tall crown of old bronze with grey stone panels,
eight thin spires around it, a pale blue crystal over the brow; 2 a huge short broad-bladed sword, the blade grey steel like stone,
chipped and stained, the hilt of old bronze with the wheel on its pommel; 3 a massive cuirass of curved plates of grey stone and
bronze like a piece of a vast machine's housing, the wheel carved in its centre; 4 a huge tall rectangular shield made of one block of
grey wall stone, bronze bands around its edges, a worn wheel carved in the middle
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_crown-of-the-supreme-magi` | Crown of the Supreme Magi |
| 2 | `icon_artifact_titans-gladius` | Titan's Gladius |
| 3 | `icon_artifact_titans-cuirass` | Titan's Cuirass |
| 4 | `icon_artifact_sentinels-shield` | Sentinel's Shield |

## Combinations

### 16 · Combination: the Wizard's Well (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Academy work of clear blue-white glass, pale silver wire and cut crystal; each piece holds a small bright
blue-white spark that never settles. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a
teardrop talisman of clear blue-white glass on a silver chain, a bright spark floating inside it; 2 a glass orb the size of a fist on
a small silver tripod, full of slowly swirling blue-white light; 3 a small coal glowing blue-white in a little cage of silver wire on
a short chain; 4 a small round well-head of pale stone and silver brimming with glowing blue-white water, the glass orb set on its
rim, the teardrop talisman and the caged coal hanging from its little silver crank
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_talisman-of-mana` | Talisman of Mana |
| 2 | `icon_artifact_mystic-orb-of-mana` | Mystic Orb of Mana |
| 3 | `icon_artifact_charm-of-mana` | Charm of Mana |
| 4 | `icon_artifact_wizards-well` | Wizard's Well |

### 17 · Combination: the Statue of Legion (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. One statue of a soldier of a lost army, pale grey marble with old gold inlay on the armour, broken into
three; the broken edges rough. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1
the marble head of a helmeted soldier broken off at the neck, a stern face, a crested helmet with gold inlay; 2 the marble torso of an
armoured soldier broken at the neck, arms and hips, a breastplate with gold inlay; 3 the marble legs of the soldier from the hips
down, in greaves, standing on a square marble base with gold inlay; 4 the whole statue standing on its square base, head, torso and
legs joined, the breaks still showing as seams filled with gold, a spear upright in its hand
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_head-of-legion` | Head of Legion |
| 2 | `icon_artifact_torso-of-legion` | Torso of Legion |
| 3 | `icon_artifact_legs-of-legion` | Legs of Legion |
| 4 | `icon_artifact_statue-of-legion` | Statue of Legion |

### 18 · Combination: the Shackles of War (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Heavy black hand-forged iron with hammer marks, a red-painted clan mark on each piece. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with
the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a single heavy open iron shackle with a thick hinge
and one broken link hanging from it; 2 a short coil of thick iron chain links, one link painted red; 3 a heavy iron neck collar open
on its hinge, blunt spikes on the outside, a big ring at the front; 4 the collar, the chain and the shackle joined: the chain running
from the collar's ring to the shackle, coiled heavily between them
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_shackle-of-war` | Shackle of War |
| 2 | `icon_artifact_chain-of-war` | Chain of War |
| 3 | `icon_artifact_collar-of-war` | Collar of War |
| 4 | `icon_artifact_shackles-of-war` | Shackles of War |

### 19 · Combination: the Elixir of Life (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Living green: vine green, glowing amber sap and pale silver, small leaves on each piece. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with
the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a small glass vial stoppered with wax, full of
glowing golden-amber tree sap, a leaf tied to its neck; 2 a ring that is a living green vine twisted around itself, two tiny leaves
growing from it; 3 a pale silver ring set with a small heart of green jade, a leaf engraved on either side; 4 a tall crystal flask of
glowing golden-green elixir, the silver ring set around its neck as a collar and the vine ring growing around it, a stopper of green
leaves
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_vial-of-lifeblood` | Vial of Lifeblood |
| 2 | `icon_artifact_ring-of-vitality` | Ring of Vitality |
| 3 | `icon_artifact_ring-of-life` | Ring of Life |
| 4 | `icon_artifact_elixir-of-life` | Elixir of Life |

### 20 · Combination: the Ring of the Magi (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Brass and deep blue enamel sprinkled with tiny silver stars, fine engraved lines of orbits. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with
the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a brass ring with a band of deep blue enamel
sprinkled with tiny silver stars; 2 an apprentice's stiff collar of deep blue cloth with brass clasps, tiny silver stars stitched on
it; 3 a short deep blue cape laid open, its lining a star chart of silver stars joined by fine lines; 4 a large brass ring set with a
round deep blue stone holding a tiny swirl of silver stars, thin brass orbits circling the stone like an orrery, the blue enamel band
below
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_ring-of-conjuring` | Ring of Conjuring |
| 2 | `icon_artifact_collar-of-conjuring` | Collar of Conjuring |
| 3 | `icon_artifact_cape-of-conjuring` | Cape of Conjuring |
| 4 | `icon_artifact_ring-of-the-magi` | Ring of the Magi |

### 21 · Combination: the Cornucopia (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Old gold-brown horn and bronze, each piece giving one of the rare resources without end. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with
the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a heavy bronze-capped glass vial tipped on its side,
bright liquid quicksilver pouring from its lip; 2 a short brown cloak whose hem is grown over with clusters of clear pink-white
crystal shards, one shard falling from it; 3 a thick bronze ring holding a lump of bright yellow sulphur, a thin thread of yellow
smoke rising from it; 4 a great curved horn of old gold-brown horn bound in bronze, quicksilver, clear crystals and yellow sulphur
spilling from its mouth
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_everpouring-vial-of-mercury` | Everpouring Vial of Mercury |
| 2 | `icon_artifact_everflowing-crystal-cloak` | Everflowing Crystal Cloak |
| 3 | `icon_artifact_eversmoking-ring-of-sulfur` | Eversmoking Ring of Sulfur |
| 4 | `icon_artifact_cornucopia` | Cornucopia |

### 22 · Combination: the Angelic Alliance (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The six items are one relic and its parts: cells 1 to
5 are five separate pieces in one shared material and look, and cell 6 is the same five pieces joined into one whole, each piece still
recognisable in it. Bright steel and white gold, white feathered wings, deep blue enamel and pale blue gems, each piece with a pair of
wings. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no
numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a long straight sword of bright
steel standing point down, its cross-guard a pair of spread white-gold wings, the grip wound in a spiral of deep blue and gold, a pale
blue gem in the gold pommel; 2 a heater shield of deep blue enamel with a golden rampant lion, the enamel cracked to show older red
and white paint beneath, a riveted gold rim, a pair of white-gold wings spread along its top edge; 3 a necklace of heavy white-gold
chain links laid in a loop, holding a medallion of a radiant gold sun between two small white-gold wings, a pale light in the sun's
centre; 4 an open-faced helm of bright steel trimmed with white gold, a band of deep blue enamel around the brow with a pale blue gem
at its front, a pair of white feathered wings sweeping up and back from its sides; 5 a breastplate of bright steel with white-gold
edges and rows of small gold rivets, a pair of folded white-gold wings carved across the chest and a pale blue gem where they meet,
deep blue enamel at the collar; 6 the five joined: the breastplate in the middle with the winged helm resting above its collar, the
lion shield over its lower half, the sword standing point down in front of the shield with the necklace wound around its hilt, great
white wings spreading behind them all, a soft white light along the blade
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_sword-of-judgement` | Sword of Judgement |
| 2 | `icon_artifact_lions-shield-of-courage` | Lion's Shield of Courage |
| 3 | `icon_artifact_celestial-necklace-of-bliss` | Celestial Necklace of Bliss |
| 4 | `icon_artifact_seraphs-helm` | Seraph's Helm |
| 5 | `icon_artifact_breastplate-of-the-vow` | Breastplate of the Vow |
| 6 | `icon_artifact_angelic-alliance` | Angelic Alliance |

### 23 · Combination: the Regalia of the Undead King (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Old yellowed bone, blackened iron and tarnished silver, a cold green light. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 a cuirass made of a real rib cage of yellowed bone bound with black
iron bands and leather straps; 2 a black iron sword snapped halfway into a jagged shard, grave dirt on it, a cold green glint along
its edge; 3 a helmet made of a large skull capped with black iron, a dried quill pushed through a strap at its side; 4 the rib-cage
cuirass with the skull helmet resting on its collar and the black shard thrust through it crosswise, a tattered royal mantle of dark
purple over one shoulder, cold green light in the skull's eye sockets
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_rib-cage` | Rib Cage |
| 2 | `icon_artifact_blackshard-of-the-dead-knight` | Blackshard of the Dead Knight |
| 3 | `icon_artifact_skull-helmet` | Skull Helmet |
| 4 | `icon_artifact_undead-king-regalia` | Regalia of the Undead King |

### 24 · Combination: the Bow of the Sharpshooter (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ARTIFACT`

```text
Game artifact icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each icon one magical item
lying alone, seen whole in a slight three-quarter view from above, with believable form and real materials (worn iron and steel, gold,
silver, bronze, bone, wood, leather, cloth, glass, stone, gems). One warm key light from the upper left, deep shadows on the lower
right, the same light on every item; a full range of values, fine detail, wear, scratches and subtle colour variation instead of flat
fills; edges made by light and shadow, not by drawn lines. Every item as large as its cell allows, a ring as big in its cell as a
sword, with one clear silhouette that reads at 32 px. Magic shows only where a cell names it, as a small glow inside the item itself,
never as an aura, sparkles or haze around it. Natural colours, no coloured backdrop: the game sets each icon on a tile tinted by its
rarity. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. The four items are one relic and its parts: cells 1
to 3 are three separate pieces in one shared material and look, and cell 4 is the same three pieces joined into one whole, each piece
still recognisable in it. Red-brown cherrywood, shining white unicorn hair and pale silver leafwork. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 an unstrung elegant recurve bow of polished red-brown cherrywood,
silver leaf caps on its tips; 2 a coiled bowstring of braided shining white hair with silver loops at both ends; 3 a necklace of fine
silver chain with a silver pendant of a leaping deer framed by a leaf; 4 the cherrywood bow strung with the white hair string, the
silver necklace wound around its grip, one silver-fletched arrow nocked
```

| # | File | Artifact |
|---|---|---|
| 1 | `icon_artifact_bow-of-elven-cherrywood` | Bow of Elven Cherrywood |
| 2 | `icon_artifact_bowstring-of-the-unicorns-mane` | Bowstring of the Unicorn's Mane |
| 3 | `icon_artifact_necklace-of-swiftness` | Necklace of Swiftness |
| 4 | `icon_artifact_bow-of-the-sharpshooter` | Bow of the Sharpshooter |

## Slots and the paper doll

The figure sits behind the [equipment slots](../../design/presentation.md#hero-and-exchange-screens).
The aluminium glyph sheets below are retained for reference. The paper doll leaves empty slots blank.

### 25 · Slot glyphs: worn places (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the
front, a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine
scratches, small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium
palette: light silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the
recesses and engraved lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never
mirror-bright. One metal only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top
left, a thick near-black outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no
cast shadow, no background. Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24
px. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 a closed helm seen from the front, a narrow eye slit, a short crest;
2 an amulet: a round pendant hanging from a chain drawn as a V; 3 a hooded cloak hanging straight, seen from the back, its hem in
three folds; 4 a breastplate seen from the front, its shoulders and waist flaring; 5 a sword pointing up, a broad cross-guard and a
round pommel; 6 a kite shield seen from the front, a plain boss in its upper half
```

| # | File |
|---|---|
| 1 | `slot_head` |
| 2 | `slot_neck` |
| 3 | `slot_cloak` |
| 4 | `slot_body` |
| 5 | `slot_weapon` |
| 6 | `slot_shield` |

### 26 · Slot glyphs: rings, boots, misc (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the
front, a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine
scratches, small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium
palette: light silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the
recesses and engraved lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never
mirror-bright. One metal only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top
left, a thick near-black outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no
cast shadow, no background. Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24
px. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 a ring seen at a slight angle, one square stone on top; 2 a tall boot
in profile, the toe pointing right; 3 a small pouch tied at the neck with a drawstring; 4 a second take of the ring (cell 1)
```

| # | File |
|---|---|
| 1 | `slot_ring` |
| 2 | `slot_boots` |
| 3 | `slot_misc` |
| 4 | (spare) |

### 27 · Paper doll costumes

**Prompt** · 1024 × 1536 each · transparent PNG · one full-length figure per file

Keep the same canvas and vertical alignment across all four pictures. In the shared prompt replace `CLASS`
with Might or Magic and `DESIGN` with the corresponding paragraph below.

```text
A single original dark-fantasy RPG inventory paper doll for the CLASS hero type. One standalone full-body painted
character cutout, transparent PNG with real alpha. Tall portrait canvas. Orthodox straight-on front elevation,
symmetrical, calm, perfectly upright like an armour stand, neutral adult proportions, hands open and relaxed a short
distance away from hips, feet planted apart, whole from head to toe, centred, fills 96 percent of the canvas height. No
cropping. Faceless, no visible skin, fully dressed. DESIGN
Hand-painted realistic medieval fantasy game art. Entire palette monochrome desaturated blue-grey slate, gunmetal and
pewter. Soft directional silver light from upper left catches the contours and a few engraved bevels, charcoal shadow
masses with readable lighter planes. Dramatic sculpted folds and convincing material texture, strong simple silhouette
readable at 200px tall. This is subdued background art behind colourful gear slots. Leave the chest and belt centre
quiet, put the distinctive forms at shoulders and sides. No text, no slots, no frame, no scenery, no floor or cast
shadow, no aura, no glow, no particle effects, no weapons, no shield, no held objects, no gold, no bright accents, no
insignia.
```

**Might · `doll_might_male.png`**

```text
Might is a powerful knight in a fitted suit of dark burnished steel plate. Closed angular visor helm. Very broad angular
layered plate pauldrons sweeping outward, crisp overlapping spaulders, articulated gauntlets extending slightly away
from hips, steel cuirass with a strong central ridge, narrow belt, segmented faulds, short split mail skirt. Two clearly
separate sturdy legs, boldly sculpted knee guards, tapering plated greaves and sabatons. No cloak or long cloth.
```

**Magic · `doll_magic_female.png`**

```text
Magic is an archmage in rich heavy graphite velvet robes. A deep pointed hood with a completely shadowed interior and a
high standing collar fanning out behind the hood, sloping shawl shoulders with elegant narrow silver embroidered
borders. A fitted waist above a narrow travelling robe with a modest flare. Generous hanging
bell sleeves with graceful pointed cuffs. Fine crescent filigree at the sleeve ends and hem. A pair of dark gloved
hands. No armour. Overlapping front panels with crescent and vine trim roll back in curved folds above the knees.
Show the dark lining, charcoal trousers and both tall leather boots with crescent cuffs. Feet close together.
```

For the two companion pictures, attach the first picture of that class and prepend this instruction.

```text
Create a companion piece to this reference. Match the reference's art style, scale, stance, tonal range, light and
canvas proportions exactly, but change the costume and silhouette as specified.
```

**Might · `doll_might_female.png`**

```text
Might, adult female knight in fully enclosing burnished dark steel plate. Slender athletic proportions, feminine
silhouette with tapered waist and broader hips. Closed visor helm. Gracefully upswept, wing-shaped pauldrons of layered
overlapping curved steel feathers, gauntlets extending slightly away from hips. A smooth single-piece fluted cuirass
fitted at the waist, a slim belt, distinctive flared skirt of petal-shaped steel faulds, two pointed fabric tails
flowing down behind the legs almost to the calves, open between the legs. Two clearly separate legs with gracefully
sculpted knee guards, tapering plated greaves and sabatons. Practical protective armour with flat chest, no exposed
skin, no heels.
```

**Magic · `doll_magic_male.png`**

```text
Magic, adult male archmage, strong broad angular masculine silhouette. He wears a tall pointed hood with a completely
shadowed interior, a broad squared-off embroidered shoulder mantle draped over the upper arms and fastened by two ornate
round silver clasps. Thick heavy layered graphite wool and velvet robes fall straight down like a column. A pair of wide
silver-edged embroidered vertical stole bands extend from the shoulders to mid calf. Wide square-cut hanging sleeves,
gloved hands. A short tailored front layer ends above the knees. Twin diamond-trimmed panels sweep to each side
with dark lining behind the legs. Show the charcoal trousers and both tall leather boots with turned cuffs, straps
and silver buckles. Feet close together. No armour.
```

Import the four costumes with mipmaps and a 1024 px size limit. Check `game-hero-figures` for shoulder
and hem clearance between the slots, including the smaller exchange versions.

#### Neutral fallback

**Prompt** · 1024 × 1536 · negative `NEG-DOLL`

```text
A plain standing human figure for a game's equipment screen, seen straight from the front, whole from the top of the head to the feet:
neutral and featureless like a tailor's mannequin carved in dark slate, a smooth oval head with no face, broad shoulders, the arms
held a little away from the body and the hands open, the legs slightly apart, of no particular people or sex. Dark blue-grey matte
stone with a faint grain, soft light from the top left, a subtle lighter edge along the left side so the shape reads on a dark panel,
no other detail. Painterly and realistic, not a cartoon. Transparent background, PNG with alpha, the figure centred and filling the
height of the picture.
```

Save it as `doll.png` (cropped to the figure) beside the costumes.

## After generating

1. Put the icons of one slot side by side at 32 px: each is named at a glance, and no two could be mixed up.
2. Put a combination's four icons side by side: the three parts are plainly the relic's pieces, and a set's pieces plainly belong
   together.
3. Check for a cartoon look (thick outlines, flat colour fills, bubbly shapes, plastic shine), for glows and auras around an item, and
   for letters on scrolls and books, and regenerate such a sheet.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/game/colour/artifacts/` (the slot glyphs and the doll in
   `icons/game/alu/gear/`) and add a line to `icons/CREDITS.md` with the tool and
   its licence terms.
