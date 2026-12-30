# Hero portrait prompts (for an image-generating model)

Prompts for the **hero portraits** (the hero list, the hero screen, the tavern's cards, the exchange screen, the information windows).
One portrait for each of the 176 heroes in `heroes.csv` ([hero-roster.md](../hero-roster.md)): the 128 standard heroes and the 48
campaign heroes. The town pictures are in [town-picture-prompts.md](town-picture-prompts.md). Generated as **sheets of 4 (2 × 2)** like the icons ([icon-prompts.md](icon-prompts.md)), so the four heroes of a sheet
come out matching. The designs are original.

## Use a prompt

Copy the sheet's **Prompt** block whole and paste the negative block it names (below) where the model takes a negative prompt.
Generate at the size given, cut the sheet and save each cell as the table's File (`.png`); the table rows are the cells in order (top
row left to right, then the bottom row). Each playable town's heroes fill five sheets: warriors 1–4, warriors 5–8, mages 1–4, mages
5–8 and its four campaign heroes; Conflux and Dragon Utopia fill two sheets each. Do not paraphrase a prompt: the wording keeps the
sheets consistent with each other.

## Shared wording

The style paragraph ("Game hero portrait sheet in a realistic…"), the town look ("Haven heroes: …"),
and the grid sentence ("4 separate icons arranged in a grid…") are repeated word for word in each prompt so each is ready to paste. A
change to one of them must be made in every prompt that has it: search for its first words.

## Negative prompts

