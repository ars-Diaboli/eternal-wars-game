# Icon prompts (for an image-generating model)

Prompts for the **UI icons** (ADR-116, ADR-204, ADR-312, ADR-421): resources, primary stats, skills, magic schools, war machines,
adventure-map and battle actions, plain icon buttons (the hero and exchange screens' too), the faction heraldry and the five difficulty
levels, made to sit on the game's near-black panels with their grey rims (ADR-311). Each icon has a **look** (ADR-421):
- **coloured**, painted realistically in colour: resources, skills, magic schools and the faction crests (sheets 1, 3–6, 9–14, 23–25);
- **aluminium**, pale satin metal with a fine grainy texture and worn edges, light grey to near-white, in a thick dark outline: the
  buttons, the replay bar and the army and artifact buttons (sheets 19–22, 31, 35–37);
- **both**, shown by the player's Icons setting: the action buttons, hero stats and condition, the stack panel's numbers, the map's marks,
  war machines, difficulty and the charges. Each such sheet has a **twin** right after it (`2` and `2c`, `26` and `26a`) with the same
  cells in the same order, so both takes of an icon have the same subject and outline.
They are generated as **sheets of 4 (2 × 2) or 6 (2 × 3)**, the shapes the image model handles best, or 8 (2 × 4) for the action grid,
and cut into one file per icon. A sheet groups icons of the **same level of detail and the same use**, so they come out matching; the
sheets below are grouped by where the game shows them. Other icon sets have their own files: [cursor-prompts.md](cursor-prompts.md),
[spell-icon-prompts.md](spell-icon-prompts.md), [creature-icon-prompts.md](creature-icon-prompts.md), [editor-icon-prompts.md](editor-icon-prompts.md).

## Use a prompt

1. Copy the sheet's **Prompt** block whole; it already holds the style, the grid and every cell.
2. Where the model takes a negative prompt, paste the negative block named on the Prompt line ([Negative prompts](#negative-prompts)).
3. Generate at the size on the Prompt line, cut the sheet into its cells and save each cell as its **File**, a path under
   `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/`.
4. For a sheet with a twin, generate both and lay them side by side before cutting: each icon must have the same subject, pose and
   outline in both. Regenerate the twin that strays rather than fixing it by hand.

Do not paraphrase the prompts: the wording keeps the sheets consistent with each other.

## Shared wording

Each prompt repeats its style paragraph ("Game UI icon sheet of small aluminium objects…", "Game UI icon sheet of aluminium glyphs…",
"Game UI button symbol sheet of aluminium glyphs…", "Game UI icon sheet in a realistic painterly dark-fantasy style…" (coloured objects),
"Game UI icon sheet of dark-fantasy emblems…" (coloured glyphs), "Fantasy heraldry crest sheet in a realistic…", "Heraldic charge sheet,
each figure a single…") and the grid sentence ("4 separate icons arranged in a grid…", "6 separate…" or "8 separate…") verbatim, so
each is ready to paste. A change to them must be made in every prompt of this file: search for those first words.

## Negative prompts

**`NEG-ALU`** (every aluminium sheet: tiers A, B and C):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, gold, yellow,
bronze, brass, copper, warm tones, sepia, rust, smooth chrome, mirror polish, high-contrast reflections, dark iron, blackened metal,
gunmetal, dark grey metal, colour accents, coloured glow, saturated colours, cartoon, comic book, anime, chibi, cute, toy-like, emoji,
sticker, mobile game icon, flat colour fills, vector clip art, glossy plastic, bubbly rounded shapes, neon
```

**`NEG-ALU-MECH`** (aluminium sheets with mechanical subjects: machines, bows, scales, carts):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, gold, yellow,
bronze, brass, copper, warm tones, sepia, rust, smooth chrome, mirror polish, high-contrast reflections, dark iron, blackened metal,
gunmetal, dark grey metal, colour accents, coloured glow, saturated colours, cartoon, comic book, anime, chibi, cute, toy-like, emoji,
sticker, mobile game icon, flat colour fills, vector clip art, glossy plastic, bubbly rounded shapes, neon, warped or oval wheels,
wheels at different angles, wheels tilted off the axle, extra wheels, asymmetric bow arms, bent or doubled string, extra arms, tangled
ropes, floating or disconnected parts
```

**`NEG-PAINTED`** (every coloured sheet and the crests):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime, manga,
chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon,
casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy
plastic, smooth airbrushed gradients, oversaturated colours, candy colours
```

**`NEG-PAINTED-MECH`** (coloured sheets with mechanical subjects: machines, bows, scales, carts):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime, manga,
chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon,
casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy
plastic, smooth airbrushed gradients, oversaturated colours, candy colours, warped or oval wheels, wheels at different angles,
wheels tilted off the axle, extra wheels, asymmetric bow arms, bent or doubled string, extra arms, tangled ropes, floating or
disconnected parts
```

**`NEG-PLAIN`** (the charges):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell.
```

## Output for every icon

- **Sheet**: 2 × 2 at **1024 × 1024**, 2 × 3 (3 columns, 2 rows) at **1536 × 1024**, 2 × 4 (4 columns, 2 rows) at **2048 × 1024**;
  every cell is 512 × 512, listed in reading order
  (top row left to right, then the bottom row). Keep the sheets (`sheet_<name>.png`) as the masters.
- **Icon**: one PNG a cell, 32-bit RGBA, sRGB, **512 × 512**, transparent background (crests and charges included), saved at the path
  in the sheet's table under `textures/ui/icons/` (`common/colour/resources/gold.png`): `<scope>/<look>/<area>/<name>.png`, the look
  `colour`, `alu` or, for an icon drawn both ways, `both/colour` and `both/alu`. The names are the ones the game loads. The game scales them to 64, 48 and 32 px, so every shape must read at 32 px: one clear silhouette, no
  line thinner than 6 % of the cell, no text, letters or numbers.
- **Cutting**: split the sheet into equal tiles (ImageMagick: `magick sheet.png -crop 3x2@ +repage icon_%d.png`, `2x2@` for a 2 × 2
  sheet, `4x2@` for a 2 × 4 one); each tile keeps the sheet's transparency.
- **Spare cell**: where a sheet has fewer icons than cells, the free cell is a second take of the hardest icon on it. Keep the better one.
- **Light**: from the top left; one soft highlight, no rim light, no cast shadow outside the subject.
- **Aluminium** (the aluminium sheets and twins): one metal, pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
  scratches and worn edges; light silvery grey faces, near-white bevels, soft cool grey only in the recesses; soft, low-contrast
  reflections, never dark and never mirror-bright; no gold, bronze or other colour, no coloured glow. A thick near-black outline with a
  thin white edge inside it, as on the cursors, so the icon reads on the dark panels and on light ground alike. A subject is told apart
  by its shape alone.
- **Coloured** (the coloured sheets and twins, and the crests): painted like a realistic oil study, not a cartoon: true proportions, real material texture, values doing the work that
  outlines do in cartoon icons.
- **Colour**: only the coloured sheets carry colour; on the crests the faction groups own theirs: Dawn Covenant (Haven, Sylvan, Academy) gold, white, green,
  sky blue; Ashen Court (Necropolis, Inferno, Dungeon) ash grey, ember red, violet, bone; Unbound (Stronghold, Swamp Bestiary) raw wood,
  leather, bone, moss green; Firstborn (Conflux, Dragon Utopia) stone, crystal, old bronze.

## Detail tiers

| Tier | What | Where it is shown | Coloured | Aluminium |
|---|---|---|---|---|
| **A · Objects** | small objects, three-quarter view | the resource bar, trade and cost lists, the army row's machines, the difficulty row; 24–64 px | 1, 7c, 29c | 7, 29 |
| **B · Glyphs** | bold symbols, flat front view | the hero card's and hero screen's stats, the battle stack panel's numbers, skill rows, the action grid, the battle bar, the adventure HUD's marks; 24–48 px | 3–6, 9–14, 2c, 8c, 15c, 17c, 18c, 30c, 32c–34c | 2, 8, 15, 17, 18, 30, 32–34 |
| **C · Plain** | the simplest aluminium symbols, which the theme tints | buttons, the replay bar, the hero and exchange screens' buttons; 20–32 px | – | 19–22, 31, 35–37 |
| **Heraldry** | faction crests in colour, and their charges | town and player panels, flags and banners; 24–128 px | 23–25, 26–28 (white masks the game tints) | 26a–28a |

## Adventure map HUD

### 33 · Adventure HUD: action buttons (2 × 4) — the action grid beside End turn

**Prompt** · 2048 × 1024 · negative `NEG-ALU-MECH`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 8 separate icons arranged in a grid of 4 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Every icon is one
object with two or three clear features, all eight with the same amount of detail: no bare geometric shape, no scene of several objects.
The icons, top row left to right, then bottom row: 1 two thick chevrons pointing right, one close behind the other, each a bevelled bar
with one engraved line along its middle; 2 a closed thick spell book seen from the front, metal corner fittings and a clasp, one rune
engraved on the cover; 3 a crown seen from the front, three points each tipped with a round boss, a plain band with a row of engraved
squares; 4 a rolled scroll lying across, tied with a cord at its middle, a round seal hanging from the cord; 5 a square piece of map
with one jigsaw tab on its right edge and one notch in its bottom edge, a deep engraved cross in its middle; 6 a shovel standing upright
in a small mound of earth, two clods beside the mound; 7 balance scales seen from the front: an upright post, a level beam, two shallow
pans on short straight cords, a single coin in the left pan; 8 three thick horizontal bars stacked with even gaps, rounded ends, each
bar with one engraved line along it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/adventure/move.png` |
| 2 | `game/both/alu/adventure/spell_book.png` |
| 3 | `game/both/alu/adventure/kingdom.png` |
| 4 | `game/both/alu/adventure/quests.png` |
| 5 | `game/both/alu/adventure/puzzle_map.png` |
| 6 | `game/both/alu/adventure/dig.png` |
| 7 | `game/both/alu/adventure/marketplace.png` |
| 8 | `game/both/alu/adventure/menu.png` |

The eight buttons of the action grid (ADR-316), on one sheet so they share one metal, one weight and one amount of detail: each a single
object with two or three features, neither a bare shape nor a busy scene. Where the model makes nothing wider than 1536 × 1024, generate
at 1536 × 768; the cells stay square.

### 33c · Adventure HUD: action buttons (2 × 4) — the action grid beside End turn, coloured

The coloured twin of sheet 33 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 33 and lay the two side by side before cutting.

**Prompt** · 2048 × 1024 · negative `NEG-PAINTED-MECH`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 8 separate icons arranged in a grid of 4 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 two thick chevrons pointing right, one close behind the other, each a bevelled bar with
one engraved line along its middle; 2 a closed thick spell book seen from the front, metal corner fittings and a clasp, one rune
engraved on the cover; 3 a crown seen from the front, three points each tipped with a round boss, a plain band with a row of engraved
squares; 4 a rolled scroll lying across, tied with a cord at its middle, a round seal hanging from the cord; 5 a square piece of map
with one jigsaw tab on its right edge and one notch in its bottom edge, a deep engraved cross in its middle; 6 a shovel standing upright
in a small mound of earth, two clods beside the mound; 7 balance scales seen from the front: an upright post, a level beam, two shallow
pans on short straight cords, a single coin in the left pan; 8 three thick horizontal bars stacked with even gaps, rounded ends, each
bar with one engraved line along it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/adventure/move.png` |
| 2 | `game/both/colour/adventure/spell_book.png` |
| 3 | `game/both/colour/adventure/kingdom.png` |
| 4 | `game/both/colour/adventure/quests.png` |
| 5 | `game/both/colour/adventure/puzzle_map.png` |
| 6 | `game/both/colour/adventure/dig.png` |
| 7 | `game/both/colour/adventure/marketplace.png` |
| 8 | `game/both/colour/adventure/menu.png` |

### 15 · Adventure map: other actions (2 × 2) — the hero, End turn's question, the editor's level switch, the thieves' guild

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a hero's head and shoulders in profile facing right, a cloak over the shoulder, like a medal; 2 an
upright hourglass in a frame, the top bulb almost empty, the last grains falling; 3 a cave mouth in a rock face, one small arrow above
it pointing up and one beside it pointing down (surface and underground); 4 a hooded mask with empty eye holes, a curved dagger crossed
behind it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/both/alu/adventure/hero.png` |
| 2 | `game/both/alu/adventure/end_turn.png` |
| 3 | `common/both/alu/adventure/switch_level.png` |
| 4 | `game/both/alu/adventure/thieves_guild.png` |

None of these is in the action grid: the hero screen opens from the hero card (H), the level switches from the minimap's caption (L),
End turn is its own tile.

### 15c · Adventure map: other actions (2 × 2) — the hero, End turn's question, the editor's level switch, the thieves' guild, coloured

The coloured twin of sheet 15 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 15 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a hero's head and shoulders in profile facing right, a cloak over the shoulder, like a
medal; 2 an upright hourglass in a frame, the top bulb almost empty, the last grains falling; 3 a cave mouth in a rock face, one small
arrow above it pointing up and one beside it pointing down (surface and underground); 4 a hooded mask with empty eye holes, a curved
dagger crossed behind it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/both/colour/adventure/hero.png` |
| 2 | `game/both/colour/adventure/end_turn.png` |
| 3 | `common/both/colour/adventure/switch_level.png` |
| 4 | `game/both/colour/adventure/thieves_guild.png` |

### 30 · Adventure HUD: town marks and levels (2 × 2) — the town list, the minimap's level caption

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a mason's hammer laid diagonally over a squared building stone; 2 a small stone keep seen from the
front, a laurel wreath hanging on its gate; 3 a low hill under a small sun with short rays; 4 a cave arch in rock with three stalactites
hanging from its top, a small crystal inside
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/marks/town_can_build.png` |
| 2 | `game/both/alu/marks/town_fully_built.png` |
| 3 | `game/both/alu/marks/level_surface.png` |
| 4 | `game/both/alu/marks/level_underground.png` |

The town list shows `town_can_build` lit when the town can build today and dimmed (the game darkens it) when it built today;
`town_fully_built` replaces it when nothing is left to build. The level caption under the minimap shows the level's icon beside its
name.

### 30c · Adventure HUD: town marks and levels (2 × 2) — the town list, the minimap's level caption, coloured

The coloured twin of sheet 30 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 30 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a mason's hammer laid diagonally over a squared building stone; 2 a small stone keep
seen from the front, a laurel wreath hanging on its gate; 3 a low hill under a small sun with short rays; 4 a cave arch in rock with
three stalactites hanging from its top, a small crystal inside
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/marks/town_can_build.png` |
| 2 | `game/both/colour/marks/town_fully_built.png` |
| 3 | `game/both/colour/marks/level_surface.png` |
| 4 | `game/both/colour/marks/level_underground.png` |

### 32 · Adventure map: route end markers (2 × 3) — the marker at the end of a hero's route

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 two short swords crossed point up; 2 an open hand seen from the front, palm out in greeting; 3 an open
hand seen from above reaching down toward a single coin; 4 a small town gate seen from the front, an open arch between two towers; 5 two
gauntlets clasped in a handshake; 6 a second take of cell 3
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/marks/route_attack.png` |
| 2 | `game/both/alu/marks/route_visit.png` |
| 3 | `game/both/alu/marks/route_pick_up.png` |
| 4 | `game/both/alu/marks/route_enter_town.png` |
| 5 | `game/both/alu/marks/route_meet_hero.png` |

The marker at a route's end shows the icon of what the hero does there, as the adventure cursor decides it (`AdventureCursors`):
attack, visit, enter a town, meet an own hero; picking up (a resource, an artifact, a chest) gets its own. A plain move shows no icon,
only the bigger marker.

### 32c · Adventure map: route end markers (2 × 3) — the marker at the end of a hero's route, coloured

The coloured twin of sheet 32 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 32 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 two short swords crossed point up; 2 an open hand seen from the front, palm out in
greeting; 3 an open hand seen from above reaching down toward a single coin; 4 a small town gate seen from the front, an open arch
between two towers; 5 two gauntlets clasped in a handshake; 6 a second take of cell 3
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/marks/route_attack.png` |
| 2 | `game/both/colour/marks/route_visit.png` |
| 3 | `game/both/colour/marks/route_pick_up.png` |
| 4 | `game/both/colour/marks/route_enter_town.png` |
| 5 | `game/both/colour/marks/route_meet_hero.png` |

### 31 · Replay bar (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 two thick upright bars of equal height side by side; 2 a solid
triangle pointing right against one thick upright bar; 3 two solid triangles pointing right, the second touching the first; 4 a solid
triangle pointing right toward a small flag on a pole; 5 a gauntlet seen from the side gripping an upright pole; 6 a second take of cell
5
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/replay/pause.png` |
| 2 | `game/alu/replay/next_turn.png` |
| 3 | `game/alu/replay/next_day.png` |
| 4 | `game/alu/replay/skip_to_result.png` |
| 5 | `game/alu/replay/take_over.png` |

The replay bar's one Play/Pause toggle shows `pause` while playing and the play icon while paused; `take_over` is
"Play from here".

## Battle

### 17 · Battle: unit actions (2 × 3) — the battle bar, the cursor

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a sword striking down diagonally from the top right, a short motion arc behind the blade; 2 one arrow
in flight from left to right, rising slightly, three speed lines behind its feathers; 3 an open hand palm up under a small floating open
spell book, a four-rayed spark rising from the pages; 4 a raised round shield seen from the front, a small spark on its upper rim; 5 an
hourglass lying on its side, sand resting in both bulbs; 6 a curved war horn with a strap, three curved sound waves coming from its
mouth
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/battle/melee.png` |
| 2 | `game/both/alu/battle/shoot.png` |
| 3 | `game/both/alu/battle/cast.png` |
| 4 | `game/both/alu/battle/defend.png` |
| 5 | `game/both/alu/battle/hourglass.png` |
| 6 | `game/both/alu/battle/warcry.png` |

### 17c · Battle: unit actions (2 × 3) — the battle bar, the cursor, coloured

The coloured twin of sheet 17 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 17 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a sword striking down diagonally from the top right, a short motion arc behind the
blade; 2 one arrow in flight from left to right, rising slightly, three speed lines behind its feathers; 3 an open hand palm up under a
small floating open spell book, a four-rayed spark rising from the pages; 4 a raised round shield seen from the front, a small spark on
its upper rim; 5 an hourglass lying on its side, sand resting in both bulbs; 6 a curved war horn with a strap, three curved sound waves
coming from its mouth
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/battle/melee.png` |
| 2 | `game/both/colour/battle/shoot.png` |
| 3 | `game/both/colour/battle/cast.png` |
| 4 | `game/both/colour/battle/defend.png` |
| 5 | `game/both/colour/battle/hourglass.png` |
| 6 | `game/both/colour/battle/warcry.png` |

### 18 · Battle: commands (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a tattered flag on a broken spear shaft, leaning to the left; 2 a sword laid flat across two open,
upturned hands, offered forward; 3 two swords crossed in an X, a lightning bolt running down between them; 4 two swords crossed in an X,
a small cogwheel where they cross
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/battle/retreat.png` |
| 2 | `game/both/alu/battle/surrender.png` |
| 3 | `game/both/alu/battle/quick_combat.png` |
| 4 | `game/both/alu/battle/auto_combat.png` |

### 18c · Battle: commands (2 × 2), coloured

The coloured twin of sheet 18 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 18 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a tattered flag on a broken spear shaft, leaning to the left; 2 a sword laid flat
across two open, upturned hands, offered forward; 3 two swords crossed in an X, a lightning bolt running down between them; 4 two swords
crossed in an X, a small cogwheel where they cross
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/battle/retreat.png` |
| 2 | `game/both/colour/battle/surrender.png` |
| 3 | `game/both/colour/battle/quick_combat.png` |
| 4 | `game/both/colour/battle/auto_combat.png` |

### 34 · Battle: stack numbers (2 × 3) — the battle stack panel's numbers and its native-terrain mark

Beside the hero stats of sheets 2 and 8 (Attack, Defense, morale, luck), the numbers only a stack in battle shows. Damage (min–max)
is the crossed swords; Attack on sheet 2 is the double-headed axe.

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 two straight swords crossed in an X, points up, short cross-guards and round pommels; 2 a heart with
bevelled faces, a small plain cross engraved at its centre; 3 a horseshoe, open end up, three speed lines behind it on the left; 4 a
round pocket watch seen from the front, its single hand pointing up, a small lightning bolt across its face; 5 a quiver seen from the
front, three arrows standing in it, their fletchings up; 6 a rounded hill seen from the front, a lone pine tree on its top
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/stack/damage.png` |
| 2 | `game/both/alu/stack/health.png` |
| 3 | `game/both/alu/stack/speed.png` |
| 4 | `game/both/alu/stack/initiative.png` |
| 5 | `game/both/alu/stack/shots.png` |
| 6 | `game/both/alu/stack/native_terrain.png` |

### 34c · Battle: stack numbers (2 × 3) — the battle stack panel's numbers and its native-terrain mark, coloured

The coloured twin of sheet 34 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 34 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 two straight swords crossed in an X, points up, short cross-guards and round pommels; 2
a heart with bevelled faces, a small plain cross engraved at its centre; 3 a horseshoe, open end up, three speed lines behind it on the
left; 4 a round pocket watch seen from the front, its single hand pointing up, a small lightning bolt across its face; 5 a quiver seen
from the front, three arrows standing in it, their fletchings up; 6 a rounded hill seen from the front, a lone pine tree on its top
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/stack/damage.png` |
| 2 | `game/both/colour/stack/health.png` |
| 3 | `game/both/colour/stack/speed.png` |
| 4 | `game/both/colour/stack/initiative.png` |
| 5 | `game/both/colour/stack/shots.png` |
| 6 | `game/both/colour/stack/native_terrain.png` |

## Heroes

### 2 · Hero stats (2 × 3) — the hero screen's header, level-up

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a double-headed battle axe standing upright, two broad crescent blades back to back, a short haft with
a round pommel; 2 a heater shield seen from the front, a raised rim and a plain field; 3 a short magic wand pointing up to the right, a
four-rayed star at its tip; 4 an open book seen from the front, its pages fanned, a small rune on the left page; 5 one large drop, a
small four-rayed star inside it; 6 a five-pointed star with bevelled faces
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/hero/attack.png` |
| 2 | `game/both/alu/hero/defense.png` |
| 3 | `game/both/alu/hero/spell_power.png` |
| 4 | `game/both/alu/hero/knowledge.png` |
| 5 | `game/both/alu/hero/mana.png` |
| 6 | `game/both/alu/hero/experience.png` |

### 2c · Hero stats (2 × 3) — the hero screen's header, level-up, coloured

The coloured twin of sheet 2 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 2 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a double-headed battle axe standing upright, two broad crescent blades back to back, a
short haft with a round pommel; 2 a heater shield seen from the front, a raised rim and a plain field; 3 a short magic wand pointing up
to the right, a four-rayed star at its tip; 4 an open book seen from the front, its pages fanned, a small rune on the left page; 5 one
large drop, a small four-rayed star inside it; 6 a five-pointed star with bevelled faces
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/hero/attack.png` |
| 2 | `game/both/colour/hero/defense.png` |
| 3 | `game/both/colour/hero/spell_power.png` |
| 4 | `game/both/colour/hero/knowledge.png` |
| 5 | `game/both/colour/hero/mana.png` |
| 6 | `game/both/colour/hero/experience.png` |

### 8 · Hero condition (2 × 2) — the hero panel, creature windows

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a tall banner on a short pole, the cloth streaming to the right; 2 a four-leaf clover seen from above,
fine veins on the leaves; 3 a traveller's boot seen from the side, a small feathered wing at the heel; 4 a closed eye drawn as a curved
lid with lashes, a small crescent moon above it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/hero/morale.png` |
| 2 | `game/both/alu/hero/luck.png` |
| 3 | `game/both/alu/hero/movement.png` |
| 4 | `game/both/alu/hero/sleep.png` |

### 8c · Hero condition (2 × 2) — the hero panel, creature windows, coloured

The coloured twin of sheet 8 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 8 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object in its own natural materials and colours: forged steel, hammered and engraved brass or gold, carved wood, stone or
bone, leather, cloth, glass, with true material texture, small dents and wear. Two or three muted colours per icon plus a soft glow
where named, the glow lighting the surface around it naturally. Light from the top left, the shape set apart by value contrast and a
faint dark edge, no drawn outline. Simple, solid forms with the same weight and amount of detail on every icon, readable at 24 px. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The
icons, top row left to right, then bottom row: 1 a tall banner on a short pole, the cloth streaming to the right; 2 a four-leaf clover
seen from above, fine veins on the leaves; 3 a traveller's boot seen from the side, a small feathered wing at the heel; 4 a closed eye
drawn as a curved lid with lashes, a small crescent moon above it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/hero/morale.png` |
| 2 | `game/both/colour/hero/luck.png` |
| 3 | `game/both/colour/hero/movement.png` |
| 4 | `game/both/colour/hero/sleep.png` |

### 3 · Combat skills (2 × 3) — skill rows, level-up offers

The level (Basic … Master) is shown by the game with a frame, not in the icon.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED-MECH`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass) with fine surface detail
(scratches, dents, grime, patina, rust, frayed edges). Naturalistic light from the top left with soft shadows and subtle reflected
light, a full range of values from deep shadow to one small sharp highlight, muted natural colours with one accent colour per icon.
Each subject a clear silhouette set apart by value contrast, its edges made by light and shadow, not by drawn lines; three-quarter view
slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged
in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale
and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 two broadswords crossed in an X, blades
up, steel with red grips; a small spark where the blades cross; 2 a drawn longbow held upright, an arrow nocked and the string pulled
back in a clean V; dark wood, leather grip; both limbs the same length and curve (mirror-symmetric); 3 a round straw archery target
seen from the front, red and white rings, one arrow buried in the exact centre, its feathers toward the viewer; 4 a steel breastplate
on its own, seen from the front: rounded shoulder plates, leather straps, rivets, a few scratches; 5 a round shield seen from the
front; a violet lightning bolt strikes it from the upper right and shatters into violet sparks on its face; 6 a commander's closed
helmet in three-quarter view, gold trim on the brow, a tall red horsehair plume
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/offense.melee.png` |
| 2 | `game/colour/skills/offense.archery.png` |
| 3 | `game/colour/skills/offense.marksmanship.png` |
| 4 | `game/colour/skills/defense.armor.png` |
| 5 | `game/colour/skills/defense.resistance.png` |
| 6 | `game/colour/skills/defense.leadership.png` |

### 4 · Kingdom skills (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass) with fine surface detail
(scratches, dents, grime, patina, rust, frayed edges). Naturalistic light from the top left with soft shadows and subtle reflected
light, a full range of values from deep shadow to one small sharp highlight, muted natural colours with one accent colour per icon.
Each subject a clear silhouette set apart by value contrast, its edges made by light and shadow, not by drawn lines; three-quarter view
slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged
in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale
and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 an iron-bound wooden chest, lid open,
heaped with gold coins that spill over its front edge; 2 a miner's pickaxe leaning on a small heap of dark ore with two pink crystals
in it; 3 an iron ring with three large old keys, lying across a rolled scroll sealed with red wax; 4 a dirt path winding from the
bottom of the cell between two small green hills into the distance, a tiny wooden signpost at its side; 5 a pair of packed leather
saddlebags joined by a broad strap, a rolled blanket tied on top; 6 a brass spyglass, extended in three sections, lying diagonally;
leather-wrapped grip, a glint on the lens
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/estates.treasury.png` |
| 2 | `game/colour/skills/estates.prospecting.png` |
| 3 | `game/colour/skills/estates.stewardship.png` |
| 4 | `game/colour/skills/pathfinding.pathfinding.png` |
| 5 | `game/colour/skills/pathfinding.logistics.png` |
| 6 | `game/colour/skills/pathfinding.scouting.png` |

### 5 · Battlecraft skills (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass) with fine surface detail
(scratches, dents, grime, patina, rust, frayed edges). Naturalistic light from the top left with soft shadows and subtle reflected
light, a full range of values from deep shadow to one small sharp highlight, muted natural colours with one accent colour per icon.
Each subject a clear silhouette set apart by value contrast, its edges made by light and shadow, not by drawn lines; three-quarter view
slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged
in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale
and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a small parchment battle map seen from
above at an angle, three tiny banner pins (red, blue, gold) stuck in it, a curved ink arrow between them; 2 an open eye drawn front-on:
sharp black pupil, gold iris, short pale rays around it; 3 a round war drum with a pale leather head and zig-zag rope cords on its
side, two drumsticks crossed above it; 4 a clenched fist seen from the front, wrapped in strips of red cloth, small drops of red light
around it; 5 the head of a tusked orc warrior seen exactly from the side, mouth wide open in a shout, three curved sound waves in front
of the mouth; 6 a wooden mage staff snapped in two in the middle, splinters and a fizzling blue spark at the break
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/tactics.tactics.png` |
| 2 | `game/colour/skills/tactics.alert.png` |
| 3 | `game/colour/skills/tactics.wartempo.png` |
| 4 | `game/colour/skills/rage.first.png` (Blood Rage) |
| 5 | `game/colour/skills/rage.second.png` (Warcry) |
| 6 | `game/colour/skills/rage.third.png` (Interference) |

### 6 · War-machine skills (2 × 2)

These show what the skill does, not the machine (the machines have their own sheet).

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass) with fine surface detail
(scratches, dents, grime, patina, rust, frayed edges). Naturalistic light from the top left with soft shadows and subtle reflected
light, a full range of values from deep shadow to one small sharp highlight, muted natural colours with one accent colour per icon.
Each subject a clear silhouette set apart by value contrast, its edges made by light and shadow, not by drawn lines; three-quarter view
slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged
in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale
and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a round stone boulder smashing into a
block of grey masonry wall: cracks spreading from the hit, stone chips flying; 2 a rolled linen bandage, a small clay jar of salve with
a wooden lid, and a sprig of green herb, grouped together; 3 a full leather quiver standing upright, packed with arrows and crossbow
bolts, their feathers fanned at the top; 4 a second take of cell 1
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/machines.ballistics.png` |
| 2 | `game/colour/skills/machines.healing.png` |
| 3 | `game/colour/skills/machines.ammo.png` |
| 4 | spare |

### 7 · War machines (2 × 2) — the hero's army row, the blacksmith

Image models draw machines badly (wheels at odd angles, uneven bow arms). This sheet follows the **rules for mechanical subjects** below;
generate it on its own and expect to roll it several times.

**Prompt** · 1024 × 1024 · negative `NEG-ALU-MECH`, plus `flat side view, pure side profile, top-down view, seen from directly
above, orthographic, blueprint, technical drawing, diagram`

```text
Game UI icon sheet of small aluminium objects in a realistic painterly dark-fantasy style: each icon one simple object made as a real
cast and machined aluminium object, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine
scratches, small dents and worn edges catching the light, gently bevelled edges and a little engraved detail, true proportions and
believable construction. Pale aluminium palette: light silvery grey faces with a soft matte sheen, near-white on the bevels and raised
edges, soft cool grey only in the recesses and engraved lines; reflections soft and diffuse, low contrast, the metal reads pale and
light overall, never dark, never mirror-bright. One metal only, cool neutral greys, no other colour, no glow. Light from the top left, a
thick near-black outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast
shadow, no background. Three-quarter view slightly from above unless a cell says otherwise; each subject a clear, compact silhouette
that reads at 24 px. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a heavy siege crossbow on a low four-legged trestle,
aimed to the upper right: a long stock running diagonally across the cell, the bow across its front end as one wide arc,
mirror-symmetric, both arms the same length and curve, the string a straight line from tip to tip pulled back into a V to the trigger,
one thick bolt lying along the stock; bands round the stock; the timber shows its grain in the aluminium; no wheels; 2 a catapult facing
to the right: a low rectangular frame on four solid plank wheels with rims; the two near wheels fully in view, upright ellipses of
exactly the same shape, both square to one straight axle; the two far wheels partly hidden behind the frame, the same ellipses; one
throwing arm angled up at 45° with a cup holding a round stone, a crossbar where the arm stops; the timber shows its grain in the
aluminium; 3 a small field tent, its flap tied open, a pole at the front with a flame-shaped pennant (no cross: it is a protected
emblem); 4 a two-wheeled handcart, its two long handles reaching toward the viewer at the lower left: two solid plank wheels with rims
on one straight axle under the box, the near wheel a full upright ellipse, the far wheel the same ellipse partly hidden behind the box;
the box full of bundled arrows standing upright
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/machines/ballista.png` |
| 2 | `game/both/alu/machines/catapult.png` |
| 3 | `game/both/alu/machines/healing_tent.png` |
| 4 | `game/both/alu/machines/ammo_cart.png` |

**Rules for mechanical subjects** (machines, bows, scales, carts):

- **Show machines with depth, and pin the perspective**: a wheeled machine or a siege engine in a three-quarter view from the front left
  and about 30° above (a flat side profile or a view from straight above reads as a diagram, not an object), and describe the wheels in
  that view: "upright ellipses of exactly the same shape, square to one straight axle". A hand-held bow or scales may stay straight front.
- **Say the counts and shapes**: "one visible wheel, a perfect circle, six spokes", "two wheels", "one throwing arm".
- **Say the symmetry**: "mirror-symmetric, both arms the same length and curve, the string straight from tip to tip".
- **Fewer parts**: no ropes, winches, gears or crew unless the subject needs them; solid plank wheels are safer than spoked ones.
- **Use the mechanical negative**: `NEG-ALU-MECH` on an aluminium sheet, `NEG-PAINTED-MECH` on a coloured one (the Prompt lines of
  sheets 3, 7, 7c and 33 name them; use one for any new sheet with a wheel, a bow or scales).
- **If it still fails**: generate the one icon alone (1 × 1 at 1024 px); or sketch it (a few boxes and cylinders in Blender or Godot, a
  screenshot from the same three-quarter camera is enough) and give it to the model as the image input at medium strength; or fix the
  wheel by hand with an ellipse.

### 7c · War machines (2 × 2) — the hero's army row, the blacksmith, coloured

The coloured twin of sheet 7 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 7 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED-MECH`, plus `flat side view, pure side profile, top-down view, seen from directly
above, orthographic, blueprint, technical drawing, diagram`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a
heavy siege crossbow on a low four-legged trestle, aimed to the upper right: a long stock running diagonally across the cell, the bow
across its front end as one wide arc, mirror-symmetric, both arms the same length and curve, the string a straight line from tip to tip
pulled back into a V to the trigger, one thick bolt lying along the stock; bands round the stock; oak timber with its grain, dark iron
bands and bolts; no wheels; 2 a catapult facing to the right: a low rectangular frame on four solid plank wheels with rims; the two near
wheels fully in view, upright ellipses of exactly the same shape, both square to one straight axle; the two far wheels partly hidden
behind the frame, the same ellipses; one throwing arm angled up at 45° with a cup holding a round stone, a crossbar where the arm stops;
oak timber with its grain, dark iron bands and bolts; 3 a small field tent, its flap tied open, a pole at the front with a flame-shaped
pennant (no cross: it is a protected emblem); 4 a two-wheeled handcart, its two long handles reaching toward the viewer at the lower
left: two solid plank wheels with rims on one straight axle under the box, the near wheel a full upright ellipse, the far wheel the same
ellipse partly hidden behind the box; the box full of bundled arrows standing upright
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/machines/ballista.png` |
| 2 | `game/both/colour/machines/catapult.png` |
| 3 | `game/both/colour/machines/healing_tent.png` |
| 4 | `game/both/colour/machines/ammo_cart.png` |

## Magic schools

### 9–14 · Magic schools (2 × 2 each, one sheet per school)

Every school sheet has the same four cells; only the emblem changes.

#### 9 · Light (`haven`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a radiant
sun disc of white gold with twelve straight rays of alternating length, a pale warm inner glow, alone and large; 2 a radiant sun disc
of white gold with twelve straight rays of alternating length, a pale warm inner glow, glowing above an open spell book with worn
leather covers, its pages tinted in the school's colour; 3 a radiant sun disc of white gold with twelve straight rays of alternating
length, a pale warm inner glow, smaller, inside a thin ring of small runes in the school's colour; 4 a radiant sun disc of white gold
with twelve straight rays of alternating length, a pale warm inner glow, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.haven.png` |
| 2 | `game/colour/schools/magic.haven.spells.png` |
| 3 | `game/colour/schools/magic.haven.attunement.png` |
| 4 | `game/colour/schools/magic.haven.mastery.png` |

#### 10 · Nature (`sylvan`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a single
green leaf with pale veins, a thin vine curling into a spiral around its stem, one small bud, alone and large; 2 a single green leaf
with pale veins, a thin vine curling into a spiral around its stem, one small bud, glowing above an open spell book with worn leather
covers, its pages tinted in the school's colour; 3 a single green leaf with pale veins, a thin vine curling into a spiral around its
stem, one small bud, smaller, inside a thin ring of small runes in the school's colour; 4 a single green leaf with pale veins, a thin
vine curling into a spiral around its stem, one small bud, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.sylvan.png` |
| 2 | `game/colour/schools/magic.sylvan.spells.png` |
| 3 | `game/colour/schools/magic.sylvan.attunement.png` |
| 4 | `game/colour/schools/magic.sylvan.mastery.png` |

#### 11 · Arcana (`academy`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 an
eight-pointed star drawn in thin lines of pale-blue light over a faint circle, a bright point at its centre, alone and large; 2 an
eight-pointed star drawn in thin lines of pale-blue light over a faint circle, a bright point at its centre, glowing above an open
spell book with worn leather covers, its pages tinted in the school's colour; 3 an eight-pointed star drawn in thin lines of pale-blue
light over a faint circle, a bright point at its centre, smaller, inside a thin ring of small runes in the school's colour; 4 an
eight-pointed star drawn in thin lines of pale-blue light over a faint circle, a bright point at its centre, smaller, above a small
three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.academy.png` |
| 2 | `game/colour/schools/magic.academy.spells.png` |
| 3 | `game/colour/schools/magic.academy.attunement.png` |
| 4 | `game/colour/schools/magic.academy.mastery.png` |

#### 12 · Death (`necropolis`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a pale
bone skull seen from the front over an upturned crescent, cold green glow in the eye sockets, alone and large; 2 a pale bone skull seen
from the front over an upturned crescent, cold green glow in the eye sockets, glowing above an open spell book with worn leather
covers, its pages tinted in the school's colour; 3 a pale bone skull seen from the front over an upturned crescent, cold green glow in
the eye sockets, smaller, inside a thin ring of small runes in the school's colour; 4 a pale bone skull seen from the front over an
upturned crescent, cold green glow in the eye sockets, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.necropolis.png` |
| 2 | `game/colour/schools/magic.necropolis.spells.png` |
| 3 | `game/colour/schools/magic.necropolis.attunement.png` |
| 4 | `game/colour/schools/magic.necropolis.mastery.png` |

#### 13 · Chaos (`inferno`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a twisting
ember-red flame with a black core and orange edges, a few sparks flying off it, alone and large; 2 a twisting ember-red flame with a
black core and orange edges, a few sparks flying off it, glowing above an open spell book with worn leather covers, its pages tinted in
the school's colour; 3 a twisting ember-red flame with a black core and orange edges, a few sparks flying off it, smaller, inside a
thin ring of small runes in the school's colour; 4 a twisting ember-red flame with a black core and orange edges, a few sparks flying
off it, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.inferno.png` |
| 2 | `game/colour/schools/magic.inferno.spells.png` |
| 3 | `game/colour/schools/magic.inferno.attunement.png` |
| 4 | `game/colour/schools/magic.inferno.mastery.png` |

#### 14 · Shadow (`dungeon`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the
top left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10
% empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a violet
crescent moon half covered by curling black smoke, a faint violet rim light, alone and large; 2 a violet crescent moon half covered by
curling black smoke, a faint violet rim light, glowing above an open spell book with worn leather covers, its pages tinted in the
school's colour; 3 a violet crescent moon half covered by curling black smoke, a faint violet rim light, smaller, inside a thin ring of
small runes in the school's colour; 4 a violet crescent moon half covered by curling black smoke, a faint violet rim light, smaller,
above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.dungeon.png` |
| 2 | `game/colour/schools/magic.dungeon.spells.png` |
| 3 | `game/colour/schools/magic.dungeon.attunement.png` |
| 4 | `game/colour/schools/magic.dungeon.mastery.png` |

## Resources

### 1 · Resources (2 × 3) — the resource bar, trade and cost lists

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass) with fine surface detail
(scratches, dents, grime, patina, rust, frayed edges). Naturalistic light from the top left with soft shadows and subtle reflected
light, a full range of values from deep shadow to one small sharp highlight, muted natural colours with one accent colour per icon.
Each subject a clear silhouette set apart by value contrast, its edges made by light and shadow, not by drawn lines; three-quarter view
slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged
in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale
and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a small heap of thick, worn gold coins
stamped with a sun, one coin standing upright in front; warm yellow metal, brown shadows, one bright glint; 2 three thick cut logs
stacked as a pyramid (two below, one on top), tied with a coarse rope; dark bark, pale end grain with rings facing the viewer; 3 a
fist-sized lump of dark grey iron ore with rust-brown streaks and metallic flecks, two small broken pieces beside it; 4 a cluster of
three pale rose-red crystals (one tall, two short) growing from a grey rock base; sharp facets, faint inner glow; 5 a round-bellied
glass flask with a short neck and a cork stopper, half full of liquid silver that mirrors the light, one silver droplet beside it; 6 a
small pile of rough, powdery bright-yellow sulfur crystals, one thin curl of pale yellow smoke rising from it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/resources/gold.png` |
| 2 | `common/colour/resources/lumber.png` |
| 3 | `common/colour/resources/ore.png` |
| 4 | `common/colour/resources/crystal.png` |
| 5 | `common/colour/resources/mercury.png` |
| 6 | `common/colour/resources/sulfur.png` |

## Buttons

The plain tier's symbols: tier B's aluminium, only simpler; the theme tints them for hover, pressed and disabled.

### 19 · Confirm (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a tick mark, the short stroke and the long stroke the same
thickness; 2 a circle with one diagonal stroke from top left to bottom right; 3 an X of two short, equal strokes; 4 a small open scroll,
rolled at both ends
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/confirm.png` |
| 2 | `editor/commands/ban.png` |
| 3 | `common/alu/buttons/close.png` |
| 4 | `game/alu/buttons/info.png` |

### 20 · Navigation (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a thick arrow pointing left: a short shaft and a wide triangular
head; 2 the same arrow pointing right; 3 the same arrow pointing up; 4 the same arrow pointing down
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/buttons/arrow_left.png` |
| 2 | `common/alu/buttons/arrow_right.png` |
| 3 | `editor/commands/arrow_up.png` |
| 4 | `editor/commands/arrow_down.png` |

### 21 · Editing (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a plus sign with equal arms; 2 a minus sign, as long as the plus
sign's arms; 3 a thick arrow curving up and back to the left, like a hook; 4 the same arrow mirrored, curving to the right; 5 a
magnifying glass with a round lens and a short handle to the lower right, a plus sign in the lens; 6 the same magnifying glass with a
minus sign in the lens
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/plus.png` |
| 2 | `common/alu/buttons/minus.png` |
| 3 | `common/alu/buttons/undo.png` |
| 4 | `editor/commands/redo.png` |
| 5 | `game/alu/buttons/zoom_in.png` |
| 6 | `game/alu/buttons/zoom_out.png` |

### 22 · System (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a closed book seen from the front with a ribbon bookmark hanging
below it; 2 an open book seen from the front, pages fanned; 3 a cogwheel with eight square teeth and a round hole in the middle; 4 a
closed padlock, the shackle down in the body; 5 the same padlock open, the shackle raised and turned aside; 6 a second take of
cell 3
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/save.png` |
| 2 | `common/alu/buttons/load.png` |
| 3 | `common/alu/buttons/settings.png` |
| 4 | `game/alu/buttons/lock.png` |
| 5 | `game/alu/buttons/unlock.png` |

## Hero and exchange screens

The buttons of the hero screen, the exchange screen and the action strip of the [hero screen plan](../../papers/hero-screen-plan.md)
(step 6): tier C's plain symbols, so they match sheets 19–22 and the theme tints them. Generated and cut into `textures/ui/icons/` under
the game's names (`split_one.png`; see `icons/CREDITS.md`). The plan's other buttons use icons
that exist: give right and left the arrows (sheet 20), revert the undo (sheet 21), filter and the backpack's pages the editor's.

### 35 · Army: arranging stacks (2 × 3) — the action strip of the town, hero and exchange screens

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: (every counter below is a flat round disc seen slightly from the
front, so a pile of them reads as a stack of coins without any marking) 1 a pile of four counters cut in two: the lower two stay, the
upper two lifted off and set down to the right, a clear gap between the two piles; 2 a pile of three counters on the left and one single
counter standing apart on the right; 3 three short piles of two counters each, side by side, all the same height; 4 four single counters
in a row, evenly spaced; 5 one tall pile of four counters in the middle and a short thick arrowhead on each side of it, both pointing in
at the pile; 6 a second take of cell 5
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/split.png` |
| 2 | `game/alu/army/split_one.png` |
| 3 | `game/alu/army/spread.png` |
| 4 | `game/alu/army/singles.png` |
| 5 | `game/alu/army/gather.png` |

The strip's buttons that rearrange one army (hero-screen-plan.md, Army shortcuts): Split, One, Spread, Singles and Gather. The counters
stand for a creature stack on sheets 35 and 36, so the buttons read as one family.

### 36 · Army: between armies, and dismissing (2 × 3) — the action strip, the exchange screen's spine, the hero screen's title row

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: (every counter below is a flat round disc seen slightly from the
front, so a pile of them reads as a stack of coins without any marking) 1 one counter on the left and a thick arrow to its right
pointing right, a short shaft and a wide triangular head; 2 a pile of three counters on the left and two thick chevrons to its right,
one close behind the other, pointing right; 3 three short piles of two counters side by side, and under them one long thick arrow
pointing right across their whole width; 4 two thick arrows, one above the other: the upper pointing right, the lower pointing left; 5 a
pile of three counters crossed by one thick straight stroke from top left to bottom right; 6 a plain closed great helm seen from the
front, one narrow eye slit, crossed by the same thick stroke from top left to bottom right
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/send.png` |
| 2 | `game/alu/army/send_all.png` |
| 3 | `game/alu/army/give_all.png` |
| 4 | `game/alu/army/swap.png` |
| 5 | `game/alu/army/dismiss.png` |
| 6 | `game/alu/army/dismiss_hero.png` |

Send (the stack) and Send all of this kind go to the other army; Give the whole army and Swap the armies are the exchange screen's
spine; Dismiss removes the picked stack (the strip's, the Delete key), Dismiss hero the shown hero (the title row, ADR-407). Both
dismissals share sheet 19's cancel stroke, so the player sees that something is let go.

### 37 · Hero: artifacts and level-ups (2 × 3) — the hero and exchange screens

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 three thick horizontal bars stacked with even gaps, the top one
longest and each one below it shorter, all aligned on the left, a short thick arrow pointing down at their right; 2 a plain breastplate
seen from the front and a thick arrow at its lower right pointing down and out to the right, away from it; 3 a round medallion made of
two halves meeting at a straight vertical seam, a short thick arrowhead on each outer side pointing in at the seam; 4 the same two
halves pulled apart, a clear gap between them, a short thick arrowhead on each outer side pointing outward; 5 a five-pointed star with a
thick chevron above it pointing up; 6 a second take of cell 3
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/sort.png` |
| 2 | `game/alu/army/take_off_all.png` |
| 3 | `game/alu/army/join.png` |
| 4 | `game/alu/army/take_apart.png` |
| 5 | `game/alu/army/level_up_open.png` |

Sort orders the backpack; Take off all moves every worn artifact to the backpack; Join assembles a relic from its pieces and Take apart
splits it again (ADR-414); Open shows a waiting level-up's choice. Sort's bars of falling length stay apart from the menu's three equal
bars (sheet 33).

## New game

### 29 · Difficulty (2 × 3) — the new-game screen's difficulty row, the victory screen, the leaderboard (ADR-225)

Five chess pieces, from humble to grand, so the row reads as a climb at a glance: **aluminium from rough and matte to bright and finely finished**, each piece
standing upright on its own round base, **the same height and lighting** in every cell, three-quarter view facing left, each finer than
the last.
Generate the five on one sheet so they match.

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of small aluminium objects in a realistic painterly dark-fantasy style: each icon one simple object made as a real
cast and machined aluminium object, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine
scratches, small dents and worn edges catching the light, gently bevelled edges and a little engraved detail, true proportions and
believable construction. Pale aluminium palette: light silvery grey faces with a soft matte sheen, near-white on the bevels and raised
edges, soft cool grey only in the recesses and engraved lines; reflections soft and diffuse, low contrast, the metal reads pale and
light overall, never dark, never mirror-bright. One metal only, cool neutral greys, no other colour, no glow. Light from the top left, a
thick near-black outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast
shadow, no background. Three-quarter view slightly from above unless a cell says otherwise; each subject a clear, compact silhouette
that reads at 24 px. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a pawn of rough bead-blasted aluminium, a few nicks in
the base; 2 a knight of brushed aluminium, a horse's head with a carved mane; 3 a bishop of satin aluminium, a thin engraved band round
its waist; 4 a rook of fine satin aluminium, its battlements and the ring at its base finely engraved; 5 a queen of the brightest satin
aluminium, a crown set with one clear faceted gem, engraved rings at the waist and base; 6 a second take of the queen
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/difficulty/difficulty_easy.png` |
| 2 | `game/both/alu/difficulty/difficulty_normal.png` |
| 3 | `game/both/alu/difficulty/difficulty_hard.png` |
| 4 | `game/both/alu/difficulty/difficulty_expert.png` |
| 5 | `game/both/alu/difficulty/difficulty_master.png` |
| 6 | spare |

### 29c · Difficulty (2 × 3) — the new-game screen's difficulty row, the victory screen, the leaderboard (ADR-225), coloured

The coloured twin of sheet 29 (ADR-421): the same cells in the same order, each subject with the same shape, pose and outline as its
aluminium take, painted in colour. Generate it after sheet 29 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a
pawn of plain rough-hewn pale wood, a few nicks in the base; 2 a knight of polished walnut, a horse's head with a carved mane; 3 a
bishop of dark-stained oak, a thin inlaid brass band round its waist; 4 a rook of black ebony, its battlements and the ring at its base
finely carved and edged with brass; 5 a queen of black ebony and gold, a gold crown set with one clear faceted red gem, gold rings at
the waist and base; 6 a second take of the queen
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/difficulty/difficulty_easy.png` |
| 2 | `game/both/colour/difficulty/difficulty_normal.png` |
| 3 | `game/both/colour/difficulty/difficulty_hard.png` |
| 4 | `game/both/colour/difficulty/difficulty_expert.png` |
| 5 | `game/both/colour/difficulty/difficulty_master.png` |
| 6 | spare |

## Heraldry

Every town type and every group has a **crest** and a **charge**, one design in two forms:

- **Crest** (`crest_<id>.png`): the charge on a shield in the faction's own colours, painted. For the UI: the town screen, the
  new-game screen, the kingdom overview, information windows, loading and result screens.
- **Charge** (`charge_<id>.png`): the same figure alone, as a flat white shape on a transparent background, used as a mask (its
  alpha). The game paints it on cloth and
  panels in any colour: town banners and hero flags in the **player colour** (the banner meshes are light grey for this, see
  [town-model-prompts.md](town-model-prompts.md)), small markers on the map and the minimap. It must read at **24 px**: one silhouette, no
  inner detail thinner than 8 % of the cell, no lettering.

Generate the crests first, then the charges, whose prompts use the same figures, so both keep one design. The figures come from the lore
and the town models: each repeats its town's landmark. The charge sheets are cut as the other sheets; the game uses the alpha as the mask
and paints the white in the colour it needs.

### Figures

Why each id has its figure (the figure and the crest colours are written into the crest and charge prompts below):

| Id | Why |
|---|---|
| `haven` | the last lit cities, the sun-brazier that "feeds the light" |
| `sylvan` | the old forest dying from the root |
| `academy` | the mages who study, and may want to control, the Wheel |
| `necropolis` | the Wheel cannot be stopped, only ruled |
| `inferno` | every war is harvest |
| `dungeon` | the lightless ones waiting to inherit |
| `stronghold` | the war camp under the beast skull; nothing worth burning |
| `swamp-bestiary` | the beast cults of the mire, the hydra |
| `conflux` | the wardens of the Wheel's mechanism |
| `dragon-utopia` | the dragons who remember the world before the Wheel |
| `group_dawn-covenant` | stop the Wheel; three towns |
| `group_ashen-court` | hasten the turning |
| `group_unbound` | bound to neither side |
| `group_firstborn` | the Wheel's keepers |

### 23 · Crests: Dawn Covenant and Ashen Court (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto,
no text. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a crest
with a sun with straight rays held inside an iron cage of four curved bars, in white field / gold sun, black cage; 2 a crest with a
tree whose crown is leafy on one side and bare branches on the other, its roots forming a circle below, in deep green field / silver
tree; 3 a crest with three nested rings at different tilts (an orrery) around a small eight-pointed star, in sky-blue field / bronze
rings, white star; 4 a crest with a skeletal hand gripping the rim of a spoked wheel, in ash-grey field / bone hand, black wheel, a
cold-green glint; 5 a crest with a curved harvest sickle whose blade is a flame, in black field / ember-red flame-blade, dark iron
handle; 6 a crest with a spider with eight legs whose body is a cut gem, in dark-violet field / black spider, violet gem
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_haven.png` |
| 2 | `common/colour/crests/crest_sylvan.png` |
| 3 | `common/colour/crests/crest_academy.png` |
| 4 | `common/colour/crests/crest_necropolis.png` |
| 5 | `common/colour/crests/crest_inferno.png` |
| 6 | `common/colour/crests/crest_dungeon.png` |

### 24 · Crests: Unbound and Firstborn (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto,
no text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a crest
with a horned beast skull, horns sweeping up and out, in red-ochre field (like painted hide) / bone skull; 2 a crest with a coiled
serpent with three heads rising from the coil, in moss-green field / dull-gold serpent; 3 a crest with a cogged wheel split into four
quarters by a cross, in stone-grey field / old-bronze wheel, each quarter tinted faintly (ice blue, ember, pale air, moss); 4 a crest
with a dragon coiled around a rayed sun, wings closed, in dark-bronze field / gold dragon, white sun
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_stronghold.png` |
| 2 | `common/colour/crests/crest_swamp-bestiary.png` |
| 3 | `common/colour/crests/crest_conflux.png` |
| 4 | `common/colour/crests/crest_dragon-utopia.png` |

### 25 · Crests: the four groups (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto,
no text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames,
no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row left to right, then bottom row: 1 a crest
with a sun rising half above a straight horizon line, three long rays, in sunrise-gold field / white sun; 2 a crest with a spoked wheel
wreathed in flame, in ash-grey field / ember-red burning wheel; 3 a crest with a broken chain: two links pulled apart, the loose ends
hanging, in raw-leather brown field / iron chain; 4 a crest with a whole spoked wheel of stone, complete and unbroken, in stone field /
old-bronze wheel
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_group_dawn-covenant.png` |
| 2 | `common/colour/crests/crest_group_ashen-court.png` |
| 3 | `common/colour/crests/crest_group_unbound.png` |
| 4 | `common/colour/crests/crest_group_firstborn.png` |

### 26 · Charges: Dawn Covenant and Ashen Court (2 × 3)

**Prompt** · 1536 × 1024 · negative `NEG-PLAIN`

```text
Heraldic charge sheet, each figure a single flat pure-white silhouette, no shading, no gradient, no outline, no shield, bold and simple
like a stencil, readable at 24 pixels, every figure filling about 75 % of its cell. 6 separate icons arranged in a grid of 3 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a sun with straight rays held inside an iron cage of four curved
bars; 2 a tree whose crown is leafy on one side and bare branches on the other, its roots forming a circle below; 3 three nested rings
at different tilts (an orrery) around a small eight-pointed star; 4 a skeletal hand gripping the rim of a spoked wheel; 5 a curved
harvest sickle whose blade is a flame; 6 a spider with eight legs whose body is a cut gem
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/charges/charge_haven.png` |
| 2 | `game/both/colour/charges/charge_sylvan.png` |
| 3 | `game/both/colour/charges/charge_academy.png` |
| 4 | `game/both/colour/charges/charge_necropolis.png` |
| 5 | `game/both/colour/charges/charge_inferno.png` |
| 6 | `game/both/colour/charges/charge_dungeon.png` |

### 26a · Charges: Dawn Covenant and Ashen Court (2 × 3), aluminium

The aluminium twin of sheet 26 (ADR-421): the same figures in the same order and outline, cast in aluminium instead of flat white.
Generate it after sheet 26 and lay the two side by side before cutting.

**Prompt** · 1536 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 6 separate icons arranged in a grid of 3 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a sun with straight rays held inside an iron cage of four curved bars; 2 a tree whose crown is leafy
on one side and bare branches on the other, its roots forming a circle below; 3 three nested rings at different tilts (an orrery) around
a small eight-pointed star; 4 a skeletal hand gripping the rim of a spoked wheel; 5 a curved harvest sickle whose blade is a flame; 6 a
spider with eight legs whose body is a cut gem
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/charges/charge_haven.png` |
| 2 | `game/both/alu/charges/charge_sylvan.png` |
| 3 | `game/both/alu/charges/charge_academy.png` |
| 4 | `game/both/alu/charges/charge_necropolis.png` |
| 5 | `game/both/alu/charges/charge_inferno.png` |
| 6 | `game/both/alu/charges/charge_dungeon.png` |

### 27 · Charges: Unbound and Firstborn (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-PLAIN`

```text
Heraldic charge sheet, each figure a single flat pure-white silhouette, no shading, no gradient, no outline, no shield, bold and simple
like a stencil, readable at 24 pixels, every figure filling about 75 % of its cell. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a horned beast skull, horns sweeping up and out; 2 a coiled
serpent with three heads rising from the coil; 3 a cogged wheel split into four quarters by a cross; 4 a dragon coiled around a rayed
sun, wings closed
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/charges/charge_stronghold.png` |
| 2 | `game/both/colour/charges/charge_swamp-bestiary.png` |
| 3 | `game/both/colour/charges/charge_conflux.png` |
| 4 | `game/both/colour/charges/charge_dragon-utopia.png` |

### 27a · Charges: Unbound and Firstborn (2 × 2), aluminium

The aluminium twin of sheet 27 (ADR-421): the same figures in the same order and outline, cast in aluminium instead of flat white.
Generate it after sheet 27 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a horned beast skull, horns sweeping up and out; 2 a coiled serpent with three heads rising from the
coil; 3 a cogged wheel split into four quarters by a cross; 4 a dragon coiled around a rayed sun, wings closed
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/charges/charge_stronghold.png` |
| 2 | `game/both/alu/charges/charge_swamp-bestiary.png` |
| 3 | `game/both/alu/charges/charge_conflux.png` |
| 4 | `game/both/alu/charges/charge_dragon-utopia.png` |

### 28 · Charges: the four groups (2 × 2)

**Prompt** · 1024 × 1024 · negative `NEG-PLAIN`

```text
Heraldic charge sheet, each figure a single flat pure-white silhouette, no shading, no gradient, no outline, no shield, bold and simple
like a stencil, readable at 24 pixels, every figure filling about 75 % of its cell. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. The icons, top row left to right, then bottom row: 1 a sun rising half above a straight horizon line, three long rays;
2 a spoked wheel wreathed in flame; 3 a broken chain: two links pulled apart, the loose ends hanging; 4 a whole spoked wheel of stone,
complete and unbroken
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/colour/charges/charge_group_dawn-covenant.png` |
| 2 | `game/both/colour/charges/charge_group_ashen-court.png` |
| 3 | `game/both/colour/charges/charge_group_unbound.png` |
| 4 | `game/both/colour/charges/charge_group_firstborn.png` |

### 28a · Charges: the four groups (2 × 2), aluminium

The aluminium twin of sheet 28 (ADR-421): the same figures in the same order and outline, cast in aluminium instead of flat white.
Generate it after sheet 28 and lay the two side by side before cutting.

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI icon sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each icon one bold symbol seen flat from the front,
a solid shape cast in aluminium, light satin metal with a fine grainy bead-blasted surface texture, faint brushed lines, fine scratches,
small dents and worn edges catching the light, a soft bevel and a few fine engraved lines for detail. Pale aluminium palette: light
silvery grey faces with a soft matte sheen, near-white on the bevels and raised edges, soft cool grey only in the recesses and engraved
lines; reflections soft and diffuse, low contrast, the metal reads pale and light overall, never dark, never mirror-bright. One metal
only, cool neutral greys, no other colour, no glow unless a cell names a soft white one. Light from the top left, a thick near-black
outline around each subject and a thin white edge just inside it so it reads on dark and on light ground, no cast shadow, no background.
Simple, solid forms with the same weight and amount of detail on every icon, no thin lines, readable at 24 px. Not a photograph, not a
plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own
equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another
cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. The icons, top row
left to right, then bottom row: 1 a sun rising half above a straight horizon line, three long rays; 2 a spoked wheel wreathed in flame;
3 a broken chain: two links pulled apart, the loose ends hanging; 4 a whole spoked wheel of stone, complete and unbroken
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/both/alu/charges/charge_group_dawn-covenant.png` |
| 2 | `game/both/alu/charges/charge_group_ashen-court.png` |
| 3 | `game/both/alu/charges/charge_group_unbound.png` |
| 4 | `game/both/alu/charges/charge_group_firstborn.png` |

## After generating

1. Look at each sheet's icons side by side at 32 px: one clear shape each, the same scale and light across the sheet.
2. Look for the wrong finish: on an aluminium sheet any gold, bronze or coloured glow or a grimy surface; on a coloured one a flat or
   cartoon look (thick outlines, flat fills, bubbly shapes, plastic shine) or oversaturated colour. Regenerate such a sheet (with its negative where the model takes one) rather than
   fixing it by hand; a slight warm cast may be taken out by desaturating.
3. Put icons of different sheets side by side on a near-black panel: the same metal, brightness and stroke weight; and each twin beside
   its sheet: the same subject and outline cell by cell.
4. Check mechanical subjects for wheels of different shapes or tilted off their axle, flat side or top-down views, and uneven bow arms; regenerate rather than fix by hand where possible.
5. Put the files at their tables' paths under `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/` (a coloured take of an icon drawn
   both ways next to its aluminium one, under `both/colour/`) and add a line to `icons/CREDITS.md` with the tool and its licence terms.
   A take still missing is no gap: the game shows the other look.
