# Mine prompts (for a 3D-generating model)

Prompts for the adventure map's **mines**: the worked mine, its abandoned form and the deposit it is built from. All three use the
mine's footprint from `BuiltInMapObjects`. For a text-to-3D or image-to-3D model (or a concept-art pass first). The designs are original.
The ore example below describes the art direction. The 18 models in the game are built by `tools/mine-models.py`.
Each working mine has equipment specific to its trade. Keep the key resource visible in all three states.

| Resource | Working site | Abandoned site | Deposit |
|---|---|---|---|
| Lumber | Waterwheel, saw bench and stacked logs | Stripped wheel and collapsed roof | Timber stockpile |
| Ore | Braced tunnel, rails and loaded cart | Boarded shaft and spilled ore | Rust-orange seam |
| Gold | Lift, sluice and washing pans | Torn decking and a fallen wheel | Gold streaks through dark rock |
| Crystal | Timber hoist and cut stone steps | Broken hoist and dull shards | Jagged crimson crystals |
| Mercury | Brick chimney, copper still and receivers | Broken furnace and roof | Cinnabar in pale rock |
| Sulfur | Drying beds, kiln and baskets | Cracked kiln and broken racks | Yellow vent and mineral crust |

## Use a prompt

Every model below is **one ready block** under its file name. Copy the block whole into the model, exactly as written. Where the model
takes a negative prompt, paste `MINE-NEG`. Save the result under that file name, to the footprint and budget under [Output](#output).
The **Avoid** notes are for checking the result; do not paste them. Do not paraphrase the blocks.

A mine looks the same on every ground, so each has **one model** (ADR-437), the same as the pickups in
[map-object-prompts.md](map-object-prompts.md).

**Shared wording**: every block opens with the same style sentences ("Game-ready 3D model of a resource mine on the adventure map…") and
ends with the same size sentence ("Fits inside a 3 by 2 tile rectangle…"). They are repeated word for word so each block is ready to
paste. A change to one of them must be made in every block that has it (search for its first words).

## Negative prompt

**`MINE-NEG`** (every model):

```text
ground plane reaching past the footprint, terrain skirt, people, workers, animals, monsters, flags, banners, text, logos, modern objects,
steel girders, concrete, cartoon, toy, chibi, low-poly flat shading, plastic, thin spindly parts, floating parts, perfectly symmetric,
another game's design
```

## Output

- The **3 × 2 body** fills the two blocked rows (`BBB` / `BBB`). One tile is one Godot unit. The front faces **+Z**, Y is up
  and the bottom sits at Y = 0. Packed earth, gravel and spoil stay inside the body. The front centre can hold equipment.
- The **entrance** is one cell beyond the front edge (`.V.`, ADR-599). Face the gate or work yard towards it. Keep the entire
  third row clear for a hero, guard, road and adjacent objects.
- **Height**: the tallest part (headframe, chimney) at most **1.6 units**, kept to the **back-left or back-right**. Everything else stays
  under 0.8 units so heroes behind the mine stay in sight.
- **Banner**: the game plants the owner's banner on a pole over the **back-middle tile**, from about 0.5 to 1.1 units high. Keep that spot
  under 0.6 units, and make no flag or banner of your own.
- **Readability**: the camera looks down 15–30° from vertical and turns ±45°, so the **top-down outline** carries the piece. A mine reads
  as one shape about 90 px wide. Its resource must show at a glance from its colour (see the look for each mine).
- **Same family as the pile and icon**: the resource on show is the material of its pile in
  [map-object-prompts.md](map-object-prompts.md#resource-piles) and its icon in [icon-prompts.md](icon-prompts.md#resources). Since
  ADR-557, piles of it may lie beside the entrance, so the mine and the pile must match.
- **Model**: glTF binary, PBR metal-roughness, **4000–10 000 triangles** *(proposal)*; one 1024 px texture set (albedo, normal, ORM) and an
  **emissive** map only where a block asks for a glow. No animation: the game adds the banner, and later smoke and fire.
- **Names**: `object_<id>.glb`, the definition id with its dots as underscores: `object_mine_ore.glb`, `object_mine_abandoned_ore.glb`,
  `object_deposit_ore.glb`.

**Avoid** on every mine: a ground disc or skirt past the 3 × 2 box, anything tall over the entrance or the back-middle tile, figures.

## Ore mine

**The look in brief.** A working iron mine cut into a low hill of **dark grey stone stained rust-brown**. A **timber-framed adit** (a
tunnel mouth propped with heavy beams) sits at the middle of the back row and opens toward the entrance. Rails run from the adit across
the work yard and stop at its edge. A **timber headframe** with a big hoist wheel stands at the back-left. The front-left holds a squat **stone roasting
kiln** with a small ember glow. The front-right holds timber **ore bins** heaped with fist-sized rust-streaked ore, and a loaded cart.
The palette is dark grey stone, rust-brown and ochre, dark timber and black iron, with metal flecks glinting in the ore. There is no gold
and no crystal, so it cannot be mistaken for the gold mine or the crystal pond. Its name in the game is "Ore pit" (`mine.ore`; +2 ore a day).

Its two other forms keep the same hill and outline, so a player sees at once that they are the same place. The **abandoned** mine
(`mine.abandoned.ore`, guarded by Troglodytes, fought underground) is the mine fallen to ruin and taken by cave dwellers. The **deposit**
(`deposit.ore`, a hero pays to build the mine) is the bare hill before any work, a rust-red seam showing.

**`object_mine_ore.glb`** · `mine.ore`

```text
Game-ready 3D model of a resource mine on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, worn and hard-working, chunky readable shapes and a clear outline from above, flat bottom sitting on the
ground, no characters, no flags. A working iron ore mine cut into the front of a low hill of dark grey stone stained with rust-brown
streaks: in the middle of the hill a timber-framed tunnel mouth propped with heavy dark beams and iron brackets, dark inside, a pair of
iron rails running out of it to the front edge; at the back left a tall timber headframe with a large wooden hoist wheel and a rope
going down a shaft; at the front left a squat round stone kiln for roasting ore, a faint orange ember glow at its mouth in the emissive
map; at the front right two timber bins heaped with fist-sized lumps of dark grey iron ore with rust streaks and glinting metal flecks,
and a wooden mine cart full of the same ore on the rails; a pick and a shovel leaning on the bins. Fits inside a 3 by 2 tile rectangle,
3 units wide and 2 deep, all parts inside the front edge, the headframe up to 1.6 units tall, everything else under 0.8.
```

**`object_mine_abandoned_ore.glb`** · `mine.abandoned.ore`

```text
Game-ready 3D model of a resource mine on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, worn and hard-working, chunky readable shapes and a clear outline from above, flat bottom sitting on the
ground, no characters, no flags. An abandoned iron ore mine taken over by cave dwellers, cut into the front of a low hill of dark grey
stone stained with rust-brown streaks: in the middle of the hill the old tunnel mouth, its timber frame sagging and half collapsed, a
curtain of stitched hides hung across it, crude bone charms and claw marks on the beams; at the back left the timber headframe fallen
over, its hoist wheel broken and lying on its side; at the front left the stone kiln cold and cracked; at the front right the timber
bins split open and the spilled ore overgrown with pale cave fungus, a mine cart tipped over off twisted rails; dark wet stains and a
few gnawed bones. Fits inside a 3 by 2 tile rectangle, 3 units wide and 2 deep, all parts inside the front edge, the fallen headframe
under 1.0 unit tall, everything else under 0.8.
```

**`object_deposit_ore.glb`** · `deposit.ore`

```text
Game-ready 3D model of a resource mine on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, worn and hard-working, chunky readable shapes and a clear outline from above, flat bottom sitting on the
ground, no characters, no flags. An untouched iron ore deposit, the site of a future mine: a low hill of dark grey stone stained with
rust-brown streaks, a broad rust-red seam of iron ore with glinting metal flecks breaking out of its front face in the middle, loose
lumps of ore at its foot; three wooden surveyor's stakes with faded red rags marking the spot, a single pickaxe driven into the seam.
Fits inside a 3 by 2 tile rectangle, 3 units wide and 2 deep, all parts inside the front edge, the hill up to 0.8 units tall.
```

**Avoid** on the ore mine: shiny gold or coloured crystals in the ore, a castle-like stone keep, a working mine that looks ruined, an
abandoned mine with Troglodytes in it, a deposit that already has buildings. Keep the same geology and enough of the original silhouette to recognise the site after a change of state.

## After generating

1. Look at each model from above at the map's angle, about 90 px wide, on grass, snow, sand, lava and subterranean ground: one clear
   shape, its resource read at a glance, the entrance plain.
2. Check the 3 × 2 box, the clear outside entrance, the clear back-middle spot for the banner, the height and the triangle budget, and that the
   glow is small.
3. Put the ore mine beside `object_pile_ore.glb`: the same ore. Put the three forms side by side: the same place in three states.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/models/objects/` (pictures inside the file go beside it in `textures/`, at most
   1024 px) and add a line to the folder's `CREDITS.md` with the tool and its licence terms. The map draws an object as its model as
   soon as the file is there (ADR-437). Then run `python tools/model-textures.py` for the light texture set (ADR-552;
   [development.md](../../technical/development.md#model-texture-sets)).