**`NEG-HERO`** (every hero sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, top of the head cut off, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime,
manga, chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game
icon, casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes,
glossy plastic, smooth airbrushed gradients, oversaturated colours, candy colours, background scenery, frame, full body, two people in
one cell, glamour, clean flawless skin, smooth doll-like face, heroic cartoon jaw, modern clothes, real-world symbols, another game's
character, faded colours, washed out, low contrast, muted colours, grey cast, identical faces, same face, twins, sisters, matching
outfits, one colour scheme for all, everyone in armour, hands, fingers, held objects, books, staves, wands, vials, lanterns, torches,
censers, weapons in hand, half body, bust with wide shoulders, every head turned the same way, head tipped back, looking up at the
sky, face seen from below, short-haired women, women with shaved heads, fireball, floating fire, magic particles, floating motes,
sparks in the air, glowing orb, smoke wisps, floating objects, spell effects, flying insects, bees, flies, moths, JRPG character art, idealised pretty-boy face
```

## Output for every icon

- **Sheet**: 2 × 2 at 1024 × 1024, every cell 512 × 512, transparent background; cut as the icons.
- **File**: `icon_hero_<hero id>.png` with the id from `heroes.csv` (`icon_hero_haven.aldric.png`). 32-bit RGBA, 512 × 512.
- **Shape**: a portrait reads at 48 px (the hero list): a close crop from the top of the head to the collarbones, the face the
  largest shape and the shoulders only at the bottom edge; nothing held in the hands.
- **Facing**: each cell names its pose, one of each kind per sheet: towards the viewer, turned left, turned right, the chin
  lifted a little (never tipped back, the whole face seen); the light stays top left. The game does not mirror portraits.
- **Backdrop**: a portrait is transparent; the game puts its town's creature backdrop behind it
  ([creature-icon-prompts.md](creature-icon-prompts.md)) *(proposal)*.
- **Telling apart**: every hero is a different person: face shape, jaw, nose, eyes, age and skin tone, then their own clothing style
  and colours (no town colour scheme); only some wear armour, and armour differs in make. One telling detail on the head or collar
  (the last item of its cell, often their preferred creature or specialty), always something worn or a feature of the head, never a
  spell effect: no fireballs, sparks, particles, smoke, flying insects or floating objects. Women are about a third of each town's heroes, and no two
  of them share a face. Women wear their hair medium to long, never cropped or shaved.

## Haven

### Haven · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Haven
heroes: humans of a grim sun-worshipping theocracy, soldiers, nobles, priests and commoners of many origins and skin tones, each
dressed in their own way; a small sun emblem somewhere on each, a pin, an earring or a stitched mark. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Aldric Vane, looking straight at the
viewer: a broad-shouldered man in his forties with a square jaw, a broken nose and deep-set grey eyes, weathered olive skin,
close-cropped grey hair, a scar across the chin, a high dented steel gorget over a dark blue padded collar; 2 Maren Holt, in
three-quarter view facing left: a lean road-worn woman in her thirties with a long narrow face, high cheekbones, a sharp straight nose
and pale green eyes, sun-browned freckled skin, a long sandy braid over the shoulder, a mustard-yellow wool hood with a sheepskin
collar; no armour; 3 Corwin Ashby, in three-quarter view facing right: a gaunt young man with hollow cheeks, a hooked nose and
feverish dark eyes, pale skin, a shaved head, burn scars climbing the neck, a coarse brown sackcloth hood and a knotted rope at the
throat; 4 Bertram Stahl, in three-quarter view facing right, the chin lifted only a little, eyes just above level, the whole face
clearly seen: a stocky man in his fifties with a wide flat face, a bulbous nose and small shrewd blue eyes, ruddy skin, a bushy ginger
beard going white, a crimson felt cap with a crossbow-bolt badge and a quilted crimson jacket
```

| # | File |
|---|---|
| W1 | `icon_hero_haven.aldric` |
| W2 | `icon_hero_haven.maren` |
| W3 | `icon_hero_haven.corwin` |
| W4 | `icon_hero_haven.bertram` |

### Haven · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Haven
heroes: humans of a grim sun-worshipping theocracy, soldiers, nobles, priests and commoners of many origins and skin tones, each
dressed in their own way; a small sun emblem somewhere on each, a pin, an earring or a stitched mark. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Edric Morrow, in three-quarter view
facing left: an older man with a long gentle face, heavy-lidded tired brown eyes and a grey forked beard, tanned lined skin, an undyed
wool monk's hood thrown back over a mail coif; 2 Sabine Kell, in three-quarter view facing right: a hawk-faced woman in her forties
with a strong aquiline nose, a wide thin mouth and narrow grey-blue eyes, fair northern European skin weathered pink by the wind, dark
chestnut hair to the shoulders, swept back, a black leather riding coat with a collar of tawny griffin feathers; no armour; 3 Gerrit
Hale, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole face clearly seen: a
heavy-set jowly man with a thick brown moustache, a round bald head and small bright eyes, pink sunburnt skin, a burnished steel bevor
with gilt rivets and a red silk sash; 4 Osric Brand, facing the viewer, the head tilted slightly: a tall man in his thirties with a
long horse-like face, a cleft chin, pale grey eyes and a thin blond moustache, fair skin, straight shoulder-length blond hair,
blackened plate with gilded edges and a sun etched on the gorget
```

| # | File |
|---|---|
| W5 | `icon_hero_haven.edric` |
| W6 | `icon_hero_haven.sabine` |
| W7 | `icon_hero_haven.gerrit` |
| W8 | `icon_hero_haven.osric` |

### Haven · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Haven
heroes: humans of a grim sun-worshipping theocracy, soldiers, nobles, priests and commoners of many origins and skin tones, each
dressed in their own way; a small sun emblem somewhere on each, a pin, an earring or a stitched mark. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Ansel Wren, in three-quarter view facing
right: a thin pale young priest with a narrow pointed chin, large earnest hazel eyes and jug ears, mousy brown hair cut in a tonsure,
an off-white and gold stole over a plain black cassock, a small gold sun pendant at the throat; 2 Ivo Varro, in three-quarter view
facing right, the chin lifted only a little, eyes just above level, the whole face clearly seen: a soft-faced middle-aged man with a
round double chin, a small upturned nose and calm dark eyes lit faintly gold, light brown skin, thinning black hair oiled back, a
plum-coloured scholar's gown with a white ruff; 3 Matthias Crane, looking straight at the viewer: an old bald priest with a craggy
face, a bulbous nose, pale watery eyes and a long white beard, liver-spotted skin, a coarse grey hermit's cowl, a small gold sun mark painted
on the brow; 4 Rowena Pell, turned slightly to the left: a lean woman in her late twenties with a long narrow face, a high forehead, a
long straight nose, thin lips and clear grey eyes, fair northern European skin, long dark brown hair in a loose braid with a few
strands falling free, a soot smudge and a yellow sulfur stain on one cheekbone, a scorched leather apron collar over a rust-red linen
shirt
```

| # | File |
|---|---|
| M1 | `icon_hero_haven.ansel` |
| M2 | `icon_hero_haven.ivo` |
| M3 | `icon_hero_haven.matthias` |
| M4 | `icon_hero_haven.rowena` |

### Haven · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Haven
heroes: humans of a grim sun-worshipping theocracy, soldiers, nobles, priests and commoners of many origins and skin tones, each
dressed in their own way; a small sun emblem somewhere on each, a pin, an earring or a stitched mark. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Fabian Lorne, in three-quarter view
facing left, the chin lifted only a little, eyes just above level, the whole face clearly seen: a severe man in his forties with a
gaunt angular face, a sharp black goatee, thin lips and cold black eyes, sallow skin, slicked-back black hair, an inquisitor's tall
stiff black collar with silver sun clasps; 2 Agathe Sorrel, facing the viewer, the head tilted slightly: a woman in her sixties with a
long weathered face, a prominent Roman nose and deep-set blue eyes under heavy brows, wind-reddened skin, a long iron-grey plait, a
grey wool hood edged with griffin feathers; 3 Cyprian Vey, turned slightly to the left: a calm man in his fifties with an oval face, a
neat silver-grey beard, a straight nose and warm brown eyes, light olive skin, silver temples, a deep green velvet mantle with gold
embroidery, a faint ring of pale gold light behind the head; 4 Elodie Marsh, in three-quarter view facing right, eyes on the viewer: a
young woman of about twenty with a heart-shaped face, a snub nose, wide-set grey eyes and a gap-toothed determined mouth, freckled
pale skin, long tousled copper hair, a sky-blue wool pilgrim's hood over an off-white tabard
```

| # | File |
|---|---|
| M5 | `icon_hero_haven.fabian` |
| M6 | `icon_hero_haven.agathe` |
| M7 | `icon_hero_haven.cyprian` |
| M8 | `icon_hero_haven.elodie` |

### Haven · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Haven
heroes: humans of a grim sun-worshipping theocracy, soldiers, nobles, priests and commoners of many origins and skin tones, each
dressed in their own way; a small sun emblem somewhere on each, a pin, an earring or a stitched mark. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Leopold Ardent, looking straight at the
viewer: an old commander in his seventies with a lean noble face, a long thin nose, a white moustache waxed to points and piercing
pale blue eyes, parchment-thin skin, thin white hair combed back, an ornate gilded steel gorget over a royal-blue velvet collar; 2
Isaura Voss, in three-quarter view facing left: a woman in her thirties with a long oval face, a sharp narrow nose, hooded dark eyes
and full lips, deep umber skin, long black braids threaded with gold beads, a deep crimson silk scarf wrapped as a hood, a gold
sun-and-moon earring; 3 Tamsin Rook, in three-quarter view facing right, eyes on the viewer: a wiry woman in her twenties with a
fox-like face, a pointed chin, a crooked smile and quick hazel eyes, tanned freckled skin, long chestnut hair in a loose plait, a
moss-green hooded jerkin with a sun badge at the throat; 4 Benedikt Grau, in three-quarter view facing right, the chin lifted only a
little, eyes just above level, the whole face clearly seen: a corpulent man in his sixties with a heavy round face, a fleshy hooked
nose, a small cruel mouth and pouched pale eyes, pallid skin, a shaved head, a scarlet skullcap and a high scarlet collar with a gold
sun
```

| # | File |
|---|---|
| C1 | `icon_hero_haven.leopold` |
| C2 | `icon_hero_haven.isaura` |
| C3 | `icon_hero_haven.tamsin` |
| C4 | `icon_hero_haven.benedikt` |

## Sylvan

### Sylvan · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Sylvan
heroes: elves of a dying forest, long pointed ears, each a distinct person of their own age, build and colouring, dressed in their own
way; long narrow or oval faces, never wide or broad; the men beardless and clean-shaven, no beard, moustache or stubble; some with
slightly East Asian features; leaf motifs only in jewellery or embroidery. 4 separate icons arranged in a grid of 2 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 Thalion, in three-quarter view facing left: a male elf in his prime
with a long narrow face, high sharp cheekbones, a thin straight nose and silver-grey eyes, pale ivory skin, long straight silver hair,
a leaf-shaped steel gorget over dark green leather, nothing on or beside the ears; 2 Faelar, in three-quarter view facing right,
eyes on the viewer: a sturdy male elf with a lean long face, a straight nose bent from an old break, a clean-shaven pointed chin and
amber eyes, ruddy tanned skin, tangled auburn curls to the jaw, a brown fur-trimmed hunting jerkin, a small curled satyr horn on a
cord at the throat; 3 Aerendil, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole
face clearly seen: a lithe young male elf with a fine triangular face and slightly East Asian features, straight brows, narrow
almond-shaped violet-grey eyes with a single eyelid and a faint smile, light golden skin, long black hair pulled into a high tail,
leaf tattoos on the neck, a sleeveless grey-green dancer's tunic; 4 Caelwyn, facing the viewer, the head tilted slightly: a young male
elf with a narrow boyish face, a small upturned nose and keen grey eyes, fair freckled skin, short tousled straw-blond hair, a deep
green hood and a mottled brown scout's cloak
```

| # | File |
|---|---|
| W1 | `icon_hero_sylvan.thalion` |
| W2 | `icon_hero_sylvan.faelar` |
| W3 | `icon_hero_sylvan.aerendil` |
| W4 | `icon_hero_sylvan.caelwyn` |

### Sylvan · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Sylvan
heroes: elves of a dying forest, long pointed ears, each a distinct person of their own age, build and colouring, dressed in their own
way; long narrow or oval faces, never wide or broad; the men beardless and clean-shaven, no beard, moustache or stubble; some with
slightly East Asian features; leaf motifs only in jewellery or embroidery. 4 separate icons arranged in a grid of 2 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 Sylvara, in three-quarter view facing right: a female elf in her
middle years with a long angular face, a strong straight nose, a wide mouth and green-flecked brown eyes, pale rosy skin, copper hair
to the shoulder blades, a russet leather coat with a tall collar and a stag-antler pin; 2 Elaith, in three-quarter view facing right,
the chin lifted only a little, eyes just above level, the whole face clearly seen: a proud male elf with a handsome heavy-lidded face,
a strong jaw, a long aquiline nose and golden eyes, honey-coloured skin, shoulder-length golden hair, a cream silk high-collared coat
with a gold leaf brooch, a white pegasus feather behind the ear; 3 Varis, looking straight at the viewer: a stern older male elf with
a lean lined face and slightly East Asian features, narrow deep-set dark eyes, a thin mouth and a scar through one brow, pale golden
skin, black hair streaked with grey tied in a topknot, a silvered mail collar and a moonstone circlet; 4 Neriah, turned slightly to
the left: a tall strong female elf in her thirties with a long oval face, a firm rounded chin, a fine straight nose, a calm level
mouth and grey-green eyes, fair skin with a light olive tone, thick ash-brown hair in one long braid over the shoulder, carved
pale-wood plate armour at the neck, earrings of pale rose crystal
```

| # | File |
|---|---|
| W5 | `icon_hero_sylvan.sylvara` |
| W6 | `icon_hero_sylvan.elaith` |
| W7 | `icon_hero_sylvan.varis` |
| W8 | `icon_hero_sylvan.neriah` |

### Sylvan · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Sylvan
heroes: elves of a dying forest, long pointed ears, each a distinct person of their own age, build and colouring, dressed in their own
way; long narrow or oval faces, never wide or broad; the men beardless and clean-shaven, no beard, moustache or stubble; some with
slightly East Asian features; leaf motifs only in jewellery or embroidery. 4 separate icons arranged in a grid of 2 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 Elowen, in three-quarter view facing left, the chin lifted only a
little, eyes just above level, the whole face clearly seen: a young female elf with a small heart-shaped face, large round green eyes
and a pointed chin, milk-pale freckled skin, long wild red hair, a plain undyed linen dress with green embroidery at the neck, a faint
green glow in the eyes; 2 Taeral, facing the viewer, the head tilted slightly: a dreamy male elf with a long oval face, drooping
eyelids, soft full lips and pale blue eyes, light skin, ash-blond hair to the shoulders, a mist-grey hooded robe, a brooch of green
river-glass at the throat; 3 Eredan, turned slightly to the left: a gaunt male elf with an ascetic hollow-cheeked face, a long thin nose and
green-gold eyes, sallow olive skin, a shaved head with a leaf tattoo on the scalp, a plain dark brown wrap over one shoulder; 4
Faenor, in three-quarter view facing right: a weather-beaten male elf traveller with a craggy face for an elf, a crooked broken nose,
a clean-shaven jaw and laughing blue eyes, fair skin reddened a little by the wind, wind-tangled light brown hair, a travel-worn
blue-grey cloak
```

| # | File |
|---|---|
| M1 | `icon_hero_sylvan.elowen` |
| M2 | `icon_hero_sylvan.taeral` |
| M3 | `icon_hero_sylvan.eredan` |
| M4 | `icon_hero_sylvan.faenor` |

### Sylvan · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Sylvan
heroes: elves of a dying forest, long pointed ears, each a distinct person of their own age, build and colouring, dressed in their own
way; long narrow or oval faces, never wide or broad; the men beardless and clean-shaven, no beard, moustache or stubble; some with
slightly East Asian features; leaf motifs only in jewellery or embroidery. 4 separate icons arranged in a grid of 2 columns and 2
rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light;
nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG
with alpha. The icons, top row left to right, then bottom row: 1 Ithiel, looking straight at the viewer: a sharp-featured male elf
with a narrow fox-like face and slightly East Asian features, narrow yellow-green eyes with a single eyelid, high flat cheekbones and
thin lips, pale golden skin, straight black hair cropped short, a dark ochre coat, an amber amulet holding a trapped insect, nothing
flying around him; 2 Sariel, in three-quarter view facing left: a serene female elf with a long swan-like neck, a narrow
face, a long straight nose and pale silver eyes, porcelain skin, white-blonde hair in a crown of braids, a mantle of white pegasus
feathers over white robes; 3 Calen, in three-quarter view facing right: a middle-aged male elf with a long narrow face, a heavy brow,
a long straight nose and deep-set hazel eyes, fair weathered skin with patches of bark-like skin on one cheek, clean-shaven,
grey-brown hair tied back, a moss-brown hooded robe; 4 Nymara, in three-quarter view facing right, the chin lifted only a little, eyes
just above level, the whole face clearly seen: a young female elf of about twenty with a narrow delicate face, hollow cheeks and milky
pale eyes, pale translucent skin, long straight silver-white hair, a dark wine-red shawl, grey rot creeping up her neck
```

| # | File |
|---|---|
| M5 | `icon_hero_sylvan.ithiel` |
| M6 | `icon_hero_sylvan.sariel` |
| M7 | `icon_hero_sylvan.calen` |
| M8 | `icon_hero_sylvan.nymara` |

### Sylvan · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Sylvan
heroes: elves of a dying forest, long pointed ears, each a distinct person of their own age, build and colouring, dressed in their own
way; long narrow or oval faces, never wide or broad; the men beardless and clean-shaven, no beard, moustache or stubble, except the
ancient Orrindel's long beard; some with slightly East Asian features; leaf motifs only in jewellery or embroidery. 4 separate icons
arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the
same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no
numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Lithariel, in three-quarter view
facing left: a regal elderly female elf with a long noble face, high cheekbones, a slightly hooked nose and stern violet eyes, pale
lined skin, long silver hair under a delicate circlet of white-gold leaves, a high collar of deep plum velvet; 2 Rhovan, in
three-quarter view facing right, eyes on the viewer: a rugged male elf with a lean weather-cut face, hollow cheeks, a broken nose, a
clean-shaven jaw and fierce green eyes, pale skin with white scar lines, long wild black hair, loose and unbraided, a wolf-pelt cloak
over bare shoulders; 3 Siannon, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole
face clearly seen: a young female elf with a narrow freckled face, a long straight nose, a wide mouth and quick brown eyes, light tan
skin, a faint scar on one cheek, long tousled chestnut hair in a high tail, a hooded tunic of tawny suede; 4 Orrindel, facing the
viewer, the head tilted slightly, looking out from under the brows: a very old male elf with a long gnarled face furrowed with deep
wrinkles, bushy white brows, a long hooked nose with a heavy tip, a stern down-turned mouth and small bright green eyes, weathered
ruddy brown skin, long pointed ears through the hair, long white hair falling from under the hood, a long white beard to the chest
with one braid threaded with wooden and green stone beads (the one bearded Sylvan), the hood of a worn brown cloak drawn over the
head, patched with stitched squares of leather, a small gold leaf embroidered at the chest
```

| # | File |
|---|---|
| C1 | `icon_hero_sylvan.lithariel` |
| C2 | `icon_hero_sylvan.rhovan` |
| C3 | `icon_hero_sylvan.siannon` |
| C4 | `icon_hero_sylvan.orrindel` |

## Academy

### Academy · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Academy
heroes: the people of the frozen mage-cities, each as their cell says: humans with northern and southern faces, short broad dwarves
(the men bearded), djinn (air spirits, only half human: ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes
without whites, small pointed ears, never any beard, moustache or stubble, shown from the chest up) a naga (a serpent-woman with a
still, emotionless face, bone-white skin and fine scales) and a forged golem; each dressed in their own way; fur, steel, gold and a
pale ice-blue rune light as accents, no green and no teal. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in
its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Corvin Halde, in three-quarter view facing right, eyes on the viewer: a soot-smudged man in
his thirties with a long rubbery face, a big crooked nose, bushy black eyebrows and quick dark eyes, sallow skin, a mop of greasy
black hair, a brown leather work coat with brass buttons; 2 Stellan Frost, in three-quarter view facing right, the chin lifted only a
little, eyes just above level, the whole face clearly seen: a dwarf in his sixties, short and very broad, with a massive square head,
a frost-white beard braided down to the chest, a flattened nose and small ice-blue eyes, ruddy wind-burned skin, fur-lined steel plate
with gold trim at the neck; 3 Ingrid Vael, looking straight at the viewer: a hard-faced woman in her fifties with a broad jaw, high
flat cheekbones, a small nose and pale grey eyes, weathered pale skin, iron-grey braids coiled over the ears, a stone-grey wool cloak
with a carved granite clasp; 4 Talos, turned slightly to the left: a golem forged of dark iron and riveted bronze plates, a solemn
mask-like face of hammered iron with a heavy brow and a straight seam for a mouth, two ice-blue rune eyes, a pale-blue rune glowing on
the brow, a gorget of overlapping iron plates, soot and old scorch marks; a forged statue, not a robot, no machinery
```

| # | File |
|---|---|
| W1 | `icon_hero_academy.corvin` |
| W2 | `icon_hero_academy.stellan` |
| W3 | `icon_hero_academy.ingrid` |
| W4 | `icon_hero_academy.talos` |

### Academy · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Academy
heroes: the people of the frozen mage-cities, each as their cell says: humans with northern and southern faces, short broad dwarves
(the men bearded), djinn (air spirits, only half human: ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes
without whites, small pointed ears, never any beard, moustache or stubble, shown from the chest up) a naga (a serpent-woman with a
still, emotionless face, bone-white skin and fine scales) and a forged golem; each dressed in their own way; fur, steel, gold and a
pale ice-blue rune light as accents, no green and no teal. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in
its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Henrik Strom, in three-quarter view facing left, the chin lifted only a little, eyes just
above level, the whole face clearly seen: a lean hunter in his forties with a narrow wolfish face, a long pointed nose, icy blue eyes
and a short grizzled beard, frost-reddened skin, a white fur hood; 2 Kasimir Lode, facing the viewer, the head tilted slightly: a
portly dwarf in his fifties with a round jowly face, a small pursed mouth, a forked grey beard bound with gold rings and shrewd little
eyes, rosy skin, a balding head, a heavy black fur coat and a gold chain of office; 3 Raziya, turned slightly to the left: a female
djinn, a young ageless air spirit with a long fierce face, high sharp cheekbones, a narrow nose and glowing violet eyes without
whites, luminous violet-blue skin with fine silver curls at the temple and cheekbone, long black hair streaming upward as if in
a wind, a royal-blue silk vest edged in gold, a broken gold chain round the neck; 4 Dorian Quill, in three-quarter view facing right,
eyes on the viewer: a sharp-eyed man in
his thirties with a lean triangular face, a pencil moustache, an aquiline nose and narrow black eyes, light brown skin, slicked black
hair, a royal-blue naval coat with a high gold-braided collar
```

| # | File |
|---|---|
| W5 | `icon_hero_academy.henrik` |
| W6 | `icon_hero_academy.kasimir` |
| W7 | `icon_hero_academy.raziya` |
| W8 | `icon_hero_academy.dorian` |

### Academy · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Academy
heroes: the people of the frozen mage-cities, each as their cell says: humans with northern and southern faces, short broad dwarves
(the men bearded), djinn (air spirits, only half human: ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes
without whites, small pointed ears, never any beard, moustache or stubble, shown from the chest up) a naga (a serpent-woman with a
still, emotionless face, bone-white skin and fine scales) and a forged golem; each dressed in their own way; fur, steel, gold and a
pale ice-blue rune light as accents, no green and no teal. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in
its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Aurelian Vex, looking straight at the viewer: a young man with a soft round face, dimpled
cheeks, a short wide nose and bright curious brown eyes, pale skin with a faint warm tone, a mass of dark curls, a deep blue student's
gown; 2 Seraphine Lux, in three-quarter view facing left: a composed woman in her forties with a long oval face, a narrow nose, thin
arched brows and pale ice-blue eyes, very fair skin, straight silver hair to the shoulders, a white ermine collar, a pale-blue rune
glowing on the brow; 3 Tariq, in three-quarter view facing right: a young ageless male djinn with a long serene face, high arched
brows, a fine straight nose and calm glowing gold eyes, luminous sapphire-blue skin with a fine gold constellation curving
from the temple to the cheekbone, beardless, a midnight-blue
turban with a gold star pin, a small gold hourglass amulet; 4 Ivar Marrow, in three-quarter view facing right, the chin lifted only a
little, eyes just above level, the whole face clearly seen: a severe middle-aged man with a long gaunt face, a sharp widow's peak of
black hair, a narrow nose and one eye behind a dark-glass monocle, grey pallid skin, a black high-necked coat with steel buttons
```

| # | File |
|---|---|
| M1 | `icon_hero_academy.aurelian` |
| M2 | `icon_hero_academy.seraphine` |
| M3 | `icon_hero_academy.tariq` |
| M4 | `icon_hero_academy.ivar` |

### Academy · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Academy
heroes: the people of the frozen mage-cities, each as their cell says: humans with northern and southern faces, short broad dwarves
(the men bearded), djinn (air spirits, only half human: ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes
without whites, small pointed ears, never any beard, moustache or stubble, shown from the chest up) a naga (a serpent-woman with a
still, emotionless face, bone-white skin and fine scales) and a forged golem; each dressed in their own way; fur, steel, gold and a
pale ice-blue rune light as accents, no green and no teal. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in
its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Qadir, in three-quarter view facing left, the chin level: a male djinn, ageless but severe and
hard rather than pretty, with a long narrow face, a strong hooked nose, heavy straight brows, a hard thin mouth and deep-set eyes
with a bright cyan glow, luminous glacier-blue skin with fine fernlike frost at the temple and cheekbone, a dusting of hoarfrost
on the brows, beardless, white hair cut close to the skull, a tightly wound indigo wool turban, a heavy grey wool coat
with a plain collar of white fox fur, a clasp of ice-blue crystal at the collar; 2 Sesha, in
three-quarter view facing right: a naga, a serpent-woman of the Academy's guard, ageless, with a long perfectly still face that shows
no feeling at all, high smooth cheekbones, a small straight nose and a thin unmoving mouth, unblinking pale gold eyes with slit
pupils, super pale bone-white skin with fine white scales at the temples and down the throat, long straight black hair bound high with
gold rings, a collar of overlapping steel and gold scales; 3 Layth, in three-quarter view facing left, the chin lifted only a little,
eyes just above level, the whole face clearly seen: a young ageless male djinn with a long bald skull, hollow cheeks, a thin hooked
nose and deep-set eyes glowing lilac-white, iridescent indigo skin traced with luminous pale-blue runes from scalp to neck,
beardless, gold rings in
both pointed ears, a charcoal-grey silk collar; 4 Valeska Rune, facing the viewer, the head tilted slightly: a proud woman in her
fifties with a long angular face, a strong jaw, a high-bridged nose and hooded dark eyes, olive skin, black hair streaked with white
in a tall coil, a circlet set with rose-red crystal shards, a dark sable collar
```

| # | File |
|---|---|
| M5 | `icon_hero_academy.qadir` |
| M6 | `icon_hero_academy.sesha` |
| M7 | `icon_hero_academy.layth` |
| M8 | `icon_hero_academy.valeska` |

### Academy · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Academy
heroes: the people of the frozen mage-cities, each as their cell says: humans with northern and southern faces, short broad dwarves
(the men bearded), djinn (air spirits, only half human: ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes
without whites, small pointed ears, never any beard, moustache or stubble, shown from the chest up) a naga (a serpent-woman with a
still, emotionless face, bone-white skin and fine scales) and a forged golem; each dressed in their own way; fur, steel, gold and a
pale ice-blue rune light as accents, no green and no teal. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in
its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Magnus Hollin, in three-quarter view facing right: a tall imposing old human man with a long
lion-like face, a mane of white hair and a long white beard, a broad flat nose and fierce gold-brown eyes, ruddy skin, a deep crimson
robe with a heavy gold collar; 2 Halvor Brenn, in three-quarter view facing right, the chin lifted only a little, eyes just above
level, the whole face clearly seen: a human man in his late forties with a long lean face, a high forehead, a straight nose and calm
grey-green eyes, fair weathered skin, short dark-brown hair greying at the temples, a close-trimmed greying beard, a slate-grey
travelling coat with a fur collar and a silver rune clasp; 3 Edvard Lunde, looking straight at the viewer: a burly bald dwarf smith in
his fifties with a heavy brow ridge, a broken nose, a thick black beard tucked into his collar and dark eyes, swarthy skin marked by
small burn scars, a brown leather smith's collar; 4 Nadia, turned slightly to the left: a young female djinn with a narrow elfin face,
a sharp chin, glowing sapphire eyes without whites and thick straight brows, luminous sky-blue skin with fine cyan filigree
above the brow and across the cheekbone, long black hair in a single braid, a royal-blue high-collared jacket
```

| # | File |
|---|---|
| C1 | `icon_hero_academy.magnus` |
| C2 | `icon_hero_academy.halvor` |
| C3 | `icon_hero_academy.edvard` |
| C4 | `icon_hero_academy.nadia` |

## Necropolis

### Necropolis · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Necropolis heroes: the dead and the few living who serve them, each as their cell says: living human necromancers, vampires (ageless,
handsome and cruel, bloodless white skin, red or pale gold eyes, small fangs), liches (bare skulls with cold fire in the sockets,
crowns and rotting finery, no flesh, no skin, shown from the chest up), a ghost and a wraith (translucent, faintly glowing, fading at
the edges) and other risen dead, as a ghoul, plague corpses, a skeleton and a death knight; each dressed in their own way; a cold
green glow in the eyes of some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines,
no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then
bottom row: 1 Morthal, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole face clearly
seen: a lich, a broad heavy skull of old brown bone with a cracked brow, cold green fire in the eye sockets, a few strands of white
hair clinging to it, a rusted black steel gorget and a rotting black mantle; 2 Vexa, facing the viewer, the head tilted slightly: a
plague corpse, a risen woman with a narrow pointed face, a long thin nose and clouded red-rimmed eyes, sickly yellow-grey rotting skin
with open sores, lank shoulder-length black hair, a beaked leather plague mask pushed up on the forehead, green fumes curling at the
collar of a stained oilskin coat; 3 Grimwald, turned slightly to the left: a ghoul, a hulking risen warrior with a huge square head,
grey-blue dead skin, a heavy brow, one milky eye, a lipless mouth of sharp yellow teeth and a jaw held on by an iron brace, a torn
leather collar; 4 Ulric Ashgrave, in three-quarter view facing right, eyes on the viewer: a vampire aristocrat with a gaunt long
horse-like face, a pointed grey beard, a high forehead and heavy-lidded pale gold eyes, small fangs, bloodless grey-white skin, a
collar of black spider-web lace on a burgundy velvet doublet
```

| # | File |
|---|---|
| W1 | `icon_hero_necropolis.morthal` |
| W2 | `icon_hero_necropolis.vexa` |
| W3 | `icon_hero_necropolis.grimwald` |
| W4 | `icon_hero_necropolis.ulric` |

### Necropolis · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Necropolis heroes: the dead and the few living who serve them, each as their cell says: living human necromancers, vampires (ageless,
handsome and cruel, bloodless white skin, red or pale gold eyes, small fangs), liches (bare skulls with cold fire in the sockets,
crowns and rotting finery, no flesh, no skin, shown from the chest up), a ghost and a wraith (translucent, faintly glowing, fading at
the edges) and other risen dead, as a ghoul, plague corpses, a skeleton and a death knight; each dressed in their own way; a cold
green glow in the eyes of some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines,
no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then
bottom row: 1 Hespera, looking straight at the viewer: a vampire woman with a sharp heart-shaped face, a small cruel mouth, a narrow
nose and burning red eyes, alabaster skin, long sleek black hair, a high black lacquered collar with a ruby pin; 2 Corvane, in
three-quarter view facing left: a wraith, a hooded shape of grey shadow and tattered shroud, the gaunt translucent face of a dead
knight with a black beard, hollow cheeks and cold green burning eyes, faintly glowing at the edges and fading into smoke below, the
ghost of black mail at the throat; 3 Drusus, in three-quarter view facing right, eyes on the viewer: a death knight, a dead warrior in
his prime with a broad face, a heavy jaw, a flattened boxer's nose and pale dead eyes glowing faint green, ash-grey dead skin cracked
at the cheek, a shaved scarred head, black plate with a horned gorget; 4 Malgrin, in three-quarter view facing right, the chin lifted
only a little, eyes just above level, the whole face clearly seen: a lich warrior king, a long bare skull of cracked yellow bone,
green fire in the eye sockets, a crown of black iron, a rotting brown fur mantle over old black mail
```

