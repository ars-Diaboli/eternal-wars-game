# Spell icon prompts (for an image-generating model)

Prompts for the **spell icons** of every spell ([spells.md](../spells.md)): the spell book, the spell rows of the hero and town screens,
the guild and the battle's cast list. Spells are always coloured (ADR-421). Each is a **square painting**, its effect over a dark
backdrop in the school's tones, which the game frames. Generated as **2 × 2 sheets**, like the icons ([icon-prompts.md](icon-prompts.md)):
five sheets a school for its seventeen spells, packed: four sheets full and the last with one spell and three second takes (Chaos and
Shadow, whose newer sheets were drawn first, keep their spare cells on SPL-10 and SPL-12, SPL-27 and SPL-30). The first two sheets of a
school (SPL-1 … SPL-12) were first drawn on a pale backdrop and are redrawn with the school's other sheets, so each school reads as one
set; of a spell's two takes the icon is the one that reads better at its size.

## Use a prompt

Copy the sheet's **Prompt** block whole; where the model takes a negative prompt, paste `NEG-SPELL` (from
[Negative prompt](#negative-prompt)). Generate at 1024 × 1024, cut the sheet into its four cells and save each as its **File**. The
**Reads as** column is for checking the result; it is not pasted. Generate a school's sheets one after the other, its first sheet (or its
finished icons) as the image input of the others where the model takes one. Do not paraphrase the prompts.

**Shared wording**: the style paragraph ("Game spell icon sheet in a realistic painterly…"), the grid sentence ("4 square paintings…")
and the detail rule ("Detail: each spell…") are repeated verbatim in each prompt so each is ready to paste; a change to one of them must
be made in every prompt of this file. Each school's palette paragraph ("Light school: …") appears only in that school's prompts.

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
- **Spare cell**: where a school's spells leave cells free, each is a second take of a spell its cell names, often from another of the
  school's sheets (its hardest motifs). Keep the better take.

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

### SPL-2 · Light: Sanctuary, Resurrection, Holy word, Wrath of the eye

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
forming in the light; 3 a bronze bell swinging, rings of white-gold light rippling out from its mouth; 4 a great open eye made of
white-gold fire high in a dark sky, rays of light striking down from it in every direction
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.sanctuary.png` | a refuge no one can strike |
| 2 | `light.resurrection.png` | the dead rise again |
| 3 | `light.holy-word.png` | a word the unholy cannot bear |
| 4 | `light.wrath-of-the-eye.png` | judgement from above |

### SPL-13 · Light: Purge, Steadfast, Distant vision, Righteous might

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
top row left to right, then bottom row: 1 a steel gauntlet held upright, a wash of white-gold flame flowing over it and burning black
stains off its plates, the stains peeling away as dark sparks; 2 a war banner on a straight pole planted firmly in the ground, its
white-gold cloth streaming out straight, a small gold sun at the tip of the pole; 3 the top of a slender white stone watchtower against
the dark, a long beam of white-gold light sweeping out from its window to the far edge of the painting; 4 an armoured fist raising a
heavy war hammer, its head blazing white-gold from within
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.purge.png` | the enemy's spells burned away |
| 2 | `light.steadfast.png` | standing firm |
| 3 | `light.distant-vision.png` | seeing far |
| 4 | `light.righteous-might.png` | a mightier blow |

