# Environment gaps

Which grounds lack trees, shrubs, obstacles and ground clutter, and what they should get. The models the map draws are in the nature
catalog (`src/Core/data/scenery-models.csv`, ADR-554) and in `models/nature/` and `models/clutter/`
([development.md](../technical/development.md#nature-models)). The counts below are the catalog's: how many models suit each ground.
Water and rock (the cliff) have no scenery or clutter. The figures below describe the nature pack,
excluding the separate [landscape variants](../../src/Core/data/scenery-variants.csv).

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
| **Ice** (pale cyan lake ice) | 2 rock outcrops, 2 tors (a blue fissure, a snowbound scree); 3 stony clutter pieces (shards, snow dust, hoarfrost) | Ice boulders and seracs, pressure-ridge slabs, frozen-in dead trunks and branches, frost-rimed dwarf shrubs at the shore; clutter: ice chips, wind-blown snow drifts, frozen reeds, cracked ice plates. |
| **Lava** (black basalt with glowing cracks) | 1 tree, 3 dead trees, 9 outcrops (a basalt organ among them); 3 stony pieces (ash, split basalt, grey gravel) and 3 more (cinders, obsidian, slag) | Charred and still-smouldering trees, ash-grey fire-hardy scrub, basalt columns, cooled lava tongues, steam vents and fumaroles, sulphur-crusted rocks; clutter: glowing cinders, obsidian shards, sulphur crust, ash tufts, scorched twigs. |
| **Subterranean** (wet blue-grey flowstone) | 11 outcrops; a spore mound, a strangler fig, a funnel den, a brood nest and silk-hung crags; a shed carapace; 5 fungus and litter plants and a quartz-veined slab | Giant cave mushrooms as its trees (several shapes and colours), fungus shrubs and shelf-fungus clusters, stalagmites and flowstone columns, crystal clusters, cave pools' rims; clutter: small glowing fungi, cave moss, mineral crystals, wet pebbles, roots from above. |
| **Coal mine** (coal dust and slack) | 9 outcrops, anthracite, pit spoil and split coal | Coal heaps and spoil tips, abandoned mine carts and rails, timber pit props and collapsed headframes, blackened dead trees, soot-grey scrub; clutter: coal lumps, slack, broken timber, rusted iron bits, sooty grass. |
| **Stone circles** (frost-sorted rings of stones) | 6 outcrops, 4 tors, 1 relic, a chained menhir, a sundial; 3 clutter plants, 4 stony pieces; no trees or shrubs | Dwarf birch and willow, crowberry and heather cushions, lichen-covered standing stones; clutter: sorted gravel rings, moss cushions. |

## Grounds thin in one part

| Ground | What it lacks | What it should get |
|---|---|---|
| **Snow** | Ground plants (8) | Snow-laden bushes, grass tips through snow, frozen twigs and cones, small frozen berries. |

## Large scenery and ground detail

The [landscape catalog](../../src/Core/data/scenery-variants.csv) covers mountains, lakes, craters, volcanoes,
ice ridges, dunes, cave pillars, mires, ponds, fissures, mounds, ruins and walls. Its 534 named choices share 41 base
rows. Every walkable ground has at least 25 non-wall choices and ten wall pieces. A model can suit
several related surfaces. Active volcanoes are placed only on lava. Generated ponds and lakes still become
water under ADR-478. See [the intake guide](../technical/development.md#nature-models) for reproduction.

The ground scatter set includes ice, shells, bones, driftwood and stones. Grass has field flint, moss cobbles
and chalk chips. Coal mine ground has anthracite, pit spoil and split coal. Further work should focus on
individual plants and small ground clutter in the thin grounds above.

The six grounds above each have 25 dedicated, named landmarks covering four to nine tiles.
Ice includes seracs and frozen timber, lava has vents and charred groves, and the underground set
includes mushroom colonies and flowstone. Coal country has hoists, carts and abandoned tunnels.
Stone circles have dolmens and dwarf woodland. Snow has firs, red berries and windfalls.
Eight regional stone sets each supply ten rock formations ranging from one to four tiles.
The editor can place any named variant on its listed terrain. Random maps can draw a variant only
where the generator already places its base row. Coal country in particular relies on manual placement
for its large mining landmarks.