| # | File |
|---|---|
| W5 | `icon_hero_necropolis.hespera` |
| W6 | `icon_hero_necropolis.corvane` |
| W7 | `icon_hero_necropolis.drusus` |
| W8 | `icon_hero_necropolis.malgrin` |

### Necropolis · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Necropolis heroes: the dead and the few living who serve them, each as their cell says: living human necromancers, vampires (ageless,
handsome and cruel, bloodless white skin, red or pale gold eyes, small fangs), liches (bare skulls with cold fire in the sockets,
crowns and rotting finery, no flesh, no skin, shown from the chest up), a ghost and a wraith (translucent, faintly glowing, fading at
the edges) and other risen dead, as a ghoul, plague corpses, a skeleton and a death knight; each dressed in their own way; a cold
green glow in the eyes of some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines,
no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then
bottom row: 1 Necrys, in three-quarter view facing left: a living human necromancer in his fifties with a sunken narrow face, a long
hooked nose and deep-set dark eyes with a faint green light in them, waxy sallow skin, a short grey beard, a black wool hood; 2
Sepulka, in three-quarter view facing right, the chin level, eyes on the viewer: a living human grave-witch, an old woman with a
long gaunt hollow-cheeked face, a sharp hooked nose, thin bloodless lips pressed into a hard line and deep-set piercing pale grey
eyes under heavy brows, a cold knowing stare, never smiling and never kindly, sallow grey-tinged skin with grave dirt in the
wrinkles, long matted iron-grey hair under a ragged black hood, a necklace of finger bones over a scarf of torn grave-shroud linen; 3 Vorlath, in three-quarter view facing left, the chin lifted only a little, eyes
just above level, the whole face clearly seen: a lich, a narrow pointed skull of grey bone with a missing lower jaw, sickly violet
fire in the eye sockets, a high-collared dark violet coat gone to rags, a twisted iron charm at the throat; 4 Ysmera, facing the
viewer, the head tilted slightly: a young vampire woman with a long oval face, a delicate nose, large silvery eyes and silver tears of
mercury on the cheeks, small fangs, bloodless white skin, long straight ash-blonde hair, a black lace mourning veil, a silver spider
brooch
```

| # | File |
|---|---|
| M1 | `icon_hero_necropolis.necrys` |
| M2 | `icon_hero_necropolis.sepulka` |
| M3 | `icon_hero_necropolis.vorlath` |
| M4 | `icon_hero_necropolis.ysmera` |

### Necropolis · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Necropolis heroes: the dead and the few living who serve them, each as their cell says: living human necromancers, vampires (ageless,
handsome and cruel, bloodless white skin, red or pale gold eyes, small fangs), liches (bare skulls with cold fire in the sockets,
crowns and rotting finery, no flesh, no skin, shown from the chest up), a ghost and a wraith (translucent, faintly glowing, fading at
the edges) and other risen dead, as a ghoul, plague corpses, a skeleton and a death knight; each dressed in their own way; a cold
green glow in the eyes of some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines,
no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then
bottom row: 1 Kael Duskmire, in three-quarter view facing right: a vampire noble with a chiselled long face, a widow's peak of slicked
dark hair, a thin smile showing fangs and pale gold eyes, marble-white skin, a crimson silk cravat and a black velvet collar; 2 Lethe,
in three-quarter view facing right, the chin lifted only a little, eyes just above level, the whole face clearly seen: a translucent
ghostly woman with a soft round young face, wide sad eyes and parted lips, glowing blue-white skin, long hair floating as if under
water, a drowned girl's lace collar; 3 Ozmund, looking straight at the viewer, the head upright and the chin level, the eyes wide open
and fixed on the viewer, never tipped back or drowsing: a plague corpse, a heavy-set dead plague-priest with a broad fleshy face,
sagging grey-green jowls, a thin cruel mouth pressed shut, a sunken rotted nose and cold clouded yellow eyes full of malice, waxy
grey-green skin blotched with dark sores, a few lank grey strands of hair, a hood of stained mustard-yellow plague-cloth drawn over
the head, a heavy collar of tarnished brass plague bells with a small rat skull at the throat; 4 Thessaly, turned slightly to the left: a lich, a narrow elegant skull with
jewels set in the cheekbones, violet fire in the sockets, a tall jagged crown of tarnished silver, a glowing green phylactery on a
chain at the throat
```

