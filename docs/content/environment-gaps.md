# Environment gaps

## Regional plants

Six grounds have dedicated [small meshes](../../src/Godot/EternalWars.Godot.Shared/Map/HabitatMeshes.cs)
alongside the nature pack and landscape variants. [Scatter](../../src/Core/EternalWars.Core.Domain/Map/LocalScatter.cs)
uses existing open positions. These plants share a vertex-colour material, fit a 0.28–0.55 m patch before
placement variation and use at most 256 triangles each. [Projected density](../technical/geometry.md#decorative-density)
thins them at distance. They add no texture loads, collision, map entries or generator weights.

| Ground | Detail | Placement |
|---|---|---|
| Ice | Frost-tipped reeds | Only beside a known shore |
| Lava | Scorched rosette | More frequent in shelter |
| Subterranean | Cave moss and small fungi | More frequent in shelter |
| Coal mine | Soot-dark grass with pale seed heads | Among the spoil and timbers |
| Stone circles | Crowberry cushions | Favour sheltered patches |
| Snow | Winter berries | Favour sheltered patches |

## Pack intake

The [nature catalog](../../src/Core/data/scenery-models.csv) lists imported models in `models/nature/`
and `models/clutter/` (ADR-554). Palm blades have shaped geometry and need no added cutout where
their albedo is RGB. [Nature intake](../../tools/nature-models.py) strips source collision hulls,
including the oversized river shingle and chalk scree hulls. Tile footprints govern movement.

New models follow the nature packs' conventions:
- Use static GLBs with PBR materials and retain vertex colours. Set the fitted model's
  [triangle budget and intake cap](../technical/geometry.md#authoring-limits) before generation.
  The [ground cover bake](../technical/development.md#walkable-ground-cover) builds runtime meshes
  from the listed sources (ADR-623, ADR-775, ADR-786).
- each model listed in the catalog with **two grounds or more**;
- the facing is `front` only for models made to be seen from one side;
- a model made for shallow water has its origin at the waterline and its seat `waterline`;
- stony clutter dresses `pebbles` and lists its grounds, like the plants;
- the intake is `tools/nature-models.py`.

## Nature pack counts and optional art directions

The counts describe the imported pack alone, excluding regional plants and named landscape variants.
The last column gives motifs for future packs. Some already have a counterpart in another layer.

| Ground | Pack coverage | Art directions |
|---|---|---|
| **Ice** (pale cyan lake ice) | 2 rock outcrops, 2 tors (a blue fissure, a snowbound scree); 3 stony clutter pieces (shards, snow dust, hoarfrost) | Ice boulders and seracs, pressure-ridge slabs, frozen-in dead trunks and branches, frost-rimed dwarf shrubs at the shore; clutter: ice chips, wind-blown snow drifts, frozen reeds, cracked ice plates. |
| **Lava** (black basalt with glowing cracks) | 1 tree, 3 dead trees, 9 outcrops (a basalt organ among them); 3 stony pieces (ash, split basalt, grey gravel) and 3 more (cinders, obsidian, slag) | Charred and still-smouldering trees, ash-grey fire-hardy scrub, basalt columns, cooled lava tongues, steam vents and fumaroles, sulphur-crusted rocks; clutter: glowing cinders, obsidian shards, sulphur crust, ash tufts, scorched twigs. |
| **Subterranean** (wet blue-grey flowstone) | 11 outcrops; a spore mound, a strangler fig, a funnel den, a brood nest and silk-hung crags; a shed carapace; 5 fungus and litter plants and a quartz-veined slab | Giant cave mushrooms as its trees (several shapes and colours), fungus shrubs and shelf-fungus clusters, stalagmites and flowstone columns, crystal clusters, cave pools' rims; clutter: small glowing fungi, cave moss, mineral crystals, wet pebbles, roots from above. |
| **Coal mine** (coal dust and slack) | 9 outcrops, anthracite, pit spoil and split coal | Coal heaps and spoil tips, abandoned mine carts and rails, timber pit props and collapsed headframes, blackened dead trees, soot-grey scrub; clutter: coal lumps, slack, broken timber, rusted iron bits, sooty grass. |
| **Stone circles** (frost-sorted rings of stones) | 6 outcrops, 4 tors, 1 relic, a chained menhir, a sundial; 3 clutter plants, 4 stony pieces; no trees or shrubs | Dwarf birch and willow, crowberry and heather cushions, lichen-covered standing stones; clutter: sorted gravel rings, moss cushions. |
| **Snow** | 8 ground plants | Snow-laden bushes, grass tips through snow, frozen twigs and cones, small frozen berries. |

## Large scenery and ground detail

The [landscape catalog](../../src/Core/data/scenery-variants.csv) covers mountains, lakes, craters, volcanoes,
ice ridges, dunes, cave pillars, mires, ponds, fissures, mounds, ruins and walls. Its 534 named choices share 41 base
rows. Every walkable ground has at least 25 non-wall choices and ten wall pieces. A model can suit
several related surfaces. Active volcanoes are placed only on lava. Generated ponds and lakes still become
water under ADR-478. See [the intake guide](../technical/development.md#nature-models) for reproduction.

The ground scatter set includes ice, shells, bones, driftwood and stones. Grass has field flint, moss cobbles
and chalk chips. Coal mine ground has anthracite, pit spoil and split coal.

The six grounds above each have 25 dedicated, named landmarks covering four to nine tiles.
Ice includes seracs and frozen timber, lava has vents and charred groves, and the underground set
includes mushroom colonies and flowstone. Coal country has hoists, carts and abandoned tunnels.
Stone circles have dolmens and dwarf woodland. Snow has firs, red berries and windfalls.
Eight regional stone sets each supply ten rock formations ranging from one to four tiles.
The editor can place any named variant on its listed terrain. Random maps can draw a variant only
where the generator already places its base row. Coal country in particular relies on manual placement
for its large mining landmarks.