### SPL-14 · Light: Deflect missiles, Vigil, Consecrate, Prayer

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
top row left to right, then bottom row: 1 three arrows coming in from the left, glancing off a curved wall of white-gold light and
snapping, splinters flying; 2 a halberd planted upright, a lantern of steady white-gold light hanging from its crossbar, the edge of
the blade lit; 3 a square patch of ground seen from above at an angle, a sun sign burned into it in white-gold light, pale flames
licking up along its edges; 4 two hands pressed together in prayer seen from the side, a soft white-gold glow between the palms and
three thin rays rising above the fingertips
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.deflect-missiles.png` | arrows turned aside |
| 2 | `light.vigil.png` | always on guard |
| 3 | `light.consecrate.png` | holy ground |
| 4 | `light.prayer.png` | strength from prayer |

### SPL-15 · Light: Martyrdom; second takes of Purge, Consecrate, Resurrection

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
top row left to right, then bottom row: 1 a crown of pale-gold thorns resting on a flat stone, a soft white-gold glow inside the ring;
2 a steel gauntlet held upright, a wash of white-gold flame flowing over it and burning black stains off its plates, the stains peeling
away as dark sparks; 3 a square patch of ground seen from above at an angle, a sun sign burned into it in white-gold light, pale flames
licking up along its edges; 4 a fallen helmet on the ground, a column of white-gold light rising from it and a pale winged shape
forming in the light
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `light.martyrdom.png` | pain taken for another |
| 2 | second take of `light.purge.png` | |
| 3 | second take of `light.consecrate.png` | |
| 4 | second take of `light.resurrection.png` | |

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

### SPL-4 · Nature: Swarm, Barkskin, Earthquake, Awaken the grove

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
front, covered in thick plates of grey-brown bark with green moss in the cracks; 3 a jagged chasm splitting dark ground, slabs of earth
and rock thrown up on both sides, dust rising; 4 an old tree trunk with a face in its bark opening glowing green eyes, two thick
branches lifting like arms
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.swarm.png` | a cloud of insects |
| 2 | `nature.barkskin.png` | skin as hard as bark |
| 3 | `nature.earthquake.png` | the ground breaks |
| 4 | `nature.awaken-grove.png` | the trees join the battle |

### SPL-16 · Nature: Wasp swarm, Bear's strength, Hunter's sight, Pathfinder's call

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
right, then bottom row: 1 one large amber-and-black wasp seen from above, its wings a blur and its sting glinting, two smaller wasps
close behind it; 2 a huge brown bear's paw raking downward, long claws bared, three gold-green claw marks glowing in the air behind it;
3 a longbow fully drawn seen from the side, an arrow nocked, a thin straight line of gold-green light running from the arrowhead to the
edge of the painting; 4 a curved bone hunting horn on a leather strap, green leaves and gold-green light swirling out of its mouth
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.wasp-swarm.png` | stinging wasps |
| 2 | `nature.bears-strength.png` | a bear's strength |
| 3 | `nature.hunters-sight.png` | a sure shot at any range |
| 4 | `nature.pathfinders-call.png` | the wild land's ways open |

### SPL-17 · Nature: Fleetfoot, Thornwall, View terrain, Call the herd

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
right, then bottom row: 1 a brown hare in full leap, stretched out long, a trail of green leaves swirling behind it; 2 a low hedge of
thick thorned brambles stretching straight across the painting from left to right, long sharp thorns glinting gold-green; 3 a broad
green leaf seen flat, its veins glowing gold like the rivers and roads of a map; 4 a white winged horse rearing out of a burst of
gold-green light, its wings raised high
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.fleetfoot.png` | light and fast |
| 2 | `nature.thornwall.png` | a wall of thorns |
| 3 | `nature.view-terrain.png` | the land laid bare |
| 4 | `nature.summon-pack.png` | winged horses join the battle |

### SPL-18 · Nature: Oakheart; second takes of Awaken the grove, Call the herd, Wasp swarm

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
right, then bottom row: 1 a heart carved from solid oak, its grain and growth rings showing, a sprig of oak leaves and one acorn on
top; 2 an old tree trunk with a face in its bark opening glowing green eyes, two thick branches lifting like arms; 3 a white winged
horse rearing out of a burst of gold-green light, its wings raised high; 4 one large amber-and-black wasp seen from above, its wings a
blur and its sting glinting, two smaller wasps close behind it
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `nature.oakheart.png` | a heart of oak |
| 2 | second take of `nature.awaken-grove.png` | |
| 3 | second take of `nature.summon-pack.png` | |
| 4 | second take of `nature.wasp-swarm.png` | |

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