| # | File |
|---|---|
| M5 | `icon_hero_necropolis.kael` |
| M6 | `icon_hero_necropolis.lethe` |
| M7 | `icon_hero_necropolis.ozmund` |
| M8 | `icon_hero_necropolis.thessaly` |

### Necropolis · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Necropolis heroes: the dead and the few living who serve them, each as their cell says: living human necromancers, vampires (ageless,
handsome and cruel, bloodless white skin, red or pale gold eyes, small fangs), liches (bare skulls with cold fire in the sockets,
crowns and rotting finery, no flesh, no skin, shown from the chest up), a ghost and a wraith (translucent, faintly glowing, fading at
the edges) and other risen dead, as a ghoul, plague corpses, a skeleton and a death knight; each dressed in their own way; a cold
green glow in the eyes of some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell,
centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines,
no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then
bottom row: 1 Maladrea, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole face
clearly seen: a vampire matriarch, tall and regal, of no clear age, with a long angular face, sharp high cheekbones, a hooked nose and
red eyes, small fangs, bloodless chalk-white skin, black hair swept up under a tall bone headdress, a stiff collar of black and
silver; 2 Aldous Wraithe, facing the viewer, the head tilted slightly: a vampire in his fifties with a broad scarred face, a broken
nose, a clipped grey beard and red eyes, grey-white skin, a cropped grey head, a faded white surcoat collar with a scorched sun
emblem; 3 Ravenna, turned slightly to the left: a skeleton duellist, a fine narrow skull of polished white bone, a cracked cheekbone,
cold pale-grey lights in the eye sockets, long white hair still clinging to the skull and tied back, a black leather gorget studded
with small bones; 4 Ossian Grael, in three-quarter view facing right: a living human gravekeeper, a hunched ancient man with a long
drooping face, a huge hooked nose, rheumy grey eyes and a wispy white beard, liver-spotted skin, a bald head under a moth-eaten brown
cap
```

| # | File |
|---|---|
| C1 | `icon_hero_necropolis.maladrea` |
| C2 | `icon_hero_necropolis.aldous` |
| C3 | `icon_hero_necropolis.ravenna` |
| C4 | `icon_hero_necropolis.ossian` |

## Inferno

### Inferno · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Inferno
heroes: demon lords and the demon-born, horns of every shape, skin from ash-grey and slag-black to deep red and bronze, glowing ember
seams on some, each dressed in their own way. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal
square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left
to right, then bottom row: 1 Azgaroth, looking straight at the viewer: a horned demon lord with a long wedge-shaped face, curling
black horns, a heavy brow and ember-orange eyes, scarred black skin with glowing seams, a high collar of blackened bronze, a small imp
perched by his ear; 2 Brakka, in three-quarter view facing left: a brutish demon with a wide ape-like face, a jutting tusked jaw,
heavy curled ram horns and small red eyes, brick-red hide, slag-plate armour at the neck; 3 Vorhaz, in three-quarter view facing
right, the head held low and level, narrowed eyes fixed on the viewer: a lean demon huntsman with a long narrow jackal-like face, a
lean muzzle and ears laid flat back, two short swept-back black horns, burning yellow eyes, the lips drawn back a little over long
fangs, short bristly ash-grey hide (not brown) with an old pale scar across the muzzle, a hunter's hood of scorched black leather,
a cord of hell-hound teeth at the throat, no pauldron and no armour on the shoulders; 4 Skarn, in three-quarter view facing right, the chin lifted only a little, eyes just above level, the
whole face clearly seen: a demon with a gaunt hollow face, no nose, a lipless grin of needle teeth and white eyes, sickly bronze skin
pierced by iron nails, two hooked horns pointing forward
```

| # | File |
|---|---|
| W1 | `icon_hero_inferno.azgaroth` |
| W2 | `icon_hero_inferno.brakka` |
| W3 | `icon_hero_inferno.vorhaz` |
| W4 | `icon_hero_inferno.skarn` |

### Inferno · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Inferno
heroes: demon lords and the demon-born, horns of every shape, skin from ash-grey and slag-black to deep red and bronze, glowing ember
seams on some, each dressed in their own way. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal
square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left
to right, then bottom row: 1 Ixira, in three-quarter view facing left: a female demon with a sharp angular face, long swept-back
horns, high cheekbones and slit gold eyes, deep crimson skin, long black hair, the tops of folded black wings at the edges; 2 Malphor,
in three-quarter view facing right, eyes on the viewer: a grinning demon with a broad toad-like face, gold teeth, gold rings in short
stubby horns and greedy small eyes, orange-brown skin, a gold-trimmed black brocade collar; 3 Zarduk, in three-quarter view facing
left, the chin lifted only a little, eyes just above level, the whole face clearly seen: a huge demon with a bull-skull face, wide
horns and smouldering eye sockets, charred black hide, chains across the chest; 4 Kezrath, facing the viewer, the head tilted
slightly: a lean demon with a hawk-like face, a beaked nose, two short straight horns and burning white eyes, ash-grey skin with red
seams, a hood of chain mail
```

| # | File |
|---|---|
| W5 | `icon_hero_inferno.ixira` |
| W6 | `icon_hero_inferno.malphor` |
| W7 | `icon_hero_inferno.zarduk` |
| W8 | `icon_hero_inferno.kezrath` |

### Inferno · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Inferno
heroes: demon lords and the demon-born, horns of every shape, skin from ash-grey and slag-black to deep red and bronze, glowing ember
seams on some, each dressed in their own way. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal
square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left
to right, then bottom row: 1 Belzra, in three-quarter view facing right, the chin level, eyes on the viewer: a female demon in her
thirties with a heart-shaped face, high cheekbones, a sharp chin and a crooked closed-lip smirk, narrowed bright orange eyes, ash-grey
skin dusted with soot, never pink, short ridged black goat horns, long wild black hair singed at the ends, a high collar of scorched
red leather with a small brass imp-head clasp; 2 Nyxoth, in three-quarter view facing right, the chin lifted only a little, eyes just above level, the whole face clearly
seen: a demon with a smooth eyeless face of glassy black skin cracked with glowing ember-red runes, two long backswept horns, a high
collar of dark iron; 3 Ashmedai, looking straight at the viewer: a tall regal demon with a long elegant face, a straight nose, cold
amused violet eyes and a crown of blackened iron spikes between ridged horns, smooth bronze skin, a black silk collar; 4 Lilivex, turned slightly to
the left: a female demon with a narrow sly face, a pointed chin, a sly smile and heavy-lidded green-gold eyes, dusky purple skin,
small curled horns, long dark hair, a mask of iron nails pushed aside onto the forehead
```

| # | File |
|---|---|
| M1 | `icon_hero_inferno.belzra` |
| M2 | `icon_hero_inferno.nyxoth` |
| M3 | `icon_hero_inferno.ashmedai` |
| M4 | `icon_hero_inferno.lilivex` |

