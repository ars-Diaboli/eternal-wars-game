# Creature icon prompts (for an image-generating model)

Prompts for the **creature portraits**: the army slots of the hero, town and exchange screens, the tavern, the dwellings, the battle's
initiative bar and the creature windows. One portrait for each creature in `creatures.csv`, generated as **sheets of 2 (one row)**:
a sheet holds one creature line, **the base on the left and its upgrade on the right**, so the pair comes out as the same creature; a
creature without an upgrade shares a sheet with another, or with a second take of itself. The designs are original: the prompts never
imitate another game's creatures.

## Use a prompt

1. Open the faction's file (see [Factions](#factions)) and copy a sheet's prompt block whole.
2. Where the model takes a negative prompt, paste [`NEG-CREATURE`](#negative-prompt) as it.
3. Generate at the size on the sheet's line, cut the sheet and save each cell as the **File** its table gives (`<File>.png`).
4. Do not paraphrase a prompt or a subject.

## Resting poses

Use the same resting silhouette in the portrait, combat model and adventure guard. Balance the
weight over the feet or mount. Keep a natural bend in the elbows, a relaxed grip and a clear view of
the face. Leave bows undrawn, keep blades clear of the face and carry heavy objects near the body.
Show a caster's empty hand at rest. Reserve the swing, draw, throw and spell release for animation.

Remove suspended projectiles, lightning bolts, drifting smoke, loose embers, sparks and ice shards.
Keep the creature's own material, including living flame, a cloud tail or luminous seams in stone.
Show equipment and posture clearly enough to distinguish upgrades without an effect.

Let long cloaks fall close to the body, ending near the boots. Keep the hands, weapons and feet
readable. Set riding cloaks against the saddle or along the back of the mount, clear of the tail.
Use the same fall and border on both skinned models. Check the sides and rear during movement.

## Negative prompt

**`NEG-CREATURE`** (every creature sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped head, the two icons touching or overlapping, two separate figures standing in one cell, cartoon, comic book, anime, manga, chibi,
cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon, casual game
art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy plastic,
smooth airbrushed gradients, oversaturated colours, candy colours, background scenery, ground, frame, card border, the head cut off at
the cell's edge, a man-sized creature's feet cut off, the body drawn smaller to fit a weapon, tail or wings inside the cell, a giant
creature drawn small, a riderless mount where a rider is asked for, monster-toy look, friendly expression, modern clothes, real-world symbols, another
game's creature design, faded colours, washed out, low contrast, desaturated, hazy, glow, aura, mist or haze around the figure, grey cast, muddy colours, sci-fi, robot, mecha,
upgrade identical to its base, mid-attack pose, spell effects, lightning bolts, smoke trails, floating sparks, ice balls, fireballs
```

## Shared wording

Every creature prompt repeats three passages word for word, so that each prompt is ready to paste: the creature style ("Game
creature portrait sheet in a realistic painterly…"), its faction's look ("Haven creatures: …" and so on) and the row sentence ("2
separate icons side by side…"). Every backdrop prompt starts with the same backdrop style ("Square painted
background for a creature portrait…"). A change to one of them is made in every prompt that holds it: search the faction files for its
first words.

## Output for every portrait

- **Sheet**: 1 row of 2 at 1024 × 768, every cell 512 × 768 (2 wide by 3 tall), transparent background; cut as the icons.
- **File**: `icon_creature_<creature id>.png` with the id from `creatures.csv` (`icon_creature_haven.footman.png`), 32-bit RGBA, 512 × 512.
- **Scale**: one scale for every portrait, so a portrait shows how big its creature is. The creature is scaled by its body, from the
  top of the head to the feet, leaving out weapons, wings, tails and plumes, to its `size` in `creatures.csv`: a Small creature's body
  338 px (two thirds of the square), a Medium one's 430 px, a Large one's 496 px (the head at the square's top edge). The feet stand
  16 px above the bottom; the cell's middle stays the square's middle. A sheet's base and upgrade are scaled together, by the mean of
  their two bodies, so the upgrade stays the larger, but never so large that the larger one's head leaves the square. Whatever then runs past the square's edges (a spear, a lance, a
  tail, a wing, a dragon's hindquarters) is cut off there: a cut weapon or tail keeps the sense of size, a creature shrunk to fit it
  loses it.
- **Framing**: the army strip and the battle timeline show a portrait cut to 2:3 (taller than wide) through the middle, which is the
  cell: the head is always whole inside it, the portrait shifted sideways when a long creature's head would leave it. A man-sized or horse-sized creature shows from the head to the feet; a giant creature or a
  dragon shows its head, chest and forelegs, the rest running off the edges.
- **Facing**: always to the right, the attacker's side; the game mirrors a portrait where it needs the other way.
- **Telling apart**: a base creature and its upgrade share the face and build; the upgrade is larger, heavier armed, more ornate and
  richer in colour, with at least one new feature that shows at 48 px (a weapon, a crown, a material, a colour). The base stays plain.
  Two creatures of one town never share a silhouette or a material.
- **Colour**: high contrast and rich, deep colours, never faded or washed out.
- **Backdrop**: the portrait itself is transparent; the game puts the town's backdrop behind it *(proposal)*.

## Factions

One file a faction: its sheets' prompts, which cell is which file, and its backdrop prompt.

| File |
|---|
| [Haven](creature-icons/haven.md) |
| [Sylvan](creature-icons/sylvan.md) |
| [Academy](creature-icons/academy.md) |
| [Necropolis](creature-icons/necropolis.md) |
| [Inferno](creature-icons/inferno.md) |
| [Dungeon](creature-icons/dungeon.md) |
| [Stronghold](creature-icons/stronghold.md) |
| [Bestiary](creature-icons/swamp-bestiary.md) |
| [Conflux](creature-icons/conflux.md) |
| [Dragon Utopia](creature-icons/dragon-utopia.md) |
| [Neutral](creature-icons/neutral.md) |

## Backdrops

One painted backdrop a faction, generated alone from the ready prompt under **Backdrop** in its faction's file, 1024 × 1024, saved as
`creature_backdrop_<town>.png` (opaque, the game scales it). A creature keeps its own faction's backdrop wherever it is hired; neutral
creatures use `neutral`, except those that belong to a town by lore, which are drawn in its style and use its backdrop: the Academy's
thane, thunder thane, efreet and golden golem, the Necropolis' specter, banshee, mummy and lich dragon, the Sylvan timber and dire
wolves, the Inferno gogs and breeders, and the Bestiary jungle horror and jungle terror. Hero portraits use the same backdrops
([hero-town-icon-prompts.md](hero-town-icon-prompts.md)).

## After generating

1. Put each base and its upgrade side by side: the same creature, clearly upgraded.
2. Put a town's eighteen portraits side by side at 48 px: each is named at a glance, no two share a silhouette.
3. Crop a portrait to the army slot's 2:3 through the middle: the whole head still shows (a weapon, tail or wing may be cut).
4. Put a town's Small, Medium and Large portraits side by side: the same-sized creatures stand equally tall, the bigger ones are
   bigger.
5. Check for a cartoon look (thick outlines, flat fills, big eyes, a friendly face, toy-like proportions) and regenerate such a
   sheet.
6. Put the files in `src/Godot/EternalWars.Godot.Assets/textures/ui/creatures/` *(proposal)* and add a line to its `CREDITS.md` with the
   tool and its licence terms.