### SPL-6 · Arcana: Dispel, Town portal, Clockwork precision, Stasis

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
centre; 2 a tall pale-blue glowing doorway of light standing on its own, a tiny silhouette of a town's towers visible through it; 3
three interlocking brass cogwheels, pale-blue rune light glowing between their teeth, a few sparks flying; 4 an hourglass caught inside
a block of clear pale-blue crystal, its falling sand frozen in mid-air
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.dispel.png` | magic undone |
| 2 | `arcana.town-portal.png` | the way home |
| 3 | `arcana.clockwork.png` | machines working faster |
| 4 | `arcana.stasis.png` | time stopped |

### SPL-19 · Arcana: Arcane ward, Precision, Detect magic, Frost ring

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
top row left to right, then bottom row: 1 a tall upright pane of pale-blue crystal like a sheet of glass, faint runes inside it, a
violet spark splashing harmlessly against its face; 2 an archery target seen front-on, its rings traced in pale-blue rune light, a
single silver bolt struck in its very centre; 3 a round magnifying lens of clear crystal in a silver rim, pale-blue runes shining up
through the glass; 4 a ring of jagged ice spikes bursting up from the ground, seen slightly from above, its centre empty, frost mist
curling between the spikes
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.arcane-ward.png` | spells turned aside |
| 2 | `arcana.precision.png` | every shot strikes true |
| 3 | `arcana.detect-magic.png` | hidden things shown |
| 4 | `arcana.frost-ring.png` | ice all round |

### SPL-20 · Arcana: Mirror image, Unravel, Teleport, Bind elemental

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
top row left to right, then bottom row: 1 a steel helmet and beside it its own pale-blue translucent twin, slightly offset, the edges
of the twin shimmering; 2 a thread of pale-blue rune light unwinding from a silver spool, its loose end fraying into sparks; 3 two
small pale-blue rune circles on the ground far apart, the left one fading and the right one flaring, a thin arc of light leaping
between them; 4 a pale-blue rune circle on the ground, a swirling spirit of wind, water and flame rising from it, held by thin silver
chains of light
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.mirror-image.png` | a copy that fights |
| 2 | `arcana.unravel.png` | the enemy's spells undone |
| 3 | `arcana.teleport.png` | a jump across the field |
| 4 | `arcana.bind-elemental.png` | a bound spirit |

### SPL-21 · Arcana: Anti-magic; second takes of Bind elemental, Mirror image, Teleport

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
top row left to right, then bottom row: 1 a hollow sphere of clear pale-blue glass with a fine net of rune lines on its surface, sparks
bouncing off it; 2 a pale-blue rune circle on the ground, a swirling spirit of wind, water and flame rising from it, held by thin
silver chains of light; 3 a steel helmet and beside it its own pale-blue translucent twin, slightly offset, the edges of the twin
shimmering; 4 two small pale-blue rune circles on the ground far apart, the left one fading and the right one flaring, a thin arc of
light leaping between them
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `arcana.anti-magic.png` | no spell gets in |
| 2 | second take of `arcana.bind-elemental.png` | |
| 3 | second take of `arcana.mirror-image.png` | |
| 4 | second take of `arcana.teleport.png` | |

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

### SPL-8 · Death: Raise dead, Plague, Vampirism, Final reckoning

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling
its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70
% of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the
school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right,
then bottom row: 1 a skeletal arm bursting up out of dark earth, cold green light pouring from the grave around it; 2 a black rat
sitting on a pale bone, sickly green fumes rising from its fur; 3 a pale bat with its wings spread wide, dark red drops falling below
it; 4 an executioner's heavy axe falling, its edge glowing cold green, a pale green trail behind it
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.raise-dead.png` | the slain rise to serve |
| 2 | `death.plague.png` | a plague that spreads |
| 3 | `death.vampirism.png` | life drunk from the foe |
| 4 | `death.final-reckoning.png` | a toll on every living stack |

### SPL-22 · Death: Grave chill, Unholy vigour, Grave whisper, Animate dead

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling
its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70
% of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the
school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right,
then bottom row: 1 a lit candle whose flame is freezing into pale green ice, frost creeping down its wax; 2 a bare ribcage with a cold
green flame burning inside it where a heart would be; 3 a weathered gravestone, thin wisps of pale green ghost light curling up from
the earth in front of it; 4 loose bones lifting off the ground and drawing together, bound by threads of cold green light
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.grave-chill.png` | a cold that slows the living |
| 2 | `death.unholy-vigour.png` | undead made stronger |
| 3 | `death.grave-whisper.png` | where the dead lie |
| 4 | `death.animate-dead.png` | the fallen undead stand again |

### SPL-23 · Death: Sorrow, Ledger of ages, Death ripple, Call the debt

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling
its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70
% of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the
school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right,
then bottom row: 1 a wilted black flower hanging from its bent stem, a single tear-shaped drop of pale green light falling from it; 2 a
black raven perched on a skull, its eye glowing cold green; 3 a ring-shaped wave of cold green light rippling outward across dark
ground from a small skull at its centre; 4 an old bronze balance scale tipping hard to one side, a skull in its low pan, cold green
light along its beam
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.sorrow.png` | grief |
| 2 | `death.ledger-of-ages.png` | secrets of what is to come |
| 3 | `death.death-ripple.png` | death spreading over the field |
| 4 | `death.call-the-debt.png` | a debt paid back |