### Inferno · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Inferno
heroes: demon lords and the demon-born, horns of every shape, skin from ash-grey and slag-black to deep red and bronze, glowing ember
seams on some, each dressed in their own way. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal
square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left
to right, then bottom row: 1 Pyrrhon, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the
whole face clearly seen: a demon with a long gaunt face, eyes of fire, a fanged mouth and three short horns on the brow, cracked
charcoal skin, a screaming pale mask hung at the chest; 2 Veshra, facing the viewer, the head tilted slightly: a female demon with a
long horse-like face, a mane of coarse charred-black hair, large dark eyes and flared nostrils, smoky grey skin, a horse skull as a shoulder guard; 3
Orzhul, turned slightly to the left: an old demon with a wrinkled long face, drooping horns, squinting ember eyes and a long ash-grey beard
singed at the tips, cracked grey-brown skin; 4 Sythra, in three-quarter view facing right, eyes on the viewer: a female demon with a broad strong
face, a wide mouth, a hooked nose and gold eyes, dark bronze skin, curving gold-tipped horns, long black hair, gold coins melted into
her collar
```

| # | File |
|---|---|
| M5 | `icon_hero_inferno.pyrrhon` |
| M6 | `icon_hero_inferno.veshra` |
| M7 | `icon_hero_inferno.orzhul` |
| M8 | `icon_hero_inferno.sythra` |

### Inferno · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Inferno
heroes: demon lords and the demon-born, horns of every shape, skin from ash-grey and slag-black to deep red and bronze, glowing ember
seams on some, each dressed in their own way. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal
square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left
to right, then bottom row: 1 Vazgoroth, looking straight at the viewer: a colossal ancient demon with a broad flat face, four huge
horns, a cleft chin and molten gold eyes, obsidian-black skin webbed with white-hot cracks, a crown of iron spikes; 2 Ishara, in
three-quarter view facing left: a human woman in her forties with a long proud face, a strong nose, dark kohl-lined eyes and full
lips, deep brown skin with a glowing brand on the brow, no horns at all, a plain human head, a crimson silk headwrap; 3 Grizhak, in
three-quarter view facing right: a squat demon with a broad pug face, a split upper lip, broken horn stumps and small mean orange
eyes, rusty brown hide covered in bite scars, a spiked leather collar; 4 Zethrax, in three-quarter view facing right, the chin lifted
only a little, eyes just above level, the whole face clearly seen: a thin bookish demon with a long narrow face, small round
spectacles of smoked glass, a thin waxed black moustache and amber eyes, pale ash-grey skin, a pair of thin spiral horns, a high-buttoned
black coat
```

| # | File |
|---|---|
| C1 | `icon_hero_inferno.vazgoroth` |
| C2 | `icon_hero_inferno.ishara` |
| C3 | `icon_hero_inferno.grizhak` |
| C4 | `icon_hero_inferno.zethrax` |

## Dungeon

### Dungeon · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dungeon
heroes: the peoples of the deep, each as their cell says: dark elves (long pointed ears, skin from ash-grey to slate-blue and
charcoal, hair from white to silver), minotaurs (huge bull-headed men, always bulls and never cows, with real bull's heads, muzzles,
horns and short hide, nothing human in the face, shown from the chest up), troglodytes (pale hairless cave-folk, half human and not
lizards: a human-shaped skull and face with a heavy brow, smooth skin grown over empty eye sockets so they have no eyes at all, a flat
face with two slit nostrils and no nose ridge, a wide thin-lipped mouth of small pointed teeth, large ragged bat-like ears, mottled
pale grey-blue skin, no scales and no snout), a medusa (a serpent-woman with living snakes for hair) and humans of the surface; each
dressed in their own way; a faint violet glow on some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its
own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Vaelrith, in three-quarter view facing left: a troglodyte warrior in his prime, lean and
hunched, a gaunt face with a heavy brow over smooth skin where the eyes should be, slit nostrils, a wide mouth of small pointed teeth
set in a grim line, large ragged bat-like ears, mottled pale grey-blue skin with old scars, a harness of black leather and bone at the
neck under a cloak of pale cave-lizard hide; 2 Zhaun, in three-quarter view facing right: a young male dark elf with a small sharp
face, a pointed chin and darting violet eyes, slate-blue skin, short spiky white hair, a black scout's hood, a thin silver band across
the brow; 3 Ilvara, in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole face clearly
seen: a medusa, a serpent-woman with a broad strong face, high hard cheekbones, a wide thin-lipped mouth and cold yellow eyes with
slit pupils, grey-olive skin turning to fine dark scales on the throat and shoulders, a crown of living hissing snakes instead of
hair, a black leather collar with a silver snake clasp; 4 Kharis, facing the viewer, the head tilted slightly: a massive minotaur
warrior in his prime with a broad dark-brown bull's head, a heavy wet muzzle with a bronze ring through the nose, small dull red eyes,
long curved horns capped with iron, a thick neck, a battered black steel gorget
```

| # | File |
|---|---|
| W1 | `icon_hero_dungeon.vaelrith` |
| W2 | `icon_hero_dungeon.zhaun` |
| W3 | `icon_hero_dungeon.ilvara` |
| W4 | `icon_hero_dungeon.kharis` |

### Dungeon · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dungeon
heroes: the peoples of the deep, each as their cell says: dark elves (long pointed ears, skin from ash-grey to slate-blue and
charcoal, hair from white to silver), minotaurs (huge bull-headed men, always bulls and never cows, with real bull's heads, muzzles,
horns and short hide, nothing human in the face, shown from the chest up), troglodytes (pale hairless cave-folk, half human and not
lizards: a human-shaped skull and face with a heavy brow, smooth skin grown over empty eye sockets so they have no eyes at all, a flat
face with two slit nostrils and no nose ridge, a wide thin-lipped mouth of small pointed teeth, large ragged bat-like ears, mottled
pale grey-blue skin, no scales and no snout), a medusa (a serpent-woman with living snakes for hair) and humans of the surface; each
dressed in their own way; a faint violet glow on some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its
own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Shyrran, in three-quarter view facing right: a male dark elf rider with a lean wolfish face,
a hooked nose, a long scar down one cheek and silver eyes, blue-grey skin, white hair in a long braid, armour of black lizard scales
at the neck; 2 Vorn, in three-quarter view facing right, the chin lifted only a little, eyes just above level, the whole face clearly
seen: a heavy old minotaur with a grizzled grey-black bull's head, a scarred sagging muzzle, a cold heavy-lidded stare and small gold
eyes, thick horns hung with gold rings, heavy gold rings in both ears and a broad gold collar; 3 Lyrthas, looking straight at the
viewer: a male dark elf with an angular cruel face, thin lips, a long sharp nose and pale violet eyes, dark slate skin, silver hair
shaved on one side, a helm plume shaped like a scorpion's tail; 4 Xundar, turned slightly to the left: an old male dark elf with a
gaunt lined face, a bent nose, one milky eye and one violet eye, grey skin, a long thin white beard, an amulet of one great violet eye
at the throat
```

| # | File |
|---|---|
| W5 | `icon_hero_dungeon.shyrran` |
| W6 | `icon_hero_dungeon.vorn` |
| W7 | `icon_hero_dungeon.lyrthas` |
| W8 | `icon_hero_dungeon.xundar` |

### Dungeon · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dungeon
heroes: the peoples of the deep, each as their cell says: dark elves (long pointed ears, skin from ash-grey to slate-blue and
charcoal, hair from white to silver), minotaurs (huge bull-headed men, always bulls and never cows, with real bull's heads, muzzles,
horns and short hide, nothing human in the face, shown from the chest up), troglodytes (pale hairless cave-folk, half human and not
lizards: a human-shaped skull and face with a heavy brow, smooth skin grown over empty eye sockets so they have no eyes at all, a flat
face with two slit nostrils and no nose ridge, a wide thin-lipped mouth of small pointed teeth, large ragged bat-like ears, mottled
pale grey-blue skin, no scales and no snout), a medusa (a serpent-woman with living snakes for hair) and humans of the surface; each
dressed in their own way; a faint violet glow on some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its
own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Nethra, in three-quarter view facing left, the chin lifted only a little, eyes just above
level, the whole face clearly seen: a male troglodyte seer, small and stooped, a bald domed skull, a broad flat face less human than a
man's, smooth pale skin stretched over sunken empty eye sockets so plainly that the eyelessness reads at once, no veil and nothing
over the face, slit nostrils and no nose ridge, a wide lipless mouth with the tips of small pointed teeth showing, huge thin bat-like
ears, mottled grey-blue skin with fine dark veins showing through, thin violet runes painted across the brow, strings of bone beads at
the throat, a collar of grey cave-lizard hide; 2 Sabal, facing the viewer, the head tilted slightly: a male dark elf, plainly elven
and not a human with pointed ears: a long angular face, high sharp cheekbones, a narrow straight nose, thin lips and narrow amber
eyes, deep slate-blue skin, long white hair drawn back into a high tail, long pointed ears, violet tattoos glowing along the jaw, a
high collar of deep purple brocade; 3 Ghaunis, turned slightly to the left: an old male dark elf, plainly elven: a long gaunt angular
face, sharp high cheekbones, a thin hooked nose and pale lilac eyes under heavy lids, ash-grey skin finely lined with age, long
straight white hair, a thin forked white beard, long pointed ears, a high collar of black spider silk with a silver spider clasp; 4
Zesrin, in three-quarter view facing right, eyes on the viewer: a young minotaur shaman, a fierce young bull, nothing like a cow: a
massive heavy bull's head with a broad flat brow and a curly dark forelock, a deep blunt muzzle with wide flared nostrils, a heavy
jaw, a thick muscular neck rising into a hump, thick horns spreading wide to the sides painted with violet sigils, small dark eyes
glaring under a heavy brow, short dark red-brown hide, no earrings, a deep red silk collar
```

| # | File |
|---|---|
| M1 | `icon_hero_dungeon.nethra` |
| M2 | `icon_hero_dungeon.sabal` |
| M3 | `icon_hero_dungeon.ghaunis` |
| M4 | `icon_hero_dungeon.zesrin` |

### Dungeon · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dungeon
heroes: the peoples of the deep, each as their cell says: dark elves (long pointed ears, skin from ash-grey to slate-blue and
charcoal, hair from white to silver), minotaurs (huge bull-headed men, always bulls and never cows, with real bull's heads, muzzles,
horns and short hide, nothing human in the face, shown from the chest up), troglodytes (pale hairless cave-folk, half human and not
lizards: a human-shaped skull and face with a heavy brow, smooth skin grown over empty eye sockets so they have no eyes at all, a flat
face with two slit nostrils and no nose ridge, a wide thin-lipped mouth of small pointed teeth, large ragged bat-like ears, mottled
pale grey-blue skin, no scales and no snout), a medusa (a serpent-woman with living snakes for hair) and humans of the surface; each
dressed in their own way; a faint violet glow on some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its
own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Dryel, looking straight at the viewer: a human man of the surface in his forties with a long
grief-worn face, drooping dark eyes shedding violet tears and a thin black beard, pale sickly skin, lank black hair, a black mourning
collar; 2 Vhaeris, in three-quarter view facing left: a female dark-elf high priestess with a long narrow face, a sharp chin and cold
white eyes, slate-black skin, long white hair under a tall silver headdress like spider legs; 3 Phyrra, in three-quarter view facing
right, eyes on the viewer: a young female dark elf with a wild angular face, a wide grin and bright violet eyes, light ash
skin, long white hair lifting in the air, a jagged black lightning mark tattooed across one cheek; 4 Ilphar, in three-quarter view facing right, the
chin lifted only a little, eyes just above level, the whole face clearly seen: an old troglodyte with a broad blunt face, deep
wrinkles across the smooth eyeless face, a heavy sagging brow, slit nostrils, mottled grey skin with liver spots, large torn bat-like
ears, a bald scarred skull, an amulet of many small glass eyes
```

| # | File |
|---|---|
| M5 | `icon_hero_dungeon.dryel` |
| M6 | `icon_hero_dungeon.vhaeris` |
| M7 | `icon_hero_dungeon.phyrra` |
| M8 | `icon_hero_dungeon.ilphar` |

