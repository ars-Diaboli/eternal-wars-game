# Bringing the adventure landscape into battle

**Camera review and implementation · 28 December 2026**

For the remaining gaps, see the [camera review after the terrain pass](battle-landscape-review.md).
It compares the same encounter beside a mine and on open ground, then tests the two overlays separately.

## What changed in the game camera

The [battle guide](../design/presentation/battle.md#battle-screen) describes the result (ADR-814).
The [original study](#why-the-gap-persists) and [delivery plan](#delivery-order) below explain the
choices. Compare each pair with the same seed, frame number, resolution, zoom and HUD. These are
rendered games, with no change to the camera or combat rules.

| Matched frames | Before | After |
|---|---|---|
| Grass, seed 42, frame 24 | An even green interior, with two boulders set directly onto grass | Straw crosses the far rank. Short clover and darker soil pick out the feet of the boulders. Both cuts in reach remain distinct. |
| Forest, seed 42, frame 24 | The brown centre loses most of the green seen on the approach | Moss and leaf litter extend through the ranks. The western canopy casts shade into the clearing. The active ring and the Archer remain visible. |
| Grass, seed 697032676, frames 34 and 42 | Isolated rocks at close zoom and a row of bushes parallel to the near edge at wide zoom | Planting follows the wear at the rocks. Staggered foreground groups leave a break in the middle distance. |
| Stonewatch, seed 42, frames 59 and 98 | Small houses beside plain paving and a bare gap after the gate falls | The bridge meets wheel ruts and a branching stone street. Sconces, stepped slate roofs and coping catch light. Broken timber remains to either side of the opening. |

The first pass exposed three problems. Low plants broke the reach contour, bright surfaces showed
scattered dark specks and a grainy rough field hid thin lines. Flattening play-area foliage below
the overlay, keeping chips near outcrops on snow and ice, and filtering rough ground improved those
frames. The original reach fill and boundary stayed in place. Individual lines are still faint
on some mottled and wet surfaces. The stepped boundary matters more than a lighter fill.

The [pattern](../../src/Core/EternalWars.Core.Domain/Presentation/BattleGroundPattern.cs) rasterises
three channels once on entry at four samples per cell. The largest field uses 272 × 224 RGB samples.
The formation, reach and grid use their existing data. All graphics presets reuse the existing
model library. The [faction comparison](#faction-siege-comparison) covers the other seven streets.

### Field terrain comparison

Run `./tools/smoke-godot.ps1 -Only 'game-field-*'` and compare frame 24 at 1600 × 900,
seed 42, with the grid and reach visible. The reference is `c043cf74` with the same troops
and battle camera. Grass and forest are controls. Look for changes beside the formations,
under the movement preview and near the bottom of the view where the HUD cuts off the bank.

| Fields | Before | What to look for now |
|---|---|---|
| Dirt and highlands | Brown or green ground with similar patches of wear | Timber and clay on the woodland floor, pale granite breaking through alpine turf |
| Rough, rocky ground and wasteland | Strong grain across the ranks, with little separation between loose stone and soil | Ochre ledges, lichen on slate, or cracked clay and exposed ribs |
| Sand and beach | The same flat warm interior on both | A caravan and wind ripples inland, a grounded skiff and a foaming wet margin at the coast |
| Snow and ice | The grid crosses pale mottling of similar scale | Blue hollows under loose snow, fine fractures and powder on exposed ice |
| Tundra and stone circles | Similar red-brown fields | Amber foliage and rusty heather on tundra, lichen, a crown of stones and a cairn on the other field |
| Shallows and swamp | A dark, nearly opaque bed makes reach hard to trace | Light sandbars beneath the jetty, dark channels between mossy hummocks in the swamp |
| Cursed lands and coal mine | The chapel and pithead stand apart from the ground | Broken paving at the chapel and short rails by the winch, fading into the approach |
| Subterranean and lava | Even grey rock or fine red speckles | Violet seams by the grotto, bright fissures in the outer basalt and cool rock through the ranks |

The ground and verge share the same curved patches. The pithead rails and the wheel marks
use the same slope. The defending town replaces the smaller group on the right, leaving the
gate, moat and keep clear. The same landmarks persist at Low quality.

All 19 field captures on each side completed without warnings. Inspect the snow and shallow
water landings at frames 29 and 35. Check the intact and broken gates in Inferno and Necropolis
at frames 59 and 98. Medium ice and Low marsh also retained the crossing. These four siege
checks reported 24 texture UID fallbacks to paths. The surfaces appeared intact in the frames.

### Shallow water performance

The live field probe used the `game-field-shallows` map, seed 42, High at 2560 × 1440.
Each column covers three processes with three cycles each. Compare the medians of the
nine per-cycle 95th percentiles for frame times. The middle run dropped below 1 GB of free
memory, so the final run started again with 14.8 GB free.

| Measurement | Before | After, low free memory | After, repeat |
|---|---:|---:|---:|
| First entry, ms | 524 | 802 | 595 |
| Repeat entry, ms | 136 | 258 | 147 |
| Idle frame, ms | 2.03 | 3.56 | 2.40 |
| Idle GPU, ms | 1.68 | 1.63 | 1.71 |
| Zoom frame, ms | 2.22 | 3.57 | 2.20 |
| Shot frame, ms | 2.06 | 3.59 | 2.38 |
| Idle draws / triangles | 161 / 461,176 | 165 / 441,192 | 165 / 441,194 |
| Idle video memory, MiB | 479.4 | 488.0 | 481.3 |

The updated banks cost four draws and reduced the visible triangle count. All menu returns
had 582 nodes and zero orphans. The slowest shot frame rose from 40.1 ms to 56.4 ms on the
repeat. Other work ran on the machine, so the entry and frame timings need a quiet retest
before assigning the difference to the scenery.

### Camera and playback checks

All 45 battle scenarios passed, including all 19 fields and eight fortified towns. The game,
town and editor shared scenery checks also passed. The 48 selected logs contained no errors
and 440 warnings about texture UIDs falling back to paths in 20 scenarios. The earlier baseline
had the same type of warning. No missing surface was evident.

- Use `game-footfall-forest`, `game-footfall-snow` and `game-footfall-shallows` at 1600 × 900.
  At frame 24 the Footman is ready, at 28 he lands, at 29–31 dust or a ripple is visible and
  by 35 it has cleared. Check the Archer's marker after the handover.
- Compare `game-siege-reload` frames 103 and 180. The same breach, rocks, ruts and movement
  outline survive F9. Check `game-siege-keep-instant` at 40 and 50 for removal of protection.
- Check the darkness area in `game-battle-zone` through round two, the Blind effect in
  `game-battle-magic`, controller deployment, replay, quick combat and return to the map.
  At 720p the narrow view retained a clear movement preview. Medium ice with both overlays off
  retained the outer line. The Low siege kept the crossing and the edges of the yard visible.

### Live siege costs

RX 7900 XT, 2560 × 1440 High, Standard profile, seed 42. Each version ran in three fresh processes
with three cycles per process. Values are medians, with ranges in parentheses. For idle, zoom and
the gate shot the value per cycle is the frame-time 95th percentile. Lower times are better.

| Measurement | Before | After |
|---|---:|---:|
| First entry, 3 samples, ms | 524 (453–648) | 539 (472–765) |
| Subsequent entry, 6 samples, ms | 141 (135–167) | 171 (129–265) |
| Idle, ms | 1.85 (1.74–2.22) | 2.00 (1.83–5.40) |
| Zoom, ms | 2.02 (1.96–2.48) | 2.21 (2.10–5.55) |
| Gate shot, ms | 1.76 (1.74–2.42) | 1.98 (1.85–5.66) |
| Restore, ms | 11.55 (9.06–20.04) | 13.73 (9.12–17.87) |
| Return, ms | 13.41 (10.65–33.58) | 11.95 (8.99–28.37) |
| Idle draws / triangles | 289 / 434,025 | 293 / 479,435 |
| Idle video memory, MiB | 520.9 | 521.7 |

The extra four draws and 45,410 triangles fit the [scene budgets](../technical/performance.md#town-scene-budget).
All menu returns had 582 nodes and zero orphans. In this comparison the slowest frame across idle,
zoom and the gate shot was 12.56 ms before and 9.89 ms after. Entry remains a visible hitch. The slowest
repeat requested 12 resources versus seven on other repeats. Map timings also varied in two
of the later processes, so the change in entry time cannot be attributed to the ground alone.
Retain the treatment and continue tracking entry separately. Integrated hardware, exported builds,
human recognition times and a live LAN witness remain unverified.

A separate ten-cycle run of the updated siege (`-Runs 1 -Restarts 10`) took 487 ms on first
entry and a median of 154 ms on repeat entry (140–176 ms). Median 95th-percentile frame times
were 1.85 ms at idle and 2.09 ms during zoom. One idle frame took 38.14 ms and one gate shot
frame took 18.20 ms. Each return to the menu had 582 nodes, 253 resources and zero orphans.
Menu video memory rose from 394.4 MiB to 395.5 MiB on the second return and stayed there through
the tenth.

```powershell
./tools/perf-game.ps1 -NoBuild -Battle Siege -Runs 3 -Restarts 3 -BattleExit Return -Out ".perf/landscape-$(Get-Date -Format yyyyMMdd-HHmmss)"
```

## Faction siege comparison

The [siege street rules](../design/presentation/battle.md#battle-screen) apply to all eight
playable towns (ADR-816). The original seven views shared the same inn and red market roof.
Regional dwellings and moat colours already differed. The comparison below uses the new
village and workshop placements, the fitted street and the new architectural details.

| Defenders | What changed between the two frame 59 views |
|---|---|
| Sylvan | A flat green yard became two worn paths through leaf mould. The braced saplings and hanging lamps carry the tree houses into the gallery. |
| Academy | A broad strip of brown paving became a cool marble court with metal inlays. Gilded dome ribs, basins and an orrery pick out the buildings. |
| Necropolis | The narrow grey lane now crosses dark flagstones edged in pale stone. Small tombs and cyan windows mark the crypt side of the street. |
| Inferno | A uniformly hot moat gained a broken dark crust. The street passes soot, ingots and three furnace stacks, with heat visible in a few joints. |
| Dungeon | The dark yard gained angled joints and violet edge stones. Crystal stores and the lit gate share the colour of the spires. |
| Stronghold | Dust and wheel ruts break up the brown yard. Stockpiled logs, horned hide roofs and drum platforms identify the stockade. |
| Swamp Bestiary | Plank walks cross the wet ground. Nests, a shell-eyed totem and the layered reed roofs frame the crossing. |

### Camera checks for the seven towns

Use the same seed, orders and unmodified game camera in each pair. The `game-fortress-*`
fixtures use 1600 × 900 High, seed 1 for Stronghold and Swamp Bestiary and 42 for the rest.
At frame 59 check the fitted gate and the protected shooter. At 98 compare the posts or broken
stone on each side of the bridge. All seven kept the centre open and the movement contour
readable. The first pass put shrubs on the upper fork and blurred the dirt and moss. Moving
the shrubs behind the gallery and restoring fine surface grain kept the fork visible.

The 29 final scenarios passed with no errors and 255 texture UID warnings in 26 logs. Every
warning used a path fallback. The game used the same field dimensions and camera settings in
each pair. An independent [Haven troop update](../design/presentation/battle.md#battle-screen)
changed the soldiers between captures (ADR-815). Compare the street and structure silhouettes
separately from the actors. In the 1440p Inferno fixture the budget panel obscures the garrison
plate. Use the normal 900p view for the HUD.

- In `game-siege-academy-damage` the dome and ribs fall at one hit point. The brass ring stays.
  In `game-siege-keep-instant` a destroyed keep loses the ring.
- In `game-siege-dungeon-reload` the paving, broken gate and movement contour match at 103 and
  180 on ice. `game-battle-ice-medium` shows the same town with both overlays off.
- At 720p Low with atmosphere off, the Bestiary's plank walk and bridge remain distinct.
  The Bone Dragon clears the opening in `game-siege-threshold`. Its count briefly overlaps the
  gate tower during the move but remains legible.

```powershell
$views = 'game-fortress-*,game-battle-inferno-budget,game-battle-marsh-low,game-battle-ice-medium,game-siege-*,game-battle-pad,game-field-forest,game-battle-zoom'
./tools/find-smoke.ps1 -Only $views | Format-Table Name, Seed, Resolution
./tools/smoke-godot.ps1 -Only $views -Out ".shots/siege-review-$(Get-Date -Format yyyyMMdd-HHmmss)" -Jobs 1
```

### Live Inferno costs

Use the [live siege probe](../technical/performance.md#battle-timing) with the map generated by
`game-fortress-inferno` in place of its default Haven map. Godot 4.8 .NET, RX 7900 XT, Vulkan,
2560 × 1440 High, Standard profile, seed 42, three fresh processes with three cycles to Return
per process. The timings cover the complete builds, including the troop change. The ranges
overlap. These runs give no evidence of a consistent change in frame pacing.

| Measurement | Before | After |
|---|---:|---:|
| First entry, median ms (range) | 510 (471–2,121) | 591 (524–1,084) |
| Repeat entry, median ms (range) | 129 (118–204) | 117 (97–145) |
| Idle, median frame time p95 in ms (range) | 1.97 (1.81–2.25) | 1.85 (1.75–2.66) |
| Zoom, median frame time p95 in ms (range) | 2.06 (1.96–2.32) | 1.99 (1.91–2.25) |
| Gate shot, median frame time p95 in ms (range) | 1.87 (1.83–2.02) | 1.85 (1.73–2.29) |
| Worst frame across idle, zoom and gate shot, ms | 8.34 | 12.27 |
| Idle draws / triangles | 261 / 172,920 | 241 / 184,115 |
| Median idle video memory, MiB | 524.7 | 524.6 |

All 18 menu returns had 582 nodes and zero orphans. The largest first-entry hitch still exceeds
a second. Keep watching first entry separately. These measurements do not cover integrated GPUs
or an exported game.

## Original camera study

**Start with the ground under the armies.** On the adventure map, a gravel road wears into earth at
a gate, plants thin where wheels pass and grass thickens against the wall. Those relationships tell
you where you are. In combat, most of that information sits outside the playable rectangle. Zoom in
and it leaves the picture. Zoom out and the planting traces the shape of the board.

The first delivery should make a meadow and a forest clearing recognisable from the ground around
one obstacle, with the grid and reach on. Then carry the same treatment through the gate at Stonewatch.
Keep the current camera and reuse the scenery library for both trials. Decide what new art is worth
making after seeing those frames.

This proposal follows the [original battle scene work](battle-scene-plan.md). The [battle guide](../design/presentation/battle.md#battle-screen)
describes current behaviour. Terrain recipes, continuous ground, raised banks, fitted cover,
faction streets, animated attacks and destructible gates already work. The comparison here uses
the current game camera and the [adventure map's readability criteria](../design/presentation/adventure-map.md#adventure-map-readability).

## What the camera shows

| Comparison | What stands out | Implication |
|---|---|---|
| Ember March at travel, close and overview zoom, `game-map-camera` 9, 56, 100. Also `game-material-grove` 10 | The gate, road, work plots and woods form one place even at a distance. Up close, bare earth, grass heights, flowers, lit windows and smoke reinforce the same layout. | Carry the relationships between objects and their surroundings into battle. Keep quiet space where players act. |
| Same encounter before and after the switch, `game-field-forest` 9 → 24 | On the map, green growth breaks up the orange leaves around the rider and guard. In battle the centre is a broad brown clearing. Ferns and bright shrubs sit almost entirely outside it. | Give the ground a pattern that continues under the grid. A richer tree line alone disappears at close zoom. |
| Same grass fight, `game-battle-zoom` 24 → 34 → 42 | At normal zoom three rocks cast good shadows but have little soil or growth around their feet. Close in, grass texture and lines fill the view. Far out, a narrow line of shrubs runs along the near edge with bare ground beyond. | Connect the near and far groups through soil, light and low plants. Vary depth along the foreground. |
| Seed 42, frame 24 of `game-field-grass`, `game-battle-grid-only` and `game-battle-reach-only` | Removing lines still leaves broad, empty grass. Hiding reach reveals red-brown wear under the Footman's movement area. The stepped boundary and holes around both obstacles are useful. | Improve the underlying surface first. Then test a quieter fill with the same boundary. |
| `game-field-rough`, `-rocky` and `-subterranean` 24 | The central ridge repeats a similar top and shadow three times. This is most obvious on the ochre caps. The gaps at either end are clear. | Vary the exposed faces within the blocked span and give the segments a shared base. Preserve both gaps. |
| `game-fortress-haven` 9 → 59 → 98 and `game-fortress-inferno` 59 → 98 | The bridge leads through a readable breach. The roof shapes and moat colours distinguish factions. Small detailed houses sit on a wide, evenly finished yard beside much simpler walls. After the gate falls, little around the opening records the impact. | Tie architecture together at the wall foot, bridge ends and doorways. Give the breach broken edges while keeping its centre clear. |

### How much the overlay hides

In the grass comparison, a 120 × 120 px patch of worn soil inside reach lost about **one third of
its red–green variation** with reach on. For each pixel take green minus red in the decoded JPEG,
then subtract the 10th percentile from the 90th. At (460, 270), measured from the top left, the
spread went from 36 to 24 channel levels with the grid held on. Outside reach at (860, 270) it
stayed at 7. This measures the visibility of grass against soil in one patch at 1600 × 900.
Recheck with lossless pairs before tuning opacity.

## Why the gap persists

1. **The surface and its occupants are planned separately.** The map uses [terrain-specific patches](../../src/Godot/EternalWars.Godot.Assets/shaders/terrain_splat.gdshaderinc),
   [plant communities](../design/ground-cover-plan.md) and [shared deposits at the foot of scenery](landcare/README.md#ground-contact).
   The [battle shader](../../src/Godot/EternalWars.Godot.Assets/shaders/battle_ground.gdshader) already has normal maps,
   roughness, wear, shoreline and road treatments. Much of its variation follows noise and distance
   from the rectangle. [BattleStage](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleStage.cs) builds that surface
   before placing the obstacles. The shader receives no footprint telling it where the stone meets the soil.
2. **The middle size of detail drops out.** [BattleLandscape](../../src/Core/EternalWars.Core.Domain/Presentation/BattleLandscape.cs)
   scales ground cover from a nominal 0.29 m outside the reserved area to 0.055 m inside it.
   The latter is 11% of a cell width, about three pixels across at mid-field in the normal grass frame
   before fit and rotation. Tiny flecks and large objects survive. A patch of several plants that reads
   as one shape is harder to see. Most terrains share the same arrangement of banks, approach and foreground.
3. **Light and motion give fewer clues.** The [map atmosphere](../../src/Godot/EternalWars.Godot.Shared/Map/AtmosphereView.cs)
   responds to ground, region, wind and weather. Combat shares the sun and uses a fixed ambient
   colour, preset bloom and conditional occlusion. Water already moves and some imported plants can sway.
   The map's local mist, changing ground light and weather do not accompany the armies. A cavern
   and a clearing can have surprisingly similar light on the troops.
4. **Sieges mix two levels of finish.** [Imported street buildings](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Street.cs)
   stand next to [modular defences](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleFortification.cs)
   and [terraces](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleTownscape.cs).
   The road already bends around the keep. The paving beyond it has few signs of traffic, drainage or use
   that connect it to those buildings. The [town models](town-models/README.md) provide a reference for scale and finish.

## Delivery order

### 1. Ground the meadow and forest clearing

**First change, highest visual return.** Keep the same obstacle positions, models, lights, overlays
and camera for the first comparison. Change only what the ground says about them.

- Use the existing encounter key and the stable obstacle rectangles already available at field
  construction. Plan a few irregular shapes several cells across in Core. Give each a direction,
  a worn middle and a sheltered side. Rasterise wear, shelter and contact into one small battle-local
  texture in [BattleScenery](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleScenery.cs). Build it once.
  Keep the exact tactical mask separate. Compare against a simpler procedural blend before keeping the texture.
- In grass, trail flattened straw out of the worn approach and let clover collect on the sheltered
  sides of ivy boulders. In forest, let a tongue of copper leaves reach across the last rank, with
  dark loam beneath it and moss around exposed roots. Carry the pattern across the ground and the
  bottom of the model using [local material weights](../../src/Core/EternalWars.Core.Domain/Presentation/SceneryContact.cs).
  Break the edges so neither a square stain nor a circular halo traces a footprint.
- In a separate comparison, group the existing litter into short, tapered patches on that same
  pattern. Let colour and roughness carry them at distance. Keep grass low enough for a unit to
  stand anywhere, with no change to the picking plane. Start by redistributing the existing instances.

**Review** the two fields at normal zoom with just the middle of the scene visible. Can a reviewer
distinguish the two places and find each rock's blocked cells? At close zoom check the contact seam.
At far zoom look for a continuous patch after the small meshes disappear. Drop the additional
geometry if the surface alone reads as well.

### 2. Make the field boundary feel natural

Vary the arrangement as well as the asset list in [BattleBiome](../../src/Core/EternalWars.Core.Domain/Presentation/BattleBiome.cs).
Try an open meadow with one wooded shoulder and a second clearing enclosed on two uneven sides.
Cluster the existing props around a bank, then leave a long break. Stagger the near groups in depth
and carry their low growth towards the corners. Shape only the outer [relief](../../src/Core/EternalWars.Core.Domain/Presentation/BattleRelief.cs).
For cliffs, vary crown height, surface and fracture direction across a connected foot. Keep the end
caps and exact occupied cells.

Then isolate [the grid and reach](../../src/Godot/EternalWars.Godot.Assets/shaders/battle_grid.gdshader).
Compare the current fill against a lighter interior with the same contour. Test dark lava, snow,
shallow water and shadowed grass separately. Retain the current fill wherever a legal landing or
a one-cell hole becomes harder to see. Preserve the outside line, deployment and all player settings.

**Review** three locations on the same terrain. Changing only the combat seed can vary blockers
while leaving the landscape key unchanged. Check different map coordinates. Reject rows of plants
that echo the grid, repeated landmarks and silhouettes that touch counts, machine arms or towers.
Include the top timeline and the expanded log.

### 3. Carry the treatment through a siege

Use Haven first. Join rutted earth to bridge planks, darken stone at the waterline and carry
wheel wear into the street. Let small thresholds branch towards the existing inn and market.
Use chipped coping, a darker foundation and warm reflected lantern light to bring the wall closer
to the detail of the houses. Put work props outside the playable yard. In Inferno try a cooled
crust against the moat and soot under the parapet, with a much quieter glow than a spell.

Keep separate pivots for targetable structures. Let a broken gate expose splintered jambs and
dust at the edges of the crossing. Derive persistent damage from visible structure state. Leave
the centre clear, including after reload. Give true combat rubble its own solid silhouette.

**Review** intact, damaged, breached and restored views. Identify the gate, two towers, protected
shooter and bridge without hover help where present. Check a large stack passing through the
opening. Compare Dungeon on ice to confirm that faction identity survives on foreign terrain.
Then review Sylvan, Academy, Necropolis, Stronghold and Swamp Bestiary against the
[faction paintings](../content/faction-art.md) and [existing siege checks](battle-scene-plan.md#siege-camera-checks).

### 4. Add restrained light, motion and reactions

Only start once still frames work with Atmosphere off. Test a subtle terrain-dependent ambient
colour and a falloff in contrast beyond the last rank. Keep the shared sun direction and protect
unit colours. Start with one moving cue per place, such as a gust across the treetops, a wisp
over the far marsh or steam behind the foundry. Keep the middle still during targeting.

Compare a short puff of dry dust, a ripple in shallows and compressed snow at footfall or landing.
Trigger these from existing visible playback cues. Skip, Instant and scene exit must clear them.
Keep spell edges, missiles and hits the brightest moving signals. Disable optional atmosphere with
the existing switch and omit weather particles on Low. Reapply settings on F10 changes and check
the map light, shadows and camera on return.

**Review** idle, movement, a crowded cast and return to the map. Reject motion that looks like a
new target, changes the apparent reach, or distracts from whose turn it is. Cut optional effects first
if entry or frame pacing suffers.

### 5. Expand by terrain family

Use the first named example in each row to test the idea before expanding it. The field captures
show where the current treatment works and where each family needs a different approach.

| Terrain group | Keep | Next treatment to test |
|---|---|---|
| Grass, forest, dirt | Open approaches, identifiable stumps and root plates | Use the pilot's layered growth. Let dirt show wood chips and root scars at woodland edges. |
| Snow, ice, tundra, stone circles | Blue ice, red tundra and the standing stones | Bank snow on one side of obstacles. Scour the other. Carry the direction into ice striations, heather streaks or lichen. Avoid a glowing circle that could read as a spell. |
| Beach, shallows, swamp | The open tide line, palms and mangrove roots | Follow the waterline with broken wrack. Let ripples meet roots and stone. Separate wet peat, olive hummocks and sedge without implying deep water inside the grid. |
| Rough, rocky, highlands, sand, wasteland | Distinct rock profiles, rippled sand and exposed alpine ground | Let scree taper downhill, sandstone bedding cross the ridge and wind scour sand behind rocks. Reduce fine grain where it competes with the grid. |
| Coal, subterranean, lava, cursed | The pithead, crystal pockets, basalt and ruined chapel | Connect pithead to haul marks, crystals to damp seams, basalt to cooled flows and chapel to a broken path. Keep each landmark visible from the normal camera without copying it on both flanks. |

## What must survive each change

- **A five-second look.** Show before and after frames in mixed order, with the usual HUD and
  no hover. Ask reviewers to point to the acting stack, enemy, reachable edge, blocked cells and
  safe gap or breach, then describe the place. Record mistakes and time. Reject new false blockers
  or missed openings. Repeat at 720p Low with Atmosphere off, Medium, 1440p High and both zoom limits.
  At close zoom judge the visible area. The whole field needs to fit at normal zoom.
- **Exactly the same battle.** Extend [BattleLandscapeTests](../../tests/EternalWars.Core.Tests/Battles/BattleLandscapeTests.cs)
  across widths 28, 30, 34 and siege width 36. Keep the 14,000-triangle terrain mesh ceiling,
  level apron, tower and machine clearance, half-length cliff caps and Low subset. Compare legal
  placements, deployment, shots, zone extents and gate targeting across all four grid/reach settings.
  Repeat Wait, gate destruction, reload, replay, quick combat and a LAN witness check.
- **No hidden information.** Follow ADR-736, ADR-737 and ADR-741. Derive the look from encounter
  terrain, coordinates and level, dimensions, ambush, visible cover and supplied siege data. Do not
  read neighbouring map objects, a hidden town layout or the previous viewer's atmosphere buffers.
  Use the existing stable visual samples. Leave game randomness, saves, commands and network messages
  untouched. Keep placement stable through damage, redraw and restore. Release battle resources on exit.
- **Measured cost.** Use the [battle timing protocol](../technical/performance.md#battle-timing) before
  and after each pilot. Compare three fresh runs per fixture on the same adapter and preset. Separate
  first entry, warm entry, zoom, spells, restore and return. Record median entry, frame-time p95 during
  play, worst hitch, draws, shadows, geometry and memory. Repeat ten transitions for retained resources.
  Investigate regressions outside repeat variation before expanding. Measure integrated Low separately.
  Apply the [geometry limits](../technical/geometry.md#authoring-limits) before commissioning any new meshes.

## Baseline evidence and reproduction

Working tree based on `ccf971b3b`, Godot 4.8 .NET, Forward+ Vulkan on RX 7900 XT. These are
scripted game views. The 19 fields use seed 42, frame 24 at 1600 × 900 High. The zoom sequence
uses seed 697032676. The adventure references use seeds 490887328 and 1. The two fortress
sequences use seed 42. Check frame 59 for `game-siege-low` (720p, Atmosphere off) and
`game-battle-ice-medium` (900p, both overlays off). The latter shows how much of the Dungeon
yard remains plain even without lines. Frame numbers start at zero.

| 1440p High capture | Frame inspected | Battle samples | Peak triangles | Peak draws including shadows | Peak video memory |
|---|---:|---:|---:|---:|---:|
| `game-battle-budget` · seed 2095507142 | 84 | 13 | 436,904 | 287 | 528 MB |
| `game-battle-inferno-budget` · seed 42 | 98 | 10 | 180,085 | 264 | 525 MB |

Peaks are independent. Both fixtures passed the [scene count limits](../technical/performance.md#town-scene-budget).
Three samples in each exceeded 16.7 ms during recording. Movie Maker includes capture overhead.
Use live probes to establish frame pacing and the cost of loading more art. The earlier
[entry measurements](battle-scene-plan.md#isolated-entry-and-zoom-repeats) identified ground preparation
as the largest measured component.

All 30 scenarios passed after repeating one locked-assembly launch and recapturing eight fields at
the requested size. Across the selected logs, eight scenarios reported 101 invalid texture UID
warnings with path fallback. Verify imports before judging subtle material differences.
See [live siege costs](#live-siege-costs) for the separate real-time runs and remaining checks.

Run from the root with current imports and `GODOT` set. Keep other builds and captures idle.
Use `-Png` for direct pixel comparisons and keep the output local.

```powershell
$views = 'game-map-camera,game-material-grove,game-field-*,game-battle-zoom,game-battle-grid-only,game-battle-reach-only,game-fortress-haven,game-fortress-inferno,game-siege-low,game-battle-ice-medium,game-battle-budget,game-battle-inferno-budget'
./tools/find-smoke.ps1 -Only $views | Format-Table Name, Seed, Resolution
$out = ".shots/battle-landscapes-$(Get-Date -Format yyyyMMdd-HHmmss)"
./tools/smoke-godot.ps1 -Only $views -Out $out -Jobs 1
```
