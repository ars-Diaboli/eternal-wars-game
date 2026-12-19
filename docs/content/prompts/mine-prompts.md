# Mine prompts (for a 3D-generating model)

Prompts for the adventure map's **mines**: the worked mine, its abandoned form and the deposit it is built from. All three use the
mine's footprint from `BuiltInMapObjects`. For a text-to-3D or image-to-3D model (or a concept-art pass first). The designs are original.
The ore example below describes the art direction. The 18 models in the game are built by `tools/mine-models.py`.
Each working mine has equipment specific to its trade. Keep the key resource visible in all three states.
Check both 15 degree turns from the map camera. Expose the resource on upper ledges as well as cliff faces.
Show cut log ends outside the roof, bright flasks in front of the awning and material spilling out of broken crates.
Keep a clear path for the ore cart, gold bucket and crystal basket. Expose the chimney mouth and kiln opening.
Broken machines stand still. Reserve loose ropes and fallen debris for ruins, and geological effects for veins.

| Resource | Working site | Abandoned site | Deposit |
|---|---|---|---|
| Lumber | Covered frame saw, stacked drying racks and a log ramp | Jammed saw, broken ramp and missing shingles | Timber stockpile |
| Ore | Braced tunnel, rails and loaded cart | Boarded shaft and spilled ore | Rust-orange seam |
| Gold | Tapered headframe, winding drum and washing pans | Open shaft and broken wheelhouse | Gold streaks through dark rock |
| Crystal | Timber hoist and cut stone steps | Broken hoist and dull shards | Jagged crimson crystals |
| Mercury | Limewashed hall, brick retorts and clay receivers | Broken furnace and roof | Cinnabar in pale rock |
| Sulfur | Sulfur ledges, domed kiln and baskets | Broken kiln and empty cart | Yellow vent and mineral crust |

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
  and the work floor sits at Y = 0. A shallow soil footing extends below it to meet the rolling terrain. Packed earth,
  gravel and spoil stay inside the body. The front centre can hold equipment.
- The **entrance** is one cell beyond the front edge (`.V.`, ADR-599). Face the gate or work yard towards it. Keep the entire
  third row clear for a hero, guard, road and adjacent objects.
- Keep roofs, chimneys and hoists within **1.6 units** of ground level. Group the tall masses at the back and the working
  equipment in the foreground. Give the front-left and front-right equipment clear silhouettes from the game camera.
- The game places the owner's banner above the roofline on a mast at the back centre (ADR-603). Leave flags out of the model.
- **Readability**: the camera looks down 15–30° from vertical and turns ±45°, so the **top-down outline** carries the piece. A mine reads
  as one shape about 90 px wide. Its resource must show at a glance from its colour (see the look for each mine).
- **Same family as the pile and icon**: the resource on show is the material of its pile in
  [map-object-prompts.md](map-object-prompts.md#resource-piles) and its icon in [icon-prompts.md](icon-prompts.md#resources). Since
  ADR-557, piles of it may lie beside the entrance, so the mine and the pile must match.
- Use binary glTF with **4,000–10,000 triangles** per site within the [fitted size limit at 2560 × 1440](../../technical/geometry.md#authoring-limits).
  The shared 256 px quarry maps supply grain, stone, normals and
  ORM. Vary material colour and bake local shading into the vertices. Use the pickup material on the product alone.
  Keep gold reflections and crystal facets on veins and chips, yellow bounce on sulfur, silver and glass on mercury,
  flecked dark iron on ore, and wood grain with visible rings on the stack. Structural timber has its own material.
- **Names**: `object_<id>.glb`, the definition id with its dots as underscores: `object_mine_ore.glb`, `object_mine_abandoned_ore.glb`,
  `object_deposit_ore.glb`.

**Avoid** on every mine: a ground disc or skirt past the 3 × 2 box, overhangs above the entrance, figures.

## Ore mine

**The look in brief.** A working iron mine cut into a low hill of **dark grey stone stained rust-brown**. A **timber-framed adit** (a
tunnel mouth propped with heavy beams) sits at the middle of the back row and opens toward the entrance. Rails run from the adit across
the work yard and stop at its edge. A low shingled lean-to shelters the workbench on the left. The track forks towards a loaded
cart on the right, with a low retaining wall along the edge.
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
iron rails on wooden sleepers leading to the front edge, with a side track under a cart of dark iron ore streaked with rust.
A lean-to with a weathered slate roof shelters a workbench at left. Short dry stone retaining walls flank the packed yard.
Fits inside a 3 by 2 tile rectangle, 3 units wide and 2 deep, all parts inside the front edge, the ridge up to 1.4 units tall.
```

**`object_mine_abandoned_ore.glb`** · `mine.abandoned.ore`

```text
Game-ready 3D model of a resource mine on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, worn and hard-working, chunky readable shapes and a clear outline from above, flat bottom sitting on the
ground, no characters, no flags. An abandoned iron ore mine taken over by cave dwellers, cut into the front of a low hill of dark grey
stone stained with rust-brown streaks: in the middle of the hill the old tunnel mouth, its timber frame sagging and half collapsed, its mouth barricaded with
rough planks. The work shed has exposed battens and gaps in its slate roof. An empty ore cart stands beside a broken wall.
Broken timbers and tufts of moss lie across the sleepers. Keep the rust-stained outcrop and entrance recognisable.
Fits inside a 3 by 2 tile rectangle, 3 units wide and 2 deep, all parts inside the front edge, the ridge up to 1.4 units tall.
```

**`object_deposit_ore.glb`** · `deposit.ore`

```text
Game-ready 3D model of a resource mine on the adventure map of a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, worn and hard-working, chunky readable shapes and a clear outline from above, flat bottom sitting on the
ground, no characters, no flags. An untouched iron ore deposit, the site of a future mine: a low hill of dark grey stone stained with
rust-brown streaks, a broad rust-red seam of iron ore with glinting metal flecks breaking out of its front face in the middle, loose
lumps of ore at its foot. Group shattered stone in irregular terraces showing the exposed seam.
Fits inside a 3 by 2 tile rectangle, 3 units wide and 2 deep, all parts inside the front edge, the hill up to 1.1 units tall.
```

**Avoid** on the ore mine: shiny gold or coloured crystals in the ore, a castle-like stone keep, a working mine that looks ruined, an
abandoned mine with Troglodytes in it, a deposit that already has buildings. Keep the same geology and enough of the original silhouette to recognise the site after a change of state.

## After generating

1. Look at each model from above at the map's angle, about 90 px wide, on grass, snow, sand, lava and subterranean ground: one clear
   shape, its resource read at a glance, the entrance plain.
2. Check the 3 × 2 box, the clear outside entrance, the visible banner above the roofline, the height and the triangle budget, and that the
   glow is small.
3. Put the ore mine beside `object_pile_ore.glb`: the same ore. Put the three forms side by side: the same place in three states.
4. Put the files in `src/Godot/EternalWars.Godot.Assets/models/objects/` (pictures inside the file go beside it in `textures/`, at most
   1024 px) and add a line to the folder's `CREDITS.md` with the tool and its licence terms. The map draws an object as its model as
   soon as the file is there (ADR-437). Then run `python tools/model-textures.py` for the light texture set (ADR-552;
   [development.md](../../technical/development.md#model-texture-sets)).