### Dungeon · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dungeon
heroes: the peoples of the deep, each as their cell says: dark elves (long pointed ears, skin from ash-grey to slate-blue and
charcoal, hair from white to silver), minotaurs (huge bull-headed men, always bulls and never cows, with real bull's heads, muzzles,
horns and short hide, nothing human in the face, shown from the chest up), troglodytes (pale hairless cave-folk, half human and not
lizards: a human-shaped skull and face with a heavy brow, smooth skin grown over empty eye sockets so they have no eyes at all, a flat
face with two slit nostrils and no nose ridge, a wide thin-lipped mouth of small pointed teeth, large ragged bat-like ears, mottled
pale grey-blue skin, no scales and no snout), a medusa (a serpent-woman with living snakes for hair) and humans of the surface; each
dressed in their own way; a faint violet glow on some. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its
own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons,
top row left to right, then bottom row: 1 Malaroth, in three-quarter view facing left: a towering old minotaur lord with a massive
coal-black bull's head, a scar across the muzzle, deep-set red eyes, a grey-flecked mane down the neck, one horn broken short and
capped with silver, a collar of black horn plates; 2 Seyrissa, in three-quarter view facing right, eyes on the viewer: a female dark
elf with a small round face, a snub nose, full lips and a row of tiny silver studs above each brow, deep violet-grey skin, white hair
in two thick braids, a high collar of black spider silk; 3 Kaelvorn, in three-quarter view facing left, the chin lifted only a little,
eyes just above level, the whole face clearly seen: a human mercenary of the surface in his forties with a rugged square face, a
broken nose, grey stubble and one milky scarred eye, tanned weathered skin, short dark hair, a weathered brown leather coat; 4 Ozrael,
facing the viewer, the head tilted slightly: a very old male dark elf with a long skeletal face, a beak nose and white sightless eyes,
papery grey skin, long thin white hair, a hood of dark green velvet
```

| # | File |
|---|---|
| C1 | `icon_hero_dungeon.malaroth` |
| C2 | `icon_hero_dungeon.seyrissa` |
| C3 | `icon_hero_dungeon.kaelvorn` |
| C4 | `icon_hero_dungeon.ozrael` |

## Stronghold

### Stronghold · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Stronghold heroes: the clans of the wastes, each as their cell says: orcs (tusks, skin from grey-green and olive to brown and ash),
goblins (small, big-eared, yellow-green), ogres (huge brutish faces, short tusks), a grey cyclops (a single large eye in the middle of
the forehead), centaurs (a human face and chest, shown from the chest up, the horse body out of the picture), a harpy (a woman's face,
feathers in place of hair at the temples and neck, the tops of feathered wings at the shoulders) and human barbarians (weathered,
sun-dark, scarred, no tusks); hide, bone, scrap iron, feathers and war paint, each in their own way. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Grukk, in three-quarter view facing
right: a scarred goblin chieftain with a pinched triangular face, huge bat ears, a long warty nose and beady yellow eyes, mottled
yellow-green skin, a dented iron helmet too big for the head; 2 Mazga, in three-quarter view facing right, the chin lifted only a
little, eyes just above level, the whole face clearly seen: a female harpy, a woman's lean fierce face with a sharp nose and keen
amber eyes, olive skin, long black hair turning into dark brown feathers at the temples and down the neck, the tops of brown feathered
wings rising at the shoulders, a flask of quicksilver on a cord at the neck; 3 Thrak, looking straight at the viewer: an orc with a
long jaw, one broken tusk, a hooked nose and small black eyes, grey-green skin, a red-ochre hand print across the face, a shaved head
with a black scalp lock; 4 Urzog, turned slightly to the left: a male centaur, shown from the chest up, a rider of the open steppe: a
broad flat face with high wide cheekbones, narrow dark eyes with heavy lids, a low flat nose bridge, a thin drooping black moustache
and a small tuft on the chin, no tusks, warm tan wind-burnt skin, black hair in two long braids behind the ears, a pointed iron helmet
with a fur-trimmed brim and a long horse-tail plume from its spike, a high collar of quilted leather
```

| # | File |
|---|---|
| W1 | `icon_hero_stronghold.grukk` |
| W2 | `icon_hero_stronghold.mazga` |
| W3 | `icon_hero_stronghold.thrak` |
| W4 | `icon_hero_stronghold.urzog` |

### Stronghold · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Stronghold heroes: the clans of the wastes, each as their cell says: orcs (tusks, skin from grey-green and olive to brown and ash),
goblins (small, big-eared, yellow-green), ogres (huge brutish faces, short tusks), a grey cyclops (a single large eye in the middle of
the forehead), centaurs (a human face and chest, shown from the chest up, the horse body out of the picture), a harpy (a woman's face,
feathers in place of hair at the temples and neck, the tops of feathered wings at the shoulders) and human barbarians (weathered,
sun-dark, scarred, no tusks); hide, bone, scrap iron, feathers and war paint, each in their own way. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Borka, in three-quarter view facing left,
the chin lifted only a little, eyes just above level, the whole face clearly seen: a huge human barbarian with a wide slab face, a
flat broken nose, a jutting jaw and small eyes, pale weathered skin, a bald scarred head, a thick red beard, a collar of bear fur; 2
Kragash, facing the viewer, the head tilted slightly: an orc with a long narrow face, gold teeth among the tusks, a scarred lip and
narrow green eyes, ash-grey skin, a wolf-pelt hood with the wolf's head on top; 3 Shara, turned slightly to the left: a female human
barbarian with a lean angular face, a hawk nose and eagle-sharp gold eyes, sun-dark bronze skin, long black hair braided with giant
roc feathers; 4 Durgash, in three-quarter view facing right: a grey cyclops with a massive scarred face, a single large eye in the
middle of the forehead under one heavy brow, a broken nose and a wide mouth of thick square teeth, rough grey skin, a bald head, a
necklace of a giant's teeth
```

| # | File |
|---|---|
| W5 | `icon_hero_stronghold.borka` |
| W6 | `icon_hero_stronghold.kragash` |
| W7 | `icon_hero_stronghold.shara` |
| W8 | `icon_hero_stronghold.durgash` |

### Stronghold · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Stronghold heroes: the clans of the wastes, each as their cell says: orcs (tusks, skin from grey-green and olive to brown and ash),
goblins (small, big-eared, yellow-green), ogres (huge brutish faces, short tusks), a grey cyclops (a single large eye in the middle of
the forehead), centaurs (a human face and chest, shown from the chest up, the horse body out of the picture), a harpy (a woman's face,
feathers in place of hair at the temples and neck, the tops of feathered wings at the shoulders) and human barbarians (weathered,
sun-dark, scarred, no tusks); hide, bone, scrap iron, feathers and war paint, each in their own way. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Ugra, looking straight at the viewer: an
old male human shaman with a wizened narrow face, a beak-like nose and milky eyes, deeply wrinkled tanned skin, long thin white hair
and a thin white beard, bone charms in the ears; 2 Zhakar, in three-quarter view facing left: a male orc shaman with a wide snarling
face, a mouth open in a war cry, short tusks and wild red eyes, olive-brown skin, black war-paint stripes, a feathered cloak collar; 3
Mograth, in three-quarter view facing right: an orc shaman with a long sorrowful face, drooping tusks and deep-set black eyes, grey
skin, a red-ochre painted face, a hood of smoked hide, a string of charred bone beads at the throat; 4 Yazna, in three-quarter view facing right,
the chin lifted only a little, eyes just above level, the whole face clearly seen: a female centaur, shown from the chest up: a broad
round human face with freckles and warm brown eyes, no tusks, sandy brown skin, long beaded braids, a horse-skull mask pushed up on
the head
```

| # | File |
|---|---|
| M1 | `icon_hero_stronghold.ugra` |
| M2 | `icon_hero_stronghold.zhakar` |
| M3 | `icon_hero_stronghold.mograth` |
| M4 | `icon_hero_stronghold.yazna` |

### Stronghold · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Stronghold heroes: the clans of the wastes, each as their cell says: orcs (tusks, skin from grey-green and olive to brown and ash),
goblins (small, big-eared, yellow-green), ogres (huge brutish faces, short tusks), a grey cyclops (a single large eye in the middle of
the forehead), centaurs (a human face and chest, shown from the chest up, the horse body out of the picture), a harpy (a woman's face,
feathers in place of hair at the temples and neck, the tops of feathered wings at the shoulders) and human barbarians (weathered,
sun-dark, scarred, no tusks); hide, bone, scrap iron, feathers and war paint, each in their own way. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Kurgh, in three-quarter view facing left:
an ogre shaman with a huge brutish face, a broad nose ring, short tusks and little yellow eyes, blue-grey skin, a bald head painted
with ash runes; 2 Ashka, in three-quarter view facing right, eyes on the viewer: a female orc with a narrow wolfish face, a long nose,
small tusks and pale grey eyes, ash-grey skin, long grey hair, a wolf-tooth necklace and a black fur collar; 3 Vrolk, in three-quarter
view facing left, the chin lifted only a little, eyes just above level, the whole face clearly seen: a human storm shaman with a gaunt
hollow face, a long thin nose and stormy blue eyes, pale weathered skin with white lightning marks painted on it, long dark hair with
storm-grey feathers; 4 Nazgra, facing the viewer, the head tilted slightly: an old human seer with a heavy creased face, a long white
beard and a third eye painted on the forehead, dark weathered skin, a hood of bear fur
```

| # | File |
|---|---|
| M5 | `icon_hero_stronghold.kurgh` |
| M6 | `icon_hero_stronghold.ashka` |
| M7 | `icon_hero_stronghold.vrolk` |
| M8 | `icon_hero_stronghold.nazgra` |

### Stronghold · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art.
Stronghold heroes: the clans of the wastes, each as their cell says: orcs (tusks, skin from grey-green and olive to brown and ash),
goblins (small, big-eared, yellow-green), ogres (huge brutish faces, short tusks), a grey cyclops (a single large eye in the middle of
the forehead), centaurs (a human face and chest, shown from the chest up, the horse body out of the picture), a harpy (a woman's face,
feathers in place of hair at the temples and neck, the tops of feathered wings at the shoulders) and human barbarians (weathered,
sun-dark, scarred, no tusks); hide, bone, scrap iron, feathers and war paint, each in their own way. 4 separate icons arranged in a
grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Gorthak Ironjaw, in three-quarter view
facing right, eyes on the viewer: an old orc warlord with a massive square face, an iron plate in place of the lower jaw, a long white
braided moustache and deep-set fierce eyes, dark green skin, a crown of iron spikes and wolf fur; 2 Sakra, in three-quarter view
facing right, the chin lifted only a little, eyes just above level, the whole face clearly seen: a young female human with a long oval
face, a ring through the lip and bright blue eyes, fair skin painted with white spirals, long blue-dyed hair in a braided crest; 3
Snikket, looking straight at the viewer: a goblin with a narrow rat-like face, a long sharp nose, a sly grin with missing teeth and
one torn ear, sickly green skin, a black leather hood; 4 Uthgar, turned slightly to the left: an ogre with a big lumpy face, a heavy
brow, a single curled horn and clever small green eyes, reddish-brown skin, a battered wizard's blue hat
```

| # | File |
|---|---|
| C1 | `icon_hero_stronghold.gorthak` |
| C2 | `icon_hero_stronghold.sakra` |
| C3 | `icon_hero_stronghold.snikket` |
| C4 | `icon_hero_stronghold.uthgar` |

## Bestiary

