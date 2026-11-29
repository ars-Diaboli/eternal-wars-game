# Spell icon prompts (for an image-generating model)

Prompts for the **spell icons** of the most common spells: the spell book, the spell rows of the hero and town screens, the guild and the
battle's cast list. Six spells a school, chosen because they are the heroes' specialties, the creature casters' spells or the staple
adventure spells ([spells.md](../spells.md)); the other spells follow the same pattern later. Spells are always coloured (ADR-421). Each
is a **square painting**, its effect over a dark backdrop in the school's tones, which the game frames. Generated as **2 × 2 sheets**,
like the icons ([icon-prompts.md](icon-prompts.md)): two sheets a school, the second with two spare cells for second takes.

## Use a prompt

Copy the sheet's **Prompt** block whole; where the model takes a negative prompt, paste `NEG-SPELL` (from
[Negative prompt](#negative-prompt)). Generate at 1024 × 1024, cut the sheet into its four cells and save each as its **File**. The
**Reads as** column is for checking the result; it is not pasted. Generate a school's two sheets one after the other, the first as the
image input of the second where the model takes one. Do not paraphrase the prompts.

**Shared wording**: the style paragraph ("Game spell icon sheet in a realistic painterly…"), the grid sentence ("4 square paintings…")
and the detail rule ("Detail: each spell…") are repeated verbatim in each prompt so each is ready to paste; a change to one of them must
be made in every prompt of this file. Each school's palette paragraph ("Light school: …") appears only in that school's two prompts.

## Negative prompt

**`NEG-SPELL`** (every spell sheet):

```text
text, letters, numbers, labels, frames, borders, grid lines, cell dividers, scenery, ground shadow, photograph, plastic CGI render,
pixel art, blurry, cropped subject, subjects touching or overlapping, two subjects in one cell, cartoon, comic book, anime, manga,
chibi, cute, toy-like, childish, cel shading, flat colours, flat shading, vector art, clip art, sticker, emoji, mobile game icon,
casual game art, thick black outlines, ink line art, exaggerated proportions, oversized head, big eyes, rounded bubbly shapes, glossy
plastic, smooth airbrushed gradients, oversaturated colours, candy colours, spell book, card frame, scroll, whole characters, people,
another school's colours, rainbow colours, cluttered background
```

## Output for every spell icon

- **Sheet**: 2 × 2 at 1024 × 1024, every cell 512 × 512, four square paintings edge to edge; cut as the icons (`magick sheet.png -crop
  2x2@ +repage cell_%d.png`).
- **File**: the spell's id from `spells.csv` (`light.bless.png`) under
  `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/common/colour/spells/`, 32-bit RGBA, 512 × 512. The game shows them at 48 and
  32 px, and draws the school frame and the rank itself.
- **Shape**: one motif that reads at 32 px; the school's colour dominant, so a page of one school reads as one colour.
- **Telling apart**: the spells of one school must differ by shape, not only by detail: a buff, a curse, a bolt and an area spell each
  have their own outline.
- **Spare cell**: a second take of the spell its cell names. Keep the better one.

## Light (Haven)

### SPL-1 · Light: Bless, Shield of faith, Heal, Smite

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Light school: radiant white-gold and warm
sunrise light, pale cream rays, a touch of polished gold; holy, solemn and severe. 4 square paintings arranged in a grid of 2 columns
and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its
effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a sword pointing up, its blade lit white-gold from within, three short rays of light falling
onto it from above; 2 a kite shield seen from the front, outlined by a thin bright halo of white-gold light, a small sun disc on its
field; 3 an open hand palm up, a soft white-gold flame of light rising from it, a few motes drifting upward; 4 a single heavy shaft of
white-gold light striking straight down onto a cracked stone, sparks and a ring of light where it hits
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.bless.png` | a blessed weapon |
| 2 | `light.shield-of-faith.png` | a guarded stack |
| 3 | `light.heal.png` | healing |
| 4 | `light.smite.png` | a holy strike |

### SPL-2 · Light: Sanctuary, Resurrection

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Light school: radiant white-gold and warm
sunrise light, pale cream rays, a touch of polished gold; holy, solemn and severe. 4 square paintings arranged in a grid of 2 columns
and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its
effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a narrow pointed stone arch seen from the front, filled with a curtain of pale gold light, a
small flame at its keystone; 2 a fallen helmet on the ground, a column of white-gold light rising from it and a pale winged shape
forming in the light; 3 a second take of cell 1; 4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.sanctuary.png` | a refuge no one can strike |
| 2 | `light.resurrection.png` | the dead rise again |
| 3 | spare | |
| 4 | spare | |

## Nature (Sylvan)

### SPL-3 · Nature: Entangle, Regrowth, Call lightning, Chain lightning

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Nature school: living leaf green and gold-green
light, amber sap, pale bark and silver-white lightning; wild and old. 4 square paintings arranged in a grid of 2 columns and 2 rows,
each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling
about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of
the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to
right, then bottom row: 1 thick green roots bursting from the ground and coiling tightly around an armoured boot; 2 a young green sprout
with two leaves growing from a cut tree stump, gold-green light spiralling up around it; 3 one forked silver-white lightning bolt
falling from a small dark green-grey storm cloud; 4 a silver-white lightning bolt jumping in three bends between three small glowing
points, each smaller than the last
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.entangle.png` | held in place |
| 2 | `nature.regrowth.png` | healing over time |
| 3 | `nature.call-lightning.png` | one bolt |
| 4 | `nature.chain-lightning.png` | a bolt that jumps |

### SPL-4 · Nature: Swarm, Barkskin

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Nature school: living leaf green and gold-green
light, amber sap, pale bark and silver-white lightning; wild and old. 4 square paintings arranged in a grid of 2 columns and 2 rows,
each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell.
No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling
about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of
the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to
right, then bottom row: 1 a dense dark cloud of tiny insects with amber glints, shaped like a spiral; 2 a clenched fist seen from the
front, covered in thick plates of grey-brown bark with green moss in the cracks; 3 a second take of cell 1; 4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.swarm.png` | a cloud of insects |
| 2 | `nature.barkskin.png` | skin as hard as bark |
| 3 | spare | |
| 4 | spare | |

## Arcana (Academy)

### SPL-5 · Arcana: Magic arrow, Slow, Haste, Frost bolt

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Arcana school: cold pale sky-blue and silver
light, thin precise rune lines, frost white and faint violet; exact and scholarly. 4 square paintings arranged in a grid of 2 columns
and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its
effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a single arrow made of pale-blue light flying diagonally up to the right, a thin trail of
runes behind it; 2 a heavy iron chain with a pale-blue frost-covered padlock, a faint spiral of slowed motion lines around it; 3 a
winged silver boot with three bright pale-blue speed streaks behind it; 4 a long jagged shard of blue-white ice flying diagonally down
to the left, frost crystals breaking off it
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.magic-arrow.png` | a bolt that never misses |
| 2 | `arcana.slow.png` | slowed down |
| 3 | `arcana.haste.png` | sped up |
| 4 | `arcana.frost-bolt.png` | a bolt of ice |

### SPL-6 · Arcana: Dispel, Town portal

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Arcana school: cold pale sky-blue and silver
light, thin precise rune lines, frost white and faint violet; exact and scholarly. 4 square paintings arranged in a grid of 2 columns
and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into
another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its
effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a ring of pale-blue runes shattering into fragments, flying outward from a bright empty
centre; 2 a tall pale-blue glowing doorway of light standing on its own, a tiny silhouette of a town's towers visible through it; 3 a
second take of cell 1; 4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.dispel.png` | magic undone |
| 2 | `arcana.town-portal.png` | the way home |
| 3 | spare | |
| 4 | spare | |

## Death (Necropolis)

### SPL-7 · Death: Curse, Weakness, Drain life, Death cloud

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling its
own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no
borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70 % of its
painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the school's own
tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right, then bottom
row: 1 a cracked sword blade, its edge notched and dull, wrapped in a thin coil of cold green smoke; 2 a skeletal hand loosely grasping
the drooping wrist of a living hand, pale green veins of cold spreading from the touch; 3 a thin stream of red light flowing from a
beating heart into an open bony hand that glows cold green; 4 a billowing cloud of green-grey poisonous fog with a faint skull shape in
its folds
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.curse.png` | a weakened blow |
| 2 | `death.weakness.png` | strength drained |
| 3 | `death.drain-life.png` | life stolen |
| 4 | `death.death-cloud.png` | a poison cloud |

### SPL-8 · Death: Raise dead, Plague

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling its
own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid lines, no
borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70 % of its
painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the school's own
tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right, then bottom
row: 1 a skeletal arm bursting up out of dark earth, cold green light pouring from the grave around it; 2 a black rat sitting on a pale
bone, sickly green fumes rising from its fur; 3 a second take of cell 1; 4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.raise-dead.png` | the slain rise to serve |
| 2 | `death.plague.png` | a plague that spreads |
| 3 | spare | |
| 4 | spare | |

## Chaos (Inferno)

### SPL-9 · Chaos: Fireball, Bloodlust, Firebolt, Terror

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Chaos school: ember red and molten orange fire
with black cores, yellow-white heat at the centre, charcoal smoke; violent and hungry. 4 square paintings arranged in a grid of 2
columns and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a round ball of fire with a white-hot core, bursting outward in a ring of flame and sparks; 2
a horned helmet seen from the front, its eye slits glowing ember red, red mist rising from it; 3 a single spear-shaped bolt of fire
flying diagonally up to the right, a short trail of embers behind it; 4 a wide-open screaming mouth of a pale mask, red light inside,
cracks running across the mask
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.fireball.png` | an area of fire |
| 2 | `chaos.bloodlust.png` | battle fury |
| 3 | `chaos.firebolt.png` | one bolt of fire |
| 4 | `chaos.terror.png` | fear and flight |

### SPL-10 · Chaos: Inferno, Hellfire

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Chaos school: ember red and molten orange fire
with black cores, yellow-white heat at the centre, charcoal smoke; violent and hungry. 4 square paintings arranged in a grid of 2
columns and 2 rows, each filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses
into another cell. No grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft
dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons,
top row left to right, then bottom row: 1 a column of roaring fire twisting upward from a cracked black ground, a dark smoke crown above
it; 2 a wall of fire sweeping across the cell from top to bottom, a band of black ash in its wake; 3 a second take of cell 1; 4 a second
take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.inferno.png` | a burning pillar |
| 2 | `chaos.hellfire.png` | a burning line across the field |
| 3 | spare | |
| 4 | spare | |

## Shadow (Dungeon)

### SPL-11 · Shadow: Blind, Confusion, Shadow step, Despair

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Shadow school: deep violet and black, a thin
silver-violet rim light, curling dark smoke; quiet, sly and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each
filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No
grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling
about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of
the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to
right, then bottom row: 1 an open eye seen front-on, a band of black smoke drawn across it like a blindfold, a violet glint on its edge;
2 three small violet sparks circling in tangled loops around an empty centre, the loops crossing each other; 3 a dark footprint on the
left and a matching footprint on the right, a curling ribbon of violet smoke joining them; 4 a lowered war banner on a broken pole, its
cloth hanging limp and torn, violet mist pooling at its foot
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `shadow.blind.png` | cannot see |
| 2 | `shadow.confusion.png` | lost and confused |
| 3 | `shadow.shadow-step.png` | a step through shadow |
| 4 | `shadow.despair.png` | hope lost |

### SPL-12 · Shadow: Dark bolt, Dimension door

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Shadow school: deep violet and black, a thin
silver-violet rim light, curling dark smoke; quiet, sly and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each
filling its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No
grid lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling
about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of
the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to
right, then bottom row: 1 a jagged black bolt with a violet rim light striking diagonally down, a crack of violet light where it lands;
2 a narrow dark violet rift standing upright, its edges lit silver-violet, a faint second rift far behind it; 3 a second take of cell 1;
4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `shadow.dark-bolt.png` | a bolt of darkness |
| 2 | `shadow.dimension-door.png` | a leap across the map |
| 3 | spare | |
| 4 | spare | |

## After generating

1. Put each school's six icons side by side at 32 px: each is named at a glance, and the school's colour carries the page.
2. Put a school's two sheets side by side: the same size of motif, the same backdrop and the same amount of detail; regenerate the sheet
   that stands out.
3. Put two schools side by side: no icon of one could pass for the other's.
4. Check for a cartoon look (thick outlines, flat colour fills, bubbly shapes, plastic shine, doll-like faces) and regenerate such a
   sheet.
5. Put the files, named by the spell id alone (`light.bless.png`), in
   `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/common/colour/spells/` and add a line to `icons/CREDITS.md` with the tool and
   its licence terms.
