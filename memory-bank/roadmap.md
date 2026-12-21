# Roadmap

Each phase ends with something **playable or usable** and a green test suite. Items are small enough to land in one
change each; `❓` marks items that wait for a design answer in [open-questions.md](open-questions.md). Core items come
with tests (AGENTS.md and CLAUDE.md); UI items are checked with `tools/smoke-godot.ps1` where a smoke scenario exists.

Done items are summarised with their ADR numbers; the detail is in [the decision index](decisions/README.md) and the design docs.

See [active context](active-context.md) for the current focus and next steps.

## December code review

- [x] Architecture and SOLID A1–A10 ([ADR-640](decisions/architecture.md#adr-640-review-boundaries-for-rules-and-views-2026-12-18)).
- [x] Code quality and maintainability Q1–Q8 ([ADR-652](decisions/architecture.md#adr-652-rendered-ci-and-deterministic-checks-2026-12-19)).
- [x] Algorithmic complexity C1–C8 ([ADR-655](decisions/architecture.md#adr-655-bounded-searches-and-frame-work-2026-12-19)).
- [x] Memory allocations and GC pressure M1–M11 ([ADR-660](decisions/architecture.md#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19)).
- [x] Rendering performance R1–R7 ([ADR-663](decisions/presentation.md#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19)).
- [x] Generator v40 fixtures, explicit LAN views, LAN and save localisation, hot-seat handovers and sustained probes ([ADR-666](decisions/architecture.md#adr-666-explicit-lan-views-and-hot-seat-resource-lifetime-2026-12-19)).
- [x] Durable memory handoff for new mechanics, substantial features, direction changes and project-wide changes ([ADR-671](decisions/architecture.md#adr-671-durable-memory-for-significant-changes-2026-12-20)).
- [ ] Continue reducing draw calls, geometry and video memory in the fully revealed dense-map stress test. Report it separately from the [normal-sight hardware targets](../docs/papers/geometry-performance-2026-12-20.md#hardware-targets).

## Interface
- [x] Bound windowed height to 720–2560 pixels and offer 100/150/200 % UI scales at 720p/1080p/1440p ([ADR-672](decisions/presentation.md#adr-672-resolution-based-ui-scales-and-window-bounds-2026-12-20)).
- [x] Organize game preferences into scrollable categories with aligned rows, pre-game Layout access, live previews and a shared Apply/Reset/Resume footer ([ADR-680](decisions/presentation.md#adr-680-game-menu-preferences-live-previews-and-stable-category-actions-2026-12-20)).
- [x] Add a saved [FPS limit](../docs/design/presentation.md#camera-and-ui) to Graphics with a 120 FPS release default (ADR-680).

## Checks in Godot
- [x] Inspect settings previews and the shared category footer at 720p and 1080p (ADR-680).
- [x] Inspect save/replay previews and the two-row replay controls at 720p and 1080p (ADR-679).
- [x] Godot run of (built and tested in core, the Godot part not run yet), seen with 13 new smoke scenarios (ADR-148):
      - Spells and magic: rank display in the HUD and hero screen (ADR-122); ADR-123 control / resurrection spells and the AI's buffs,
        curses, dispels and revives; the info adventure spells' screens (Distant Vision, Detect Magic, …); guild spells fixed by the map
        in the editor (map format v30); the guild's spell book button
      - ADR-120 / ADR-121: the siege's breakable gate, keep shooter and Earthquake in 3D; assembled relics' hero-screen buttons
      - Battle: deployment step (ADR-076) with drag and drop (ADR-155), war machine footprints in 3D, surrender button (ADR-081), Necromancy screen (ADR-078)
      - Game flow: victory screen with score and "Save replay", main menu (ADR-103, ADR-104), the conditions panel's difficulty row,
        the trading screen (ADR-067)
      - Towns: the unique buildings on the town screen and their visit messages (ADR-138); the Undead Transformer's section (ADR-143)
      - Map objects: the University's and War Academy's lessons in the object panel (ADR-139)
      - The Grail: puzzle map window (P), digging (G), holes, obelisk and Grail building notices, the editor's Grail tool, the template
        editor's obelisk count (ADR-140)
      - Map objects: power-up choices (Learning Stone etc.), utility panels and the notice panel, the second and third catalogues'
        screens (ADR-079, ADR-080, ADR-082), Pandora's Box (ADR-105)
      - Editor: hero limit setting on the conditions panel, town faction in the inspector (ADR-083)
      - New-game screen: user templates from the editor's `templates` folder
- [x] Seen in Godot (ADR-235): Resurrection; Grave Whisper, Ledger of Ages, Eavesdrop; the AI's buffs, curses and revives; a guild spell
      set by hand in the editor; a dug hole on the map; Meteor Shower III's rubble on the 3D field

## Bugs
- [x] Keep foliage and ground clutter behind the opening fog wave on Geometry Grove (ADR-176).
- [x] At game start the fog opens around the starting hero, not around the starting town (owner, 2026-11-06): towns now see from their
      centre cell, radius 10 (ADR-141)

## Data and content groundwork ✅
Data tables in `src/Core/data` embedded in core with designer overrides (DATA-1, ADR-071); creature size pass (ADR-070); per-town
building column (TOWN-3, ADR-074); per-faction bank tables and the Ruins → Crypt rename (MAP-22, ADR-082, ADR-112).

## Phase 0: Foundation ✅
Three-tier solution with the MSBuild architecture guard, `EventBus`, domain skeleton, map file format, the game / editor / 2D harness
apps, the Godot spike (ADR-043), CI.

## Phase 1: Adventure map ✅
Pathfinding with day markers, click-to-move, data-driven map objects, resources and mines, pending decisions, fog of war with refog
(ADR-031), minimap, `MapEditorSession` with undo and `MapValidator`, two levels, meeting heroes and teams (ADR-027, ADR-032), terrains,
gates (ADR-026), roads (ADR-024), terrain catalogue; Godot: 3D world view, new-game screen, exchange, decision prompts, hero / town lists,
minimap, editor UI, 2D harness.

- [x] Shape meadows, dunes and snowdrifts, layer cliff faces and add rock shelves, scree and shallow fords (ADR-609).
- [x] Show wakes and shallows, with occasional low timber and stone bridges on existing roads (ADR-614).
- [x] Animate mill sails, waterwheels, millraces, chimney smoke and cloth in hamlet yards (ADR-618).
- [x] Soften cast shadows and separate distant terrain with skylight and aerial perspective (ADR-621).
- [x] Blend cliff rims along the shoreline and break steep faces into weathered ledges (ADR-622).
- [x] Grow grass and trailing vines across open ground, fit litter to each habitat and keep single-cell clutter under 1,000 triangles (ADR-623).
- [x] Join forest canopies across scenery pieces and taper mountain shelves into foothills (ADR-624).
- [x] [Ground cover plan](../docs/design/ground-cover-plan.md) phase 1. Group plants in colonies and vary grass silhouettes by habitat (ADR-625).
- [x] Ground cover phase 2. Fit vegetation to slopes, roads, woods, rocks and banks (ADR-625).
- [x] Ground cover phase 3. Trace low roots, branches and debris across open cells (ADR-625).
- [x] Ground cover phase 4. Shade soil beneath vegetation and vary dampness and wear (ADR-625).
- [x] Ground cover phase 5. Give dry, coastal, frozen, volcanic, cursed and underground terrain local detail (ADR-625).
- [x] Smooth the waterline on flat beaches and fade the sea into the outer bank (ADR-626).
- [x] Show damp ground through darker hollows and moss along peat channels (ADR-629).
- [x] Replace adventure-site placeholders with visitable buildings and eight town exteriors based on the faction paintings (ADR-627).
- [x] Offer fourteen reusable [landscape stamps](../docs/design/tools.md#editor-stamps) including a working landing and an abandoned fishery (ADR-631, ADR-738).
- [x] Connect known entrances with worn paths and add junction wear, drifting snow and sand, roadside markers and retaining stones (ADR-632).
- [x] Show downhill currents, rapids, waterfalls, coastal outlets and sheltered water plants (ADR-634).
- [x] Vary regional landscapes and give dwellings, markets and taverns faction architecture (ADR-635).
- [x] Use geography to shape terrain, river courses, roads, settlements, resource sites and scenery on random maps (ADR-637).
- [x] Light nearby surfaces from buildings and crystal seams, animate hot stone, wheel spray, petals and shrine motes (ADR-639).
- [x] Pan environmental sounds with the adventure camera and blend nearby sites with the explored landscape (ADR-641).
- [x] Show courtyard growth, animated mine handovers and temporary traces of witnessed travel and battles (ADR-645).
- [x] Direct whole river branches towards a shared outlet, including confluences, rock wakes and falls (ADR-646).
- [x] Ease adventure camera movement, keep the rider visible through trees and add cinematic and screenshot modes (ADR-654).
- [x] Localize showers, drifting snow, sun shafts, dust, heat and cold-water mist (step 17, ADR-659).
- [x] Reflect visible banks and add submerged plants, debris, contact ripples and broken ice (step 18, ADR-659).
- [x] Environmental storytelling and terrain scars (step 19, ADR-667).
- [x] Apply regional weathering to buildings and yard materials (step 20, ADR-661).
- [x] Fit groups from landscape stamps to generated settlements, mines, landmarks and roads (step 21, ADR-661).
- [x] Match fords, bridges, verge drains and wayside shrines to roads and known settlements (step 22, ADR-669).
- [x] Vary erosion, rock formations and drifting snow by region (step 23, ADR-662).
- [x] Add restrained site machinery, coastal beacons, natural motion and mine regrowth (step 24, ADR-667).
- [x] Keep obscured targets and routes legible and soften rendering transitions (step 25, ADR-662).
- [x] Check biome and showcase images, architecture and dense scene budgets (step 26, ADR-662).
- [x] [Ground cover phase 6](../docs/design/ground-cover-plan.md#6-environmental-motion). Grass recovery, different stem rhythms, drifting leaves, floating water plants and insects (ADR-717).
- [x] Choose cliffs and mist or an ornamental frame at the explored map boundary (ADR-610).
- [x] Give the map boundary three-dimensional rock faces and drifting mist below the lip (ADR-612).
- [x] Shape a single deep cliff with attached rock outcrops (ADR-613).
- [x] Blend snow and other ground into exposed stone at the map rim (ADR-630).
- [x] Render volumetric mist along the explored cliff edge (ADR-616).
- [x] Roll cloud banks around fractured rock shelves at the map edge (ADR-617).
- [x] Vary cloud heights and feather the outer edge into the sky (ADR-619).
- [x] Drift wisps across the cliff faces at different heights (ADR-620).
- [x] Blend fixed sites and scenery into terrain, keep collectables on natural ground and dress hamlet yards in game and editor (ADR-605).
- [x] Winter cover follows fixed buildings, mines, deposits and landmarks while leaving pickups and guards clear (ADR-606).
- [x] Snow and ice dress nature models in snow, with conifers and denser treeline stands on snowy maps (ADR-604).
- [x] Working mines, abandoned mines and deposits have compact 3×2 workshops, ruins and exposed seams with passable outside entrances and optional neutral guards (ADR-599, ADR-603).
- [x] The sawmill has a moving frame saw, occasional sawdust, drying racks, a log ramp and a stationary ruined counterpart (ADR-607).
- [x] Animate the other five working mines, abandoned sites and deposits. Hide smoke behind fog of war (ADR-611).
- [x] Working and abandoned mines and deposits expose more stock at both 15 degree viewing angles, with polished gold on coins and seams (ADR-608).

## Phase 2: Armies and combat ✅
- [x] Built: command pipeline and replays (ADR-036), `sim` tool, chest tiers (ADR-039), creature data and stacks (ADR-037), tactical
      battle (ADR-035, ADR-038), battle AI and quick combat, neutral guards and dispositions (ADR-040, ADR-065), all eight rosters and
      `creatures.csv` (ADR-044, ADR-049), terrain model (ADR-045), creature capabilities (ADR-042); 2D battle board and 3D battle
      scene (ADR-052, ADR-085, ADR-113)
- [x] [Grass clearing and Haven siege](../docs/design/presentation.md#battle-screen) with HUD-aware framing,
      tactical overlays, guard models, fort levels and visible breaches (CMB-15, ADR-736).
- [x] [Battle landscapes and siege towns](../docs/design/combat.md#sieges) across all walkable terrain
      and playable factions, including cliff spans and gate breach captures (ADR-737).
- [x] [Battle actors and spell effects](../docs/design/presentation.md#battle-screen) with per-stack
      poses, all six machines, missile and flyer arcs, impacts and the five lasting zones (ADR-739).
- [x] [Battle camera detail and timing](../docs/technical/development.md#battle-timing) with fitted
      scenery, guard detail, battle shadow range and repeated field and siege runs (ADR-741).
- [x] [Battle roster and encounter checks](../docs/papers/battle-scene-plan.md#roster-and-encounter-checks)
      for both paint tiers, close ranks, siege reload, concurrent zones, TCP targeting and
      repeated session exits (ADR-739, ADR-741). Bound independent entry loads (ADR-628).
- [ ] Continue the [battle scene plan](../docs/papers/battle-scene-plan.md) with articulated models where
      needed, entry latency, sustained spell-heavy battles, multiplayer cameras and export checks. Battle music remains separate.

## Phase 3: Towns and progression (closed out, ADR-114)

### Towns
- [x] Built: towns, buildings, dwellings, growth, capture and income (ADR-030, ADR-046, ADR-050); building effects (Fort ADR-066,
      marketplace ADR-067, blacksmith ADR-056, mage guild ADR-071 / ADR-110, growth buildings and war lodge ADR-071 / ADR-112, spell
      buildings ADR-072 / ADR-114, Capitol ADR-074, per-town buildings ADR-074 / ADR-112); map dwellings and caravans (ADR-054,
      ADR-073, ADR-075, ADR-079); flaggable providers and resource caravans (ADR-079); kingdom overview (ADR-084); town screen and its
      polish (ADR-050, ADR-114)
- [x] Every town's unique building: the first set (ADR-126, ADR-138)
- [ ] More unique buildings per town (TOWN-12)

### Heroes and skills
- [x] Built: hero roster and specialties (ADR-048, ADR-093, ADR-107, ADR-114), skills and level-ups, primary stats (ADR-055),
      Stewardship and governors (ADR-059, ADR-063), Treasury / Prospecting (ADR-062), Primal Fury (ADR-067), complexity levels (ADR-063,
      ADR-083), Ballistics in sieges (ADR-109), skill specialties (ADR-072, ADR-083), deployment and machine footprints (ADR-076);
      skill rework with Scouting, the distance penalty, Marksmanship, Necromancy and the Amplifier (ADR-069, ADR-072, ADR-073, ADR-078);
      hero screen (ADR-085)
- [ ] Spell Power strengthens Blood Rage and warcries for Primal Fury mages (ADR-072, MAG-10; numbers not set)

### Tavern ✅
Hiring and pools (ADR-060, ADR-070, ADR-081), surrender and AI retreat (ADR-081), hero limit and garrison heroes (ADR-072, ADR-081,
ADR-112), tavern screen (ADR-114), Thieves' Guild (ADR-079).

### Artifacts
Content draft: [artifacts.md](../docs/content/artifacts.md).
- [x] Built: artifact tables, paper doll and backpack, effects, pickups and loot, AI use (ADR-061, ADR-068); the re-draft (101 artifacts,
      ADR-099, ADR-100, ADR-111); assembled relics (ADR-108, ADR-121); editor rows (ADR-114)
- [x] The Crown of the Waning Eye's +1 to the best magic skill (ADR-147)
- [x] Artifact exchange screen between heroes: both paper dolls and backpacks, click to give, wear or carry (ADR-153)
- [x] Drag and drop on the paper doll and the exchange screen (ADR-162)

### Game flow
- [x] Built: victory and loss conditions (ADR-057, ADR-073, ADR-094, ADR-083), save / load and autosave (ADR-058), score, ranking,
      victory screen and main menu (ADR-101 … ADR-104), week and month events (ADR-084), turn timer (ADR-091), auto combat (ADR-090)
- [x] Replay viewer: Replays and Saves tabs; reveal-all or a player's eyes; play, pause, speeds, next turn / day, back to a day; battles
      with "skip to the result"; "Play from here" in battles (ADR-101, UI-2, ADR-164)
- [x] Replay viewer: "Play from here" on the adventure map, the game played on as the player's own (ADR-185)
- [x] Replay viewer: a battle where only the computer fights taken over by the viewer, from its start (ADR-233)
- [x] Save/load: replay times measured (5 s for eight players to month 5); the viewer's forward jumps play on instead of replaying, no state
      snapshot until loading itself is too slow (ADR-234)
- [x] Load/save/replay selection: compact map, player, day, time and compatibility rows; selected-entry previews; named overwrite/delete confirmations;
      damaged and newer records stay visible, and autosaves are protected (ADR-679)
- [x] Replay playback controls: one day scrub bar with day marks, speeds and previous/next event; takeover is separate and explains its new branch
      (ADR-679)

### Arena mode (ADR-097, ADR-100; before 1.0, after the Phase 3 exit)
- [x] Core: the arena switch in the map (no victory or loss conditions), combat places; day 1 with unlimited movement and building (the
      map's starting resources); the battle at the start of day 2 (HotA's hero choice, heroes moved, no experience, retreat and surrender
      lose), its winner wins the game, a draw is a loss for both; map format bump (ARN-1, ARN-2; ADR-158)
- [x] Game app: arena maps on the new-game screen, hot-seat and against the computer; the battle starts by itself, both armies shown;
  result screen with "Play again" and "Save replay", not ranked (ARN-1; ADR-159)
- [x] AI: prepares on day 1 (visits, hires, builds) for the battle; never leaves the battle (ADR-158, ADR-160)
- [x] Editor: the arena switch on the conditions tab, combat places; validator (no combat place, players that can meet on day 1, map
      events that run only later); Pandora's Boxes, quests, Witch Huts and Shrines show their contents on day 1 (ARN-2; ADR-161)
- [x] Three shipped arena maps, hand-made; no arena template for the generator (ARN-2; ADR-180)
- Arena over the LAN: in [LAN multiplayer](#lan-multiplayer-adr-088-adr-098-before-10-after-the-phase-3-and-4-exits)

### Adventure AI
- [x] Built: command-only deterministic AI (ADR-036, ADR-059): economy, exploration, fights, captures, town defence, several heroes,
      war machines, `sim game`; generated maps (ADR-119)
- [x] Adventure spells: Town Portal, Dimension Door, Pathfinder's Call, Ashwalk, View Terrain, Grave Whisper, Veil; not the spells that
      only show something (ADR-184)
- [x] Marketplace use: buys what the building it saves for lacks, sells spare stock when only gold is missing; not map marketplaces (ADR-189)
- [x] Balance the AI further over several maps (`sim game --runs`): dear wins over enemy heroes, sorties from a held town, a guard left at
      home, a townless player's last try, hiring when beaten, troops that call a hero home only when the gold buys them (ADR-475)
- [ ] What ADR-475 left: the first seat and Haven still win about three games in four on Two Towns (the second mover cannot see the enemy
      on day 3), Red 9 of 12 on Ember March; a dominant main hero does not chase a weak hero trading its empty towns (`duel` seed 9); the
      larger templates (`ffa-4`, `ffa-8`, `six-banners`, `deep-roots`) still end no game in 100 days

### Adventure map objects ✅
First catalogue (ADR-068), second catalogue (ADR-069, ADR-082, Shrines ADR-120), third catalogue (ADR-077, ADR-079, ADR-080), Pandora's
Box (MAP-35, ADR-105), hero limit (MAP-14), generator placement (`TreasurePlacer`) and AI use. See the
[catalogue](../docs/design/adventure-map.md).

### Content for the slice
- [x] Built: Ember March scenario; Haven and Inferno played to the end by the AI on both sides (ADR-114)
- [ ] Haven against Inferno played to the end by a person in the game app (the first turns are seen in Godot, `game-ember-march`)

## Phase 4: Random map generation (closed out, ADR-117)
- [x] Curved zone borders with mirrored contours, area balancing and guarded crossings (ADR-597)
- [x] Built: `EternalWars.Core.Generation`, templates and their validator, the generator pipeline (layout, terrain, scenery, rivers,
      connections, towns, mines, roads, treasure, assembly; ADR-064, ADR-079, RMG-1 … RMG-7, ADR-112), whole-map fairness, teams 2–8,
      mirrored templates, the template editor and starter templates (ADR-117); `sim maps` in CI; editor generation (ADR-087) and the
      new-game screen's random maps (ADR-086), user templates on it
- [x] New-game screen: the tier-1 dwelling pick and the hero limit override (ADR-134)
- Not in 1.0: water zones and islands (no sea travel, ADR-051), HotA template import (ADR-034)

## Phase 5: Content and polish

- [ ] Rework every adventure map currently shipped with the game, one map at a time. Give each map a distinct
  landscape through varied landforms, waterways, vegetation and landmarks. Enrich roadsides, settlements and
  wilderness with more scenery, local environmental details and a wider mix of visitable sites and pickups.
  Check [map readability](../docs/design/presentation.md#adventure-map-readability) at travel zoom and verify
  that routes, entrances and starting positions remain playable and balanced.
- [x] The War Council and Necropolis loading screens, configurable screen transitions and hot-seat model preparation (ADR-642).
- [x] Measure the geometry catalog, imported LODs and representative scenes. Enforce size-based intake limits (ADR-643).
- [x] Set reference resolutions for model generation and recalibrate the [geometry inventory](../docs/papers/geometry-2026-12-19.md) by gameplay role (ADR-644).
- [x] Record proposed [LOD and visual quality targets](../docs/technical/geometry.md#lod-targets-for-future-models) for future generation briefs (ADR-647).
- [x] Record the common visual reference, relative detail budget and [optimization priorities](../docs/technical/geometry.md#optimization-priorities) for model briefs (ADR-648).
- [x] [Review geometry targets](../docs/papers/geometry-targets-2026-12-19.md) and plan optimization by priority (ADR-649).
- [x] Freeze the [nature and scenery pilot baseline](../docs/papers/geometry-grove-2026-12-19.md) and verify repeated submissions and timing spread (ADR-650).
- [x] Implement [screen-space LOD for the pilot meshes](../docs/papers/geometry-lod-2026-12-19.md) and check matched silhouettes and submissions (ADR-651).
- [x] [Compare spatial groups](../docs/papers/geometry-regions-2026-12-19.md) with and without adaptive LOD, evaluate the first checkpoint and skip freed scenery slots (ADR-656).
- [x] Apply [LOD hysteresis](../docs/papers/geometry-hysteresis-2026-12-19.md) to the pilot batches and check both projections, zoom reversals and render sizes (ADR-658).
- [x] [Reduce and rebake the large boulder](../docs/papers/geometry-rock-2026-12-19.md) and check the full and light finishes (ADR-664).
- [x] [Compare shadow LOD](../docs/papers/geometry-rock-2026-12-19.md#shadow-casting) with ordinary casting in the grove (ADR-664).
- [x] [Scale decorative density](../docs/papers/geometry-cover-2026-12-19.md) and check pan, zoom reversals and both projections (ADR-665).
- [x] [Measure canopy overdraw](../docs/papers/geometry-cover-2026-12-19.md#spruce-bowl) and test tighter Spruce Bowl cards (ADR-665).
- [x] [Measure packed meshes and optimize opaque LOD index order](../docs/papers/geometry-order-2026-12-19.md) for the pilot (ADR-668).
- [x] [Compare combined pilot frames and GPU times](../docs/papers/geometry-rollout-2026-12-19.md) and gate expansion (ADR-649).
- [x] [Protect projected outlines](../docs/papers/geometry-outlines-2026-12-20.md) and clear the 30% triangle target in the fixed views (ADR-682).
- [x] [Evaluate the performance checks](../docs/papers/geometry-performance-2026-12-20.md) on both local GPUs (ADR-649).
- [x] [Cull off-screen scenery and split close tree draws](../docs/technical/geometry.md#spatial-groups) while keeping visible cast shadows (ADR-703).
- [x] [Simplify trunk and branch shadows](../docs/technical/geometry.md#tree-shadows) at travel and overview zoom while retaining leaf detail (ADR-706).
- [x] [Split tree shadows at the last cascade boundary](../docs/technical/geometry.md#tree-shadows) when enough trees can skip the nearer cascade (ADR-709).
- [x] [Simplify subpixel leaf bends in tree shadows](../docs/technical/geometry.md#tree-shadows) while keeping full detail at close zoom and in cinematic views (ADR-711).
- [x] [Choose tree shadow batches by triangle cost and fit tighter wind bounds](../docs/technical/geometry.md#tree-shadows) (ADR-715).
- [x] [Use tree depth shaders, share cloud shadows and cull against known ground](../docs/technical/geometry.md#shadow-shaders-and-clouds). Verify a separate static depth cache prototype (ADR-716).
- [x] Integrate opt-in [static shadow caching](../docs/technical/geometry.md#static-shadow-cache) and compare native redraws at 15 m and 28 m (ADR-718).
- [x] Automatically cache expensive repeated static casters and share depth tiles across translations (ADR-730).
- [x] [Share each guard mesh across paint tiers](../docs/papers/asset-reuse-plan.md#first-results) in the game and editor (ADR-738).
- [x] [Share nature geometry](../docs/papers/asset-reuse-production.md#nature-geometry) across texture tiers for opaque obstacles, trees, dead trees, shrubs and foliage. Preserve the reviewed originals (ADR-740).
- [x] [Build interactables and fishing equipment from reusable parts](../docs/papers/asset-reuse-production.md#interactable-parts) and keep each assembled variant together in play (ADR-740).
- [x] [Consolidate matching foliage and lava textures](../docs/papers/asset-reuse-production.md#shared-texture-imports) with independent cutout and emission checks (ADR-742).
- [x] [Share structural stone, timber and alloy finishes](../docs/papers/asset-reuse-production.md#shared-object-finishes) across sites and mines while preserving the original relief and grain (ADR-743).
- [x] [Generate both guard paint tiers from one portrait](../docs/papers/asset-reuse-production.md#guard-portraits-and-world-paint) with independent UI and world imports (ADR-744).
- [x] Precompute terrain neighbourhoods, merge water by chunk and reuse bank projections (ADR-731). See [measurements](../docs/papers/map-surfaces-2026-12-20.md).
- [x] Apply [GTAO, contact shadows, hierarchical depth culling and temporal lighting and mist](../docs/technical/geometry.md#map-lighting-and-occlusion). Check the shared cloud field over land and water (ADR-719).
- [x] Stabilize [map antialiasing](../docs/technical/geometry.md#adventure-map-antialiasing), leaf cutouts, reflections and GTAO. Compare 7, 15 and 28 m (ADR-723).
- [x] Blend scenery with terrain, gather indirect light with probes and adapt [map particles and resolution](../docs/technical/geometry.md#map-lighting-and-adaptive-rendering) to GPU load, including an FSR2 option (ADR-725).
- [x] Meet the [game targets](../docs/papers/geometry-performance-2026-12-20.md#hardware-targets) on both large maps, including hot-seat handovers (ADR-693, ADR-705).
- [x] Set the [integrated GPU benchmark](../docs/technical/development.md#game-timing) to 20 FPS at 1280 × 720 on Low and check all three zooms (ADR-728).
- [x] Separate tree camera and shadow lists, order cutouts by depth and share tree wind and map-edge calculations on Low. [Compare three zooms](../docs/papers/low-forest-2026-12-20.md) (ADR-729).
- [x] Close integrated GPU optimization at the owner's request. Keep the [normal and dense checks](../docs/papers/low-forest-2026-12-20.md#normal-sight) for regressions. The revealed forest remains below target.
- [ ] Reach the [editor painting target](../docs/papers/geometry-catalog-2026-12-20.md#editor) consistently on Medium and High. Track this independently of map LOD rollout (ADR-713).
- [x] Apply [geometry and texture levels](../docs/papers/geometry-catalog-2026-12-20.md) to the remaining 350 obstacles and 228 scenery meshes, preserving protected surfaces (ADR-649, ADR-673, ADR-713).
- [x] Extend [adaptive geometry and texture levels](../docs/papers/geometry-woodland-2026-12-20.md) to 53 trees, 17 dead trees and 12 shrubs, then 17 pickup meshes including piles and chests. Check repeated instances and separate tree shadows (ADR-720).
- [x] Apply [adaptive map detail](../docs/papers/geometry-interactive-2026-12-20.md) to guards, artifacts, mines, sites, town exteriors, ground cover and the shared fossil mesh. Verify both switches and 1024 / 512 / 256 px sampling (ADR-721).
- [x] Reduce [conifer overdraw and guard geometry](../docs/papers/geometry-refinements-2026-12-20.md), then retry the protected vegetation and scenery with tighter outline checks (ADR-727).
- [x] Add second reductions to ten desert plants and eight heavy guards, retest dense rendering,
  order travel foliage and refine cached roof shadows ([measurements](../docs/papers/map-detail-2026-12-21.md), ADR-732, ADR-733).
- [x] Add second reductions to the [remaining 130 meshes](../docs/papers/geometry-pairs-2026-12-21.md)
  and verify both transitions in three views per model (ADR-735).
- [x] [Match scenery texture resolution to LOD0/1/2](../docs/technical/geometry-plan.md#step-11--texture-resolution-by-mesh-lod) at 1024/512/256 px and verify the saved distance settings against native mesh submissions (ADR-673).
- [x] Restore exact conifer coverage against the original masks before reviewing new opaque LODs (ADR-682).
- [x] [Profile mixed batches and compare resident textures with synchronous streaming](../docs/papers/geometry-residency-2026-12-20.md) on both local GPUs (ADR-673).

### Magic (ADR-047, ADR-063; [spells.md](../docs/content/spells.md))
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
- [ ] Spell table: final numbers after the visuals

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

### Missing mechanics, the owner's picks (ADR-125, ADR-126; [missing-mechanics.md](../docs/design/missing-mechanics.md))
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

### Presentation and UI (ADR-116)
- [x] Built: icon prompts and the list of missing mechanics (ADR-116)
- [x] Stack health bars in battle: the top creature's hit points against its full health, green over 50 %, yellow 21–50 %, red 20 % and
      below (ADR-118, ADR-145)
- [x] Dividing obstacles: cliffs or walls of 6–12 cells that split the field partly, at least two gaps, flyers pass over; on highlands,
      rough, rocky and subterranean ground, one battle in three, never in sieges or banks (ADR-118, ADR-146)
- [x] More scenery on random maps (trees, rocks and the like, denser by zone terrain; ADR-077's scenery, ADR-157)
- [x] Spacing pass: shared margins and gaps for every panel, no font or theme change; first (ADR-118, ADR-163)
- [x] Configurable layout: initiative bar, minimap corner, hero and town lists, action buttons' corner; a "Layout" tab, kept in the player's settings (ADR-118, ADR-156, ADR-210)
- [x] Information windows (right-click) for creatures, heroes, skills, spells, artifacts, buildings and map objects; "detailed tooltips", off by default (ADR-118, ADR-154)
- [x] Information windows for the kingdom overview, the tavern and the decision prompts (ADR-178)
- [x] Information windows on touch: a finger held still opens the window, a tap clicks, a moved finger drags (ADR-154, ADR-190)
- [x] Fullscreen: a "Window mode" setting (Windowed / Fullscreen), Alt+Enter (ADR-186)
- [x] Set the [game's windowed startup size](../docs/design/presentation.md#camera-and-ui) and preserve the existing smoke test coordinates.
- [x] Short resource amounts: gold over 999 999 as "321.7m", other resources over 9 999 as "31.7k", across the UI (ADR-186)
- [x] A status bar along the bottom of the adventure map (16:9 wide at most): tooltips and labels on the left, resources on the right (ADR-186)
- [x] Decision prompts, notices and alerts in the centre of the screen (ADR-186)
- [x] A bigger new-game screen with tabs: Scenarios, Random maps, Arenas, Campaign; map list, details and players, options (ADR-201)
- [x] Two icon looks, coloured and aluminium, chosen per icon (ADR-421): the Icons and Cursors settings, `IconLibrary` and `IconPlaces`,
      the icon files by scope, look and area, icon-prompts.md with a coloured or aluminium twin of every sheet drawn both ways; attack an
      axe, damage the crossed swords
- [x] Icon, cursor and spell prompts as 2 × 2 sheets, an icon drawn both ways on one paired sheet (coloured above, aluminium below),
      one detail rule per group (ADR-423)
- [ ] The icons themselves, every sheet of [icon-prompts.md](../docs/content/prompts/icon-prompts.md),
      [cursor-prompts.md](../docs/content/prompts/cursor-prompts.md) and [spell-icon-prompts.md](../docs/content/prompts/spell-icon-prompts.md)
      (ADR-421, ADR-423); in: the cursors, action buttons, stats, marks, war machines, difficulty pieces and
      charges (both looks), the magic schools, crests and skills of SKL-1, SKL-2, SKL-4, the buttons, the army and artifact
      buttons and the resources; still to draw: SKL-3, SKL-5, SKL-6, the spells, the white masks of six charges (older takes stand in for
      each of them)
- [x] Faction crests beside the faction's name across the UI (ADR-211)
- [x] The faction's charge on the town screen's banners in the player's colour, the garrison hero's banner too (ADR-211, ADR-301)
- [x] Faction charges on adventure flags for towns, mines, dwellings and resource providers (ADR-211, ADR-683)
- [x] Icon-only buttons (48 px in bars and panels, 32 px in windows), their label and hotkey on the status bar (ADR-204)
- [x] A status bar on the battle, town and hero screens and the screens before a game (ADR-204)
- [x] Map lists on the new-game screen sorted by name or size and filtered by size, kept in the settings (ADR-204)
- [x] The difficulty as a row of five chess-piece buttons on the new-game screen, the piece on the victory screen and the leaderboard; the level's
      name stands in until the pieces are drawn (ADR-204, ADR-225, ADR-227)
- [x] Difficulty levels renamed Easy … Master (old names moved up one; map v41, saves v5 and ranking v2 read old names), no "Map
      default": the map's own difficulty or Normal preselected, its description on the status bar (ADR-225, ADR-227)
- [x] New-game options tidied: fog "Permanent reveal" / "Refog", no refog margin, turn timer checkbox with minutes, seed only in debug
      builds, hero limit beside the fog (ADR-225)
- [x] New-game players: "+" / "−" for a random map's players, a colour choice per player (`Player.Colour`), the town as a 2 × 4 crest panel (ADR-225, ADR-227)
- [x] An "×" at the top right closes the new-game screen (no Back); every window's "×" in its top-right corner (ADR-225)
- [x] The calendar on the adventure map's status bar right of the resources; no "Turn: <player>" label (ADR-225)
- [x] Cursors: the cursor for what is under the pointer (core resolvers, adventure map and battle), system cursors standing in (ADR-204)
- [x] The cursor images for menus and the adventure map (sets 1–3 of [cursor-prompts.md](../docs/content/prompts/cursor-prompts.md), ADR-204)
- [x] The battle cursor images (sets 4–7; set 5 mirrors set 4) (ADR-204)
- [x] The days a move takes drawn on the move cursor (ADR-204)
- [x] The cursor images of sets 1–3 again, in grey iron instead of brown and bronze, and drawn realistically (ADR-245, ADR-248)
- [x] The icons and crests already generated (tiers A and B, the heraldry crests) again, painted realistically instead of as
      cartoons (ADR-248; done 2026-11-21, the icons since redrawn by ADR-312 and ADR-421)
- [x] The puzzle map's pictures (the eight playable factions) and its frame, shown on the closed pieces (ADR-140, ADR-245)
- [x] The art from the new prompt files that is in, with its views: the 36 spell icons, the creature portraits, the hero portraits but
      Bestiary's, the town icons walled and as villages, the town skies (ADR-245)
- [x] Road, river and environment prompts as one ready block a strip, a model or a material (ADR-426)
- [x] Apply the 128 approved creature portraits from the [portrait review](../docs/content/art/creature-portrait-review-2026-12-15.csv).
- [x] Apply the 26 new approvals from the [second portrait review](../docs/content/art/creature-portrait-review-2026-12-15-round2.csv).
- [x] Apply the final 58 changes and verify all 173 [approved creature portraits](../docs/content/art/creature-portrait-review-2026-12-15-round3.csv).
- [x] Main menu priorities and conditional Continue (ADR-577).
- [x] New game and scenario browser with one searchable list, cached map preview and setup summary (ADR-676).
- [x] Random map and player setup with separate generation settings, player rows, advanced rules under Details and preserved settings for retry (ADR-674).
  - [x] Fix the [category, player table and footer](../docs/papers/game-ui-review-2026-12-20.md#setup-fix). Verify the player rows at 720p and 1080p and click Start with Details open at 720p.
- [x] Arena and tournament setup shares the Random Map player-row order. Show match details beside the rows, with Tournament restrictions separate. Checked at 720p and 1080p.
- [ ] Campaign, prologue and story choices. Add illustrated chapter headers, summarize objectives, show returning heroes and rewards, distinguish Resume from Restart and keep story lines short enough to read comfortably.
- [x] Multiplayer browser, LAN lobby, chat and pause. Group connection status, host, seats and readiness; mark the local seat, name waiting players and explain why, preserve chat through joining and keep Leave separate from Ready (ADR-677; rendered review open).
- [x] Load, save and replay selection. Compact map, player, day, time and compatibility columns, selected previews and named overwrite and delete prompts (ADR-679, ADR-681).
- [x] Replay controls and takeover. One day-marked scrub bar, speed and event stepping, with separate takeover and branch explanations (ADR-679).
- [x] Leaderboard, records, victory and defeat. Result, player and score or day above graphs with named markers, turns and statistics. Watch replays, advance or return (ADR-681).
- [ ] Adventure HUD. Keep the map central. Group hero portrait, movement, mana and army. Group minimap navigation controls. Retain the status bar for labels, short tooltips and the calendar. Place remaining actions beside the date. Remove the permanent shortcut sentences.
  - [x] Square End Turn hourglass and day markers ([ADR-310](decisions/presentation.md#adr-310-the-adventure-huds-frames-drawn-by-a-shader-a-bevelled-dark-panel-with-a-lit-worn-grey-rim-slots-sunk-in-the-panel-opacity-a-setting-adr-191-adr-294-adr-309-owner-2026-11-24)).
- [ ] Hero and town lists, resource bar, turn timer. Preserve the existing structure of the hero and town lists. Show income on resource focus. Keep the turn timer legible without covering selected units.
- [ ] Route preview, turn start, handover and end-turn prompt. Show travel days and movement remaining near the destination. Let players jump directly to each hero with unused movement from a list. Hide the map and resource information during handover.
- [ ] Hero details, equipment, skills and backpack. Group the hero’s name, level, class, attributes and status bars in a clear visual hierarchy. Visually connect equipment slots to the figure. Add an item comparison pane and inventory search. Keep army actions near the selected stack.
- [x] Hero exchange and garrison transfer. Mirrored inventories, named direction and selection, both outcomes, separate Transfer All, Split, Undo and Done, with dragging and modifier shortcuts ([ADR-689](decisions/presentation.md#adr-689-hero-and-exchange-previews-2026-12-20)).
- [x] Hero formation, skills, war machines and dismissal. Deployment preview, skill names and levels on focus, machine availability and separate dismissal with a named loss list ([ADR-689](decisions/presentation.md#adr-689-hero-and-exchange-previews-2026-12-20)).
- [x] Spellbook and spell details. Keep separate school and tier filters, show costs, mark unavailable spells and explain why; details stay on the free page ([ADR-675](decisions/presentation.md#adr-675-spell-costs-and-details-stay-within-the-open-book-2026-12-20)).
- [x] Kingdom, intelligence and thieves’ guild. Use sortable tables with named rows, units and totals; keep unknown scouting values distinct from zero and show report source/day ([ADR-678](decisions/presentation.md#adr-678-sortable-kingdom-guild-and-intelligence-reports-2026-12-20)).
- [x] Quest log, adventure intelligence and puzzle map. Group active, completed and failed objectives, show requirements, costs and rewards, limit jumps to explored positions and keep the final clue hidden until every obelisk is visited ([ADR-687](decisions/presentation.md#adr-687-quest-history-and-adventure-cards-2026-12-20)).
- [x] Decisions, pickups, site visits and notices. Shared illustrated cards keep labeled consequences visible through selection and confirmation. Each player's passive outcomes wait for acknowledgement ([ADR-687](decisions/presentation.md#adr-687-quest-history-and-adventure-cards-2026-12-20)).
- [ ] Campaign rewards, level-up and encounter decisions. Show the affected hero, actual stat changes and remaining choices together. Give mutually exclusive options equal prominence until the player selects one. Explain any permanent loss before confirmation.
- [ ] Game menu, preferences, sound and layout. Organize settings by category with readable rows. Preview UI scale, mirroring and atmospheric effects. Keep Apply, Reset category and Resume in consistent positions across categories.
- [x] Town view, town switching and loading. Only show the town name while loading.
- [ ] Hall, build tree and upgrades. Keep prerequisites visible for the selected building. Show a short unlock path, cost, resource shortfall and effect in a side panel. Distinguish built, available, blocked and already built today.
- [ ] Fort, defenses and unique buildings. Compare current and next-level benefits in a compact panel with an upgrade action. Use icons for walls, towers and growth.
- [x] Mage guild and tavern. Use a compact spell shelf in the Mage Guild and explain why each locked tier is unavailable. Leave the tavern unchanged.
- [x] Marketplace and gifts. Use a compact Give → Receive layout with equal resource pickers (128 × 128 icons in two rows of three on each side), a central exchange rate and amount, and live balances before and after the trade. Show the recipient above the gift controls.
- [x] Recruitment, external dwellings and caravans (ADR-688). Preserve the recruitment illustration and reuse its stack and quantity controls. Show available stock, next growth, destination, arrival time and total cost before hiring or dispatching.
- [x] Blacksmith, governor and undead transformer (ADR-688). Show machine ownership and prices consistently. Compare the current governor’s benefits with the candidate’s before appointment. Preview input and output stacks with owner labels and require confirmation before irreversible conversion.
- [ ] Town armies, splits and artifact services. Show source and destination counts beside the slider. Preview restrictions on moving the last stack. Compare artifact effects before confirming a purchase or sacrifice.
- [ ] Battle deployment, field and siege. Keep the initiative display, active stack and action group in consistent positions. Lighten reachable cell highlights so terrain stays readable. Use distinct outlines and symbols for attack, move, retaliation, gate and blocked cells.
- [x] Battle stack details, spells and combat controls. Only move Retreat and Surrender away from routine combat actions.
- [x] Auto-combat, battle report and combat settings (ADR-684). Align both armies’ losses in rows and show rewards and the next action. Explain when players can resume manual control. Keep battle speed and animation controls separate from strategic settings.
- [x] Tooltips, context menus and information windows (ADR-685). Show short tooltips in the status bar. Anchor larger information windows beside the control. Use one consistent inspection gesture and offer a way to keep details open.
- [x] Apply [compact controls](../docs/design/presentation.md#compact-controls) in agent instructions, playtests and UI reviews (ADR-691).
- [x] Show exclusive game choices with pressed icon buttons and keep the chosen formation distinct from a preview in a narrow grid (ADR-692).
- [x] Unify selection and highlight rims in the player's colour, with beige as the fallback. Check thickness and glow across the UI (ADR-697).
- [x] Apply Marketplace 06 and Exchange 07 to the resource tiles, quote, transfer groups and swaps (ADR-697).
- [x] Apply Quests 08 and Replay 09 (ADR-698).
- [ ] Test the [Move study](../docs/papers/game-ui-review-2026-12-20.md#move-reference) and alternative map level selector separately.
- [x] Fix Exchange's duplicate instruction and outline the receiving backpack once. Check both directions, the hovered slot, split and Undo.
- [x] Apply both save improvements (10), selectable consequence rows (11) and reports sized to their contents (12). Preserve the [text references](../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) (ADR-699).
- [x] Apply the shared beige, both metal finishes and Hall placeholders (13). Keep restrictions visible on compact war machine slots (14) (ADR-699, ADR-700).
- [x] Remove nearby duplicate titles and shortcuts, starting with Quick combat and Split. Check that the warning or refusal stays visible (ADR-694).
- [x] Apply [battle control decision 01](../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) to Retreat, Surrender and Wait. Check Quick combat recognition at play size (ADR-694).
- [x] Apply [town decision 02](../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) to the recruitment icons and match both bulk buttons to the town service grid (ADR-695).
- [x] Apply [army decision 04](../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) across hero, exchange and town. Check One against Singles and Dismiss stack against Dismiss hero, in a row and in the two-column grid (ADR-696).
- [ ] Apply the accepted game interface art directions and shared rules (ADR-575, ADR-576, ADR-691) as the screen proposals are approved.
- [x] Zone atmospheres, seeded template choices, painting and live preview (ADR-574)
- [x] Rolling terrain, meadow colours, blended ground boundaries and wet shorelines (ADR-573)
- [x] Terrain-specific light and dark patches on adventure land (ADR-589)
- [x] Distinct patch shapes for each adventure land surface (ADR-591)
- [x] Correct lighting on mirrored scenery in the game and editor (ADR-594)
- [x] Animated hero selection by faction pair in the owner's colour (ADR-595)
- [x] Meandering rivers with recessed beds, shoreline scenery, whitewater, springs, pools and fords (ADR-598)
- [x] Curved roads with shaped beds, regional shoulders, ruts, worn paving and wider junctions (ADR-572, ADR-600)
- [x] Scenery drawn as its models by ground family, the nearest family standing in; the owner's 24 rocks and 8 dead trees in (ADR-429)
- [x] Environment prompts one file a category in `environment/`; walkable ground clutter prompts, the five shared pieces and three or
      four of each terrain's own (ADR-441)
- [x] The ground clutter's models in the view: the nature packs' grasses, flowers and reeds chosen per terrain and square, the
      pebbles and bones from the earlier models and the packs' remains (ADR-554)
- [ ] The rest of that art: the Bestiary's 20 hero portraits, the bridges, the scenery but the rocks and dead trees, obstacles, debris and materials
      (ADR-245, ADR-426, ADR-428, ADR-429); then the views that use them, and views for the art already drawn: the creature
      backdrops and the screen backgrounds (hero, kingdom, tavern, marketplace, loading, victory, defeat, battle result)
- [x] Melee direction in battle: the side to strike from by the pointer's place in the cell (8 sides), the stand cells highlighted (ADR-204)

### Town screen overhaul (ADR-246; [plan](../docs/papers/town-screen-plan.md), questions TOWN-14 … TOWN-23 answered)
- [x] Step 0a: answers to TOWN-14 … TOWN-23 (ADR-291, ADR-292)
- [x] Step 0: the greybox shell of the new screen (`--town-screen=new`); Haven's style frame and the look-dev spike (ADR-294; the
      budget numbers on the reference PC and the Deck still to measure)
- [x] Step 1: UI foundation: fonts, nine-slice frames, `CostLabel`, `SliderDialog`, the swap and spread commands, `ArmyBar` (drag,
      split, swap), `CreatureCard`, `BuildingTile`, hotkeys and focus order (ADR-294; the owner picks one of the two font pairings)
- [x] Step 2: core read models and the TOWN-17 rules (Recruit all, Upgrade all, dismiss, rename, rumours, any-pair trade, sending to
      teammates); the windows over a 2D main screen (Hall, Recruitment, Mage guild, Tavern, Marketplace, Blacksmith, Fort, Caravan,
      the rest); the bars; previous / next town; `TownPanel` to the harness only (ADR-296)
- [x] Step 3: the 3D town scene in greybox for the eight playable towns: plots and their states, streets and walls, camera, hover and
      pick, construction scene, arrival, loading ahead, budget (the budget's measurement on the reference PC and the Deck still to do)
      - [x] Task 1: `TownScene3D` behind the bars, plots from the layout scenes, greybox blocks, hover and pick; Haven's layout (ADR-297)
      - [x] Task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game (`game-town-layouts`), the painting as the sky (ADR-300)
      - [x] Task 3: plot states (scaffolding, citizens' homes), walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (ADR-301)
      - [x] Task 4: the camera: turned ±25°, zoomed in two steps, easing toward a building behind its window (ADR-302)
      - [x] Task 5: hover and pick: the bronze outline, name and state, unused land picked, the ring of plots, "Show in town" (ADR-304)
      - [x] Task 6: the construction scene: the building rising through its scaffolding in dust, by the speed setting (ADR-304)
      - [x] Task 7: arrival and loading: the fade through black into the hero shot, the layout loaded ahead on a route or at the turn's start (ADR-306)
      - [x] Task 8: the budget overlay (F3, `--budget`), the budget set from the greybox towns at 1440p, a layout's resources let go (ADR-308)
      - [ ] The budget measured with `game-town-budget` or F3 on the reference PC at 1440p and on the Deck (ADR-308)
- [ ] Step 4: Haven and Inferno in full art, light, life, sound and music; Hall pictures; the Deck preset
- [ ] Step 5: Sylvan, Academy, Necropolis, Dungeon, Stronghold and Bestiary in full art
- [ ] Step 6: controller pass, UI scale, the goal building; the plan's target list ticked

### Adventure HUD redesign (ADR-309; [plan](../docs/papers/adventure-hud-plan.md#plan), HUD-1 and HUD-2 answered in ADR-317; closed)
- [x] Step 1: the decisions recorded (ADR-309); the two open points moved to HUD-1 and HUD-2, answered (ADR-317: the notice cards,
      a card waiting for its player's turn, a lost town or hero on the status line)
- [x] Step 2: core models (layout mirrored flag, UI scale, hero card, town build state, descriptions by ownership, route days, hotkeys)
      - [x] The fully built rule (`BuildingTree.IsFullyBuilt`) and the route's end action (`AdventureCursors.RouteEndOf`)
      - [x] The layout as a mirrored flag (`LayoutSettings.Mirrored`, `HudArrangement`; older layouts load as the default or its mirror;
            the side panel follows it) and the UI scale (`InterfaceSettings.UiScalePercent`)
      - [x] The hero card (`HeroCard`) and the descriptions by ownership (`MapDescriptions`)
      - [x] Route days (`RouteDays`), the hotkey table (`AdventureHotkeys`) and End turn's question (`EndTurnCheck`)
- [x] Startup graphics and sound settings, muted debug defaults, complete war machine icons, contextual cursors and pickups timed to arrival.
- [x] Show FPS automatically in debug builds of the game.
- [x] Share scenery geometry across terrain finishes and wall lengths (ADR-579). Keep fog of war independent of the map colour grade.
- [x] Step 3: the HUD rebuilt on the flat theme (the town list's build mark, the replay bar's icons and the level
      icons on Switch level already in)
      - [x] The top resource bar (`ResourceTopBar`) and the status bar's subject and detail
      - [x] The turn banner and timer pill, the minimap's caption, zoom buttons, frame and pictograms, the hero and town lists
      - [x] Pan the adventure map smoothly within and across tiles by dragging on the minimap.
      - [x] Show relief, paths, clustered strategic symbols, remembered sites and the clipped camera frame in both minimaps (ADR-633).
      - [x] The bottom row (hero card, army strip, 2×5 action grid, End turn's hourglass and question), the route's day colours and arrival status
      - [x] Use square army slots when all seven fit beside the other adventure controls (ADR-653).
      - [x] D1 route wisps and terrain-aligned V2 action markers (ADR-581)
      - [x] Adventure map readability guidelines and rendered review checklist (ADR-582)
      - [x] Hero and guard visibility, grass blockers, pickup silhouettes and road contrast (ADR-583)
      - [x] Sixteen pickup models, artifact tier effects and caption cleanup (ADR-587)
      - [x] Optional object labels at explored entrances, including on hover (ADR-602)
      - [x] Animated campfire, faceted sulfur, polished coins and glassy crystal pickups
      - [x] Resource piles share mine animations and collectables glow softly under the fog mask (ADR-615)
      - [x] Individual map models for all 117 catalog artifacts with shared inventory colours (ADR-592)
      - [x] Four strength tiers including Treasure and a separate green set colour (ADR-596)
      - [x] The map's hover card, the question card with its picture, notices with Continue, the dim behind questions and the pause card, the chat by the town list
      - [x] The replay bar's day slider; the army strip cut with a fade on narrow screens; the UI scale on the Layout tab, applied
- [x] Step 4: checked at every target size, UI scale and mirror (the scale lowered on small windows; under ~1,000 px of UI width the
      action buttons move up above the row and the army strip takes their place, ADR-315)
- [x] Step 5: the painted pieces (icon sheets 30–33 cut into `textures/ui/icons/`; the 17 question pictures in
      `textures/ui/questions/`)
      - [x] The HUD's frames drawn by a shader instead (ADR-310): panels, slots and buttons; the panel opacity on the Layout tab
      - [x] The same frames for every window, dialog, tooltip, card and button of the game; the rest of the theme in its grey (ADR-311)
- [x] Step 6: the battle HUD's mockups drawn, a decision table with recommendations, the restyle planned
      ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)); the owner's decisions are its step 1

### Battle HUD restyle (ADR-314; [plan](../docs/papers/battle-hud-plan.md#plan))
- [x] Step 1: the owner's decisions recorded (ADR-314, 2026-11-26)
- [x] Step 2: Core: the attack estimate (kills as a range, the return blow named), the battle's hotkey table, the spell book's rows with
      the warcries, the opponent hero by Scouting, the combat settings, the stack panel and the result's summary
- [x] Step 3: the HUD rebuilt in the bevel frames, the 4 × 2 action grid with Combat settings and Menu
      - [x] `BattleHudLayout`, the side and round plates, the timeline, the stack panel, the action grid, the spell book and combat
            settings windows
      - [x] Show square battle timeline slots when the full order fits (ADR-657).
      - [x] The log growing on hover, the chat's place, the status bar's prompt and estimate (`BattleHoverLine`); deployment and the
            result windows (`BattleLossRow`, the field dimmed); the narrow form, the replay viewer and the LAN wait
- [x] Step 4: checked at every target size and UI scale; battle smokes, a LAN battle, the budget
- [x] Step 5: the painted pieces and the battle part of presentation.md
      - [x] The bevel shader's divider, the cut icons on the buttons, the stack panel's and mana's icons; sheet 34 written, generated
            and cut
      - [x] The battle part of presentation.md: its battle screen section

### Hero and exchange screens (ADR-407; [plan](../docs/papers/hero-screen-plan.md#plan), HXS-1 … HXS-13 answered)
- [x] Show male and female Might and Magic paper dolls behind the original artifact slots on both screens (ADR-701, ADR-704).
- [x] Bring the feet closer together and leave empty artifact cells blank (ADR-707).
- [x] Give both Magic robes tailored openings and fit all four figures to adult proportions (ADR-708).
- [x] Stack war machines above miscellaneous artifacts and enlarge the hero figure (ADR-710).
- [x] Separate the two groups and share their layout with both exchange heroes (ADR-712).
- [x] Place actions beside the boots and let players inspect both spell books in exchange (ADR-714).
- [x] Step 0: the owner's answers to HXS-1 … HXS-12 and the rarity tints (ADR-407); the mockups are optional
- [x] Step 1: Core: the army arrangements, artifact and machine transfers, the exchange's revert, dismissing a hero, the stat sources,
  artifact compare and rarity (`ArrangeArmyCommand` with `ArmyArrangements`, `TransferArtifactsCommand`, `UnequipAllCommand`,
  `GiveWarMachinesCommand`, `RevertExchangeCommand`, `OpenTownExchangeCommand`, `HeroStatSources`, `ArtifactWearPreview`, `ArtifactOrder`,
  `ArtifactRarity`, `DismissHeroCommand` with `HeroDismissal`)
- [x] Step 2: the shared widgets: the army row's shortcuts and action strip (`ArmyBarGroup.Arrange` / `Dismiss` with
  `ArmyArrangementPreview`, `ArmyActionStrip`, also on the town screen's bottom bar, the split dialog's quick buttons), the artifact tile
  with rarity tints (`ArtifactTile`, `RarityMark`), paper doll, backpack grid and portrait card (`PaperDoll`, `BackpackGrid`,
  `HeroPortraitCard`)
- [x] Step 3: the hero screen on one page, with Dismiss hero (`HeroScreenPanel` behind `--hero-screen=new`: the columns, bottom row, hero
  strip and tabs, the drop marks, double click, slot filter and compare tooltip, the stat sources, level-ups and specialty, Dismiss hero,
  `HeroScreenKeys`, the focus order and the status bar's keys; `game-hero-screen`)
- [x] Step 4: the exchange screen with its spine; the exchange in a town (`ExchangeScreenPanel` behind `--hero-screen=new`: the mirrored
  panels, the spine greyed by `ArmyArrangementPreview` and `ExchangeTransferPreview`, `ExchangeScreenKeys`, the hover badges, Revert; the
  town screen's Exchange; `game-exchange`, `game-town-exchange`)
- [x] Step 5: checked at every size, mirrored and on the controller; the old screens and `--hero-screen` retired; the docs; the
  owner's layout notes (ADR-460, ADR-461)
- [x] The owner's second round on the reworked screen: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill
  groups, the backpack's scroll bar only when needed (ADR-463); army formations, loose and tight, with ARM-5's icon prompts (ADR-462)
- [ ] Step 5's leftovers: the high-contrast shot once the game has a high-contrast switch; a LAN exchange on two Godot processes
- [ ] Step 6: the sounds and the slot flash (the button icons of [icon-prompts.md](../docs/content/prompts/icon-prompts.md) army and artifact buttons, the artifact icons, slot glyphs and silhouette are in)

### Random map density ([plan](../docs/papers/map-density-plan.md#plan), ADR-417)
- [x] Step 0: the owner's answers to RMG-14 … RMG-22: every recommendation (ADR-417, 2026-11-29)
- [x] Step 1: density measures (`MapDensity`, `sim density`, the Seeds tab) and today's baseline (2026-11-29)
- [x] Step 2: free paths, obstacle fill and large scenery (`ZonePaths`, `ObstacleFiller`, ADR-416; 2026-11-29)
- [x] Step 3: treasure density, piles and guards (template format v11, `TreasurePiles`, pockets; ADR-418, 2026-11-29)
- [x] Step 4: new object families (map dwellings, spell boxes, signs; Seer's Huts; ADR-419, 2026-11-29)
- [x] Step 5: the map's monster strength on the new-game screen, the editor's Generate panel and `sim generate --monsters` (ADR-420, 2026-11-29)
- [x] Step 6: the eight shipped templates retuned to densities, the guard thresholds, the density target in `sim maps` and the Seeds tab; AI games before and after (ADR-422, 2026-11-29)
- [x] Step 7: four new templates (Three Crowns, Six Banners, Frostheart, Deep Roots), twelve in all (ADR-424, 2026-11-29)
- [x] Step 8: the view: scenery culled by square, ground clutter with its setting, the editor's timing on a dense 192 map, the large
  scenery's art prompts for the owner's review (ADR-425, 2026-11-29)
- [x] After step 8: mirrored zones keep their landmarks, the step 8 review's fixes, the walk bound's margin (ADR-427, 2026-11-29)
- [ ] The large scenery's art: the owner confirms the prompts' heights, then pictures and models (ADR-425)

### Editor overhaul (ADR-247, ADR-250; [plan](../docs/papers/editor-plan.md#implementation-plan), EDIT-1 … EDIT-12 answered)
- [x] Step 0a: answers to EDIT-1 … EDIT-12 (ADR-250: the proposals)
- [ ] Step 0: the owner's look at the workspace (the greybox was overtaken by the built editor, ADR-280)
- [x] Step 1: the shell: regions, tools as classes, the command registry with the menus and the toolbar (built: `EditorWorkspace`,
      `IEditorTool`, `CommandRegistry`, the history's steps and `UndoTo`, Problems / History / Output, the status bar, `IsDirty`, `FileService` with the file dialogs, recent files, the
      unsaved marker, autosave and crash recovery, `CommandPalette`, `PreferencesWindow`, the compact theme and placeholder icons,
      the Map / Template tabs; plan tasks 1 to 12)
- [x] Step 2: selection and editing (`MapSelection`, the Select tool with marquee, filter and multi-select, Delete, Move with its
      ghost, `MapFragment` with copy, cut, paste and duplicate, brushes with size, shape, line and fill, erase by kind, scatter,
      scenery rotation and mirroring (map format 43), resize / crop / shift, stamps; plan tasks 1 to 10; ADR-251, ADR-252)
- [x] Step 3: browser, inspector and map content (the browser with categories, search, favourites, recent, stamps and thumbnails;
      the inspector in sections with jump links, multi-edit and picture pickers; the map settings window; rumours, allowed factions,
      object names, custom heroes (map format 44); the Texts tab; the new-map wizard and the empty state; content picked from pictures
      everywhere; plan tasks 1 to 10; ADR-253 to ADR-259, ADR-281)
- [x] Step 4: minimap, go to, bookmarks, layers and overlays, fix-its, the fairness report, play-test from the editor (the editor's
      camera with framing and bookmarks, the minimap and Go to, layers, the map analysis in the core, the overlays, fix-its, the
      fairness report and the exports, play-test with cheats; plan tasks 1 to 8; ADR-260 to ADR-267)
- [x] Pan smoothly from the editor minimap while keeping the chosen point centred between the panels.
- [x] Step 5: the template workspace: undo, zone cards, multi-select and copy, presets, mirror tools, preview, Generate many
      (template undo, the template's files, the graph's cards, grid and align, multi-select and copy, mirror tools, the full inspector
      and zone presets, the preview and Generate many; plan tasks 1 to 8; ADR-268 to ADR-274)
- [x] Step 6: F1 help, sample maps, UI scale, shortcut editor, performance on 256 × 256, a scripted first use, the plan's target list
      ticked (the shortcut editor, F1 help, sample maps, UI scale and contrast, the timing on 256 × 256, the scripted first use and its
      fixes, the close with a key and a status-bar hint for every tool; plan tasks 1 to 7; ADR-275 to ADR-280)
- [ ] The first-use test with a person: a playable two-player map in 15 minutes, without a manual (the target's "Direct", ADR-279)
- [x] The plan's check (ADR-282): side bars with a button per panel, one panel per region under a header, the compact tool palette,
      the scroll bar's room kept (a hang at some widths), Find (Ctrl+F), Go to by id, the orthographic top-down view, the icon prompts
      for what had none
- [x] The Measure tool (U, ADR-283): the game's route between two clicked tiles drawn by day, its steps, points and days for the
      movement points picked
- [x] Context menus from the command registry (the map, a browser entry, a panel) and the Object tool's random variant and road
      snapping (ADR-286)
- [x] The other level ghosted in the map view (View > Ghost the other level, with the minimap) and the height brush's falloff
      (ADR-287)
- [x] The editor icons of sheets C4, C7, C12 and C13 drawn and cut
- [x] The editor app's `Main` as composition and input mapping only: its commands, menus and windows in one composer per area
      (ADR-288)
- [x] The plan's second check (ADR-290): gate links drawn as arrows, Escape drops the selection or the tool, a problem's click selects
      the culprit, the fairness numbers in the background, the Monster and Hero tools' ghost, the owner on the status bar, Test on the
      toolbar

### Platform and art
- [x] Built: speed settings (ADR-095, UI-1)
- [ ] Platform pass: Linux/Steam Deck builds, controller-friendly UI, Deck performance budget (ADR-034)
- [ ] Look-dev spike: one terrain biome + one creature + lighting setup, to lock the visual target and budget
- [x] Smooth fog (ADR-099, ADR-176, ADR-179): a soft fade from the visible to the hidden area; objects half under the fog show their explored part
      correctly (rendering only, the rules keep cell-by-cell visibility), opening as the hero walks
- [x] Add Parchment alongside Dark and sunlit Clouds, with slate-blue remembered land and dated sightings under Refog (ADR-636).
- [x] Give Dark the Celestial Abyss sky with drifting dust, filaments, veils, violet nebulae, layered stars and occasional meteors.
- [x] Terrain (ADR-183): heightmapped landscape, one mesh a level, with a splat shader and blended biome transitions (by height, ADR-200); the grid only as an
      overlay, a setting (off by default in the game, a "Grid" box in the editor)
- [x] Relief in the map (ADR-181, ADR-182, [plan](../docs/papers/relief-plan.md) steps 1–2): per-corner heights in 1/8 cell widths, the terrain
      height table, map format v39; older and code-built maps get their terrains' blended heights; read by nothing in the rules
- [x] Relief in the generator (plan step 3): terrain heights blended over ~3 tiles, seeded noise (none on shallow water and ice, dunes on
      sand), ground levelled under objects; generator version 10
- [x] Relief in the 3D map (plan step 4): the ground mesh, objects, heroes, paths, the grid overlay and the fog at the ground's height;
      picking a tile on a slope
- [x] Relief in the editor (plan step 5): raise, lower, level and smooth; "Heights from terrain"; "Auto height"; levelling on placement;
      clamped to the limits, undoable
- [x] Water and cliffs (ADR-478): a water surface over shallow and deep beds, cliffs rising from the walkable ground with crags, lakes as
      water on random maps, the walkable ground shown smooth; map format v48, generator version 23
- [x] The cliff picture (`cliff.png` and its maps, ADR-478)
- [x] The lake bed picture (`lake_bed.png`) and the water surface's waves (`water_normal.png`, ADR-478)
- [x] Eight water shader presets, with travelling crests and broken shoreline foam on temperate and tropical water
- [x] Generator v34 and the shared game and editor view select water by shoreline terrain and scenery (ADR-580)
- [ ] PBR models for heroes, creatures, towns and map objects; fog/volumetrics
- [x] UI theme (ADR-191): dark slate and bronze; the HoMM-style side panel (minimap, lists, actions) on the right or left, or off; the
      status bar (ADR-186)
- [x] Audio system (ADR-486): event-driven effects, music by screen, ambient beds by the ground, the Sound tab's five volumes; stand-in
      sounds made in code until files arrive in `audio/`
- [ ] Audio files: the effects, the moods' music and the ambient loops (`audio/README.md`); faction town themes
- [x] Motion and atmosphere (ADR-485, ADR-487 … ADR-489): eased hero walks and a gliding camera; spell bursts, sparkles, dust, smoke,
      fireflies; SSAO, valley mist, a colour grade by the ground, bloom, cloud shadows; wind sway, lapping water, birds, banners; the
      week's light (dawn on day 1, dusk on day 7)
- [x] End-of-game summary and records (ADR-490, ADR-491): weekly army, gold and territory graphs and a statistics table; 20
      achievements and the lifetime statistics under Leaderboard
- [x] The spell book as an open book (ADR-493): leather, parchment and gilt drawn in a shader, category tabs (world map, offensive,
      buffs, debuffs, summoning), eight chapter bookmarks (every spell, six schools, warcries), ranks on a badge; one book for the map, the
      hero screen and the battle; the mage guild keeps its look
- [x] Spell book art: the twelve painted pieces of spellbook-prompts.md (`textures/ui/spellbook/`, imported with mipmaps)
- [x] Spell icons for the 66 spells without one (prompts SPL-13 … SPL-30 in spell-icon-prompts.md): all 102 in (2026-12-06), every school
  on its dark backdrop (Chaos's SPL-9 and SPL-10 and Death's and Shadow's sheets redrawn, the better of each second take kept)
- [x] Shader warm-up (ADR-494): every way the world draws something drawn once out of sight as a game begins; no pipeline compiles in
      play (`--pipelines` measures it)
- [x] Localisation pipeline (ADR-496): keyed text tables in Core per language, Godot's `TranslationServer` fed from them, a Language
      setting, the pseudo-language; the main menu, the game menu, the end screen, the leaderboard and the achievements moved
- [ ] Move the other screens' lines to the text tables, screen by screen (the new-game and setup screens, the HUD, town, hero and
      battle screens, the editor), then `InfoSheets`, the refusals and the prompts (ADR-471, ADR-496)
- [x] Automated AI-vs-AI balance (ADR-495): `sim balance` plays every faction pairing from both seats; win rates with 95 % intervals
- [ ] Look into the first balance run's findings (ADR-495): Necropolis weak (21 % of decided games on duel), the second seat's edge
- [x] Creature worth by fights to the end (ADR-507): tiers 1–3 of the playable towns scaled down to tier 4 at 2.5 per tier, upgrades ×1.15 (never below their base), growth in range, the Inferno tier-4 lines swapped; `sim worth`
- [x] Tier-4 growth 2 and 2.5 with a half growth (ADR-509), the lines and upgrades tuned to ADR-507
- [ ] The rest of ADR-507: tier 5 (×1.3–1.45); the seven ability upgrades over ×1.15; slow tier-3 walkers in same-tier fights
- [x] The owner's combat roles (ADR-513): 44 creatures' shots, throwers without the melee penalty, three shooters made melee, placeholder
      spells; a creature caster picks among its spells (ADR-514); magic channel (Familiar) and blinding attack (Unicorn) (ADR-515)
- [ ] Re-measure fight values and growth for ADR-513's new roles (`sim worth`, ADR-507); the owner's own spells for the placeholders

## LAN multiplayer (ADR-088, ADR-098; before 1.0, after the Phase 3 and 4 exits)
- [x] Network layer (ADR-192): host and clients over the LAN (TCP); clients send commands, the host runs them and plays the computer
      players (MP-1)
- [x] Per-player view (ADR-193): a client starts from the map's static content; the host sends each client only the events it may see (fog);
      the client keeps a partial copy of the state for its views; under the fog stays as last seen; both sides see a whole battle, others
      its result (MP-3, ADR-099)
- [x] Lobby (ADR-194): LAN discovery and typing an address, map or random map with its options (ADR-086), colours, computer players;
      text chat (MP-1). The simultaneous first week's switch is shown, off, until that item
- [x] Battles between two remote humans, each side live (ADR-195); a player who drops out (pause, the host lets the computer take over or
      waits for a rejoin) (MP-1)
- [x] Saves (ADR-196): the host's save loads in multiplayer, single player or hot-seat; a client's save (the whole record, sent by the host)
  loads in single player; replays are the host's record (MP-3, ADR-099)
- [x] Start zones in the map (ADR-197): the generator writes them, the editor paints them, validator (touching, overlapping, no start town);
      map format bump (MP-4, ADR-099)
- [x] Simultaneous first week on maps with start zones (ADR-197): conflicts (entering another start zone, touching an object another player touched
      that day, seeing another player's hero) discard the day for everyone, which is played again turn by turn (MP-2, ADR-098)
- [x] The turn timer in multiplayer and in simultaneous days (ADR-198): one timer, the day ends when all have ended their turn (FLOW-3, MP-2)
- [x] Arena maps in the lobby (ADR-199): day 1 hidden by each player's own view, turn by turn or simultaneous with start zones; the shipped
      arenas have start zones; "Play again" for all (ADR-100, ARN-1)

**Exit**: two players on two computers play a random map from the lobby to the end, save it and load it again.

## Tournament mode (ADR-366; [plan](../docs/papers/tournament-plan.md#plan), TRN-1 … TRN-9 answered)
Two players build up apart, each in a cut-off zone against the neutrals, for a length chosen at the start; then their heroes fight one
battle with no retreat or surrender, and its winner wins. Lengths: 1–14 days, then whole weeks up to 12. It is played against the computer, hot-seat and over the LAN (every day at once).
- [x] Step 0: the owner's answers to TRN-1 … TRN-9 recorded in ADR-366 (2026-11-27)
- [x] Step 1: Core rules:
      - the switch, the length option (1–14 days, 3–12 weeks) and the format bump (v45); the map's checks and the start's refusal (done);
      - the game flow: the battle on day N + 1 before any turn, shared with the arena's as the deciding battle; conditions ignored; never
        ranked (done);
      - the battle's own rules: no retreat or surrender, neutral ground, the coin toss, the hero's army only; the endings (done);
      - isolation: sight and spells clipped to the zone, per-player taverns, the Grail and artifact rolls per zone, no trading (done);
      - `TournamentTests` (done).
- [x] Step 2: Random maps and validation:
      - tournament templates, their validator and the generator's tournament (two players, each part connected inside, none between
        them; the rules, one hero, each part as its player's start zone; template format v10) (done);
      - the mirrored Twin Vales Small, Twin Vales and Twin Vales Large, checked by `sim maps` (done);
      - the map validator's checks for hand-made maps: a start zone each, no way between them, a much richer zone warned of (done).
- [x] Step 3: Simultaneous days:
      - every tournament day before the battle at once on the LAN, always: the lobby has no switch for a tournament (done);
      - per-player battle and question slots on every simultaneous day (any LAN game's first week and an arena's day 1 too, TRN-7);
        a LAN week replayed exactly (done).
- [x] Step 4: The computer:
      - its zone played for the deadline: no enemy looked for, the hero kept within a walk of home and out of costly fights in the last
        days, mines and buildings weighed by the days left, the last days' gold on the army, the last day's army gathered into the hero
        (Town Portal home when out of reach) (done);
      - `sim game --length` and the champions' armies at the battle; the median army at the battle 3–22× the old AI's (done).
- [x] Step 5: The game app:
      - the Tournaments tab with the length stepper and the two players; the calendar's countdown and the last day's notice; "Hero 1/1"
        and the taverns' reason; no Thieves' Guild or sending; smoke `game-tournament-setup` (done);
      - the battle without retreat or surrender, the result screen; smoke `game-tournament` (done);
      - the hot-seat hand-over: each person's turn behind a screen until they take it, the clock still meanwhile (done)
- [x] Step 6: The editor: the Tournament switch, the validator's problems and fix-its, the template inspector's flag
- [x] Step 7: Seen in Godot against the computer (smokes `game-tournament`, `game-tournament-week`), hot-seat
      (`game-tournament-hot-seat`) and on the LAN (two processes on one computer); 120 AI runs, every one to the battle; the rules in
      victory-and-modes.md and the plan turned into the report. Fixed: the computer's battles shown to the person, the final battle not
      opening on a LAN client, the host telling of the other's battles

## Phase 6: Story campaign
- [x] Prologue / tutorial: one small map, Haven against neutrals and a Necropolis vanguard, hints through the map events, a "Hints" setting; playable from the main menu as "Prologue" (ADR-116, ADR-118): Border Watch's first map, its lessons as hint messages (map format v47), "Hints" in the settings (ADR-474)
- [x] Scenario chaining and hero carry-over (ADR-241): campaigns of maps won one after another, carried heroes and campaign variables, campaign
      files, saves that go on with their campaign, the sample campaign Border Watch
- [x] Dialogue and campaign triggers (ADR-242): dialogues, ending the game from an event, captured and battle events (map format v42)
- [ ] A campaign editor (campaign files are written by hand), cutscenes, per-map starting bonuses (ADR-241)

## Code health (ADR-226; what the refactoring plan left, [plan](../docs/papers/refactoring-plan-2026-11.md))
- [x] LAN hardening (ADR-228): at most 8 joined players wait in a lobby without a colour; 5 chat lines in 10 seconds a link; sends
      queued and written in the background (closed after 30 seconds without progress or 128 MB waiting); the record interval per colour
- [x] Schema hash (ADR-229): the field walk stops at the first base type outside Domain, named only; enums hash their names and numbers.
      Found on the way: a TCP link idle for 30 seconds was dropped on its next send; a link now reads and writes on threads of its own (ADR-230)
- [x] `GameSession.ChangeStamp` counts a LAN client's view writes; `FogOfWar.SightOf` hands out a copy (ADR-236)
- [x] Game app `Main` policy moved out (ADR-231): `AutosaveSchedule`, `GameRematch` (the seed a parameter), `SavedGameStart`,
      `LanAddress` / `LanListing` / `LanAccept`, `ReplayViews` and the diverged replay's recovery in `ReplayController`, `MapFocus`
- [x] Main-menu "Continue" falls back to the newest save that loads and names the ones passed over (ADR-232)
- [x] `EventsPanel` refreshes through a `RefreshScheduler`, once for a burst and not while its tab is hidden (`OnlyWhileShown`, ADR-232)
- [x] Every smoke scenario plays with a seed of its own (its entry's, else one made from its name; `-Seed` overrides); `game-battle-control`
      passes with it and with seeds 1–6 (ADR-239)
- [x] AI tuning numbers left inline are `AiWeights` (15 more, ADR-232); `AiWeights.With` refuses negative values
- [x] The map-event action type switches in Domain moved into the handlers; a test checks a reward with an amount overrides `Fix` (ADR-237)
- [x] Map-event `Answer` / `ChooseArmy` through `DecisionSteps.TakeDecision`; `PandorasBoxOpened` no longer carries the box's event
      for `MapEventService` to run (an event used as a request, ADR-214; ADR-238)
- [x] `CheckRefusals` read once from a runtime switch; `Cartographer.Buyers`, `ArtifactMerchant.Stock`, `SkillSchool.Lessons` read-only,
      and a test for every map object (ADR-239)
- [x] Typed content ids (ADR-243): creature, spell, artifact and building ids are types of their own; the file formats are unchanged
- [x] Skills, roster heroes and town types as typed ids too (the pattern of ADR-243; ADR-468)
- [ ] From the review, never planned: `InfoSheets` returning structured lines, not English text: with the move of the screens to the
      text tables (ADR-471, ADR-496)
- [x] Small (ADR-232): the views hold the game's `GameDirector`; the map chat's place as `UiTheme` tokens; a prison tracked by the
      "release hero" handler (`Track`); `IScenarioConditionHandler`'s comment

## Code health, third review ([plan](../docs/papers/code-health-plan-2026-11-29.md))
- [x] Phase 0 bugs B1, B2, B3, B5 (ADR-431): a defeated player's garrison heroes leave; undoing a hero type keeps its spells; the battle
      AI's return-blow estimate is the engine's and never waits for a free hit on a blinded stack; user files written whole (`AtomicFile`)
- [x] B4 and the reported items (ADR-432): the LAN host reads only messages that hold what their type says, cleans a joining name and
      closes only the link a failure comes from; undo, the object checks, placing an entry, the altar's events, the editor's flags and
      Players tab, the threat map's reach (border posts, Quest Gates, a guard beaten)
- [x] A speed baseline on a dense map (the plan's Baseline): AI turns on 144² two-level maps, generation at 256², the editor at 256²
- [x] The game's frame time with hot-seat switching on a dense map: `tools/perf-game.ps1`, a real-time run like `perf-editor` (ADR-472)
- [x] A hot-seat smoke scenario where both players know the same objects, so a switch keeps and reuses them (`game-hot-seat-shared`;
      `perf-game.ps1 -Map tools/smoke/quests.ewmap.json` counts the objects kept, ADR-472)
- [x] Phase 1, the core (ADR-436): the AI's target list and exploring, hero and object lookups, caravan reach, town lines, creature
      capabilities, cover and placements, a stack's controlling side, zone tiles; every digest, battle and generated map as before
- [x] Phase 1, UI and editor (ADR-438): the hero list, HUD, question card and editor panels refresh once a frame and not while hidden,
      the editor's selection and moves by id and in sets
- [x] Phase 1, Godot (ADR-439): selection overlays on kept MultiMeshes, replaced chunk meshes freed, the pick range kept, hidden
      levels wait, map view events while in the tree; checked with the smoke scenarios
- [x] Phase 2 (ADR-440): memory by object with a cell index, battle searches kept by what they read, the generator's flags grid,
      the LAN feed by dirty pieces, the town screen by parts, minimap cells, nothing blocking the frame; every output as before
- [x] Phase 3 (ADR-442 to ADR-448): owner changes as one step and event, one passability rule (the AI plays differently), one
      artifacts event and a lazy bonus, the bus dispatching on past a failure, the LAN's directions, caps and shape errors, six helpers
- [x] Phase 4 of the plan (the large classes): S1 the AI's target valuers (ADR-449), S5 the battle AI (ADR-450), S3 `GameState` in
      parts with an explicit acting turn (ADR-451), S8 the game app's composers and the battle's seats (ADR-452), S7 the UI's builders
      and parts (ADR-453 to ADR-456), S9 (ADR-457); every digest as before
- [x] Phase 5 of the plan: theme tokens for font sizes, least sizes and dimmed colours, with a ratchet test (ADR-459); near values unified (ADR-470)
- [x] Phase 5 of the plan, the rest (ADR-467): `HeroSetup` and `GameState` on `ContentCatalogs`, a ground problem a stretch, the undo
      history capped by bytes, the sim's usage from its commands; typed skill, hero and town ids (ADR-468); `InfoSheets` waits for
      localisation after 1.0 (ADR-471)
- [x] The complexity guardrail (CA1502 with a threshold, an architecture test for panels and kind switches; ADR-469)
- [x] Retire the old hero and exchange screens (S7; ADR-460)
- [x] A save and load smoke scenario (F5 / F9, the saved-game screen, Continue): `game-save-load` (ADR-472)
- [x] Smoke scripts that no longer found their buttons ("End turn"): game-dwelling-caravan, game-random-map, game-ember-march (ADR-472)
- [x] A LAN game in Godot after Phase 3 (the hero's bonus worked out on the client, messages by direction, discovery; ADR-445, ADR-447):
      host and client on one computer, the host found from the Multiplayer list, a walk, both turns,
      the client's hero screen and its save of the host's record (ADR-472)
- [x] The complexity ratchet lowered to 30 once Phase 4 was done; the 14 methods above it suppressed by name, split when next changed
      (ADR-472). The plan is closed: `InfoSheets` as structured lines goes with the localisation after 1.0 (ADR-471)

## Code health, fourth review ([plan](../docs/papers/code-health-plan-2026-12-11.md); six phases delivered, follow-ups below)
- [x] Phase 0, instruments (ADR-521): the exit leaks that failed the smoke suite; draw calls, memory and node counts in the perf
      reports with budgets; the simulator's counts pinned; the size ratchet, banned APIs in core, the guard and the agent's hook; the
      switch profiled by handler; the baselines in the plan
- [x] Phase 1, bugs and security (ADR-522 … ADR-528): B1 … B8 (the Undead Transformer, garrison heroes in conditions, the cursor
      under fog, object ids given once, typing kept in the Events panel), S1 … S6 (a client's host-only and no-op commands, paths
      from files, hostile files read strictly with `HostileFileTests`, template ceilings); a view's failure thrown after the log
      and the settle; digest version 4; the terrain swatches; finalizers run at quit
- [x] Phase 2, the frame (ADR-529 … ADR-536): on the 256² map 109–113 fps with the default settings (43 on 2026-12-11) and
      123–139 with the atmosphere off, a start of 5.4–7.1 s (10.8), a hot-seat switch of 222–279 ms at worst (1,840; the budget is
      400 ms); the objects from one unit mesh a shape, steep ground alone casting the sun's shadow, the splat shader's 2×2 tiles,
      the fog's reach, a graphics level (High, Medium, Low), the autosave a snapshot written on a task, the digest written into its
      hash, the editor's stroke redoing what it touches (1.5 → 32–42 fps), `tools/probes.ps1` and its timer
- [x] Phase 3, the core's hot paths (ADR-537 … ADR-542): `sim generate ffa-8 --size 256` in 2.4–3.6 s (5–9 s) with every map
      byte for byte as it was (searches on flat arrays, fairness beside the relief, the first two attempts side by side); a cost
      map asks a tile's rule once, no caravan search for a fetch the rules refuse; the battle's reach on arrays (24 battles
      allocate 136 MB, 600 before), an event publish that allocates nothing; G6's allocation tests; random maps made on a task
      with "Generating the map…" and Cancel, the validator only in the Problems panel; a player's memory of an object carries
      its look (`ObjectLook`); routes planned over what the owner remembers, the walk meeting the real map (`RouteMap`), the
      one rule change: the AI no longer plans through the fog
- [x] Phase 4, the UI's allocations (ADR-543 … ADR-546): one bevel material a kind with instance uniforms and a themed control
      looked at once a frame (opening the hero screen about 100 ms → 3–8 ms, an exchange action up to 529 ms → under 10 ms),
      one `NodeAdded` handler (`TreeWatch`); artifact tiles sharing their boxes with tooltips worked out when asked, the battle
      timeline built once a frame; the town screen's parts taking the town's buildings themselves (a build with the Hall open
      fills it once, or not at all when the construction scene plays), the town and hero lists waiting while hidden; G8's source
      scans (`UiSourceScanTests`: direct subscriptions, refreshes in burst handlers, styles made where they run again, the whole
      validator, literal English by file), nine offenders fixed, the rest listed
- [x] Phase 5, structure (ADR-567). Town windows, placeholders and battles split by responsibility. Shared editor and screen
      components, core read models, stricter scans, event contracts, analyzers and locked CI restores.
- [x] Review follow-ups (ADR-568). Hero ids in map format 50, initial garrison tracking, dig movement, save names,
      release archive checks, ordinal AI ties, numeric bans, compact seed gallery, reusable minimap and hidden drag handling.
- [x] Godot 4.8 .NET and SDK 4.8.0 across the three apps and shared libraries (ADR-569).
- [x] Correct resource overflow, Legion first stock and host command accounting (ADR-570). Verify backpack refusal and chronicle loss handling.
- [x] Preserve remembered gate links on LAN join and verify unseen exits remain hidden (ADR-570).
- [x] Verify quest routes and stages under fog (ADR-686). See the [review register](../docs/papers/code-health-plan-2026-12-11.md#quest-routes-under-fog).
- [x] Evaluate [full terrain materials](../docs/papers/map-detail-2026-12-21.md#terrain-materials) and retain live shading (ADR-734).
- [ ] Measure whether changing the town layout cache justifies the cost in play and in the editor.
- [ ] Continue the UI text ratchet, editor cancellation and long-operation work. Probe scheduling remains an owner choice.

## Code health, fifth review ([report](../docs/papers/code-review-2026-12-18.md))
- [x] LAN liveness, client saves and visibility, discovery and quick load (B1–B3, B7, B10, ADR-638)
- [x] LAN browser identity: collapse this computer's replies by game port without merging same-name remote games.
- [x] Command log, refusal checks, decision ordering and digest compatibility (B4–B6, B16, B17)
- [x] Battle casting and threat reach, artifact validation, arithmetic, ranking and record versions (B8, B9, B11, B13–B15, B18)
- [x] Editor gestures and the fourteen smaller correctness gaps (B12)
- [x] Path search on gated maps and hover from a cost map (C1, ADR-655), map video memory on leaving a game (M1, ADR-660)
- [x] Per-viewer projections and incremental view updates (A2, C2, ADR-666, ADR-690)
- [ ] Rendering (R1–R3), editor performance (M5, R4), Godot in CI (Q1, Q2), structure (A1, A3, A4)

## The owner's answers and notes of 2026-12-12
- [x] EVT-7 and CMB-14: a map event's Build skips a dwelling the 7-of-9 rule has closed, may give a second Capitol, and the
      validator warns about a Build it will skip (ADR-547); the battle AI weighs a creature's heal like a damage spell, so computer
      Druids cast Regrowth (0.02 → 0.5 a battle) on a wounded stack worth more than their shot, `sim battle` counting the
      creatures' casts (ADR-548)
- [x] AI-1 (ADR-549): the adventure AI's targets and the guards it weighs from its player's memory (an object never seen is no
      target, a guard out of sight counts as last seen); refog games as long as before
- [x] MAP-39 (ADR-550, ADR-551): fairness rules in the template (each measure enforced, advisory or off; template format v12; the
      template inspector's rows; advisory notes on the new-game screen, the Generate tab, the preview and the Seeds tab; Eight
      kingdoms' treasure advisory) and small gaps repaired before an attempt is thrown away (treasure amounts, mine swaps, guard
      counts; generator v27): over the plan's 190 maps 1.71 attempts a map before, 1.33 after (Six Banners 3.75 to 1.55 a seed)
- [x] CONT-8, the models' weight (ADR-552): `tools/model-textures.py` makes each textured model's light copy (`256/`, pictures at
      most 256 px; the full set at most 1024); the graphics level's Medium and Low draw it, High the full set; the editor's Model
      textures preference; the scenery's textures 117–125 → 8–15 MB of video memory
- [x] The owner's UI notes (ADR-553): a shot's damage share beside the shoot cursor (`ShotFactor`), the town list's green check
      mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (silver only for an
      empty slot)
- [x] The nature packs (ADR-554, ADR-555): 286 models the owner generated with ChatGPT (trees, dead trees, shrubs, obstacles, plants, remains, giant
      skeletons, hamlet buildings) catalogued by terrain in `scenery-models.csv`, each on several terrains; every piece turned and
      sized ±10 % from its tile (front-facing ones ±45°), large ones 18 % larger; the old trees and plant clutter dropped; the
      generator's like-by-like scenery and caps a fill (skeletons 1, hamlet buildings 3; generator v28); Ember March, Towns,
      Frostfang Pass and Four Banners dressed with them
- [x] CONT-2 (ADR-556): the Behemoth line Medium (3×3); Large (4×4) only for the great dragons and the Bone, Ghost and Lich Dragon
- [x] RMG-23, piles by mines (ADR-557): 0–3 piles of a mine's own resource beside its entrance (20 / 40 / 30 / 10 %), each a day of
      its output, treasure but no band's pile; the template's "Piles by mines" switch (format v13); generator v29
- [x] A town layout kept a faction (TOWN-24, ADR-558): the memory setting (Auto, Keep more, Keep less) and `MemoryPolicy`; layouts of
      the factions at this screen kept by free memory and the 1 GB video budget; a loading panel for a layout not kept
- [x] CONT-4 (ADR-559): departures.md compares every system with HoMM5 and Olden Era instead of departing from HoMM3, with ten open
      twists for the owner
- [x] The village models (ADR-560): Medieval Hamlet II–IV (18 buildings) and Rural Equipment I–II (12 farmyard props), the catalog
      316 models; the farmyard kind (3 a fill) grows by the hamlet (the village group); a mirrored zone's copy and fill one fill for the
      landmark caps and a zone's seals another (a swamp start had 26 buildings); generator v30
- [x] The fells and backwater models (ADR-561): eight packs, 56 obstacles (the backwater, tor and treeline kinds) and 16 clutter
      pieces, the catalog 388 models; backwater models seated at the water's surface; the Tundra Stones as stony clutter of seven
      grounds; generator v31
- [x] The thin grounds' models (ADR-562): twelve packs, 74 obstacles (the scrub, shore, blight and graveyard kinds) and 48 clutter
      pieces, the catalog 510 models; every ground draws the clutter kinds its catalog pieces dress; the clutter always on the light
      texture set; generator v32
- [x] Models simplified and the owner's budgets (ADR-563): `tools/simplify-models.py` (gltfpack, 0.5 % error, goals by role and
      footprint) took 115 models from 1.65 M to 1.24 M triangles; leaf cards and two grassy clutter pieces left as made; the game 1,000
      draw calls and 2 M primitives, the editor 11 M primitives
- [x] Apply preset-specific [game video memory limits](../docs/technical/development.md#game-timing) and raise the [editor budget](../docs/technical/development.md#editor-timing) on both presets (ADR-724).
- [x] The ridges and red-rock models (ADR-564): ten packs, 72 obstacles and 24 clutter pieces for the wasteland, rocky ground, sand
      and the cursed lands, the catalog 606 models; the butte kind for the desert's red-rock formations; generator v33, its map within
      the budgets
- [x] The model tools in the repository (ADR-565): the packs' notes in `tools/model-packs/`, `tools/scenery-rows.py`,
      `simplify-models.py --keep` and `tools/compare-models.py`; what lies outside the repository and the agents' notes in development.md
- [ ] Left by them: the mines' piles unguarded (a mine's guard is its own stack) and a rare mine's day one unit; the 25–60 MB of video
      memory a town type opened held until .NET collects; no total video memory figure (Auto uses a fixed 1 GB); the town budget on the
      reference PC and the Deck in both memory modes
- [x] Regional landmarks and stone formations for all passable grounds (ADR-571). See Environment gaps for coverage.
- [x] Adventure guards and neutral creatures use painted meshes with idle motion (ADR-578).
- [x] Large scenery and mine models (ADR-571). Terrain variants, mine and deposit families, obelisk, ground scatter
      and darker grass. Smoke maps exercise the landmark models in the game and editor.
- [x] Ten shared landmark meshes with 5,186–8,710 triangles and 28 individual 1024 px finishes (ADR-579).
- [x] Share nine terrain and clutter meshes and three conifer profiles across 46 variants with individual 1024 px finishes (ADR-579).
- [x] Restore the 23 owner-selected terrain and clutter originals and preserve the other mesh bindings.
- [x] Reuse prepared ground plants during scenery reveal for matching files and wind settings (ADR-601).
- [x] Shared terrain and nature meshes for ruins, stone formations, springs, rifts, mine scenery, cypresses and gravel retain their catalog footprints (ADR-579).
- [x] [Static environment asset audit](../docs/papers/material-audit.md) and fixed deadwood comparison in Game and MapEditor.
- [x] Shared deadwood finish and geometry-only stump trial in both apps and tiers (ADR-584).
- [x] Staged conversion, ordered bindings and verified full and light export dependencies (ADR-585).
- [x] [Five paired finish trials](../docs/papers/material-waves.md) for broadleaves, stone, understory, timber and masonry, and moss (ADR-586).
- [x] [Stable plant variation, fitted scenery bounds and zoom-dependent shadow range](../docs/papers/material-range.md) in the two map views (ADR-588).
- [x] [Production batch and material library closeout](../docs/papers/material-closeout.md) with six dead trees, tiered export checks and dense-map shadow bounds (ADR-593).
- [x] Check shutdown for object and resource leaks in the game and editor material probe.
- [x] Large editor maps prioritize the visible area and resume per-level construction (ADR-670).
- [x] Rendered CI exercises pan, zoom, level switching and deferred terrain painting, then checks undo and terrain shader texels on both levels.
- [x] [Six local Godot 4.8 editor runs](../docs/papers/geometry-followup-2026-12-20.md) meet opening, paint and deferred-step budgets on the RX 7900 XT (ADR-670).
- [x] Rendered CI checks opening fog, zoom reveal, and the viewer's live, remembered and rediscovered Imp captions.
- [x] [Inspect slow zooms and winter scenery](../docs/papers/geometry-residency-2026-12-20.md#foliage-and-movement) across both detail switches.
- [x] [Compare High, Medium and Low](../docs/papers/geometry-performance-2026-12-20.md#graphics-presets) on the discrete and integrated GPUs before widening the geometry pilot (ADR-649).
- [x] Cull editor-only object batches, start-zone plates and fragments behind opaque docks (ADR-682).
- [x] Set [editor hardware requirements](../docs/technical/development.md#editor-timing) independently of the game. Support Medium and High only, targeting 120 FPS on the RX 7900 XT. Low-end hardware is outside editor support (ADR-705).
- [x] Add [regional ground plants](../docs/content/environment-gaps.md) on six sparse grounds and verify palm blades and discarded source hulls (ADR-554, ADR-717).
- [ ] Left by them: an event's Capitol without its six dwellings (ADR-291's are not a listed requirement); `ExploreValue` 900 to
      about 1,200 with `sim balance` (a trial shortened duels by about nine days under both fogs); a mirrored template's treasure
      and guard gaps not repaired, Three Crowns' mine gaps rarely repairable; the shoot-weak cursor still switching at a 4/8
      penalty and blind to Darkness (the fraction shows it)

## Development tools
- [x] Project skills for gameplay and balance, Godot playtests and asset intake alongside release packaging
- [x] Parallel smoke runs with bounded execution, isolated engine data on Windows and Linux, loader and shutdown fixes,
      resource leak checks and a named save/load check (ADR-566)

## Decided, to build
- [ ] A map garrison that changes hands reveals the ground around it to its new owner (ADR-520, MAP-38): the reveal, a fog test, the
      sim A/B, the golden games

## Risks
| Risk | Mitigation |
|---|---|
| Godot C# library limitations (scripts in referenced assemblies) | Phase 0 spike; code-first nodes; app-side wrappers for editor-attachable scripts |
| 3D readability on dense maps | Early camera and art-style prototypes; keep the 2D harness as the logic reference |
| AI complexity | Deterministic core + commands give headless simulation for AI tuning |
| LAN multiplayer: a client's partial view drifts from the host's state, or leaks what is under the fog | Only the host runs rules; tests that compare a client's view with the host's state filtered by fog |
| Random maps unfair or broken | Batch generation + automated validation/fairness metrics in CI; templates versioned like maps |
| Asset production cost | Look-dev spike early; buy/adapt PBR asset packs where the dark-fantasy style allows |
