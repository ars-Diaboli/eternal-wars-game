# Spell book prompts (for an image-generating model)

Prompts for the **painted pieces of the spell book** (ADR-493): the open book the adventure map, the hero screen and the battle show. The
book draws every piece in code until its file exists (the leather and the parchment in `shaders/ui_spellbook.gdshader`, the rest with
shapes), so each file can land on its own and replaces only its piece. The mage guild keeps its own look and uses none of them. The spell
pictures on the pages are the spell icons ([spell-icon-prompts.md](spell-icon-prompts.md)); a spell without one shows its school's emblem.

## Use a prompt

Every prompt below is **one ready block**: copy it whole into the model, as it is; where the model takes a negative prompt, give it
`BOOK-NEG`. Generate at the size given, cut away nothing, and save as the **File** named above the prompt. The style paragraph that opens
every prompt ("Painted game interface piece…") is repeated verbatim so each is ready to paste; a change to it must be made in every prompt
of this file. Generate the leather first and give it as the image input of the others where the model takes one, so the metals and the
leather match.

## Negative prompt

**`BOOK-NEG`** (every piece):

```text
text, letters, runes, numbers, labels, logos, watermark, signature, frame around the image, scene, background scenery, table, hands,
characters, photograph, plastic CGI render, pixel art, cartoon, anime, cel shading, flat colours, vector art, clip art, sticker,
mobile game UI, glossy plastic, chrome, neon, oversaturated colours, thick black outlines, blurry, cropped object, perspective view,
tilted object, drop shadow on a backdrop
```

## Output for every piece

