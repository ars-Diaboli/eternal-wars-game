# Adventure map scenery gaps and faction architecture

**Historical survey.** The rankings below describe five maps before the scenery expansion.
Use the [16-map review](scenery-composition/README.md) and [terrain additions](terrain-variety/README.md)
for subsequent coverage. Regional architecture applies to ore mines and sawmills (ADR-751).
The [tavern and market](../technical/asset-pipeline.md#roadside-services-and-town-exteriors)
each have one shared design (ADR-804). The original faction proposals remain here for reference.

21 December 2026 · Design proposal · [Terrain counts](adventure-map-content-gaps-2026-12-21/terrain.csv) · [Shipped maps](adventure-map-content-gaps-2026-12-21/maps.csv) · [Generated maps](adventure-map-content-gaps-2026-12-21/generated.csv) · [Site counts](adventure-map-content-gaps-2026-12-21/sites.csv)

The four hand-made maps besides Proving Grounds were reworked on 25 December 2026 ([layouts](asset-reuse-production.md#ember-march)). Counts, pictures and
proposals here describe them as they were on 21 December.

**Start with the paired ore mines on Ember March and the repeated one-cell obstacles on Ice.** The mines test whether a player can recognise who built a place from the road. Ice tests whether we can vary a landscape without changing a single blocked cell. For the next terrain pass, take Shallow Water and Lava together with their banks and margins.

Of the nineteen walkable terrain types, only seven appeared on the five shipped maps. Grass alone covered **2,316 of 3,716 walkable-terrain cells**. The quickest visible gain on those maps is to give existing roads, work sites and cliffs a more convincing setting. Spending the entire art budget on the rarest biomes would miss every shipped scenario.

For current map authoring, see [farm plots and eight faction hamlets](asset-reuse-production.md#cultivated-land-and-regional-hamlets),
[forest idols, castle ruins and paired landforms](asset-reuse-production.md#forest-idols-fallen-castles-and-landforms),
[industrial districts and terrain edges](asset-reuse-production.md#industrial-districts-and-terrain-edges),
[roads, working caves and forest edges](asset-reuse-production.md#roads-working-caves-and-forest-edges)
and [desert, cursed and northern scenery](asset-reuse-production.md#desert-cursed-and-northern-landscapes).
The dated counts below exclude these 220 scenery pieces and 32 industrial variants.

## Ranked work

Priority reflects exposure in play, how often a shape repeats, how readily players see it at travel zoom and what can be reused. The proposed work would need an art review before adoption.

| Rank | Gap | Evidence | First deliverable |
|---:|---|---|---|
| 1 | Town identity ends abruptly at the mine yard | 14 active mines on shipped maps and 52 on each generated map. No shipped market, tavern or hamlet | A shared ore mine with Haven and Inferno entrances, then a damaged version of each. Compare both on Ember March |
| 2 | Ice repeats a few small silhouettes | Seven rows. Milky Quartz is **3,424 of 6,008** scenery placements across four ice-bearing maps | Test same-shape substitutions and two low, broad ice forms before adding another tall ridge |
| 3 | Fields, roads and cliff edges lack evidence of use | Only 75 explicit scenery objects across five maps. Two Towns has nine and Proving Grounds has none | A field bank, drainage outlet and broken cliff-foot apron, fitted to existing edges. Start with Two Towns and Frostfang Pass |
| 4 | Shallow Water can read as continuous forest | Curtain Willow leads three of four samples. Only one eligible large row, a fisher’s stilt hut | Two low one-cell banks and a larger eroded island. Keep channels and shore access visible |
| 5 | Lava repeats rocks and skeletons at small sizes | In three maps the leading row accounts for 29–33% of placements. Ember March has 372 Lava cells | Fractured crust, clinker and partly buried remains around existing volcanic features |
| 6 | Working settlements lack local construction details | 32–48 hamlet pieces per generated map. The existing mills, cottages and fishing equipment give a starting point | Adapt a workshop, a utility shed and a waterside work area using the mine kit’s supports and roofing |
| 7 | Cave, rock and forest regions repeat filler | Small rock leads on all six Rocky Ground maps and five of six Subterranean maps. Forest Floor covers 85,395 cells | Vary rock profiles by bedding, pair dripstone with deposits and break up woodland edges with root plates |
| 8 | Specialist terrain has little variety in automatic placement | Coal Mine has one kind. Stone Circles has five. Neither appears in these eleven maps | Try existing named models on dedicated test patches before commissioning industrial ruins or more standing stones |

## Where the library is thin

The [base catalog](../../src/Core/data/scenery.csv) has **418 rows**. A row is a placeable definition with a footprint and terrain list. The [534 named variants](../../src/Core/data/scenery-variants.csv) share those footprints. The [612 model records](../../src/Core/data/scenery-models.csv) include items such as trees and ground clutter used to dress an object. These counts overlap.

The table is sorted by row count. **Small** means one occupied cell and **large** means at least six. **Matched** counts named variants where the variant and its base row both explicitly allow this terrain, out of all named variants tagged for it. The final column counts actual scenery objects on the six generated maps combined. A zero there means the terrain was absent from that sample.

| Walkable terrain | Rows | Kinds | Small | Large | Matched | Shipped tiles | Generated objects |
|---|---:|---:|---:|---:|---:|---:|---:|
| Ice | 7 | 4 | 3 | 2 | 5/73 | 0 | 6,008 |
| Coal Mine | 9 | 1 | 9 | 0 | 0/72 | 0 | 0 |
| Stone Circles | 14 | 5 | 8 | 2 | 0/70 | 0 | 0 |
| Lava | 30 | 11 | 11 | 11 | 35/76 | 372 | 7,655 |
| Beach | 48 | 13 | 34 | 6 | 7/48 | 0 | 0 |
| Shallow Water | 48 | 6 | 20 | 1 | 0/46 | 0 | 4,175 |
| Subterranean | 50 | 14 | 20 | 8 | 44/74 | 0 | 8,652 |
| Tundra | 59 | 10 | 23 | 6 | 0/45 | 0 | 0 |
| Snow | 74 | 20 | 26 | 13 | 39/73 | 304 | 8,781 |
| Grass | 86 | 18 | 35 | 21 | 23/48 | 2,316 | 6,588 |
| Forest Floor | 90 | 17 | 54 | 11 | 8/48 | 0 | 12,626 |
| Dirt | 95 | 17 | 43 | 18 | 29/48 | 337 | 4,522 |
| Rocky Ground | 96 | 17 | 38 | 15 | 36/52 | 0 | 10,596 |
| Sand | 113 | 22 | 62 | 12 | 27/48 | 0 | 3,722 |
| Swamp | 120 | 21 | 62 | 12 | 13/46 | 0 | 5,549 |
| Highlands | 122 | 20 | 42 | 26 | 38/51 | 18 | 1,512 |
| Cursed Lands | 126 | 20 | 76 | 10 | 13/46 | 0 | 5,712 |
| Rough | 136 | 23 | 70 | 21 | 40/51 | 49 | 3,260 |
| Wasteland | 182 | 24 | 101 | 14 | 33/46 | 320 | 6,988 |

Water and Rock are impassable terrain. Their zero rows belong to a different question about open water and cliff rendering. Rocky Ground is walkable. The [terrain definitions](../../src/Core/EternalWars.Core.Domain/Map/TerrainType.cs) also distinguish frost-sorted Stone Circles from built monuments and Coal Mine ground from a working resource site.

### Why adding models alone can miss the gap

- **An artist can place more than the generator usually sees.** For example, *Floes at anchor* is tagged for Ice, but its four-cell base, `scenery.rock.large`, excludes Ice. *Pithead gallows* is tagged for Coal Mine, but its six-cell base, `scenery.ruins.medium`, excludes Coal Mine. A named placement can pin either model. [Automatic art selection](../../src/Core/EternalWars.Core.Domain/Objects/SceneryVariants.cs) can also fall back to a terrain family or the wider set. A zero in Matched does not imply missing files or an unusable editor choice.
- **Shape limits the draws.** The [normal placement pass](../../src/Core/EternalWars.Core.Generation/SceneryPlacer.cs) weights a kind and takes a largest fitting piece within it. Named variants get no extra draw. Shallow Water has 20 small rows but only Curtain Willow and Fern Cairn are one-cell backwater pieces. A six-cell fishing scene cannot break up a repeated single-cell canopy.
- **Mirrored regions have a second source of repetition.** [ObstacleFiller](../../src/Core/EternalWars.Core.Generation/ObstacleFiller.cs) tries the original piece, then substitutes of the same kind, then other allowed kinds. For exact fits the first qualifying definition wins in ID order. Milky Quartz, Curtain Willow and Small Bones are the first one-cell candidates by ID for Ice, Shallow Water and Lava respectively, before kind and neighbourhood constraints. This is a plausible contributor. The saved maps do not record which pass placed each instance.

**First experiment.** Count ordinary placements, mirrored substitutions and fallbacks separately. Compare the current result with a stable choice among equally suitable substitutes of the same shape, retaining the current kind preference, caps, terrain checks and occupied cells. Test an art-only alternative on the same saved maps. Keep named editor choices intact. Avoid changing a general base terrain list just to let in one attractive ruin. A curated stamp or a terrain-specific appearance on an appropriate footprint is safer.

| Ice, dense seed 3 | Shallow Water, dense seed 1 |
|---|---|
| ![Ice beside a road with repeated spires and small pale clusters](adventure-map-content-gaps-2026-12-21/Ice.webp) | ![Dense green canopies above a shallow channel beside a cliff](adventure-map-content-gaps-2026-12-21/Shallows.webp) |
| The large ridges already give height. Break the smaller repeated clusters with fractured horizontal ledges and snow-packed rubble. | Tall crowns obscure the waterline. Alternate exposed mud, collapsed bank faces and low reed shelves so open water connects visually. |

The share of Milky Quartz ranges from **41% to 68%** on Ice. Curtain Willow accounts for 408 of 1,006 and 490 of 1,489 shallow placements on seed 1. Dense seed 2 instead has 500 Sea Cobbles and 481 Barnacle Reefs among 1,581 placements. A blanket reduction in willow weight would miss this case. On standard seed 1, 1,039 small Lava rocks resolve to just two named choices. See the [three most frequent definitions per terrain and map](adventure-map-content-gaps-2026-12-21/forms.csv).

## Faction architecture beyond town walls

Towns already have distinctive silhouettes. [RegionalArchitecture](../../src/Core/EternalWars.Core.Domain/Presentation/RegionalArchitecture.cs) gives markets and taverns the style of the nearest known or remembered eligible gate within 12 cells on the same level, then uses a terrain fallback. Dwellings show the recruits’ origin, including the special Conflux and Dragon Utopia lodges. The [regional materials and yards](../design/presentation.md#adventure-map-readability) already add climate, work props, tracks and local motion.

**Extend construction style first to mines, then to hamlet outbuildings.** At travel distance a roof profile or support should identify the builder. The machine and product tell the player what the site does. The flag identifies who controls it. Ground conditions determine the wear. A Haven-built mine on Lava can have a slate hood covered in ash even after another player takes it.

### Eight versions of the same working district

Use the [faction key paintings](../content/faction-art.md) for proportion and finish. The first two columns of design choices below should remain distinguishable in greyscale. Keep decorative motifs smaller than the resource and the player banner.

| Faction | Ore entrance and supports | Hamlet and roadside extension | Close detail tied to use |
|---|---|---|---|
| **Haven** | A broad round arch of dressed grey stone, short slate gable and oak knee braces | A terracotta-roofed smithy and stone-lined culvert under a field bank | Pale replacement blocks at cart height, a dark drip line beneath the eaves |
| **Inferno** | A stepped black masonry throat under a low bronze lintel with two swept vent cowls | A squat foundry lean-to and a slag trough with a crusted overflow lip | Heat-scaled metal and soot above vents. Keep orange light confined to a working fire |
| **Academy** | Paired pale piers carrying a shallow ribbed copper hood and a compact bronze pulley casing | A roofed survey bench and a small barrel-vaulted snow shed | Green runoff streaks beneath copper joints, packed snow in the lee where climate permits |
| **Stronghold** | Splayed raw logs lashed around a heavy crossbeam, with a low, taut hide awning | A pole-frame repair shelter and a rough brush windbreak weighted with stone | A patched corner, scuffed wood and dust buried against the windbreak |
| **Sylvan** | Forked timber braces support a curved split-shingle hood that hugs the rock | A raised bark-roofed workshop, curved drying racks and coppiced stools | Fresh pale cut ends against weathered outer bark, longer moss growth on the sheltered side |
| **Bestiary** | Reused half-sunk column bases, wet piles and a lifted thatched hood edged in overlapping shell | A repair platform with woven screens and a V-shaped fish weir in blocked shallows | A continuous algae line across posts, replaced deck planks and darker wet lashings |
| **Dungeon** | Narrow pointed ribs cut into dark stone, with an offset iron suspension bracket | A cantilevered sorting gallery and a pierced rock retaining wall | Chisel scars, iron abrasion and one recessed violet inset, kept distinct from collectible crystals |
| **Necropolis** | A heavy rectangular tomb lintel between tapering stone uprights with a low iron grille above | A sunken slate workhouse and a broken coping wall with iron ties | Settled slabs, rust bleeding from clamps and lime deposits. Reserve cyan for existing magical cues |

Start with **Haven and Inferno** on opposing sides of Ember March. Try **Academy and Stronghold** next to test snow loading against open, dusty construction. **Sylvan and Bestiary** test two distinct ways to build with wood. Finish with **Dungeon and Necropolis** side by side to check that the pointed and squared stone profiles stay distinct in shadow. Keep a plain version for unknown styles. Leave the two special lodge identities with their current recruits.

### A bounded first build

1. **Keep the mine recognisable.** Reuse the [mine workshop](../../tools/mine-models.py) rock cut, exposed ore, rails, rolling cart, lamp, flag clearance and ground contact. Exchange the visible entrance surround and overhead cover. Give a collapsed version the same construction details, broken rails and still machinery. Natural deposits remain geological.
2. **Use known information.** For a pilot, apply the current civic rule to eligible known sites. Preserve pinned authored appearances. Discovering a gate can refine a district, while a capture only changes ownership cues. Test two viewers, remembered gates, re-entry and a mine reopening under fog. No hidden works, smoke or new owner should leak across fog.
3. **Reuse parts at authoring time.** Assemble static trim with the building, reuse timber, rock and roofing surfaces across texture tiers, and keep moving equipment separate. Check the same pieces on a utility shed before making eight full sets. Carry the chosen profile through shadow and lower geometry levels.
4. **Review the pair before expanding.** Compare plain, Haven and Inferno on identical ground, then in their actual districts. A viewer should identify ore and active versus ruined state first, and still distinguish the builders with flags hidden. Extend successful parts to the sawmill and gold winch, then cottages and fishing platforms.

## What would make the scenery more convincing

The game already has grass, reeds, regional scatter, wet stone, tracks, crops, hanging laundry, working mills, chimney smoke and weather. The useful missing detail is often **where one material or activity changes another**. A ditch needs an outlet. A tree torn out of a bank should leave torn roots and exposed soil. The following are proposed objects or arrangements to test with existing art first.

| Setting | Object or assembly to try | Placement and visual purpose |
|---|---|---|
| Grass, Dirt, Highlands | Low field lynchet with a cut section, furrow ends, culvert headwall and a silt fan | End cultivated rows against a raised bank. Put the outlet downhill of an actual crossing. Keep the centre of open fields quiet |
| Ice, Snow | Raft of tilted ice plates, compacted brash wedge and a wind-scoured rock foot | Fit the first two to one-cell blockers. Use a dark undercut for thickness. Lay larger pressure ridges in related directions and collect snow on the sheltered side |
| Shallow Water, Swamp, Beach | Slumped bank with exposed root fan, notched sedge island, woven fish-weir wings and a roller slipway | Match the wet line to the water surface. Aim the slipway at a beached boat. Separate intact gear from the existing flood debris, wrecks and traps. Never span a navigable opening |
| Lava | Buckled clinker plate, a collapsed lava-tube roof filled with rubble and an ash-buried rib fragment | Place low broken forms around existing basalt, cooled tongues and fissures. Keep the collapse visibly closed and the red heat local |
| Subterranean, Rocky Ground | Shallow calcite basins stepping down from a drip wall, snapped bedding slabs and a scree toe | Align slabs with the parent face. Add a mineral line in the basin and smaller fragments downslope. Leave dry caves dry |
| Forest Floor, Tundra, Stone Circles | Paired root plate and hollow, snapped trunk with regrowth, low lobes of creeping turf and exposed gravel | Put windthrow on a forest edge. Follow contours on cold slopes and keep the patterned soil visible between dwarf shrubs |
| Coal Mine | Timber-lined settling pit, a graded spoil chute and a drainage stain | Pair with existing Pithead gallows, Buried rails or Flooded pit. Keep decorative ruins closed and unflagged so they cannot be mistaken for a capturable mine |
| Sand, Rough, Wasteland | Undercut dry wash, sorted gravel fan and a half-buried retaining course | Lead runoff out of a gully, shelter scrub behind stones and let drifting sand bury the downwind edge |
| Cursed Lands | Sunken foundation steps, tilted paving buckled by roots and a choked roadside drain | Trace the edge of a vanished building without suggesting an entrance, quest site or secondary road |

Use low relief or material variation for passable traces. Keep upright barriers on already occupied ground or introduce them explicitly as blockers in a separate map pass. Use one strong silhouette with a few related details and leave clear space around it. A pile of shiny ore, a glowing opening or a bridge-like plank carries a gameplay promise.

## Shipped map review

These are game views of 21 December. The proposals have not been rendered. The [asset reuse plan](asset-reuse-plan.md) covers a separate pass using existing inventory. For testing new construction styles, Ember March supplies the clearest comparison.

| Ember March, Haven side | Ember March, Inferno side |
|---|---|
| ![Haven gate and work sites between pasture and ridge](adventure-map-content-gaps-2026-12-21/EmberMarch0.webp) | ![Inferno gate and work sites along an ash road](adventure-map-content-gaps-2026-12-21/EmberMarch1.webp) |

**Ember March** has 34 scenery placements and ten active mines. Use the ore visit cells at **(10, 13)** and **(24, 12)** on level zero. Continue the slate and timber of the west into the yard. Let the eastern works use furnace masonry, a slag edge and soot. Keep the pass and both approaches readable.

| Two Towns | Frostfang Pass |
|---|---|
| ![Three distinct towns on an open grass plain beside the long road](adventure-map-content-gaps-2026-12-21/TwoTowns0.webp) | ![Snow and arid ground divided by a long cliff with a green rim](adventure-map-content-gaps-2026-12-21/FrostfangPass0.webp) |

**Two Towns** has 678 Grass cells and 26 Dirt cells. Its nine scenery objects occupy 29 cells. Give the long road a field boundary near Haven, a worn industrial shoulder near Inferno, and a stretch of subsiding stonework on the approach to Necropolis. Leave a stretch of open pasture between the districts.

**Frostfang Pass** has six scenery objects on each side, covering ten Snow and ten Wasteland cells. The continuous green cliff rim competes with the climate contrast. Test a frosted upper lip, a snow apron on the cold face and a dry talus fan below the exposed face. Use shelter around the eight dwellings to vary the sides without narrowing the opening.

| Four Banners at overview | Proving Grounds |
|---|---|
| ![Four open starting districts separated by a long central ridge](adventure-map-content-gaps-2026-12-21/FourBanners1.webp) | ![Two clear training areas around the central rock divider](adventure-map-content-gaps-2026-12-21/ProvingGrounds0.webp) |

**Four Banners** has 20 scenery objects. Break the uniform ridge into exposed buttresses, shallow recesses and fallen material within the cliff boundary. Give each approach a recognisable detail at the same scale. Take the architectural style from the resolved town. Preserve equivalent sight lines, rewards and routes.

**Proving Grounds** has 27 objects and zero explicit scenery. Preserve the open training lanes. Try paired scuffed turning areas, replaceable timber striking faces and a low equipment rack inside each existing yard. Keep the equipment visually separate from pickups.

## How to judge the first pass

- Compare matched frames at 7, 15 and 28 m, including greyscale silhouettes. At 15 m, check entrances, resource identity and passability before close detail. Pan across the LOD thresholds. Look for roofs popping, false openings and details disappearing into the ground.
- Compare each terrain’s leading definition and visible model share, adjacent repeats and unbroken runs of canopy at the same blocked-cell count. Separate results by seed and level. A new texture alone does little for a repeated outline.
- Keep visit cells, blocked cells, routes, first-turn reach, guard access and visible rewards unchanged for cosmetic trials. Verify fog memory, mirror orientations and editor placement, undo and redo. Evaluate any new blocking stamp separately.
- Before modelling, set fitted size and triangle limits using the [geometry budgets](../technical/geometry.md#authoring-limits). Check the geometry audit, 1024 / 512 / 256 texture sampling, draw count, foliage overdraw, shadow cost and memory on the same scenes. Track [editor frame rates](../technical/performance.md#editor-timing) separately during rollout.

## Evidence and limits

- **Catalog and terrain.** Snapshot taken against the local workspace at `e29d347a`. Count explicit terrain membership per row, distinct kinds via `SceneryTable.KindOf` and variant compatibility via the variant’s source row. A row can cover many terrains. The model-role columns in [terrain.csv](adventure-map-content-gaps-2026-12-21/terrain.csv) exclude procedural [local scatter](../../src/Core/EternalWars.Core.Domain/Map/LocalScatter.cs). A tile can still show surface detail when those columns are zero.
- **Shipped maps.** Enumerate [SampleMaps.All](../../src/Core/EternalWars.Core.Domain/Scenarios/SampleMaps.cs) with default catalogs. Of 4,142 cells, 412 are Rock and 14 Water. Count scenery cells by the terrain of each distinct occupied cell. Assign each scenery object to the most frequent terrain under its oriented footprint, taking the first on a tie. Count other map objects by visit cell when present and origin otherwise. Heroes, generated dressing, ambient effects and projected canopy area are outside these counts.
- **Generated maps.** Use the [performance harness](../../tools/perf-game.ps1) Eight Kingdoms template (`ffa-8`) at 256 × 256 standard and 192 × 192 dense, two levels, seeds 1–3. Seed 1 came from the local performance fixtures. Seeds 2 and 3 were generated for this audit. All comparisons use the loaded map state. The exported IDs reflect `SceneryVariants.Select` or the base ID if no variant resolves. They do not measure every mesh, material or yard detail. The six cases share one template, and size changes with density. These cases show repeat risks. They cannot establish global frequencies or isolate the effect of density.
- **Views.** Godot 4.8 Game, High on RX 7900 XT, map revealed, interface hidden, day 4 lighting. Rendered at 2560 × 1440 and reduced to 1024 × 576 for this paper. All embedded views use 15 m except Four Banners at 28 m. The generated examples show surface locations (176, 99) and (90, 172). They are selected examples of repetition. No performance benchmark or new asset intake was part of this review.
