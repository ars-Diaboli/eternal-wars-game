# Environment gaps

Which grounds lack trees, shrubs, obstacles and ground clutter, and what they should get. The models the map draws are in the nature
catalog (`src/Core/data/scenery-models.csv`, ADR-554) and in `models/nature/` and `models/clutter/`
([development.md](../technical/development.md#nature-models)). The counts below are the catalog's: how many models suit each ground.
Water and rock (the cliff) have no scenery or clutter.

New models follow the nature packs' conventions:
- static GLB, PBR, vertex colours kept, 2–8 k triangles for a tree or an obstacle on one cell (10–20 k for a set piece of several
  cells) and 200–2,000 for a clutter piece; `tools/simplify-models.py` brings a heavier model down only as far as its shape allows, and
  leaves leaf cards and thin grass blades as they are (ADR-563), so those should come in within these counts;
- each model listed in the catalog with **two grounds or more**;
- the facing is `front` only for models made to be seen from one side;
- a model made for shallow water has its origin at the waterline and its seat `waterline`;
- stony clutter dresses `pebbles` and lists its grounds, like the plants;
- the intake is `tools/nature-models.py`.

## Grounds with almost nothing

| Ground | What it has | What it should get |
|---|---|---|
| **Ice** (pale cyan lake ice) | 2 rock outcrops, 2 tors (a blue fissure, a snowbound scree); 3 low-quality stony clutter pieces (shards, snow dust, hoarfrost) | Ice boulders and seracs, pressure-ridge slabs, frozen-in dead trunks and branches, frost-rimed dwarf shrubs at the shore; clutter: ice chips, wind-blown snow drifts, frozen reeds, cracked ice plates. |
| **Lava** (black basalt with glowing cracks) | 1 tree, 3 dead trees, 9 outcrops (a basalt organ among them); 3 stony pieces (ash, split basalt, grey gravel) and 3 low-quality ones (cinders, obsidian, slag) | Charred and still-smouldering trees, ash-grey fire-hardy scrub, basalt columns, cooled lava tongues, steam vents and fumaroles, sulphur-crusted rocks; clutter: glowing cinders, obsidian shards, sulphur crust, ash tufts, scorched twigs. |
| **Subterranean** (wet blue-grey flowstone) | 11 outcrops; a spore mound, a strangler fig, a funnel den, a brood nest and silk-hung crags; a shed carapace; 5 fungus and litter plants and a quartz-veined slab | Giant cave mushrooms as its trees (several shapes and colours), fungus shrubs and shelf-fungus clusters, stalagmites and flowstone columns, crystal clusters, cave pools' rims; clutter: small glowing fungi, cave moss, mineral crystals, wet pebbles, roots from above. |
| **Coal mine** (coal dust and slack) | 9 outcrops; nothing else | Coal heaps and spoil tips, abandoned mine carts and rails, timber pit props and collapsed headframes, blackened dead trees, soot-grey scrub; clutter: coal lumps, slack, broken timber, rusted iron bits, sooty grass. |
| **Stone circles** (frost-sorted rings of stones) | 6 outcrops, 4 tors, 1 relic, a chained menhir, a sundial; 3 clutter plants, 4 stony pieces; no trees or shrubs | Dwarf birch and willow, crowberry and heather cushions, lichen-covered standing stones; clutter: sorted gravel rings, moss cushions. |

## Grounds thin in one part

| Ground | What it lacks | What it should get |
|---|---|---|
| **Snow** | Ground plants (8) | Snow-laden bushes, grass tips through snow, frozen twigs and cones, small frozen berries. |

## Every ground

- **Stony clutter**: the stones, shells, bones and driftwood of the Tundra Stones, Tundra Heath, Ashen Hollow, Sirocco, Tide Line,
  Riffle and Fen, High Tarn and Red Gully packs (ADR-561, ADR-562, ADR-564) are drawn beside the earlier pieces on tundra, highlands, rough, rocky ground, snow, stone
  circles, forest floor, cursed lands, wasteland, sand, beach, shallow water, swamp, lava, dirt and subterranean (1 to 16 kinds a
  ground; subterranean only a quartz-veined slab). Grass, ice and coal mine still have only the earlier low-detail models, which look clearly weaker than the plants beside them; each
  needs a set at the packs' quality in its own stone (wet grey flowstone, ice chips, coal lumps, field pebbles).
- **Scenery rows with no model yet**: these are drawn as placeholder shapes over their footprint:
  - the large kinds (mountains, lakes, craters, volcanoes, ice ridges, dunes, cave pillars, mires);
  - ponds, fissures and mounds;
  - ruins and walls.

  Their prompts are in [environment-prompts.md](prompts/environment-prompts.md). The packs' style would suit them: rock formations by
  ground family, water-edge pieces, ruined masonry.
