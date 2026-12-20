# Icon prompts (for an image-generating model)

Prompts for the **UI icons** (ADR-116, ADR-204, ADR-312, ADR-421, ADR-423): resources, hero stats, skills, magic schools, war machines,
adventure-map and battle actions, plain icon buttons, the faction heraldry and the difficulty levels, made to sit on the game's near-black
panels with their grey rims (ADR-311). Each icon has a **look** (ADR-421): **coloured**, painted realistically in colour; **aluminium**,
pale satin metal in a thick dark outline; or **both**, the player's Icons setting choosing. Other icon sets have their own files:
[cursor-prompts.md](cursor-prompts.md) (paired like the icons drawn both ways), [spell-icon-prompts.md](spell-icon-prompts.md),
[artifact-icon-prompts.md](artifact-icon-prompts.md), [creature-icon-prompts.md](creature-icon-prompts.md),
[editor-icon-prompts.md](editor-icon-prompts.md).

## Sheets and groups

The sheets supply base artwork. Follow [Compact controls](../../design/presentation.md#compact-controls) for
the finished game controls (ADR-700). Keep an aluminium source neutral so the game can select its finish.
Draw a distinct small detail for the shared beige accent. For layered symbols the game swaps the main
material and detail while retaining semantic colours such as a white surrender flag. Use the
[approved silhouettes](../../papers/game-ui-review-2026-12-20.md#accepted-improvements) when replacing
an older command. Check recognition at the button's display size.

Every sheet is **2 × 2**: four cells of 512 px on a 1024 × 1024 image, the size the image model handles best. There are three kinds:

- **Coloured sheet**: four icons painted in colour (resources, skills, magic schools, crests).
- **Aluminium sheet**: four icons in aluminium (buttons, the replay bar, the army and artifact buttons).
- **Paired sheet**: two icons, each in both looks: **each column one icon, the top row its coloured take, the bottom row its aluminium
  take** (the charges: the white mask above, aluminium below). Every icon drawn both ways is on one: the model draws both takes side by
  side, so they keep one silhouette, and the game can swap them without the shape changing.

Icons the game shows together form a **group** (all the action buttons, all the stats). A group has one style paragraph and one **detail
rule**: how much of the cell the subject fills, how many small details it carries and what it may not have (ground, a second object, a
face). Every sheet of the group repeats both word for word and its subjects are written to the rule, so the group's icons match each other
whichever sheet they come from.

| Group | Look | Tier | Sheets | Where the game shows them |
|---|---|---|---|---|
| [Action buttons](#action-buttons) | both | B · glyphs | ACT-1 … ACT-11 | the adventure HUD's action grid and its other buttons, the battle bar |
| [Town buttons](#town-buttons) | both | B · glyphs | TWN-1 … TWN-7 | the town screen's button grids |
| [Stats](#stats) | both | B · glyphs | STA-1 … STA-8 | the hero card and screen, level-up, the battle stack panel |
| [Marks](#marks) | both | B · glyphs | MRK-1 … MRK-5 | the town list, the minimap's level caption, a route's end, spell rows |
| [War machines](#war-machines) | both | A · objects | MAC-1, MAC-2 | the hero's army row, the blacksmith |
| [Difficulty](#difficulty) | both | A · objects | DIF-1 … DIF-3 | the new-game screen, the victory screen, the leaderboard |
| [Charges](#charges) | both | heraldry | CHG-1 … CHG-7 | banners, flags, map markers |
| [Resources](#resources) | coloured | A · objects | RES-1, RES-2 | the resource bar, trade and cost lists |
| [Skills](#skills) | coloured | A · objects | SKL-1 … SKL-6 | skill rows, level-up offers |
| [Magic schools](#magic-schools) | coloured | B · glyphs | SCH-1 … SCH-6 | skill rows, the spell book |
| [Crests](#crests) | coloured | heraldry | CRS-1 … CRS-4 | town and player panels, the new-game screen |
| [Buttons](#buttons) | aluminium | C · plain | BTN-1 … BTN-6 | buttons, the replay bar |
| [Army and artifact buttons](#army-and-artifact-buttons) | aluminium | C · plain | ARM-1 … ARM-4 | the town, hero and exchange screens |

<a id="detail-tiers"></a>
The tiers set the style: **A** small objects in three-quarter view, **B** bold symbols seen flat from the front, **C** the plainest
aluminium symbols, which the theme tints.

## Use a prompt

1. Copy the sheet's **Prompt** block whole; it already holds the style, the grid, the group's detail rule and every cell.
2. Where the model takes a negative prompt, paste the negative block named on the Prompt line ([Negative prompts](#negative-prompts)).
3. Generate at 1024 × 1024, cut the sheet into its four cells and save each as its **File**, a path under
   `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/`.
4. Generate a group's sheets one after another. Where the model takes an image input, give it the group's first good sheet as a style
   reference for the others, so the group keeps one scale, light and amount of detail.
5. On a paired sheet, check each column: the same shape in both rows, colour only in the top row. If a row takes the other row's look,
   regenerate; where the model takes an image input, give it the kept row and ask for the other.

Do not paraphrase the prompts: the wording keeps the sheets consistent with each other.

## Shared wording

Each prompt repeats, word for word, its style paragraph ("Game UI icon sheet of paired icons…", "Game UI button symbol sheet of
aluminium glyphs…", "Game UI icon sheet in a realistic painterly…", "Game UI icon sheet of dark-fantasy emblems…", "Fantasy heraldry
crest sheet…", "Heraldic charge sheet of paired figures…"), the grid sentence ("4 separate icons arranged in a grid…"), on a paired sheet
the rows sentence ("Each column is one subject…") and its group's detail rule ("Detail: …"), so each is ready to paste. A change to one of
them must be made in every prompt that has it: search for its first words.

## Negative prompts

**`NEG-PAIR`** (every paired sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, a different shape or
pose in the two rows, colour on the aluminium row, gold or bronze aluminium, a grey colour row, smooth chrome, mirror polish, blackened
metal, cartoon, comic book, anime, chibi, cute, toy-like, emoji, sticker, mobile game icon, vector clip art, glossy plastic, bubbly
rounded shapes, neon, oversaturated colours, candy colours
```

**`NEG-PAIR-MECH`** (paired sheets with mechanical subjects: machines, carts):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, a different shape or
pose in the two rows, colour on the aluminium row, gold or bronze aluminium, a grey colour row, smooth chrome, mirror polish, blackened
metal, cartoon, comic book, anime, chibi, cute, toy-like, emoji, sticker, mobile game icon, vector clip art, glossy plastic, bubbly
rounded shapes, neon, oversaturated colours, candy colours, warped or oval wheels, wheels at different angles, wheels tilted off the axle,
extra wheels, asymmetric bow arms, bent or doubled string, extra arms, tangled ropes, floating or disconnected parts
```

**`NEG-ALU`** (every aluminium sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, gold, yellow,
bronze, brass, copper, warm tones, sepia, rust, smooth chrome, mirror polish, high-contrast reflections, dark iron, blackened metal,
gunmetal, dark grey metal, colour accents, coloured glow, saturated colours, cartoon, comic book, anime, chibi, cute, toy-like, emoji,
sticker, mobile game icon, flat colour fills, vector clip art, glossy plastic, bubbly rounded shapes, neon
```

**`NEG-PAINTED`** (every coloured sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime, manga,
chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon,
casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy
plastic, smooth airbrushed gradients, oversaturated colours, candy colours
```

**`NEG-PAINTED-MECH`** (coloured sheets with mechanical subjects: bows, catapult stones):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime, manga,
chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon,
casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy
plastic, smooth airbrushed gradients, oversaturated colours, candy colours, warped or oval wheels, wheels at different angles,
wheels tilted off the axle, extra wheels, asymmetric bow arms, bent or doubled string, extra arms, tangled ropes, floating or
disconnected parts
```

## Output for every icon

- **Sheet**: 2 × 2 at **1024 × 1024**, every cell 512 × 512, listed in reading order (top row left to right, then the bottom row). Keep
  the sheets (`sheet_<id>.png`, `sheet_act-1.png`) as the masters.
- **Icon**: one PNG a cell, 32-bit RGBA, sRGB, **512 × 512**, transparent background (crests and charges included), saved at the path in
  the sheet's table under `textures/ui/icons/`: `<scope>/<look>/<area>/<name>.png`, the look `colour`, `alu` or, for an icon drawn both
  ways, `both/colour` and `both/alu`. The names are the ones the game loads. The game scales them to 64, 48 and 32 px, so every shape must
  read at 32 px: one clear silhouette, no line thinner than 6 % of the cell, no text, letters or numbers.
- **Cutting**: split the sheet into equal tiles (ImageMagick: `magick sheet.png -crop 2x2@ +repage cell_%d.png`, cells 0–3 in reading
  order); each tile keeps the sheet's transparency.
- **Spare cell**: where a sheet has fewer icons than cells, the free cell is a second take of the icon its cell names. Keep the better one.
- **Light**: from the top left; one soft highlight, no rim light, no cast shadow outside the subject.
- **Aluminium** (the aluminium sheets and the bottom row of the paired ones): one metal, pale satin aluminium with a fine grainy
  bead-blasted texture, faint brushed lines, small scratches and worn edges; light silvery grey faces, near-white bevels, soft cool grey
  only in the recesses; soft, low-contrast reflections, never dark and never mirror-bright; no gold, bronze or other colour, no coloured
  glow. A thick near-black outline with a thin white edge inside it, as on the cursors, so the icon reads on the dark panels and on light
  ground alike. A subject is told apart by its shape alone.
- **Coloured** (the coloured sheets, the top row of the paired ones, the crests): painted like a realistic oil study, not a cartoon: true
  proportions, real material texture, values doing the work that outlines do in cartoon icons; a subject's colours are named in its cell
  where they matter.
- **Faction colours**: on the crests the faction groups own theirs: Dawn Covenant (Haven, Sylvan, Academy) gold, white, green, sky blue;
  Ashen Court (Necropolis, Inferno, Dungeon) ash grey, ember red, violet, bone; Unbound (Stronghold, Bestiary) raw wood, leather,
  bone, moss green; Firstborn (Conflux, Dragon Utopia) stone, crystal, old bronze.

## Action buttons

The adventure HUD's action grid (ADR-316) and its other buttons, the battle bar's unit actions and commands: both looks, paired sheets,
tier B. The detail rule: each subject one solid shape seen flat from the front, filling about 70 % of its cell, with exactly two small
details on it (an engraved line, a band, a rivet or boss, a clasp, a rune, or one small attached part); no ground, no scenery, no face
or figure, no motion or sound lines, no second object. The hero screen opens from the hero card (H), the level switches from the
minimap's caption (L), End turn is its own tile; none of these is in the grid.

### ACT-1 · Move, Menu

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 two thick chevrons pointing right, one close behind the other, each a bevelled bar with one
engraved line along its middle (in colour dark forged steel edged with brass); 2 three thick horizontal bars stacked with even gaps,
rounded ends, each bar with one engraved line along it (in colour dark forged steel edged with brass)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/adventure/move.png` |
| 2 | top right, colour | `game/both/colour/adventure/menu.png` |
| 3 | bottom left, aluminium | `game/both/alu/adventure/move.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/menu.png` |

### ACT-2 · Spell book, Kingdom

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a closed thick spell book seen from the front, a metal clasp on its right edge and one rune
on the cover (in colour dark red leather, a brass clasp, the rune glowing faint blue); 2 a crown seen from the front, three points each
tipped with a round boss, one engraved line along its band (in colour old gold, dark red bosses)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/adventure/spell_book.png` |
| 2 | top right, colour | `game/both/colour/adventure/kingdom.png` |
| 3 | bottom left, aluminium | `game/both/alu/adventure/spell_book.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/kingdom.png` |

### ACT-3 · Quests, Puzzle map

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a rolled scroll lying across, a cord tied at its middle, a round seal hanging from the cord
(in colour pale parchment, a brown cord, a red wax seal); 2 a square piece of map with one jigsaw tab on its right edge and one notch in
its bottom edge, one engraved cross in its middle (in colour aged parchment, the cross in red ink)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/adventure/quests.png` |
| 2 | top right, colour | `game/both/colour/adventure/puzzle_map.png` |
| 3 | bottom left, aluminium | `game/both/alu/adventure/quests.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/puzzle_map.png` |

### ACT-4 · Dig, Marketplace

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a shovel standing upright, blade down, a T-shaped grip at its top and a band where the blade
meets the shaft (in colour a worn wooden shaft, a dark iron blade and band); 2 balance scales seen from the front: an upright post, a
level beam, two shallow pans on short straight cords, a single coin in the left pan (in colour brass scales, a gold coin)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/adventure/dig.png` |
| 2 | top right, colour | `game/both/colour/adventure/marketplace.png` |
| 3 | bottom left, aluminium | `game/both/alu/adventure/dig.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/marketplace.png` |

### ACT-5 · Hero, End turn

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a knight's closed helm seen from the front, one narrow eye slit and a short crest along its
top (in colour a steel helm, a dark red crest); 2 an upright hourglass in a frame of two round plates and three posts, the top bulb
almost empty, the last grains falling (in colour a dark wood frame, clear glass, pale sand)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `common/both/colour/adventure/hero.png` |
| 2 | top right, colour | `game/both/colour/adventure/end_turn.png` |
| 3 | bottom left, aluminium | `common/both/alu/adventure/hero.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/end_turn.png` |

### ACT-6 · Switch level, Thieves' guild

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 an upright double-headed arrow, one head pointing up and one down, a band round the middle of
its shaft with one rivet (in colour dark forged steel, a brass band); 2 a hooded mask seen from the front with empty eye holes, a
dagger's hilt rising over one shoulder of the hood (in colour a black cloth hood, a pale bone mask, a steel hilt)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `common/both/colour/adventure/switch_level.png` |
| 2 | top right, colour | `game/both/colour/adventure/thieves_guild.png` |
| 3 | bottom left, aluminium | `common/both/alu/adventure/switch_level.png` |
| 4 | bottom right, aluminium | `game/both/alu/adventure/thieves_guild.png` |

### ACT-7 · Melee, Shoot

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a straight sword pointing up to the right, a cross-guard and a round pommel (in colour a
steel blade, a brass guard, a brown leather grip); 2 one arrow flying to the right and rising slightly, a broad head and three feathers
at its tail (in colour a wooden shaft, a steel head, grey feathers)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/battle/melee.png` |
| 2 | top right, colour | `game/both/colour/battle/shoot.png` |
| 3 | bottom left, aluminium | `game/both/alu/battle/melee.png` |
| 4 | bottom right, aluminium | `game/both/alu/battle/shoot.png` |

### ACT-8 · Cast, Defend

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 an open hand palm up, a four-rayed spark floating just above the palm (in colour a hand in a
brown leather glove, the spark soft blue light); 2 a round shield seen from the front, a raised rim and a central boss (in colour oak
boards, an iron rim and boss)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/battle/cast.png` |
| 2 | top right, colour | `game/both/colour/battle/defend.png` |
| 3 | bottom left, aluminium | `game/both/alu/battle/cast.png` |
| 4 | bottom right, aluminium | `game/both/alu/battle/defend.png` |

### ACT-9 · Wait, Warcry

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a compact upright hourglass with two broad horizontal end plates, a narrow waist and a thin
trickle of sand, no day markers (in colour dark wood plates, clear glass, pale sand); 2 a curved war horn seen from the side, its wide mouth to the right, a metal band
round the mouth and a carrying strap (in colour pale horn, a brass band, a brown leather strap)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/battle/hourglass.png` |
| 2 | top right, colour | `game/both/colour/battle/warcry.png` |
| 3 | bottom left, aluminium | `game/both/alu/battle/hourglass.png` |
| 4 | bottom right, aluminium | `game/both/alu/battle/warcry.png` |

### ACT-10 · Retreat, Surrender

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a broad left-pointing arrow emerging from an open doorway, the doorway's top, right and
bottom edges visible behind the arrow (in colour a light steel arrow and dark iron doorway); 2 a white flag on an upright pole
with a clearly visible round coin attached at the lower right (in colour white cloth, dark wood pole and gold coin)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/battle/retreat.png` |
| 2 | top right, colour | `game/both/colour/battle/surrender.png` |
| 3 | bottom left, aluminium | `game/both/alu/battle/retreat.png` |
| 4 | bottom right, aluminium | `game/both/alu/battle/surrender.png` |

### ACT-11 · Quick combat, Auto combat

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 two swords crossed in an X, points up, a small lightning bolt where they cross (in colour
steel blades, the bolt pale yellow light); 2 two swords crossed in an X, points up, a small cogwheel where they cross (in colour steel
blades, a brass cogwheel)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/battle/quick_combat.png` |
| 2 | top right, colour | `game/both/colour/battle/auto_combat.png` |
| 3 | bottom left, aluminium | `game/both/alu/battle/quick_combat.png` |
| 4 | bottom right, aluminium | `game/both/alu/battle/auto_combat.png` |

## Town buttons

The town screen's button grids: its windows (the quick buttons), the buildings that have no window of their own, the army's and the
heroes' buttons and the governor's. Both looks, paired sheets, tier B, with the action buttons' style and detail rule word for word, so the
town's grids match the adventure HUD's. The Marketplace button takes the action buttons' marketplace (ACT-4) and Swap the army buttons'
swap (ARM-3); a dwelling's button shows its creature's portrait; Building stands for a built building that only shows its information.

### TWN-1 · Hall, Recruitment

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 the front of a small hall: a steep gable roof over two thick columns with an arched door
between them, one round window in the gable and a band along the roof's edge (in colour pale stone, a dark red roof); 2 an upright pike
with a swallow-tailed pennant hanging from just under its head, a band where the pennant is tied (in colour a dark wooden shaft, a steel
head, a dark red pennant)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/town_hall.png` |
| 2 | top right, colour | `game/both/colour/town/recruit.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/town_hall.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/recruit.png` |

### TWN-2 · Mage guild, Tavern

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a tall slender tower with a pointed conical roof, one arched window and a band of runes round
its middle (in colour pale stone, a dark blue roof, the window glowing faint blue); 2 a lidded tankard seen from the side, its handle to
the right, foam spilling over its rim and two bands round its body (in colour dark oak staves, iron bands, pale foam)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/mage_guild.png` |
| 2 | top right, colour | `game/both/colour/town/tavern.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/mage_guild.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/tavern.png` |

### TWN-3 · Blacksmith, Fort

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 an anvil seen from the side, its horn pointing left, a hammer lying across its face and one
engraved line along its waist (in colour dark iron, the hammer's handle of wood); 2 a squat round fortress tower, four crenels along its
top and a closed arched gate at its foot (in colour grey stone, a dark wooden gate)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/blacksmith.png` |
| 2 | top right, colour | `game/both/colour/town/town_fort.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/blacksmith.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/town_fort.png` |

### TWN-4 · Caravan, Undead Transformer

**Prompt** · 1024 × 1024 · negative `NEG-PAIR-MECH`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a covered wagon seen from the side, a rounded canvas cover over its bed with one band round
the canvas, two spoked wheels of equal size upright under it on one straight axle line (in colour pale canvas, dark wood, iron tyres); 2
a round cauldron on three short legs, a skull fixed to its front and a thin wisp rising over its rim (in colour black iron, a pale bone
skull, the wisp glowing faint green)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/caravan.png` |
| 2 | top right, colour | `game/both/colour/town/transformer.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/caravan.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/transformer.png` |

### TWN-5 · Building, Upgrade all

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a single dressed stone block seen from the front, a mason's mark of three crossed strokes cut
into its face and one corner chipped (in colour pale sandstone); 2 a heater shield seen from the front, one thick chevron pointing up
across it and a round boss at its centre (in colour dark steel, the chevron and the boss brass)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/building_info.png` |
| 2 | top right, colour | `game/both/colour/town/upgrade_all.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/building_info.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/upgrade_all.png` |

### TWN-6 · Exchange, Governor

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 two armoured gauntlets clasped in a handshake, seen from the front as one shape, a band at
each cuff (in colour dark steel, brass bands); 2 a chain of office: a heavy chain hanging in a curve with a round medallion at its
lowest point, one tower engraved on the medallion (in colour old gold, the medallion's face dark red enamel)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/exchange.png` |
| 2 | top right, colour | `game/both/colour/town/governor.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/exchange.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/governor.png` |

### TWN-7 · Into the garrison, Out of the garrison

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one solid shape seen flat
from the front, filling about 70 % of its cell, with exactly two small details on it (an engraved line, a band, a rivet or boss, a
clasp, a rune, or one small attached part); no ground, no scenery, no face or figure, no motion or sound lines, no second object. The
subjects, left column then right column: 1 a castle gate seen from the front on the left of the cell, a round stone arch with its
portcullis half raised, and on its right one thick arrow pointing left into the opening (in colour grey stone, a dark iron portcullis, a
brass arrow); 2 the same castle gate on the left of the cell, its portcullis half raised, and on its right one thick arrow pointing
right, away from the opening (in colour grey stone, a dark iron portcullis, a brass arrow)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/town/garrison_enter.png` |
| 2 | top right, colour | `game/both/colour/town/garrison_leave.png` |
| 3 | bottom left, aluminium | `game/both/alu/town/garrison_enter.png` |
| 4 | bottom right, aluminium | `game/both/alu/town/garrison_leave.png` |

## Stats

The hero's primary stats, mana and experience, the hero's condition, and the numbers only a stack in battle shows (ADR-314),
side by side on the hero card, the hero screen and the battle stack panel: both looks, paired sheets, tier B, simpler than the action
buttons because they stand at 28 px before a number. **Attack** is the double-headed axe, **damage** (min–max) the crossed swords.

### STA-1 · Attack, Defense

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a double-headed battle axe standing upright, two broad crescent blades back to back on a short haft with a round pommel (in colour
steel blades, a dark wood haft); 2 a heater shield seen from the front, a raised rim round a plain field (in colour a steel rim, a deep
blue field)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/hero/attack.png` |
| 2 | top right, colour | `game/both/colour/hero/defense.png` |
| 3 | bottom left, aluminium | `game/both/alu/hero/attack.png` |
| 4 | bottom right, aluminium | `game/both/alu/hero/defense.png` |

### STA-2 · Spell power, Knowledge

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a short magic wand pointing up to the right, a four-rayed star at its tip (in colour a dark wood wand, the star soft blue light); 2 an
open book seen from the front, one rune on its left page (in colour brown leather covers, pale pages, the rune in blue ink)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/hero/spell_power.png` |
| 2 | top right, colour | `game/both/colour/hero/knowledge.png` |
| 3 | bottom left, aluminium | `game/both/alu/hero/spell_power.png` |
| 4 | bottom right, aluminium | `game/both/alu/hero/knowledge.png` |

### STA-3 · Mana, Experience

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 one large drop, a small four-rayed star inside it (in colour deep blue, the star pale light); 2 a five-pointed star with bevelled
faces, a small round boss at its centre (in colour old gold)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/hero/mana.png` |
| 2 | top right, colour | `game/both/colour/hero/experience.png` |
| 3 | bottom left, aluminium | `game/both/alu/hero/mana.png` |
| 4 | bottom right, aluminium | `game/both/alu/hero/experience.png` |

### STA-4 · Morale, Luck

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a banner on a short pole, the cloth streaming to the right, one stripe across the cloth (in colour dark red cloth, a gold stripe, a
dark wood pole); 2 a four-leaf clover seen from the front on a short stem, one vein down each leaf (in colour fresh green)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/hero/morale.png` |
| 2 | top right, colour | `game/both/colour/hero/luck.png` |
| 3 | bottom left, aluminium | `game/both/alu/hero/morale.png` |
| 4 | bottom right, aluminium | `game/both/alu/hero/luck.png` |

### STA-5 · Movement, Sleep

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a traveller's boot seen from the side, a small feathered wing at its heel (in colour brown leather, a white wing); 2 a crescent moon,
its horns to the right, one engraved line along its outer curve (in colour pale silver-blue)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/hero/movement.png` |
| 2 | top right, colour | `game/both/colour/hero/sleep.png` |
| 3 | bottom left, aluminium | `game/both/alu/hero/movement.png` |
| 4 | bottom right, aluminium | `game/both/alu/hero/sleep.png` |

### STA-6 · Damage, Health

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 two straight swords crossed in an X, points up, short cross-guards and round pommels (in colour steel blades, brown leather grips); 2
a heart with bevelled faces, one engraved line following its edge (in colour deep red)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/stack/damage.png` |
| 2 | top right, colour | `game/both/colour/stack/health.png` |
| 3 | bottom left, aluminium | `game/both/alu/stack/damage.png` |
| 4 | bottom right, aluminium | `game/both/alu/stack/health.png` |

### STA-7 · Speed, Initiative

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a horseshoe, open end up, a row of nail holes along both arms (in colour dark iron); 2 a round pocket watch seen from the front, a
crown stem on top, its one hand pointing up (in colour a brass case, a pale face)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/stack/speed.png` |
| 2 | top right, colour | `game/both/colour/stack/initiative.png` |
| 3 | bottom left, aluminium | `game/both/alu/stack/speed.png` |
| 4 | bottom right, aluminium | `game/both/alu/stack/initiative.png` |

### STA-8 · Shots, Native terrain

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a quiver seen from the front, three arrows standing in it, fletchings up (in colour brown leather, grey feathers); 2 a lone pine tree
standing on a small rounded mound (in colour a dark green pine, brown earth)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/stack/shots.png` |
| 2 | top right, colour | `game/both/colour/stack/native_terrain.png` |
| 3 | bottom left, aluminium | `game/both/alu/stack/shots.png` |
| 4 | bottom right, aluminium | `game/both/alu/stack/native_terrain.png` |

## Marks

The small marks beside names and on the map: the town list's build marks, the minimap's level caption, the marker at a route's end,
and the spells mark of the hero screen's spell rows and the battle stack panel's effects. Both looks, paired sheets, tier B, with the
stats' detail rule: they stand at 24 px.

The town list shows `town_can_build` lit when the town can build today and dimmed (the game darkens it) when it built today;
`town_fully_built` replaces it when nothing is left to build. The marker at a route's end shows what the hero does there, as the adventure
cursor decides it (`AdventureCursors`): attack, visit, pick up, enter a town, meet an own hero; a plain move shows no icon.

### MRK-1 · Town can build, Town fully built

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a mason's hammer standing head up, one flat face and one pointed face, a band round the top of its handle (in colour a dark iron head,
a wooden handle); 2 a closed laurel wreath tied with a band at its bottom (in colour gold leaves, a dark red band)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/marks/town_can_build.png` |
| 2 | top right, colour | `game/both/colour/marks/town_fully_built.png` |
| 3 | bottom left, aluminium | `game/both/alu/marks/town_can_build.png` |
| 4 | bottom right, aluminium | `game/both/alu/marks/town_fully_built.png` |

### MRK-2 · Surface, Underground

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a sun disc with eight short straight rays (in colour warm gold); 2 a cave arch of rock seen from the front, three stalactites hanging
from its top (in colour grey-brown rock round a dark opening)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/marks/level_surface.png` |
| 2 | top right, colour | `game/both/colour/marks/level_underground.png` |
| 3 | bottom left, aluminium | `game/both/alu/marks/level_surface.png` |
| 4 | bottom right, aluminium | `game/both/alu/marks/level_underground.png` |

### MRK-3 · Route: attack, visit

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 two short swords crossed point up, round pommels (in colour steel blades, brown leather grips); 2 an open hand seen from the front,
palm out in greeting, the fingers together (in colour a hand in a brown leather glove)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/marks/route_attack.png` |
| 2 | top right, colour | `game/both/colour/marks/route_visit.png` |
| 3 | bottom left, aluminium | `game/both/alu/marks/route_attack.png` |
| 4 | bottom right, aluminium | `game/both/alu/marks/route_visit.png` |

### MRK-4 · Route: pick up, enter town

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 a hand seen from above, its fingers closing on a single coin (in colour a hand in a brown leather glove, a gold coin); 2 a small town
gate seen from the front, an open arch between two towers (in colour grey stone, a dark open gateway)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/marks/route_pick_up.png` |
| 2 | top right, colour | `game/both/colour/marks/route_enter_town.png` |
| 3 | bottom left, aluminium | `game/both/alu/marks/route_pick_up.png` |
| 4 | bottom right, aluminium | `game/both/alu/marks/route_enter_town.png` |

### MRK-5 · Route: meet hero, Spells

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one bold symbol seen flat from the
front, simple solid forms readable at 24 px. Colour take: a real object in its own natural materials and colours (forged steel, hammered
brass or gold, carved wood, stone or bone, leather, cloth, glass) with true material texture, small dents and wear; two or three muted
colours, a soft glow only where a subject names one, the glow lighting the surface around it; the shape set apart by value contrast and
a faint dark edge, no drawn outline. Aluminium take: the same shape in pale satin aluminium with a fine grainy bead-blasted texture,
faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised
edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other
colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from
the top left on every icon, no cast shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4
separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty
margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text,
no labels, no numbers. Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row
its aluminium take, the two cells of a column alike in shape, pose, size and position. Detail: each subject one simple emblem seen flat
from the front, filling about 70 % of its cell, one main shape with a single small detail on it (an engraved line, a small star, a rune,
a band, a row of holes); no ground, no scenery, no face, no motion lines, no second object. The subjects, left column then right column:
1 two gauntlets clasped in a handshake (in colour steel gauntlets with brown leather cuffs); 2 a large four-rayed spark with two small
four-rayed sparks beside it (in colour soft pale blue light)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/marks/route_meet_hero.png` |
| 2 | top right, colour | `common/both/colour/adventure/spells.png` |
| 3 | bottom left, aluminium | `game/both/alu/marks/route_meet_hero.png` |
| 4 | bottom right, aluminium | `common/both/alu/adventure/spells.png` |

## War machines

The machines in the hero's army row and the blacksmith: both looks, paired sheets, tier A. The coloured take shows a machine wherever it
appears; the aluminium one draws only an empty war machine slot (ADR-553). Image models draw machines badly
(wheels at odd angles, uneven bow arms): these sheets follow the **rules for mechanical subjects** below; generate each on its own and
expect to roll it several times.

### MAC-1 · Ballista, Catapult

**Prompt** · 1024 × 1024 · negative `NEG-PAIR-MECH`, plus `flat side view, pure side profile, top-down view, seen from directly above,
orthographic, blueprint, technical drawing, diagram`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one simple object in three-quarter
view slightly from above unless a subject says otherwise, true proportions and believable construction, a clear compact silhouette
readable at 24 px. Colour take: painted like a concept-art prop study in its own natural materials and colours (steel, wood, leather,
stone, glass, cloth) with fine surface detail (scratches, dents, grime, patina), soft natural shadows and one small sharp highlight,
muted natural colours with one accent colour, its edges made by light and shadow, not by drawn lines. Aluminium take: the same object
made as a real cast and machined object in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in
the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject
names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from the top left on every icon, no cast
shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of
a column alike in shape, pose, size and position. Detail: each subject one machine in three-quarter view from the front left and about
30° above, filling about 75 % of its cell, built only of the parts its subject names (timber, iron bands and bolts, wheels or legs); no
crew, no ropes or winches, no ground, no second object. The subjects, left column then right column: 1 a heavy siege crossbow on a low
four-legged trestle, aimed to the upper right: a long stock running diagonally across the cell, the bow across its front end as one wide
arc, mirror-symmetric, both arms the same length and curve, the string a straight line from tip to tip pulled back into a V to the
trigger, one thick bolt lying along the stock, bands round the stock, no wheels (in colour oak timber with its grain, dark iron bands
and bolts; in aluminium the timber shows its grain in the aluminium); 2 a catapult facing to the right: a low rectangular frame on four
solid plank wheels with rims; the two near wheels fully in view, upright ellipses of exactly the same shape, both square to one straight
axle; the two far wheels partly hidden behind the frame, the same ellipses; one throwing arm angled up at 45° with a cup holding a round
stone, a crossbar where the arm stops (in colour oak timber with its grain, dark iron bands and bolts; in aluminium the timber shows its
grain in the aluminium)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/machines/ballista.png` |
| 2 | top right, colour | `game/both/colour/machines/catapult.png` |
| 3 | bottom left, aluminium | `game/both/alu/machines/ballista.png` |
| 4 | bottom right, aluminium | `game/both/alu/machines/catapult.png` |

### MAC-2 · Healing tent, Ammo cart

**Prompt** · 1024 × 1024 · negative `NEG-PAIR-MECH`, plus `flat side view, pure side profile, top-down view, seen from directly above,
orthographic, blueprint, technical drawing, diagram`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one simple object in three-quarter
view slightly from above unless a subject says otherwise, true proportions and believable construction, a clear compact silhouette
readable at 24 px. Colour take: painted like a concept-art prop study in its own natural materials and colours (steel, wood, leather,
stone, glass, cloth) with fine surface detail (scratches, dents, grime, patina), soft natural shadows and one small sharp highlight,
muted natural colours with one accent colour, its edges made by light and shadow, not by drawn lines. Aluminium take: the same object
made as a real cast and machined object in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in
the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject
names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from the top left on every icon, no cast
shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of
a column alike in shape, pose, size and position. Detail: each subject one machine in three-quarter view from the front left and about
30° above, filling about 75 % of its cell, built only of the parts its subject names (timber, iron bands and bolts, wheels or legs); no
crew, no ropes or winches, no ground, no second object. The subjects, left column then right column: 1 a small field tent, its flap tied
open, a pole at the front with a flame-shaped pennant, no cross (it is a protected emblem) (in colour pale canvas, a red pennant); 2 a
two-wheeled handcart, its two long handles reaching toward the viewer at the lower left: two solid plank wheels with rims on one
straight axle under the box, the near wheel a full upright ellipse, the far wheel the same ellipse partly hidden behind the box; the box
full of bundled arrows standing upright (in colour oak box and wheels, iron rims, grey feathers; in aluminium the timber shows its grain
in the aluminium)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/machines/healing_tent.png` |
| 2 | top right, colour | `game/both/colour/machines/ammo_cart.png` |
| 3 | bottom left, aluminium | `game/both/alu/machines/healing_tent.png` |
| 4 | bottom right, aluminium | `game/both/alu/machines/ammo_cart.png` |

**Rules for mechanical subjects** (machines, bows, scales, carts):

- **Show machines with depth, and pin the perspective**: a wheeled machine or a siege engine in a three-quarter view from the front left
  and about 30° above (a flat side profile or a view from straight above reads as a diagram, not an object), and describe the wheels in
  that view: "upright ellipses of exactly the same shape, square to one straight axle". A hand-held bow or scales may stay straight front.
- **Say the counts and shapes**: "one visible wheel, a perfect circle, six spokes", "two wheels", "one throwing arm".
- **Say the symmetry**: "mirror-symmetric, both arms the same length and curve, the string straight from tip to tip".
- **Fewer parts**: no ropes, winches, gears or crew unless the subject needs them; solid plank wheels are safer than spoked ones.
- **Use the mechanical negative**: `NEG-PAIR-MECH` on a paired sheet, `NEG-PAINTED-MECH` on a coloured one (the Prompt lines of MAC-1,
  MAC-2, SKL-1 and SKL-5 name them; use one for any new sheet with a wheel, a bow or scales).
- **If it still fails**: generate the one icon alone (1 × 2, its two takes, at 1024 × 512); or sketch it (a few boxes and cylinders in
  Blender or Godot, a screenshot from the same three-quarter camera is enough) and give it to the model as the image input at medium
  strength; or fix the wheel by hand with an ellipse.

## Difficulty

Five chess pieces, from humble to grand, so the row reads as a climb at a glance (ADR-225): in colour from plain pale wood to
ebony and gold, in aluminium from rough and matte to bright and finely finished. Both looks, paired sheets, tier A. Generate DIF-1, DIF-2
and DIF-3 in a row, the first as the image input of the others where the model takes one, so the five keep one height and light.

### DIF-1 · Easy, Normal

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one simple object in three-quarter
view slightly from above unless a subject says otherwise, true proportions and believable construction, a clear compact silhouette
readable at 24 px. Colour take: painted like a concept-art prop study in its own natural materials and colours (steel, wood, leather,
stone, glass, cloth) with fine surface detail (scratches, dents, grime, patina), soft natural shadows and one small sharp highlight,
muted natural colours with one accent colour, its edges made by light and shadow, not by drawn lines. Aluminium take: the same object
made as a real cast and machined object in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in
the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject
names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from the top left on every icon, no cast
shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of
a column alike in shape, pose, size and position. Detail: each subject one chess piece standing upright on its own round base, the same
height in every cell (about 80 % of the cell), three-quarter view facing left; the five pieces climb from humble to grand, each a little
finer than the one before; no board, no ground, no second piece. The subjects, left column then right column: 1 a pawn, a few nicks in
its base (in colour plain rough-hewn pale wood; in aluminium rough bead-blasted aluminium); 2 a knight, a horse's head with a carved
mane (in colour polished walnut; in aluminium brushed aluminium)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/difficulty/difficulty_easy.png` |
| 2 | top right, colour | `game/both/colour/difficulty/difficulty_normal.png` |
| 3 | bottom left, aluminium | `game/both/alu/difficulty/difficulty_easy.png` |
| 4 | bottom right, aluminium | `game/both/alu/difficulty/difficulty_normal.png` |

### DIF-2 · Hard, Expert

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one simple object in three-quarter
view slightly from above unless a subject says otherwise, true proportions and believable construction, a clear compact silhouette
readable at 24 px. Colour take: painted like a concept-art prop study in its own natural materials and colours (steel, wood, leather,
stone, glass, cloth) with fine surface detail (scratches, dents, grime, patina), soft natural shadows and one small sharp highlight,
muted natural colours with one accent colour, its edges made by light and shadow, not by drawn lines. Aluminium take: the same object
made as a real cast and machined object in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in
the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject
names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from the top left on every icon, no cast
shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of
a column alike in shape, pose, size and position. Detail: each subject one chess piece standing upright on its own round base, the same
height in every cell (about 80 % of the cell), three-quarter view facing left; the five pieces climb from humble to grand, each a little
finer than the one before; no board, no ground, no second piece. The subjects, left column then right column: 1 a bishop, a thin band
round its waist (in colour dark-stained oak with an inlaid brass band; in aluminium satin aluminium with an engraved band); 2 a rook,
its battlements and the ring at its base finely worked (in colour black ebony edged with brass; in aluminium fine satin aluminium,
finely engraved)
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/difficulty/difficulty_hard.png` |
| 2 | top right, colour | `game/both/colour/difficulty/difficulty_expert.png` |
| 3 | bottom left, aluminium | `game/both/alu/difficulty/difficulty_hard.png` |
| 4 | bottom right, aluminium | `game/both/alu/difficulty/difficulty_expert.png` |

### DIF-3 · Master

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Game UI icon sheet of paired icons in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the same
silhouette, pose, size and position, once painted in colour and once cast in aluminium. Each subject one simple object in three-quarter
view slightly from above unless a subject says otherwise, true proportions and believable construction, a clear compact silhouette
readable at 24 px. Colour take: painted like a concept-art prop study in its own natural materials and colours (steel, wood, leather,
stone, glass, cloth) with fine surface detail (scratches, dents, grime, patina), soft natural shadows and one small sharp highlight,
muted natural colours with one accent colour, its edges made by light and shadow, not by drawn lines. Aluminium take: the same object
made as a real cast and machined object in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small
scratches and worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in
the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject
names a soft white one; a thick near-black outline with a thin white edge just inside it. Light from the top left on every icon, no cast
shadow, no background. Not a photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2
columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the
same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent
background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of
a column alike in shape, pose, size and position. Detail: each subject one chess piece standing upright on its own round base, the same
height in every cell (about 80 % of the cell), three-quarter view facing left; the five pieces climb from humble to grand, each a little
finer than the one before; no board, no ground, no second piece. The subjects, left column then right column: 1 a queen, a crown set
with one clear faceted gem, rings at its waist and base (in colour black ebony and gold, a red gem; in aluminium the brightest satin
aluminium, a clear gem, engraved rings); 2 a second take of the queen
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, colour | `game/both/colour/difficulty/difficulty_master.png` |
| 2 | top right, colour | spare |
| 3 | bottom left, aluminium | `game/both/alu/difficulty/difficulty_master.png` |
| 4 | bottom right, aluminium | spare |

## Resources

The resource bar, trade and cost lists: coloured sheets, tier A.

### RES-1 · Gold, Lumber, Ore, Crystal

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one heap or piece of the raw
material in three-quarter view slightly from above, filling about 70 % of its cell, with at most one small loose piece beside it; no
ground, no scenery, no container but the one a cell names. The icons, top row left to right, then bottom row: 1 a small heap of thick,
worn gold coins stamped with a sun, one coin standing upright in front; warm yellow metal, brown shadows, one bright glint; 2 three
thick cut logs stacked as a pyramid (two below, one on top), tied with a coarse rope; dark bark, pale end grain with rings facing the
viewer; 3 a fist-sized lump of dark grey iron ore with rust-brown streaks and metallic flecks, one small broken piece beside it; 4 a
cluster of three pale rose-red crystals (one tall, two short) growing from a grey rock base; sharp facets, faint inner glow
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/resources/gold.png` |
| 2 | `common/colour/resources/lumber.png` |
| 3 | `common/colour/resources/ore.png` |
| 4 | `common/colour/resources/crystal.png` |

### RES-2 · Mercury, Sulfur

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one heap or piece of the raw
material in three-quarter view slightly from above, filling about 70 % of its cell, with at most one small loose piece beside it; no
ground, no scenery, no container but the one a cell names. The icons, top row left to right, then bottom row: 1 a round-bellied glass
flask with a short neck and a cork stopper, half full of liquid silver that mirrors the light, one silver droplet beside it; 2 a small
pile of rough, powdery bright-yellow sulfur crystals, one thin curl of pale yellow smoke rising from it; 3 a second take of cell 1; 4 a
second take of cell 2
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/resources/mercury.png` |
| 2 | `common/colour/resources/sulfur.png` |
| 3 | spare |
| 4 | spare |

## Skills

Skill rows and level-up offers: coloured sheets, tier A. The level (Basic … Master) is shown by the game with a frame, not in the
icon. The war-machine skills show what the skill does, not the machine (the machines have their own sheets). Each skill is one object,
never a landscape or a face: Pathfinding is a signpost, Warcry the war horn of the battle bar's Warcry.

### SKL-1 · Offense, Armor

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED-MECH`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 two broadswords crossed in an X, blades up, steel with
red grips; a small spark where the blades cross; 2 a drawn longbow held upright, an arrow nocked and the string pulled back in a clean
V; dark wood, leather grip; both limbs the same length and curve (mirror-symmetric); 3 a round straw archery target seen from the front,
red and white rings, one arrow buried in the exact centre, its feathers toward the viewer; 4 a steel breastplate on its own, seen from
the front: rounded shoulder plates, leather straps, rivets, a few scratches
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/offense.melee.png` |
| 2 | `game/colour/skills/offense.archery.png` |
| 3 | `game/colour/skills/offense.marksmanship.png` |
| 4 | `game/colour/skills/defense.armor.png` |

### SKL-2 · Resistance, Leadership, Treasury, Prospecting

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 a round shield seen from the front; a violet lightning
bolt strikes it from the upper right and shatters into violet sparks on its face; 2 a commander's closed helmet in three-quarter view,
gold trim on the brow, a tall red horsehair plume; 3 an iron-bound wooden chest, lid open, heaped with gold coins that spill over its
front edge; 4 a miner's pickaxe lying diagonally, its iron head chipped, one pink crystal shard caught on its point
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/defense.resistance.png` |
| 2 | `game/colour/skills/defense.leadership.png` |
| 3 | `game/colour/skills/estates.treasury.png` |
| 4 | `game/colour/skills/estates.prospecting.png` |

### SKL-3 · Stewardship, Pathfinding, Logistics, Scouting

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 an iron ring with three large old keys hanging from it,
one key turned toward the viewer; 2 a weathered wooden signpost on a short post, two arrow-shaped boards pointing different ways, iron
nails in the boards; 3 a pair of packed leather saddlebags joined by a broad strap, a rolled blanket tied on top; 4 a brass spyglass,
extended in three sections, lying diagonally; leather-wrapped grip, a glint on the lens
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/estates.stewardship.png` |
| 2 | `game/colour/skills/pathfinding.pathfinding.png` |
| 3 | `game/colour/skills/pathfinding.logistics.png` |
| 4 | `game/colour/skills/pathfinding.scouting.png` |

### SKL-4 · Tactics, Alertness, War Tempo, Blood Rage

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 a small parchment battle map seen from above at an
angle, three tiny banner pins (red, blue, gold) stuck in it; 2 an iron watchman's lantern with its shutter open, a warm flame inside
throwing a glint; 3 a round war drum with a pale leather head and zig-zag rope cords on its side, two drumsticks crossed above it; 4 a
clenched fist seen from the front, wrapped in strips of red cloth, a few drops of red light around it
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/tactics.tactics.png` |
| 2 | `game/colour/skills/tactics.alert.png` |
| 3 | `game/colour/skills/tactics.wartempo.png` |
| 4 | `game/colour/skills/rage.first.png` (Blood Rage) |

### SKL-5 · Warcry, Interference, Ballistics, Healing

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED-MECH`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 a curved war horn bound with iron bands, a red cloth
tassel hanging from it, a faint red haze at its mouth; 2 a wooden mage staff snapped in two in the middle, splinters and a fizzling blue
spark at the break; 3 a round stone boulder in flight, cracked, a few stone chips breaking off it; 4 a clay jar of salve with a wooden
lid, a rolled linen bandage tied round its neck
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/rage.second.png` (Warcry) |
| 2 | `game/colour/skills/rage.third.png` (Interference) |
| 3 | `game/colour/skills/machines.ballistics.png` |
| 4 | `game/colour/skills/machines.healing.png` |

### SKL-6 · Ammo Supply

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED-MECH`

```text
Game UI icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting or a concept-art prop study:
realistic proportions and believable construction, worn real materials (steel, wood, leather, stone, glass, cloth) with fine surface
detail (scratches, dents, grime, patina, frayed edges), each subject in its own natural materials and colours. Naturalistic light from
the top left with soft shadows and subtle reflected light, a full range of values from deep shadow to one small sharp highlight, muted
natural colours with one accent colour per icon. Each subject a clear silhouette set apart by value contrast, its edges made by light
and shadow, not by drawn lines; three-quarter view slightly from above unless a cell says otherwise. Not a photograph, not a plastic CGI
render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with
about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no
frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject one object (or one tight pair of
the same object) in three-quarter view slightly from above, or from the front where a cell says so, filling about 70 % of its cell, with
at most one small effect on or around it (a spark, a glint, a faint glow, a few drops); no scene or landscape, no figure or face, no
group of different objects. The icons, top row left to right, then bottom row: 1 a full leather quiver standing upright, packed with
arrows and crossbow bolts, their feathers fanned at the top; 2 a second take of cell 1; 3 a second take of SKL-1 cell 2, the drawn
longbow; 4 a second take of SKL-5 cell 1, the war horn
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/skills/machines.ammo.png` |
| 2 | spare |
| 3 | spare |
| 4 | spare |

The spare cells are second takes of the group's hardest icons; keep whichever take matches its own sheet better.

## Magic schools

The school skills in the skill rows: coloured sheets, tier B, one sheet a school. Every sheet has the same four cells; only the
emblem changes: the school alone, its spells (above a spell book), its attunement (in a ring of runes) and its mastery (above a crown).

### SCH-1 · Light (`haven`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 a radiant sun disc of white gold with
twelve straight rays of alternating length, a pale warm inner glow, alone and large; 2 a radiant sun disc of white gold with twelve
straight rays of alternating length, a pale warm inner glow, glowing above an open spell book with worn leather covers, its pages tinted
in the school's colour; 3 a radiant sun disc of white gold with twelve straight rays of alternating length, a pale warm inner glow,
smaller, inside a thin ring of small runes in the school's colour; 4 a radiant sun disc of white gold with twelve straight rays of
alternating length, a pale warm inner glow, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.haven.png` |
| 2 | `game/colour/schools/magic.haven.spells.png` |
| 3 | `game/colour/schools/magic.haven.attunement.png` |
| 4 | `game/colour/schools/magic.haven.mastery.png` |

### SCH-2 · Nature (`sylvan`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 a single green leaf with pale veins, a
thin vine curling into a spiral around its stem, one small bud, alone and large; 2 a single green leaf with pale veins, a thin vine
curling into a spiral around its stem, one small bud, glowing above an open spell book with worn leather covers, its pages tinted in the
school's colour; 3 a single green leaf with pale veins, a thin vine curling into a spiral around its stem, one small bud, smaller,
inside a thin ring of small runes in the school's colour; 4 a single green leaf with pale veins, a thin vine curling into a spiral
around its stem, one small bud, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.sylvan.png` |
| 2 | `game/colour/schools/magic.sylvan.spells.png` |
| 3 | `game/colour/schools/magic.sylvan.attunement.png` |
| 4 | `game/colour/schools/magic.sylvan.mastery.png` |

### SCH-3 · Arcana (`academy`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 an eight-pointed star drawn in thin lines
of pale-blue light over a faint circle, a bright point at its centre, alone and large; 2 an eight-pointed star drawn in thin lines of
pale-blue light over a faint circle, a bright point at its centre, glowing above an open spell book with worn leather covers, its pages
tinted in the school's colour; 3 an eight-pointed star drawn in thin lines of pale-blue light over a faint circle, a bright point at its
centre, smaller, inside a thin ring of small runes in the school's colour; 4 an eight-pointed star drawn in thin lines of pale-blue
light over a faint circle, a bright point at its centre, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.academy.png` |
| 2 | `game/colour/schools/magic.academy.spells.png` |
| 3 | `game/colour/schools/magic.academy.attunement.png` |
| 4 | `game/colour/schools/magic.academy.mastery.png` |

### SCH-4 · Death (`necropolis`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 a pale bone skull seen from the front
over an upturned crescent, cold green glow in the eye sockets, alone and large; 2 a pale bone skull seen from the front over an upturned
crescent, cold green glow in the eye sockets, glowing above an open spell book with worn leather covers, its pages tinted in the
school's colour; 3 a pale bone skull seen from the front over an upturned crescent, cold green glow in the eye sockets, smaller, inside
a thin ring of small runes in the school's colour; 4 a pale bone skull seen from the front over an upturned crescent, cold green glow in
the eye sockets, smaller, above a small three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.necropolis.png` |
| 2 | `game/colour/schools/magic.necropolis.spells.png` |
| 3 | `game/colour/schools/magic.necropolis.attunement.png` |
| 4 | `game/colour/schools/magic.necropolis.mastery.png` |

### SCH-5 · Chaos (`inferno`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 a twisting ember-red flame with a black
core and orange edges, a few sparks flying off it, alone and large; 2 a twisting ember-red flame with a black core and orange edges, a
few sparks flying off it, glowing above an open spell book with worn leather covers, its pages tinted in the school's colour; 3 a
twisting ember-red flame with a black core and orange edges, a few sparks flying off it, smaller, inside a thin ring of small runes in
the school's colour; 4 a twisting ember-red flame with a black core and orange edges, a few sparks flying off it, smaller, above a small
three-pointed crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.inferno.png` |
| 2 | `game/colour/schools/magic.inferno.spells.png` |
| 3 | `game/colour/schools/magic.inferno.attunement.png` |
| 4 | `game/colour/schools/magic.inferno.mastery.png` |

### SCH-6 · Shadow (`dungeon`)

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Game UI icon sheet of dark-fantasy emblems in a realistic painterly style, flat front view, each emblem one strong symbolic shape made
as a real object: hammered and engraved metal, carved stone or bone, aged enamel or worn cloth, with true material texture, small dents
and wear. Two or three muted colours plus a soft glow where named, the glow lighting the surface around it naturally. Light from the top
left, the shape set apart by value contrast and a faint dark edge, no drawn outline. Not a photograph, not a plastic CGI render, no
pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: each subject the school's emblem, alone or with exactly one
companion piece its cell names (a spell book, a ring of runes, a crown), the emblem the brightest part and the same size in the three
cells that share it; no scene, no figure. The icons, top row left to right, then bottom row: 1 a violet crescent moon half covered by
curling black smoke, a faint violet rim light, alone and large; 2 a violet crescent moon half covered by curling black smoke, a faint
violet rim light, glowing above an open spell book with worn leather covers, its pages tinted in the school's colour; 3 a violet
crescent moon half covered by curling black smoke, a faint violet rim light, smaller, inside a thin ring of small runes in the school's
colour; 4 a violet crescent moon half covered by curling black smoke, a faint violet rim light, smaller, above a small three-pointed
crown of old gold
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/colour/schools/magic.dungeon.png` |
| 2 | `game/colour/schools/magic.dungeon.spells.png` |
| 3 | `game/colour/schools/magic.dungeon.attunement.png` |
| 4 | `game/colour/schools/magic.dungeon.mastery.png` |

## Buttons

Plain icon buttons, the replay bar and the editor's shared commands: aluminium sheets, tier C, the plainest symbols, which the
theme tints for hover, pressed and disabled. The replay bar's Play/Pause toggle shows `pause` while playing and `play` while paused;
`take_over` is "Play from here".

### BTN-1 · Confirm, Close, Ban, Info

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 a tick mark, the short
stroke and the long stroke the same thickness; 2 an X of two short, equal strokes; 3 a circle with one diagonal stroke from top left to
bottom right; 4 a small open scroll, rolled at both ends
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/confirm.png` |
| 2 | `common/alu/buttons/close.png` |
| 3 | `editor/commands/ban.png` |
| 4 | `game/alu/buttons/info.png` |

### BTN-2 · Arrows

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 a thick arrow pointing
left: a short shaft and a wide triangular head; 2 the same arrow pointing right; 3 the same arrow pointing up; 4 the same arrow pointing
down
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/buttons/arrow_left.png` |
| 2 | `common/alu/buttons/arrow_right.png` |
| 3 | `editor/commands/arrow_up.png` |
| 4 | `editor/commands/arrow_down.png` |

### BTN-3 · Plus, Minus, Undo, Redo

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 a plus sign with equal
arms; 2 a minus sign, as long as the plus sign's arms; 3 a thick arrow curving up and back to the left, like a hook; 4 the same arrow
mirrored, curving to the right
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/plus.png` |
| 2 | `common/alu/buttons/minus.png` |
| 3 | `common/alu/buttons/undo.png` |
| 4 | `editor/commands/redo.png` |

### BTN-4 · Zoom, Lock

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 a magnifying glass with
a round lens and a short handle to the lower right, a plus sign in the lens; 2 the same magnifying glass with a minus sign in the lens;
3 a closed padlock, the shackle down in the body; 4 the same padlock open, the shackle raised and turned aside
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/buttons/zoom_in.png` |
| 2 | `game/alu/buttons/zoom_out.png` |
| 3 | `game/alu/buttons/lock.png` |
| 4 | `game/alu/buttons/unlock.png` |

### BTN-5 · Save, Load, Settings, Take over

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 a closed book seen from
the front with a ribbon bookmark hanging below it; 2 an open book seen from the front, its pages fanned; 3 a cogwheel with eight square
teeth and a round hole in the middle; 4 a solid triangle pointing right with a small solid marker pointing down above its left edge,
like a pin marking where to start
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/alu/buttons/save.png` |
| 2 | `common/alu/buttons/load.png` |
| 3 | `common/alu/buttons/settings.png` |
| 4 | `game/alu/replay/take_over.png` |

### BTN-6 · Replay bar

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol one plain shape of at most two parts, filling about 60 % of its cell, the same stroke weight on
every symbol; no engraving, no ornament, no hand or figure. The icons, top row left to right, then bottom row: 1 two thick upright bars
of equal height side by side; 2 a solid triangle pointing right against one thick upright bar; 3 two solid triangles pointing right, the
second touching the first; 4 a solid triangle pointing right toward a small flag on a pole
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/replay/pause.png` |
| 2 | `game/alu/replay/next_turn.png` |
| 3 | `game/alu/replay/next_day.png` |
| 4 | `game/alu/replay/skip_to_result.png` |

## Army and artifact buttons

The buttons of the town, hero and exchange screens ([hero screen plan](../../papers/hero-screen-plan.md)): aluminium sheets, tier
C, so they match the buttons and the theme tints them. The counters stand for a creature stack, so the army buttons read as one family.
Send (the stack) and Send all of this kind go to the other army; Give the whole army and Swap the armies are the exchange screen's spine;
Dismiss removes the picked stack, Dismiss hero the shown hero (ADR-407), both with the ban's stroke. Sort orders the backpack (its bars of
falling length stay apart from the menu's three equal bars); Take off all moves every worn artifact to the backpack; Join assembles a
relic from its pieces and Take apart splits it again (ADR-414); Open shows a waiting level-up's choice; Loose and Tight set how the army
stands when a battle starts (ADR-462). The other buttons of the plan use
icons that exist: the arrows, the undo, the editor's filter and pages.

### ARM-1 · Split, One, Spread, Singles

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol built only of flat round counters (each a plain disc seen slightly from the front, so a pile of them
reads as a stack of coins without any marking), thick arrows and chevrons, one plain stroke, or one plain object its cell names; at most
three parts, the same counter size and stroke weight on every symbol; no engraving, no ornament. The icons, top row left to right, then
bottom row: 1 a pile of four counters cut in two: the lower two stay, the upper two lifted off and set down to the right, a clear gap
between the two piles; 2 a pile of three counters on the left and one single counter standing apart on the right; 3 three short piles of
two counters each, side by side, all the same height; 4 four single counters in a row, evenly spaced
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/split.png` |
| 2 | `game/alu/army/split_one.png` |
| 3 | `game/alu/army/spread.png` |
| 4 | `game/alu/army/singles.png` |

### ARM-2 · Gather, Send, Send all, Give all

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol built only of flat round counters (each a plain disc seen slightly from the front, so a pile of them
reads as a stack of coins without any marking), thick arrows and chevrons, one plain stroke, or one plain object its cell names; at most
three parts, the same counter size and stroke weight on every symbol; no engraving, no ornament. The icons, top row left to right, then
bottom row: 1 one tall pile of four counters in the middle and a short thick arrowhead on each side of it, both pointing in at the pile;
2 one counter on the left and a thick arrow to its right pointing right, a short shaft and a wide triangular head; 3 a pile of three
counters on the left and two thick chevrons to its right, one close behind the other, pointing right; 4 three short piles of two
counters side by side, and under them one long thick arrow pointing right across their whole width
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/gather.png` |
| 2 | `game/alu/army/send.png` |
| 3 | `game/alu/army/send_all.png` |
| 4 | `game/alu/army/give_all.png` |

### ARM-3 · Swap, Dismiss, Dismiss hero, Open

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol built only of flat round counters (each a plain disc seen slightly from the front, so a pile of them
reads as a stack of coins without any marking), thick arrows and chevrons, one plain stroke, or one plain object its cell names; at most
three parts, the same counter size and stroke weight on every symbol; no engraving, no ornament. The icons, top row left to right, then
bottom row: 1 two thick arrows, one above the other: the upper pointing right, the lower pointing left; 2 a pile of three counters
crossed by one thick straight stroke from top left to bottom right; 3 a plain closed great helm seen from the front, one narrow eye
slit, crossed by the same thick stroke from top left to bottom right; 4 a five-pointed star with a thick chevron above it pointing up
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/swap.png` |
| 2 | `game/alu/army/dismiss.png` |
| 3 | `game/alu/army/dismiss_hero.png` |
| 4 | `game/alu/army/level_up_open.png` |

### ARM-4 · Sort, Take off all, Join, Take apart

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol built only of flat round counters (each a plain disc seen slightly from the front, so a pile of them
reads as a stack of coins without any marking), thick arrows and chevrons, one plain stroke, or one plain object its cell names; at most
three parts, the same counter size and stroke weight on every symbol; no engraving, no ornament. The icons, top row left to right, then
bottom row: 1 three thick horizontal bars stacked with even gaps, the top one longest and each one below it shorter, all aligned on the
left, a short thick arrow pointing down at their right; 2 a plain breastplate seen from the front and a thick arrow at its lower right
pointing down and out to the right, away from it; 3 a round medallion made of two halves meeting at a straight vertical seam, a short
thick arrowhead on each outer side pointing in at the seam; 4 the same two halves pulled apart, a clear gap between them, a short thick
arrowhead on each outer side pointing outward
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/sort.png` |
| 2 | `game/alu/army/take_off_all.png` |
| 3 | `game/alu/army/join.png` |
| 4 | `game/alu/army/take_apart.png` |

### ARM-5 · Loose formation, Tight formation (two takes each)

The two formation buttons of the hero screen's army section (ADR-462). Each is drawn twice, so the better take of each can be cut.

**Prompt** · 1024 × 1024 · negative `NEG-ALU`

```text
Game UI button symbol sheet of aluminium glyphs in a realistic painterly dark-fantasy style: each symbol one bold, simple shape seen
flat from the front, solid cast aluminium, light satin metal with a fine grainy bead-blasted texture and a soft bevel, light silvery
grey faces, near-white on its upper left edges and soft cool grey on its lower right, soft low-contrast reflections, no other colour, no
glow, a thick near-black outline and a thin white edge just inside it, no engraving, no ornament, the same stroke weight on every
symbol, readable at 20 px. Not a photograph, not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns
and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same
light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background,
PNG with alpha. Detail: each symbol built only of flat round counters (each a plain disc seen slightly from the front, so a pile of them
reads as a stack of coins without any marking), thick arrows and chevrons, one plain stroke, or one plain object its cell names; at most
three parts, the same counter size and stroke weight on every symbol; no engraving, no ornament. The icons, top row left to right, then
bottom row: 1 three piles of two counters in one vertical column, far apart, one at the top of the cell, one in the middle and one at
the bottom, a short thick arrowhead above the top pile pointing up and one below the bottom pile pointing down; 2 three piles of two
counters in one vertical column, touching each other in the middle of the cell, a short thick arrowhead above them pointing down and one
below them pointing up; 3 the same as 1, a second take; 4 the same as 2, a second take
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `game/alu/army/formation_loose.png` (or 3, the better take) |
| 2 | `game/alu/army/formation_tight.png` (or 4, the better take) |

## Heraldry

Every town type and every group has a **crest** and a **charge**, one design in two forms:

- **Crest** (`crest_<id>.png`, coloured): the charge on a shield in the faction's own colours, painted. For the UI: the town screen, the
  new-game screen, the kingdom overview, information windows, loading and result screens.
- **Charge** (`charge_<id>.png`, both): the same figure alone. Its coloured take is a flat white shape on a transparent background, used as
  a mask (its alpha): the game paints it on cloth and panels in any colour, town banners and hero flags in the **player colour** (the
  banner meshes are light grey for this, see [town-model-prompts.md](town-model-prompts.md)), small markers on the map and the minimap.
  Its aluminium take is the same figure cast in aluminium. It must read at **24 px**: one silhouette, no lettering.

Generate the crests first, then the charges, whose prompts use the same figures, so both keep one design. The figures come from the lore
and the town models: each repeats its town's landmark. A crest sheet holds one faction group: its towns and the group's own crest.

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

### Crests

Coloured sheets, one faction group a sheet.

#### CRS-1 · Dawn Covenant

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto, no
text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: every crest the same shield with one figure centred on its
field, the figure filling about 60 % of the field; no second figure, no border pattern. The icons, top row left to right, then bottom
row: 1 a crest with a sun with straight rays held inside an iron cage of four curved bars, in white field / gold sun, black cage; 2 a
crest with a tree whose crown is leafy on one side and bare branches on the other, its roots forming a circle below, in deep green field
/ silver tree; 3 a crest with three nested rings at different tilts (an orrery) around a small eight-pointed star, in sky-blue field /
bronze rings, white star; 4 a crest with a sun rising half above a straight horizon line, three long rays, in sunrise-gold field / white
sun
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_haven.png` |
| 2 | `common/colour/crests/crest_sylvan.png` |
| 3 | `common/colour/crests/crest_academy.png` |
| 4 | `common/colour/crests/crest_group_dawn-covenant.png` |

#### CRS-2 · Ashen Court

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto, no
text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: every crest the same shield with one figure centred on its
field, the figure filling about 60 % of the field; no second figure, no border pattern. The icons, top row left to right, then bottom
row: 1 a crest with a skeletal hand gripping the rim of a spoked wheel, in ash-grey field / bone hand, black wheel, a cold-green glint;
2 a crest with a curved harvest sickle whose blade is a flame, in black field / ember-red flame-blade, dark iron handle; 3 a crest with
a spider with eight legs whose body is a cut gem, in dark-violet field / black spider, violet gem; 4 a crest with a spoked wheel
wreathed in flame, in ash-grey field / ember-red burning wheel
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_necropolis.png` |
| 2 | `common/colour/crests/crest_inferno.png` |
| 3 | `common/colour/crests/crest_dungeon.png` |
| 4 | `common/colour/crests/crest_group_ashen-court.png` |

#### CRS-3 · Unbound and Firstborn

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto, no
text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: every crest the same shield with one figure centred on its
field, the figure filling about 60 % of the field; no second figure, no border pattern. The icons, top row left to right, then bottom
row: 1 a crest with a horned beast skull, horns sweeping up and out, in red-ochre field (like painted hide) / bone skull; 2 a crest with
a coiled serpent with three heads rising from the coil, in moss-green field / dull-gold serpent; 3 a crest with a cogged wheel split
into four quarters by a cross, in stone-grey field / old-bronze wheel, each quarter tinted faintly (ice blue, ember, pale air, moss); 4
a crest with a dragon coiled around a rayed sun, wings closed, in dark-bronze field / gold dragon, white sun
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_stronghold.png` |
| 2 | `common/colour/crests/crest_swamp-bestiary.png` |
| 3 | `common/colour/crests/crest_conflux.png` |
| 4 | `common/colour/crests/crest_dragon-utopia.png` |

#### CRS-4 · Unbound and Firstborn: the groups

**Prompt** · 1024 × 1024 · negative `NEG-PAINTED`

```text
Fantasy heraldry crest sheet in a realistic painterly dark-fantasy style, each crest a heater-shaped shield of real worn metal with a
dark forged iron rim, every shield the same shape, size and angle, seen exactly from the front; one strong figure centred on the field
in the colours named, painted in aged enamel with chips, scratches, small dents and a dull patina, the figure slightly raised so it
catches the light. Naturalistic light from the top left, soft shadows, no drawn outline, no mantling, no helmet, no scroll, no motto, no
text. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 %
empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no
text, no labels, no numbers. Transparent background, PNG with alpha. Detail: every crest the same shield with one figure centred on its
field, the figure filling about 60 % of the field; no second figure, no border pattern. The icons, top row left to right, then bottom
row: 1 a crest with a broken chain: two links pulled apart, the loose ends hanging, in raw-leather brown field / iron chain; 2 a crest
with a whole spoked wheel of stone, complete and unbroken, in stone field / old-bronze wheel; 3 a second take of cell 1; 4 a second take
of cell 2
```

| # | File (under `textures/ui/icons/`) |
|---|---|
| 1 | `common/colour/crests/crest_group_unbound.png` |
| 2 | `common/colour/crests/crest_group_firstborn.png` |
| 3 | spare |
| 4 | spare |

### Charges

Paired sheets: the top row the white mask (the coloured take, which the game tints), the bottom row the same figure in aluminium.

#### CHG-1 · Haven, Sylvan

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a sun with straight rays held inside an iron cage of four curved bars; 2 a
tree whose crown is leafy on one side and bare branches on the other, its roots forming a circle below
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_haven.png` |
| 2 | top right, white | `game/both/colour/charges/charge_sylvan.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_haven.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_sylvan.png` |

#### CHG-2 · Academy, the Dawn Covenant

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 three nested rings at different tilts (an orrery) around a small eight-pointed
star; 2 a sun rising half above a straight horizon line, three long rays
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_academy.png` |
| 2 | top right, white | `game/both/colour/charges/charge_group_dawn-covenant.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_academy.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_group_dawn-covenant.png` |

#### CHG-3 · Necropolis, Inferno

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a skeletal hand gripping the rim of a spoked wheel; 2 a curved harvest sickle
whose blade is a flame
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_necropolis.png` |
| 2 | top right, white | `game/both/colour/charges/charge_inferno.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_necropolis.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_inferno.png` |

#### CHG-4 · Dungeon, the Ashen Court

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a spider with eight legs whose body is a cut gem; 2 a spoked wheel wreathed in
flame
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_dungeon.png` |
| 2 | top right, white | `game/both/colour/charges/charge_group_ashen-court.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_dungeon.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_group_ashen-court.png` |

#### CHG-5 · Stronghold, Bestiary

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a horned beast skull, horns sweeping up and out; 2 a coiled serpent with three
heads rising from the coil
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_stronghold.png` |
| 2 | top right, white | `game/both/colour/charges/charge_swamp-bestiary.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_stronghold.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_swamp-bestiary.png` |

#### CHG-6 · Conflux, Dragon Utopia

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a cogged wheel split into four quarters by a cross; 2 a dragon coiled around a
rayed sun, wings closed
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_conflux.png` |
| 2 | top right, white | `game/both/colour/charges/charge_dragon-utopia.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_conflux.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_dragon-utopia.png` |

#### CHG-7 · the Unbound, the Firstborn

**Prompt** · 1024 × 1024 · negative `NEG-PAIR`

```text
Heraldic charge sheet of paired figures: two figures, each drawn twice with exactly the same silhouette, size and position. White take:
a single flat pure-white silhouette, no shading, no gradient, no outline, bold and simple like a stencil. Aluminium take: the same
silhouette as a solid shape in pale satin aluminium with a fine grainy bead-blasted texture, faint brushed lines, small scratches and
worn edges catching the light; light silvery grey faces, near-white on the bevels and raised edges, soft cool grey only in the recesses;
soft, low-contrast reflections, never dark, never mirror-bright; one metal only, no other colour, no glow unless a subject names a soft
white one; a thick near-black outline with a thin white edge just inside it. No shield, no cast shadow, no background. Not a photograph,
not a plastic CGI render, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each alone in its own equal square
cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each column is one figure: the top
row its white take, the bottom row its aluminium take, the two cells of a column alike in shape, size and position. Detail: each figure
one bold silhouette filling about 75 % of its cell, no inner gap or line thinner than 8 % of the cell, no shield, no frame, no
lettering. The subjects, left column then right column: 1 a broken chain: two links pulled apart, the loose ends hanging; 2 a whole
spoked wheel of stone, complete and unbroken
```

| # | Cell | File (under `textures/ui/icons/`) |
|---|---|---|
| 1 | top left, white | `game/both/colour/charges/charge_group_unbound.png` |
| 2 | top right, white | `game/both/colour/charges/charge_group_firstborn.png` |
| 3 | bottom left, aluminium | `game/both/alu/charges/charge_group_unbound.png` |
| 4 | bottom right, aluminium | `game/both/alu/charges/charge_group_firstborn.png` |

## After generating

1. Look at each sheet's icons side by side at 32 px: one clear shape each, the same scale and light across the sheet.
2. Look at a group's sheets together, on a near-black panel: the same size in the cell, the same number of small details, the same metal
   or the same painting; regenerate the sheet whose icons stand out (busier, plainer, bigger) rather than fixing it by hand.
3. On a paired sheet, compare each column: the same silhouette and pose in both rows; colour only in the top row, no gold, bronze or
   coloured glow in the bottom one.
4. Look for the wrong finish: on aluminium a warm cast or a grimy surface (a slight warm cast may be taken out by desaturating); on a
   coloured icon a flat or cartoon look (thick outlines, flat fills, bubbly shapes, plastic shine) or oversaturated colour.
5. Check mechanical subjects for wheels of different shapes or tilted off their axle, flat side or top-down views, and uneven bow arms.
6. Put the files at their tables' paths under `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/` and add a line to
   `icons/CREDITS.md` with the tool and its licence terms. A take still missing is no gap: the game shows the other look.
