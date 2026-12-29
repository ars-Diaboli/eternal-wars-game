# Decisions: Presentation · battle

**Covers**: Presentation decisions for battle.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [314](#adr-314-the-battle-hud-restyle-side-plates-a-bottom-row-of-the-stack-panel-the-timeline-and-a-4--2-action-grid-spells-and-warcries-in-a-battle-spell-book-an-attack-estimate-with-kills-and-the-return-blow-adr-110-adr-156-adr-195-adr-309-owner-2026-11-26) | The battle HUD restyle: side plates, a bottom row of the stack panel, the timeline and a 4 × 2 action grid; spells and warcries in a battle spell book; an attack estimate with kills and the return blow (ADR-110, ADR-156, ADR-195, ADR-309, owner, 2026-11-26) | implemented |
| [657](#adr-657-square-battle-timeline-slots-2026-12-19) | Square battle timeline slots (2026-12-19) | implemented |
| [684](#adr-684-battle-forecasts-reports-and-controls-2026-12-20) | Battle forecasts, reports and controls (2026-12-20) | implemented |
| [694](#adr-694-distinct-battle-actions-and-concise-status-text-2026-12-20) | Distinct battle actions and concise status text (2026-12-20) | implemented |
| [736](#adr-736-grass-battles-and-the-haven-siege-2026-12-21) | Grass battles and the Haven siege (2026-12-21) | implemented |
| [737](#adr-737-battlefield-terrain-and-town-identity-2026-12-21) | Battlefield terrain and town identity (2026-12-21) | implemented |
| [739](#adr-739-battle-actors-and-spell-effects-2026-12-21) | Battle actors and spell effects (2026-12-21) | implemented |
| [741](#adr-741-battle-camera-detail-and-timing-2026-12-21) | Battle camera detail and timing (2026-12-21) | implemented |
| [747](#adr-747-controller-focus-and-cancellation-in-battle-2026-12-21) | Controller focus and cancellation in battle (2026-12-21) | implemented |
| [749](#adr-749-articulated-battle-creatures-2026-12-22) | Articulated battle creatures (2026-12-22) | partly superseded by ADR-819 |
| [760](#adr-760-on-one-computer-a-battle-between-computers-opens-only-where-the-player-sees-it-2026-12-25) | On one computer a battle between computers opens only where the player sees it (2026-12-25) | implemented. Extends ADR-195, ADR-366 and ADR-452. |
| [814](#adr-814-ground-contact-and-atmosphere-in-battle-2026-12-28) | Ground contact and atmosphere in battle (2026-12-28) | implemented |
| [815](#adr-815-skinned-haven-combat-models-2026-12-28) | Skinned Haven combat models (2026-12-28) | partly superseded by ADR-819 |
| [816](#adr-816-faction-streets-and-defenses-in-sieges-2026-12-28) | Faction streets and defenses in sieges (2026-12-28) | implemented |
| [820](#adr-820-portrait-materials-for-haven-sylvan-and-academy-creatures-2026-12-28) | Portrait materials for Haven, Sylvan and Academy creatures (2026-12-28) | implemented |
| [821](#adr-821-creature-specific-motion-for-the-entire-roster-2026-12-28) | Creature-specific motion for the entire roster (2026-12-28) | implemented |
| [822](#adr-822-tailored-creature-surfaces-and-movement-previews-2026-12-28) | Tailored creature surfaces and movement previews (2026-12-28) | implemented |
| [824](#adr-824-separate-close-combat-meshes-from-the-travel-budget-2026-12-28) | Separate close combat meshes from the travel budget (2026-12-28) | implemented |
| [833](#adr-833-use-a-shared-humanoid-reference-for-creature-bind-poses-2026-12-29) | Use a shared humanoid reference for creature bind poses (2026-12-29) | implemented |
| [834](#adr-834-fit-non-humanoid-creatures-to-body-specific-reference-skeletons-2026-12-30) | Fit non-humanoid creatures to body-specific reference skeletons (2026-12-30) | implemented |
| [835](#adr-835-fit-creature-movement-to-the-animated-rest-skeleton-2026-12-30) | Fit creature movement to the animated rest skeleton (2026-12-30) | implemented |

### ADR-314: The battle HUD restyle: side plates, a bottom row of the stack panel, the timeline and a 4 × 2 action grid; spells and warcries in a battle spell book; an attack estimate with kills and the return blow (ADR-110, ADR-156, ADR-195, ADR-309, owner, 2026-11-26)

**Status**: implemented (2026-11-26), superseded in part by ADR-657 (timeline proportions) and ADR-684 (reports and controls). See the [battle HUD plan](../../docs/papers/battle-hud-plan.md#plan). The rules are in
[presentation.md](../../docs/design/presentation.md#battle-screen). Supersedes in part
ADR-156 (the initiative bar's default place: the bottom row), ADR-110 (battle spells as one button each: a spell book window) and
ADR-195 (the chat over a battle: bottom left above the stack panel). No rule, save or map format change; the settings file gains the
combat settings.

- **Decision**: the battle's HUD in the adventure HUD's look (ADR-309's decision 11.5), the bevel frames of ADR-310 and ADR-311. The
  attacker's and defender's plates top left and right (portrait in the side's colour, name, mana), the round plate top centre; a bottom
  row of equal panels: the stack panel, the timeline (the Layout tab's "top" keeps it under the round plate) and a 4 × 2 action grid:
  Wait, Defend, Quick combat, Combat settings / Retreat, Surrender, Spell book, Menu. The spell book (C) opens a window with the battle
  spells by school and the known warcries as a category of their own; warcries have no buttons. Combat settings opens a window with the
  battle's view settings: animation speed, the grid, the active stack's reach. A click on a side's portrait shows one's own hero in
  full and the opponent's as the viewer's Scouting shows it (ADR-125). Hovering an enemy puts the attack estimate on the status bar:
  the damage range, the fewest and most kills, and whether the target strikes back. During deployment the grid shows Quick combat,
  Combat settings and Menu beside a wide Start battle. The guide to every part is the
  [paper's guide](../../docs/papers/battle-hud-plan.md#guide); the owner's decisions, row by row, are in the Claude doc it cites.
- **Why**: the owner's decisions on the round-1 mockups: the recommendations, with the opponent's hero by Scouting (2.2), warcries in
  the spell book (2.6), a settings button and Menu in the grid (5.1, 5.5), the kills as a range and the return blow named (7.2, 7.3),
  and settings and Menu during deployment (8.3).
- **How**: the plan's steps 2–5: `AttackEstimate` on the damage formula and the engine's return-blow rule, a battle hotkey table, the
  spell book's rows, the combat settings, `BattleHudLayout` and its parts; one new icon sheet for the stack panel's numbers.

### ADR-657: Square battle timeline slots (2026-12-19)
**Status**: implemented. Supersedes the fixed timeline proportions in ADR-314.

Apply the wider portrait treatment from ADR-653 to both timeline positions. Measure all stacks,
gaps and the waiting divider before choosing squares so the wider portraits never hide a turn.

### ADR-684: Battle forecasts, reports and controls (2026-12-20)
**Status**: implemented. Extends ADR-090 and ADR-680 and supersedes the result sequence in ADR-314.

Use the [same rows](../../docs/design/presentation.md#battle-screen) before and after combat so the player can compare both
armies at a glance. Fold Necromancy into the rewards section. Quick combat can finish drawing during `BattleEnded`,
before the hero receives anything. Record the displayed battle's reward events and render after dispatch so that the
report counts only loot the victor received. A forecast lists available loot because backpack capacity can limit it.

Keep the choice between a reversible preview and immediate resolution visible beside the actions. Share the local
battle controls between F10 and the battlefield so that skipping animations never implies handing over command.

### ADR-694: Distinct battle actions and concise status text (2026-12-20)
**Status**: implemented. Extends ADR-691 and the battle HUD in ADR-314.

The owner accepted [finding 01](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
In the captured battle the flag meant fleeing, while the downward sword offered a paid surrender.
The sideways Wait icon also lost its hourglass silhouette at play size. Keep the existing action groups and
use the [battle symbols](../../docs/design/presentation.md#battle-screen) to distinguish these actions.
The Quick combat swords need a recognition check before any replacement is chosen.

The owner also asked to avoid repeating titles nearby. In the Quick combat status bar, the command and
shortcut appeared twice before the warning about losing manual control. The [compact controls rule](../../docs/design/presentation.md#compact-controls)
applies across the game, including headings and status descriptions. Keep the warning in full.

### ADR-736: Grass battles and the Haven siege (2026-12-21)
**Status**: implemented. Extends ADR-052, ADR-144 and ADR-314. Answers CMB-15.

Use the grass clearing and Stonewatch as the first [combat art references](../../docs/design/presentation.md#battle-screen).
The [camera study](../../docs/papers/battle-scene-plan.md) showed lost foreground cells, repetitive ground
and a gate that was hard to distinguish from the wall. Fit the default view to the HUD and draw grid
and coverage together so a different ground material cannot hide the movement boundary.

Derive the dressing from stable encounter data. Looking up neighbouring map objects could disclose
hidden information, and spending game randomness on decoration could change a replay. Reuse the
map's imported models and texture tiers in battle-local batches. Give each fort target a separate
pivot so hits, restored damage and breaches leave the rest of the town alone. Keep the existing
terrain and faction fallbacks while the remaining scenes are reviewed.

### ADR-737: Battlefield terrain and town identity (2026-12-21)
**Status**: implemented. Extends ADR-736 and ADR-144.

A siege can happen on foreign ground. Choose the [landscape](../../docs/design/presentation.md#battle-screen)
from the encounter terrain and the [defences](../../docs/design/combat.md#sieges) from the supplied town.
Keep a shared implementation of the grid, crossing and damage states across those combinations.
Use catalogued scenery, regional buildings and the map's material sets so both texture tiers draw
the same silhouettes. Fit cliff segments to the exact blocked span, including the half-length cap.
The [rendered fixtures](../../docs/papers/battle-scene-plan.md#reproduction) use the same formations
across terrains to expose changes in contrast, spacing and targeting.

### ADR-739: Battle actors and spell effects (2026-12-21)
**Status**: implemented. Extends ADR-736, ADR-090 and ADR-487.

The simulation can be several steps ahead of the visible [battle](../../docs/design/presentation.md#battle-screen).
Keep the footprint, body pose and readout separate. Give each stack its own pose and flash on
the shared guard mesh. Fit each machine to its original one-column position and move its weapon
independently. Use planned endpoints for movement and missiles, then play spell accents at the
displayed positions when their events reach the queue. Separate short-lived effects from persistent
zone roots so skipping steps clears the former and preserves every surviving zone.

### ADR-741: Battle camera detail and timing (2026-12-21)
**Status**: implemented. Extends ADR-658, ADR-736 and ADR-739.

The battlefield uses the reviewed scenery indices and texture bands with its own camera and world
positions. Reuse the map's fitted batches for static props. Keep animated guards individually
selectable and favour their silhouettes. A shared sun fitted to the hidden strategy camera can
change battle shadows after a map zoom. Fit the cascades to the board while combat is open and
restore the map range on close. A rebuild can reuse the open field's loaded art. Release it on exit.
Use the [live fixtures](../../docs/technical/development.md#battle-timing) for costs and the
scripted camera frames for readability. Capture encoding changes the timing of the game.

### ADR-747: Controller focus and cancellation in battle (2026-12-21)

**Status**: implemented. Extends ADR-314 and ADR-164.

Giving focus to a combat order on entry could spend a turn on the next button press.
Start [controller navigation](../../docs/design/presentation/battle.md#battle-screen) on
Combat settings. Activate the existing enabled buttons so the command checks and replay
restrictions stay the same for every device. Keep cell selection on the pointer.

The front window owns activation and cancellation. Returning from the menu can restore
a covered option. Closing a window leaves an underlying spell aim intact until separately
cancelled. Clear a cancelled deployment selection before the mouse release can place it.
Check both the [focus owner and the next action](../../docs/papers/battle-scene-plan.md#battle-input-and-compatibility).

### ADR-749: Articulated battle creatures (2026-12-22)

**Status**: implemented, partly superseded by ADR-819 (adventure guard models). Extends ADR-739.

The painted guard cannot uncover the reverse of a wing or move a rider independently
of a horse. Opt individual creature IDs into a [battle model](../../docs/design/presentation/battle.md#battle-screen)
only after checking its silhouette and motion from the game camera. Share its indexed mesh,
skin binds and material. Each stack owns its skeleton, side colour and hit flash.
Sample joint rotations from the existing travel, strike, impact and fall cues. Restore
the rest pose when playback clears. Keep the adventure guard, rules, occupied cells
and saved state independent of the model. Compare [matching frames](../../docs/papers/battle-scene-plan.md#articulated-creatures)
before expanding a family.

### ADR-760: On one computer a battle between computers opens only where the player sees it (2026-12-25)

**Status**: implemented. Extends ADR-195, ADR-366 and ADR-452.

One computer's screen opened the report of every battle, those between computers in the fog too, and each waited for Enter. On the biggest
map that is two or three a day, and each told the player who fought there and with what. A tournament had this problem
first and shows no such battle (ADR-366). A LAN game never did (ADR-195).

- **Sight decides, not interest.** A computer's hero is drawn where the map's viewer sees it, so its battle opens by the same sight:
  the one the map is drawn with, which on a shared screen is the last person's who played. Asking any person of a hot-seat game would show
  one of them what only another sees. The place and both heroes must be in sight, as the report names them: a hero can strike a guard at
  the edge of sight out of the fog, or under Veil III.
- **Some always open**: a battle a person fights, and the one that decides an arena, whose result ends the game for everyone.
- **The rest go by unseen**, with no line in their place. A player finds a beaten guard or a changed flag on coming near, as with
  everything else that changed in the fog.

The [current rule](../../docs/design/presentation/battle.md#battle-screen) lives with the battle screen. `BattleSeats.Shows` takes the viewer,
so the rule is tested without the engine. `TournamentRules.Shown` went into it.

### ADR-814: Ground contact and atmosphere in battle (2026-12-28)

**Status**: implemented. Extends ADR-736, ADR-737, ADR-741 and ADR-797.

The [camera comparison](../../docs/papers/battle-landscape-plan.md) showed that zooming in lost the
landscape cues concentrated outside the last rank. Give low plants and soil the same field of
shelter, wear and contact beneath the [battle grid](../../docs/design/presentation/battle.md#battle-screen).
Build it once from the encounter and permanent visible cover. Exclude walls and spell rubble so
damage and reload preserve the scene. The map's deposit colours can carry onto fitted rocks
without sampling a previous viewer's map textures.

Use the battle camera's own ambient fill and let movement playback produce short ground reactions.
Keep the setting for atmosphere separate from tactical signals. Give Haven's bridge, street and
breach the same signs of wear, keeping the opening and target pivots intact. This is presentation
only and consumes no game randomness.

### ADR-815: Skinned Haven combat models (2026-12-28)

**Status**: implemented, partly superseded by ADR-819 (adventure guard models).

Extend ADR-749 with one [skinned GLB per Haven creature](../../tools/haven/README.md).
The full bodies need to turn, fly and strike from either side while following the approved
portrait designs. Keeping the mesh and binds together also gives artists an editable skeleton.

Share each imported surface and its bind data between stacks. Give each stack its own
skeleton and keep the existing combat clock in control of it. Sample the same joint functions
into portable clips so artists can inspect the motions outside Godot. Retain the separate
adventure guards and the [combat presentation rules](../../docs/design/presentation/battle.md#battle-screen).

### ADR-816: Faction streets and defenses in sieges (2026-12-28)

**Status**: implemented. Extends ADR-736, ADR-737 and ADR-814.

The [siege comparisons](../../docs/papers/battle-landscape-plan.md#faction-siege-comparison)
showed the same inn and market beside very different defences. A town also loses its surroundings
at close zoom. Carry the defending town's materials through the bridge, walls and yards of all
eight playable towns. Use the existing village and workshop art for the seven new streets, with
the common street as a fallback. The approach and the plants returning between the buildings
still belong to the encounter terrain. This keeps the town recognisable away from its native ground.

Build the street from the visible fort level and town type. The houses convey no information about
what the defender has built. Keep the fittings on the [target they belong to](../../docs/design/presentation/battle.md#battle-screen)
so damage and restoration agree without extra state. Keep the passage clear through the middle.

### ADR-820: Portrait materials for Haven, Sylvan and Academy creatures (2026-12-28)

**Status**: implemented

Extend ADR-815 and ADR-819. The first silhouettes and bright, uniformly smooth surfaces made
the figures look like toys beside their painted portraits. Fit the stance, equipment and drape
to the approved art and reuse its [material samples](../../tools/haven/README.md#portrait-materials)
on all 54 articulated models for Haven, Sylvan and Academy. Local shadows and one shared atlas
preserve detail inside the existing triangle and surface limits. Check distant figures in shadow
and inspect equipment from the front, side and rear as well as during attacks.

### ADR-821: Creature-specific motion for the entire roster (2026-12-28)

**Status**: implemented

Give every catalogue ID its own gait, idle gesture, attack form, timing and weight.
A shared presentation sampler drives combat, the map's cached idle loops and the
[portable clips](../../tools/haven/README.md#motion). Stagger related joints by their rig
labels so multiple heads, wings and limbs can lead or follow a movement. Blend breathing
out at impact and full draw to preserve contact and launch points. Combat still owns
the path, facing and cue duration. Playback never advances game state or consumes randomness.

### ADR-822: Tailored creature surfaces and movement previews (2026-12-28)

**Status**: implemented

Give Haven, Academy, Sylvan, Conflux, Dungeon and Dragon Utopia sculpted silhouettes and a second shared sheet of
[portrait samples](../../tools/haven/README.md#portrait-materials). Encode the portrait
slot alongside the finish so each unit can retain its own pigments and relief within
one skinned surface and the existing travel budgets. Keep the shared skeleton and
motion conventions of ADR-821. Inspect the moving models alongside their source art
and check them at battle and adventure scale.

### ADR-824: Separate close combat meshes from the travel budget (2026-12-28)

**Status**: implemented

Close views need enough geometry for facial contours, individual fingers, armour seams and
weapon edges. Give dedicated combat meshes their own [size limits](../../tools/haven/roster/README.md#fitted-size-and-limits)
and one mipmapped 2K material sheet for each of the 189 creatures. Keep a
single guard ceiling across sizes so repeated stacks on the adventure map retain bounded
geometry costs. Both views use identical rigs, release positions and sampled clips. Verify
the two meshes against each other on export and inspect each at its own camera distance.

### ADR-833: Use a shared humanoid reference for creature bind poses (2026-12-29)

**Status**: implemented

The different sculpting workshops placed hips, shoulders and grips independently. Use a
[common anatomical reference](../../tools/haven/README.md#humanoid-proportions) to fit both the
skinned surface and its rest pivots before guard reduction. Keep racial proportions and
fit only the human parts of mounted and hybrid creatures. Changing the motion hierarchy
would disconnect weapon and release controls, so keep each actor's channels, attachments
and animation timing. Share the fitted skeleton between combat and adventure.

### ADR-834: Fit non-humanoid creatures to body-specific reference skeletons (2026-12-30)

**Status**: implemented

The biped landmarks in ADR-833 do not describe digitigrade legs, wing wrists, coils or
orbital bands. Assign each remaining design an [anatomical or mechanical frame](../../tools/haven/README.md#non-humanoid-proportions)
and fit its weighted mesh and rest joints together. Keep the existing animation hierarchy,
timing and sockets so the same motion still works in combat and on the adventure map.
Derive fantasy hybrids from the structures they actually use to stand, fly or grasp.

### ADR-835: Fit creature movement to the animated rest skeleton (2026-12-30)

**Status**: implemented

Use the [fitted rest pivots](../../tools/haven/README.md#motion) to size each actor's
stride, limb arcs and wing cadence. A single set of joint angles leaves short legs
sliding and long limbs overshooting. Solve supported biped feet from their own hip,
knee and ankle positions. Give each creature a secondary idle action and stagger
the response of loose equipment, tails and wings. The game and both exported mesh
tiers share the sampler. Keep contact, release, facing and queue durations fixed.