### Bestiary · Warriors 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full range
of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out; the
figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes, brows,
mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour only where
the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no books,
staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks,
embers, motes, insects or birds in the air, no glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI
render, no pixel art. Bestiary heroes: lizardfolk warlords and shamans of the drowned lowlands, every lizardfolk male and plainly
masculine like a big old male monitor lizard, tegu or iguana: a thick muscular neck, heavy jowls, a hard brow ridge, rough knobbly
scales, small hard eyes and a flat unsmiling mouth, never slender, sleek, pretty or wide-eyed; a lizard and never a dragon: no dragon
horns, no wings, no dragon frills; each with its own head shape, scale pattern and colours, spines, scutes or crest; and the marsh-born
humans, the elf and the minotaur who ride with them, weathered and hard; shells, reeds, bone, hide and scales worn in their own way; no
frog, turtle, crocodile, bird, cat or insect heads. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 Ssarkh, in three-quarter view facing left, the head level, eyes on the viewer: a big male lizardfolk
warrior with a heavy blunt monitor-lizard head, thick bulging jowls, a hard bony brow ridge with a row of short spines over it and
small hard amber eyes, a thick muscular neck, rough knobbly bright green scales with black bands, an old scar across the snout, the rim
of a giant-shell pauldron; 2 Kerrath, facing the viewer, the head tilted slightly: a human sulfur-digger in his forties with a broad
weathered face, a broken nose, a short black beard streaked with grey and dark eyes, tanned skin with yellow sulfur dust in its
creases, a gorget cut from a kappa's shell; 3 Mudjaw, turned slightly to the left: a huge bald man with a heavy square jaw, a flattened
nose and small deep-set grey eyes, pale skin caked in drying grey mud, a studded leather collar strung with jungle-horror fangs; 4
Vessk, in three-quarter view facing right, eyes on the viewer: a lean, hard male lizardfolk warrior with a long narrow tegu-like head,
heavy jaw muscles bulging behind the mouth, a short stiff crest of thick quills, small narrowed red eyes under a jutting brow, coarse
black-and-crimson scales crossed with scars, mantis claws hung as trophies at the collar
```

| # | File |
|---|---|
| W1 | `icon_hero_swamp-bestiary.ssarkh` |
| W2 | `icon_hero_swamp-bestiary.kerrath` |
| W3 | `icon_hero_swamp-bestiary.mudjaw` |
| W4 | `icon_hero_swamp-bestiary.vessk` |

### Bestiary · Warriors 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full range
of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out; the
figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes, brows,
mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour only where
the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no books,
staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks,
embers, motes, insects or birds in the air, no glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI
render, no pixel art. Bestiary heroes: lizardfolk warlords and shamans of the drowned lowlands, every lizardfolk male and plainly
masculine like a big old male monitor lizard, tegu or iguana: a thick muscular neck, heavy jowls, a hard brow ridge, rough knobbly
scales, small hard eyes and a flat unsmiling mouth, never slender, sleek, pretty or wide-eyed; a lizard and never a dragon: no dragon
horns, no wings, no dragon frills; each with its own head shape, scale pattern and colours, spines, scutes or crest; and the marsh-born
humans, the elf and the minotaur who ride with them, weathered and hard; shells, reeds, bone, hide and scales worn in their own way; no
frog, turtle, crocodile, bird, cat or insect heads. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 Brakkis, looking straight at the viewer: a lean human hunter in his fifties with a long
hollow-cheeked face, a hooked nose, narrow pale-blue eyes and a grey braided moustache, sun-darkened skin, a hood of basilisk hide with
its spiny crest over the brow; 2 Ylsa, in three-quarter view facing left: an elf ranger woman with a fine narrow face, high cheekbones,
long pointed ears and grey-green eyes, long copper hair in loose braids with reeds woven in, a mossy green hooded cloak with a mantle
of barred owlbear feathers; 3 Tharg, in three-quarter view facing right: a massive male minotaur with a broad bull's head, long curved
horns capped in bronze, a brass ring through the nose and small dark eyes, coarse black-brown hide scarred across the muzzle,
gorgon-plate armour at the neck; 4 Oszrak, in three-quarter view facing right, the head level: a big male lizardfolk with a long heavy
head, a row of short blunt spikes across the back of the skull and no horns, violet eyes under a heavy brow, thick jowls, rough pale
blue-grey scales, a cloak of wyvern wing leather
```

| # | File |
|---|---|
| W5 | `icon_hero_swamp-bestiary.brakkis` |
| W6 | `icon_hero_swamp-bestiary.ylsa` |
| W7 | `icon_hero_swamp-bestiary.tharg` |
| W8 | `icon_hero_swamp-bestiary.oszrak` |

### Bestiary · Mages 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full range
of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out; the
figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes, brows,
mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour only where
the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no books,
staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks,
embers, motes, insects or birds in the air, no glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI
render, no pixel art. Bestiary heroes: lizardfolk warlords and shamans of the drowned lowlands, every lizardfolk male and plainly
masculine like a big old male monitor lizard, tegu or iguana: a thick muscular neck, heavy jowls, a hard brow ridge, rough knobbly
scales, small hard eyes and a flat unsmiling mouth, never slender, sleek, pretty or wide-eyed; a lizard and never a dragon: no dragon
horns, no wings, no dragon frills; each with its own head shape, scale pattern and colours, spines, scutes or crest; and the marsh-born
humans, the elf and the minotaur who ride with them, weathered and hard; shells, reeds, bone, hide and scales worn in their own way; no
frog, turtle, crocodile, bird, cat or insect heads. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 Hissla, in three-quarter view facing left: a middle-aged male lizardfolk shaman with a broad heavy
iguana-like head, a big round shield-scale on the cheek, a heavy dewlap hanging at the throat, a low ridge of short stiff spines over
the skull with a few reeds tied into it, small pale green eyes under a heavy brow, emerald scales fading to cream at the throat; 2
Sethek, in three-quarter view facing right, the head level, eyes on the viewer: an ancient male lizardfolk shaman with a blunt heavy
snout, deep sagging folds of skin at the jaw and tiny black eyes, faded grey-green scales, a hood made from a kappa's shell; 3 Murrok,
in three-quarter view facing left, the chin lifted only a little, eyes just above level, the whole face clearly seen: a human
beast-cult shaman with a broad face, a flat wide nose, a thick black beard and fierce green eyes, dark brown skin, a striped jungle-cat
pelt over the head, green war paint across the eyes; 4 Zhessk, facing the viewer, the head tilted slightly: a male lizardfolk shaman
with a narrow wedge-shaped head, small hard lidless yellow eyes under a jutting brow, the mouth shut in a hard line, a thick neck,
rough pale green scales with dark mottling, a mantle stitched from dull brown mantis wing-cases
```

| # | File |
|---|---|
| M1 | `icon_hero_swamp-bestiary.hissla` |
| M2 | `icon_hero_swamp-bestiary.sethek` |
| M3 | `icon_hero_swamp-bestiary.murrok` |
| M4 | `icon_hero_swamp-bestiary.zhessk` |

### Bestiary · Mages 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full range
of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out; the
figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes, brows,
mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour only where
the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no books,
staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks,
embers, motes, insects or birds in the air, no glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI
render, no pixel art. Bestiary heroes: lizardfolk warlords and shamans of the drowned lowlands, every lizardfolk male and plainly
masculine like a big old male monitor lizard, tegu or iguana: a thick muscular neck, heavy jowls, a hard brow ridge, rough knobbly
scales, small hard eyes and a flat unsmiling mouth, never slender, sleek, pretty or wide-eyed; a lizard and never a dragon: no dragon
horns, no wings, no dragon frills; each with its own head shape, scale pattern and colours, spines, scutes or crest; and the marsh-born
humans, the elf and the minotaur who ride with them, weathered and hard; shells, reeds, bone, hide and scales worn in their own way; no
frog, turtle, crocodile, bird, cat or insect heads. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 Ilthra, in three-quarter view facing right: a human woman in her thirties with a long oval face, a
straight nose, glowing pale green eyes and olive skin, long silver-grey hair, a patch of skin turned to grey stone on one cheek, a
collar of basilisk scales; 2 Gossk, in three-quarter view facing right, the chin lifted only a little, eyes just above level, the whole
face clearly seen: an old human beast-tamer with a craggy heavy face, a wild grey beard, a broken nose and furious amber eyes, ruddy
weathered skin, a hood of owlbear fur and feathers, an owlbear-claw necklace; 3 Venna, looking straight at the viewer: a pale human
woman with a narrow face, sharp cheekbones, thin lips and cold yellow-green eyes, long black hair streaked with grey under a hood of
iron-grey scales, a torc of green-stained gorgon horn at the throat; 4 Szask, turned slightly to the left: a male lizardfolk shaman
with a short wide heavy head and thick jowls, orange eyes under a heavy brow, mottled red-brown knobbly scales, a wyvern skull as a
headdress
```

| # | File |
|---|---|
| M5 | `icon_hero_swamp-bestiary.ilthra` |
| M6 | `icon_hero_swamp-bestiary.gossk` |
| M7 | `icon_hero_swamp-bestiary.venna` |
| M8 | `icon_hero_swamp-bestiary.szask` |

### Bestiary · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full range
of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out; the
figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes, brows,
mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour only where
the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no books,
staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks,
embers, motes, insects or birds in the air, no glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI
render, no pixel art. Bestiary heroes: lizardfolk warlords and shamans of the drowned lowlands, every lizardfolk male and plainly
masculine like a big old male monitor lizard, tegu or iguana: a thick muscular neck, heavy jowls, a hard brow ridge, rough knobbly
scales, small hard eyes and a flat unsmiling mouth, never slender, sleek, pretty or wide-eyed; a lizard and never a dragon: no dragon
horns, no wings, no dragon frills; each with its own head shape, scale pattern and colours, spines, scutes or crest; and the marsh-born
humans, the elf and the minotaur who ride with them, weathered and hard; shells, reeds, bone, hide and scales worn in their own way; no
frog, turtle, crocodile, bird, cat or insect heads. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 Ssethrak, in three-quarter view facing left, the head level, eyes on the viewer: a gigantic ancient
male lizardfolk with a broad heavy monitor-lizard head and huge sagging jowls, a jaw scarred by a hundred fights, one clouded eye and
one bright gold eye, black-green barnacled scales, a crown of coral and bone; 2 Nhalla, facing the viewer, the head tilted slightly: an
old human witch of the sunken temple with a gaunt lined face, a long crooked nose and bright copper eyes, sallow skin, long tangled
white hair threaded with strings of shells and teeth, blue-and-yellow tattoos around the eyes; 3 Krusk, turned slightly to the left: a
male lizardfolk pit champion with a huge blunt head, heavy jowls, a torn neck frill and tiny red eyes, mossy dark brown scales crossed
with old scars, a turtle-shell gorget rising behind the neck; 4 Ruuk, in three-quarter view facing right, eyes on the viewer: a tall
gaunt human storm caller with a long thin face, a sharp beaked nose, sunken storm-grey eyes and a long grey beard, weathered brown
skin, a headdress of long grey heron plumes, a collar of blue-dyed reeds
```

| # | File |
|---|---|
| C1 | `icon_hero_swamp-bestiary.ssethrak` |
| C2 | `icon_hero_swamp-bestiary.nhalla` |
| C3 | `icon_hero_swamp-bestiary.krusk` |
| C4 | `icon_hero_swamp-bestiary.ruuk` |

## Conflux

Seven heroes are elementals, one of each kind, and one is a djinn ([hero-roster.md](../hero-roster.md)).

### Conflux · Campaign 1–4

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Conflux
heroes: the Firstborn wardens, seven elementals and a djinn. An elemental is painted as its own kind of elemental, the same being as
the Conflux creature of that name, shown as its head and shoulders, never a human face and never a human touched by an element: a head
and shoulders made entirely of its element, a smooth or rough head with at most two glowing hollows for eyes, a crystal glowing at its
chest in its element's colour, the head as large in its cell as a hero's face; each wears one hero's mark, a collar of metal and
crystal; nothing floats around it: no stone fragments, no shards and no debris in the air, no smoke. The djinn alone is half human: an
air spirit, ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes without whites, small pointed ears. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Orrath,
looking straight at the viewer: an earth elemental of packed dark brown earth and wet clay, not stone, a shapeless rounded lump of a
head merging straight into lumpy hunched shoulders, no neck and no human anatomy, two faint amber glowing hollows for eyes, its
outline rough and crumbling, a little loose soil trickling from it, no rocks and no moss, an amber crystal glowing in the chest, a
crude collar of rough bronze sunk into the clay; 2 Zephra, in three-quarter view facing left: a female djinn, a young ageless air
spirit with a narrow elfin face, high sharp cheekbones, a small straight nose and full lips, pearlescent aqua skin with fine
silver wind patterns swirling around the temples, glowing cyan-white eyes, small pointed ears, long silver-white hair
streaming upward as if in a gale, a high collar of
grey silk and silver; 3 Ignar, in three-quarter view facing right, the head turned to the viewer: a fire elemental, a head and broad
shoulders made entirely of bright living flame, yellow, orange and gold fire with a white-hot heart, no dark tones and no charred
core, a head of licking flames with no face, only two white-hot hollows for eyes, a gold crystal blazing at the chest, a collar of
blackened bronze; 4 Maerin, in three-quarter view facing right, the chin lifted only a little, the whole head clearly seen: a void
elemental, a head and shoulders of deep black-violet nothingness edged with faint starlight, light bending into it, its outline
flickering, a smooth featureless head with two faint violet glowing hollows, tiny stars deep inside its body, a violet crystal at the
chest, a collar of dark tarnished silver
```