### SPL-24 · Death: Bone wall; second takes of Animate dead, Call the debt, Death ripple

**Prompt** · 1024 × 1024 · negative `NEG-SPELL`

```text
Game spell icon sheet in a realistic painterly dark-fantasy style, like a detailed digital oil painting: each spell one strong image of
its effect at the moment it happens, a single central motif with believable form and real materials (fire, smoke, ice, stone, metal,
flesh), lit by its own magic in the school's colour so the glow falls naturally on the surfaces near it. Deep shadows, a full range of
values, fine detail and subtle colour variation instead of flat fills; edges made by light and shadow, not by drawn lines; front view
unless a cell says otherwise. Not a photograph, not a plastic CGI render, no pixel art. Death school: bone white and ash grey, a cold
sickly green glow, black smoke; still, patient and cold. 4 square paintings arranged in a grid of 2 columns and 2 rows, each filling
its own equal square cell edge to edge, all at the same scale and with the same light; nothing crosses into another cell. No grid
lines, no borders, no frames, no text, no labels, no numbers. Detail: each spell one central motif showing its effect, filling about 70
% of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a soft dark backdrop of the
school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The icons, top row left to right,
then bottom row: 1 a low wall of stacked bones and skulls stretching straight across the painting from left to right; 2 loose bones
lifting off the ground and drawing together, bound by threads of cold green light; 3 an old bronze balance scale tipping hard to one
side, a skull in its low pan, cold green light along its beam; 4 a ring-shaped wave of cold green light rippling outward across dark
ground from a small skull at its centre
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `death.bone-wall.png` | a wall of bone |
| 2 | second take of `death.animate-dead.png` | |
| 3 | second take of `death.call-the-debt.png` | |
| 4 | second take of `death.death-ripple.png` | |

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

### SPL-10 · Chaos: Inferno, Hellfire; second takes of Brand, Hellgate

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
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a
soft dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The
icons, top row left to right, then bottom row: 1 a column of roaring fire twisting upward from a cracked black ground, a dark smoke
crown above it; 2 a wall of fire sweeping across the cell from top to bottom, a band of black ash in its wake; 3 a red-hot branding
iron pressed into a scorched leather hide, a glowing sigil burning into it, smoke rising; 4 a jagged red-glowing crack in black ground,
two small bat-winged imps clambering out of it
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.inferno.png` | a burning pillar |
| 2 | `chaos.hellfire.png` | a burning line across the field |
| 3 | second take of `chaos.brand.png` | |
| 4 | second take of `chaos.hellgate.png` | |

### SPL-25 · Chaos: Brand, Ashwalk, Frenzy, Fire wall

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
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a
soft dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The
icons, top row left to right, then bottom row: 1 a red-hot branding iron pressed into a scorched leather hide, a glowing sigil burning
into it, smoke rising; 2 an iron-shod boot stepping onto glowing lava crust, the lava cooling to black ash under its sole; 3 a battle
axe spinning in a whirl, a ring of ember-red sparks flung out around it; 4 a straight row of tall flames rising from a burning line on
the ground, running across the painting from left to right, seen slightly from above
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.brand.png` | marked to take more harm |
| 2 | `chaos.ashwalk.png` | walking on burning land |
| 3 | `chaos.frenzy.png` | striking at anyone near |
| 4 | `chaos.fire-wall.png` | a line of fire |

### SPL-26 · Chaos: Hellgate, Blood price, Meteor shower, Pact of ash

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
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a
soft dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The
icons, top row left to right, then bottom row: 1 a jagged red-glowing crack in black ground, two small bat-winged imps clambering out
of it; 2 a curved ritual dagger, drops of blood falling from its tip and turning to sparks of fire as they fall; 3 three burning
meteors falling diagonally from the upper right, long fiery trails behind them; 4 a clawed demon hand and a human hand clasped
together, grey ash crumbling from where they hold
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.hellgate.png` | imps from below |
| 2 | `chaos.blood-price.png` | blood traded for power |
| 3 | `chaos.meteor-shower.png` | rocks of fire from the sky |
| 4 | `chaos.pact-of-ash.png` | a pact that burns |

