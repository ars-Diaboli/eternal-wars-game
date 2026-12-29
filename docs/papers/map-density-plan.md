# Random map density: study and plan

**Implemented.** The [delivery record](../../memory-bank/completed/presentation.md#random-map-density-plan-adr-417)
covers all eight steps and the answers to RMG-14 through RMG-22. The measurements and targets
below belong to the initial study. Use the [current generation pipeline](../design/random-maps.md#pipeline)
and [landscape catalogue](../content/environment-gaps.md#large-scenery-and-ground-detail)
when changing placement or artwork.

The plan to make generated maps as full as a HoMM3 random map: many more treasure piles, guards and sites, obstacles that fill
everything but the ways through, larger scenery, and four more shipped templates (twelve in all). The owner's reference is a HoMM3
generated map of seven zones (two rich start zones, a contested zone between them, a snow heart in the middle, three outer zones), where
every zone is packed with resources, chests, sites and guards along narrow ways between thick obstacles.

The file has these parts:
- the **study**: what our generator makes today (measured), what HoMM3 with HotA and HoMM5 do, and the gaps;
- the **target** in numbers;
- the **technical design**: free paths and obstacle fill, treasure density and piles, guards, new object families, large scenery, the
  view;
- the **four new templates**;
- the **plan** in steps and the **questions** (RMG-14 … RMG-22), whose recommendations the owner took (ADR-417).

## Study

### What our generator makes today
The baseline, measured by `sim density all` (step 1): generator version 16, 20 maps from seed 1 per template at its middle size, made as
the template editor's Generate many makes them, means over the maps. Each row averages the zones of one type; `sim density <template>`
prints each zone. Every zone of the shipped templates has sparse obstacles. The columns:
- **Fillable**: the open ground no other object, guard or road takes, in percent of the zone's tiles (its walls between zones count as tiles).
- **Scenery**: the fillable ground under scenery, in percent of the fillable ground.
- **Objects**: everything but scenery, guards and obelisks (towns, mines, treasure, sites, gates).
- **Walk**: the mean walk in tiles from an open tile to the nearest of those objects.

| Map | Zones | Tiles | Fillable | Scenery | Objects | Per 100 tiles | Obelisks | Guards | Per 100 tiles | Walk |
|---|---|---|---|---|---|---|---|---|---|---|
| Two against two 128 | start (4) | 1841 | 85 % | 2.3 % | 11.0 | 0.64 | 3.0 | 0.6 | 0.03 | 7.8 |
| | treasure (4) | 1762 | 82 % | 2.5 % | 9.8 | 0.57 | 2.8 | 5.8 | 0.34 | 7.8 |
| | junction (1) | 1972 | 85 % | 3.0 % | 4.0 | 0.21 | 2.0 | 0.9 | 0.05 | 12.9 |
| | whole map | 16384 | 84 % | 2.5 % | 87.1 | 0.53 | 25 | 25.9 | 0.16 | 8.6 |
| Duel 96 | start (2) | 2230 | 88 % | 2.2 % | 11.0 | 0.51 | 5.0 | 0.5 | 0.03 | 8.8 |
| | treasure (2) | 1558 | 86 % | 2.4 % | 9.5 | 0.64 | 5.0 | 5.1 | 0.34 | 7.3 |
| | junction (1) | 1640 | 81 % | 2.6 % | 6.0 | 0.38 | 5.0 | 2.4 | 0.15 | 9.8 |
| | whole map | 9216 | 87 % | 2.3 % | 47.0 | 0.51 | 25 | 13.4 | 0.15 | 8.7 |
| Free for all 128 | start (4) | 2133 | 88 % | 2.4 % | 11.0 | 0.52 | 3.0 | 0.0 | 0.00 | 8.7 |
| | treasure (4) | 1424 | 77 % | 2.5 % | 9.5 | 0.67 | 2.8 | 6.0 | 0.42 | 7.0 |
| | junction (1) | 2158 | 82 % | 3.0 % | 6.5 | 0.30 | 2.0 | 2.3 | 0.11 | 10.1 |
| | whole map | 16384 | 84 % | 2.5 % | 88.3 | 0.54 | 25 | 26.2 | 0.16 | 8.3 |
| Eight kingdoms 160 | start (8) | 3364 | 92 % | 2.5 % | 11.0 | 0.33 | 1.5 | 0.0 | 0.00 | 11.1 |
| | treasure (10) | 2429 | 82 % | 2.0 % | 9.4 | 0.41 | 1.3 | 5.2 | 0.22 | 9.2 |
| | whole map | 51200 | 87 % | 2.3 % | 182.0 | 0.36 | 25 | 51.2 | 0.10 | 10.4 |
| Mirror duel 96 | start (2) | 2080 | 87 % | 2.5 % | 11.0 | 0.55 | 5.0 | 0.9 | 0.04 | 8.4 |
| | treasure (3) | 1685 | 84 % | 2.3 % | 9.4 | 0.65 | 5.0 | 5.1 | 0.34 | 8.0 |
| | whole map | 9216 | 86 % | 2.4 % | 50.2 | 0.54 | 25 | 17.0 | 0.18 | 8.6 |
| Twin Vales Small 72 | start (2) | 1536 | 84 % | 2.5 % | 13.0 | 0.85 | 6.5 | 3.8 | 0.25 | 6.5 |
| | treasure (2) | 1056 | 82 % | 2.0 % | 10.6 | 1.02 | 6.0 | 5.0 | 0.48 | 5.8 |
| | whole map | 5184 | 84 % | 2.4 % | 47.2 | 0.91 | 25 | 17.5 | 0.34 | 6.3 |
| Twin Vales 96 | start (2) | 1665 | 84 % | 2.5 % | 13.0 | 0.81 | 4.5 | 3.7 | 0.23 | 6.7 |
| | treasure (4) | 1472 | 84 % | 2.2 % | 9.0 | 0.61 | 4.0 | 5.1 | 0.35 | 7.6 |
| | whole map | 9216 | 85 % | 2.3 % | 62.0 | 0.67 | 25 | 27.7 | 0.30 | 7.3 |
| Twin Vales Large 128 | start (2) | 2394 | 86 % | 2.5 % | 15.0 | 0.63 | 3.5 | 4.7 | 0.20 | 7.4 |
| | treasure (6) | 1932 | 85 % | 2.5 % | 10.4 | 0.55 | 3.0 | 6.0 | 0.32 | 8.1 |
| | whole map | 16384 | 86 % | 2.5 % | 92.1 | 0.56 | 25 | 45.3 | 0.28 | 8.0 |

So about 85 % of a zone is ground scenery could fill, scenery fills 2–3 % of it, a zone holds about half an object per 100 tiles, and an
open tile is 6–11 tiles' walk from the nearest object. Why:
- **Treasure is a fixed count per band.** `TreasureBand.Count` items whatever the zone's size: a start zone of 2370 tiles gets the same
  4 items as one of 600. The shipped bands were written as HoMM3's numbers ("500–3000 ×9") but read as counts, not densities.
- **One object per item.** Each item is one pile, chest, artifact or site, three tiles from the next, with its own guard.
- **Obstacles are scattered clumps.** `TerrainPainter` starts 4 / 10 / 20 clumps per 1000 tiles (sparse / normal / dense) of 1–6 tiles,
  weighed by terrain (`SceneryDensity`). On sparse density, which every shipped zone has, that covers 2–3 % of the fillable ground.
- **Small scenery.** The 40 pieces of `scenery.csv` are at most 3×3. Nothing is the size of a mountain range, a lake or a large forest.
- **Few guards.** Only items worth over 1000 get a guard, and there are few items. Start zones without monsters (most shipped
  templates' starts) have none.
- **Big zones.** The shipped templates have 4 to 9 zones on a level, so a zone is 1400–2400 tiles. A HoMM3 zone is usually 400–1000.
- **Unused object families.** Map dwellings (`dwelling`), Seer's Huts and spell Pandora's Boxes exist in the catalogue but the generator
  never places them. The obelisks (25 a map) are a fifth to a third of everything it places on maps up to 128 (12 % on Eight kingdoms).

### HoMM3 and HotA
The generator as VCMI reimplements it (the reference for the numbers below):
- **Treasure density.** A zone has up to three bands of (low, high, density). A band gives `zone tiles × density / 500` **piles**, so a
  1000-tile zone with bands of density 9, 6 and 1 gets 18 + 12 + 2 = 32 piles. Bigger zones get more.
- **Piles.** A pile is a group of objects whose values add up to a value drawn in the band: two to five resources, a chest and an
  artifact, a scroll and resources, or one larger site. One guard stands in its mouth. Piles keep a distance that shrinks as the zone's
  total density grows.
- **Guards** by the pile's value, the zone's strength and the map's monster strength (chosen at game start): no guard below about 1300
  to 6500 (by strength), then a power that rises in two linear steps (from about 1000 and about 7000). Monsters grow weekly and may
  offer to join.
- **Free paths, then fill.** Each zone gets a network of one-tile paths between its towns, mines, passages and piles, spread over the
  zone in a fractal pattern. Every tile not on a path or under an object is then filled with obstacles, largest first. The result is
  corridors between thick obstacles, with piles in pockets whose only way in is past the guard. That is most of the reference picture's
  look.
- **Large obstacles.** Mountains, forests, lakes, craters and volcanoes up to about 8×6 tiles, then smaller pieces into the gaps.
- **Object families placed:** resources, chests, artifacts, scrolls, Pandora's Boxes (gold, experience, creatures, spells), creature
  dwellings of every faction, creature banks, Seer's Huts, prisons, shrines, witch huts, scholars, every visitable site, mines, and on
  water shipwrecks and flotsam.
- **HotA** adds, among others: per-zone object rules in the template (ban an object, change its value or how often it comes), random
  monster strength per zone, monster joining settings, the road setting and more template fields. Its maps keep HoMM3's density.

Measured from the reference picture: a rich zone shows about 50–80 objects, roughly 5–8 per 100 tiles, and 40–60 % of its ground is
covered by obstacles.

### HoMM5
HoMM5's maps look full for a different reason, which matters for a 3D game:
- **Passable decoration.** Grass, flowers, pebbles and small plants cover the ground without blocking it. Our 3D ground has none, so even
  a well-filled zone shows flat colour between its objects.
- **Landmark obstacles.** Very large hand-shaped pieces (cliffs, giant trees, ruins) frame a zone instead of many small pieces.
- **Clearings.** Objects stand in small open spaces in the obstacle mass, so each one reads at a glance.

### Gap analysis
| # | Gap | Today | HoMM3 / HoMM5 | Fix (step) |
|---|---|---|---|---|
| G1 | Treasure scales with area | Fixed count per band | Density per 500 tiles | Band `density` (3) |
| G2 | Several objects behind one guard | One object per item | Piles of 1–5 objects | Piles (3) |
| G3 | Obstacles cover the zone | Built (2): a share of the ground off free paths, 30 / 52.5 / 72.5 % | Every tile off the paths | Free paths and fill (2) |
| G4 | Large obstacles | Built (2): up to 6×4 | Up to about 8×6 | Large scenery (2) |
| G5 | Guards on most treasure | Few, none in start zones | One per pile above a threshold | Guard rules (3) |
| G6 | Map monster strength | None | Chosen at game start | New-game option (5) |
| G7 | Dwellings, Seer's Huts, spell boxes | Never placed | Placed | Object families (4) |
| G8 | Zone sizes | 1400–2400 tiles | 400–1000 | More zones in new templates (7) |
| G9 | Ground decoration | None | HoMM5: dense, passable | View-only clutter (8) |
| G10 | Measuring density | Measured (`sim density`, the Seeds tab) and checked in CI (`sim maps`) | n/a | Density measures (1), the target in `sim maps` (6) |
| G11 | Per-zone object rules | None | HotA | Zone object overrides (later, RMG-19) |

Not gaps for 1.0: water zones and boats (ADR-051; lakes as scenery give the look), free-roaming monsters (RMG-3: in HoMM3 too every
generated monster guards something), HotA template import (ADR-034; the `density` field brings the formats closer).

## Target
Placeholders, checked by the density measures (step 1) over 20 seeds of every shipped template:

| Measure | Sparse | Normal | Dense |
|---|---|---|---|
| A zone's ground under scenery, of what the paths and objects leave | 25–35 % | 45–60 % | 65–80 % |
| Objects (not scenery, guards or obelisks) per 100 tiles, treasure zone | 3–5 | 4–7 | 4–7 |
| The same, start zone | 2–4 | 3–5 | 3–5 |
| Guards per 100 tiles, treasure zone | 1–2 | 1–2.5 | 1–2.5 |
| Mean walk from an open tile to the nearest object | ≤ 6 | ≤ 4 | ≤ 4 |

The treasure *value* a zone holds is a balance question, not only a look: ten times more items is ten times more gold and artifacts.
Step 6 compares AI games before and after (RMG-14).

## Technical design

### The pipeline after the change
| Stage | Class | Change |
|---|---|---|
| 1 | `ZoneLayouter` | none |
| 2 | `TerrainPainter` | walls only; no clumps |
| 3 | `ConnectionPlacer` | none |
| 4 | `SettlementPlacer` | towns get a clearing (a ring of open tiles kept free) |
| 5 | `RoadPlacer`, `RiverPlacer` | none |
| 5c | **`ZonePaths`** (new) | the free path network of each zone |
| 6 | `TreasurePlacer` | density, piles in pockets beside the paths, new families, then the obelisks |
| 6b | **`ObstacleFiller`** (new) | fills what the paths, objects and clearings leave, largest pieces first |
| 7–8 | `ScenarioAssembler`, `MapFairness` | none |
| last | `ReliefPainter` | none |

`SceneryPlacer` keeps its choice of a kind by terrain and weight (ADR-157) and becomes the filler's piece picker. The generator version
goes up with each step that changes the output (17, 18, …).

### Free paths (`ZonePaths`)
- **Nodes**: the zone's hub (first town or middle), every passage, gate and portal end, every mine and town entrance, and waypoints spread
  over the zone at a spacing that depends on the zone's obstacle density (sparse 6, normal 8, dense 10 tiles; placeholders), from the
  stream `paths` per zone.
- **Edges**: a minimum spanning tree over the nodes by walking cost, plus about one edge in six of the rest so the zone has loops; each
  edge is the cheapest way over the zone's open ground. Roads already laid are part of the network.
- **Width** one tile, two on roads. Path tiles are reserved: later objects keep off them, the filler never fills them.
- Because every object later stands beside a path and paths are never filled, every object stays reachable by construction.
  `MapFairness` still checks it.

### Obstacle fill (`ObstacleFiller`)
- **Fillable** tiles: the zone's open ground that is not a path, not under an object, not an object's visit tile or a guard's tile, not
  in a town's clearing, and not the one-tile mouth of a pile.
- **Share**: the zone's obstacle density sets how much of the fillable ground is filled (the target table). Dense fills nearly all of it,
  which gives HoMM3's corridors. Sparse leaves open fields.
- **Order**: the largest pieces that fit first (anywhere a footprint fits wholly on fillable tiles of a fitting terrain), then smaller
  ones, then single tiles into the gaps of the pockets around piles, so a guarded pile can only be reached past its guard.
- **Mirrored zones**: the source zone is filled and its pieces copied through the mirror transform (the layout already copies the grid
  this way), so mirrored maps stay equal.
- Cost: one pass over the fillable tiles per piece size; tests time a 192 map.

### Treasure density and piles
- **Template format v11**: a band has either `count` (a fixed number, as now) or `density` (piles per 500 tiles of the zone, HoMM3's
  meaning). The validator wants exactly one of them; older files load unchanged (they have `count`), so there is no migration step. The
  template editor's band row gets a Count / Density switch. `TreasurePlacer.DensityArea` = 500.
- **Piles**: a band item becomes a pile whose drawn value is shared out between 1 and 5 objects from a pile table (`TreasurePiles`):

  | Pile | Objects | From value |
  |---|---|---|
  | Resources | 2–5 resource piles | any |
  | Chests | 2–3 chests | 1500 |
  | Hoard | an artifact and 1–3 resource piles | 4000 |
  | Scrolls | a spell scroll and 1–2 resource piles | 2000 |
  | Site | one site of `TreasureSites` (as now, one pile in three) | its value |
  | Box | a Pandora's Box (as now, from 5000) | 5000 |

- **Placement**: a pile goes into a pocket beside a path: its objects stand off the path, one tile of the path (or next to it) is the
  mouth, and the guard stands in the mouth. Piles keep a distance that shrinks with the zone's total density (from 5 tiles down to 2).
  An unguarded pile stands openly by the path.
- The values are drawn first from `treasure-values`, as now, so mirrored zones get the same piles.

### Guards
- A pile worth more than a threshold by the zone's strength gets a guard: weak 3000, average 1500, strong 800 (placeholders; HoMM3's
  are higher, but its strength steps differ). Start zones keep half the guard power, as now.
- Guard power keeps today's share of the value (40–60 % × the zone's strength) so fairness numbers stay comparable; the two-step HoMM3
  curve is a later option if AI games show the richest piles too cheap.
- Banks, abandoned mines and dwellings keep fighting for themselves.

### New object families
- **Map dwellings** (`dwelling`): a creature of tier 1–7 of the playable towns and neutrals, valued at a week's growth × the creature's
  fight value × a factor (placeholder 1.5), so tier 1 lands in low bands and tier 7 in relic bands. A dwelling's guard is its own
  creature. At most two of a tier a zone.
- **Spell Pandora's Boxes**: boxes of spells of one level (levels 1–5), worth 1000 × level (placeholder), beside the gold, experience and
  creature boxes of today.
- **Seer's Huts** (RMG-19): a hut asking for an artifact that the generator places guarded elsewhere on the map, the reward a
  pile of the hut's band value.
- **Signs** with a line from a short text table, for flavour only (count does not reach the value bands).
- **Zone object overrides** (later, RMG-19; HotA-like): per zone, a list of objects banned or limited (`objects: {"library": 0}`), in the template
  format current when they come.

### Large scenery
New `scenery.csv` rows (footprints with `.` cells so the shapes are not boxes), each for the terrains it suits:

| Kind | Sizes | Terrains |
|---|---|---|
| Mountain range | 4×3, 5×3, 6×4 | rough, highlands, rocky ground, lava, snow, subterranean |
| Large forest | 4×3, 5×4 | grass, forest floor, highlands, snow, swamp |
| Lake | 4×3, 5×4 | grass, forest floor, swamp, snow (ice: frozen) |
| Crater | 3×3, 4×4 | wasteland, lava, cursed lands, sand |
| Volcano | 4×4, 5×5 | lava |
| Ice ridge | 4×2, 5×3 | snow, ice |
| Dune ridge | 5×2, 6×3 | sand, beach |
| Cave pillars | 3×3, 4×3 | subterranean, rocky ground |
| Mire | 4×3, 5×3 | swamp |

They come in as placeholder models first (`PlaceholderModel`, one box over the footprint), art after the owner's review of generated
pictures, with prompts in this plan's step 8.

### The view
- **Many more pieces.** A dense 192 map may hold 5000–8000 scenery pieces. The map view draws objects as instances of one `MultiMesh` per
  size already; scenery models must stay instanced the same way (one `MultiMesh` per scenery definition and level), and the editor must
  stay responsive (perf script `tools/perf-editor.ps1` on a dense 192 map).
- **Ground clutter** (HoMM5's look, RMG-20): grass tufts, pebbles, flowers, reeds and bones by terrain, drawn from the tile and a hash of
  its position, on tiles that are open and not road. View only: nothing in core, nothing in the map file, never blocks; a graphics setting
  turns it off. It also fills hand-made maps.

### Checks
- **Density measures** (`MapDensity` in Generation): per zone the measures of the target table. `TemplateBatch` reports them per map and
  as smallest / mean / largest; the template editor's Seeds tab shows them; from step 6, once the shipped templates are retuned, `sim maps`
  fails a shipped template outside its target.
- Tests: paths reach every node; the filler never fills a path, visit or guard tile; every object reachable; a guarded pile reachable only
  through its guard tile; mirrored zones filled equally; `density` scales with area; the pile table's values add up to the drawn value;
  determinism from the seed; format v10 files load with `count`.
- AI: `sim game` on each shipped template before and after (turn time, game length, who wins). More objects cost the AI time, so the turn
  budget is watched.

## The four new templates
None mirrored (`symmetry: None`); each zone below is a placeholder to tune with Generate many. Bands are written as
`low–high dN` (density) after step 3. Every zone has normal obstacles unless said.

### Three Crowns (`three-crowns`): 3 players
Sizes 96, 128, 160; players 2–3, humans 3; no underground. Three starts in a triangle, each with a private larder behind it; between
each pair of starts a march; a strong crown in the middle.

| Zone | Type | Size | Monsters | Towns | Mines | Treasure |
|---|---|---|---|---|---|---|
| start-1 … 3 | start (slots 0–2) | 3 | weak | 1 own | gold, lumber, ore | 300–1500 d6, 1500–3000 d3 |
| larder-1 … 3 | treasure | 2 | weak | – | lumber, ore, crystal, mercury, sulfur | 100–1500 d12 |
| march-12, -23, -31 | treasure | 3 | average | 0–1 neutral | gold | 500–3000 d5, 3000–6000 d4 |
| crown | treasure | 3 | strong | 1 neutral | gold ×2 | 6000–10000 d3, 10000–20000 d1 |

Connections: start—its larder normal 1500; start—each of its two marches normal 4000; each march—crown normal 9000, two passages.

### Six Banners (`six-banners`): 6 players
Sizes 128, 160, 192; players 2–6, humans 6; teams 2–6 (3v3 and 2v2v2 fit); no underground. Six starts in a ring, a border zone between
each neighbouring pair, a hub with two towns in the middle.

| Zone | Type | Size | Monsters | Towns | Mines | Treasure |
|---|---|---|---|---|---|---|
| start-1 … 6 | start (slots 0–5) | 3 | weak | 1 own | gold, lumber, ore | 300–1500 d6, 1500–3000 d2 |
| border-12 … -61 | treasure | 2 | average | – | crystal, mercury, sulfur (one each, turn about) | 500–3000 d6, 3000–6000 d3 |
| hub | treasure | 4 | strong | 2 neutral | gold ×2 | 6000–10000 d3, 10000–20000 d1 |

Connections: start—each neighbouring border normal 3000; border—hub normal 7000. The rare mine of each border turns about so every
start has each rare resource one zone away.

### Frostheart (`frostheart`): 2 players, after the reference picture's layout
Sizes 96, 128, 160; players 2, humans 2; no underground. Two rich starts with a short front between them, a snow heart in the middle
that every zone touches, and three outer zones that are not alike (a wing for each start and a far zone they share).

| Zone | Type | Size | Monsters | Towns | Mines | Treasure | Terrain |
|---|---|---|---|---|---|---|---|
| start-1, start-2 | start | 3 | weak | 1 own | gold, lumber ×2, ore ×2 | 100–1500 d10, 1500–3000 d3 | native |
| front | treasure | 2 | average | – | crystal, mercury, sulfur | 500–3000 d6, 3000–6000 d2 | rough |
| heart | treasure | 3 | strong | 1 neutral | gold ×2 | 3000–6000 d4, 10000–20000 d2 | snow |
| wing-1, wing-2 | treasure | 3 | average | 0–1 neutral | crystal, mercury, sulfur | 500–3000 d6, 3000–6000 d4 | dirt, rough |
| far | treasure | 4 | strong | 1 neutral | gold | 3000–6000 d5, 6000–10000 d2 | dirt, wasteland |

Connections: start-1—front—start-2 normal 3000; each start—its wing normal 2500; wing-1—far and wing-2—far normal 6000; every zone—heart
normal 9000 (the starts' with border guards of one colour, its Keymaster's Tent in the far zone).

### Deep Roots (`deep-roots`): 4 players, with underground
Sizes 128, 160, 192; players 2–4, humans 4; teams 2–4; underground. Each start has a field beside it on the surface; a gate in the field
leads to a cave below; the caves ring a deep core that holds the best treasure.

| Zone | Type | Level | Size | Monsters | Towns | Mines | Treasure |
|---|---|---|---|---|---|---|---|
| start-1 … 4 | start | 0 | 3 | weak | 1 own | gold, lumber, ore | 300–1500 d6, 1500–3000 d3 |
| field-1 … 4 | treasure | 0 | 2 | average | – | crystal, mercury, sulfur | 500–3000 d6, 3000–6000 d3 |
| cave-1 … 4 | treasure | 1 | 3 | average | 0–1 neutral | gold, mercury | 1500–4000 d6, 4000–8000 d3 |
| core | treasure | 1 | 4 | strong | 2 neutral | gold ×2 | 6000–10000 d4, 10000–20000 d2 |

Connections: start—its field normal 1500; neighbouring fields normal 5000 (a ring on the surface); field—its cave gate 4000;
neighbouring caves normal 6000; cave—core normal 9000.

### Checks for the new templates
Each passes `sim maps` (no problems in 20 seeds at every size, deterministic, starts reachable, no validator error, AI play and replay),
stays inside the density target, and its fairness spread (Generate many) stays within the validator's ±15 % for alike zones. The
new-game screen lists them with the others.

## Plan
Each step is one change with a green test suite and `sim maps` passing.

### Step 1: Density measures
`MapDensity` (per zone: fillable share, scenery share, objects, guards, mean walk to an object), in `TemplateBatch` and the Seeds tab;
`sim density <template> [--size] [--seeds]` prints the table above. Record today's numbers as the baseline in this file. Tests on a
`TestWorld` map with known counts.

*Done*: `MapDensity` (Core.Generation) measures a generated map by its layout, or any map with its zones given (`ZoneMap`), per zone:
tiles, fillable ground, the share of it under scenery, scenery pieces, objects, obelisks and guards (with both per 100 tiles), and the
mean walk to an object (8 ways around blocked cells, through guards, a diagonal step 1.5). An object belongs to the zone of its visit
tile. Until step 2's paths exist, the roads stand in for them: a road tile is never fillable. `MapDensity.Total` is the whole map,
`MapDensity.Spread` each zone's smallest, mean and largest over many maps. `TemplateBatch` measures every map it checks
(`BatchMap.Density`, `BatchSummary.Density`); the Seeds tab shows a table of each zone and the whole map (means, the smallest and largest
in each cell's tooltip) and each card the map's scenery share, objects and guards per 100 tiles. `sim density <template|all> [--size N]
[--seeds N] [--seed S] [--markdown]` prints each zone and the map, at the template's middle size by default. The baseline is in the
Study.

### Step 2: Free paths, obstacle fill and large scenery
`ZonePaths`, `ObstacleFiller`, clumps out of `TerrainPainter`, towns' clearings, the obstacle density's new meaning; the large scenery
rows with placeholder models; `MapDensity` takes the paths and the towns' clearings out of the fillable ground (the roads stand in for
them until then). Generator version 17. Tests as listed in Checks. Docs: `random-maps.md` pipeline and obstacles,
`adventure-map.md` scenery.

*Done* (ADR-416): `TerrainPainter` paints terrain and walls only. `SettlementPlacer` keeps a clearing of 2 tiles round each town.
`ZonePaths.Lay` (stage 5c) lays the paths as designed above, with one search from all the nodes a zone (the tree over the touching
areas is one of all the walking costs, Mehlhorn) and the loops one in six of the other touching pairs, but the entrances are leaves, not
nodes: a visit ends a move, so ways meeting at an entrance cut off what lies beyond once the ground is filled. Each entrance gets a spur
to the nearest path (through its guard if that is the way: a first taste of step 3's pockets), at once for the objects already placed,
in `ZonePaths.Join` for the treasure and the obelisks. `ObstacleFiller` (stage 6b) fills the share of the fillable ground (open, and no object,
road, path, clearing, passage or river) that the density sets, 30 / 52.5 / 72.5 % (the targets' middles), each tile by its terrain
(`SceneryDensity.Fill`, 90–110 %), never past it: pieces of 6 cells or more to half the share, then any. Mirrored zones get the first zone's pieces
through the symmetry, turned (ADR-252), covered where an object or path is in the way and topped up to their share; their objects are not
always exact images (footprints are not mirrored), so the share is equal, not every piece. Nine large kinds in `scenery.csv` as in the
table (volcano, dune ridge and mire with a second size), drawn as blocks of their kind's colour and height. `MapDensity` on a generated
map keeps the same tiles out of the fillable ground. Measured with `sim density all` (20 seeds, middle sizes): every shipped zone has
29.6–31.0 % of its fillable ground under scenery (was 2–3 %), 60–73 % of a zone is fillable (was 77–92 %), the mean walk to an object is
6.1–13.4 tiles (was 5.8–12.9) and the objects per 100 tiles are unchanged; a map takes 60 ms (72) to 0.7 s (160). Tests:
`ObstacleFillerTests` (paths link every entrance and passage without leading through an entrance, the filler never fills a path,
clearing, passage, road, river or object cell, every object reachable from the starts on dense maps of every shipped template, the share per density, mirrored zones filled alike, the copy turned, determinism, a dense 192
map in time), the large rows in `SceneryTests`.

### Step 3: Treasure density, piles and guards
Template format v11 (`density`), `TreasurePiles`, pockets, pile spacing, guard thresholds; the template editor's Count / Density switch
and validator rule; format samples for v10 and v11; `MapDensity` takes the pile mouths out of the fillable ground. Generator version 18.

*Done* (ADR-418): `TreasureBand` has `Count` or `Density` (`Piles(zoneTiles)`, `TreasurePlacer.DensityArea` 500); the validator wants
exactly one. `TreasurePiles` is the pile table above, with a scroll at 1500 a level (two thirds of the value, up to level 3) and shares
of at least 250 (a chest 500) that add up to the drawn value exactly. Piles go into pockets as designed: the entrances around a mouth
beside a path (else a spur joins the mouth to the paths); a guarded pile's guard on the mouth and, where the zone has paths, the other
open tiles around its entrances sealed with scenery at once (`SceneryPlacer.Cover`), not by the filler later, which counts the seals
toward its share. Spacing 5 below a total density of 8, one less for every 4 more, down to 2; guard thresholds weak 3000, average 1500,
strong 800. Mirrored zones draw contents and places from the first zone's streams and choose around a mouth in its frame, so their
piles are alike. The template editor's band row: values, Count / Density, piles. Samples `TemplateSamples/v10` (with its upgraded form)
and `v11`. `sim density all`: scenery 29.8–31.0 %, `sim maps` passes. Tests: `TreasurePileTests` (a guarded pile sealed so only its
mouth leads in, checked tile by tile and by walking from the starts with the mouths shut, on dense maps of six shipped templates; every
mouth touches a path, keeps its spacing and is never filled; mirrored zones get the same piles; a dense-band zone places all its
piles), `TemplateFormatTests`, the piles in `RoadAndTreasureTests` (counts, density by area, values shared exactly, guards on the mouth).

### Step 4: New object families
Map dwellings, spell boxes, signs and Seer's Huts (RMG-19); zone object overrides later. Generator version 19.

*Done* (ADR-419): after the site, box and marketplace draws, one pile in 6 is a map dwelling worth a week's growth × fight value × 1.5
(between half the drawn value and the value, two of a tier a zone; tiers 3–5 keep their own guard, tiers 1–2 get their own creature on
the mouth); a box is gold, experience, creatures or spells (one level, one to five spells at 1000 × the level, taught by the box's hero
event, so no format change); from 3000 one pile in 12 is a Seer's Hut (one a zone) asking for a minor artifact that is then placed as a
guarded pile of its own in another zone (mirrored huts' zones are images), the reward gold or experience worth the value; one sign a zone
beside a path. The quests and box events are the scenario's map events. Step 3's invariant review, fixed here: a pocket may not split the
open ground near it, the zone's paths are one network, the seals take at most the obstacle share of the ground still fillable (past it a
guarded pile goes unsealed), mirrored zones count by the first zone's area and order their mouths per tile of its frame, map-limited
sites take room for the whole mirror cycle and relics go only to zones that are their own image; obelisks and signs must be reached.
Tests: `ObjectFamilyTests`; `TreasurePileTests` adds bands of HoMM3's density on the cases the review found.

### Step 5: Map monster strength (RMG-17)
A new-game option (weak, normal, strong, plus the template's), the editor's Generate panel and `sim generate --monsters`; multiplies the
zones' guard strength; saved in `GenerationInfo`.

*Done* (ADR-420): `MapMonsterStrength` weak / normal / strong multiplies every guard the generator places (piles, mines, connections,
garrisons) by 50 / 100 / 150 % on top of the zone's own strength; whether a pile is guarded stays the zone's threshold. The new-game
screen offers it beside the difficulty for random maps, the Generate panel under the hero limit, `sim generate --monsters`; saved as
`GenerationInfo.Monsters` (save format 8; older saves read as normal) and named in an editor map's description. Normal gives version 19's
maps unchanged. Tests: `MapMonsterStrengthTests`.

### Step 6: Retune the eight shipped templates and balance
Every shipped template's bands to densities; Generate many and the density target; AI games before and after (turn time, length, seat
balance); tune pile values, guard thresholds and the `DensityArea` constant from them.

*Done* (ADR-422): every shipped template's bands by density, by the zone's role (start 400–900 d5, 900–1800 d1; treasure by its monsters,
weak 1000–2000 d5, 2000–4000 d2, 4000–7000 d1, average 800–2000 d4, 2000–5000 d3, 5000–9000 d1, strong 1500–4000 d5, 4000–8000 d2,
8000–14000 d1; junctions none; obstacles kept sparse); guard thresholds weak 1200, average 800, strong 500, so most treasure piles are
guarded; `DensityArea` kept at 500 and the guard's share of the value kept. `DensityTarget` holds each zone to the target table (junctions
to their scenery only); `sim maps` fails a shipped template off it over 20 maps, `sim density` lists the misses, the Seeds tab marks them.
`sim density all` (20 maps, generator version 20): start zones 2.3–2.6 objects per 100 tiles, treasure zones 3.4–4.1 objects and
1.1–1.5 guards, walks at most 5.1 tiles, scenery 29.6–30.9 %. AI games before and after (`sim game`, four seeds a template, 100 days;
the table is in ADR-422): game lengths and seats within the seeds' noise, more fights (up to half again), larger armies on the two-player
and team maps, AI turns up to twice as long (under 0.1 s). The games and the steps 4–5 review found and fixed: a Seer's Hut in a zone that
is its own image (its target a zone whose mirror cycle fits), spurs searched in the first zone's frame, a guard that won with only
summoned creatures left (it leaves the map, beaten by the player whose hero fought it). Tests: `DensityTargetTests`, the huts' case in `TreasurePileTests`, `GuardTests`.

### Step 7: The four new templates
`three-crowns`, `six-banners`, `frostheart`, `deep-roots` in `src/Core/data/templates`, tuned with Generate many; `sim maps` in CI picks
them up; the design doc's list of shipped templates.

*Done* (ADR-424): the four templates as laid out above, the new-game screen and the editor listing them. Tuned against the target and
`sim fairness` (20 seeds at every size): treasure zones keep normal obstacles, start zones are sparse (normal obstacles made the walks
to alike starts' mines too unequal); bands by role as step 6's, denser for normal obstacles, with a band of cheap unguarded piles in each
treasure zone (the walk within 4 tiles); the prize zones top at 10000–15000. Three Crowns' starts have all six mines (the larders' stood
too unevenly far in a triangle); Deep Roots is mirrored by a quarter turn (unmirrored, 3 seeds in 10 had a fair map at 192); Six
Banners' borders hold two rare mines in turn; Frostheart's border guards are blue, and a colour's Keymaster's Tent stands in its
first connection's zone by template order, so far–heart, listed first, puts it in the far zone. `MapGenerator.Attempts` is 16.
Fair after the retries in 239 of 240 seeds (Three Crowns 128 seed 5 is not), at the first try in 5–85 %; every zone on the target. The
review of steps 6–7 found and fixed: a mirrored zone's image places each pile as the first zone of its cycle did (whole, as one object,
or stopping where it stopped), so mirrored piles are alike or the image's want of room is a problem the retries see; a zone called
`map` is held to the target once. Tests: the rich-band cases of `TreasurePileTests` (mirror-duel 72, ffa-8 128, deep-roots), `DensityTargetTests`.

### Step 8: The view
Scenery instancing for thousands of pieces, ground clutter with its setting, the editor's perf check on a dense 192 map; art prompts for
the large scenery for the owner's review.

*Done* (ADR-425): the map objects' boxes are one `MultiMesh` per size and square of 32 × 32 tiles with fixed bounds, so the renderer
leaves out the squares out of view and out of each shadow; scenery makes no nodes, and a reshape of the ground looks objects up instead of
searching every known one. Ground clutter: `GroundClutter` (Core.Domain) gives each open tile up to three pieces by its terrain from its
position alone, `GroundClutterView` draws them per kind and 16 × 16-tile square near the camera; "Ground clutter" in the F10 menu's
Settings (on by default) and the editor's View menu. `sim generate --obstacles` and `perf-editor.ps1 -Dense` time the editor on a
192 × 192 `ffa-8` map with dense obstacles (19674 scenery pieces, 21832 clutter pieces): open 1.7–2.2 s, idle p95 6–13 ms, painting
73–81 fps, the validation's frames within 50 ms but once (52 ms); the default 256 map meets every budget. The nine large kinds' prompts,
with proposed heights, are in environment-prompts.md for the owner's review. Tests: `GroundClutterTests`.

*After* (ADR-427, generator version 21): mirrored zones keep their first zone's landmarks (a piece that does not lie exactly in an image
lies near it, or as a piece made for the image's ground, and lost large pieces are laid elsewhere as large ones); the step 8 review's
fixes; Frostheart's far zone and Deep Roots' core keep a margin under the walk bound; Three Crowns has one passage from each march to
the crown (two left no room at 128). Every template is fair after the retries in 600 seeds of 600. Left to the owner: the large scenery's art.

## Questions
The owner took every recommendation (ADR-417, 2026-11-29).

| Question | Recommendation |
|---|---|
| **RMG-14**: how much treasure | HoMM3's number of piles (density per 500 tiles), with values tuned by AI games in step 6. The look needs the count; the economy can take smaller values per pile if games run too rich |
| **RMG-15**: what obstacle density means | The share of the ground the paths and objects leave that is filled: sparse 25–35 %, normal 45–60 %, dense 65–80 % |
| **RMG-16**: piles | Yes: one to five objects behind one guard, in a pocket off the path |
| **RMG-17**: the map's monster strength | Yes, on the new-game screen and the Generate panel, as in HoMM3 |
| **RMG-18**: free-roaming monsters | No change (RMG-3): every monster guards something, as in HoMM3 |
| **RMG-19**: new object families | Dwellings, spell boxes and signs yes; Seer's Huts yes (the quest objects exist); zone object overrides later |
| **RMG-20**: ground clutter | Yes, view only, with a setting to turn it off |
| **RMG-21**: `count` in templates | Keep it beside `density` (exactly one per band), so user templates still load and fixed counts stay possible |
| **RMG-22**: the four new templates | Three Crowns, Six Banners, Frostheart and Deep Roots as above |
