# Roadmap

See [priorities](active-context.md), [owner decisions](open-questions.md) and [completed work](completed/README.md). Each heading links to its delivery history. Keep remaining checks here until verified.

Each phase ends with something playable or usable and a green test suite. Keep changes small.
❓ marks a pending design answer. Core changes need tests and UI changes need rendered checks where
a smoke scenario exists. Record completed work with its ADR numbers in the relevant history.

## December code review

[Delivery history](completed/engineering.md)

- [ ] Continue reducing draw calls, geometry and video memory in the fully revealed dense-map stress test. Report it separately from the [normal-sight hardware targets](../docs/technical/performance.md#game-timing).
- [ ] Measure shadow visibility during pans separately from [shown scenery batch selection](../docs/technical/geometry.md#map-pilot-levels) (ADR-862) on integrated graphics.
- [ ] Compare [object shadow detail](../docs/technical/geometry.md#object-shadow-detail), [wide cascade coverage](../docs/technical/geometry.md#adventure-shadow-coverage) and [opaque scenery](../docs/technical/geometry.md#opaque-scenery-surfaces) on integrated graphics, including frame time while panning (ADR-859, ADR-860, ADR-861).

## Interface

[Delivery history](completed/engineering.md)

## Checks in Godot

[Delivery history](completed/engineering.md)

## Bugs

[Delivery history](completed/engineering.md)

## Data and content groundwork ✅

[Delivery history](completed/foundation.md)

## Phase 0: Foundation ✅

[Delivery history](completed/foundation.md)

## Phase 1: Adventure map ✅

- [x] Add [six schools of shrines and three warcry sites](../docs/design/adventure-map.md#magic) to the shipped maps and support random-school shrines in the editor (ADR-825).

- [x] Make [removable guard towers](../docs/papers/gothic-guards/README.md#guard-towers-at-travel-zoom) recognisable on one tile at travel zoom (ADR-823).

[Delivery history](completed/adventure-map.md) · [Stopping, saving and resuming travel](../docs/design/adventure-map.md#movement) (ADR-770, ADR-771, ADR-772) · [Rock and sight](../docs/design/adventure-map.md#fog-of-war) (ADR-765)

## Phase 2: Armies and combat ✅

[Delivery history](completed/combat.md)

- [x] Fit packed ranks and time creature attacks to contact (ADR-739). Verify scripted
      [battle controls](../docs/design/presentation/battle.md#battle-screen) across live play and replay (ADR-747).
- [ ] Repeat the [controller checks](../docs/papers/battle-scene-plan.md#battle-input-and-compatibility) on hardware.
- [x] [Profile battle entry and spell playback](../docs/papers/battle-scene-plan.md#isolated-entry-and-zoom-repeats)
      and [ground the battlefield perimeter](../docs/papers/battle-scene-plan.md#6-dress-the-perimeter-in-layers).
- [x] Dress the [siege street](../docs/design/combat.md#sieges) across all eight playable towns
      and show damage, breaches and keep protection (ADR-736, ADR-737).
- [x] Compare [articulated dragons, cavalry and Hydras](../docs/papers/battle-scene-plan.md#articulated-creatures)
      against the painted guards in combat (ADR-749).
- [x] Articulate the [four feathered pairs](../docs/papers/battle-scene-plan.md#feathered-flyers),
      including Phoenix rebirth and mounted flight (ADR-749).
- [x] Articulate [weapons on foot](../docs/papers/battle-scene-plan.md#weapons-on-foot)
      for Haven troops, constructs, Pit Fiends, Pit Lords and Sylvan archers (ADR-749).
- [x] Rig all [18 Haven combat models](../tools/haven/README.md) and check them on both graphics presets (ADR-815).
- [x] Match [resting poses and fitted cloaks](../docs/content/prompts/creature-icon-prompts.md#resting-poses) across portraits, combat models and adventure guards (ADR-831).
- [x] Fit 132 creatures to the [human reference](../tools/haven/README.md#humanoid-proportions) across combat and guard skins (ADR-833).
- [x] Fit the other 57 creatures to [animal and mechanical frames](../tools/haven/README.md#non-humanoid-proportions) on both mesh tiers (ADR-834).
- [x] Fit [movement and idle gestures](../tools/haven/README.md#motion) to all 189 creature skeletons, anchor 328 walking legs during fast travel, tune flight, drift and slithering for the other 64 creatures and fit 189 melee attacks and 43 ranged releases to their rigs (ADR-835).
- [x] Fit all 189 models to their [portrait designs](../tools/haven/README.md#portrait-materials) and inspect five views and an attack pose per creature (ADR-820).
- [x] Give all 189 creatures individual [motion profiles](../tools/haven/README.md#motion) for combat, map guards and exported clips (ADR-821).
- [x] Refine silhouettes and [portrait materials](../tools/haven/README.md#portrait-materials) for all 189 creatures and review movement alongside the paintings (ADR-822).
- [x] Give all 189 creatures [dedicated combat meshes and 2K materials](../tools/haven/README.md#portrait-materials) while preserving the map rigs and animations (ADR-824).
- [x] Refine all 189 combat models within the [size limits](../tools/haven/roster/README.md#fitted-size-and-limits), preserving the travel meshes and shared animation clips (ADR-824).
- [x] Extend the [skinned combat models](../tools/haven/roster/README.md) and motion clips to the remaining 171 creatures (ADR-749, ADR-815).
- [x] Articulate [four-legged creatures](../docs/papers/battle-scene-plan.md#four-legged-creatures)
      and check their gait, takeoff and attacks from the battle camera (ADR-749).
- [ ] Check entry latency and exports in the [battle scene plan](../docs/papers/battle-scene-plan.md).
      Battle music remains separate.
- [x] Ground [battle scenery](../docs/papers/battle-landscape-plan.md) in all 19 terrains and carry
      the treatment through Haven's gate and street (ADR-814).
- [x] Give the other seven playable towns [distinct siege streets and defences](../docs/papers/battle-landscape-plan.md#faction-siege-comparison)
      and compare intact gates and breaches from the game camera (ADR-816).
- [x] Give the [other 17 battlefields](../docs/papers/battle-landscape-plan.md#field-terrain-comparison)
      distinct landmarks, ground cover and surface wear. Compare all 19 fields at play zoom (ADR-814).

## Phase 3: Towns and progression (closed out, ADR-114)

[Delivery history](completed/towns-and-progression.md)

### Towns

[Delivery history](completed/towns-and-progression.md)

- [ ] More unique buildings per town (TOWN-12)
- [x] Enforce [dwelling choices](../docs/design/towns-and-economy.md#creature-tech-tree) during map loading and check all 512 subsets (ADR-030).
- [x] Building prices after HoMM3 and HoMM5 (ADR-764)
- [ ] What ADR-764 left: play its prices, tune the length or start of a 14-day tournament (the computer no longer reaches tier 4 there), and
      measure the factions again (`sim balance`) and the day tier 5 stands (no report shows it yet), as the computer plays differently since
      ADR-765 and ADR-767

### Heroes and skills

- [x] Assign [Conflux and Dragon Utopia](../docs/content/hero-roster.md#conflux) one campaign hero class each (ADR-864).

- [x] [Mounted hero studies](../docs/content/art/mounted-heroes/README.md) for all ten factions, with paired combat and LOD0 models (ADR-845).
- [x] Show the [mounted heroes](../docs/technical/geometry.md#mounted-heroes) with faction pennants on the map and beside their armies [in battle](../docs/design/presentation/battle.md#battle-screen) (ADR-852).
- [x] Animate [mount movement](../docs/design/presentation/controls-and-navigation.md#speed-settings) and [commander spells](../docs/design/presentation/battle.md#battle-screen) and add [intermediate map detail](../docs/technical/geometry.md#mounted-heroes) (ADR-855).

[Delivery history](completed/towns-and-progression.md)

- [ ] Spell Power strengthens Blood Rage and warcries for Primal Fury mages (ADR-072, MAG-10; numbers not set)

### Tavern ✅

[Four-candidate hiring at 720p](../docs/design/presentation/towns.md#town-screen) (ADR-784) ✅

[Delivery history](completed/towns-and-progression.md)

### Artifacts

[Delivery history](completed/towns-and-progression.md)

### Game flow

[Delivery history](completed/towns-and-progression.md)

### Arena mode (ADR-097, ADR-100; before 1.0, after the Phase 3 exit)

[Delivery history](completed/towns-and-progression.md)

### Adventure AI

[Delivery history](completed/towns-and-progression.md)

- [ ] What ADR-475 left: a dominant main hero does not chase a weak hero trading its empty towns (`duel` seed 9); the
      larger templates (`ffa-4`, `ffa-8`, `six-banners`, `deep-roots`) still end no game in 100 days

### Adventure map objects ✅

[Delivery history](completed/towns-and-progression.md)

### Content for the slice

[Delivery history](completed/towns-and-progression.md)

- [ ] Haven against Inferno played to the end by a person in the game app (the first turns are seen in Godot, `game-ember-march`)

## Phase 4: Random map generation (closed out, ADR-117)

[Delivery history](completed/map-generation.md)

## Phase 5: Content and polish

[Delivery history](completed/content.md)

- [ ] Balance the arenas after a play-test (ADR-180, ADR-758): the computer's Haven wins every game on Frostfang Pass, and the west wins about
  seven in ten on Four Banners. See the [game counts](../docs/papers/asset-reuse-production.md#checking-a-shipped-map).
- [x] Place [34 interactable definitions across all 16 scenarios](../docs/content/shipped-maps.md#optional-routes-and-finds), with optional routes, matching keys and windows, and a challenge at Mootmark (ADR-818).
- [ ] Play the [sixteen shipped map files](../docs/content/shipped-maps.md#map-files) with people (ADR-759): pacing, the strength of the guards and the quests.
- [x] Apply [preset video memory and integrated performance targets](../docs/technical/performance.md#game-timing) and shorten integrated checks (ADR-748).
- [x] Use [native mip sampling and shadows](../docs/technical/geometry.md#map-pilot-levels), full Medium textures and preset scene budgets (ADR-750).
- [x] Rework [122 adventure sites](../docs/papers/interactable-realism/changes.html) and check their shapes and materials against the surrounding scenery (ADR-627, ADR-803).
- [x] Refine [42 visitable models](../docs/papers/interactable-realism/implemented.html) and check their entrances, distance meshes and travel silhouettes on authored maps (ADR-627, ADR-803, ADR-825).
- [x] Fit [hamlets and farm equipment](../docs/technical/asset-pipeline.md#hamlet-scale) to the canopy and verify footprints on authored and generated maps (ADR-811).
- [x] Fit living trees and rural scenery against towns and check [village spacing and starting access](../docs/papers/scenery-generation-review/README.md) (ADR-812).
- [x] Group ovens and straw with working settlements and reserve authored plots in the [composer](../docs/technical/map-composing.md) (ADR-813).
- [x] Establish [per-model exception review](../docs/technical/geometry.md#reviewed-interactable-exceptions) with the [original chest trial](../docs/papers/interactables-2026-12-26.md) (ADR-763). See the [registry](../tools/geometry-exceptions.json) for current approvals.
- [x] Rework [six loose resources and the treasure chest](../docs/papers/pickup-rework/README.md) with shared finishes, two geometry reductions and no individual exceptions (ADR-798).
- [x] Rework the [Mage’s chest, Pandora’s Box and four roadside pickups](../docs/papers/loot-rework.md) with shared materials, two geometry reductions and a reviewed exception for the fallen adventurer (ADR-763, ADR-798).
- [x] Give [35 scrolls, weapons, rings, orbs and tools](../docs/papers/artifact-depth/README.md) solid shapes and two geometry reductions with the existing inventory paint (ADR-799).
- [x] Complete [82 remaining named artifacts and three rarity markers](../docs/papers/artifact-depth/README.md#equipment-relics-and-rarity-markers) and check both geometry reductions across all 120 models (ADR-799).
- [x] Give [all 189 adventure guards](../docs/design/presentation/adventure-map.md#creature-guards) staggered idles in the game and editor. Separate travel and combat meshes share rigs and motion (ADR-819, ADR-824).
- [x] Rework [four border guards, the quest guard and prison](../docs/papers/gothic-guards/README.md) with Gothic ironwork, shared material maps and two geometry reductions (ADR-800).
- [x] Build a [site footprint planner](../docs/technical/asset-pipeline.md#site-footprint-planner) with model references and exportable drafts for persistent and removable interactables outside creature dwellings and neutral armies.
- [x] Adopt [reviewed site footprints](../docs/design/adventure-map.md#map-objects), mirror asymmetric sites, turn border and quest gates, and use one arena marker across new and shipped maps (ADR-803).
- [x] Collect [pickups](../docs/design/adventure-map.md#map-objects) from an adjacent tile at the final step’s movement cost (ADR-801).
- [x] Distinguish blocked interaction cells from walk-on entrances in footprints, pathfinding, the editor and the [site planner](../docs/technical/asset-pipeline.md#site-footprint-planner) (ADR-802).
- [x] Adapt [81 interactable models](../docs/papers/site-entrances/README.md) to their revised footprints (ADR-802, ADR-803). Keep walk-in visits clear on older maps.
- [x] Compare [quarter-cell block budgets with a reduced upper rate](../docs/technical/geometry.md#cell-budget-trial) with current intake limits in the geometry audit (ADR-774).
- [x] Record the [26 December model inventory](../docs/papers/geometry-cell-trial.md#models-by-budget-use) by family (ADR-774). [Run the audit](../docs/technical/geometry.md#check-generation) for current counts.
- [x] Restore existing [ground cover textures](../docs/technical/asset-pipeline.md#walkable-ground-cover) on 160 meshes with 83 shared images (ADR-775).
- [x] Rework [24 forest and nine fungal landmarks](../docs/technical/asset-pipeline.md#forest-and-fungal-landmarks) with natural branching, snow and cap shapes (ADR-777).
- [x] Improve water materials and shoreline transitions on [48 pond, lake and mire variants](../docs/technical/asset-pipeline.md#ponds-lakes-and-mires) (ADR-778).
- [x] Rework [mountains, cave pillars, ice ridges, ruins and walls](../docs/technical/asset-pipeline.md#mountains-and-ruins) with fractured geology and weathered masonry (ADR-779).
- [x] Rework [fissures, craters, dunes, mounds, boulders, henges and arches](../docs/technical/asset-pipeline.md#eroded-landforms-and-standing-stones) and texture the remaining 30 ground cover models (ADR-781).
- [x] Replace the generic stone finish and rebuild [52 springs, winter plants, volcanic landmarks, ice, crystals and abandoned workings](../docs/papers/scenery-review-2026-12-26/README.md#reworked-landmarks) across both distance switches (ADR-782).
- [x] Rework [20 woodland and fungal obstacles, 20 treeline obstacles and 46 wetland models](../docs/papers/woodland-wetlands/README.md) and check both geometry switches and shoreline placement (ADR-783).
- [x] Improve [28 lakes, ponds and mires, 13 living trees, 11 geological and industrial landmarks and three wooden props](../docs/papers/scenery-materials/README.md) with full and light texture sets (ADR-785).
- [x] Give [all 190 walkable ground covers](../docs/papers/ground-cover-tiers/README.md) adaptive texture sizes and select relief by surface on High and Medium (ADR-786).
- [x] Rework [47 dry scrub and cactus models, nine animal remains, the sapling bank and 68 outcrops and tors](../docs/papers/scrub-remains-rocks/README.md) and review both geometry switches and the game camera (ADR-787).
- [x] Rework [29 blighted obstacles, 31 burial pieces, 53 living trees, 12 shrubs, 17 dead trees and five fallen timber models](../docs/papers/blight-graves-groves/README.md) and check both geometry switches and eight game camera sites (ADR-788).
- [x] Rework [26 relics and shoreline obstacles, 12 rural props, 19 rock and mineral formations, 12 large remains and 24 houses and mills](../docs/papers/relics-shores-hamlets/README.md). Check both geometry switches and compare seven sites in play (ADR-789).
- [x] Cull [outer cliffs](../docs/technical/geometry.md#outer-cliffs) in separate sections while retaining the complete rim (ADR-843).
- [x] Reduce [wetland batch sizes](../docs/technical/geometry.md#spatial-groups) and lower [impassable rock](../docs/design/presentation/art-direction.md) above its foot (ADR-846, ADR-847).
- [x] Fit smaller [living tree regions](../docs/technical/geometry.md#spatial-groups) only at close zoom (ADR-848).
- [x] Simplify [gentle ground](../docs/technical/geometry.md#ground-terrain) within 10 mm while preserving shared edges (ADR-849).
- [x] Group [scenery ruins and craters](../docs/technical/geometry.md#spatial-groups) in 8 × 8 tile regions at all zoom levels (ADR-850).
- [x] Use 8 × 8 tile groups for fitted [resource piles and treasure chests](../docs/technical/geometry.md#spatial-groups) in play (ADR-851).
- [x] Use smaller [dead tree groups](../docs/technical/geometry.md#spatial-groups) only at close zoom (ADR-857).
- [x] Group fitted [sites and artifacts](../docs/technical/geometry.md#spatial-groups) in sixteen-tile regions at every game zoom (ADR-856).
- [x] Draw [roads and rivers](../docs/technical/geometry.md#spatial-groups) in smaller sections at every game zoom (ADR-854).
- [x] Split [ground-cover draws](../docs/technical/geometry.md#spatial-groups) at close zoom while keeping the original planting grid (ADR-853).
- [x] Set [per-step triangle targets](../docs/technical/geometry.md#lod-targets-for-future-models) for adventure map model briefs and reviews (ADR-836).
- [x] Apply [reviewed living tree reductions](../docs/technical/geometry.md#regenerate-the-catalog-buffers) to 49 species and retain the other four (ADR-837).
- [x] Apply [reviewed branch and leaf reductions](../docs/technical/geometry.md#regenerate-the-catalog-buffers) to all 12 shrubs (ADR-838).
- [x] Apply [reviewed branch reductions](../docs/technical/geometry.md#regenerate-the-catalog-buffers) to all 17 dead trees (ADR-839).
- [x] Screen the remaining [non-interactive adventure scenery](../docs/technical/geometry.md#regenerate-the-catalog-buffers), including shared rocks, obstacles and walkable cover, against both triangle targets (ADR-840).
- [x] Show faction streets, the last observed fort level and owner on [all 32 adventure town exteriors](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors) (ADR-858).
- [x] Apply [reviewed interactable reductions](../docs/technical/geometry.md#regenerate-the-catalog-buffers) to town exteriors, mines, sites, pickups and artifacts (ADR-841).
- [x] Use [adventure map detail bands](../docs/technical/geometry.md#map-pilot-levels) for the fallback riders and the 189 skinned guards (ADR-842, ADR-852).
- [x] Fit [walkable ground cover](../docs/papers/ground-cover-geometry/README.md) to its projected size. Clear both the historical intake and small-triangle findings and verify all 190 meshes at both switches (ADR-790).
- [x] Rework [76 volcanic, underground, winter, wetland and woodland models plus 16 faction workshops and villages](../docs/papers/landscape-workshops/README.md). Preserve atlas regions at both distance switches and compare seven sites in play (ADR-791).
- [x] Review and place [all 54 dryland, cursed and northern scenery models](../docs/papers/frontier-landscapes/README.md) on The Red Canyons, Barrowlands and The Singing Stones. Keep routes and starting conditions intact (ADR-792).
- [x] Expand [Ice, Stone Circles, Coal Mine, Lava and Beach](../docs/papers/terrain-variety/README.md) with 22 distinct obstacles and place each on a shipped map (ADR-793).
- [x] Vary repeated natural scenery on [all 16 shipped maps and 12 generator templates](../docs/papers/scenery-composition/README.md) while keeping routes, mirrored footprints and authored scenes intact (ADR-795).
- [x] Add [39 alternatives for ice, volcanic terrain, fungi, fissures, mounds, conifers, understory and blight](../docs/papers/wild-scenery/README.md). Place the five wetland pieces, two graveyard ruins and talus ridge on shipped maps (ADR-796).
- [x] Blend scenery into local ground with moss, silt, dampness and snow. Give [eight maps seasonal crops, irregular orchards, harvest rows and abandoned plots](../docs/papers/landcare/README.md) (ADR-797).
- [x] Ground [adventure interactables](../docs/design/presentation/adventure-map.md#adventure-map-readability) with local deposits, wall vegetation, worn entrances and pickup marks (ADR-810, ADR-863).
- [x] Review [294 interactables at travel zoom](../docs/papers/interactables-2026-12-28/README.md) and strengthen the Magi inlays, fallen adventurer’s armour, clover field and forest glen (ADR-582).
- [x] Rework [seven enchanted sites, five water and mana sites and ten mineral and timber sites](../docs/technical/asset-pipeline.md#enchanted-sites-water-and-deposits) with shared materials, animated effects and two geometry reductions (ADR-639, ADR-743).
- [x] Rework [the other twelve creature banks and both training courts](../docs/technical/asset-pipeline.md#creature-banks-and-training-courts) with distinct entrances, shared surface maps and two geometry reductions (ADR-743).
- [x] Rework [33 shrines, training and service landmarks](../docs/technical/asset-pipeline.md#shrines-training-and-service-landmarks) with readable shrine levels, shared masonry and two geometry reductions (ADR-743).
- [x] Rework [25 permanent gates and magical markers](../docs/technical/asset-pipeline.md#permanent-gates-and-magical-markers) with paired heraldry, portal effects and both garrison orientations (ADR-743, ADR-803).
- [x] Rework [six warehouses, two mills and 40 active and abandoned mine and sawmill models](../docs/technical/asset-pipeline.md#warehouses-mills-and-mines) with visible stock, working machinery and eight regional designs for ore and lumber (ADR-639, ADR-743).
- [x] Give [taverns and markets a common design for each service](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors), rebuild the eight playable town exteriors from faction art and add Conflux and Dragon Utopia models (ADR-804).
- [ ] Tune the [cell budget trial](../docs/papers/geometry-cell-trial.md) for repeated vegetation and large landmarks before deciding whether to enforce it. Defer guards and artifacts (ADR-774).
- [x] Reassess [intake caps and projected triangle area](../docs/papers/geometry-intake-2026-12-22.md) under the integrated targets (ADR-643, ADR-648, ADR-748).
- [x] Use [native resolution with adaptive fallback](../docs/technical/geometry.md#map-lighting-and-adaptive-rendering) on integrated Auto and allow shared [geometry levels](../docs/technical/geometry.md#lod-targets-for-future-models) (ADR-752).
- [x] Measure [painting and animated standby](../docs/technical/performance.md#editor-timing) separately on Medium and High, with both rates advisory for LOD rollout (ADR-713, ADR-776).

### Magic (ADR-047, ADR-063; [spells.md](../docs/content/spells.md))

[Delivery history](completed/content.md)

- [ ] Spell table: final numbers after the visuals, including continuous flight and guarded landings (ADR-767, ADR-768, ADR-769)

### Combat additions

[Delivery history](completed/content.md)

### Map events (ADR-096, ADR-115; HotA's extended events) ✅

[Delivery history](completed/content.md)

### Missing mechanics, the owner's picks (ADR-125, ADR-126; [missing-mechanics.md](../docs/design/missing-mechanics.md))

[Delivery history](completed/content.md)

### Roster (CONT-2)

[Delivery history](completed/content.md)

### Presentation and UI (ADR-116)

[Delivery history](completed/presentation.md)

- [ ] The icons themselves, every sheet of [icon-prompts.md](../docs/content/prompts/icon-prompts.md),
      [cursor-prompts.md](../docs/content/prompts/cursor-prompts.md) and [spell-icon-prompts.md](../docs/content/prompts/spell-icon-prompts.md)
      (ADR-421, ADR-423); in: the cursors, action buttons, stats, marks, war machines, difficulty pieces and
      charges (both looks), the magic schools, crests and skills of SKL-1, SKL-2, SKL-4, the buttons, the army and artifact
      buttons and the resources; still to draw: SKL-3, SKL-5, SKL-6, the spells, the white masks of six charges (older takes stand in for
      each of them)
- [ ] Campaign, prologue and story choices. Add illustrated chapter headers, summarize objectives, show returning heroes and rewards, distinguish Resume from Restart and keep story lines short enough to read comfortably.
- [ ] Adventure HUD. Keep the map central. Group hero portrait, movement, mana and army. Group minimap navigation controls. Retain the status bar for labels, short tooltips and the calendar. Place remaining actions beside the date. Remove the permanent shortcut sentences.
- [ ] Hero and town lists, resource bar, turn timer. Preserve the existing structure of the hero and town lists. Show income on resource focus. Keep the turn timer legible without covering selected units.
- [ ] Route preview, turn start, handover and end-turn prompt. Show travel days and movement remaining near the destination. Let players jump directly to each hero with unused movement from a list. Hide the map and resource information during handover.
- [ ] Hero details, equipment, skills and backpack. Group the hero’s name, level, class, attributes and status bars in a clear visual hierarchy. Visually connect equipment slots to the figure. Add an item comparison pane and inventory search. Keep army actions near the selected stack.
- [ ] Campaign rewards, level-up and encounter decisions. Show the affected hero, actual stat changes and remaining choices together. Give mutually exclusive options equal prominence until the player selects one. Explain any permanent loss before confirmation.
- [x] Offer [125 % UI scaling](../docs/design/presentation/camera-and-ui.md) in the game and editor from 1600 × 900 (ADR-794).
- [ ] Game menu, preferences, sound and layout. Organize settings by category with readable rows. Preview UI scale, mirroring and atmospheric effects. Keep Apply, Reset category and Resume in consistent positions across categories.
- [ ] Hall, build tree and upgrades. Keep prerequisites visible for the selected building. Show a short unlock path, cost, resource shortfall and effect in a side panel. Distinguish built, available, blocked and already built today.
- [ ] Fort, defenses and unique buildings. Compare current and next-level benefits in a compact panel with an upgrade action. Use icons for walls, towers and growth.
- [ ] Town armies, splits and artifact services. Show source and destination counts beside the slider. Preview restrictions on moving the last stack. Compare artifact effects before confirming a purchase or sacrifice.
- [ ] Battle deployment, field and siege. Keep the initiative display, active stack and action group in consistent positions. Lighten reachable cell highlights so terrain stays readable. Use distinct outlines and symbols for attack, move, retaliation, gate and blocked cells.
- [ ] Open the battle scene when a computer's hero reaches the enemy, as it does for the player's own hero (ADR-754, ADR-761).
      The computer's whole route is one command, and `BattleView3D` builds the field from the live battle and plays its events as they come,
      so both must wait for the walk.
- [ ] Test the [Move study](../docs/papers/game-ui-review-2026-12-20.md#move-reference) and alternative map level selector separately.
- [ ] Apply the accepted game interface art directions and shared rules (ADR-575, ADR-576, ADR-691) as the screen proposals are approved.
- [x] Supply all 20 Bestiary hero portraits and build [landscape scenery](../docs/content/environment-gaps.md#large-scenery-and-ground-detail) and occasional river bridges (ADR-245, ADR-425, ADR-614).
- [ ] Review bridge, obstacle, debris and material quality in the game camera. Record any missing artwork by view (ADR-426, ADR-428, ADR-429).
- [ ] Verify creature backdrops and backgrounds in the hero, kingdom, tavern, marketplace, loading, victory, defeat and battle result screens. Connect any missing views.

### Town screen overhaul (ADR-246; [plan](../docs/papers/town-screen-plan.md), questions TOWN-14 … TOWN-23 answered)

[Delivery history](completed/presentation.md)

- [x] Give all eight playable towns separate 3D halls, forts and landmarks, reserve two sites each and check the [camera views](../docs/papers/town-models/README.md) (ADR-807).
- [x] Model all 174 plots and their upgrades, dress the cottages and approaches, and check [both dwelling choices](../docs/papers/town-models/README.md) in all eight towns (ADR-808).
- [x] Open the town perimeter to faction scenery at every fort level and keep the siege defences in battle (ADR-809).
- [x] Give each town its own street plan, camera and terrain, with different silhouettes for equivalent buildings (ADR-817).
- [x] Recompose all eight [town layouts](../docs/technical/content-authoring.md#town-layouts) around a shared camera, rear castles and tier-five dwellings, and separate town hall terraces (ADR-826).
- [x] Layer the [town landscapes](../docs/papers/town-models/README.md) with ridges, weathered terraces, ground cover, water and lava (ADR-827).
- [x] Grade [town sightlines and streets](../docs/technical/content-authoring.md#town-layouts) and fit the cavern, marsh walks, yards and local smoke to the faction landscapes (ADR-828, ADR-830, ADR-832).
- [x] Grade the [town terrain](../docs/technical/content-authoring.md#town-layouts) through the streets and terraces (ADR-828).
- [x] Detail each town building and upgrade, finish the hall and castle approaches and check [building caps and the four million triangle frame limit](../docs/technical/geometry.md#town-screen-models) in play (ADR-829).
- [x] Tie mist, shafts of light and local wisps to the [town landscape](../docs/technical/content-authoring.md#town-layouts) under the Atmosphere setting (ADR-832).
- [x] Separate [clouds and sky light](../docs/technical/content-authoring.md#town-layouts) from the 3D terrain and architecture in town views and reflections (ADR-830).
- [x] Match the [town lighting and surface finishes](../docs/technical/content-authoring.md#town-layouts) to each faction painting across building levels, streets, groves and ridges (ADR-284, ADR-827, ADR-828).
- [x] Give each faction a pair of distinctive [ownership banners](../docs/design/presentation/towns.md#town-screen) on every built fort and upgrade (ADR-844).
- [ ] Refine local paths and foreground gates, add street life and check the new scenery at both turn limits on the Deck.
- [ ] The budget measured with `game-town-budget` or F3 on the reference PC at 1440p and on the Deck (ADR-308)
- [ ] Step 4: Haven and Inferno in full art, light, life, sound and music; Hall pictures; the Deck preset
- [ ] Step 5: Sylvan, Academy, Necropolis, Dungeon, Stronghold and Bestiary in full art
- [ ] Step 6: controller pass, UI scale, the goal building; the plan's target list ticked

### Adventure HUD redesign (ADR-309; [plan](../docs/papers/adventure-hud-plan.md#plan), HUD-1 and HUD-2 answered in ADR-317; closed)

[Delivery history](completed/presentation.md)

### Battle HUD restyle (ADR-314; [plan](../docs/papers/battle-hud-plan.md#plan))

[Delivery history](completed/presentation.md)

### Hero and exchange screens (ADR-407; [plan](../docs/papers/hero-screen-plan.md#plan), HXS-1 … HXS-13 answered)

[Delivery history](completed/presentation.md)

- [ ] Step 5's leftovers: the high-contrast shot once the game has a high-contrast switch; a LAN exchange on two Godot processes
- [ ] Step 6: the sounds and the slot flash (the button icons of [icon-prompts.md](../docs/content/prompts/icon-prompts.md) army and artifact buttons, the artifact icons, slot glyphs and silhouette are in)

### Random map density ([plan](../docs/papers/map-density-plan.md#plan), ADR-417)

[Delivery history](completed/presentation.md)

- [x] Deliver [all eight density steps](completed/presentation.md#random-map-density-plan-adr-417) and provide models for the large landmarks (ADR-417, ADR-425).
- [ ] Review [landmark heights](../docs/content/prompts/environment/large-scenery.md) with the owner against a rider and nearby trees at travel zoom.

### Editor overhaul (ADR-247, ADR-250; [plan](../docs/papers/editor-plan.md#implementation-plan), EDIT-1 … EDIT-12 answered)

[Delivery history](completed/presentation.md)

- [ ] Step 0: the owner's look at the workspace (the greybox was overtaken by the built editor, ADR-280)
- [ ] The first-use test with a person: a playable two-player map in 15 minutes, without a manual (the target's "Direct", ADR-279)

### Platform and art

[Delivery history](completed/presentation.md)

- [ ] Platform pass: Linux/Steam Deck builds, controller-friendly UI, Deck performance budget (ADR-034)
- [x] Establish the visual reference in production with [terrain, lighting and volumetric fog](../docs/technical/geometry.md#map-lighting-and-occlusion), [creatures](../docs/technical/asset-pipeline.md#skinned-adventure-guards), [towns and map sites](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors).
- [x] Complete the [asset reuse plan](../docs/papers/asset-reuse-plan.md) for shared geometry, texture sources and modular scenery (ADR-740, ADR-742, ADR-743, ADR-744, ADR-758).
- [x] Give all 103 [base recruits](../docs/design/adventure-map.md#creature-dwellings) distinct adventure dwellings, sized by tier and visited from beside the gate (ADR-863).
- [ ] Review hero models and PBR materials at travel zoom.
- [ ] Audio files: the effects, the moods' music and the ambient loops (`audio/README.md`); faction town themes
- [x] French, German, Italian, Russian and Spanish, with the content's names, the shipped maps and the campaign (ADR-773)
- [ ] What ADR-773 left: readers whose own language it is go through each translation; a carved face for the Russian headings (Forum); the
      editor's help pages are in English only
- [ ] Look into the first balance run's findings (ADR-495): Necropolis weak (21 % of decided games on duel), the second seat's edge
- [ ] The rest of ADR-507: tier 5 (×1.3–1.45); the seven ability upgrades over ×1.15; slow tier-3 walkers in same-tier fights
- [ ] Re-measure fight values and growth for ADR-513's new roles (`sim worth`, ADR-507); the owner's own spells for the placeholders

## LAN multiplayer (ADR-088, ADR-098; before 1.0, after the Phase 3 and 4 exits)

[Delivery history](completed/modes.md)

- [ ] A game between two computers since the join also compares the content tables (ADR-780): the same build joins, another table file is refused

## Tournament mode (ADR-366; [plan](../docs/papers/tournament-plan.md#plan), TRN-1 … TRN-9 answered)

[Delivery history](completed/modes.md)

## Phase 6: Story campaign

[Delivery history](completed/modes.md)

- [ ] A campaign editor (campaign files are written by hand), cutscenes, per-map starting bonuses (ADR-241)

## Code health (ADR-226; what the refactoring plan left, [plan](../docs/papers/refactoring-plan-2026-11.md))

[Delivery history](completed/reviews.md)

## Code health, third review ([plan](../docs/papers/code-health-plan-2026-11-29.md))

[Delivery history](completed/reviews.md)

## Code health, fourth review ([plan](../docs/papers/code-health-plan-2026-12-11.md); six phases delivered, follow-ups below)

[Delivery history](completed/reviews.md)

- [ ] Measure whether changing the town layout cache justifies the cost in play and in the editor.
- [ ] Continue editor cancellation and long-operation work. Probe scheduling remains an owner choice.

## Code health, fifth review ([report](../docs/papers/code-review-2026-12-18.md))

[Delivery history](completed/reviews.md)

## The owner's answers and notes of 2026-12-12

[Delivery history](completed/owner-decisions.md)

- [ ] Left by them: the mines' piles unguarded (a mine's guard is its own stack) and a rare mine's day one unit; the 25–60 MB of video
      memory a town type opened held until .NET collects; no total video memory figure (Auto uses a fixed 1 GB); the town budget on the
      reference PC and the Deck in both memory modes
- [ ] Left by them: an event's Capitol without its six dwellings (ADR-291's are not a listed requirement); `ExploreValue` 900 to
      about 1,200 with `sim balance` (a trial shortened duels by about nine days under both fogs); a mirrored template's treasure
      and guard gaps not repaired, Three Crowns' mine gaps rarely repairable; the shoot-weak cursor still switching at a 4/8
      penalty and blind to Darkness (the fraction shows it)

## Development tools

- [x] [Clean up temporary outputs before handoff](../docs/technical/agent-workflows.md#temporary-files-and-deliverables) (ADR-865).

[Delivery history](completed/tooling.md)

## Decided, to build

[Delivery history](completed/adventure-map.md)

## Risks
| Risk | Mitigation |
|---|---|
| Godot C# library limitations (scripts in referenced assemblies) | Phase 0 spike; code-first nodes; app-side wrappers for editor-attachable scripts |
| 3D readability on dense maps | Early camera and art-style prototypes; keep the 2D harness as the logic reference |
| AI complexity | Deterministic core + commands give headless simulation for AI tuning |
| LAN multiplayer: a client's partial view drifts from the host's state, or leaks what is under the fog | Only the host runs rules; tests that compare a client's view with the host's state filtered by fog |
| Random maps unfair or broken | Batch generation + automated validation/fairness metrics in CI; templates versioned like maps |
| Asset production cost | Check [reusable assemblies](../docs/technical/geometry.md#reusable-assemblies) first. Buy or adapt PBR assets where they fit the dark fantasy setting. |
