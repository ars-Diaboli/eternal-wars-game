# Combat scenery after the terrain pass

**Game-camera review and next steps · 28 December 2026**

The updated fields usually tell you **which terrain** you are on. They are less good at telling you
**what happened here**. A sheltered grove, a worked clearing and a roadside can share exactly
the same combat view. The next pass should give the ground between the armies a history that
survives zoom and the movement preview. Start with one dirt clearing and one meadow.

This is a proposal. The [battle guide](../design/presentation/battle.md#battle-screen) remains
the rule. The [first review](battle-landscape-plan.md) records the terrain and siege work already
delivered. References below are game scenario names and frame numbers. Keep the HUD, rings,
counts and movement preview on for the main comparisons.

## What the camera shows

### 1. The setting changes at the cut

In the **grove test**, the hero approaches a visible guard on a cobbled road. A gold mine,
wheel, scattered stones and bushes sit at the transition from green grass to brown earth.
The road bends into the mine yard. In combat there are two stumps, cut timber at the right and
patches of clay. They make a plausible logging clearing. Nothing ties it to the approach.

For the control, remove the road and every object except the same guard. Keep the terrain,
heights, parties, coordinates, input and seed. The two adventure frames at 18 are visibly
different. **The combat images match pixel for pixel** in a 1600 × 448 strip spanning both
armies at frames 34, 40 and 52. This comparison checks the same time in two runs. It says
nothing about motion between frames.

[BattleStage](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleStage.cs) passes terrain,
location, width, ambush, siege and obstacles into
[BattleLandscape](../../src/Core/EternalWars.Core.Domain/Presentation/BattleLandscape.cs).
This protects fog of war, replay and multiplayer. The control demonstrates that protection.
A visual pass can suggest a worked landscape from those inputs. Matching the actual mine or
road would require a separate information-sharing decision.

### 2. Most of the detail still sits outside the fight

| Camera evidence | What holds up | What falls away |
|---|---|---|
| `game-nature` 22, `game-field-forest` 9 and 24 | Green moss, copper leaf litter, shadow and a heavy canopy make forest recognisable. | On the map, tufts, low shrubs and small trees overlap. In battle the mass of foliage ends near the army. The middle reads mainly as coloured soil. |
| `game-roads` 27, `game-battle-zoom` 24, 34 and 42 | Meadow wear, broad shadows and the feet of the three rocks read at normal zoom. | At 34 the canopy leaves the frame. The ground between the rocks and units resolves into fine flecks and broad stains. At 42 individual trees sit apart around an open rectangle. |
| `game-regional-landmarks` 24, `game-field-snow` 9 and 24 | Wind direction and blue hollows carry across the snow. The two rocks and their shadows stay clear. | The map has a ragged snow lip above exposed stone. The field has little intermediate relief between smooth snow and isolated rocks, especially along the near bank. |
| `game-ridges` 20, `game-field-sand` 24 | The arch, cart and palm shadows give sand an identity. | The adventure ridge has a crest, a steep face and debris at its foot. The combat field has ripples, but the dunes have little sense of height. These are dryland references at different scales and on different terrains. |

The playable plane is intentionally flat. [BattleRelief](../../src/Core/EternalWars.Core.Domain/Presentation/BattleRelief.cs)
keeps the army apron level and drops away at the near edge.
[BattleScenery](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleScenery.cs) presses
in-field litter to a maximum rise of 9 mm so it cannot cover the overlay. Increasing tuft height everywhere
would break that protection. Groups with a clear outline, directional grain and small changes
in surface relief can occupy the missing scale.

### 3. The movement preview hides some colour

Compare the four **overlay tests** at frame 24. With both controls off the grass still has
a broad, quiet centre. Grid lines alone leave the rust-coloured wear visible. The movement
fill cools it and reduces the separation between soil and grass. Its stepped edge and the
two holes around cover are valuable information. Treat fill and edge separately.

For a repeat of the [original grass sample](battle-landscape-plan.md#how-much-the-overlay-hides),
I used lossless 1600 × 900 frames. For each pixel take green minus red and subtract the
10th percentile of that distribution from its 90th. The two 120 × 120 px samples start
at the coordinates below, measured from the top left. Larger spreads mean stronger
red–green differences within that patch.

| Sample | Both off | Grid only | Reach only | Both on |
|---|---:|---:|---:|---:|
| Grass and wear inside reach (460, 270) | 43 | 41 | 31 | 31 |
| Control outside reach (860, 270) | 14 | 17 | 14 | 17 |

With grid lines on, reach removes **24%** of that variation inside the preview (41 to 31).
The outside sample holds at 17. This measures a single patch. It cannot tell us whether
players can find a legal landing more quickly. Keep the existing default until a controlled
comparison shows an improvement in both ground visibility and targeting.

### 4. Light and movement rarely connect the ground to the rest of the scene

In `game-atmosphere` 37 and 67 the camera pans across road, grass, rocks and tree shade around the rider.
In `game-footfall-shallows` 24, 29 and 35 the sandbars and brief landing response are readable.
At rest, the reed clumps, mangroves and open water have few visible signs of a shared current.
The bright edges of the grotto in `game-fortress-dungeon` 59 give way quickly to a much
more evenly lit centre. These are visual observations. A still cannot establish wind speed
or prove that an effect is absent.

The map updates its local weather and light from the regional mix.
[BattleEnvironment](../../src/Godot/EternalWars.Godot.Shared/Map/AtmosphereView.cs)
already tints shaded faces by terrain, with bloom and occlusion by preset.
[The field material](../../src/Godot/EternalWars.Godot.Assets/shaders/battle_ground.gdshader)
keeps wind, surf and heat motion outside the grid. The opportunity is to make nearby cues
agree with one another while the player is choosing a target.

### 5. The siege has a strong gate and a weaker approach

On the shipped Shattered Coast map (`game-shipped-map-file` 102) paths split around a town
and lead to several destinations. In `game-fortress-haven` 59 and 98 the bridge, gate,
paving and breach read immediately. The long wall and open yard dominate the view. Most signs
of work are on the far right. In `game-fortress-sylvan` and `game-fortress-dungeon` 59,
woodland bends and angular paving distinguish the factions. The attackers' side and the
defenders' street still feel like two places joined by one straight crossing. Protect the
readable gap after the gate falls.

## Delivery plan

### First pilot · Make the clearing read at three distances

**Work on dirt and grass together.** Keep seed 42 for the two controls and seed 697032676 for
zoom. Save an unchanged view, then render the ground treatment alone, the overlay treatment
alone and the combination. This separates the value of each change.

1. **Connect two visible objects.** Use permanent cover and the existing perimeter landmark
   to choose a direction in [BattleGroundPattern](../../src/Core/EternalWars.Core.Domain/Presentation/BattleGroundPattern.cs).
   Test a shallow fan of pale chips around a stump, with two thinning patches of disturbed
   soil pointing towards the timber. On grass, carry short straw into the lee of the stones
   and leave a broken green edge where traffic has worn through. Keep gaps in every run so it
   never resembles a path preview. Skip the treatment when its anchors are absent.
2. **Make clusters readable at normal zoom.** Reuse the current litter and ground textures.
   Test two or three irregular patches roughly one to two cells across per anchor. Redistribute
   existing instances before adding any. Give the same patch a fine normal and roughness
   response in [battle_ground](../../src/Godot/EternalWars.Godot.Assets/shaders/battle_ground.gdshader).
   Check the close view for stretched leaves, repetition and detached shadows. Keep the
   physical ground, picking plane, unit bases and pressed litter limit unchanged.
3. **Test a gentler interior fill.** In [battle_grid](../../src/Godot/EternalWars.Godot.Assets/shaders/battle_grid.gdshader)
   test a relative 15% reduction in interior opacity on ordinary ground. Preserve the current
   absolute edge strength by separating it from the interior contribution. Leave deployment,
   grid, outer frame, bright surfaces, one-cell holes and legal coverage untouched. A useful
   first target is a spread of at least 35 on the inside sample with both layers on. Reject
   the change if it makes the reach boundary or a valid landing harder to identify.

**Decision after the pilot.** At normal zoom, can a reviewer connect the stumps to the timber
even beneath reach? At close zoom, can they recognise the surface with the landmark out of
frame? At wide zoom, does the clearing still have an open entrance? Ship the ground change
independently if it passes and the tint experiment fails.

### Second · Give the outer banks a shape and a local climate

- **Forest and snow first.** Vary the depth of the tree line in groups, leaving one open
  sightline across the field. Extend low ground colour and leaf mould under the edge of a
  crown. On snow, put a broken ledge of exposed stone behind a drift and bank powder against
  the sheltered face of the next cluster. Sample the existing relief at each footing. Keep
  foreground silhouettes below troops and the round plate. Repeat on sand with a lee face,
  gravel fan and a broken dune crest. Use the existing mesh budget.
- **Test one moving detail per setting.** On High, drive bank reeds and a short wake at
  the mangrove roots from the same wind direction. Keep the landing ripple readable.
  Try an intermittent strip of shade over the forest verge and a softer violet reflection
  on the stone beside the grotto. Sample local battle data only. Keep the targeting area
  still and avoid effects resembling spells. Compare a five-second idle sequence with
  Atmosphere on and off, a landing, a spell and a camera move. Retain the static composition
  on Low. Add no new models until those tests show where the existing art falls short.

### Third · Join the siege approach to the street

Use Haven and Dungeon as opposing cases. Carry wheel wear from the last stretch of dirt to the
bridge sill. Repeat its direction as compressed mortar inside the gate and break it where a
drain crosses the street. Group existing supplies by the workshop and pick up the same wear
at its threshold. In Dungeon let wet stone lead into the grooved paving. Try only material
changes in the playable lane. Keep props on the established terraces. Review the intact
crossing, the breach and the same breach after reload before applying the pattern to the
other six factions.

### Separate decision · How literally should the map carry through?

The three proposed passes use information already available to combat. They can make two dirt
fields look more convincing, but the grove and bare control should still match. If literal
continuity is wanted, first review ADR-736, ADR-737 and ADR-741. Investigate whether a coarse
cue such as a worn approach can be derived solely from information already public to **all**
battle viewers and reproducible after save, replay and LAN handover. Never read a previous
player's map view, unexplored roads, resource sites, neighbouring tiles or hidden town layout.
If no safe common cue exists, keep the terrain-based fallback. Any expansion of the battle
data contract needs its own decision and tests before implementation.

## Acceptance checks

- **Readability.** Mix current and candidate screenshots. Give each viewer five seconds to
  point to the acting stack, first blocked cell, reachable edge and a valid landing or breach.
  Then ask what shaped the clearing. Record answers and time. Reject new false blockers,
  missed openings or confusion with spell effects. These player checks remain to be run.
- **Stability.** Repeat the [landscape checks](battle-landscape-plan.md#what-must-survive-each-change)
  at widths 28, 30, 34 and 36, both zoom limits, 720p Low, Medium and 1440p High.
  Check all four overlay combinations, an ambush, a large creature, destruction and reload.
  Preserve camera fit, deterministic placement, the 14,000-triangle terrain limit, stable
  Low subsets and identical commands, legal cells and replay results.
- **Cost.** Follow the [live field and siege protocol](../technical/performance.md#battle-timing)
  with the same device, map and settings. Alternate unchanged and candidate runs in three
  fresh processes each. Separate first entry, repeat entry, idle and zoom p95, shot hitches,
  peak draws, triangle counts and memory after ten returns. Revisit any regression beyond
  run-to-run variation before extending coverage. The [shallow water measurements](battle-landscape-plan.md#shallow-water-performance)
  varied with free memory. This review used recorded frames and makes no new timing claim.

## Reproducing the review

Game build from `df84c9dde`, Godot 4.8 .NET, Forward+ Vulkan, Radeon RX 7900 XT, High.
The shared imported assets were reused. The [playtest guide](../technical/godot-playtesting.md#godot-smoke-tests)
covers setup. The game camera and HUD were active throughout. The standard runs used their
catalogue seeds and 1600 × 900 output. Zoomed map views show material and grouping references,
not equal physical scale across the two cameras.

```powershell
$map = 'game-shipped-map-file,game-atmosphere,game-regional-landmarks,game-material-grove,game-roads,game-village,game-ridges,game-nature,game-map-cliffs'
$battle = 'game-field-grass,game-field-forest,game-field-snow,game-field-sand,game-battle-zoom,game-footfall-shallows,game-fortress-haven,game-fortress-dungeon,game-fortress-sylvan'
./tools/smoke-godot.ps1 -Only "$map,$battle" -Out ".shots/landscape-review-$(Get-Date -Format yyyyMMdd-HHmmss)" -Jobs 2
```

Six additional **temporary** scenarios used seed 42, High, Fixed scaling and the existing
game input runner. They were run once as JPEGs and once as PNGs. Use the PNG run at 1600 × 900
for the measurements. The earlier overlay JPEGs were 1920 × 1080.

- **Grove and bare.** Copy `tools/smoke/material-grove.ewmap.json` unchanged for the first
  case. For the second remove `roads` and retain only the monster in `objects`. The hero starts
  at (11, 10), the guard at (13, 11) on level 0. Use 57 frames and
  `3:key:Enter;12:wheel:up,4,800,400;20:key:Right`. Check for Blue against Neutral Imp
  on the 30 × 24 field. Compare decoded RGB from x 0–1599, y 96–543 to exclude plates,
  log, status bar and controls. The adventure strip differs, the three combat strips match.
- **Overlay controls.** Use `tools/smoke/battle.ewmap.json`, 42 frames,
  `3:key:Enter;10:key:Right` and all combinations of `interface.battleGrid` and
  `interface.battleReach`. Sample frame 24. Use ranks 1,440 and 12,960 of each sorted
  14,400-pixel sample, counting from one.

All 18 standard scenes and both sets of six controls completed without errors. The logs
reported 106 texture UID fallbacks to file paths across the 30 runs. No missing surface
was apparent in the inspected frames. Integrated graphics, exported builds, observer
recognition and network play were outside this camera review.
