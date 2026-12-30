# Eternal Wars documentation

Documents for people: how the game plays, what is in it, how the code works, and papers on past work. The project's working memory
for LLM agents (decisions, roadmap, open questions, the current focus) is in [memory-bank/](../memory-bank/README.md).

## Design: how the game plays (`design/`)
The game design document, split by mechanic. Start at the overview.

| Document | What it covers |
|---|---|
| [overview.md](design/overview.md) | Vision, pillars, core loop, platforms, non-goals; index of the design docs |
| [adventure-map.md](design/adventure-map.md) | Map sizes, terrain and movement, roads, map objects, neutral monsters, meeting heroes, gates, fog of war, map events |
| [ground-cover-plan.md](design/ground-cover-plan.md) | Six phases for plant communities, vegetation along paths and water, trailing litter, terrain shading, specialist habitats and motion |
| [heroes.md](design/heroes.md) | Primary stats, skills, levels, army, artifacts, mana, governors |
| [towns-and-economy.md](design/towns-and-economy.md) | Resources, buildings, the creature tech tree, growth, map dwellings and caravans, tavern, income |
| [factions.md](design/factions.md) | Town groups, playable and non-playable towns, rivalries |
| [combat.md](design/combat.md) | Battlefield, footprints, turn order, damage, cover, morale and luck, capabilities, war machines |
| [magic.md](design/magic.md) | Schools, spell levels, mana |
| [victory-and-modes.md](design/victory-and-modes.md) | Victory and defeat, game modes, game options |
| [random-maps.md](design/random-maps.md) | Templates and the random map generator |
| [tools.md](design/tools.md) | Map editor, 2D harness, headless simulator |
| [presentation.md](design/presentation.md) | Art direction, camera, UI, audio |
| [departures.md](design/departures.md) | Eternal Wars beside HoMM5 and Olden Era: where we differ on purpose, and why |
| [missing-mechanics.md](design/missing-mechanics.md) | HoMM3/HotA and HoMM5 mechanics we lack, with status and next candidates |

## Content: catalogs, lore and asset prompts (`content/`, `content/prompts/`)

| Document | What it covers |
|---|---|
| [lore.md](content/lore.md) | World premise, groups, the ring of towns and the sworn enemies (draft for review) |
| [hero-roster.md](content/hero-roster.md) | All 128 roster heroes by faction, the roster template and the war machines |
| [skills.md](content/skills.md) | Every hero skill and primary stat: effects per level, status, offer weights |
| [town-buildings.md](content/town-buildings.md) | Town buildings, the tech tree and every town's dwellings |
| [spells.md](content/spells.md) | Spell catalog: six schools, four levels, three ranks |
| [artifacts.md](content/artifacts.md) | Artifact catalog: slots, tiers, sets and lore |
| [shipped-maps.md](content/shipped-maps.md) | The hand-made maps that ship with the game: size, players and setting |
| [environment-gaps.md](content/environment-gaps.md) | The grounds that lack trees, shrubs, obstacles or ground clutter, and what each should get |
| [faction-art.md](content/faction-art.md) | The owner's key paintings of every town and the look they set per faction: setting, light, landmark, buildings, colours, what to avoid |
| [icon-prompts.md](content/prompts/icon-prompts.md) | Image-model prompts for the UI icons and the faction heraldry, as 2×2 sheets with shared style blocks and one detail rule per group; coloured, aluminium, or both looks paired on one sheet |
| [cursor-prompts.md](content/prompts/cursor-prompts.md) | Image-model prompts for the mouse cursors (menus, adventure map, battle) in both looks, paired on 2×2 sheets, and their hotspots |
| [spellbook-prompts.md](content/prompts/spellbook-prompts.md) | Image-model prompts for the spell book's painted pieces: leather, parchment, brass corners, gilded frames, the rank badge, ribbons, tabs, plaque, seal, page curl, flourish, mana crystal |
| [spell-icon-prompts.md](content/prompts/spell-icon-prompts.md) | Image-model prompts for the icons of the 36 most common spells, two 2×2 sheets a school |
| [artifact-icon-prompts.md](content/prompts/artifact-icon-prompts.md) | Image-model prompts for the icons of all 115 artifacts (combinations with their parts, set pieces together), the slot glyphs and the paper doll |
| [creature-icon-prompts.md](content/prompts/creature-icon-prompts.md) | Image-model prompts for the portraits of all creatures, one file a faction in `creature-icons/`, and their backdrops |
| [editor-icon-prompts.md](content/prompts/editor-icon-prompts.md) | Image-model prompts for the map and template editor icons: tools, commands, panel tabs, tool options, template zones and connections |
| [hero-town-icon-prompts.md](content/prompts/hero-town-icon-prompts.md) | Image-model prompts for the hero portraits |
| [town-picture-prompts.md](content/prompts/town-picture-prompts.md) | Image-model prompts for the town pictures of the adventure map's town list, walled and as villages |
| [ui-element-prompts.md](content/prompts/ui-element-prompts.md) | Image-model prompts for the screen backgrounds; the frames, buttons, slots and bars are drawn in code |
| [question-picture-prompts.md](content/prompts/question-picture-prompts.md) | Image-model prompts for the pictures on the adventure map's question cards, one for each kind of question |
| [puzzle-map-prompts.md](content/prompts/puzzle-map-prompts.md) | Image-model prompts for the puzzle map's faction pictures |
| [terrain-texture-prompts.md](content/prompts/terrain-texture-prompts.md) | Image-model prompts for the terrain textures of the adventure map and the battlefield |
| [town-model-prompts.md](content/prompts/town-model-prompts.md) | 3D-model prompts for the ten town types on the adventure map: format, style block, lore per town |
| [road-river-prompts.md](content/prompts/road-river-prompts.md) | Texture prompts for roads and rivers, and 3D prompts for the bridges |
| [environment-prompts.md](content/prompts/environment-prompts.md) | 3D and material prompts for map scenery, battle obstacles, walkable ground clutter, scatter props and their shared materials, one file a category in `environment/` |
| [map-object-prompts.md](content/prompts/map-object-prompts.md) | 3D prompts for the map's pickups: resource piles, chests, Pandora's box, artifacts by tier, campfire, crates, wagon, corpse |
| [mine-prompts.md](content/prompts/mine-prompts.md) | 3D prompts for the map's mines on their 3 × 2 footprint: the ore mine, its abandoned form and its deposit so far |