- **Folder**: `src/Godot/EternalWars.Godot.Assets/textures/ui/spellbook/`, the game loads `res://shared/textures/ui/spellbook/`.
- **Names**: `ui_spellbook_<id>.png`, the ids as in the table.
- **Format**: PNG. The surfaces (leather, page) are opaque RGB; every other piece is **32-bit RGBA with a transparent background**: if
  the model cannot give alpha, generate on flat pure green (#00FF00) and key it out, keeping the soft edges.
- **Front view, flat**: every piece is seen straight on, lit from the upper left, with no cast shadow on any background; the game draws the
  shadows.
- **Tinted pieces**: the ribbon and the flourish are coloured by the game (the ribbon in its school's colour, the flourish in ink), so
  they are painted pale, as said in their prompts.

| Id | Shown at | Generate at | Alpha | Where |
|---|---|---|---|---|
| `leather` | the cover, tiled | 1024 × 1024, seamless | no | the cover round the pages |
| `page` | 554 × 694 a page | 1024 × 1280 | no | the left page; the right is it mirrored |
| `corner` | 84 × 84 | 512 × 512 | yes | the cover's top left corner; the others are it mirrored |
| `ribbon` | 96 × 54 | 512 × 288 | yes | a chapter's bookmark on the right edge |
| `medallion` | 141 × 141 | 512 × 512 | yes | the frame round a spell's picture |
| `rank` | 44 × 44 | 256 × 256 | yes | the badge of a spell's rank II or III; the game writes the numeral |
| `flourish` | 280 × 18 | 1120 × 72 | yes | under a page's heading |
| `seal` | 68 × 68 | 512 × 512 | yes | the wax seal that closes the book |
| `plaque` | 168 × 52 | 1008 × 312 | yes | the mana at the foot |
| `page-curl` | 72 × 72 | 512 × 512 | yes | a page's lifted bottom right corner, turns the page; the left is it mirrored |
| `tab` | 170 × 62 | 1024 × 512, saved at 256 × 128 | yes | a category tab on the top edge (nine-slice, 16 px rim) |
| `mana` | 32 × 32 | 256 × 256 | yes | the mana crystal on the plaque |

## Surfaces

### `ui_spellbook_leather.png`

**Prompt** · 1024 × 1024 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a seamless tileable texture of old oxblood-red book leather, deep red-brown with darker creases, a fine natural pebble grain, faint
scuffs and rubbed lighter patches, slightly oily sheen; even lighting across the whole image with no vignette, no stitching, no tooling,
no edges, so it repeats without seams in both directions
```

### `ui_spellbook_page.png`

**Prompt** · 1024 × 1280 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: one blank page of an old vellum book seen flat from the front, filling the image edge to edge: warm cream parchment with a fine
fibre texture, faint foxing spots, a few pale water stains near the outer edges, the edges slightly darker and aged; the right edge (the
spine side) darkens softly into the binding's shadow over the last tenth of the width. The middle stays clean and light so dark ink reads
on it; nothing written, no ruled lines, no illustrations
```

## Metalwork

### `ui_spellbook_corner.png`

**Prompt** · 512 × 512 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a book cover's corner guard of cast brass for the top left corner, an L-shaped piece whose two arms run along the top and left
edges of the image and meet in the top left corner, the inner edge cut in a pointed Gothic leaf curve, an engraved vine scroll along the
arms, one domed rivet at the corner; dark tarnish in the recesses, bright worn brass on the raised edges. Transparent background, PNG with
alpha: only the metal, nothing outside it
```

### `ui_spellbook_medallion.png`

**Prompt** · 512 × 512 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a picture frame of gilded bronze, square with softly rounded corners, a raised bead moulding with a fine twisted rope pattern and a
small rosette at each corner, warm gold highlights and dark brown-gold in the grooves; the frame is a narrow band around the outside and
its square opening, which takes 74 % of the image's width, is empty. Transparent background and transparent opening, PNG with alpha: only
the frame itself
```

### `ui_spellbook_rank.png`

**Prompt** · 256 × 256 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a small round badge, a ring of polished gold with a fine beaded rim around a domed centre of dark oxblood-red enamel, a soft
highlight on the upper left of the ring; the centre is plain and empty, the game writes a numeral on it. Transparent background, PNG with
alpha: only the badge, touching the image's edges
```

### `ui_spellbook_plaque.png`

**Prompt** · 1008 × 312 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a short plaque about three times as wide as it is tall, a panel of dark oxblood leather set in a thin frame of worn brass with a small rivet at each end, a
fine gold tooled line just inside the frame, the leather plain and even across the middle so a gem and a number can be set on it; the
plaque fills the image from edge to edge with straight sides. Transparent background, PNG with alpha: only the plaque
```

### `ui_spellbook_mana.png`

**Prompt** · 256 × 256 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a single faceted crystal in the shape of a drop, deep sapphire blue, lit from within with a pale blue glow at its heart, sharp
white highlights on its upper left facets; upright and centred, filling most of the image. Transparent background, PNG with alpha: only
the crystal and its faint glow
```

## Leather, silk and wax

### `ui_spellbook_tab.png`

**Prompt** · 1024 × 512, saved at 256 × 128 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a book's index tab of oxblood leather, a wide rectangle with its top corners rounded and its bottom edge straight, a thin gold
tooled line running parallel to its top and sides close to the edge, the leather plain and even across the whole middle so a word can be
written on it; it fills the image from edge to edge. Transparent background, PNG with alpha: only the tab
```

### `ui_spellbook_ribbon.png`

**Prompt** · 512 × 288 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a wide bookmark ribbon of heavy silk lying flat and horizontal, very pale ivory-white so it can be dyed, a fine row of gold
stitching along its top and bottom edges, its left end cut straight at the image's edge and its right end cut in a swallowtail notch, a
soft sheen across the upper half and gentle folds; filling the image's height. Transparent background, PNG with alpha: only the ribbon
```

### `ui_spellbook_seal.png`

**Prompt** · 512 × 512 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a round seal of deep crimson sealing wax seen from above, its edge irregular where the wax spread, a raised rim and a pressed
emblem of a simple eight-pointed star in its centre, glossy highlights on the upper left, darker wax in the hollows; centred and filling
most of the image. Transparent background, PNG with alpha: only the wax
```

## Paper and ink

### `ui_spellbook_page-curl.png`

**Prompt** · 512 × 512 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: the bottom right corner of a parchment page lifted and curled toward the viewer: a triangle of the page's cream back folded over
along a diagonal from the top right to the bottom left of the image, its fold softly shaded, a thin shadow under the lifted paper; the
part above the diagonal is empty. Transparent background, PNG with alpha: only the curled paper and its shadow
```

### `ui_spellbook_flourish.png`

**Prompt** · 1120 × 72 · negative `BOOK-NEG`

```text
Painted game interface piece for a dark-fantasy strategy game's spell book, in a realistic painterly style like a detailed digital oil
painting: real materials (aged leather, gold leaf, worn brass, parchment, silk, wax), soft warm light from the upper left, fine detail
and subtle colour variation, believable wear and age; front view, flat, filling the image. Not a photograph, not a plastic CGI render. The
piece: a calligraphic divider drawn with a broad quill, a thin horizontal line swelling and tapering from both ends toward a small diamond
ornament in the centre, with a delicate curl on each side of the diamond; symmetric, pure white strokes only, so the game can colour
them as ink. Transparent background, PNG with alpha: only the strokes
```