### SPL-27 · Chaos: Summon demons, Ashfall, Harvest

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
its effect, filling about 70 % of its painting, with at most one thing it acts on (a stone, a boot, a helmet, a stump); behind it a
soft dark backdrop of the school's own tones with a few motes or wisps; no scene, no figure, no face unless the cell names one. The
icons, top row left to right, then bottom row: 1 a ring of fire around a summoning sigil on cracked ground, a horned demon's dark
silhouette rising in the smoke above it; 2 the whole sky alight, a curtain of fire and grey ash falling evenly over cracked black
ground, a red glow over everything; 3 a jagged sickle of glowing iron cutting through a stalk of blackened wheat, embers flying from
the cut; 4 a second take of cell 2
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `chaos.summon-demons.png` | demons called up |
| 2 | `chaos.ashfall.png` | fire over the whole field |
| 3 | `chaos.harvest.png` | the weak cut down |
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

### SPL-28 · Shadow: Shroud, Forgetfulness, Shadow dart, Veil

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
right, then bottom row: 1 a heavy dark cloak spread wide like a curtain, two arrows sinking into its folds and dissolving into smoke; 2
a longbow with its string snapped and curling loose, violet smoke drifting from the break; 3 a slim black throwing dagger flying
diagonally up to the right, a thin violet trail behind it; 4 a sheer violet veil drawn over a row of spear tips, their number lost in
its folds
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `shadow.shroud.png` | shots lost in the dark |
| 2 | `shadow.forgetfulness.png` | the archer forgets the bow |
| 3 | `shadow.shadow-dart.png` | a dart that finds the gaps |
| 4 | `shadow.veil.png` | an army hidden from count |

### SPL-29 · Shadow: Darkness, Night terrors, Eavesdrop, Hypnotize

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
right, then bottom row: 1 a square of ground swallowed by a dense dome of black mist, seen slightly from above, violet smoke curling at
its edges; 2 a thin crescent moon behind torn clouds, long clawed shadows reaching down from it; 3 an ornate iron keyhole in a dark
wooden door, violet light spilling out through it; 4 a silver pendulum swinging on a fine chain, violet spiral rings spreading around
it
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `shadow.darkness.png` | a pool of darkness |
| 2 | `shadow.night-terrors.png` | terrors of the night |
| 3 | `shadow.eavesdrop.png` | a look inside an enemy town |
| 4 | `shadow.hypnotize.png` | the mind taken |

### SPL-30 · Shadow: Eclipse, Unseen, Puppet master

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
right, then bottom row: 1 a black disc covering the sun, a thin silver-violet ring of corona glowing around its edge; 2 a helmet half
dissolved into violet smoke, only its outline left in silver-violet rim light; 3 a wooden puppet's crossbar with violet strings hanging
down to a small dangling helmet; 4 a second take of cell 3
```

| # | File (under `textures/ui/icons/common/colour/spells/`) | Reads as |
|---|---|---|
| 1 | `shadow.eclipse.png` | the light goes out |
| 2 | `shadow.unseen.png` | not there to strike |
| 3 | `shadow.puppet-master.png` | an enemy made a puppet |
| 4 | spare | |

## After generating

1. Put each school's seventeen icons side by side at 32 px: each is named at a glance, and the school's colour carries the page.
2. Put a school's sheets side by side: the same size of motif, the same backdrop and the same amount of detail; regenerate the sheet
   that stands out.
3. Put two schools side by side: no icon of one could pass for the other's.
4. Check for a cartoon look (thick outlines, flat colour fills, bubbly shapes, plastic shine, doll-like faces) and regenerate such a
   sheet.
5. Put the files, named by the spell id alone (`light.bless.png`), in
   `src/Godot/EternalWars.Godot.Assets/textures/ui/icons/common/colour/spells/` and add a line to `icons/CREDITS.md` with the tool and
   its licence terms.
