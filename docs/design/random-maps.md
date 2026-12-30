# Random map generation (templates)

> Part of the [game design](overview.md). Modelled on the Heroes 3: Horn of the Abyss template system (ADR-023, ADR-034, ADR-064).
> Everything here is built unless tagged *(planned)*; numbers are placeholders. Open items ❓:
> [open-questions.md](../../memory-bank/open-questions.md).

Core `MapGenerator` (`EternalWars.Core.Generation`). Twelve shipped templates in `src/Core/data/templates`: `duel`, `ffa-4`, `2v2`,
`mirror-duel`, `ffa-8`, the tournaments `twin-vales-small`, `twin-vales`, `twin-vales-large`, and `three-crowns`, `six-banners`,
`frostheart`, `deep-roots` (below); CI checks each with `sim maps` (no problems, deterministic, starts reachable (a tournament's apart),
no map validator error, AI play and replay work, and every zone on the [density target](#density-target) over 20 maps). Their treasure
is by density (ADR-422, ADR-424), by the zone's role and obstacles:

| Zone | The first eight (sparse obstacles) | The last four (starts sparse, the rest normal) |
|---|---|---|
| Start | 400–900 d5, 900–1800 d1 | 400–900 d5, 900–1800 d2 (Frostheart's rich starts d6, d2) |
| Treasure, weak monsters | 1000–2000 d5, 2000–4000 d2, 4000–7000 d1 | 300–1000 d3, 1000–2000 d6, 2000–4000 d2 |
| Treasure, average | 800–2000 d4, 2000–5000 d3, 5000–9000 d1 | 300–800 d4, 800–2000 d5, 2000–5000 d3, 5000–9000 d1 (caves 1000–2500, 2500–6000, 6000–10000) |
| Treasure, strong | 1500–4000 d5, 4000–8000 d2, 8000–14000 d1 | 250–500 d4 (Frostheart's far zone and Deep Roots' core d5), 1500–4000 d6, 4000–8000 d2, 8000–14000 d1 (the prize zones 10000–15000) |
| Junction | none (a crossing: its towns, mines and guards) | – |

The four newest (ADR-424; treasure zones normal obstacles, start zones sparse):
- **Three Crowns** (2–3 players; 96, 128, 160): three starts in a triangle, each with a private larder (lumber, ore and the rare mines)
  behind it, a march (a gold mine, maybe a town) between each pair of starts and a strong crown in the middle (a town, two gold mines),
  reached by a passage from every march. Each start has all six mines at home.
- **Six Banners** (2–6 players, teams of 2–6; 128, 160, 192): six starts in a ring, a border zone between each pair of neighbours with
  two rare mines in turn (crystal and mercury, mercury and sulfur, sulfur and crystal), so every start has each rare resource next door,
  and a hub with two towns in the middle.
- **Frostheart** (2 players; 96, 128, 160): two rich starts (two lumber and two ore mines) with a rough front between them, a snow heart
  (a town, two gold mines) that every zone touches, a dirt-and-rough wing for each start and a far zone of dirt and wasteland they share.
  Blue border guards hold the starts' ways into the heart; the blue Keymaster's Tent is in the far zone.
- **Deep Roots** (2–4 players, teams of 2–4; 128, 160, 192; underground; mirrored by a quarter turn on each level): a field beside each
  start on the surface, a gate in each field down to a cave, the caves in a ring round a deep core with two towns and the best treasure.

## Goals
- **Game and editor both generate**: the new-game screen (template, size, players, seed, options; ADR-086) and the editor's
  [Generate](#editor) tab, into an **editable** map (ADR-087). Both offer the map's **monster strength** (RMG-17, ADR-420): weak, normal or
  strong, as in HoMM3; `sim generate --monsters` too. Both make the map off the main thread (ADR-540): the screen says the map is being
  made, with the seconds so far, and offers Cancel; it starts no second map meanwhile, and a map given up (Cancel, a setting changed, the
  screen closed) is dropped when it comes. The new-game screen's box covers the setup until the map comes; the editor stays usable, the
  Generate button greyed.
- **Templates** (`*.ewtemplate.json`) come from the [template editor](#template-editor), saved to `user://templates` by default; the editor lists
  shipped and valid user templates, the new-game screen only shipped ones so far.
- **Deterministic** from (template, size, players, seed, monster strength, generator version), so a seed shares a map; each stage has its own seed stream
  (`SeedStreams`). Output is a scenario `GameState` (ADR-064), saved as an ordinary map by `MapConverter.ToDocument`.

## New-game random-map setup

Player rows label colour and player, controller, faction/town, hero, team, and the applicable starting bonus; a LAN lobby adds its joined-player
column, and templates with fixed teams say so. Template generation settings (map size, hero limit, monster strength) stay separate from the player
rows. General and advanced game rules are collapsed under **Details** by default; that section holds fog of war, difficulty, turn timer, and the
seed in debug builds. Tournament templates keep their fixed one-hero limit and do not show the random-map hero-limit control.

Generating a map covers the setup while it runs. If generation is refused or fails, keep every selected setup value and offer **Try again**; do
not replace the user's choices with defaults. When all attempts produce a map with problems, retain the best result and offer **Start anyway**.
Changing a setting discards that result so a subsequent start makes a map from the updated setup (ADR-674).

Arena and Tournament setups use the same player-row order as random maps: colour/controller, faction or town, hero, then team; template-only starting
bonuses remain in the template rows. A match panel beside the rows shows its length, deciding-battle win condition and available choices. Tournament
restrictions are grouped separately, and the map's ordinary victory and defeat objectives are not shown because the deciding battle overrides them.

## New-game scenario browser

Hand-made maps, random-map templates, arenas, tournaments and campaign-like maps share one searchable list. The category filter starts at **All maps**;
the size filter and saved name/size order apply to the same list. A map passed on launch is the preferred opening selection. Reordering the list does not
reset its player setup; filtering the selection out chooses a visible entry, and an empty result clears the details and disables Start.
The player table uses the available width and scrolls for additional rows. The form scrolls when necessary,
keeping Details, validation feedback and Start above the status bar even with advanced rules expanded.

A selected hand-made map shows a cached, top-down colour preview of its surface terrain, its size and player/team summary, and its explicit victory and
defeat objectives. Browsing a random-map template does not run generation: its preview area says that the map is generated only when Start is pressed.
Unreadable map data clears stale summary and preview details and cannot be started.

## The template (`MapTemplate`, format v14)

Each zone offers an optional **Atmosphere** section (ADR-574). Pick a look or enable **Seeded biome choice**.
The latter selects from the primary terrain's palette on its own stream. The generated map keeps the result
even after terrain patches and roads have been added. Unset zones follow each tile's biome. See
[presentation](presentation.md) for the controls.
- Name, description, supported sizes, player range, max humans, underground or not, **heroes per player 1–8** (default 8; written into the
  scenario's rules; `MapGenerator.Build` / `EditorMapGenerator.Generate`, the editor's Generate panel and the new-game screen may override it;
  one limit for every player).
- **Week and month events** (ADR-084): `weekEvents` with `enabled`, `skipWeeks` (0–8), `weeklyFactions` / `monthlyFactions` (town ids or
  `neutral`; omitted = playable towns); [rules](towns-and-economy.md#week-and-month-events).
- **Zones**:
  - type: player start, AI-only start, treasure, junction (= treasure, only affects validator warnings);
  - owner slot (start zones), relative size, level;
  - **towns**: player and neutral (min / max), allowed neutral town types (empty = any playable; filtering by town group is post-1.0, ADR-072,
    RMG-11); a start town takes its player's pick; start zones may list pre-built buildings and dwellings by tier;
  - **mines**: minimum per resource, guarding (`Auto`, `Always`, `Never`), extra resource piles;
  - **treasure**: up to three value bands, each with either a **count** of piles or (format v11, ADR-418, RMG-21) a **density**: piles
    per 500 tiles of the zone, HoMM3's meaning, so bigger zones get more (e.g. 500–3000 d9, 3000–6000 d6, 10000–15000 d1 gives a
    1000-tile zone 18 + 12 + 2 piles). A band has exactly one of them; older files have counts and load unchanged;
  - **obelisks** (format v9, ADR-140): 0–25, or unset; the unset zones share what is left of the map's 25, split evenly (the first zones
    one more), so by default a map gets 25. None on maps under 24×24 (no Grail fits);
  - **monster strength**: none, weak, average, strong; **obstacles**: none, sparse, normal, dense: the share of the zone's fillable ground
    the [obstacle fill](#free-paths-and-obstacle-fill) covers with scenery, 0, 30, 52.5 and 72.5 % (ADR-416), each tile weighed by its
    terrain: forest floor 110 %, highlands 108 %, rough, swamp and rocky ground 105 %, grass, snow and subterranean 103 %, dirt,
    wasteland and cursed lands 100 %, lava 95 %, sand, beach and ice 90 %; allowed terrains (empty = the level's default pool);
  - `mirror` (below); `graphX` / `graphY` (template editor drawing only).
- **Connections**:
  - kind: **normal** (one-tile passage guarded by `GuardValue` army power), **wide** (five tiles, unguarded), **gate** (linked two-way gates
    near the border, guarded on both ends) or **portal** (ADR-112: linked portals anywhere in the two zones, any levels, guarded on both ends;
    the zones need not touch). Gates and portals are the ways across levels;
  - **passages**: 1–8, spread along the border;
  - **guard** (ADR-112, RMG-11, MAP-20; `connectionGuard` for the template, `guard` per connection, normal connections only): `Monsters`
    (default), `Garrison` (a neutral garrison holding troops of the guard value; monsters where no tile can hold one), `BorderGuard` or
    `BorderGate` of a `colour` (red, green, blue, black; drawn when omitted), with that colour's [Keymaster's Tent](adventure-map.md#utilities-and-travel)
    in the `from` zone of the first connection of that colour in template order (one tent per colour; ADR-424), guarded by that
    connection's guard value;
  - **chance** (RMG-13): 1–100 %, default 100, rolled from the seed; a dropped connection the zones need to stay connected is made anyway (in
    template order); the layout places zones as if it were there.
- **Roads** (whole template): on / off, road type (default dirt), which mines get one (default lumber and ore), gates (default on).
- **Piles by mines** (whole template, format v13, ADR-557): `minePiles`, on by default (an older file has them): the
  [piles beside each mine's entrance](#mine-piles); off, the mines stand alone.
- **Fairness** (whole template, format v12, ADR-550): each of the three [fairness measures](#pipeline) (`mines`, `treasure`, `guardWay`) is
  `Enforced` (a gap fails the attempt, after the [repairs](#fairness-repairs)), `Advisory` (measured and reported with the map, never a
  reason to try again) or `Off` (not measured; its number is 0). A template that says nothing, and every older file, enforces all three.
  Connectivity is always enforced and a tournament's separation stays as the tournament asks; the tolerance is the same for every template.
  The shipped templates enforce everything except **Eight kingdoms**, whose treasure is advisory: it is the measure that fails most on its
  eight mirrored starts and matters least there, since the quarter turn gives every start the same zones and the gap comes only from how
  the shared middle's items split by distance, which no repair may change on a mirrored map.
- **Teams** (RMG-6, ADR-070, ADR-117): an optional team per start zone (same number = allies), `teamsLocked`, `minTeams` / `maxTeams`
  (empty = any). The validator checks 2 ≤ fewest ≤ most ≤ players, fewest ≤ `minPlayers`, and that locked teams fit. Generated maps carry
  the counts; team rules: [victory-and-modes.md](victory-and-modes.md#game-options).
- **Mirrored templates** (RMG-9, ADR-117): `symmetry` `None`, `Vertical`, `Horizontal`, `Diagonal`, `RandomAxis` (drawn from the seed) or
  `HalfTurn` for **2 players**, `QuarterTurn` for **4 or 8** (8 = four a level, with the underground). Each zone names its image with
  `mirror`; mirrors form cycles of 1 (a middle zone) or the symmetry's order, of alike zones on one level; a start zone is never its own
  image; every connection's image must be a connection like it. The layout keeps the symmetry (Voronoi, symmetric centres, the grid copied
  tile by tile) and mirrored zones share their rolls, so content is the same on every side.
- **Tournament templates** (format v10, ADR-366): `tournament` makes every map of the template a
  [tournament](victory-and-modes.md#game-modes). The zone graph is in two parts, one per player: a player's part is the zones the
  connections reach from its start zone. The validator wants exactly two players who are not allies, every zone in one part, and no
  connection, gate or portal between the parts (it names the way it finds); the whole graph need not be connected, and a part may be a lone
  start zone. A hero limit other than 1 is ignored, with a warning. A border guard's colour gets a Keymaster's Tent in each part that has
  one. The generator refuses a setup of other than two players, or of two allies; the template batch does not ask its players to reach
  each other, and the map validator does not warn that the parts touch (they do across the wall between them). The shipped ones are the
  mirrored **Twin Vales** at 72 (Small: a start and a vale behind it), 96 (a start, a vale with a town, strongly held heights) and 128
  (Large: a start between a meadow and a fen, heights beyond both): guards from weak at the start to strong at the far end, for a
  tournament of two weeks to a month or more.
- **Validator** (`TemplateValidator`): errors for players, sizes, zones, start zones, connections, passages, empty levels, connectivity,
  teams, and counts over their ceilings (`TemplateLimits`: zone size 100, towns 8 of each kind, 16 mines a resource, 64 extra
  piles, 16 treasure bands, a pile's value and a guard 100,000, a band's density 50 or count 13,107); warnings for unfair start zones.

## Pipeline
Generator version 48 fits [dwellings by recruit](adventure-map.md#creature-dwellings) (ADR-863) and uses the [hamlet footprints](../technical/asset-pipeline.md#hamlet-scale)
for scenery placement (ADR-811, ADR-812) and the [reviewed site layouts](adventure-map.md#map-objects). Asymmetric
sites can face left or right. Border gates place their two posts across the wall with the central
cell open to travel. Routes keep the approach to a permanent blocked entrance clear (ADR-803).

| Stage | Class | Does |
|---|---|---|
| 1 | `ZoneLayouter` | Places zones from the connection graph and balances their areas on curved Voronoi borders, or cuts rectangles |
| 2 | `TerrainPainter` | Shared landforms, terrain patches and walls between zones |
| 3 | `ConnectionPlacer` | Passages, their guards (`GuardPicker`), gates and portals |
| 4 | `SettlementPlacer` | Towns and clearings on level sites where possible, neutral garrisons, mines and guards, resource piles |
| 5 | `RoadPlacer` | Routes by grade between towns, passages, gates and the chosen mines |
| 5b | `RiverPlacer` | Rivers from high ground to lower outlets, with the river type set by the spring's terrain |
| 5c | `ZonePaths` | The free paths of each zone (below) |
| 6 | `TreasurePlacer` | Treasure by value band in pockets near paths, banks or settlements. Valuable piles get an Area guard and seals. After unguarded obelisks (ADR-140) and a sign per zone (`SignPlacer`), `ZonePaths.Join` connects every entrance to a path. |
| 6b | `ObstacleFiller` | Spends the zone's [scenery](adventure-map.md#scenery-and-rivers) budget according to landforms and nearby features |
| 6c | `WaterBodies` | Each pond or lake piece becomes deep water on its blocked tiles (a lake on snow keeps its frozen model); water blocks as the piece did (ADR-478) |
| 6d | `ReliefPainter`, `ReliefShaper` | Blend the terrain heights with the shared landforms, lower channels and level footprints ([relief](#relief)) |
| 7 | `ScenarioAssembler` | Players, owners, picked towns and heroes. Empty slots stay neutral |
| 8 | `MapFairness` | Reachability and fairness (below) |

- <a id="mine-piles"></a>**Piles by mines** (RMG-23, ADR-557; unless the template turns them off): after a zone's mines, each mine rolls
  how many piles of its own resource lie beside its entrance: none 20 %, one 40 %, two 30 %, three 10 % (the rolls first, from a stream of
  their own, so mirrored zones get the same counts; the places from another). Each pile holds a day of the mine's output (gold 1000, lumber
  and ore 2, a rare resource 1). The generator chooses free open tiles near the mine's approach,
  nearest first. It leaves space in front of the yard for the visitor.
  Piles never go behind the mine or in front of another entrance. Each pile and the entrance must keep a way out over free
  ground. A mine without room gets fewer piles. Generated mine guards defend the mine alone. These piles count towards
  treasure value for fairness and are excluded from treasure band counts and densities.
- **Zone borders** (ADR-597) follow broad bends and smaller inlets. The map seed gives each level
  its own curves, scaled to its typical zone width. Adjacent zones share a contour, and mirrored
  zones share the same bends. The generator balances areas on the curved layout before placing
  walls and crossings. A wide pass can widen only within the two zones it connects.
- **No free-roaming monsters** (RMG-3): monsters guard passages and gates (Classic), mines (their own guard) and treasure (Area, ADR-065).
- **Geography** (ADR-637) gives each level a seeded pattern of ridges, valleys, moisture and channels.
  Corresponding tiles in mirrored zones share these values. Secondary terrain grows in connected patches
  inside the allowed terrain list. Rough ground favours heights, swamp favours wet hollows and woodland
  favours moist, moderate ground. Towns prefer level footprints, sawmills favour woodland, mercury mines
  favour wet ground and other mines favour high or rocky ground. Each choice compares up to twelve legal
  sites. A starting town stays near the zone centre.
- **Roads** (RMG-4, ADR-637) connect each zone's first town or central tile to its destinations. Existing
  roads are cheapest. A steep grade or ridge can justify a detour, but a route can still cross a pass.
  Later objects keep off roads, passages and free paths.
- **Rivers** (MAP-26, ADR-637) have a one-in-two chance per zone. The spring favours high ground by
  rock or, if there is none, the map edge. The generator looks for a lower outlet at least seven tiles away
  in the same connected area. It skips the river if none fits. A course can cross a road or a low saddle
  but favours damp hollows and avoids running along roads and map edges.
- <a id="free-paths-and-obstacle-fill"></a>**Free paths and obstacle fill** (ADR-416): scenery comes last and fills the ground off a network of free paths, so a dense zone is
  corridors between obstacles and every object stays reachable.
  - **Paths** (`ZonePaths`, a zone with obstacles): the nodes are the zone's tile of every passage, the middle of a zone without a town,
    and waypoints 6, 8 or 10 tiles apart and from every entrance (sparse, normal, dense). A minimum spanning tree joins them by walking
    cost, plus one in six of the other pairs of nodes whose areas touch, so there are loops; each edge is the cheapest way over open
    ground, through guards, never through an entrance. Entrances are no nodes, since a visit ends a move and ways must not meet there:
    each gets a spur to the nearest path (through its guard, if that is the way), the objects already placed at once, the treasure and
    obelisks after they are placed. Paths are one tile wide; roads are paths two tiles wide. A piece of the paths the tree does not reach
    (a road's stretch through a corner of the zone) is joined to the rest by the shortest way, so the paths are one network. Later objects
    keep off them.
  - **Clearings**: the free tiles within 2 of a town's cells stay open.
  - **Fill** (`ObstacleFiller`): the fillable ground is the zone's open ground that no object, road, path, clearing, passage, river or
    pile's mouth takes; the seals of the treasure's pockets count toward the share. Its share by the obstacle density (above) is filled,
    never past it: pieces of 6 cells or more until half of it, then any piece, each on a drawn tile
    as `SceneryPlacer` picks (a kind by weight among those that fit there and suit the ground, trees and rocks most, the terrain's own
    kind far more; then that kind's largest fitting piece, ADR-157), a single rock where nothing else fits.
    Snow favours treeline stands as strongly as tundra does (ADR-604). Like grows by like (ADR-555):
    a kind is drawn four times as often within 2 tiles of a piece of its kind and twice as often by one of its group (woods: trees,
    forests, bushes, thickets, treeline stands, mushrooms, flowers; stone: rocks, outcrops, tors, buttes, mountains, pillars, fissures, mounds,
    volcanoes, craters, ice ridges; the dead: dead trees, deadwood, bones, skeletons, blighted thorns and trees, graves; the wet: marsh,
    backwater, shore wrecks and driftwood, ponds, lakes, mires; the desert: cacti, scrub, dunes; the village:
    hamlet buildings, farmyard props). A fill lays at most one giant skeleton, three hamlet buildings and three farmyard props; a zone's
    treasure seals are one fill. The editor's scatter shares these grouping rules.
  - **Settlement groups** (ADR-661) use the scenery offsets of built-in stamps around existing towns,
    mines, dwellings, markets, shrines, obelisks and occasional road tiles. A group can reflect sideways
    and shift individual pieces one tile to fit. A source zone spends up to one eighth of its remaining
    obstacle target on up to four groups of two to five pieces. Centres are at least nine tiles apart.
    Incomplete groups give back their cells. The usual terrain, landmark caps and route protections apply.
  - **Working yards** (ADR-813). After copying and filling the zones, keep bakehouses within
    four tiles of a dwelling, market, town, mill or kitchen garden. Keep straw ricks within three
    of a barn, mill, granary, crop or hurdle. Measure the shortest distance between occupied cells
    in eight directions on the same level. Keep the cells next to town gates clear of these props
    and leave at least six tiles between anchors of the same prop. Rehouse a misplaced prop by
    exchanging it with suitable rocks or bushes of the same footprint and zone. Otherwise use
    natural cover on its original cells. Carts and wells remain eligible for isolated roadside sites.
  - **Surroundings** (ADR-637) guide the generator's fill order and weights. Woods gather by sawmills,
    stone by mines, and scrub and trees around water. Ponds favour low ground, river outlets and water
    wheels without a river. In a start zone the scatter pass limits new water to one tile in forty of its
    fillable ground. Scenery fills the surroundings of towns and large landmarks last, keeping views open
    where the zone's density allows.
  - **Local variation** (ADR-795). After choosing a piece of natural scenery, the fill looks for the same
    definition within three tiles in both axes on that level. On a repeat it can show another member of
    the same family with the same rectangular footprint. Every tile must suit that member. Woods, fungi,
    stone, deadwood, desert plants, marsh plants and backwaters have separate choices. Do not reuse a
    nearby definition or select a new authored accent beside another. Keep bushes and thickets low
    so they do not hide treasure. Skip substitutions between the numbered single pines, which draw from
    the same stand. Keep the original when no alternative fits. Regional outcrops use only their first
    listed terrain. The fill remembers settlement accents without
    replacing them. The same choice runs on the scenery sealing guarded treasure.
    A separate seed stream leaves the original draws, grouping, caps and water budget intact. Fit the original
    in mirrored zones first, then carry its variation over if the image still uses that original and all
    transformed cells suit the alternative.
  - **Natural details** (ADR-796). After that choice, a separate seed stream can vary a repeated
    ice or lava obstacle, mushroom cluster, fissure, mound, pine, patch of understory or blighted plant.
    Count the numbered pines together and the generic and named mushroom clusters together because
    each group can draw the same models. Prefer the least frequent compatible detail within three
    tiles on that level. Keep the piece when none occurs less often. Match every occupied offset,
    including both sides of a diagonal fissure. These small details can sit beside one another.
    The family choice still governs spacing. Leave treasure seals and settlement scenes as drawn.
    When the mirror needs a different piece for its terrain, vary that substitute on its transformed
    cells. Carry the source detail across unchanged ground when it fits.
  - **Mirrored zones** (ADR-117, ADR-425): the first zone of a mirror cycle is filled; its images get its pieces through the symmetry, turned
    to lie as the image, or a piece of the same shape made for the image's ground where the terrain differs (a start zone's terrain is its
    town's), one of its own kind first; the copy and the image's own fill are one fill, so landmarks stand in no more often than a fill lays
    them (ADR-560). An image's paths, objects and rivers are alike but not exact images (footprints are not mirrored), so a piece whose image is
    not all fillable lies as near it as it fits (any way round, up to 4 tiles off, on at least a third of its image; a large piece may be
    another large kind made for the ground), else its fillable image cells are covered with what fits; large pieces that lie nowhere are
    laid elsewhere in the image as large pieces, and the image is topped up to its own share. The paths choose by the first zone's frame
    too. So an image's share filled is the same and its landmarks and number of pieces close to its first zone's.
- **Treasure** (RMG-1, ADR-418): each band gives its count of piles, or its density × the zone's tiles / 500 (rounded), each worth a value
  drawn in the band. Water wheels favour banks of rivers other than lava. Ruins, taverns and markets favour
  roads or towns. If no such pocket fits, the normal placement search applies with the same guards and value.
  A pile is one to five objects that share its value exactly:
  - One pile in 3 (`TreasurePlacer.SiteOdds`) is one [map object](adventure-map.md#shared-object-rules) worth between half the value and the
    value, drawn by weight from `TreasureSites`: loot (Lean To 600 … Warrior's Tomb 4000), providers 1000–4000, buffs 500 (Stables 1000),
    power-ups 1500–3000 (Library 10000), Observatory 750, Factory 1500, Town Gate 3000 (once per map), Prison 5000, Hill Fort 7000, banks
    2500–4000 (Mansion 10000), abandoned mines 2500–3500 (gold 6000), Shrines 500 / 1500 / 2500. Most kinds once per zone, loot twice. Banks and abandoned mines fight for themselves; their guards (and a
    prison's hero) are rolled at game start. Deposits are placed like abandoned mines with an ordinary guard. Not placed: Windows and Eyes
    of the Magi. A site once per map stands only in a zone that is its own mirror image; one twice per map in a pair of mirrored zones, one
    each (the limit takes room for every zone of the mirror cycle).
  - From 5000, one in 5 of the rest is a **Pandora's Box** worth the value (ADR-100): gold, experience, creatures or (ADR-419) **spells**,
    one kind of four: spells of one level drawn among those where one to five spells at 1000 × the level make the value, as many different
    spells of it as the value buys, taught by the box's hero event (a hero without a spell book learns none). From 4000, one in 4 a **map
    marketplace** (ADR-067, TOWN-2; at most one a zone, guarded as 4000; unowned, no flag).
  - Then one in 6 a **map dwelling** (ADR-419) of a creature whose week's growth × fight value × 1.5 lies between half the value and the
    value (base creatures of the playable towns and neutrals; at most two of a tier a zone), worth that. Tiers 3–5 fight for themselves at
    game start (ADR-068); a tier 1 or 2 dwelling worth more than the zone's threshold gets its own creature as the guard on its mouth.
  - Then from 3000 one in 12 a **Seer's Hut** (ADR-419, EVT-5), at most one a zone, unguarded, worth the value. It asks for a minor artifact
    (no scroll), which the generator then places as a pile of its own, worth 4000 and guarded by it, in another zone (not a start zone while
    there are others; mirrored huts' zones are each other's images; only a zone whose mirror cycle fits the hut's, its length dividing the
    hut zone's, so a zone that is its own image sends to such zones only), else in the hut's zone; the reward is the value as gold or four fifths
    of it as experience. If no zone has room for the artifact, the hut asks for a hero level (the value / 1000, 5–15) instead.
  - Otherwise one roll of four (`TreasurePiles`): from 2000 two give a **hoard** (the best artifact the value reaches: Treasure 2000, Minor 4000, Major
    8000, Relic 15000, a Relic once per map and only in a zone that is its own mirror image; the rest in up to three resource piles), from
    2000 one a **spell scroll** (level by two thirds
    of the value at 1500 a level, up to 3; the rest in up to two resource piles), from 1500 one **two or three chests**; the others **two
    to five resource piles**. A share is never below 250 (a chest 500); a smaller rest goes with the artifact or scroll. Contents are fixed
    (resources at 1 gold, 100 lumber / ore, 200 rare; chests the share as gold, 500 less as experience).
  - **Pockets**: a pile's objects stand around its **mouth**, an open tile beside a free path (else one a spur joins to the paths), with
    no other entrance or passage beside it. Mouths keep 5 tiles apart in a zone whose bands add up to a density below 8, one less for
    every 4 more, down to 2 from 16. A pile worth more than its zone's threshold (weak 1200, average 800, strong 500) gets a guard on the
    mouth in Area mode of 40–60 % of the value × the zone's strength (weak 0.75, average 1, strong 1.5), half in start zones (RMG-2); in
    a zone with paths scenery then seals every other tile around the pile's entrances, so the pile is reached only past its guard. The seals
    take at most the zone's obstacle share of the ground still fillable when the pile comes; past that a guarded pile is left unsealed, its
    guard still guarding every entrance (all beside the mouth). A pocket whose objects and seals would split the open ground near it (within
    4 tiles) is not taken. An unguarded pile's mouth stays open; the filler never fills a mouth.
  - Mirrored zones (ADR-117) count their piles and spacing by the first zone's area, draw what their piles hold from the first zone's
    streams and order their mouths by a number drawn per tile of the first zone's frame, so their piles are alike even where the zones
    differ by a tile.
- **Signs** (ADR-419, `SignPlacer`): after the obelisks, one sign post a zone with paths, its entrance beside a path and none of its cells
  beside a pile's mouth or another entrance, with a line from a short table. Flavour only.
- **Map events**: the Seer's Huts' quests and the spell boxes' hero events go into the scenario's map events.
- **Map monster strength** (RMG-17, ADR-420, `MapMonsters`): weak, normal or strong multiplies the power of every guard the generator places
  (piles, mines, connections, neutral town garrisons) by 50 %, 100 % or 150 %, on top of each zone's strength; which piles are guarded stays
  the zone's. Saved with a generated game (`GenerationInfo.Monsters`, save format 8; older saves read as normal) and named in an editor
  map's description when not normal. Guards that are rolled at game start (banks, dwellings, abandoned mines) are not changed.
- **Guards** (`GuardPicker`): power = `count × Fight Value`, mapped to overlapping tier ranges (counts 6–60, 2–40, 1–25, 1–15, 1–10 for
  tiers 1–5); creatures from the playable towns and neutrals, never upgraded. **Zone strength** (`ZoneGuards`): mine guards weak 800 /
  average 2000 / strong 4500 (gold ×1.5, rare ×1.25); neutral town garrisons 1500 / 4000 / 9000 in two stacks.
- **Scenario** (RMG-5): `PlayerSetup(Slot, Name, IsHuman, TownType, Hero?, Team?, Tier1Dwelling?)` per player.
  - Factions are chosen before generation ("Random" drawn from the seed first), so each start zone is painted with its town's native terrains
    (RMG-7); an editor map without towns keeps the template's terrain.
  - Start towns: the default start plus the zone's `startBuildings` / `startDwellings`; without a tier-1 dwelling there, the player's pick
    (the new-game screen offers it to a human player with a picked town; computer: random). Start dwellings open with a week of creatures.
  - The picked hero (else one of the town's) stands at the first town with 2–3 stacks of tier-1 and tier-2 creatures, 1000–1500 power.
  - Neutral towns keep the default start; an untaken slot keeps its town, neutral, garrisoned by the zone's strength.
  - Each player's start zone (the template zone of its start town) is written into the map as its start zone (MP-4, ADR-197), for the
    simultaneous first week; an untaken slot's zone is nobody's. In a tournament it is the player's whole part.
  - Standard rules (a tournament template's: `rules.tournament` and one hero a player, whatever the caller asks); difficulty and fog from the new-game screen; named "template size×size #seed".
- **Fairness** (RMG-8, ADR-117, `MapFairness.Check`): every start town reaches every other, and every town, mine, treasure item, obelisk
  and sign is reachable from some start (at step costs, through gates, portals, guards, pickups, garrisons). In a tournament neither start town reaches
  the other or anything in the other's part, and a start has no rival to measure guard power to (0). Each start gets **mine distance** (nearest
  mine per resource, summed), **treasure value** (each item split between starts by 1 / distance²) and **guard power** (least on the way to
  the nearest rival). Teams are compared (a team sums its members), only among alike zones. A number more than **±15 %** off its group's
  average *and* beyond a slack (4 tiles, 1500 gold, 300 power) is a problem. No separate richness setting (RMG-12): bands and mine minimums
  decide.
  How each gap counts is the template's [fairness](#the-template-maptemplate-format-v14) rule; advisory notes go to `GeneratedMap.Advisories`.
- <a id="fairness-repairs"></a>**Repairs** (ADR-551, `FairnessRepairs`): an attempt whose only problems are enforced gaps, each at most 8 % of
  its group's average beyond the allowed band, is repaired and checked again (twice at most) before it is thrown away. A repair changes no
  tile and draws no random number: **treasure** (templates without symmetry): the unguarded resource piles and chests of a short team's
  start zones are worth more, a rich team's less, each by at most half, nearest its starts first, until the team is a quarter of the band
  inside it (the piles beside mines keep their day of output); **mines** (any template): two working mines of one zone, both or neither on
  the roads' list, trade places with their guards, the swap that most narrows the gaps first, two swaps at most; the piles beside a place
  become piles of the mine that took it (its resource, a day of its output); **guard way** (templates without symmetry): the monster guards on the team's
  least-guarded way grow or shrink by at most a quarter of their count, within their tier's counts. A mirrored template's zones keep the
  same content on every side, so there only the mines' swap runs: the zone keeps its mines at the same places in another order, and
  its objects stay alike to its images', not exact images, as the obstacle fill already has them. What was changed is in
  `GeneratedMap.Repairs`.
- **Problems** go to `GeneratedMap.Problems`, never thrown; a zone stops looking for room for a resource's mines, its piles or a band's
  treasure at the first that finds none (each mine left out is still a problem). `MapGenerator.GenerateBest` retries with up to 15 sub-seeds (ADR-424) and keeps the first
  clean map, else the one with the fewest problems, which the new-game screen shows with the map's advisory notes. The new-game screen
  shows a template's measures that are not enforced after its description ("Fairness: treasure advisory."); a map with advisory notes
  and no problem starts at once. The seed and its first sub-seed are generated side
  by side, then up to four at a time (ADR-537); the map kept is the one trying them one after another would keep.
- **Generator version** (`MapGenerator.Version`) is saved with the game record (`GenerationInfo`) and shown with the seed; another version
  warns that the seed may give another map.

## Relief
(ADR-181, ADR-182, ADR-478, ADR-483.) The last pass (`ReliefPainter`), once the passages and scenery have settled the terrain,
gives every tile corner its terrain's height ([the table and limits](presentation.md#art-direction)), blended over about 3 tiles where
terrains meet; rock rises as a cliff from the walkable ground at its foot and deep water's bed sinks away from the shore. A pond or lake
that became water is ringed by beaches, the bank sloping down to the waterline, or, one time in two on land at least 0.75 cell high (its
own stream, `coasts`), by cliffs where the ground runs level to the edge and drops into deep water.
The shared ridges and valleys, a slight dip along rivers and local noise together vary walkable ground
by at most ±0.25 cell widths (none on ice, the shoreline or under water). Sand adds rows of dunes of
±0.15 in a direction drawn per zone. Rock has crags of ±0.75. The generator then levels the ground
under each multi-tile object to its entrance's height. Roads and rivers follow the finished surface.

## Editor
**Generate** (the Generate panel, `EditorMapGenerator.Generate`, ADR-087) opens a new map (and undo history) like "New": a template (refused with errors), a size,
a seed, how many start slots get a player (default all; the rest neutral), the hero limit, the monster strength (weak, normal, strong)
and optionally a town per slot (else drawn; start zones are
painted native to it and keep that terrain if the town is changed later, RMG-7). Players are named by colour (Blue, Red, Yellow, Green,
Orange, Purple, Teal, Pink); start slots are human up to max humans, AI-only slots computer; template teams may be overridden (ADR-070).
The rest is the game's scenario assembly, so the map is playable as generated; its description records template, size, seed, attempt and
generator version, and the generator's problems, advisory notes and validator issues are shown. A hero may stand in its own town's entrance. The map is
made on a task while the designer goes on with the open map; the question over unsaved work comes when it is ready.

## Template editor
The map editor's **Template** tab (RMG-10, ADR-117, EDIT-3) is a HotA-like editor: a zone graph, a top row (the template's name, New,
Open, Shipped, Save, Save as, add zones, add a zone from a preset, size, seed, Generate), beside the graph (with its tools over it) the
Preview and Seeds tabs, an inspector for the template, a zone, several zones or a connection, and under them the validator's issues and the
template's undo history. The template's inspector has a row per fairness measure (Enforced, Advisory, Off; ADR-550) and a tick for the piles by mines (ADR-557). Core `TemplateEditorSession`: every change publishes `TemplateChanged` with the validator's issues and is one named
undo step (EDIT-2, ADR-268); dragging a zone (or a selection) is one step. Ctrl+Z and Ctrl+Y undo and redo on the Template tab, and a
click in the History list jumps.

**The graph** (ADR-270):
- each zone is a **card**: a header in its type's colour (a start zone in its player's, darker for an AI start) with its icon and id
  ("(U)" underground), then its type with owner and team and its size, the monster strength, the towns (own and neutral) and the mines
  (G, W for lumber, O, C, M, S with counts); zoomed far out, only the header;
- each connection is a line (wide: thick, gate and portal: dashed) with a **label**: its kind, its guard when a normal connection's is not
  monsters, the guard value, passages above one and a chance below 100;
- **Snap to grid** (on by default): dragged zones, new zones and aligned rows land on a grid of half a graph unit, drawn under the cards;
  pasted zones move by whole grid steps; a drag starts a few pixels from the press, so a click moves nothing;
- **Align in a row / column** puts the selected zones (two or more) at their mean height or x; **Spread across / down** spaces three or
  more evenly between the outer two; **Arrange** places every zone on rings around the best connected one.

**Selection and copy** (ADR-271): a click selects a zone or a connection; Ctrl or Shift + click adds or drops a zone; a drag on empty
ground draws a marquee (with Ctrl or Shift it adds); dragging a selected zone moves the whole selection. A middle drag, or a right drag
on empty ground, pans. On the Template tab the Edit menu's Select all, Deselect, Cut, Copy, Paste, Duplicate and Delete (Ctrl+A,
Escape, Ctrl+X, C, V, D, Delete) work on the graph: copied zones take the connections between them; Paste puts them under the pointer and
Duplicate beside the originals, each zone with a new id (its name's stem and the next free number), a start zone with the lowest free
player slot (refused when too few are free), a mirror kept only inside the copy. The clipboard stays while another template is opened.

**The inspector** (ADR-273) edits every field of the file. The template: name, description, players, humans, teams, tournament (ADR-366:
ticked, the hero limit is 1 and its row goes), hero limit, underground, symmetry, connection guard, sizes, roads (on, type, the mines and gates they reach) and week events (on, the weeks before
the first, the weekly and monthly factions, the playable towns when left alone). A zone: type, slot, team, towns, size, level, monsters,
mine guards, obstacles, mirror, mines, resource piles, obelisks, three treasure bands (values, Count or Density, piles), and pickers for its terrains (the passable ones)
and neutral town types (the playable towns), where none ticked means any; a start zone also its start buildings besides the default
start (each at a level) and its start dwellings by tier. A connection: kind, guard value, passages, chance, guard and Keymaster colour.

**Zone presets** (ADR-273): + Preset adds a zone with a preset's settings; a zone's **Apply preset** gives it a preset's settings while
its id, player slot, team, mirror, level and graph place stay (a zone made a start zone takes the lowest free slot; refused when none is
free); **Save as preset…** keeps the zone's settings under a name of the user's, and Delete preset forgets one. The game ships Rich
treasure, Mine junction and Guarded start; the user's are files in `user://template-presets/` (`*.ewzone.json`), listed after them.

**Mirrors** (ADR-272): in a template with a symmetry, **Mirror** (over the graph, and in the zone inspector as Make mirror image) adds the
images of the selected zones (none of them mirrored yet): one across an axis or by a half turn, three by a quarter turn, each alike but for
its id, player slot (with no team) and graph place (mirrored around the middle of the other zones, moved down while it would cover a card), the zones
naming each other in a cycle. Each connection of a mirrored zone gets its images (to the other zone's image, or to that zone itself when
it is its own image). A dotted line joins a zone to its mirror. While zones form a closed cycle they stay **in sync**: a field changed on
one (type, size, level, towns, mines, treasure, monsters, terrains, start buildings, …) changes on its images in the same step, while the
player slot, team, mirror and graph place stay each zone's own; connecting two zones, changing a connection or removing it does the same to
the connection's images. **Break mirror** unlinks a cycle, so its zones are edited apart.

**Preview** (ADR-274): Generate makes the map off the main thread, every start slot a player and towns drawn from the seed
(`TemplateBatch.Generate`), and shows it in the Preview tab from above: the tiles as the minimap colours them, the borders between the
generator's zones dark and each zone's id over it (`ZonePicture`), a level picker for a template with underground. The template stays
open and editable; a newer Generate replaces one still running, and the preview says when the template changed since. **Open in map
editor** opens the map as a new map like the Generate panel's; opened again, the same seed is generated afresh, off the main thread.

**Generate many** (ADR-274), in the Seeds tab: the template at the top row's size for N seeds (20 by default, at most 200) from the top
row's seed up, off the main thread at most half the processors at once, cancellable (`TemplateBatch.RunAsync`). Each map is checked as
`sim maps` checks one, without the AI's play: the generator's problems, the same map twice from the seed, every player able to reach every
rival start town, the map validator's errors; and the fairness measures of its starts (mine distance, treasure, guard power), each as how
far apart the starts are (the largest less the smallest, in percent of their mean; "off" for a measure the template turns off). The
gallery shows a thumbnail per seed, in seed order as they come in, with its verdict ("ok, 1 advisory" in the warning colour for a map kept
with advisory notes, "ok, repaired" for one the repairs mended), attempt and the three imbalances (the failures, advisory notes and
repairs in its tooltip); a click puts the seed in the top row and regenerates the preview from the batch's template. Over the gallery: how many passed, were
repaired and carry advisory notes, the template's measures that are not enforced, and the smallest, mean and largest of the attempts and
of each imbalance over the maps.

Each map's **density** is measured too (`MapDensity`), per zone: its tiles; the fillable ground (open ground no other object, guard or
road takes, and on a generated map no free path, town's clearing, passage or river, as the obstacle fill counts it) in percent of them; the share of that ground under scenery; the scenery pieces; the objects other than scenery, guards and
obelisks, the obelisks and the guards, with objects and guards per 100 tiles; and the mean walk from an open tile to the nearest object.
An object counts in the zone of its visit tile. A table between the numbers and the gallery shows each zone, with its obstacle setting,
and the whole map, as means over the maps (the smallest and largest in each cell's tooltip). Each card adds the map's scenery share and
its objects and guards per 100 tiles. `sim density` prints the same per template.

<a id="density-target"></a>**Density target** (ADR-422, `DensityTarget`): each zone's means over the maps are held to it, by its type, obstacles and monsters:

| Measure | Sparse | Normal | Dense | Zones |
|---|---|---|---|---|
| Fillable ground under scenery | 25–35 % | 45–60 % | 65–80 % | every zone with obstacles |
| Objects per 100 tiles | 2–4 | 3–5 | 3–5 | start |
| | 3–5 | 4–7 | 4–7 | treasure |
| Guards per 100 tiles | 1–2 | 1–2.5 | 1–2.5 | treasure with monsters |
| Mean walk to the nearest object | ≤ 6 | ≤ 4 | ≤ 4 | start and treasure |

A junction is held to its scenery only. The Seeds tab draws a mean off its target in the warning colour (each measured cell's tooltip
names the target) and lists the misses over the gallery; `sim density` lists them under each table and fails on a shipped template's;
`sim maps` checks each shipped template over 20 maps at its middle size (`--density N`; 0 skips) and fails one off the target. A user
template may leave it.

**Files** (ADR-269), as for maps: Open and Save as with the file dialog (the user's templates folder first), Save, recent templates
(Templates menu), an asterisk over unsaved work ("Template*" on the tab), the question before unsaved work is left, an autosave every
few minutes while there is unsaved work, and after a session that did not close the offer to restore it (at start, or when the
Template tab first shows if the map asked something). A shipped template opens read-only and Save keeps a copy. On the Template tab, File > Open, Save and Save as act on the template.

## Scope
- **In 1.0**: mirrored generation; saving generated maps as map files as well as reproducing them from the seed.
- **Not in 1.0**: water zones / islands, boats (ADR-051), importing HotA templates.
- Open ❓: how army speed and native terrain feed into treasure and guard values.
