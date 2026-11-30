# Plants (map scenery)

Part of the [environment prompts](../environment-prompts.md): read its [Use a prompt](../environment-prompts.md#use-a-prompt),
[Families](../environment-prompts.md#families) and [Output](../environment-prompts.md#output) first, and paste
[`ENV-NEG`](../environment-prompts.md#negative-prompt) as the negative prompt with every block.

Trees, dead trees, bushes, mushrooms and flower beds, one block a ground family. Every scenery cell blocks the map; the
footprint is from `scenery.csv` (`B` blocked, `.` free, `/` a new row).

**Avoid** on every piece: a scene (several kinds at once), anything taller than its size, a piece wider than its footprint.

## `scenery.tree.small` · footprint `B`

**`scenery_tree_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A single old tree with a thick gnarled trunk and a broad rounded crown of
dense foliage in clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A single old tree with a thick gnarled trunk and a broad rounded crown of dense
foliage in clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A single old tree with a thick gnarled trunk and a broad rounded crown of dense foliage in
clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_tree_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A single old tree with a thick gnarled trunk and a broad rounded crown of dense foliage in
clumps, roots gripping the ground. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

## `scenery.tree.pair` · footprint `BB`

**`scenery_tree_pair_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2
units tall.
```

**`scenery_tree_pair_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A close group of old trees of different heights with dense clumped crowns merging into
one canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_tree_pair_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A close group of old trees of different heights with dense clumped crowns merging into one
canopy, trunks and roots at the edge. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

## `scenery.tree.grove` · footprint `BB/BB`

**`scenery_tree_grove_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_tree_grove_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A close group of old trees of different heights with dense clumped crowns merging into
one canopy, trunks and roots at the edge. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

## `scenery.tree.wood` · footprint `BBB/BB.`

**`scenery_tree_wood_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A close group of old trees of different heights with dense clumped crowns
merging into one canopy, trunks and roots at the edge. Very large, fills a 3 by 2 tile area, about 3 units long, 2 wide and up to 2
units tall.
```

## `scenery.dead-tree.small` · footprint `B`

**`scenery_dead-tree_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_dead-tree_small_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

## `scenery.dead-tree.pair` · footprint `B/B`

**`scenery_dead-tree_pair_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_dead-tree_pair_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_dead-tree_pair_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units
tall.
```

**`scenery_dead-tree_pair_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

## `scenery.dead-tree.stand` · footprint `BB/BB`

**`scenery_dead-tree_stand_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up, bark
peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_dead.glb`** · cursed lands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cursed look: violet-black ashen stone and wood,
pale lilac ash, sickly pale-green mould, bone splinters. A dead tree with a cracked bare trunk and a few twisted broken branches
reaching up, bark peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_dead-tree_stand_cold.glb`** · snow, ice

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Frozen look: blue-grey stone, snow lying on every
upper surface, icicles, dark pine needles, frost. A dead tree with a cracked bare trunk and a few twisted broken branches reaching up,
bark peeling, a hollow at its base. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```


## `scenery.bush.small` · footprint `B`

**`scenery_bush_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A dense low thicket of rounded shrubs with small leaves and a few thorny
branches poking out. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_bush_small_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dense low thicket of rounded shrubs with small leaves and a few thorny branches poking out.
Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

## `scenery.bush.row` · footprint `BB`

**`scenery_bush_row_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A dense low thicket of rounded shrubs with small leaves and a few thorny
branches poking out. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

**`scenery_bush_row_dry.glb`** · rough, wasteland, sand, beach

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Dry badlands look: warm ochre and tan stone,
orange lichen, sun-bleached wood, dust. A dense low thicket of rounded shrubs with small leaves and a few thorny branches poking out.
Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

## `scenery.mushrooms.small` · footprint `B`

**`scenery_mushrooms_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of oversized mushrooms of different heights with broad pale caps and
thick stems, small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mushrooms_small_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A cluster of oversized mushrooms of different heights with broad pale caps and thick
stems, small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

**`scenery_mushrooms_small_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of oversized mushrooms of different heights with broad pale caps and thick stems,
small ones around the big ones. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

## `scenery.mushrooms.ring` · footprint `BB/BB`

**`scenery_mushrooms_ring_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A cluster of oversized mushrooms of different heights with broad pale caps and
thick stems, small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mushrooms_ring_wet.glb`** · swamp, shallow water

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Drowned marsh look: dark wet stone with algae,
black water stains, olive moss, hanging weed. A cluster of oversized mushrooms of different heights with broad pale caps and thick
stems, small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

**`scenery_mushrooms_ring_deep.glb`** · subterranean

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Cavern look: wet blue-grey slate and flowstone,
violet mineral veins, pale cave fungus. A cluster of oversized mushrooms of different heights with broad pale caps and thick stems,
small ones around the big ones. Large, fills a 2 by 2 tile square, about 2 units wide and up to 1.6 units tall.
```

## `scenery.flowers.small` · footprint `B`

**`scenery_flowers_small_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low dense patch of wildflowers in white, yellow and violet among green
leaves, a few taller stems. Small, fits one 1 by 1 tile square, about 1 unit wide and up to 1 unit tall.
```

## `scenery.flowers.bed` · footprint `BB`

**`scenery_flowers_bed_green.glb`** · grass, dirt, forest floor, highlands

```text
Game-ready 3D model of a natural or ruined map feature for a turn-based strategy game, seen from above at a steep angle, grim dark
fantasy, realistic PBR materials, weathered and worn, rich natural colour. Chunky readable shapes and a clear outline from above, flat
bottom sitting on the ground, no ground plane, no base slab, no characters, no lights. Temperate lowland look: grey stone with green
moss and yellow lichen, green and gold leaves, dark bark. A low dense patch of wildflowers in white, yellow and violet among green
leaves, a few taller stems. Medium, fills a 2 by 1 tile strip, about 2 units long, 1 unit wide and up to 1.2 units tall.
```