## Technical: how the code works (`technical/`)

| Document | What it covers |
|---|---|
| [architecture.md](technical/architecture.md) | Three-tier solution layout, dependency rules, runtime composition |
| [event-system.md](technical/event-system.md) | The custom pub/sub (event publisher / handler), conventions and event ordering |
| [development.md](technical/development.md) | Toolchain, build/run/test commands, the simulator, smoke tests, coding conventions |
| [map-composing.md](technical/map-composing.md) | The tool that composes the shipped map files from recipes, and how to add a map |
| [geometry.md](technical/geometry.md) | Screen-size limits for new geometry and how to measure imported LODs and live scenes |
| [geometry-plan.md](technical/geometry-plan.md) | Step-by-step optimization and acceptance checks for nature obstacles and scenery |

## Papers: plans and reports (`papers/`)

Check the [research directory](papers/README.md) for status, area and related decisions before applying a recommendation.

| Document | What it covers |
|---|---|
| [battle-scene-plan.md](papers/battle-scene-plan.md) | Twelve steps to bring battlefields and sieges up to adventure-map quality, with camera findings, a scaled layout, asset choices and performance checks |
| [Battle landscapes](papers/battle-landscape-plan.md) | Game camera comparisons, terrain treatments, siege streets, lighting and verification across 19 terrains |
| [Combat scenery after the terrain pass](papers/battle-landscape-review.md) | Controlled camera comparisons and a plan for ground detail, reach visibility, atmosphere and siege approaches |
| [game-ui-review-2026-12-20.md](papers/game-ui-review-2026-12-20.md) | Compact game UI review, accepted improvements and outstanding proposals |
| [game-ui-review-2026-12-14.md](papers/game-ui-review-2026-12-14.md) | Visual directions and decisions by game screen |
| [master-material-library-plan.md](papers/master-material-library-plan.md) | Shared environment materials, deadwood pilot, art contract and batch criteria |
| [adventure-map-content-gaps.md](papers/adventure-map-content-gaps.md) | Historical five-map survey and architecture proposals. See the [subsequent scenery review](papers/scenery-composition/README.md) for all 16 maps. |
| [Scenery fidelity review](papers/scenery-review-2026-12-26/README.md) | Illustrated inventory of 1,772 meshes, geometry and material outliers, and before and after comparisons for 52 landmarks |
| [Woodland and wetland obstacles](papers/woodland-wetlands/README.md) | 86 model comparisons, six scenes in the game camera and measured geometry at three distances |
| [Scenery surface detail](papers/scenery-materials/README.md) | 55 models before and after, seven camera comparisons and the remaining texture findings |
| [Walkable ground cover](papers/ground-cover-tiers/README.md) | All 190 models across three graphics presets, selective normal maps and dense-map measurements |
| [asset-reuse-plan.md](papers/asset-reuse-plan.md) | Closed reuse plan, original audit and comparison methods |
| [asset-reuse-production.md](papers/asset-reuse-production.md) | Implemented mesh and texture sharing, modular buildings and equipment, and checks on the original five maps |
| [material-waves.md](papers/material-waves.md) | Five paired finish trials and their visual and storage costs |
| [material-range.md](papers/material-range.md) | Scenery variation, culling and camera trials |
| [material-closeout.md](papers/material-closeout.md) | Production deadwood, visual checks, exported resources and benchmark results |
| [geometry-catalog-2026-12-20.md](papers/geometry-catalog-2026-12-20.md) | Obstacle and scenery LOD coverage, retained surfaces, visual checks and both hardware targets |
| [geometry-woodland-2026-12-20.md](papers/geometry-woodland-2026-12-20.md) | Tree, shrub and pickup LODs, camera checks and per-instance geometry counts |
| [geometry-interactive-2026-12-20.md](papers/geometry-interactive-2026-12-20.md) | Adaptive detail for guards, artifacts, mines, sites, town exteriors and baked cover |
| [geometry-performance-2026-12-20.md](papers/geometry-performance-2026-12-20.md) | Historical pilot timings and rollout decision on two GPUs. See the [performance guide](technical/performance.md) for current targets. |
| [geometry-outlines-2026-12-20.md](papers/geometry-outlines-2026-12-20.md) | Protected silhouettes, the 30% geometry checkpoint and editor measurements on two GPUs |
| [geometry-residency-2026-12-20.md](papers/geometry-residency-2026-12-20.md) | Foliage coverage, mixed detail levels, texture memory and upload costs on two GPUs |
| [geometry-order-2026-12-19.md](papers/geometry-order-2026-12-19.md) | Packed mesh audit, LOD index order, frame comparisons and vertex cache estimates |
| [geometry-rollout-2026-12-19.md](papers/geometry-rollout-2026-12-19.md) | Combined pilot results, timing pairs and rollout decision |
| [geometry-cover-2026-12-19.md](papers/geometry-cover-2026-12-19.md) | Decorative density, camera checks and Spruce Bowl overdraw |
| [geometry-rock-2026-12-19.md](papers/geometry-rock-2026-12-19.md) | Boulder reduction, baked normals, silhouette checks and shadow timing |
| [geometry-hysteresis-2026-12-19.md](papers/geometry-hysteresis-2026-12-19.md) | Scenery LOD transitions, switch silhouettes and measured triangle counts |
| [geometry-regions-2026-12-19.md](papers/geometry-regions-2026-12-19.md) | Spatial grouping, draw costs and the first geometry checkpoint |
| [geometry-lod-2026-12-19.md](papers/geometry-lod-2026-12-19.md) | Adaptive levels, silhouette checks and timings for the pilot meshes |
| [geometry-grove-2026-12-19.md](papers/geometry-grove-2026-12-19.md) | Fixed grove, controls and measurement protocol |
| [geometry-targets-2026-12-19.md](papers/geometry-targets-2026-12-19.md) | Measured comparisons at 1080p and 1440p, target review and estimated LOD savings |
| [geometry-2026-12-19.md](papers/geometry-2026-12-19.md) | Geometry outliers and intake baseline for 1080p scenery and 1440p interactables |
| [geometry-2026-12-18.md](papers/geometry-2026-12-18.md) | Original 900p survey, optimization plan and pilot acceptance criteria |
| [material-audit.md](papers/material-audit.md) | Static model inventory, texture reuse candidates, fixed deadwood fixture, export and performance baseline |
| [adventure-hud-plan.md](papers/adventure-hud-plan.md) | The adventure HUD redesign: the guide to every part as decided from the mockups, the open points, a six-step plan and the prompts for the next adventure and battle HUD mockups |
| [battle-hud-plan.md](papers/battle-hud-plan.md) | The battle HUD restyle in the adventure HUD's look: the guide from the round-1 mockups' recommendations, pending the owner's decisions, and a five-step plan |
| [hero-screen-plan.md](papers/hero-screen-plan.md) | The hero and exchange screens rebuilt: a study of today's screens, HoMM3 with HotA and current games, one-page layouts, the army and artifact shortcuts shared with the town screen, the core commands, art, a six-step plan, the owner's decisions (HXS-1 … HXS-13, ADR-407: dismissing a hero, artifact rarity tints) and mockup prompts |
| [map-density-plan.md](papers/map-density-plan.md) | Original density study and completed eight-step plan. See the [generation pipeline](design/random-maps.md#pipeline) for current rules. |
| [tournament-plan.md](papers/tournament-plan.md) | The tournament mode: two players build up apart in cut-off zones for a chosen time, then one battle with no retreat decides; the report: the owner's request and answers (TRN-1 … TRN-9), what each of the eight steps built and what the checks found (ADR-366) |
| [code-review-2026-11.md](papers/code-review-2026-11.md) | The November 2026 code review and what became of each item (ADR-165 … ADR-175) |
| [relief-plan.md](papers/relief-plan.md) | How the adventure map's relief was built in five steps (ADR-181, ADR-182) |
| [town-screen-plan.md](papers/town-screen-plan.md) | The town screen overhaul: a study of today's screen, HoMM3 with HotA and HoMM5, the target, every screen, the technical and art plan, six steps and the open questions (ADR-246) |
| [Town landscape concepts](papers/town-landscapes/index.html) | Compare Haven and Inferno game captures with proposed surroundings. |
| [Town models](papers/town-models/README.md) | Compare each building level, dwelling choices, game camera, reserved sites and faction paintings (ADR-807, ADR-808) |
| [Adventure site entrances](papers/site-entrances/README.md) | Compare 81 models on current and older footprints, with camera views, placement counts and geometry checks (ADR-803) |
| [editor-plan.md](papers/editor-plan.md) | How the map and template editor overhaul was planned and built: the study of the old editor, the HoMM3 / HotA and HoMM5 editors and creator tools, the target and how it was checked, the workspace and every tool, the technical plan and its seven steps (ADR-247, ADR-280) |
| [refactoring-plan-2026-11.md](papers/refactoring-plan-2026-11.md) | The November 2026 codebase review and refactoring plan, its baselines and how each item was checked (ADR-202 … ADR-226) |
| [code-health-plan-2026-11-29.md](papers/code-health-plan-2026-11-29.md) | The third code review (after ADR-428): complexity measured per method, five bugs checked in the code, performance by area (dense maps, panels that rebuild per step, generation, LAN views), structure and duplication, and a five-phase plan with a guardrail |
| [code-health-plan-2026-12-11.md](papers/code-health-plan-2026-12-11.md) | The fourth code review (after ADR-519): the game's frame rate measured against 3 December, eight bugs and seven security findings, draw calls and allocations by tier, structure, which written rule a build or a test enforces, twelve guardrails and a six-phase plan |
| [code-review-2026-12-18.md](papers/code-review-2026-12-18.md) | The fifth code review (after ADR-635), from reading the code (nothing built or run): architecture and SOLID, 18 bugs and 14 smaller gaps (LAN liveness, fog leaks over LAN, command-log holes), algorithmic complexity, memory and video memory, rendering, and twelve prioritised recommendations |

## Project state (in `memory-bank/`)

| Document | What it covers |
|---|---|
| [roadmap.md](../memory-bank/roadmap.md) | Phased delivery plan with milestones and exit criteria |
| [open-questions.md](../memory-bank/open-questions.md) | Design questions still to answer; **🚧 blocking** ones first |
| [decisions/](../memory-bank/decisions/README.md) | Every decision (short ADRs) by category, with one index |
| [ideas.md](../memory-bank/ideas.md) | Owner's raw notes; each leaves once it becomes an ADR or an open question |

Rules for keeping these in step: a decision becomes an ADR in its `memory-bank/decisions/` category and the matching design doc states
the rule; an answered question moves to the Answered list of `open-questions.md`; roadmap checkboxes follow the code. Numbers that
live in data files (`data/*.csv`) are quoted, not redefined, in the docs.
