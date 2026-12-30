# Battle

[Guide index](../presentation.md)

## Battle screen
<a id="battle-screen"></a>
ADR-314, in the adventure HUD's look and frames (ADR-309, ADR-310, ADR-311); the report of its making:
[battle-hud-plan.md](../../papers/battle-hud-plan.md). The field is the 3D [battlefield](../combat.md#battlefield); the HUD stands over it, the status bar along the bottom as on the map. Each side's portrait rim, timeline rims, stack bases and stack panel
rim take its player's colour, neutrals bone grey. No mirror: the attacker stays on the left. A siege adds nothing to the HUD.
- **Commanders** (ADR-852). Each participating [mounted hero](art-direction.md#mounted-heroes)
  faces into the field from just outside their army's edge. Commanders occupy no squares and
  cannot be deployed or targeted. An army without a hero leaves that space empty.
- **Hero spells** (ADR-855). The casting side's commander gestures for one second at normal
  speed. Start the effect and its sound 45% of the way through the gesture. The rider can
  recover while a projectile is in flight. The gesture follows battle speed. Instant and
  quick combat omit it, and skipping mid-cast returns the commander to idle. Creature
  abilities leave the commander at rest.
- **Field framing** (ADR-736). At normal zoom the field fits between the upper plates or timeline
  and the lower controls with room for the collapsed log. Expanding the log leaves the camera still.
  The outer edge remains visible with cell lines off. Reach covers every square of every legal landing
  with a stronger contour along its boundary. Deployment keeps the side's colour with reach off.
- **Battle landscapes** (ADR-736, ADR-737). All 19 walkable terrains continue past the last rank.
  The ground, patches of wear, horizon, plants and cover follow the encounter terrain. Grass has
  clover and ivy boulders, snow has frosted firs, ice has blue ridges and coal has a worn haul track.
  Shallow water shows the bed through the ripples. Lava glows most strongly outside the grid.
  Snow, ice, sand, beach, rough, wasteland and shallows use dark grid lines and a deeper blue reach.
  Keep the field, machine positions and siege street level. Beyond them, group rock and brush on
  uneven banks. Leave a dip behind the round plate except in caverns. Keep the foreground low
  and the towers clear. Grass wheel tracks fade before deployment. On beaches, leave open water
  beyond the tide line. Ground and planting stay in place across damage and reload. Low keeps
  a subset of the same planting.
- **Landmarks and terrain** (ADR-814). Trees frame the meadow and forest clearing. On other
  terrain a landmark on the left faces a smaller group offset along the right bank. A town
  takes the place of that group in a siege. Follow the wind across sand and snow and the flow
  around reeds in the shallows. Match the shape of the ground cover to those same curves.
  Leave the playable surface still, with surf, glints and pulsing heat confined to the banks.
- **Ground contact and light** (ADR-814). Moss, straw, drifts, scree and wet seams follow permanent
  cover. Press low litter below the grid and carry the same deposits up the foot of the model.
  Leave walls and spell rubble out of the planting. On Medium and High with Atmosphere on, shade
  takes a colour from the terrain and light moves beyond the last rank. Low and Atmosphere off
  keep a neutral fill. Animated landings raise a puff in the ground colour or a short ripple in shallows.
- **Siege streets** (ADR-814, ADR-816). Follow the encounter terrain up to the crossing. The defending
  town determines the bridge, moat, parapets, towers and paving even on foreign ground. Haven's wheel
  tracks lead into a forked paved street. Sylvan has leaf mould and moss, Academy has inlaid marble,
  Necropolis has damp flagstones, Inferno has sooty foundry slabs and Dungeon has violet-grey stone.
  Stronghold has rutted earth and the Bestiary has plank walks over wet peat. Put the gallery, supplies
  and workshops outside the ranks. They reflect only the town type and visible fort level. Keep
  shattered posts and fallen caps to either side of the opening. The centre of the passage stays
  clear after loading a breached siege.
- **Keep protection** (ADR-120, ADR-736). A crenellated brass band inside the team rim marks
  the [keep shooter](../combat.md#sieges) on its actual cells. Keep the band while the damaged
  keep stands. Remove it when the keep falls, without moving the stack or hiding its turn ring.
- **Detail distance** (ADR-741). The battle camera uses the map's scenery setting, render scale
  and overlapping detail bands. Group the smallest litter separately from the verge. Give creatures
  35% more projected size for detail selection. Use the resting footprint so a wing beat cannot
  change the paint. Keep counts, team rings and the grid independent of model detail. Shadows cover
  the last rank and the ground two metres beyond it before fading, within the preset's range.
  Return to the strategy camera's shadow distance on exit.
- **Cover and stacks**. Fit each obstacle to its blocked cells. A cliff with an odd number of rows
  ends in a half-length section so both gaps stay open. Give each of the
  [189 creatures](../../papers/battle-scene-plan.md#articulated-creatures) its own skinned combat model.
  Mirror the body with the side plate, health bar and count. The [map guards](adventure-map.md#creature-guards)
  share the models and use a separate idle loop.
  Only combat footprints affect picking, movement or sight.
- **Jointed bodies** (ADR-749). A dragon folds its wings at the shoulder and wrist, draws
  back with its jaw open and bites at contact. Mounted troops settle into the saddle and
  lower their weapon as the horse extends its neck. The Hydra's centre head leads the
  outer heads. Match contact to the target flash and return every joint to rest on recovery
  or cancelled playback. Keep counts clear of folded wings and raised weapons.
- **Combat models**. Share geometry between copies of the same creature. Give each stack
  independent joint motion and team colour. Make upgrades recognisable from either side
  through changes to equipment, anatomy or stance. On ranged attacks, launch the projectile
  from the raised weapon, hand or head at release, even after the stack changes sides.
- **Haven combat models** (ADR-815). Give all [nine pairs](../../../tools/haven/README.md)
  full bodies. Distinguish the two forms from either side of the battlefield by equipment,
  stance or plumage. Keep the Footman, Pikeman and Archer in mail and cloth. The Lancer
  lowers an upright lance while the Champion carries it forward. Keep both hands on the
  Paladin's blade. The Monk and Priest release their shots from an open hand. Unfold the
  Griffin's wings on takeoff and keep the angel's face clear between its wings.
- **Feathered flight** (ADR-749). The Griffin, Fire Bird, Roc and Pegasus pairs fold at the
  elbow and trail the outer feathers at the wrist. Pull the legs in on takeoff, reach forward
  at contact and settle above the plate. Keep the rider visible between the Pegasus wings.
  The Phoenix spreads its wings as it rises from the ashes. Its count returns after the rise.
  Preserve the distinct colours of the Fire Bird, Phoenix and Thunderbird at both texture tiers.
- **Weapons on foot** (ADR-749). Keep the sword or hammer in the striking hand through the
  backswing and hit. The shield braces separately. Both hands follow the pike as it levels
  for a thrust, including a Guardian's first strike. A golem leads with its fist. Keep the
  Pit Fiend's blade clear of its wings. For a shot, turn the bow or crossbow towards the target.
  Draw the bowstring with the rear hand and release it before the bow arm lowers. Start the
  missile at the raised weapon, including in close ranks and after a side change.
- **Four-legged creatures** (ADR-749). Step on opposite diagonals. A ridden wolf bites
  as its rider swings. Cerberus spreads the outer heads before all three bite. Manticores
  tuck their paws during flight and sweep the sting over the shoulder. Lower horns and
  antlers into the charge. The Mammoth lifts its tusks and curls its trunk at contact.
- **Actors** (ADR-739). The enamel band on a stack's base shows its side. A white rim marks the
  active unit. The body turns and the count changes sides with a controlled flyer. A turn, stride,
  wing stroke or hit flash belongs to one stack even when another shares its mesh. A flying body
  rises on an arc while its base follows the ground. Teleport briefly marks both ends. A fallen stack
  leaves the field until revived. Rebirth brings the Phoenix back above its original footprint.
  When ranks in an army's opening formation have at most one clear row between them, fit its
  models more tightly and lower hovering bodies. Touching ranks also limit body height.
  Keep the original proportions and seat tall figures toward the front of their own plates.
  Keep this scale through movement, control changes and loading. In close ranks, put the count
  and health bar toward the field, over the stack's own plate when another stack occupies
  that space. In open formations keep flyer counts beside the feet, clear of the wings.
  The legal footprint stays the same.
- **Attacks** (ADR-739). A foot soldier turns into a blow. Mounts charge low, beasts spring,
  giants and constructs brace longer, flyers dive and dragons reach farther. The target
  recoils along the blow as the attacker recovers. Archers release their draw while the
  missile is in flight. Bases and readouts stay in place through the exchange.
- **Machines and missiles** (ADR-739). A machine's rectangular base marks its single legal column.
  The carriage extends away from the field. The Ballista launches a bolt, the Cannon fires a ball,
  the Catapult swings its arm and lobs a stone, and the Glaivethrower launches a spinning blade.
  A miss travels beyond the wall. The striped canvas tent bears a cross in the owner's colour.
  The supply cart carries three bundles of arrows.
- **Spell effects** (ADR-739). A brief seal marks the target stack or the centre of an area,
  even on an occupied square. Damage breaks the seal into rays and healing adds rising green
  light. Summoning opens a violet ring at the arriving stack. Lightning branches above
  the target. Meteor Shower drops three fiery trails on the battle clock. The stones land
  before the first damage flash or rubble appears. Persistent zones outline their exact cells.
  Consecrate has a sun disc, Darkness has rolling violet mist and Fire Wall has rising flames.
  Thornwall has crossed briars and Bone Wall has paired rows of ivory spikes. Each zone expires
  independently. Skipping animations clears transient effects and preserves the surviving zones.
- **Side plates**: top left the attacker, top right the defender, mirrored: the hero's portrait rimmed in the side's colour (a side
  without a hero shows its strongest stack) and the side's name; a side with a caster adds its mana as the mana icon, a thin blue bar and
  "14 / 24". A click on the portrait opens the hero's information window: one's own hero in full, the opponent's as the Scouting of the
  viewer's hero in the battle shows it (ADR-125). The spell book's button stands beside the plate of the side the book is for.
- **Round plate**: top centre, "Round 3", or "Deployment" during the deployment step, as tall as the map's turn banner; a timed game's
  pill stands under it.
- **Bottom row**: above the status bar, three framed panels of one height in the adventure HUD's sizes, edges in line: the stack panel,
  the timeline and the action grid.
- **Stack panel**: bottom left, as wide as the hero card; the stack under the pointer (on the field or the timeline), else the active one.
  Its portrait as tall as the panel; the name and count, with defending, native terrain and the spells on the stack as small marks at the
  line's right (the status bar names each and says what it does or how long it lasts); then icons with numbers in two rows of matching columns:
  damage, Attack, speed, morale and, for a shooter, shots; health, Defence, initiative, luck and, for a creature caster, its casts left. The
  numbers are the effective ones; a creature without morale shows "–" there, a war machine only the numbers it has. A missing icon leaves the
  number's short name.
- **Timeline** (ADR-314, ADR-657). It sits in the middle of the bottom row or under the round plate when set to Top.
  Slots are square when the full turn order and waiting divider fit. Otherwise they narrow to 2:3 at the same height.
  The stack's portrait fills the slot (the defender's mirrored to face
  its enemy, its name while it has no portrait), the count in the corner, rimmed in its side's colour. The active stack first with a
  bright rim, the stacks still to act this round, a bronze groove, then the waiting stacks dimmed; as many as fit the panel, from the
  front. The pointer on an entry lights the stack on the field and shows it in the stack panel; a right click opens its information
  window.
- **Action grid** (ADR-694). At bottom right, group Wait (W), Defend (D), Quick combat (Q), Combat settings,
  Spell book (C) and Menu (F10). Wait uses an upright hourglass smaller than End turn, without day markers.
  Defend keeps its shield. Each of a creature caster's own spells with a cast left adds a column while it acts,
  up to three (its spell's icon, else the cast icon, ADR-514).
  - Keep the exits separate. Retreat (R) uses an arrow leaving a doorway. Surrender uses a white flag with a coin.
    Show the consequences before commitment, including the surrender price or the reason for refusal.
  - Show the name, any assigned shortcut and the effect or refusal in the status bar on hover or focus.
    Surrender has no shortcut. Quick combat is off between two computers (ADR-195). Tournament battles disable
    Retreat and Surrender and explain this in the first round's prompt (ADR-366).
- **Spell book** (C): the book ([Spell book](information-windows.md#spell-book)) over the battle, with no world map tab: the hero's battle spells and the
  warcries it knows (ADR-067), each greyed with its reason (cast this round, not enough mana). A spell aimed at a side or the whole
  field is cast at once; any other is armed: the status bar asks for its target ("Teleport: click the stack, then where it goes (Esc
  cancels).") and a two-click spell for its second aim; Escape or another stack's turn drops it. Picking a warcry cries it. Warcries have no buttons of their own.
- **Combat settings** (ADR-684). The battlefield window and F10 → Battle share animation speed, grid and reachable cells.
  The two overlays default to on. The deployment zone always shows. Instant skips animations while the player keeps command.
  These settings apply immediately and persist on this computer. Resetting Battle leaves hero travel unchanged.
  The separate [auto combat choice](../combat.md#auto-and-quick-combat) on this tab belongs to the player in this game.
- **Log**: above the action grid, three see-through lines of the latest events; the pointer on it opens it upwards to the battle's last
  20 lines, no higher than the screen's top quarter.
- **LAN chat**: at the bottom left above the stack panel.
- **Status bar**: the latest message is the prompt ("Swordsmen to act"), a refusal or, while the other computer plays, its last move.
  The pointer over the field names what a click would do: a move, a blow or a shot with its estimate ("Swordsmen · Attack the Wolves:
  38–45 damage, 1–2 die; they strike back"), a siege structure, an armed spell's aim with its estimate or why it cannot be cast there.
  The estimate is the lowest and highest damage of the blow, shot or damage spell without luck and the fewest and most creatures those
  kill; for a blow or a shot also whether the target answers: "they strike back", "they shoot back" (a shooter with ranged
  retaliation), or "no return blow" (a target with none left this round, an attacker that is not answered, a blow whose weakest roll
  kills the whole stack before it could answer). Morale, luck, a second blow and the return blow's own damage are left out.
- **Windows over the field**: while one is open the field takes no command and shows no preview; a click beside it or Escape closes
  it.
- **Keys**. Enter starts the battle. Enter or Escape leaves the battle report. Escape cancels a deployment
  drag or selection, so releasing the mouse or clicking an empty cell afterwards cannot place that stack.
- **Controller**. From the field, a D-pad direction focuses Combat settings. Move between enabled actions
  with the D-pad and use A to activate the focused button. In the spell book, the shoulders turn pages.
  Point at battlefield cells with the mouse to move, attack, deploy or aim a spell. B closes the top window
  first and returns focus to the settings or book button. Another B cancels an armed spell, a deployment
  selection or action focus. A or B continues from the report. Replay keeps its read-only actions.
- **Deployment**: the deploying player's columns tinted in their colour; no timeline; a wide Start battle in the middle of the bottom row,
  and the grid shows only Quick combat, Combat settings and Menu. A stack is placed by dragging it, or by a click on it and then on a
  cell; while carried its place shows under the pointer, over the HUD too.
- **Which battles open** (ADR-760). A battle a person here fights always opens. On one computer a battle no person fights
  opens at its report, and only when the player at the screen sees it: its place and the heroes fighting there are in sight on the
  map shown. Explored ground stays in sight unless the game's fog closes again. Veil III hides a hero. Any other is fought unseen
  and the computer's turn goes on. The battle that decides an arena always opens. A
  [tournament or LAN game](../victory-and-modes.md#game-modes) opens only its own people's battles, the replay viewer every one.
- **Battle report** (ADR-684). Victory or Defeat refers to the one player at this screen. With both or neither side here,
  the title names the winner. Below the reason, the attacker and defender each have a row with portraits, counts and a total,
  including zero. The winner's rewards include experience, raised troops and acquired loot. The action below the scrolling
  report identifies what follows, including a skill choice, results, replay or the map. Auto combat uses these same rows
  for its preview and lists available loot before backpack limits.
- **Narrow form**: below 1,400 px of UI width the stack panel keeps the portrait, name and count, damage, Attack, health and Defence in a
  narrower panel, without the marks, and the log keeps two lines; the UI scale is lowered as on the map.
- **Replay viewer**: the bottom row stands above the viewer's bar; the action grid keeps Combat settings, the spell book (greyed) and
  Menu.
