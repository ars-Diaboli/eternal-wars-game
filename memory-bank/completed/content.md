# Content delivery history

- [x] Fly in the Nature spell book, AI travel and continuous flight with forward-only landings (ADR-766, ADR-767, ADR-768, ADR-769).

## Phase 5: Content and polish

- [x] Apply [all eighteen approved Haven portraits](../../docs/content/art/creature-portrait-review-2026-12-28-haven.csv) and update their adventure guards and both paint sizes (ADR-805, ADR-806).
- [x] Rework the [carts, fishing gear, log jam and stilt house](../../docs/papers/asset-reuse-production.md#carts-and-fishing-settlements) (ADR-554, ADR-752).
- [x] Rework [roots, split trunks, fungi and drying flax](../../docs/papers/asset-reuse-production.md#organic-surface-brief)
  and share their organic textures with [54 desert, cursed and northern scenery pieces](../../docs/papers/asset-reuse-production.md#desert-cursed-and-northern-landscapes) (ADR-554, ADR-752).

- [x] Rework [ice and snow, workshops, industrial districts, forest idols and ruins](../../docs/papers/asset-reuse-production.md#winter-industry-and-ruins)
  while preserving mine approaches and equipment motion (ADR-554, ADR-752).

- [x] Rework [fields, shores, volcanic ground, landforms and faction hamlets](../../docs/papers/asset-reuse-production.md#natural-forms-and-weathering)
  and [roadside, cave and woodland scenery](../../docs/papers/asset-reuse-production.md#roads-working-caves-and-forest-edges)
  for natural silhouettes, weathered materials and ground contact (ADR-554, ADR-752).

- [x] [Roadside agriculture, mining and cave scenery, and forest ecosystems](../../docs/papers/asset-reuse-production.md#roads-working-caves-and-forest-edges)
  for authored maps and editor scatter (ADR-554, ADR-752).

- [x] [Regional mines, sawmills, workshops and winter, wetland and volcanic scenery](../../docs/papers/asset-reuse-production.md#industrial-districts-and-terrain-edges)
  for all eight playable factions and authored landscapes (ADR-751, ADR-561).

- [x] [Forest idols, fallen castles and terrain pairs](../../docs/papers/asset-reuse-production.md#forest-idols-fallen-castles-and-landforms)
  for authored maps and [cliff profiles](../../docs/design/presentation/art-direction.md) (ADR-554, ADR-561, ADR-622).

- [x] [Eleven farm pieces and eight faction hamlets](../../docs/papers/asset-reuse-production.md#cultivated-land-and-regional-hamlets)
  for authored maps (ADR-554, ADR-555, ADR-560).

- [x] The War Council and Necropolis loading screens, configurable screen transitions and hot-seat model preparation (ADR-642).
- [x] Measure the geometry catalog, imported LODs and representative scenes. Enforce size-based intake limits (ADR-643).
- [x] Set reference resolutions for model generation and recalibrate the [geometry inventory](../../docs/papers/geometry-2026-12-19.md) by gameplay role (ADR-644).
- [x] Record proposed [LOD and visual quality targets](../../docs/technical/geometry.md#lod-targets-for-future-models) for future generation briefs (ADR-647).
- [x] Record the common visual reference, relative detail budget and [optimization priorities](../../docs/technical/geometry.md#optimization-priorities) for model briefs (ADR-648).
- [x] [Review geometry targets](../../docs/papers/geometry-targets-2026-12-19.md) and plan optimization by priority (ADR-649).
- [x] Freeze the [nature and scenery pilot baseline](../../docs/papers/geometry-grove-2026-12-19.md) and verify repeated submissions and timing spread (ADR-650).
- [x] Implement [screen-space LOD for the pilot meshes](../../docs/papers/geometry-lod-2026-12-19.md) and check matched silhouettes and submissions (ADR-651).
- [x] [Compare spatial groups](../../docs/papers/geometry-regions-2026-12-19.md) with and without adaptive LOD, evaluate the first checkpoint and skip freed scenery slots (ADR-656).
- [x] Apply [LOD hysteresis](../../docs/papers/geometry-hysteresis-2026-12-19.md) to the pilot batches and check both projections, zoom reversals and render sizes (ADR-658).
- [x] [Reduce and rebake the large boulder](../../docs/papers/geometry-rock-2026-12-19.md) and check the full and light finishes (ADR-664).
- [x] [Compare shadow LOD](../../docs/papers/geometry-rock-2026-12-19.md#shadow-casting) with ordinary casting in the grove (ADR-664).
- [x] [Scale decorative density](../../docs/papers/geometry-cover-2026-12-19.md) and check pan, zoom reversals and both projections (ADR-665).
- [x] [Measure canopy overdraw](../../docs/papers/geometry-cover-2026-12-19.md#spruce-bowl) and test tighter Spruce Bowl cards (ADR-665).
- [x] [Measure packed meshes and optimize opaque LOD index order](../../docs/papers/geometry-order-2026-12-19.md) for the pilot (ADR-668).
- [x] [Compare combined pilot frames and GPU times](../../docs/papers/geometry-rollout-2026-12-19.md) and gate expansion (ADR-649).
- [x] [Protect projected outlines](../../docs/papers/geometry-outlines-2026-12-20.md) and clear the 30% triangle target in the fixed views (ADR-682).
- [x] [Evaluate the performance checks](../../docs/papers/geometry-performance-2026-12-20.md) on both local GPUs (ADR-649).
- [x] [Cull off-screen scenery and split close tree draws](../../docs/technical/geometry.md#spatial-groups) while keeping visible cast shadows (ADR-703).
- [x] [Simplify trunk and branch shadows](../../docs/technical/geometry.md#tree-shadows) at travel and overview zoom while retaining leaf detail (ADR-706).
- [x] [Split tree shadows at the last cascade boundary](../../docs/technical/geometry.md#tree-shadows) when enough trees can skip the nearer cascade (ADR-709).
- [x] [Simplify subpixel leaf bends in tree shadows](../../docs/technical/geometry.md#tree-shadows) while keeping full detail at close zoom and in cinematic views (ADR-711).
- [x] [Choose tree shadow batches by triangle cost and fit tighter wind bounds](../../docs/technical/geometry.md#tree-shadows) (ADR-715).
- [x] [Use tree depth shaders, share cloud shadows and cull against known ground](../../docs/technical/geometry.md#shadow-shaders-and-clouds). Verify a separate static depth cache prototype (ADR-716).
- [x] Integrate opt-in [static shadow caching](../../docs/technical/geometry.md#static-shadow-cache) and compare native redraws at 15 m and 28 m (ADR-718).
- [x] Automatically cache expensive repeated static casters and share depth tiles across translations (ADR-730).
- [x] [Share each guard mesh across paint tiers](../../docs/papers/asset-reuse-plan.md#first-results) in the game and editor (ADR-738).
- [x] [Share nature geometry](../../docs/papers/asset-reuse-production.md#nature-geometry) across texture tiers for opaque obstacles, trees, dead trees, shrubs and foliage. Preserve the reviewed originals (ADR-740).
- [x] [Share 160 more meshes](../../docs/papers/asset-reuse-production.md#buildings-scenery-and-clutter) across texture tiers for buildings, mills, rural props, geological scenery and eligible ground clutter (ADR-740).
- [x] [Dress Proving Grounds](../../docs/papers/asset-reuse-production.md#proving-grounds) with mirrored timber yards, fishing ponds and vegetation while preserving the original opening routes and sealed glade (ADR-180, ADR-199).
- [x] Rework [Ember March](../../docs/papers/asset-reuse-production.md#ember-march), Two Towns, Frostfang Pass and Four Banners with their own landscapes, waterways, landmarks and matching new sites (ADR-758).
- [x] Ship [sixteen map files](../../docs/content/shipped-maps.md#map-files) from 48 × 48 to 144 × 144 with an underground, and the [composer](../../docs/technical/map-composing.md) that makes them (ADR-759).
- [x] [Build interactables and fishing equipment from reusable parts](../../docs/papers/asset-reuse-production.md#interactable-parts) and keep each assembled variant together in play (ADR-740).
- [x] Assemble [wagons, carts and interchangeable loads](../../docs/papers/asset-reuse-production.md#modular-vehicles) and share [mining equipment and regional building parts](../../docs/papers/asset-reuse-production.md#mining-and-faction-buildings) before export (ADR-740).
- [x] [Consolidate matching foliage and lava textures](../../docs/papers/asset-reuse-production.md#shared-texture-imports) with independent cutout and emission checks (ADR-742).
- [x] [Share structural stone, timber and alloy finishes](../../docs/papers/asset-reuse-production.md#shared-object-finishes) across sites and mines while preserving the original relief and grain (ADR-743).
- [x] [Generate both guard paint tiers from one portrait](../../docs/papers/asset-reuse-production.md#guard-portraits-and-world-paint) with independent UI and world imports (ADR-744).
- [x] Precompute terrain neighbourhoods, merge water by chunk and reuse bank projections (ADR-731). See [measurements](../../docs/papers/map-surfaces-2026-12-20.md).
- [x] Apply [GTAO, contact shadows, hierarchical depth culling and temporal lighting and mist](../../docs/technical/geometry.md#map-lighting-and-occlusion). Check the shared cloud field over land and water (ADR-719).
- [x] Stabilize [map antialiasing](../../docs/technical/geometry.md#adventure-map-antialiasing), leaf cutouts, reflections and GTAO. Compare 7, 15 and 28 m (ADR-723).
- [x] Blend scenery with terrain, gather indirect light with probes and adapt [map particles and resolution](../../docs/technical/geometry.md#map-lighting-and-adaptive-rendering) to GPU load, including an FSR2 option (ADR-725).
- [x] Meet the [game targets](../../docs/papers/geometry-performance-2026-12-20.md#hardware-targets) on both large maps, including hot-seat handovers (ADR-693, ADR-705).
- [x] Set the [integrated GPU benchmark](../../docs/technical/development.md#game-timing) to 20 FPS at 1280 × 720 on Low and check all three zooms (ADR-728).
- [x] Separate tree camera and shadow lists, order cutouts by depth and share tree wind and map-edge calculations on Low. [Compare three zooms](../../docs/papers/low-forest-2026-12-20.md) (ADR-729).
- [x] Close integrated GPU optimization at the owner's request. Keep the [normal and dense checks](../../docs/papers/low-forest-2026-12-20.md#normal-sight) for regressions. The revealed forest remains below target.
- [x] Apply [geometry and texture levels](../../docs/papers/geometry-catalog-2026-12-20.md) to the remaining 350 obstacles and 228 scenery meshes, preserving protected surfaces (ADR-649, ADR-673, ADR-713).
- [x] Extend [adaptive geometry and texture levels](../../docs/papers/geometry-woodland-2026-12-20.md) to 53 trees, 17 dead trees and 12 shrubs, then 17 pickup meshes including piles and chests. Check repeated instances and separate tree shadows (ADR-720).
- [x] Apply [adaptive map detail](../../docs/papers/geometry-interactive-2026-12-20.md) to guards, artifacts, mines, sites, town exteriors, ground cover and the shared fossil mesh. Verify both switches and 1024 / 512 / 256 px sampling (ADR-721).
- [x] Reduce [conifer overdraw and guard geometry](../../docs/papers/geometry-refinements-2026-12-20.md), then retry the protected vegetation and scenery with tighter outline checks (ADR-727).
- [x] Add second reductions to ten desert plants and eight heavy guards, retest dense rendering,
  order travel foliage and refine cached roof shadows ([measurements](../../docs/papers/map-detail-2026-12-21.md), ADR-732, ADR-733).
- [x] Add second reductions to the [remaining 130 meshes](../../docs/papers/geometry-pairs-2026-12-21.md)
  and verify both transitions in three views per model (ADR-735).
- [x] [Match scenery texture resolution to LOD0/1/2](../../docs/technical/geometry-plan.md#step-11--texture-resolution-by-mesh-lod) at 1024/512/256 px and verify the saved distance settings against native mesh submissions (ADR-673).
- [x] Restore exact conifer coverage against the original masks before reviewing new opaque LODs (ADR-682).
- [x] [Profile mixed batches and compare resident textures with synchronous streaming](../../docs/papers/geometry-residency-2026-12-20.md) on both local GPUs (ADR-673).

### Magic (ADR-047, ADR-063; [spells.md](../../docs/content/spells.md))
- [x] Built: spell table, guild draw, spell books, rank I casting (ADR-106, ADR-110); summons, creature casters, adventure spells,
      shrines, spell books in the map (ADR-120); ranks II / III and mastery (ADR-122); the table follow-ups, control and resurrection
      spells, info adventure spells, guild spells fixed by the map (ADR-123); spell resistance, specialties, elements (ADR-071, ADR-072,
      ADR-099, ADR-106)
- [x] Field zones: Consecrate, Thornwall, Bone Wall, Fire Wall, Darkness, at all three ranks (ADR-149)
- [x] Control spells: Frenzy, Hypnotize, Puppet Master, spells that last turns (ADR-150; rank III's split, ADR-152)
- [x] Two-click spells: Teleport, Shadow Step, Drain Life, at all three ranks (ADR-151)
- [x] The last battle spells: Martyrdom, Mirror Image, Clockwork Precision, Raise Dead, Blood Price, at all three ranks (ADR-152)
- [x] The last rank changes: Heal, Purge, Meteor Shower, Summon Demons, Ashfall, Bind Elemental, the Familiars' mana theft, Entangle,
      Unravel, Dispel, Hellfire, Inferno, Sanctuary, Unseen; every battle spell has its own rank III (ADR-177)
### Combat additions
- [x] Fight Value per creature (`creatures.csv`, placeholders from today's formula), read by the battle AI for the most dangerous stacks (ADR-187)
- [x] A cleverer battle AI, step (a): focus fire on the biggest threat (Fight Value × count) and finish off stacks; `sim ai` measures
      each step against the one before (ADR-188; about even with the greedy AI)
- [x] A cleverer battle AI, steps (d), (b), (c) (ADR-188): weighs the retaliation it draws and waits for a free hit; goes for and blocks
      enemy shooters; waits for the enemy to come and holds its ground while it shoots better (`HoldBack`: 76 % / 59 % against step (b))
- [x] A cleverer battle AI, the last steps (ADR-188): (e) the hero's spells weighed a round ahead on copies of the battle (`CastAhead`:
      59 % / 54 % against `HoldBack` with casting heroes); (f) sieges: the gate first for an aimed siege engine, the attackers in together,
      the defenders blocking an open way in (`Sieges`: 65 % / 60 % in Castle sieges); `sim ai --spells`, `--siege`
- [x] Built: morale and luck (ADR-053, ADR-075), war machines (ADR-056, ADR-083, ADR-112, ADR-121), teleporting (ADR-083), sieges
      (ADR-106, ADR-109, ADR-113, ADR-120), circular battle movement (ADR-089)
- [x] Sieges: the town's own look on the siege field (ADR-144)

### Map events (ADR-096, ADR-115; HotA's extended events) ✅
- [x] Step 1, core: the event tree, variables, event cells, turn-start player and town events, HotA's conditions and actions, messages,
      questions, battles, a full army's choice, "defeated by" records, map format v31 (ADR-124)
- [x] Step 1, game app: the message and question window (with reward lines) and the full army's choice (ADR-128)
- [x] Step 1, game app: the camera moves to what a turn-start message concerns (EVT-2 f, ADR-132)
- [x] Step 2, core: quests with stages, HoMM3's quest forms that take what they ask, Seer's Hut, Quest Guard, Quest Gate (passage for a
      hero that meets its quest), the quest log in the game state, map format v32; no Seer's Huts on random maps for now (ADR-127)
- [x] Step 2, game app: the quest log window (Q), placeholder shapes for the three quest objects (ADR-128)
- [x] Step 3: loops and "run another event"; a Pandora's Box that runs a hero event (MAP-35), map format v33 (ADR-128)
- [x] AI: answers by value (random numbers as their average), Seer's Hut quests worth doing, Quest Guards and Gates as obstacles until met,
      no look-ahead at event cells (EVT-6, ADR-129)
- [x] Editor: an "Events" tab (the tree, variables, shared events, "simple event" forms for HoMM3's timed events, event cells and town
      events), object inspector links, validator checks; tested by playing the map (EVT-6, ADR-129)
- [x] Campaign variables ("kept for the next map", "taken from the last map") recorded with the campaign (EVT-1 f, FLOW-1, ADR-131)
- [x] Score: the campaign-like check counts map events (ADR-101, ADR-131)

### Missing mechanics, the owner's picks (ADR-125, ADR-126; [missing-mechanics.md](../../docs/design/missing-mechanics.md))
- [x] Scouting reveals information: amount words with ranges for armies not owned, what each Scouting level shows, Veil against it,
      the AI reads only what it sees (ADR-125, ADR-142; the AI still reads enemy heroes' Attack and Defense)
- [x] Map bans: heroes, artifacts, spells and skills in the map rules, read by every pool and roll; editor tab, validator warnings; map
      format bump (ADR-133)
- [x] Random monsters by tier, random towns, hero placeholders: editor, map format, drawn at game start; the new-game screen's
      faction choice (ADR-133)
- [x] University and War Academy map objects: lessons, disabled offers, screen, AI use, generator placement; map format v36 (ADR-139)
- [x] Spell scrolls: one per spell level, the spell written by the generator, the editor or at game start, casting while worn, 5 % of the
      artifact rolls (ADR-136)
- [x] Grail: the Grail artifact, burying at game start, digging, obelisks (at most 25), the puzzle map (20×20 cells, 100 pieces by rings,
      a puzzle per player), Grail buildings (ADR-130), the AI, the editor's Grail tool, the template's obelisk counts (v9); map format v37
      (ADR-140, MAP-36)
- [x] Unique buildings, the first set: Stables (Haven), Proving Ring (Stronghold), Shell Wall (Bestiary), Hall of Records
      (Academy), Altar of Brimstone (Inferno), Elder Grove (Sylvan), Mana Spring (Dungeon); the siege bonuses (ADR-138)

### Roster (CONT-2)
- [x] Renames, the Wight / Death Weaver tier swap, the Haspid / Wyvern town swap, classes A and B, Necromancy by class (ADR-135)
- [x] Undead Transformer: the Necropolis building that turns living creatures into undead of their class, and swaps undead lines
      (ADR-137, ADR-143)
- [x] Observatory: the Academy building that lets its town see 24 cells (ADR-143)
