# Battle scenes at adventure-map quality

**Implementation proposal · 21 December 2026 · Godot 4.8 .NET**

**Playable scenes** · [Fields and controls](../design/presentation.md#battle-screen) · [Fortifications](../design/combat.md#sieges) · [ADR-736](../../memory-bank/decisions/presentation.md#adr-736-grass-battles-and-the-haven-siege-2026-12-21) · [ADR-737](../../memory-bank/decisions/presentation.md#adr-737-battlefield-terrain-and-town-identity-2026-12-21) · [ADR-739](../../memory-bank/decisions/presentation.md#adr-739-battle-actors-and-spell-effects-2026-12-21)

The camera evidence below records the starting point. Shared framing, grid, [articulated creatures](#articulated-creatures), posed guards, six war machines and five lasting spell zones work across the 19 walkable terrains. [BattleBiome](../../src/Core/EternalWars.Core.Domain/Presentation/BattleBiome.cs) lists the surface pairing and scenery assets for each ground. The eight playable towns use [individual defences](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleFortification.cs) and a [street with regional buildings](#siege-camera-checks). Conflux and Dragon Utopia have special layout support only. The flat picking plane and combat events remain unchanged. The [perimeter](#6-dress-the-perimeter-in-layers) rises beyond the level apron. Bespoke skyline art, further creature families, entry latency, controller and export checks remain open.

Scope covers field battles, the playable grid and the town seen during a siege. The separate town screen supplies visual references and potential shared parts. The plan leaves combat rules, saves, LAN messages and HUD commands intact. The remaining art and performance targets are proposals.

**Build two scenes first.** Turn the grass encounter with the Imps into a worn clearing, then turn Stonewatch into a Haven gate under attack. Show both beside the adventure grove at normal zoom, with the grid and reach enabled. The first review should answer three questions before commissioning more art.

1. Can a player see where the ground continues beyond the last legal square and still pick out that square?
2. Can they identify the active stack, enemy, safe placement, blocker and route through the gate within five seconds, without hover help?
3. At close zoom, do worn earth, bark, stone, armour and roofs hold up as well as their adventure counterparts? In a siege, can the player recognise the town and the damage it has taken?

**Reading order** · [Camera evidence](#camera-evidence) · [Build sequence](#build-sequence) · [Terrain recipes](#terrain-recipes) · [Siege layout](#siege-layout) · [Faction kits](#faction-kits) · [Rendering choices](#rendering-choices) · [Rollout and verification](#rollout-and-verification)

## Camera evidence

I reviewed game-camera captures on the working tree based on `228ccace`, Godot 4.8 stable mono, Forward+, RX 7900 XT. The comparisons use High unless marked. Frame numbers are zero-based. Keep the captures under `.shots` and use the [reproduction commands](#reproduction) to refresh them.

| Scene and frame | What the camera shows | First change to judge |
|---|---|---|
| `game-fog-grove` 60 and `game-ridges` 20 | The grove has broken patches of grass, small flowers, shadows under irregular stones and quiet space by the rider. Dune ripples give way to cracked earth and scrub. | Match the range of sizes, surface response and grounding. Concentrate the densest detail beyond playable cells. |
| `game-battle-3d` 24 → 36 | Wait moves the ring from Footman to Archer. A pale rectangle of individual highlights dominates the left half. The lower grid disappears into the HUD. | Fit the field to the available view and outline the reachable area with a restrained interior. |
| `game-battle-zoom` 32 → 40 | At close range the rocks are smooth brown solids and several stacks leave the frame. At far zoom the dark surround ends against a large grey void. | Size the set from actual camera rays. Give rocks layered faces and readable feet. |
| `game-battle-narrow` 34 at 720p, High and a local Low / Atmosphere off comparison | The last ranks crowd the log and timeline. On Low the far grid and small counts soften visibly. | Protect the last row, count text and small outlines at 960 × 540 internal resolution. |
| `game-necromancy` 61 and `game-battle-zone` 126, 176 in the corrected trial | The tent, engine and cart project past the left edge. Darkness remains a dark rectangle after the target leaves it. | Reserve machine space. Keep a distinct zone edge through movement and into the next round. |
| `game-siege-gate` 59 → 98 and `game-battle-budget` 84 | From above the gate reads as a short brown strip. Its broken state leaves a dark sill. Repeated blue cones compete with the keep. The near tower meets the bottom bar at 900p. | Make the bridge and gate a continuous approach. Separate the keep from the roof groups. Expose open ground after a breach. |
| `game-town-shell` 32 | Haven already has slate silhouettes, a sun device, pale walls and a mountain backdrop, still in simple volumes. | Carry the same landmarks and materials through to the siege, guided by the [owner's paintings](../content/faction-art.md). |

The [builder](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleFieldBuilder.cs) already uses terrain textures with available normal, roughness, occlusion and emission maps. Its second plane adds six world units and darkens the same material by 55%. The grid uses translucent lines, reach uses instanced boxes, and a coloured plane covers the yard. The [battle environment](../../src/Godot/EternalWars.Godot.Shared/Map/AtmosphereView.cs) borrows the map sun, adds ambient light, preset bloom and conditional native occlusion. The map's local terrain variation, scenery placement, ground contact and camera effects need explicit battle support.

## Build sequence

Deliver each step as a reviewable change. Keep the old rendering path available in development for matched comparisons until its replacement passes. The first field uses steps 1–7 and the pilot assets in step 10. The first siege adds steps 8–9. Apply step 11 throughout, then expand coverage in step 12.

### 1. Lock the reference views and interaction tests

- Record identical maps, seeds, display sizes, UI scales, timeline positions, graphics, zoom, active unit and action frame before and after each change. Pin seeds explicitly when a new scenario copies an old one. The smoke runner derives a different seed for a new name.
- Add a debug view of the grid bounds, HUD exclusion rectangles, projected structure footprints, machine overhangs and occupied cells. Capture a clean version and a normal play version with the same camera. Keep the play version decisive.
- Record original pointer results at cell centres, edges, diagonal melee approaches, gate, keep and both towers. Compare by projected cell and fractional offset after refitting the camera. Update recorded pixel clicks only after checking the intended command and battle log.
- **Exit check** — Every acceptance view has a reproducible action and expected state. A smoke recording that fails to enter that state cannot approve the art.

### 2. Give the battle a small, reproducible scene description

1. At [BattleView3D.Open](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleView3D.cs), keep the seat and simultaneous-turn filters. Pass the current battle and [BattleStarted](../../src/Core/EternalWars.Core.Domain/Events/BattleEvents.cs) to the same build path used by `Restore`. Take terrain from `BattleState.Terrain`, including underground overrides, and dimensions, ambush, obstacles, units and optional `SiegeLayout` from the opening data.
2. In Core's engine-free presentation layer, resolve a proposed `BattleLandscape` with art family, ground recipe, dressing anchors and reserved rectangles. Derive a stable visual key from a version tag, terrain, location, dimensions, ambush flag, town type and fort level. Use a fixed integer mix and named subkeys per band, prop and coordinate. Exclude current units, damage, spell rubble, active player and turn number so loading mid-battle preserves the scenery. Never consume simulation randomness.
3. Use only facts shared with the battle's audience. A location can vary composition without inspecting its neighbours. Avoid live map or town queries, remembered enemy buildings, exact ownership clues and hidden roads. A bank or unfortified town may use a themed edge only when the encounter already exposes that identity. Otherwise use the terrain recipe. Give arena and tournament fields the terrain the battle actually supplies.
4. Let [BattleStage](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleStage.cs) own separate ground, surround, tactical, fortification, actor and short-lived effect nodes. Keep material and mesh lookup in Godot.Shared, art in Godot.Assets, HUD geometry in Godot.UI and wiring in the app. Follow the [architecture](../technical/architecture.md) and [event ordering](../technical/event-system.md). Use partial Godot nodes configured by `Bind`.
5. **Exit check** — Snapshot the same layout after restore, replay and a LAN reconnect. Change only a hidden neighbour and compare the description and render. A different visual result is a fog leak. No new decision, event, protocol or format is required for this pass.

### 3. Fit the field and cover the entire camera

Preserve the attacker on the left, the fixed yaw, 38° tilt from vertical, 45° vertical field of view and 0.55–1.6 zoom range. [BattleSpace](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleSpace.cs) puts each half-unit cell on Y = 200. The field is 12 units deep. Widths 28, 30, 32, 34 and 36 occupy 14–18 units.

1. Pass the usable screen rectangle and exclusions from the HUD layout to the view on open, size, scale and timeline changes. Include side plates, log, bottom controls, status and replay bars. At default zoom fit the projected field corners, machine envelopes, count tops and off-grid targets with a small inset. Try shifting the focus before increasing distance. Preserve square sampling on the ground.
2. Keep the wheel's inspection zoom. If the nearest view crops a chosen stack, prototype a bounded shift toward the zoom anchor. Keep the ground under the pointer stable and return to the overview centre when zooming out. Suspend reframing during drag, casting and attack previews. Check the smallest window before adopting any new motion.
3. Use the actual camera's four corner rays intersecting the battle plane, including extreme focus shifts. Union the footprints over the supported zoom range. Recompute on resize or framing changes. Add margin for relief, displaced foliage and shadows. Build a low-detail ground skirt out to that boundary, with a matching distant colour behind it. Use a continuous cave enclosure underground.
4. **Sizing example** — At 16:9 the current 36-column camera at 1.6 sits 33.12 units from focus. The far screen edge spans about 72.1 units on the plane, reaching 19.1 units beyond the back row. Today's surround is only 30 units wide. A larger uniform carpet would still look empty. Spend geometry near the field and use broad terrain shapes farther out.
5. **Exit check** — No grey corners, exposed mesh seams or floating skyline at any zoom, including ultrawide. All legal cell centres and siege targets must be inspectable at default zoom without a HUD element consuming the click. Preserve `PickPoint`'s plane and explicit off-grid structure exceptions.

### 4. Paint one continuous surface

- Start from the battlefield's own textures and existing four-world-unit repeat. Extract the applicable noise, height blend and surface sampling from [TerrainSplat](../../src/Godot/EternalWars.Godot.Shared/Map/TerrainSplat.cs) and `terrain_splat.gdshaderinc`. Check adventure-only texture overrides before sharing arrays. Bind a small set of required layers when the battlefield artwork differs.
- Author three scales of detail. Broad irregular patches cross several cells. A secondary material follows compressed earth, stone bases, snow banks or damp edges. Fine normal and roughness detail survives close zoom. Offset all texture channels together. Keep the centre quieter than the perimeter and leave colour headroom for units.
- Build a small local mask for wear, exposed soil, yard pavement and wet edges. Derive masks from layout and immutable anchors, feather at world scale, keep the gate threshold crisp. Reuse the map's packed-neighbour idea only if multiple ground layers need it. Keep the whole playable mesh flat. Begin real relief beyond a level lip and stitch it to the same surface.
- Put small shadow and dirt transitions at rock and building feet. Adapt the map contact blend to half-unit cells, starting around 0.05–0.08 units and inspecting close-up. Exclude alpha-cut leaves, unit bases, water and tactical paint. Use local heights relative to `BattleSpace.Origin` for all ground, fog and water calculations.
- **Exit check** — Hide grid and reach. The player can trace the playable boundary from subtle edge wear and a restrained perimeter mark. No square grass quilt, false movement lane, abrupt dark strip, repeated stain or paving seam remains.

### 5. Replace the washed-out grid and reach

Use one board-sized surface with analytic cell edges and a small nearest-filtered state texture or equivalent batched geometry. Keep dynamic targeting independent of ground material compilation. Test a single unlit, depth-tested, non-shadowing pass first. Composite grid and fills once. Avoid stacked translucent boxes, coplanar faces and per-cell nodes.

| Layer, back to front | Proposed treatment | Required behaviour |
|---|---|---|
| Ground and permanent features | Keep grass, worn yard, bridge and moat visible through overlays. | A wet cell and a dry crossing remain distinct with both switches off. |
| Grid and perimeter | Use derivative-smoothed edges about one output pixel wide, with a quiet dark shoulder on snow and a light core on coal. Slightly strengthen the outer boundary. | The grid switch hides internal lines. A ground edge survives. Check motion, far ranks and Low scaling. |
| Reach or deployment | Try a continuous faint fill and a fine contour around exposed edges, including holes. Use a patterned side-colour band for deployment. | Preserve the union of every reachable **footprint** from `BattleGrid.Reachable`. A tinted square alone cannot promise a legal anchor. Deployment stays visible with reach off. |
| Persistent zones | Use an identifiable edge motif and low interior detail, such as a broken violet rim for Darkness, thorns for Thornwall or ember seams for Fire Wall. | Keep zone IDs, extents, expiry and overlap independent. On removal recompute affected cells from remaining zones. |
| Hover and proposed action | Preserve existing move, attack, shot and side colours. Add corner brackets for the complete landing footprint, a separate target border and hatching for a refused drop. | Show melee stand and victim together. Include off-board targets in a separate rectangle pass if the texture ends at the grid. |
| Acting stack and feedback | Keep the white active ring, side rim, count, health and short action numbers above competing marks. | A timeline hover never looks like a turn change. Keep the existing status forecast and cursor authoritative. |

Update masks on queue idle, deployment, settings, intent and queued zone or obstacle changes. Clear previews when busy or modal. Keep fractional aim and [BattleTargeting](../../src/Core/EternalWars.Core.Domain/Battles/BattleTargeting.cs) authoritative. Test all four grid/reach settings, legal and illegal drops, a 4 × 4 placement next to a one-cell obstruction, two overlapping zones, bright snow and shadow. Require exact agreement with the core's cell sets and proposed action.

### 6. Dress the perimeter in layers

1. **Inside the line** — Use broken, ankle-low tufts or flat litter and shallow wear. No decorative objects that look impassable. Suppress tall blades under bases and near landing outlines. Preserve a clear strip across both deployment edges.
2. **Immediately outside** — Begin with a one-to-two-cell clear apron, enlarged to fit machine bodies, off-grid structures and projected labels. Let dirt, sparse grass and stones cross the boundary. Keep the foreground lower than the far side. Put the tallest tree groups in the upper corners and leave a gap behind the round plate.
3. **Middle distance** — Arrange two or three irregular groups around a single local feature, such as a ruined arch, spring, pine shelf or ravine. Let each cluster taper into ground cover. Avoid equally spaced trees or a second wall around the field. Extend a track only where its destination is visible and plausible.
4. **Outer edge** — Continue the land into broad, simpler masses with less contrast and cooler distance. Use a shallow bank and distant ridgeline for a clearing, a rock ceiling suggestion and enclosing shelves for a cavern. Prefer opaque silhouettes. Keep particles and moving light outside the central action.
5. Reject candidates whose projected crowns, roofs, shadows or wind bounds cross protected silhouettes at near, default or far zoom. Thin the near side first. Build the placements once in stable order. Lower presets draw a subset of the same groups. **Exit check** — The place still reads in a still frame with atmosphere off and both armies remain the first things the eye finds.

#### Ground and placement checks

[BattleRelief](../../src/Core/EternalWars.Core.Domain/Presentation/BattleRelief.cs) samples the
banks every half metre around the field and uses wider spans towards the edge of the
384 × 192 m surface. The [ground mesh](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleGroundMesh.cs)
uses one indexed surface. At 36 × 24 cells it needs 13,056 triangles against a 14,000
triangle budget. Place each prop on the triangle under its foot. Bilinear interpolation
can lift it off a steep slope. Keep the 1.5 m machine margin and the deeper 2.5 m
strip behind the siege towers flat.

Compare frames 25 and 34 of `game-field-*` for changes in silhouette after Wait.
Inspect the grass approach, open beach, lava and cavern at normal zoom. Use
`game-battle-zoom` frames 26, 33 and 42 to check the foreground against the HUD
and the dip behind the round plate. Compare `game-fortress-haven` frames 60 and
92 for an unchanged street and an open breach. Check the banks without atmosphere
in `game-battle-marsh-low` and with overlays off in `game-battle-ice-medium`.

#### Terrain recipes

Use [SceneryFamilies.Of](../../src/Core/EternalWars.Core.Domain/Objects/SceneryFamilies.cs) for the initial eight art pools. Keep the distinct [terrain identities](../../src/Core/EternalWars.Core.Domain/Map/TerrainCatalog.cs). Start with one composition per family and a second arrangement for the common green and dry fields. The proposed accents are visual only.

| Family and ground | Inside the grid | Perimeter and distant shape | Stress check |
|---|---|---|---|
| Green · Grass, Dirt, ForestFloor, Highlands | Trampled turf, compacted loam, leaf duff or pale scree respectively | Oak and birch groups, exposed roots, an opening onto a high ridge | Roof-like canopies stay clear of rear ranks. Keep cliff gaps visible on Highlands. |
| Cold · Snow, Ice, Tundra, StoneCircles | Wind-scoured snow, dull ice fissures, russet mats or frost-sorted rings | Lean spruce, drift behind rocks, blue-grey ridge | White rings and the grid survive bright snow. Ice reflections stay weak. |
| Dry · Rough, Wasteland, Sand, Beach | Ochre strata, windblown grit, ripples or a damp tide line | Mesa, broken column, dune or receding shore | Sand and beach remain distinct. No glint looks like a shot cue. |
| Wet · Swamp, ShallowWater | Peat and moss hummocks or a visible silt bed | Reed islands, drowned wood, still channels beyond the edge | Crossing water and a damaging siege moat have distinct edges. |
| Dead · CursedLands | Ash-grey soil, broken roots and pale dust | Twisted bare crowns and one ruined pier | A fallen branch cannot resemble a dead stack or spell wall. |
| Fire · Lava | Dark cooled plates with narrow emissive seams | Basalt steps, a vent behind the field, restrained sparks | Fire Wall and Inferno's moat remain stronger and more regular than ambient glow. |
| Deep · Subterranean | Fractured shale, damp seams and mineral dust | Enclosing cavern ribs and a few luminous seams | No daylight horizon. Read dark actors against a mid-value floor. |
| Rock · RockyGround, CoalMine | Granite scales or crushed coal with a rubbed track | Wind-cut crags or broken rails and a hoist | Keep coal distinct from cursed soil. A mining prop cannot resemble a war machine. |

Water and Rock are normally impassable. Supply wet and rock fallbacks for custom data and previews. An unknown asset falls back within its role and cover class, then to a neutral version with the same footprint.

### 7. Fit real blockers to combat footprints

Treat [battle obstacle prompts](../content/prompts/environment/battle-obstacles.md) as briefs. Existing map objects often overhang their logical bounds. Inspect each candidate in both facings before assigning it. Use [BattleObstacle.Rect](../../src/Core/EternalWars.Core.Domain/Battles/BattleTypes.cs) for the physical base and draw an unobtrusive contact edge where the silhouette leaves a corner ambiguous.

| Role | Model brief in world units | First trial |
|---|---|---|
| Small, 2 × 2 | 1 × 1, up to 0.8 high | One low split stone, stump or compact root ball. Compare `obstacle_ivy_boulder` and `scenery_rock_small_rock`. |
| Big, 3 × 3 | 1.5 × 1.5, up to 1.2 high | A higher, broad mass with two broken planes. Trial `obstacle_ivy_crag` or `obstacle_caprock` with a simpler top at the front. |
| Cliff, 2 × 6–12 | 1 wide, 3–6 long | Use end caps and one-unit lengths with a half-unit join for odd cell counts. Align stone bedding and taper the ends inside their cells. |
| Meteor rubble, 1 × 1 | 0.5 × 0.5 | One raised angular heap with a solid core. Keep a cosmetic crater flat. The wider crater prompt cannot define a blocked cell. |

Retain the existing cover classes and legal gaps. Reserve vertical contrast for substantial blockers. Suppress map badges, pickup glows and broad ground slabs. Replace `BattleFieldBuilder.Obstacle` for starting pieces and `BattleRubbleFell` together. **Exit check** — Walk a large stack through a four-cell gap, preview a diagonal shot past each class, fly over a cliff, then compare spell rubble with a passable siege breach.

### 8. Build the siege from the gate outward

#### Siege layout

![Scaled top-down Haven study showing gate, moat, open courtyard, off-grid keep and towers and two house groups](battle-scene-layout.svg)

The diagram shows Castle level. Each square corresponds to one cell. Coordinates below are zero-based. Read the actual rectangles from [SiegeLayout](../../src/Core/EternalWars.Core.Domain/Events/BattleEvents.cs) and validate the fixture against [SiegeRules.Create](../../src/Core/EternalWars.Core.Domain/Battles/Siege.cs).

1. **Approach and threshold.** Lead a compressed wheel track from the open ground across columns 22–23 at rows 10–13 to the gate at column 24. When a moat exists, show a four-cell-wide flush bridge with abutments outside the crossing. Continue into the yard as worn paving. Keep the change in surface under the grid. The track conveys no movement bonus.
2. **Wall and gate.** Fit four individually targetable 1 × 5 sections and a 1 × 4 gate. Use broad coping stones, visible joints between sections, internal braces and a distinct top surface over the gate. From this nearly edge-on angle, contrasting timber, a crossbeam and the bridge alignment matter more than ornament on the vertical doors. Keep defender passage readable during movement.
3. **Moat.** Use only the supplied rectangles. Suggest depth with dark banks, a shallow inset surface and contact foam or crust. Keep the pick plane unchanged. Use slow ripples for water, peat streaks for marsh, cooling crust over Inferno lava and soft refraction bands for Conflux. On Low preserve the bank silhouette and distinct surface colour without reflections or bloom.
4. **Yard.** Keep columns 25–35 clear for defenders. Compress tracks around the gate and lighten paving in the wall shadow. Let drainage seams run along the base. Scatter only beyond legal placements. Leave defenders, their labels and the keep shooter easy to separate.
5. **Off-grid targets.** Protect the keep at x = 36–37, rows 10–13 and tower footprints at x = 24, rows −2 to −1 and 24–25. Give each a visible base, a distinct roof outline and a projectile socket. Test targeting on the actual clickable ground rectangle even when the roof extends above it. Keep the tower nearest the camera clear of the HUD.
6. **Town depth.** Continue the street past the keep, bending out of view. Place two uneven groups of lower roofs on either side of the opening. Add a secondary arcade, retaining wall or stair, then one recognisable distant silhouette. Suggest occupation through a washing line, chimney smoke or a wind-tugged pennant. Keep the keep brighter and larger than any nearby roof. Avoid invented recruitment, defence or building-state clues.
7. **Fort progression.** An unfortified town stays an ordinary battle. Fort gets walls, gate and sparse houses. Citadel adds moat, bridge, keep and a deeper street. Castle adds the two towers, reinforced wall caps and a denser second roof group. Match the structure list even when the type is missing. Fallback masonry and roofs must still indicate the correct level.

**Exit check** — Compare all three levels with the HUD and grid on, then remove the grid. Identify every target, bridge, moat bank and walkable gap from the normal camera. Check a 4 × 4 stack at the gate and both sides of the wall.

### 9. Show damage and make each faction recognisable

Replace the single mesh stored per structure in `BattleStage` with a small visual holder keyed by structure ID. Keep the authoritative rectangle and separate intact, damaged and destroyed appearances. Prefer shared meshes with local overrides. Use the same state selection on initial build, restore and queued damage.

- On a miss, play the projectile and ground impact only. On a hit, shudder just the targeted piece, remove a merlon or break a brace, expose fresh material and leave a crack visible once the dust settles. Use actual remaining health and the maximum for that structure and fort level.
- At zero health, remove the intact silhouette, shadow and firing effect in the same queued end state. Leave a low skirt of chips **along the sides** of a walkable breach. Continue the grid and reach through the centre. Fallen gate timbers lie parallel to the path. Suppress smoke where the next action needs to be seen.
- Check both `SiegeStructureShot` and `SiegeStructureDamaged`, including Earthquake's separate hits. The [keep shooter](../../src/Core/EternalWars.Core.Domain/Battles/BattleSetup.cs) occupies its own grid cells beside the keep. Signal protection with a parapet accent and remove it on `BattleUnitLeftKeep`. Keep the unit on its actual cells. Test interrupted playback, Instant and a restored zero-health section.
- Share faction materials and proportions with [SiegeLook](../../src/Godot/EternalWars.Godot.Shared/Battle/SiegeLook.cs), [town dressing](../../src/Godot/EternalWars.Godot.Shared/Towns/TownDressing.cs) and `SceneryKit`. Preserve the existing placeholder fallback. Review any change to colours used by the town screen there as well.

#### Faction kits

Use the [faction paintings](../content/faction-art.md) for finished art. Some current placeholder colours differ, especially Academy gold and Necropolis purple. Derive a reusable roof, wall cap, gate, yard finish and skyline motif per faction. Use charged flags only where allegiance is known. Keep local terrain outside the town, even when it differs from the faction's native ground.

| Town | Gate and defensive materials | Beyond the wall |
|---|---|---|
| Haven | Pale dressed stone, oak crossbars, dark slate cones | Broken line of timber roofs and a bell tower, one gold sun |
| Sylvan | Mossy buttresses, braced living wood, pale carved lintel | Stacked galleries under the half-bare Elder Grove, amber windows |
| Academy | Blue-grey ashlar, bronze hinges, verdigris domes | Stepped rock spur and a pale colonnade, blue rune accents |
| Necropolis | Black stone ribs, iron grille, one bone keystone | Bare branches, charcoal gables, one cyan-tipped spire |
| Inferno | Obsidian teeth, blackened bronze, crusted lava | Sickle spires and a furnace mound against ash haze |
| Dungeon | Violet-grey rock, silver edges, shadowed trench | Cavern ledges and one violet crystal spire, enclosed distance |
| Stronghold | Heavy stakes, raw crossbeams, hide panels and muddy ditch | Staggered yurts and a horned lodge above ochre terraces |
| Swamp Bestiary | Shell plates, tusks, wet stone and reed-bound doors | Thatched shelters and a carved totem over a drowned colonnade |
| Conflux | Weathered pale stone, green bronze and a shimmering channel | Ring of broken pillars with a single violet accent |
| Dragon Utopia | Granite, paired rib arch and tarnished vault doors | Eyrie caves and small keeper roofs, sparse wind-bent trees |

The last two rows cover special content if supplied. No new playable town follows from the art list. Review Haven first, then Inferno for emission and Bestiary for wet surfaces. **Exit check** — Hide names and flags. Ask reviewers to distinguish factions by silhouette, identify fort level and point to a damaged section without reading the log.

#### Siege camera checks

The [townscape](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleTownscape.cs) shares
[masonry](../../src/Godot/EternalWars.Godot.Shared/Battle/SiegeMasonry.cs) with the targets.
The existing regional dwelling, inn and market meshes supply the main roof groups.
The additional architecture fits in roughly 12 × 15 m around the street with a 3,500 triangle
allowance. Count the instances in the `Battle townscape` line separately from those imported
houses and existing defences. Across the eight [Castle views](battle-landscape-plan.md#faction-siege-comparison)
the additional architecture costs 2,760–3,428 triangles in three to five batches. Haven uses
3,408. Keep the two lower terraces clear of the street and outside deployment.

Use the [fixture commands](#reproduction) with the recorded seeds. Compare a 1600 × 900
view with the 720p Low marsh and 1440p Inferno and crowded fixtures.

| Fixture | Frames | What to check |
|---|---|---|
| `game-fortress-*` | 60, 96 | The road meets the bridge. Only the struck gate falls. Labels and targets stay distinct from the galleries. |
| `game-siege-earthquake`, `game-siege-reload` | 136, then 98 and 179 | Two separate coping breaks after the quake. The saved gate stays open with debris at its sides. |
| `game-siege-keep-damage` | 98 | Seed 42 leaves one hit point. The roof breaks and the archer keeps its brass ring. |
| `game-siege-academy-damage` | 59, 98 | The damaged keep loses its dome, gilded ribs and lantern together. |
| `game-siege-dungeon-reload` | 103, 180 | The crystal fittings, open gate and dark street remain in place on ice. |
| `game-siege-keep`, `game-siege-keep-instant` | 109, 72 | Seed 1 drops the keep. The ring disappears, the archer stays in place and the follow-up shot opens a separate breach. |
| `game-siege-threshold` | 118, 158 | A 4 × 4 Bone Dragon teleports inside the yard and flies back onto the bridge. Check the footprint and label on each side. |

Two seed 42 Vulkan Keep less cycles per adapter gave siege zoom p95 of 28.95 and
29.24 ms on the integrated Radeon at 720p Low and 1.55 and 1.53 ms on the RX 7900 XT
at 1080p High. Each sweep contains 100 frames. Peak draws were 239 and 271 respectively.
First entry took 1,523 and 660 ms, then 102 and 146 ms on re-entry. No other Godot process
appeared in the one-second samples. These are whole-scene measurements. The two processes
do not establish a cost for any one architectural feature.

### 10. Bring actors and effects up to the same standard

1. Use [BattleUnitView](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleUnitView.cs) as the stable owner of body, facing, footprint, base, team accent, hit flash, count and health. Try Footman, Archer, Imp, Griffin, a 4 × 4 dragon and a Ballista in the pilot. Compare both sides and adjacent stacks against the matching portraits.
2. Trial `SceneryModels.FindGuard` on those creatures with battle-specific facing and pose. The [189 adventure guards](../../tools/guards/README.md) have portrait-derived depth, repeated reverse art and UV2 idle weights. Inspect the edge-on view, clipped weapons, wing edges and a change of side. Reject flattened silhouettes. Retain the current figure for missing art during development. Commission proper volumes and articulated rigs by body family where required.
3. Separate body tint and team accents from shared mesh resources. Give feet contact, a low raised rim and a thin ownership band. Preserve neutral grey, the active ring and the current health bands. Test a native-resolution projected label if low-resolution counts fail. Anchor each label to the actual posed height with a cap for flyers. Avoid covering adjacent units.
4. Give machines readable wheels, throwing arms, barrel, canvas or supplies matching their portrait. Respect the one-column base and existing overhang. Anchor missiles to weapon and target sockets. Use a short rising arc for flight with the ground contact following the footprint. Respect queued start and end positions.
5. Add brief ground responses at landing, shot and breach. Keep school colours, healing, resurrection and attack timing. Use the existing [animation queue](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleAnimationQueue.cs), including planned positions when state is ahead. Instant and quick combat apply the final appearance without optional animation or sound tails.
6. **Exit check** — Exercise attack, ranged retaliation, side change, death, summon, copy, teleport, healing and rebirth. A paused frame identifies the actor and target. No figure, flash or shader change affects another copy of the same mesh.

### 11. Reuse the renderer selectively and budget every addition

[ADR-741](../../memory-bank/decisions/presentation.md#adr-741-battle-camera-detail-and-timing-2026-12-21)
covers the fitted scenery, actor detail, shadow range and [live rendering checks](#live-rendering-checks).
Keep the remaining renderer trials conditional on a visible improvement in matched frames.

#### Rendering choices

Start from [GraphicsLevel](../../src/Core/EternalWars.Core.Domain/Presentation/GraphicsLevel.cs), the [map rendering guide](../technical/geometry.md#map-lighting-and-occlusion) and the [recent terrain and shadow review](map-detail-2026-12-21.md). The battlefield stays in the same scene tree as the hidden world. Reuse immutable resources and small calculations. The map's camera, world coordinates, fog textures, vegetation history and viewer caches belong to the map.

| Existing technique | Combat proposal | Measure or reject |
|---|---|---|
| Terrain variation, regional finishes and ground contact (ADR-591, 661, 725, 731) | Share sampling code and the selected finish. Feed battle-local soil and height values. Bake only small static masks. | Reject visible repeats, foot halos and mismatched emission. The full terrain material bake remains offline (ADR-734). |
| Weekly sun, atmosphere and diffuse return (ADR-488, 574, 725) | Keep the borrowed sun for the first comparison. Pair a terrain-specific sky fill with warm key and cool shadow. Trial a tiny local bounce and sky-occlusion field on High only if the yard or forest reads flat. | Compare the same ground from different previous map camera positions. Remove unintended colour carryover. Never sample fogged map probes. |
| GTAO and sun contact shadows (ADR-719) | Baseline with current native occlusion. Trial the map's half-resolution depth-aware pass on the battle camera, with shorter radius for half-unit cells. Use one AO path at a time. | Compare feet, parapets, wing edges and low light. Reject halos, doubled contact, darkened labels or lost lava colour. Keep native fallback. |
| Temporal AA, light history, specular and foliage filtering (ADR-723) | Start with stable grid edges and filtered highlights. Trial temporal AA only if thin geometry still crawls on High. Reset history at entry, cuts, resizing, restore, handover and exit. | Scrub a moving wing, white ring, projectile and new breach frame by frame. Disable history if ghosts persist. Keep HUD and tactical marks crisp. |
| Adaptive geometry and texture sampling (ADR-673, 720, 721, 727, 732) | Reuse reviewed index buffers through `SceneryLod`, model mip limits and hysteresis. Recalculate projected sizes with the battle camera, internal resolution and selected detail distance. Preserve full shapes near the action. | Sweep zoom in both directions. Check wing holes, canopy coverage, alpha edges and roof ridges at each switch. Keep loaded texture tiers resident for the scene. |
| MultiMesh, density and shadows | Batch repeated static props by mesh, finish, shadow mode and distance band. Use one batch per group initially. Keep damageable pieces separate. Reduce tiny casters, overlapping leaf cards and far cover first. | Compare colour, depth and shadow draws. Split only if mixed near and far instances force excess detail. A small fixed board seldom needs the map's regional occluder hierarchy. |
| Static shadow cache (ADR-718, 730, 733) | Start with native casting. Fit shadow distance to the battle frustum and tallest objects. Trial caching only on qualifying repeated, opaque, stationary scenery if shadow submission dominates. | Exclude walls that break, moving roofs, foliage, troops and effects. Compare setup cost against the short encounter and check roof seams. Discard invalid work when the battle closes. |
| Weather, wind and water (ADR-659, 725, 731) | Use one wind direction for flags, rim plants and chimney smoke. Trial one subdued local effect per biome. Draw moat strips only where present. Start with painted reflection and normal detail. | Suppress distant motion during a cast or hit. Trial screen reflections only if the improvement survives the normal view and the GPU budget. |

**Level-of-detail checks.** The [latest paired review](geometry-pairs-2026-12-21.md) covers the remaining 130 single-reduction models. Across its wider survey 1,322 entries have two geometry reductions and five ground covers retain full geometry. Check the actual resource per asset. Repeat adjacent-level silhouette comparisons at the battle's 38° tilt and both intended facings. Pay particular attention to fine dead branches, wings, parapet gaps and the supports either side of the gate.

**Presets.** Keep the [existing graphics contract](../design/presentation.md#art-direction). High uses the full model tier and native scale. Medium uses light models, native scale and cheaper mist without AO or contact shadows. Low uses light models, 75% 3D scale, hard shadows and no bloom or weather particles. Keep the HUD at native resolution. Leave the map's adaptive resolution and FSR 2 on the map. Atmosphere off removes optional mood, grade, wind, weather and occlusion. Keep the week's light, permitted bloom, faction identity, damage and all tactical cues.

**Ownership.** Check [GameScreens.ShowBattle](../../src/Godot/EternalWars.Godot.UI/GameScreens.cs), `SettingsComposer` and `AtmosphereView` together. The strategy camera is suspended. Apply battle-only environment settings after the camera switch, including on an F10 change. Reapply the current map preset and sun on return. Discard stale callbacks and histories. Keep viewers isolated. Free per-battle nodes, mask textures and buffers on clear, replacement and exit. Never mutate a cached mesh to darken one ruin. Warm only measured expensive shaders, checking that a first encounter does not slow ordinary map startup.

#### Asset intake and reuse

Inventory below counts top-level GLBs in the local full model folders, excluding light copies. The [master material library](material-closeout.md) covers a reviewed subset. Check bindings per surface before assigning a finish.

| Library | Practical use | Constraint |
|---|---|---|
| 435 nature and 234 scenery files | Resolve candidates via [scenery models](../../src/Core/data/scenery-models.csv), [variants](../../src/Core/data/scenery-variants.csv) and `SceneryModels.FindArt` where applicable. Use the same species and rock language on both sides of the boundary. | Fit from transformed bounds. Disable the map's overhang allowance for blockers. Respect orientation, seating and protected meshes. |
| 185 clutter sources and `ground_cover.glb` | Select a few baked named meshes via `ClutterModels`, such as meadow grass or twig scatter on suitable soil. | Preserve vertex colour and wind inputs. Keep the baker's limit and avoid loading all source models into a battle. |
| 305 object files including ten town exteriors | Compare `object_town_haven`, `object_tavern`, `object_marketplace` and `object_dwelling_haven` for proportion and finish. Reuse suitable background shells or export clean modules from the source workshops. | A whole map town includes a second fort and miniature doors. Keep it out of the playable wall line. Omit signs, loot, visit markers and map scripts. |
| 189 creature files | Compare exact creature IDs and use the accepted silhouettes for rig briefs. | Validate both facings before rollout. Keep portraits as identity references. |
| Shared materials and shaders | Inspect `material-bindings.csv`, `MaterialCatalog`, `SceneryModels.Finishes`, `regional_finish.gdshaderinc` and `model_mip.gdshaderinc`. Reuse wood, stone and foliage recipes where assigned. | Author missing masonry, roof, plaster and metal finishes with explicit slots. Keep cutout thresholds, UVs, normal orientation and roughness consistent on both tiers. |

For every missing piece, follow this order.

1. Record role, stable ID, provenance, source location, rights, pivot, axes, facing, smallest fitted bounds, required sockets, material slots, blocked cells and forbidden overhang. Start from the [environment briefs](../content/prompts/environment-prompts.md), [scatter ideas](../content/prompts/environment/scatter-props.md) and [town references](../content/prompts/town-model-prompts.md). Preserve source packs outside generated output.
2. Before generating geometry, set the [1440p travel target and cap](../technical/geometry.md#authoring-limits). Aim for 50–100% more visible detail on interactables than equally sized decoration within the cap. A hypothetical 60 × 48 px fit gives an equivalent side of 53.7 px, a 1,600-triangle travel target and 6,000 maximum before tighter role limits. Replace the example with measured bounds. Retain the 2 px² review threshold, current audit resolutions and the 999-triangle cap for a baked cover mesh.
3. Also measure battle projection. At 1440p and current default focus, one unit spans about 101 px on the 30-wide field and 84 px in a siege. A two-cell model needs closer scrutiny than its roughly 63 px travel reference. Recheck after framing changes. Add audit placements for new families, and a posed comparison for moving models outside the static reader's scope.
4. Stage artwork and review fit before adding catalog entries. Use the [nature pipeline](../technical/development.md#nature-models) for eligible packs and a small battle-role mapping for other art. Avoid altering adventure placement weights. Preserve originals with `tools/simplify-models.py --keep .compare/originals` on selected supported files. Compare silhouettes and normals with `tools/compare-models.py`. Add tooling coverage before relying on either for a new folder.
5. Refresh affected baked cover and 1024/256 texture variants. Run `python tools/model-textures.py --check`, `python tools/ground-cover.py --check --report` when cover changes, and `dotnet run --file tools/geometry-audit.cs`. Verify LFS objects, import each affected app sequentially, inspect sidecars and check an exported build resolves materials and LODs. Compare the game and editor for shared assets. Keep fallback use visible in development logs.

## Rollout and verification

### 12. Expand only after both pilot scenes pass

| Delivery | Required result | Hold back if it fails |
|---|---|---|
| A · Clearing | Steps 1–7, pilot actors and baseline rendering. Grass field, both overlay switches, full zoom, deployment, one spell zone. | Rework framing and overlay contrast before adding new biomes. |
| B · Stonewatch | Steps 8–10 with Haven Fort, Citadel and Castle. Gate strike, Earthquake, damaged and destroyed structures, keep shooter and restored siege. | Resolve footprint, targeting and damage ambiguity before making faction variants. |
| C · Contrast cases | Snow, CoalMine, Lava, Swamp, underground and a dividing cliff. Add Inferno and Bestiary. Compare High, Medium, Low and Atmosphere off. | Cut effects or decorative density before reducing actor, blocker or target quality. |
| D · Full coverage | Every passable terrain, all applicable town types, ordinary and special encounters, every creature ID and machine role. Track each as reviewed reuse, new art or temporary fallback. | Keep unreviewed content on a safe path. A placeholder remains an open art task. |
| E · Default rollout | Matched camera reviews, real-time profiling, repeated enter/exit, save, replay, LAN and export checks. Remove redundant prototype paths after approval. | Revert individual expensive passes without losing the surface, framing or tactical layer. |

#### Performance gates

The captured `game-battle-budget` at 2560 × 1440 reported **69,434 triangles, 217 draws (57 shadow), 430 MiB total video memory** in frame 84. The highest logged battle samples reached 73,074 triangles, 225 draws, 58 shadow draws and 433 MiB, at different times. Four logged frame times exceeded 16.7 ms, including 233.3 ms at entry. Movie Maker records at 10 fps and has capture overhead. These samples describe the existing small fixture. They cannot establish sustained speed or available headroom.

The overlay uses [TownSceneBudget](../../src/Core/EternalWars.Core.Domain/Towns/TownSceneBudget.cs). Its [preset memory limit](../technical/performance.md#game-timing) includes the hidden map and the rest of the game. Establish a battle baseline separately before adopting limits.

1. **Proposed comparison targets** — Match the [game profiles](../technical/development.md#game-timing) at 720p Low on the 7700X integrated Radeon (20 fps, 50 ms) and 1080p High on RX 7900 XT (120 fps, 8.33 ms). Also check 1440p High at 60 fps, 16.7 ms. Measure Medium separately. Treat these as proposals for combat.
2. **Run the [battle probe](../technical/development.md#battle-timing)** using identical adapters, seeds, quality, map visibility and settings. Separate the first command frame from opening attacks and warm repeats. Check idle, zoom, the shot and its responses, a damaged field rebuilt from state and return to the map. Add a sustained late battle and isolate first impact and shader compilation in a trace.
3. **Record costs.** Run each pair at least three times. Report median and p95 CPU/GPU frame time, worst hitch and frame, mean FPS per phase, submissions, primitives, shadow share, live nodes, resource counts and memory before, at peak and after exit. Include a crowded siege with summons and several zones. Measure the held map and town cache with Keep less and Auto.
4. **Proposed initial limits** — Start with the map's 1,000 draws and the overlay's 1.5 million triangles as whole-frame review limits including shadows. Retain preset game memory checks of 900 / 1,900 / 3,700 MiB for Low / Medium / High and report the battle increment separately. Flag warm entry or return regressions above 100 ms against the paired baseline. Investigate p95 over target even if the mean passes.
5. **Isolate regressions.** Disable one group at a time, starting with fog, animated particles, reflections, contact passes, distant casters, foliage and then material layers. Keep the cheapest version that passes the camera review. Repeat ten enter/exit cycles after warm-up. Require no progressive resource growth, orphan nodes, leaked RIDs, recurring shader compilation or map setting drift.

#### Pilot measurement

The High Stonewatch capture used the same `game-battle-budget` fixture and 2560 × 1440 viewport as the starting measurement. Frame 84 shows the first wall section damaged, with one hit point left.

| Frame 84 | Triangles | Draws | Shadow draws | Total video memory |
|---|---:|---:|---:|---:|
| Starting scene | 69,434 | 217 | 57 | 430 MiB |
| Grass and Haven pilot | 905,541 | 242 | 79 | 466 MiB |

Across 13 logged battle samples the peaks were 913,789 triangles, 250 draws, 80 shadow draws and 469 MiB. Three samples exceeded 16.7 ms, including 236.5 ms at entry. Movie Maker and the test suite were running on the same machine. Use the counts to size the next scene. Measure frame pacing and repeated entry separately in live play before expanding the roster or adding more shadow casters.

#### Terrain and faction checks

The High Inferno gate shot at 2560 × 1440 reached 404,924 triangles, 270 draws, 83 shadow draws and 485 MiB total video memory across ten logged battle samples. Four exceeded 16.7 ms, including 197.7 ms at entry. These are Movie Maker samples. The Inferno and Haven fixtures have different formations and scripted targets, so compare each with its own future runs.

#### Actor and effect checks

The battle camera uses [jointed models](#articulated-creatures) for 51 creatures and the painted guards for the other 138. The guard shader poses each instance independently. Compare the [feathered flyers](#feathered-flyers) with the remaining guards. Check wing edges, overlap with the next rank and the gap between the flyer and its ground marker. Record any family that needs an articulated model during the full roster review. Missing guard art still uses the procedural figure.

The [six machines](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleMachine.cs) use procedural parts. At 1440p the authoring targets were about 3,200 triangles for a 95 px engine and 1,600 for a 63 px support piece. The static model audit covers the imported library. Use whole-frame counters to include moving parts, missiles and spell geometry.

| High at 2560 × 1440 | Samples | Peak triangles | Peak draws | Peak shadow draws | Peak video memory | Samples over 16.7 ms | Entry |
|---|---:|---:|---:|---:|---:|---:|---:|
| Haven wall hit | 13 | 941,314 | 265 | 86 | 470 MiB | 2 | 245.6 ms |
| Inferno gate breach | 10 | 413,124 | 262 | 78 | 484 MiB | 5 | 192.0 ms |

Both fixtures stayed inside the geometry, draw and memory targets. These Movie Maker peaks can occur on different frames. Check entry and impact stalls separately in live play before drawing conclusions about frame pacing.

#### Live rendering checks

The [battle timing fixtures](../technical/development.md#battle-timing) use seed 42. The field
has a split Imp guard and the siege has a Ballista breaching Stonewatch. At 1080p High the
original three cycles and the ten cycles with fitted detail used the same RX 7900 XT and
Keep less. Counts below are independent peaks during the 100-frame zoom sweep. The first
trial split plants into four groups and reached 319 siege draws. Separating just the smallest
litter kept the sweep to 268. Keep the existing native occlusion and shadow paths until an
alternate pass improves a matched camera view within budget.

| Scene | Previous primitives | Fitted primitives | Previous shadow primitives | Fitted shadow primitives | Draws before / fitted |
|---|---:|---:|---:|---:|---:|
| Field | 1,419,252 | 1,175,683 | 1,026,750 | 821,152 | 177 / 180 |
| Siege | 1,011,253 | 808,932 | 715,710 | 559,335 | 278 / 268 |

The following ranges are the p95 frame time of each cycle, in milliseconds. Use them for
steady rendering only. The Low and 1440p runs used three cycles each. The 1080p figures
exclude the first cycle. Auto was used at 1440p and Keep less at the other sizes.

| Output | Field idle | Field zoom | Siege idle | Siege zoom |
|---|---:|---:|---:|---:|
| Integrated Radeon, 720p Low | 28.34–28.56 | 30.39–31.13 | 25.53–26.03 | 28.07–28.92 |
| RX 7900 XT, 1080p High | 1.85–2.00 | 1.97–2.13 | 1.56–1.60 | 1.78–1.88 |
| RX 7900 XT, 1440p High | 2.02–2.10 | 2.43–2.48 | 1.89–2.01 | 2.35–2.47 |

In the initial 1080p timing run the first entry frames took 447 ms in the field and 506 ms in the siege. The
median over cycles 2–10 was 157 ms and 167 ms respectively. The siege then plays about
2.26 seconds of opening attacks before the player acts. Warm rebuilds took 5.6 ms and
6.8 ms at the median. Returning from the result took 5.9 ms and 9.4 ms. Entry remains a
visible hitch, especially on the integrated adapter where the first entry exceeded a second.
Profile model loading and shader setup before moving any work into map startup.

**Repeated exits.** The [exit checkpoints](../technical/development.md#battle-timing) separate
the map, opening attacks, shot, rebuild, result and return. Four-cycle High runs at 1080p
showed two different retention paths. Leaving the session while the battle was open added
about 6.9 MiB of buffers per cycle. Retiring the field with the session held buffers at
55.31 MiB after the opening. Another 1.22 MiB of textures accumulated per animated siege,
even when the opening shots were replaced with waits. The instant-speed control was flat
after warm-up. Disconnecting the animation queue's completion handler on finish and cancellation
broke the reference cycle. The paired measurements below are menu samples, with Keep less.

| RX 7900 XT High | Earlier cycle 10 video MiB | Cycles 2–10 video MiB | Textures MiB | Buffers MiB | Nodes / orphans |
|---|---:|---:|---:|---:|---:|
| Field | 282.7 | 281.7 | 193.57 | 55.76 | 584 / 0 |
| Siege | 297.9 | 288.0 | 200.07 | 55.32 | 584 / 0 |

All nine warm exits per scene matched at the precision shown. The first entry took 502 ms
in the field and 505 ms in the siege. Warm medians were 157 and 169 ms. The two zoom sweeps
stayed under 2.2 ms p95 each cycle. Profile the command frame separately from steady drawing.

On the integrated Radeon at 720p Low, all six exits also returned to 584 nodes and zero
orphans. Cycles two and three held at 200.2 MiB in the field and 207.0 MiB in the siege.
Cold entry took 337 and 409 ms in this run. Warm entry took 114–117 and 133–143 ms.
Siege zoom reached 29.98 ms p95. Field zoom reached 33.59 ms p95, just over the 30 fps
target. Repeat that sweep before increasing the Low detail budget.

**Entry breakdown.** The 1080p High field spent 333 ms building ground on the first
traced entry, including 219 ms on dressing. Structures took 6 ms and actors 47 ms.
The siege spent 314 ms on ground, 26 ms on structures and 62 ms on actors. The three
large trees dominated prop loading. Only independent ground images and self-contained
scenes now load together, up to 12 requests. The wear layer uses only colour and relief.
The three-cycle follow-up includes the full shot, restore and return path.

| Output and scene | First entry ms | Warm entries ms | Zoom p95 range ms |
|---|---:|---:|---:|
| 720p Low field | 314 | 75, 78 | 30.42–30.98 |
| 720p Low siege | 355 | 119, 99 | 28.45–29.21 |
| 1080p High field | 447 | 393, 185 | 2.13–2.30 |
| 1080p High siege | 570 | 169, 204 | 1.99–8.04 |

The Low zoom outlier did not recur. Warm Low entries improved on both fixtures. The High
sample overlapped other checks and varied widely. The second field entry spent 174 ms
building the view within a 393 ms frame. Repeat in isolation before attributing the
remaining stall to the renderer. All twelve exits reported 584 menu nodes and no orphans.

#### Cold entry with Tactics

The [deployment probe](../technical/performance.md) alternated prefetch off and on for
six fresh Godot 4.8 .NET debug launches. Each used seed 42, normal sight, Keep less,
1080p High and Vulkan on the RX 7900 XT. The hero chose 34 columns after half a second.
Each cell gives the median and range of three runs in milliseconds.

| Frame | Prefetch off | One request per frame |
|---|---:|---:|
| Width prompt | 26.5 (25.4–30.5) | 32.2 (27.6–39.3) |
| Worst frame while choosing | 4.1 (4.1–4.3) | 38.5 (28.3–40.9) |
| Enter deployment | 319.9 (278.6–363.5) | 209.0 (204.2–240.0) |

Keep the paced requests for Tactics. Starting all twelve at once took up to 122 ms on
the prompt frame. Both 28- and 34-column captures kept the six-column deployment strip,
cover and stacks in place. Leaving at the prompt collected outstanding requests without
mounting a field. One 720p Low pair on the integrated Radeon took 390 and 197 ms to enter.
That single pair cannot establish a typical Low saving. The worst frame during the choice
and entry itself still exceed the High frame budget.

Immediate fields and sieges have no width prompt. Overlapping their actor and fort
construction with loading reduced the final wait but gave inconsistent command times.
Keep the original ordering there. The entry hitch remains open for both fixtures.

#### Isolated entry and zoom repeats

The seed 42 probes ran uncapped on Vulkan with Keep less. A one-second process
log screened for competing Godot jobs. The 1080p High field and siege each ran
three fresh processes with two cycles per process on the RX 7900 XT. At 720p Low
the integrated Radeon ran three cycles in one process per fixture. Cold means the
first battle of a process with existing driver caches. Low has one cold sample
per fixture. Times are milliseconds. Zoom covers 100 frames per cycle.

| Scene | Cold entry | Warm entry | Warm return | Zoom p95 range | Worst zoom frame |
|---|---:|---:|---:|---:|---:|
| Low field | 407 | 69–76 | 27.5–28.5 | 30.44–30.52 | 31.59 |
| Low siege | 428 | 111–128 | 28.3–28.6 | 28.66–29.93 | 31.28 |
| High field | 399–448 | 146–196 | 5.6–13.7 | 1.95–2.13 | 3.43 |
| High siege | 453–541 | 154–172 | 10.2–14.1 | 1.77–1.96 | 3.03 |

All 600 Low zoom frames fit 33.3 ms. Cold High entry medians were 442 ms for
the field and 500 ms for the siege. Ground including dressing accounted for
227 and 252 ms at the median, structures 7 and 25 ms, and actors 47 and 70 ms.
The component medians are independent. High first entry compiled 32 surface
pipelines for the field and 43 for the siege. Warm entries compiled none in
that category and still stalled. No entry recorded draw-time compilation.
Keep entry on the optimization list. Ground preparation is the largest measured
component, and the time outside the field builder also needs investigation.

#### Perimeter performance

The raised banks use the same seed, presets and 100-frame zoom sweep as above.
Each row covers three cycles in one process. Peaks include the rest of the battle.

| Scene | Zoom p95 (ms) | Peak draws | Peak primitives |
|---|---:|---:|---:|
| Low field | 33.94–38.51 | 162 | 498,577 |
| High field | 1.92–2.12 | 183 | 1,121,867 |
| High siege | 1.68–1.71 | 261 | 663,095 |

The Low field and High siege ran without a second Godot process. Low's worst
zoom frame took 40.17 ms. All 300 frames met the 20 fps target. The earlier
30 fps margin needs attention. Another Godot process overlapped the end of the
High field run and parts of both field repeats. Treat the repeats (Low p95
34.14–41.38 ms and High 2.01–3.42 ms) as shared-load observations only.
First field entry took 1.31 s on Low and 1.57 s on High after the shader change,
then 518 and 509 ms in the repeat processes. Cache state and concurrent actor
changes prevent assigning that difference to the ground.

#### Roster and encounter checks

The [smoke suite](../../tools/smoke-godot.ps1) reads [creatures.csv](../../src/Core/data/creatures.csv)
in catalog order. Each page puts up to seven stacks on each side of an unfortified Stonewatch.
Basic Tactics holds the view at deployment. Counts start at 100 on each page and increase in
catalog order. The log checks the width, fort level, requested texture tier and every mounted
model against the page, including duplicates. A missing rig or guard fails the check even if a
procedural replacement looks plausible. The asset tests check the source paint files.

The painted baseline covers all 189 IDs on High and Low across 14 pages per tier.
The observations in the table compare deployment at frame 24 with the original eleven `game-actor-counter-*` encounters at 1600 × 900. Each uses
one Phoenix attacking a large stack on grass. Seed 42 and 20 fps keep the approach and
counterattack comparable. Look at frames 26–27 for first contact, 34 for rest, 37 for
wind-up, 40–41 for the counter and 44 for recovery. The log must show the counterattack.
The motion review samples one representative per family. The rest of the roster was
reviewed standing. The [painted guard meshes](../../tools/guards/README.md) have
weighted surfaces and shared geometry. They have no independent joints.

| Family | IDs | Pages | Camera observations and next art work |
|---|---:|---|---|
| Haven | 18 | 01–02 | The Griffin pair and both mounts have clearer gaps. The Champion charges low but rider and horse move together. |
| Sylvan | 18 | 02–03 | The Pegasus lifts into the counter. Its four-digit count clears the moving wing. The paired wings still bend as one surface. |
| Academy | 18 | 03–04 | The Iron Golem holds its brace longer. Blue plates separate the Snow Maiden and Enchantress from snow. |
| Necropolis | 18 | 04–06 | The Bone Dragon keeps its jaw in profile during wind-up. The thin wing struts need an articulated shoulder for a full fold. |
| Inferno | 18 | 06–07 | Packed Pit Fiends and Juggernauts have separate silhouettes. The Pit Fiend turns into the hit with its weapon fixed to its body. |
| Dungeon | 18 | 07–08 | The Manticore rises clear of its plate. Its face briefly meets the Phoenix wing at contact. |
| Stronghold | 18 | 08–09 | The Roc lifts both wing tips on approach. Its base and count stay visible through the dive. |
| Swamp Bestiary | 18 | 10–11 | Both Hydras retain their head spread. A Hydra springs forward with all heads together. Separate necks would make multi-head attacks clearer. |
| Conflux | 14 | 11–12 | The two fire spirits stand out on ice and lava. The Fire Elemental and Phoenix have similar highlights at contact. Watch the bases. |
| Dragon Utopia | 9 | 12 | The outer column keeps the green and purple wings apart. The Green Dragon's snout holds its length through the backswing. |
| Neutral | 22 | 12–14 | The Timber Wolf springs under the Phoenix wing. The Efreet's floating body and its low count leave the base visible. |

#### Articulated creatures

[ADR-749](../../memory-bank/decisions/presentation-battle.md#adr-749-articulated-battle-creatures-2026-12-22)
and [ADR-815](../../memory-bank/decisions/presentation-battle.md#adr-815-skinned-haven-combat-models-2026-12-28)
cover 57 battle models. [CreaturePose](../../src/Core/EternalWars.Core.Domain/Presentation/CreatureRig.cs)
selects the exact IDs and samples local joint angles. [HavenActor](../../src/Godot/EternalWars.Godot.Shared/Battle/HavenActor.cs)
loads the [18 skinned GLBs](../../tools/haven/README.md) for Haven. [CreatureMesh](../../src/Godot/EternalWars.Godot.Shared/Battle/CreatureMesh.cs)
builds the other 39. Each uses one opaque surface. [BattleCreature](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleCreature.cs)
shares the skin binds and creates a skeleton per stack. Travel turns the body into its path.
A melee swing aims during wind-up and holds that bearing until recovery. The existing hit,
movement and death cues drive the joints. The shader adds breathing and colours the surface
in bind space so markings follow the bones. The adventure guards remain available for all IDs.

| Models | Roster page | Bones | Triangles per body | Camera check |
|---|---|---:|---:|---|
| Bone Dragon, Ghost Dragon | 06 | 17 | 2,124–2,154 | Check the open ribs and separate wing fingers. Watch the Bone Dragon turn back over the wall in `game-siege-threshold` at 118, 128 and 158. |
| Red, Green, Azure, Gold and Black Dragons | 12 | 17 | 1,986 | Compare the membrane with the bare wing. Keep the four-digit count below the downstroke. |
| Lancer, Champion | 01 | 18 | 3,852, 4,486 | Follow the upright and couched lances into contact. Check the riders against mail and cloth barding. |
| Dark Knight, Death Knight | 05 | 14 | 1,751–1,801 | Check the weapon clears the adjacent body at rest, lowers into contact and rises again. The bridle and the seat move separately. |
| Hydra, Chaos Hydra | 11 | 19, 25 | 1,934, 2,746 | Follow the centre head, then the outer pair or pairs. Compare the three and five distinct necks at rest and during recovery. |

Use the [capture commands](#reproduction) on both tiers. Filter the counters to
`bone-dragon`, `green-dragon`, `champion`, `death-knight`, `hydra` and `chaos-hydra`.
The matching painted and jointed frames for the Bone Dragon, Green Dragon, Champion and
Hydra use the same camera and seed. Compare frames 34, 37, 40 and 44. The thin wing tips
now sweep independently of the ribs. The Champion’s weapon stays above the horse’s nose
until the rider leans forward. The Hydra’s outer heads remain back as the centre head
reaches the Phoenix. The small heads sit closer together on the Chaos Hydra at deployment.

At 2560 × 1440, budget a packed dragon around 94 × 78 px and a medium body around
68 × 57 px. Keep the [geometry limits](../technical/geometry.md#authoring-limits) of
10,000 and 6,000 triangles respectively. Check the actual runtime counts in the
`Battle rig` log. The imported asset audit cannot count an in-memory mesh.
Preserve the painted models for other silhouettes until matching frames show that a
new body reads at both zoom limits.

The initial 22 rendered checks cover the six counters, flight, control, mirroring, missing art,
gate crossing, crowded deployment and five roster pages on both tiers. The flight click
missed its target in a 1920 × 1080 recording. At the specified 1600 × 900 the log confirms
the Bone Dragon countered the Imp. Check the actual recording size before judging an input failure.

In the 2560 × 1440 High deployment with one Bone Dragon, the settled frame fell from
762,678 to 701,712 triangles with 298 draws in both captures. These figures include
the whole field. Use Movie Maker to compare geometry and the live probe for timing.

The Vulkan RX 7900 XT High probe at 1920 × 1080 (`-Battle Spells -Restarts 2 -Seconds 5`,
seed 42) recorded 1.35 and 1.50 ms p95 with three zones active. Both cycles returned to
584 menu nodes and zero orphans. Entry took 688.78 and 195.84 ms. These measurements
include scene creation and loading. They do not isolate the cost of the skeleton.

#### Feathered flyers

The [wing builder](../../src/Godot/EternalWars.Godot.Shared/Battle/CreatureMesh.Feathers.cs)
layers shorter feathers on both faces. The secondaries move with the forearm.
Three groups of primary feathers follow the wrist, closing on the upstroke and
spreading on the downstroke. A short move uses one beat and a longer move uses two.
The same flight arc tucks the legs and spreads the tail. Each model retains one opaque
surface. Vertex alpha controls light at the feather tips on the Fire Bird, Phoenix and
Thunderbird. It leaves the silhouette opaque.

| Models | Roster page | Bones | Triangles per body | Camera check |
|---|---|---:|---:|---|
| Griffin, Royal Griffin | 01 | 29, 27 | 4,330, 4,398 | Check the folded and raised wings, the forward rake of the talons and the Royal Griffin’s collar. |
| Radiant Spirit, Seraph | 02 | 30, 29 | 4,258, 4,044 | Compare amber and white flight feathers. Follow the blade through contact in `game-actor-pursuit-seraph`. |
| Pegasus, Silver Pegasus | 03 | 24 | 2,791 | Follow the rider and weapon as the forelegs reach and the hind legs trail. Check the rider between the wings. |
| Fire Bird, Phoenix | 03 | 21 | 2,076 | Check the red and gold plumage side by side, the tail streamers in flight and the Phoenix’s rise. |
| Roc, Thunderbird | 09 | 21 | 2,004 | Follow the beak and talons into contact. Look for pale blue tips on the Thunderbird. |

Run `game-actor-flight`, `game-actor-rebirth` and `game-actor-counter-*` using the
[fixture commands](#reproduction). Compare the Roc and Pegasus at frames 34, 37,
40 and 44 with the same seed on the painted baseline. On the 20 fps counter routes
the Phoenix approaches during frames 15–20. On the separate 10 fps rebirth route
inspect the fall, flash and return during frames 25–33. Check the siege at deployment
with Griffins on opposite sides, then the summoned Pegasus beside the cart.
The roster check compares the expected ID and model type for each stack, including duplicates.

At 2560 × 1440 High, the settled crowded Castle view with two Griffins, a Phoenix and
a Bone Dragon used 639,774 triangles and 298 draws. The matching view with the three
feathered guards used 701,712 triangles and 298 draws. Both include the whole field.
Use these counts to check geometry. Movie capture includes encoding time.

#### Weapons on foot

The [infantry builder](../../src/Godot/EternalWars.Godot.Shared/Battle/CreatureMesh.Infantry.cs)
shares the leg joints and varies the torso, armour and head. The [weapon builder](../../src/Godot/EternalWars.Godot.Shared/Battle/CreatureMesh.Weapons.cs)
anchors the blade to the wrist. The pike owns both grips and the forearms follow them.
An archer pulls a single joint shared by the string and rear hand. The string returns
during the first quarter of the arm's recovery. The Marksman raises a rigid stock.
Both launch from the fitted weapon at full aim. Keep the existing projectile duration.

| Models | Roster page | Bones | Triangles per body | Camera check |
|---|---|---:|---:|---|
| Footman, Crusader | 01 | 16 | 2,286, 2,518 | Compare the round and kite shields. Watch the separate sword arm clear the shield. |
| Pikeman, Guardian | 01 | 18 | 1,922, 2,262 | The pike turns from upright to level. The Guardian hits first at frame 26. |
| Zealot, Inquisitor | 01 | 17 | 1,970, 2,082 | Keep the mace and square hammer visible on the backswing. |
| Archer, Marksman | 01 | 18, 17 | 2,194, 2,314 | Follow the string hand and the crossbow's second shot at frames 36–42. |
| Monk, Priest | 01 | 16, 17 | 1,588, 2,172 | Check the open palm in `game-actor-return-fire` and the Priest’s upright censer. |
| Paladin, Sacred Warrior | 02 | 17, 18 | 1,904, 2,236 | Check both hands on the hilt at contact in `game-actor-counter-sacred-warrior`. |
| Hunter, Arcane Archer | 02 | 9 | 552–586 | Compare the quivers, green hoods and illuminated tips. Follow the Hunter's string hand. |
| Iron Golem, Golden Golem | 04, 14 | 8 | 1,092 | The forward fist clears the plate at contact. Check the visor and stepped chest plates. |
| Animated Armor | 04 | 10 | 1,040 | The grip turns the sword into the strike after the long brace. |
| Pit Fiend, Pit Lord | 07 | 17 | 1,424, 1,440 | Watch the serrated blade rise past the folded wings and the bright edge on the Pit Lord. |

Compare the [counter scenes](#reproduction) at frames 34, 37, 40 and 44. For the Guardian
use 21, 23, 26 and 30 because of first strike. Compare roster pages on High and Low.
At 2560 × 1440 High the settled crowded Castle view with eight replacements used
522,743 triangles and 300 draws including 94 shadows. The matched painted infantry
baseline used 639,774 triangles and 298 draws including 92 shadows. The difference
covers the whole scene. Use the logged mesh counts above for individual bodies.

#### Four-legged creatures

[BeastMesh](../../src/Godot/EternalWars.Godot.Shared/Battle/BeastMesh.cs) attaches each leg,
neck and tail to the same skin as the body. The forelegs and opposite haunches step together.
The paws tuck during the flight arc and reach forward at contact. Fur uses the existing
bind-space coordinates. Its fine streaks fade with distance. Gorgons use the scale pattern.

| Models | Roster page | Bones | Triangles per body | Camera check |
|---|---|---:|---:|---|
| Timber Wolf, Dire Wolf | 12, 13 | 13 | 680 | Look for the pale muzzle, opening jaw and brush tail on both coats. |
| Hell Hound, Cerberus | 06 | 13, 19 | 804, 1,440 | Follow the separate jaws. The outer heads spread before turning towards the target. |
| Wolf Rider, Wolf Raider | 09 | 16 | 1,032, 1,052 | Watch the sword lower as the mount bites. The rider remains seated through the stride. |
| Manticore, Scorpicore | 08 | 18 | 1,348 | Follow the hooked tail over the wing and the point past the shoulder. The Scorpicore has a luminous barb. |
| Moon Doe, Unicorn | 03 | 11 | 770, 702 | Separate the paired antlers from the single horn. Watch the neck lower into a charge. |
| Hell Charger, Nightmare | 06 | 11 | 750, 1,078 | Keep the glowing hooves visible below the Nightmare's bronze plates. |
| Gorgon, Mighty Gorgon | 10 | 10 | 940, 820 | Compare the blunt and pointed scales. Both heads dip before the hit. |
| Mammoth | 13 | 12 | 1,106 | Watch the trunk curl between the tusks as the head lifts. |

Use the [capture commands](#reproduction) on both tiers. For the counter scenes compare
frames 34, 37, 40 and 44 with the same seed on the painted baseline. On the pursuit
routes, the Iron Golem defends after the opposing stack waits. Check the first step,
the middle of the stride or flight, and the landing before the next round.

#### Crowded deployment

At 1440p High the crowded Castle fixture uses 14 stacks and three machines. With touching
ranks fitted for height it peaked at 1,012,282 triangles, 297 draws including 93 shadow draws
and 486 MiB. The first Movie Maker sample exceeded 16.7 ms. These are deployment counts,
before spells or losses. The Archer and Monk counts read beside the flyers. The tighter
fit costs some detail on tall figures but keeps more of each neighbouring body visible.

The reinforcement variant plays through the opening attacks. Call the Herd adds two Pegasus
in one stack beside the cart. At frame 117 the new count, the Footman above it and the
active Bone Dragon ring are all visible. The Phoenix has moved into the open field.

The packed flyer check uses roster page 12. On both texture tiers the green dragon
clears the purple dragon's body and the next two pairs have distinct silhouettes. In `game-siege-walls`
the same armies defend through round one at Instant speed. A second Fire Wall stands two
columns from the first through frame 164. The debug log counts the mounted zones. The
engine test also covers two coincident walls expiring a round apart.

The gate save check plays the normal Ballista shot, quicksaves in combat, resolves the siege,
returns to the map and quickloads. The rebuilt gate must show a breach. At frames 102 and 181
the same Pikeman was active with the same reach, stacks, moat, bridge and flanking walls.

#### First impact and sustained zones

The [Spells probe](../technical/performance.md#battle-timing) uses the crowded Stonewatch
roster, seed 42, normal casting speed and Keep less. It follows one spell each round and
holds round five for ten seconds. The summoned stack, Fire Wall, Thornwall and Darkness
must remain visible together, including after rebuilding the field.

Godot 4.8 .NET, Vulkan Forward+, uncapped, three fresh processes per build and adapter.
The original trials and the 1080p repeats overlapped other Godot workloads. Treat
those figures as observations under load and exclude them from isolated comparisons.
The table gives medians and ranges in ms. The command frame includes simulation and view
work. The impact row measures the frame in which damage first plays. Travel takes about
a quarter second on the battle clock. The original effect showed damage during the command.

| Phase | RX 7900 XT, 1080p High | Integrated Radeon, 720p Low |
|---|---:|---:|
| Original Meteor Shower command | 30.00 (27.72–31.43) | 57.45 (57.05–94.39) |
| Meteor Shower command | 18.57 (15.18–24.34) | 26.91 (25.95–28.66) |
| First damage frame | 3.49 (3.29–3.94) | 26.09 (25.67–28.34) |
| Call the Herd command | 21.65 (18.56–27.71) | 35.25 (35.00–36.87) |
| Fire Wall command | 9.18 (7.85–9.68) | 25.66 (25.28–25.87) |
| Three zones, frame p95 | 1.71 (1.48–1.75) | 27.62 (27.20–27.90) |
| Three zones, GPU p95 | 1.25 (1.22–1.27) | 26.55 (26.25–26.82) |

Across the sustained samples High drew 21,020 frames, peaking at 399 draws, 1,043,218
triangles and 385.6 MiB. Low drew 1,144 frames, peaking at 335 draws, 547,698 triangles
and 276.1 MiB. Worst frames were 2.96 and 29.85 ms respectively. All six returns reached
584 menu nodes and zero orphans.

The original Meteor Shower, Fire Wall and Thornwall together triggered ten surface
compilations on High and six on Low. One Low Thornwall command stalled for 929 ms.
The hidden shader warm-up now draws a pulse, a meteor, zone paint and a thorn batch.
All five spells recorded zero new pipelines in all six runs. Driver caches were retained
and machine load varied between runs. The comparison cannot isolate shader cost from
the change to playback or establish the cost of a fresh driver cache. Profile the remaining
High command spikes separately from impact and sustained rendering.

On the same RX 7900 XT at 1440p High, three cycles in one process put the first
Meteor Shower command at 15.90 ms and repeats at 2.66 and 2.30 ms. Its first damage
frames took 3.47, 2.83 and 2.96 ms. Call the Herd still took 20.56, 14.72 and 14.41 ms.
Check guard loading and creation of the new stack before adding more shader samples.
Across the three ten-second holds, frame p95 was 1.87–2.17 ms and the worst frame
took 11.70 ms. Menu nodes and orphans stayed at 584 and zero.

#### Frame pacing with a summon and three zones

The five-second holds ran three times per preset in one process with Keep less.
The table gives the range of mean FPS, medians of the per-cycle frame and viewport
percentiles in ms, and the worst whole frame with its process frame number.
The 720p and 1080p runs had no competing Godot process in the one-second samples.
The 1440p runs overlapped other rendering jobs. Use them as observations under load
and exclude them from comparisons between presets.

| Output | FPS | Frame p50 / p95 | CPU p50 / p95 | GPU p50 / p95 | Worst ms @ frame |
|---|---:|---:|---:|---:|---:|
| 720p Low | 37.7–39.0 | 25.79 / 26.88 | 0.67 / 0.83 | 24.97 / 26.06 | 29.37 @ 2157 |
| 1080p High | 710–718 | 1.38 / 1.53 | 0.32 / 0.41 | 1.25 / 1.33 | 27.71 @ 8131 |
| 1440p Medium | 568–583 | 1.68 / 1.94 | 0.48 / 0.60 | 1.46 / 1.53 | 13.39 @ 5264 |
| 1440p High | 480–551 | 1.89 / 2.48 | 0.64 / 0.96 | 1.56 / 1.71 | 27.98 @ 11310 |

Low sustained 30 fps throughout the holds. One of 10,717 High frames at 1080p
exceeded 8.33 ms. The trace shows no new pipeline at that spike. Its cause is
unresolved. At 1080p the first Meteor Shower command took 15.04 ms and damage
played about 250 ms later on a 3.44 ms frame. The two warm commands took 1.90
and 1.42 ms. Call the Herd took 17.30, 10.78 and 10.07 ms. All spell phases
were free of new pipelines. Cold entry to the crowded scene took 457 ms on Low
and 526 ms on High. Actors alone took 146 and 129 ms respectively.

A second 1440p check used the revised formations in the shared workspace.
Both presets reached 397 draws and 1,030,660 primitives with three zones.
Medium ran alone at 1.88–1.93 ms p95 with a worst frame of 13.39 ms.
High reached 2.00–4.08 ms p95 with a worst frame of 23.76 ms. Separate roster
renders started during that run. It cannot certify isolated High performance.

#### Cost of the first summon

A separate 1080p High run repeated the spell sequence ten times with the default
180-frame hold. Each cycle started a new game in the same process. The arrival
timers below refer to the first Pegasus before restore. The log also records a
later arrival during quick combat, when the guard is already available.

| Call the Herd, ms | First cycle | Median of cycles 2–10 |
|---|---:|---:|
| Whole frame | 19.66 | 12.79 |
| Synchronous command | 16.52 | 10.11 |
| Guard lookup and loading within command | 9.23 | 8.25 |
| Building and attaching the stack within command | 0.36 | 0.27 |

The guard lookup alone used almost the full 8.33 ms frame budget. Test preparing
the requested guard while the player aims the spell. Measure the spellbook,
cancel and cast frames together to catch any displaced stall. The first Meteor
Shower command spent 8.86 ms in synchronous execution and subsequent commands
spent 0.38–0.72 ms. None of the 50 casts compiled a pipeline.

All ten exits returned to 584 nodes and zero orphans. Menu video memory rose
from 302.3 to 303.4 MiB in cycle four and stayed there through cycle ten.
Buffers stayed at 54.82 MiB. Resource counts settled at 107 from cycle three.

#### Crowded siege memory and pipeline checks

The 1440p RX 7900 XT runs used `-Battle Spells -Restarts 3 -Seconds 5`, seed 42 and
Vulkan. Each row covers three trips from the menu through the map, battle, rebuild
and return. Values are peak video MiB for each phase. Other rendering jobs overlapped
these runs, so use the counts for sizing and exclude these timings from speed comparisons.

| Preset and memory setting | Map before entry | Three zones | Entire run | Map after return | Menu range |
|---|---:|---:|---:|---:|---:|
| Medium, Keep less | 424.9 | 451.2 | 454.3 | 449.7 | 397.3–398.5 |
| High, Keep less | 563.5 | 491.3 | 778.9 | 591.6 | 347.2 |
| High, Auto | 563.5 | 482.7 | 776.0 | 588.6 | 347.2 |

With the three zones visible, all nine samples peaked at 398 draws including 96
shadow draws, and 1,057,914 primitives including 606,798 shadow primitives. The
largest High allocation occurred during return. Auto allowed four, one and eight
town layouts as system memory changed. This single-town fixture tests the held map
and policy selection. It cannot establish the cost of filling a multi-town cache.
Every exit settled at 584 menu nodes and zero orphans.

The [frame traces](../technical/performance.md#battle-timing) distinguish first use
from recurring setup. On the second and third entries the crowded siege still
compiled three surface pipelines on Medium and five on High, plus three
specializations on both. No draw-time compilation occurred on those frames.
Check which resources are recreated on entry before expanding spell warm-up.

#### Live camera and LAN privacy

The local [battle view check](../technical/performance.md) runs live commands with the
read-only viewer and an uninvolved host view. At 1080p High, seed 42, the field and Haven
siege kept the battle camera through the opening, shot, restore and result. The restored
siege kept the breach. Neither view offered commands. The hidden field attached zero
children, including during restore. Both runs returned to the original adventure camera.
This checks scene construction, not every managed allocation.

The TCP test runs Blue on the host and Red on a loopback client. Green joins on a second
connection during the fight. All three use the same build, protocol 12 and view schema
`D671778D29041F65` on `A.B..C` with seed 1 and permanent reveal. Blue and Red agree on
every cell action, opening events, retreat and surviving army. Green sees the defeated hero
leave but receives no battle snapshot, pending decision or combat events. A remote player
has no general spectator seat (ADR-195). This does not test two physical displays.

#### Battle input and compatibility

Use the [battle controls](../design/presentation/battle.md) with the five `game-battle-pad*`
scenarios below. Check focus after each change of window, then check the next command in
the log or its effect on the field. A visible button alone cannot establish focus.
The deployment and spell tests still use the pointer to select cells.

On the RX 7900 XT, the five scripted routes and 20 compatibility scenarios passed
under Vulkan. The sample includes both timeline positions at 720p, 1080p,
2560 × 1080 and 1440p, hot-seat deployment, a restored breach and replay takeover.
The two settings routes and the 720p report also passed under Direct3D 12.

For the hardware pass, connect a mapped controller and record its model, connection,
OS and display scale. Repeat the 720p route with the mouse stationary. Hold and release
the D-pad at the first and last setting, then tap A once and check that only the grid
changes. Close with B and issue Wait once. Cover Combat settings with F10 and check
that B returns to the same option. Repeat the deployment and Teleport cancellations
with the physical B button. Check that release sends no placement or spell command.
In a paused replay, confirm that only viewing controls are available.

#### Display checks

The original RX 7900 XT logs contain 64 Vulkan surface capability failures in
`game-battle-pad` and 106 in `game-battle-report-720p`. The failures occurred in
`swap_chain_resize` with VkResult −13 even though Movie Maker produced frames.
Both scenarios passed independently on the same adapter with Vulkan and Direct3D 12.
The previously failing Windows export also passed its 60-frame Vulkan launch check on
retest. This intermittent failure has no confirmed root cause. Keep the driver default
and use the [device checks](../technical/godot-playtesting.md) on any recurrence.

#### Reproduction

Run from the root with the [local toolchain and imports](../technical/development.md#running-the-apps) ready. Set `$env:GODOT` to the 4.8 .NET console executable. Use a fresh capture folder and keep the original scenario names.

```powershell
dotnet build EternalWars.sln
$out = Join-Path $PWD ".shots/battle-art-$(Get-Date -Format yyyyMMdd-HHmmss)"
$views = 'game-fog-grove,game-ridges,game-battle-3d,game-battle-narrow,game-battle-zoom,game-necromancy,game-town-shell,game-siege-fort,game-siege-citadel,game-siege-gate,game-siege-low,game-battle-budget,game-battle-zone'
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only $views -Out $out
$coverage = 'game-field-*,game-fortress-*,game-battle-inferno-budget,game-battle-marsh-low,game-battle-ice-medium,game-siege-earthquake,game-siege-keep*,game-siege-threshold'
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only $coverage -Out "$out-coverage"
$actors = 'game-actor-*,game-engine-*,game-cast-*,game-battle-magic,game-battle-control,game-battle-mirror,game-battle-teleport,game-meteor-rubble,game-shot-factor,game-battle-report-720p'
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only $actors -Out "$out-actors"
$encounters = 'game-roster-*,game-deploy-*,game-bank-churchyard,game-siege-crowded,game-siege-reinforcements,game-siege-walls,game-siege-reload,game-replay-viewer,game-replay-take-over,game-replay-computer-battle'
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only $encounters -Out "$out-encounters"
$layout = 'battle-hud-*,game-battle-grid-only,game-battle-reach-only,game-battle-missing-art,game-battle-pad*,game-tournament-hot-seat'
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only $layout -Out "$out-layout"
```

Inspect the following frames in the captures. Keep the fixture seeds for outcome checks. A `-Seed` override deliberately skips the text assertions because hit rolls and targets can change.

| Scene | Frame | Check |
|---|---:|---|
| `game-battle-3d`, `game-battle-narrow` | 24, 34 | Footmen and Imps read against the grove. The last row clears the collapsed log. |
| `game-battle-zoom` | 32, 40 | Inspect the closest silhouettes and the far extent of the ground. |
| `game-necromancy` | 61, 63, 68 | Carry the first stack down its zone, place it and refuse the second drop outside the zone. |
| `game-siege-fort`, `game-siege-citadel`, `game-siege-low` | 59 | Compare the dry threshold, bridge with grid and reach off on Medium, then both towers on Low at 720p. |
| `game-siege-gate` | 59, 98 | The Ballista destroys the gate. The bridge and neighbouring walls survive. |
| `game-battle-budget` | 84 | Check the damaged wall and the full frame counters at 1440p. |
| `game-battle-zone` | 130 | The Shadow bookmark selects Darkness. Verify the cast and the persistent zone on the target. |
| `game-field-*` | 24 | Compare the 19 grounds, the reach boundary over ice and sand and the ends of the dividing cliffs on rough and rocky terrain. |
| `game-fortress-*` | 59, 98 | Check each of the eight playable towns. Require the gate destruction message and inspect the open passage, adjacent targets, roofs and yard. |
| `game-battle-inferno-budget` | 59, 98 | Inspect the lava channel, breached gate and full frame counters on High at 1440p. |
| `game-battle-marsh-low`, `game-battle-ice-medium` | 59 | Check Bestiary at 720p without atmosphere and Dungeon on foreign ice with both overlays off. |
| `game-actor-flight`, `game-actor-rebirth` | 29, 31 | Check the Bone Dragon's lift and ground marker, then the Phoenix returning to its base after retaliation. |
| `game-actor-pursuit-*` | 22, 31, 43 | Check the Manticore's takeoff, the three heads of Cerberus, the seated Wolf Raider and the Unicorn's stride at 30 fps. |
| `game-actor-counter-*` | 26, 34, 37, 40–44 | Compare first contact, wind-up and retaliation. The target starts to flash before the attacker finishes recovering. |
| `game-roster-contrast-*` | 24 | Compare Academy casters on snow and elemental silhouettes on ice and lava with their grass pages. |
| `game-actor-crossbow` | 36–42 | Watch the Marksman level the stock, fire a second time and recover. Check both hits against the Iron Golem in the log. |
| `game-actor-return-fire` | 11–45 | Follow the Hunter's shot and the Monk's return shot. Check the hit flash and stack count at each end. |
| `game-engine-glaive`, `game-engine-catapult`, `game-engine-cannon` | 64, 111, 119 | Follow the spinning miss, high stone and cannon shot. Inspect the cart and the tent healing the Archer. |
| `game-cast-*`, `game-meteor-rubble*` | 73–85 | Compare the three wall silhouettes and Consecrate against their cells. Check lightning, revival, the summoned stack and meteor impacts. Compare the same rubble at Normal, Fast and Instant speed. |
| `game-battle-control`, `game-battle-teleport`, `game-battle-mirror` | 120–140 | Check facing and ownership, both ends of a transfer and independent appearance of the copy. |
| `game-roster-*`, `game-siege-crowded` | 24, 56 respectively | Check labels on adjacent ranks, second columns, hovering bodies and the outer machine column. |
| `game-siege-reinforcements` | 117 | Check the summoned Pegasus stack between the Footman and the cart after Call the Herd. |
| `game-siege-walls` | 48, 155 | Compare the first wall with the pair in round two. Check that the gap between them stays open. |
| `game-battle-missing-art`, `game-battle-grid-only`, `game-battle-reach-only` | 24 | Check the fallback figures and each overlay separately against the grass. |
| `game-battle-pad` | 36, 43, 47, 50, 55 | Open settings by mouse. After F10, return to the grid option, then its opener. W passes play to the Archer with reach still lit. |
| `game-battle-pad-720p` | 28, 39, 58, 73, 89, 95, 115, 124 | Enter with the D-pad, wrap the settings rows and issue Wait with A. Check that F10 protects the Archer’s turn, then finish with Quick combat and B. |
| `game-battle-pad-deploy` | 61, 71, 86, 95 | Cancel a drag with B and a selection with Escape. Check the original 60 Skeletons after empty clicks and their new position after a fresh drag. |
| `game-battle-pad-spell` | 134, 139, 157, 171, 188 | Close settings over Teleport’s second aim. Disarm, reopen the book, turn both ways with the shoulders and select Teleport again. Check the single transfer. |
| `game-battle-pad-replay` | 87, 92, 97, 115, 123 | Open and dismiss settings on Sandro’s paused battle. Continue the report with A and verify the replay bar remains. |
| `game-tournament-hot-seat` | 230 | Inspect Malphor's deployment strip and Grimwald's army after the handovers. |
| `game-deploy-28`, `game-deploy-34`, `game-bank-churchyard` | 54, 54, 34 | Compare the six-column deployment strips with the bank's immediate 30-column fight despite Expert Tactics. |
| `game-deploy-leave` | 25 | Leave the width prompt unanswered. Check that the log collects the pending art without opening a field. |
| `game-siege-reload` | 59, 102, 181 | Compare the intact gate with both breached views and the active unit after loading. |

#### Completion checklist for implementation

- [x] Check deterministic placement, terrain mappings, reserved space, siege layout, close ranks and independent expiry of overlapping walls in the engine-free suite. Verify all mounted guard IDs at both texture tiers.
- [x] Exercise widths 28 and 34, an unfortified town, a bank, a full siege with reinforcements, deployment drag and a save taken after gate destruction. Compare the rebuilt view, replay, takeover, computer battle and quick combat.
- [x] Sample both timeline edges and replay controls. The battle HUD samples cover 720p at 200%, 1080p at 150%, ultrawide and 1440p at 100%. Check the shot factor, report, layout, Earthquake, control, mirror and teleport scenarios.
- [x] Build the solution, run the full tests and guard, and repeat field and siege profiling on both adapters. Inspect the map and editor with shared assets.
- [x] Exercise missing guard art, target the keep and both towers beyond the grid, trace cold entry, and verify two concurrent Fire Walls in a full siege.
- [x] Measure first impact and a sustained fifth round with a summoned stack and three simultaneous zones on both adapters. Verify the restored field.
- [x] Profile first-cast command spikes and cold entry separately from playback. Repeat both Low zoom sweeps without competing Godot jobs.
- [ ] Reduce entry and summoned guard loading costs, then recheck the High frame outliers and repeat 1440p High timing without competing renders.
- [x] Capture the 30 battle HUD layouts at the requested sizes, exercise grid and reach separately, check Instant combat and camera return, and inspect the hot-seat tournament deployment.
- [x] Review standing silhouettes on both texture tiers, packed wings and one counterattack per family. Identify candidates for articulated models.
- [x] Compare jointed dragons, mounted troops and Hydras at rest, wind-up, contact and recovery.
- [x] Review the four feathered pairs, their counterattacks, Phoenix rebirth and Pegasus summoning.
- [x] Check [weapons on foot](#weapons-on-foot) during first strike, retaliation, aimed release and crowded deployment.
- [x] Check [four-legged creatures](#four-legged-creatures) at deployment, in pursuit and during retaliation.
- [x] Check scripted controller focus, activation, return, layered cancellation, deployment, spell targeting and read-only replay.
- [ ] Repeat the hardware pass with a physical controller. Godot detected no connected pad during the scripted checks.
- [x] Compare legal targets, opening events and outcomes over TCP, and check battle filtering for an uninvolved seat.
- [x] Verify the local read-only camera on live commands, zero hidden field attachments and the permitted TCP witness view.
- [ ] Inspect resources in an exported build. Collect final approval of the matched frames, zoom and breach sequences, family review and timings before closing delivery E. Record any new decisions in the owning docs, ADRs and roadmap.
