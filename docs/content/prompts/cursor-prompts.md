# Cursor prompts (for an image-generating model)

Prompts for the **mouse cursors** (ADR-204, ADR-421, ADR-423): a plain arrow on menus and screens, a horse on the adventure map, one cursor
per action in battle. Every cursor has **both looks**, shown by the player's Cursors setting: **coloured**, painted in its own natural
colours, and **aluminium**, the pale satin metal of the UI icons (ADR-312) in a thick dark outline. They are generated like the icons drawn
both ways ([icon-prompts.md](icon-prompts.md#sheets-and-groups)): **paired 2 × 2 sheets**, each column one cursor, the top row its
coloured take, the bottom row its aluminium take, so both takes keep one silhouette and one hotspot.

## Use a prompt

Copy the sheet's **Prompt** block whole; where the model takes a negative prompt, paste the negative block the Prompt line names (from
[Negative prompts](#negative-prompts)). Generate at 1024 × 1024, cut the sheet into its four cells and save each as its **File**. The
**Hotspot** column is not pasted: it is where the pointing part must land, checked after cutting. Generate the sheets one after another,
the first good one as the image input of the others where the model takes one, so every cursor has one scale and light. If a row takes
the other row's look (colour on the aluminium, grey on the coloured), regenerate; do not paraphrase the prompts.

**Shared wording**: the style paragraph ("Game mouse cursor sheet of paired cursors…"), the horse paragraph of the adventure sheets
("Every horse is the same horse…"), the grid sentence ("4 separate icons…"), the rows sentence ("Each column is one subject…") and the
detail rule ("Detail: each cursor…") are repeated verbatim in each prompt so each is ready to paste; a change to one of them must be made
in every prompt of this file.

## Negative prompts

**`NEG-CURSOR`** (every cursor sheet but CUR-12):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, a different shape or
pose in the two rows, colour on the aluminium row, gold or bronze aluminium, a grey colour row, smooth chrome, mirror polish, blackened
metal, cartoon, comic book, anime, chibi, cute, toy-like, emoji, sticker, mobile game icon, vector clip art, glossy plastic, bubbly
rounded shapes, neon, oversaturated colours, candy colours
```

**`NEG-CURSOR-MECH`** (CUR-12, with the bow):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, background, scenery, ground shadow, drop shadow, photograph,
plastic CGI render, pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, a different shape or
pose in the two rows, colour on the aluminium row, gold or bronze aluminium, a grey colour row, smooth chrome, mirror polish, blackened
metal, cartoon, comic book, anime, chibi, cute, toy-like, emoji, sticker, mobile game icon, vector clip art, glossy plastic, bubbly
rounded shapes, neon, oversaturated colours, candy colours, asymmetric bow arms, bent or doubled string, extra arms, floating or
disconnected parts
```

## Output for every cursor

- **Sheet**: 2 × 2 at 1024 × 1024, every cell 512 × 512, transparent background; cut as the icons (`magick sheet.png -crop 2x2@ +repage
  cell_%d.png`).
- **File**: `<look>/cursor_<group>_<id>.png` under `src/Godot/EternalWars.Godot.Assets/textures/ui/cursors/`, the look `colour` or
  `alu`; 32-bit RGBA, 64 × 64 in the game, cut from the 512 px cell; shown at 43 and 32. One still image a cursor, no animation.
- **Hotspot**: given per cursor in 1/8 of the cell from the top left (`1,1` is 64 px in at 512 px), the same in both looks. The **pointing
  part touches the hotspot**: the arrow's tip, the sword's point, the centre of a ring. A cursor redrawn with a moved hotspot needs its
  row changed in `GameCursors.Definition`.
- **Shape**: reads at 32 px over a busy 3D map: one clear silhouette, a dark edge (on aluminium a thick outline, about 5 % of the cell)
  and a light inner edge, no thin lines, no text or numbers (the game draws the days a move takes).
- **Colour**: the coloured take in its subject's natural colours, muted; the aluminium take pale aluminium only, light silvery grey to
  near-white, grainy and satin, never dark or mirror-bright, the one colour the dark red inside the blocked sign; spells and the portal
  are told apart by their shape and a soft glow.
- **Spare cell**: a second take of the cursor its cell names.

## Menus and screens

The pointer on menus, the town and hero screens and panels; busy while a computer turn plays or a game loads; blocked where a
click does nothing.

### CUR-1 · Pointer, Busy

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 the standard computer arrow pointer shape, tip at the top left, tilted about 30°, a short tail, a bevel
along its edges (in colour polished brass with a darker bronze bevel); 2 a small upright hourglass in a frame, fine sand running into
the lower bulb (in colour a dark wood frame, clear glass, pale sand)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_ui_pointer.png` | `0,0` (the tip) |
| 2 | top right, colour | `colour/cursor_ui_busy.png` | `4,4` (centre) |
| 3 | bottom left, aluminium | `alu/cursor_ui_pointer.png` | `0,0` (the tip) |
| 4 | bottom right, aluminium | `alu/cursor_ui_busy.png` | `4,4` (centre) |

### CUR-2 · Blocked, Teleport

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a round ring with one diagonal bar from top left to bottom right, dark red inside the ring (in colour a
dark iron ring and bar); 2 a ring of sparks round an empty dark centre, like a small portal seen from the front, a soft glow (in colour
pale violet sparks, a soft violet glow; in aluminium white sparks, a soft white glow)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_ui_blocked.png` | `4,4` |
| 2 | top right, colour | `colour/cursor_bat_teleport.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_ui_blocked.png` | `4,4` |
| 4 | bottom right, aluminium | `alu/cursor_bat_teleport.png` | `4,4` |

The two rings share a sheet so they keep one size; the teleport cursor is a battle one.

## Adventure map

### CUR-3 · Move, Visit

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. Every horse is the same horse: a war horse like a small statuette, in
colour a dapple grey with a dark grey mane and tail and a dark red leather bridle, in aluminium near-white on the muscles with a soft
grey mane and tail and a plain bridle; in pure side profile facing right unless the subject says otherwise. 4 separate icons arranged in
a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the
two cells of a column alike in shape, pose, size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear
silhouette with at most two small details, no thin lines, its pointing part where the subject says; no ground, no scenery, no second
object unless the subject names it. The subjects, left column then right column: 1 the horse galloping to the right, all four legs off
the ground; 2 the horse rearing up, front hooves raised high, facing right
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_adv_move.png` | `4,7` (under its hooves) |
| 2 | top right, colour | `colour/cursor_adv_visit.png` | `4,7` |
| 3 | bottom left, aluminium | `alu/cursor_adv_move.png` | `4,7` (under its hooves) |
| 4 | bottom right, aluminium | `alu/cursor_adv_visit.png` | `4,7` |

### CUR-4 · Attack, Exchange

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. Every horse is the same horse: a war horse like a small statuette, in
colour a dapple grey with a dark grey mane and tail and a dark red leather bridle, in aluminium near-white on the muscles with a soft
grey mane and tail and a plain bridle; in pure side profile facing right unless the subject says otherwise. 4 separate icons arranged in
a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the
two cells of a column alike in shape, pose, size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear
silhouette with at most two small details, no thin lines, its pointing part where the subject says; no ground, no scenery, no second
object unless the subject names it. The subjects, left column then right column: 1 the horse's head and neck facing right, two crossed
swords behind it (in colour steel blades, brown leather grips); 2 two horse heads facing each other, a curved double-headed arrow
between them (in colour a brass arrow)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_adv_attack.png` | `4,4` |
| 2 | top right, colour | `colour/cursor_adv_exchange.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_adv_attack.png` | `4,4` |
| 4 | bottom right, aluminium | `alu/cursor_adv_exchange.png` | `4,4` |

### CUR-5 · Enter town, Spell

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. Every horse is the same horse: a war horse like a small statuette, in
colour a dapple grey with a dark grey mane and tail and a dark red leather bridle, in aluminium near-white on the muscles with a soft
grey mane and tail and a plain bridle; in pure side profile facing right unless the subject says otherwise. 4 separate icons arranged in
a grid of 2 columns and 2 rows, each alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and
with the same light; nothing crosses into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers.
Transparent background, PNG with alpha. Each column is one subject: the top row its colour take, the bottom row its aluminium take, the
two cells of a column alike in shape, pose, size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear
silhouette with at most two small details, no thin lines, its pointing part where the subject says; no ground, no scenery, no second
object unless the subject names it. The subjects, left column then right column: 1 the horse walking right towards a small stone gate
arch, its rump at the left edge (in colour a grey stone arch); 2 a swirl of sparks round a small bright star at the centre, a soft glow
(in colour pale blue sparks round a white star; in aluminium white sparks, a soft white glow)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_adv_enter-town.png` | `4,7` |
| 2 | top right, colour | `colour/cursor_adv_spell.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_adv_enter-town.png` | `4,7` |
| 4 | bottom right, aluminium | `alu/cursor_adv_spell.png` | `4,4` |

### CUR-6 · Select hero, Select town

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a plain knight's helmet in three-quarter view, a small plume (in colour a steel helmet, a dark red
plume); 2 a small stone keep with one tower and a conical roof, seen from the front (in colour grey stone, a slate-blue roof)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_adv_select-hero.png` | `4,4` |
| 2 | top right, colour | `colour/cursor_adv_select-town.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_adv_select-hero.png` | `4,4` |
| 4 | bottom right, aluminium | `alu/cursor_adv_select-town.png` | `4,4` |

### CUR-7 · Dig, Siege

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a short shovel stuck in the ground at an angle, a little heap of earth beside it (in colour a wooden
haft, an iron blade, brown earth); 2 a round boulder flying into a broken piece of stone wall, chips flying (in colour grey stone)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_adv_dig.png` | `4,7` (the blade's tip) |
| 2 | top right, colour | `colour/cursor_bat_siege.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_adv_dig.png` | `4,7` (the blade's tip) |
| 4 | bottom right, aluminium | `alu/cursor_bat_siege.png` | `4,4` |

The siege cursor is a battle one; it shares the digging tool's sheet so the two subjects with stone and earth keep one look.

## Battle

### Melee attack, by side

One sword, the same on all eight cursors, filling its cell, the hilt towards the side the attacker strikes from; the file names that side.
The point is the hotspot: when cut, the sword is placed so its point lands one eighth in from the edges it points at. If the model cannot
keep the swords alike, generate CUR-8 and CUR-9 and mirror them: `from-w`, `from-sw` and `from-nw` are `from-e`, `from-se` and `from-ne`
mirrored left to right, `from-s` is `from-n` flipped upside down.

#### CUR-8 · Melee from N, from NE

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a straight sword, points straight down, hilt at the top (in colour a steel blade, a brass cross-guard,
a dark red leather grip; in aluminium a satin blade, a darker grey cross-guard and grip); 2 a straight sword, points down-left, hilt at
the top right (in colour a steel blade, a brass cross-guard, a dark red leather grip; in aluminium a satin blade, a darker grey
cross-guard and grip)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_melee_from-n.png` | `4,7` (the point) |
| 2 | top right, colour | `colour/cursor_bat_melee_from-ne.png` | `1,7` (the point) |
| 3 | bottom left, aluminium | `alu/cursor_bat_melee_from-n.png` | `4,7` (the point) |
| 4 | bottom right, aluminium | `alu/cursor_bat_melee_from-ne.png` | `1,7` (the point) |

#### CUR-9 · Melee from E, from SE

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a straight sword, points left, hilt at the right (in colour a steel blade, a brass cross-guard, a dark
red leather grip; in aluminium a satin blade, a darker grey cross-guard and grip); 2 a straight sword, points up-left, hilt at the
bottom right (in colour a steel blade, a brass cross-guard, a dark red leather grip; in aluminium a satin blade, a darker grey
cross-guard and grip)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_melee_from-e.png` | `1,4` (the point) |
| 2 | top right, colour | `colour/cursor_bat_melee_from-se.png` | `1,1` (the point) |
| 3 | bottom left, aluminium | `alu/cursor_bat_melee_from-e.png` | `1,4` (the point) |
| 4 | bottom right, aluminium | `alu/cursor_bat_melee_from-se.png` | `1,1` (the point) |

#### CUR-10 · Melee from S, from SW

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a straight sword, points straight up, hilt at the bottom (in colour a steel blade, a brass cross-guard,
a dark red leather grip; in aluminium a satin blade, a darker grey cross-guard and grip); 2 a straight sword, points up-right, hilt at
the bottom left (in colour a steel blade, a brass cross-guard, a dark red leather grip; in aluminium a satin blade, a darker grey
cross-guard and grip)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_melee_from-s.png` | `4,1` (the point) |
| 2 | top right, colour | `colour/cursor_bat_melee_from-sw.png` | `7,1` (the point) |
| 3 | bottom left, aluminium | `alu/cursor_bat_melee_from-s.png` | `4,1` (the point) |
| 4 | bottom right, aluminium | `alu/cursor_bat_melee_from-sw.png` | `7,1` (the point) |

#### CUR-11 · Melee from W, from NW

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a straight sword, points right, hilt at the left (in colour a steel blade, a brass cross-guard, a dark
red leather grip; in aluminium a satin blade, a darker grey cross-guard and grip); 2 a straight sword, points down-right, hilt at the
top left (in colour a steel blade, a brass cross-guard, a dark red leather grip; in aluminium a satin blade, a darker grey cross-guard
and grip)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_melee_from-w.png` | `7,4` (the point) |
| 2 | top right, colour | `colour/cursor_bat_melee_from-nw.png` | `7,7` (the point) |
| 3 | bottom left, aluminium | `alu/cursor_bat_melee_from-w.png` | `7,4` (the point) |
| 4 | bottom right, aluminium | `alu/cursor_bat_melee_from-nw.png` | `7,7` (the point) |

### Shooting, spells and moving

#### CUR-12 · Shoot, Weak shot

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR-MECH`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a drawn short bow seen from the front, an arrow nocked and pointing up-left, mirror-symmetric arms (in
colour dark wood, a leather grip, a steel arrowhead); 2 the same arrow without the bow, snapped in the middle, the two halves slightly
apart (in colour a wooden shaft, a steel head, grey feathers)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_shoot.png` | `0,0` (the arrow's tip, up-left) |
| 2 | top right, colour | `colour/cursor_bat_shoot-weak.png` | `0,0` |
| 3 | bottom left, aluminium | `alu/cursor_bat_shoot.png` | `0,0` (the arrow's tip, up-left) |
| 4 | bottom right, aluminium | `alu/cursor_bat_shoot-weak.png` | `0,0` |

#### CUR-13 · Spell, Area spell

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 a short wand pointing up-left, a small bright star at its tip with a soft glow (in colour a dark wood
wand, a pale gold star; in aluminium a soft white glow); 2 a round target ring with four short marks at the top, bottom, left and right,
a spark at the centre (in colour a brass ring, a red spark)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_spell.png` | `0,0` (the star) |
| 2 | top right, colour | `colour/cursor_bat_spell-area.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_bat_spell.png` | `0,0` (the star) |
| 4 | bottom right, aluminium | `alu/cursor_bat_spell-area.png` | `4,4` |

#### CUR-14 · Walk, Fly

**Prompt** · 1024 × 1024 · negative `NEG-CURSOR`

```text
Game mouse cursor sheet of paired cursors in a realistic painterly dark-fantasy style: two subjects, each drawn twice with exactly the
same silhouette, pose, size and position, once painted in colour and once cast in aluminium. Colour take: a real object in its own
natural materials and colours (steel, brass, leather, wood, stone, glass) with true material texture and small wear, two or three muted
colours, a soft glow only where a subject names one, a clean dark edge round the silhouette and a light rim on its upper left so it
reads over a busy map. Aluminium take: the same shape made as a real cast and machined object in pale satin aluminium with a fine grainy
bead-blasted texture, faint brushed lines, small scratches and worn edges catching the light; light silvery grey faces, near-white on
the bevels and raised edges, soft cool grey only in the recesses; soft, low-contrast reflections, never dark, never mirror-bright; one
metal only, no other colour, no glow unless a subject names a soft white one; a thick near-black outline with a thin white edge just
inside it. Light from the top left on every cursor, no cast shadow, no background. Flat front or side view as each subject says. Not a
photograph, not a plastic CGI render, not a cartoon, no pixel art. 4 separate icons arranged in a grid of 2 columns and 2 rows, each
alone in its own equal square cell, centred with about 10 % empty margin, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Transparent background, PNG with alpha. Each
column is one subject: the top row its colour take, the bottom row its aluminium take, the two cells of a column alike in shape, pose,
size and position. Detail: each cursor one subject filling about 80 % of its cell, a clear silhouette with at most two small details, no
thin lines, its pointing part where the subject says; no ground, no scenery, no second object unless the subject names it. The subjects,
left column then right column: 1 an armoured sabaton (a knight's boot) in side profile, facing right, mid-step (in colour steel plates,
brown leather straps); 2 one spread feathered wing rising to the right (in colour white feathers with grey tips)
```

| # | Cell | File (under `textures/ui/cursors/`) | Hotspot |
|---|---|---|---|
| 1 | top left, colour | `colour/cursor_bat_walk.png` | `4,7` (the sole) |
| 2 | top right, colour | `colour/cursor_bat_fly.png` | `4,4` |
| 3 | bottom left, aluminium | `alu/cursor_bat_walk.png` | `4,7` (the sole) |
| 4 | bottom right, aluminium | `alu/cursor_bat_fly.png` | `4,4` |

## After generating

1. Look at every cursor at 32 px on a dark and on a light background: one clear shape; the aluminium take with no colour cast (desaturate
   by hand only a slight tint, regenerate a coloured one), the coloured take readable over green, brown and snow ground.
2. Compare each column: the same silhouette and pose in both rows, so the hotspot is the same in both looks.
3. Check the hotspot: the pointing part lands on the cell given in the table.
4. Cut each cursor to 64 × 64 with its pointing part on the hotspot (the arrow's tip one pixel in from the top left, the hooves, boot and
   shovel at 7/8 down, the swords' points as in their table, the others centred), put the files in
   `src/Godot/EternalWars.Godot.Assets/textures/ui/cursors/colour/` and `cursors/alu/` and update `cursors/CREDITS.md`.
