# Battle obstacles

Part of the [environment prompts](../environment-prompts.md): read its [Use a prompt](../environment-prompts.md#use-a-prompt),
[Families](../environment-prompts.md#families) and [Output](../environment-prompts.md#output) first, and paste
[`ENV-NEG`](../environment-prompts.md#negative-prompt) as the negative prompt with every block.

The battlefield places **small** (2 × 2 cells, 1 × 1 unit, 1/8 cover) and **big** (3 × 3 cells, 1.5 × 1.5 units, 1/4 cover) obstacles
and **cliffs** (2 cells wide, 6–12 cells long). The camera is much closer than on the map: more detail, and the same family look as the
ground the battle is fought on. One model per kind and family, named `obstacle_<kind>_<family>.glb`.

## `small` · 1 × 1 unit, up to 0.8 tall

**`obstacle_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a
thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick
tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree stump
or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree
stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a
thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A single battlefield obstacle filling a 1 by 1 unit square: a heavy
boulder, a thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A single battlefield obstacle filling a 1 by 1 unit square: a heavy boulder, a thick tree stump
or a dense bush as suits the ground, solid and readable from close.
```

**`obstacle_small_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A single battlefield obstacle filling a 1 by 1 unit square: a
heavy boulder, a thick tree stump or a dense bush as suits the ground, solid and readable from close.
```

## `big` · 1.5 × 1.5 units, up to 1.2 tall

**`obstacle_big_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile
of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big
rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks, a
fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks,
a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of
big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A single large battlefield obstacle filling a 1.5 by 1.5 unit square:
a pile of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A single large battlefield obstacle filling a 1.5 by 1.5 unit square: a pile of big rocks, a
fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

**`obstacle_big_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A single large battlefield obstacle filling a 1.5 by 1.5 unit
square: a pile of big rocks, a fallen tree with its roots in the air or a ruined wall corner as suits the ground.
```

## `cliff` · 1 unit long, 1 wide, up to 1.5 tall

**`obstacle_cliff_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. One straight modular section of a low rock ridge, 1 unit long and 1 wide,
steep rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky
sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky sides,
both ends cut clean to join the next section.
```

**`obstacle_cliff_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky
sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep
rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. One straight modular section of a low rock ridge, 1 unit long and 1
wide, steep rocky sides, both ends cut clean to join the next section.
```

**`obstacle_cliff_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. One straight modular section of a low rock ridge, 1 unit long and 1 wide, steep rocky sides,
both ends cut clean to join the next section.
```

**`obstacle_cliff_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. One straight modular section of a low rock ridge, 1 unit long
and 1 wide, steep rocky sides, both ends cut clean to join the next section.
```

## `crater` · 1.5 × 1.5 units, flat

**`obstacle_crater_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A shallow scorched crater in the ground, a raised broken rim of earth and
stones, charred debris inside, very low.
```

**`obstacle_crater_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A shallow scorched crater in the ground, a raised broken rim of earth and stones,
charred debris inside, very low.
```

**`obstacle_crater_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred debris
inside, very low.
```

**`obstacle_crater_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred
debris inside, very low.
```

**`obstacle_crater_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A shallow scorched crater in the ground, a raised broken rim of earth and
stones, charred debris inside, very low.
```

**`obstacle_crater_fire.glb`** · lava

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Volcanic look: black basalt with glowing
ember-orange cracks, cinders, yellow sulphur crust, charred wood. A shallow scorched crater in the ground, a raised broken rim of earth
and stones, charred debris inside, very low.
```

**`obstacle_crater_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A shallow scorched crater in the ground, a raised broken rim of earth and stones, charred debris
inside, very low.
```

**`obstacle_crater_rock.glb`** · rocky ground

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Ancient plateau look: dark blue-grey speckled
granite worn by wind, rusty ochre stains, pale lichen, old claw scratches. A shallow scorched crater in the ground, a raised broken rim
of earth and stones, charred debris inside, very low.
```