| # | File |
|---|---|
| C1 | `icon_hero_conflux.orrath` |
| C2 | `icon_hero_conflux.zephra` |
| C3 | `icon_hero_conflux.ignar` |
| C4 | `icon_hero_conflux.maerin` |

### Conflux · Campaign 5–8

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Conflux
heroes: the Firstborn wardens, seven elementals and a djinn. An elemental is painted as its own kind of elemental, the same being as
the Conflux creature of that name, shown as its head and shoulders, never a human face and never a human touched by an element: a head
and shoulders made entirely of its element, a smooth or rough head with at most two glowing hollows for eyes, a crystal glowing at its
chest in its element's colour, the head as large in its cell as a hero's face; each wears one hero's mark, a collar of metal and
crystal; nothing floats around it: no stone fragments, no shards and no debris in the air, no smoke. The djinn alone is half human: an
air spirit, ageless and always young, smooth faintly glowing blue-toned skin, glowing eyes without whites, small pointed ears. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 Ilumiel, in
three-quarter view facing left: an energy elemental, a head and shoulders blazing with bright blue-white crackling electric energy,
small arcs of lightning leaping off the shoulders, a dazzling white core, a smooth featureless head with two white-hot hollows, a high
collar of pale gold; 2 Kalderon, in three-quarter view facing right, the head turned to the viewer: a magic elemental, a tall still
cloaked figure, its head a smooth domed helm of polished silver metal like a closed helmet with a fine latticed grille over the face,
no features behind it, a bright crimson-red cloak over the shoulders lined in deep red over a dark slate-blue robe, a crystal at the
chest shimmering with every colour of the rainbow, no rainbow bands on its body; 3 Vaeyra, in three-quarter view facing left, the chin
lifted only a little, the whole head clearly seen: a storm elemental, a head and shoulders of dense dark charcoal and slate-purple
storm cloud, opaque and dark, not white and not pale blue, bright yellow-white lightning forking through the shoulders and chest, a
churning cloudy head with two yellow-white glowing hollows, a yellow crystal at the chest, a collar of tarnished silver; 4 Hrimnar,
facing the viewer, the head tilted slightly: an ice elemental, a blocky head and shoulders of thick opaque white and pale cyan glacier
ice, flat faceted planes and hard straight edges, not flowing, a few sharp crystals on the shoulders, frost on its surface, two pale
cyan glowing hollows for eyes, a pale cyan crystal at the chest, a collar of frosted steel
```

| # | File |
|---|---|
| C5 | `icon_hero_conflux.ilumiel` |
| C6 | `icon_hero_conflux.kalderon` |
| C7 | `icon_hero_conflux.vaeyra` |
| C8 | `icon_hero_conflux.hrimnar` |

## Dragon Utopia

Five heroes are dragons, two are humans and one is a dwarf ([hero-roster.md](../hero-roster.md)); the dragons fill the first sheet,
the last dragon, the humans and the dwarf the second.

### Dragon Utopia · Dragons

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dragon
Utopia heroes: the last dragons and their wardens. A dragon is painted as a real dragon's head and the top of its neck, never a human
face and never a human with dragon traits: a long scaled snout, slit-pupil eyes, the horns, spines and frills of its kind, the head as
large in its cell as a hero's face, the horns and the snout inside the cell, the scales lit like worn metal; every dragon menacing and
predatory: the jaws closed, the teeth hidden or only the tips of the fangs showing at the lip, a cold unblinking stare from narrowed
eyes under heavy lowered brow ridges, the head held low and thrust forward like a predator about to strike, jagged horns and spines,
old battle scars, never calm, gentle or friendly; every dragon a male, hard-browed and strong-jawed, never delicate, pretty or
graceful; each dragon of a different breed with its own head shape, snout length, horn shape and number, crest and frill, never one
head painted in different colours; no smoke, steam or vapour anywhere. The humans and the dwarf have no horns at all:
the two humans have patches of fine scales on the cheeks and slit-pupil eyes, the dwarf is an ordinary dwarf; scale and gold
ornaments. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1
Vharos, in three-quarter view facing right: an old massive deep-blue dragon with a long flat wedge-shaped head like a great pike's
and a long low snout, a crown of four frost-white horns lying flat back along the skull, a beard of hanging icicle-like spikes under
the chin, small deep-set pale icy-blue slit-pupil eyes, a long healed scar across the snout; 2 Seravyn, in three-quarter view facing
left: a big male green dragon with a tall narrow horse-like head and a deep keeled jaw, one thick bony horn rising from the tip of the
snout like a rhinoceros's, two long straight horns pointing back from the brow, a jagged fan of thin spines along the jaw, bright
green slit-pupil eyes, dark moss-green scales chipped and scarred from cliff fights; 3 Nymeriss, turned slightly to the left, the
head held low: a heavy-set male dark purple dragon with a short wide blunt head like a great cat's and a domed brow, thick ram horns
curling down and forward around the ears, wide torn violet frills fanning out behind the jaw, small sunken bright violet slit-pupil
eyes, dark purple scales with a dull worn sheen; 4 Ruvak, looking straight at the viewer: a red dragon with a huge square blocky head,
an underslung lower jaw with two tusk-like fangs jutting up outside the lips, a single heavy shelf of brow, two short thick horns
curving forward like a bull's, a row of bony knobs down the middle of the snout, burning orange slit-pupil eyes and a faint ember glow
along the seam of the closed jaws
```

| # | File |
|---|---|
| C1 | `icon_hero_dragon-utopia.vharos` |
| C2 | `icon_hero_dragon-utopia.seravyn` |
| C6 | `icon_hero_dragon-utopia.nymeriss` |
| C7 | `icon_hero_dragon-utopia.ruvak` |

### Dragon Utopia · Dragon, humans and dwarf

**Prompt** · 1024 × 1024 · negative `NEG-HERO`

```text
Game hero portrait sheet in a realistic painterly dark-fantasy style, like an oil-painted character portrait: each portrait a close-up
of one character's face, cropped from the top of the head to the collarbones, the face filling most of the cell, the shoulders only at
the bottom edge; each head turned its own way as its cell says, so no two on a sheet share a pose. Realistic facial anatomy and
proportions, natural eyes, skin with pores, scars, stubble, wrinkles and weather; worn real materials with fine texture. Strong
directional light from the top left with crisp highlights and a faint cool rim light, deep rich shadows and high contrast, a full
range of values from near-black to bright highlights, rich deep natural colours, vivid but never garish, never faded or washed out;
the figure set apart by value contrast, no drawn outline. Every face a different person with its own face shape, jaw, nose, eyes,
brows, mouth, age and skin tone, never one face with another hairstyle; every hero dressed in their own fashion and colours, armour
only where the cell names it. Women wear their hair medium to long, never cropped or shaved. No hands and nothing held or carried: no
books, staves, wands, vials, lanterns, torches, censers or weapons. Nothing floats beside the head and no spell effects: no fireballs, sparks, embers, motes, insects or birds in the air, no
glowing orbs, no smoke or vapour drifting past. Not a photograph, not a plastic CGI render, no pixel art. Dragon
Utopia heroes: the last dragons and their wardens. A dragon is painted as a real dragon's head and the top of its neck, never a human
face and never a human with dragon traits: a long scaled snout, slit-pupil eyes, the horns, spines and frills of its kind, the head as
large in its cell as a hero's face, the horns and the snout inside the cell, the scales lit like worn metal; every dragon menacing and
predatory: the jaws closed, the teeth hidden or only the tips of the fangs showing at the lip, a cold unblinking stare from narrowed
eyes under heavy lowered brow ridges, the head held low and thrust forward like a predator about to strike, jagged horns and spines,
old battle scars, never calm, gentle or friendly; every dragon a male, hard-browed and strong-jawed, never delicate, pretty or
graceful; each dragon of a different breed with its own head shape, snout length, horn shape and number, crest and frill, never one
head painted in different colours; no smoke, steam or vapour anywhere. The humans and the dwarf have no horns at all:
the two humans have patches of fine scales on the cheeks and slit-pupil eyes, the dwarf is an ordinary dwarf; scale and gold
ornaments. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1
Morvayne, in three-quarter view facing right: a gaunt black dragon with a long narrow head and long thin horns, deep near-black glossy
scales like wet obsidian, the edge of every scale and horn catching a crisp cold-grey highlight against inky shadows, pale silver
slit-pupil eyes, a thin cool rim light along the neck, the darkest figure on the sheet; 2 Solvaric, in three-quarter view facing left,
the chin lifted only a little, eyes just above level, the whole face clearly seen: an old wizard with a long serene face, a high
forehead, a hooked nose and gold slit-pupil eyes, deep brown skin with patches of fine gold scales on the cheeks, a long white beard
and long white hair, no horns, a high collar of gold embroidery; 3 Kaira Ashwing, turned slightly to the left: a young woman scout
with a round open face, a snub nose and bright amber slit-pupil eyes, warm brown skin with patches of copper scales on the cheeks like
freckles, shoulder-length curly copper hair, no horns, a weathered tan leather collar; 4 Garundar, looking straight at the viewer: a
stout old dwarf with a broad heavy face, a big flattened nose, a heavy brow over small deep-set pale blue eyes, weathered ruddy skin
without scales, a thick white beard in braids and long white hair, no horns, a heavy collar of grey dragon-scale plates over mail
```

| # | File |
|---|---|
| C8 | `icon_hero_dragon-utopia.morvayne` |
| C5 | `icon_hero_dragon-utopia.solvaric` |
| C4 | `icon_hero_dragon-utopia.kaira` |
| C3 | `icon_hero_dragon-utopia.garundar` |

## After generating

1. Put a town's sixteen portraits side by side at 48 px: each face is distinct, the town's look is shared.
2. Check that each portrait faces right and that the face, not the gear, is the largest shape.
3. Check for a cartoon look (thick outlines, flat colour fills, bubbly shapes, plastic shine, doll-like faces) and regenerate such a
   sheet.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/textures/ui/heroes/` and add a line to its `CREDITS.md` with the tool and its
   licence terms.
