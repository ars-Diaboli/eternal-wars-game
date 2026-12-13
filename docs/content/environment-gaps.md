# Environment gaps

Which grounds lack trees, shrubs, obstacles and ground clutter, and what they should get. The models the map draws are in the nature
catalog (`src/Core/data/scenery-models.csv`, ADR-554) and in `models/nature/` and `models/clutter/`
([development.md](../technical/development.md#nature-models)). The counts below are the catalog's: how many models suit each ground.
Water and rock (the cliff) have no scenery or clutter.

New models follow the nature packs' conventions:
- static GLB, PBR, vertex colours kept, 2–12 k triangles for a tree or obstacle (up to about 30 k for a set piece of several cells) and
  200–7,500 for a clutter piece;
- each model listed in the catalog with **two grounds or more**;
- the facing is `front` only for models made to be seen from one side;
- a model made for shallow water has its origin at the waterline and its seat `waterline`;
- stony clutter dresses `pebbles` and lists its grounds, like the plants;
- the intake is `tools/nature-models.py`.

## Grounds with almost nothing

| Ground | What it has | What it should get |
|---|---|---|
| **Ice** (pale cyan lake ice) | 2 rock outcrops, 2 tors (a blue fissure, a snowbound scree); 3 low-quality stony clutter pieces (shards, snow dust, hoarfrost) | Ice boulders and seracs, pressure-ridge slabs, frozen-in dead trunks and branches, frost-rimed dwarf shrubs at the shore; clutter: ice chips, wind-blown snow drifts, frozen reeds, cracked ice plates. |
| **Lava** (black basalt with glowing cracks) | 1 tree, 3 dead trees, 6 outcrops; 3 low-quality stony clutter pieces (cinders, obsidian, slag) | Charred and still-smouldering trees, ash-grey fire-hardy scrub, basalt columns, cooled lava tongues, steam vents and fumaroles, sulphur-crusted rocks; clutter: glowing cinders, obsidian shards, sulphur crust, ash tufts, scorched twigs. |
| **Subterranean** (wet blue-grey flowstone) | 11 outcrops; 4 fungus and litter plants; nothing tree-sized | Giant cave mushrooms as its trees (several shapes and colours), fungus shrubs and shelf-fungus clusters, stalagmites and flowstone columns, crystal clusters, cave pools' rims; clutter: small glowing fungi, cave moss, mineral crystals, wet pebbles, roots from above. |
| **Coal mine** (coal dust and slack) | 9 outcrops; nothing else | Coal heaps and spoil tips, abandoned mine carts and rails, timber pit props and collapsed headframes, blackened dead trees, soot-grey scrub; clutter: coal lumps, slack, broken timber, rusted iron bits, sooty grass. |
| **Stone circles** (frost-sorted rings of stones) | 4 outcrops, 4 tors, 1 relic; 3 clutter plants, 4 stony pieces; no trees or shrubs | Dwarf birch and willow, crowberry and heather cushions, lichen-covered standing stones; clutter: sorted gravel rings, moss cushions. |

## Grounds thin in one part

| Ground | What it lacks | What it should get |
|---|---|---|
| **Cursed lands** | Shrubs (none), ground plants (6), living undergrowth | Twisted thorn and bramble shrubs, blighted ashen grass, pale corpse fungi, grave markers and broken fences; clutter: grey dead tufts, bone fragments, ash drifts, sickly toadstools. |
| **Beach** | Shrubs (none), ground plants (3) | Dune grass clumps, sea kale and sea holly, salt-bent shrubs, driftwood logs and stumps; clutter: seaweed wrack, shells, beach grass, small driftwood. |
| **Sand** (desert) | Shrubs (1), ground plants (3) | Desert scrub (creosote, saltbush), dry grass clumps, desert flowers after rain, agave and yucca; clutter: dry twigs, desert grass, small succulents, sun-bleached seed pods. |
| **Wasteland** | Shrubs (1), ground plants (5) | Dry thornbush and sagebrush, tumbleweeds, dead grass tussocks; clutter: stubble, cracked salt crust, dry tumbleweed bits, thorny twigs. |
| **Snow** | Ground plants (8) | Snow-laden bushes, grass tips through snow, frozen twigs and cones, small frozen berries. |
| **Rocky ground** | Ground plants (8), shrubs (3) | Alpine cushion plants, saxifrage and stonecrop, wind-bent juniper, lichen patches. |

## Every ground

- **Stony clutter**: the tundra, highlands, rough, rocky ground, snow, stone circles and forest floor draw the Tundra Stones and Tundra
  Heath packs' stones (ADR-561) besides their earlier pieces. Every other ground's pebbles and bones, and the mineral pieces of dirt, wasteland, cursed lands,
  ice, lava, subterranean, sand, beach and shallow water, are still the earlier low-detail models, which look clearly weaker than the
  plants beside them. Each needs a set at the packs' quality: pebble clusters, flat stones, gravel, scattered bones and small skulls, in
  the ground's own stone (ochre sandstone, black basalt, salt-white crust, wet grey shingle).
- **Scenery rows with no model yet**: these are drawn as placeholder shapes over their footprint:
  - the large kinds (mountains, lakes, craters, volcanoes, ice ridges, dunes, cave pillars, mires);
  - ponds, fissures and mounds;
  - ruins and walls.

  Their prompts are in [environment-prompts.md](prompts/environment-prompts.md). The packs' style would suit them: rock formations by
  ground family, water-edge pieces, ruined masonry.
