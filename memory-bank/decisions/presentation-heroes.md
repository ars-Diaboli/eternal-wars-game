# Decisions: Presentation · heroes

**Covers**: Presentation decisions for heroes.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [433](#adr-433-heroes-shown-by-their-portraits-a-table-of-the-towns-heroes-on-the-new-game-screen-the-army-rows-frames-the-town-bar-two-rows-tall-owner-adr-225-adr-294-adr-407-2026-11-29) | Heroes shown by their portraits: a table of the town's heroes on the new-game screen, the army rows' frames, the town bar two rows tall (owner, ADR-225, ADR-294, ADR-407, 2026-11-29) | implemented |
| [435](#adr-435-stats-shown-as-their-icons-the-towns-quick-buttons-greyed-until-their-building-stands-owner-adr-154-adr-294-adr-314-2026-11-29) | Stats shown as their icons; the town's quick buttons greyed until their building stands (owner, ADR-154, ADR-294, ADR-314, 2026-11-29) | implemented |
| [460](#adr-460-the-hero-and-exchange-screens-checked-pages-that-scroll-when-too-small-the-maps-mirror-the-controllers-x-and-y-a-focus-rim-the-old-screens-retired-adr-313-adr-407-2026-12-02) | The hero and exchange screens checked: pages that scroll when too small, the map's mirror, the controller's X and Y, a focus rim; the old screens retired (ADR-313, ADR-407, 2026-12-02) | implemented |
| [461](#adr-461-the-hero-screens-layout-by-the-owner-four-misc-slots-the-misc-column-and-the-war-machines-beside-the-doll-the-army-half-the-row-icon-stats-numbers-inside-the-bars-the-preferred-creature-and-the-specialty-on-the-portrait-card-owner-adr-407-2026-12-02) | The hero screen's layout by the owner: four misc slots, the misc column and the war machines beside the doll, the army half the row, icon stats, numbers inside the bars, the preferred creature and the specialty on the portrait card (owner, ADR-407, 2026-12-02) | implemented, machine placement superseded by ADR-710 |
| [463](#adr-463-the-hero-screens-second-round-72-px-artifacts-the-close-button-on-the-resources-bar-panel-padding-whole-skill-groups-a-backpack-without-an-idle-scroll-bar-owner-adr-461-2026-12-03) | The hero screen's second round: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill groups, a backpack without an idle scroll bar (owner, ADR-461, 2026-12-03) | implemented |
| [466](#adr-466-placeholder-figures-for-creatures-and-heroes-primitives-put-together-by-kind-owner-2026-12-03) | Placeholder figures for creatures and heroes: primitives put together by kind (owner, 2026-12-03) | implemented |
| [501](#adr-501-a-relics-or-sets-description-is-in-its-pieces-tooltips-and-information-not-under-the-paper-doll-which-keeps-only-join-and-take-apart-owner-adr-407-2026-12-06) | A relic's or set's description is in its pieces' tooltips and information, not under the paper doll, which keeps only Join and Take apart (owner, ADR-407, 2026-12-06) | implemented |
| [502](#adr-502-a-skills-level-is-a-roman-numeral-on-the-spell-books-rank-badge-at-its-tiles-corner-in-place-of-pips-owner-adr-463-adr-493-2026-12-06) | A skill's level is a Roman numeral on the spell book's rank badge at its tile's corner, in place of pips (owner, ADR-463, ADR-493, 2026-12-06) | implemented |
| [503](#adr-503-the-exchange-screens-sides-are-laid-out-as-the-hero-screen-the-portrait-card-with-the-skills-the-doll-with-its-machines-and-the-backpack-the-army-at-the-foot-owner-adr-407-adr-461-2026-12-06) | The exchange screen's sides are laid out as the hero screen: the portrait card with the skills, the doll with its machines and the backpack, the army at the foot (owner, ADR-407, ADR-461, 2026-12-06) | implemented |
| [505](#adr-505-the-exchange-screens-armies-share-a-row-under-the-sides-with-the-action-strip-between-them-the-taverns-army-is-a-read-only-army-row-owner-adr-500-adr-503-2026-12-06) | The exchange screen's armies share a row under the sides with the action strip between them; the tavern's army is a read-only army row (owner, ADR-500, ADR-503, 2026-12-06) | implemented |
| [544](#adr-544-artifact-tiles-share-their-rim-boxes-and-build-their-tooltips-when-asked-the-battle-timeline-is-built-once-a-frame-adr-521-2026-12-12) | Artifact tiles share their rim boxes and build their tooltips when asked; the battle timeline is built once a frame (ADR-521, 2026-12-12) | implemented |
| [689](#adr-689-hero-and-exchange-previews-2026-12-20) | Hero and exchange previews (2026-12-20) | implemented; the skills' focus caption superseded by ADR-755 |
| [701](#adr-701-might-and-magic-paper-dolls-2026-12-20) | Might and Magic paper dolls (2026-12-20) | partly superseded by ADR-704 |
| [702](#adr-702-weapons-and-shields-on-paper-dolls-2026-12-20) | Weapons and shields on paper dolls (2026-12-20) | superseded by ADR-704 |
| [704](#adr-704-artifact-slots-over-the-four-paper-dolls-2026-12-20) | Artifact slots over the four paper dolls (2026-12-20) | implemented |
| [707](#adr-707-paper-doll-stance-and-empty-slots-2026-12-20) | Paper doll stance and empty slots (2026-12-20) | implemented |
| [708](#adr-708-paper-doll-proportions-and-tailoring-2026-12-20) | Paper doll proportions and tailoring (2026-12-20) | implemented |
| [710](#adr-710-war-machines-above-miscellaneous-artifacts-2026-12-20) | War machines above miscellaneous artifacts (2026-12-20) | implemented |
| [712](#adr-712-shared-equipment-column-2026-12-20) | Shared equipment column (2026-12-20) | implemented |
| [714](#adr-714-equipment-actions-beside-the-boots-2026-12-20) | Equipment actions beside the boots (2026-12-20) | implemented |
| [845](#adr-845-mounted-hero-concepts-and-models-2026-12-30) | Mounted hero concepts and models (2026-12-30) | implemented, superseded in part by ADR-852 |

### ADR-433: Heroes shown by their portraits: a table of the town's heroes on the new-game screen, the army rows' frames, the town bar two rows tall (owner, ADR-225, ADR-294, ADR-407, 2026-11-29)
**Status**: implemented (2026-11-29). View only: no rule, save, map format or LAN change.

- **Owner**: the new-game screen's hero list as a table of portraits, four a row, split by class; on the town screen the Garrison and
  Visiting labels go, the frames show the hero's portrait (a stand-in icon without a hero), and buttons move to the right so the bar is
  lower.
- **Hero picker** (`HeroPicker`, a random map's player row): the chosen hero's portrait and name, or "Random"; a click opens the town's heroes
  as portraits with their names, the mages then the warriors under their headings, four a row (a faction's eight and eight make 4 × 4), and
  Random under them. Greyed until a town is picked, as before.
- **Army rows** (`ArmyBar`, the town, hero and exchange screens): the hero's frame shows its portrait (the lettered stand-in while it has
  none) in place of its name; an empty frame a dimmed hero icon. The rows have no caption.
- **Town bar**: the garrison over the visiting hero, the action strip beside them in two columns of four (`ArmyActionStrip.InColumns`), then
  Upgrade all, Swap, Exchange and the garrison hero's button (into the garrison, lead out or swap) in one column: the bar is as tall as the
  two rows.
- **Tavern cards** (`TavernCard`, owner's later ask): each card opens with the hero's portrait (a returning hero's own, the lettered stand-in
  while it has none), its name beside it and, under the name, the faction's crest before its class and faction, in place of the crest and
  name.

### ADR-435: Stats shown as their icons; the town's quick buttons greyed until their building stands (owner, ADR-154, ADR-294, ADR-314, 2026-11-29)
**Status**: implemented (2026-11-29). View only: no rule, save, map format or LAN change; the information sheets keep their words.

- **Owner**: icons in place of the words Attack, Damage and the others; the town's quick buttons off while their building is not built.
- **Stat icons**: the battle stack panel's icons (ADR-314) and the hero stats' stand for Attack, Defense, Spell Power, Knowledge, Mana,
  Morale, Luck, Damage, Health, Speed, Initiative and Shots (`HeroIcons.Stat(name)`). An information window's line of numbers (its parts
  three spaces apart, "Attack 3   Defense 2   Damage 1–2") shows each stat as its icon before the value and the other parts in words
  (`HeroIcons.StatLine`); so do the creature card (recruitment) and the tavern card's hero stats. A stat whose icon file is missing keeps
  its name.
- **Town quick buttons**: the Mage guild (or the war lodge), the Tavern, the Marketplace, the Blacksmith, the Fort and the Caravan are greyed
  while the town has not built that building, the reason as the tooltip ("… has no tavern yet: build it in the Hall", or that the town
  cannot build one); their key shows the reason on the status line. The Hall and Recruitment always open; a building is still built from
  the Hall.

### ADR-460: The hero and exchange screens checked: pages that scroll when too small, the map's mirror, the controller's X and Y, a focus rim; the old screens retired (ADR-313, ADR-407, 2026-12-02)
**Status**: implemented (2026-12-02), step 5 of the [hero screen plan](../../docs/papers/hero-screen-plan.md).

- **Sizes**: each screen's page sits in a scroll box (`Screens.AddScrollingPage`) that scrolls only when the window leaves it too little
  room and follows the focus, so nothing is out of reach on a small window or at 200 %. Under 1,600 px of window width the hero screen
  takes 56 px tiles (64 above), an 8 × 2 backpack page (10 × 2), and a narrower card (330, 380 above) and tabs column (340, 480), so at
  1280 × 720 the page scrolls only up and down. Both screens are shot at 1280 × 720 and 1920 × 1080 at 100 %, and at 1920 × 1080 and
  2560 × 1440 at 200 %, each mirrored too (the `*-screen-*` smoke scenarios).
- **Mirror**: the map's mirror (ADR-313) runs the hero screen's columns (tabs, doll, portrait card) and its bottom row the other way, so
  the screen keeps the map's sides. The exchange screen keeps the hero who moved on the left either way.
- **Controller** (ADR-407's X and Y): Y opens the focused control's information window beside it and closes it again. X, and the Menu key,
  open the focused stack's or artifact's action list (`ActionMenu`): the action strip's buttons for a stack, put on or take off and give to
  the other hero for an artifact, and Information; a refused action is greyed with its reason as its tooltip. In the list A chooses, B or X
  close it. A slot or tile the keyboard or the controller focused shows a bright rim and glow, as its own box draws no focus.
  `game-hero-screen-controller` splits a stack, puts on a cape and opens and closes the windows on the controller alone.
- **LAN chat**: hidden while a town, hero or exchange screen covers its place over the map, back when the screen closes.
- **Retired**: `HeroPanel`, `ExchangePanel`, the sections only they used (the text stats, skills, artifacts, war machines and spell book) and
  `--hero-screen`. The smoke scenarios that used the old screens run on the new ones.
- **Left**: the game has no high-contrast switch (only the map editor's preferences pass it to `UiTheme.Apply`), so the screens were not
  shot in high contrast; their frames, rarity marks and drop rings follow `UiTheme.HighContrast` once the game has one. The exchange
  commands run through a LAN client in the core tests (`LanGameTests`); the two-process run in Godot is still to do.

### ADR-461: The hero screen's layout by the owner: four misc slots, the misc column and the war machines beside the doll, the army half the row, icon stats, numbers inside the bars, the preferred creature and the specialty on the portrait card (owner, ADR-407, 2026-12-02)
**Status**: implemented (2026-12-02). ADR-710 and ADR-712 supersede machine placement on the hero and exchange screens.

- **Four misc slots** (were three): a hero wears four miscellaneous artifacts, and a fifth takes off the first. The paper doll has
  thirteen places. This is a rule change with no rules version: a save or replay whose record put on a fourth misc artifact replays
  differently (the artifact is worn instead of replacing the first).
- **Doll**: the four misc places stand in a column to the left of the figure, and the war machines in a column to the right of it, on both
  screens; the hero screen's own war machines section is gone. The hero screen shows the machines in colour whatever the icons' look
  (ADR-421).
- **Bottom row**: the army with its action strip, and the backpack, each half the width. The army row there has no hero's frame (the
  card has the portrait); its seven slots share the width and stay square, the creatures' portraits filling them. The status line under
  the strip is gone: refusals and notes go to the status bar (ADR-204).
- **Portrait card**: beside the portrait, the hero's preferred creature (ADR-048) as its portrait, with the creature, its upgrade and the
  battle bonus in the tooltip and its information window on a right click; under it the specialty's icon and what it does (it leaves the
  Skills tab). Then Attack, Defense, Spell power and Knowledge as icons in a row with their values under them, and morale, luck and
  scouting as a second row. Experience, mana and movement are icons before taller bars with "current/total" inside: experience counts all
  of it out of what the next level needs ("0/1000" at level 1; at the last level the bar is full and shows the experience alone). The
  exchange screen's compact card takes the same bars.

### ADR-463: The hero screen's second round: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill groups, a backpack without an idle scroll bar (owner, ADR-461, 2026-12-03)
**Status**: implemented (2026-12-03), partly superseded by ADR-689 (dismissal and formation layout) and ADR-757 (the group's points in a skill's tooltip). The owner reworked the hero screen (the skills onto the portrait card, the spell book as a window, the
backpack scrolling beside the doll, the heroes in a column on the right, the army under the doll) and left these notes.

- **Artifacts**: the doll's, the backpack's and the war machines' tiles are 72 px (56 on a window under 1,600 px wide), so the doll and the
  backpack fill their panel.
- **Close**: the screen's close button stands at the far end of the resources' bar above it (`ResourceTopBar.ShowClose`); the hero list
  takes its place at the top of the right-hand column.
- **Padding**: every panel of the screen is 16 px inside at the left and right and 12 px at the top and bottom (`UiSpacing.PanelSide`,
  `PanelEnd`).
- **Skills**: each group the hero has is a whole row of its three skills (`HeroSkillTable`, Core): a skill not learned yet is half visible,
  as an empty artifact place is; the group's points and each skill's text are in the tooltips and information windows. Three rows show,
  more scroll.
- **Backpack**: it shows the rows its box holds, more only as the artifacts need them (with an empty cell after them), so the scroll bar
  shows only when they do not fit.
- **Checked**: `HeroSkillTableTests`; `game-hero-screen` (the Biography tab is gone: the map's biography is in the hero's detailed
  information window, a click on the name).

### ADR-466: Placeholder figures for creatures and heroes: primitives put together by kind (owner, 2026-12-03)
**Status**: implemented (2026-12-03). Until creature and hero models exist, a battle's stacks were a capsule, a cylinder or a hovering
sphere, a map hero a capsule and a map monster a block; the owner asked for stand-ins that read better.

- **One figure per kind** (`PlaceholderFigure`, Godot.Shared/Art): primitives put together from the creature's tags and role. A humanoid
  carries a sword and a shield in the side's colour, a bow and quiver when it shoots, a staff with a glowing orb when it casts; giants
  and orcs are broader, elves and fey slimmer. Beasts stand on four legs, mounted creatures ride a horse with a lance and shield, dragons
  have a long neck, horns, glowing eyes and wings, constructs are blocks with a glowing slit, elementals floating spheres over a whirl.
  Flyers get wings swept back (they read from the strategy camera), holy creatures that are not human a halo, demons horns and a tail,
  the undead pale heads and glowing eyes, reptiles a tail. The body's colour stays the creature id's.
- **Battlefield**: the figure stands on the side's plate facing the enemy (a flyer floats over it); the body's colour is the one a hit
  flashes, the shield the side's (a control spell changes it); the count and health bar sit over its height. War machines keep their
  boxes.
- **Adventure map**: a hero is a rider in its owner's colour with a banner (a warrior with helmet, lance and shield; a mage with a pointed
  hat and staff) that turns to each step as it walks. A monster with a known creature stands as that creature's figure on its tile, larger
  for a larger creature, turned towards the viewer, its pieces batched like the other objects' boxes; a random monster keeps its block.
- **Checked**: `game-battle-3d`, `game-battle-zoom`, `game-battle-magic`, `game-adventure-intel`, `game-hire-hero`, `game-meet-by-click`.

### ADR-501: A relic's or set's description is in its pieces' tooltips and information, not under the paper doll, which keeps only Join and Take apart (owner, ADR-407, 2026-12-06)
**Status**: implemented (2026-12-06), superseded in part by ADR-757 (the tooltip names the whole and counts its pieces; the rest is in the
information window). Changes ADR-407's lines under the doll. The owner's note: put the sets' descriptions in the
tooltips and information of the artifacts that are their pieces; remove them from the paper doll's view.

- **Pieces**: `InfoSheets.ArtifactWhole` gives a relic's piece or a set's piece its whole's lines: "A piece of Regalia of the Undead
  King: 1/3 worn" (or "Set …"), what the whole gives ("Joined: …", "Every piece worn: …"), the set's notes, and each piece with "worn",
  "carried" or "missing" for the hero. The hero and exchange screens' tile tooltips and the artifact's information window
  (`InfoSheets.Artifact`, now with the hero) show them; without a hero the lines name the whole and its pieces without progress.
- **Under the doll** only what can be done: a relic whose pieces are all worn with Join, a whole relic with Take apart. A relic's or
  set's progress line ("Regalia of the Undead King 1/3") is gone.
- **Tests**: `InfoSheetTests` (a relic's piece worn, carried and missing; a set's piece; a plain artifact adds nothing).

### ADR-502: A skill's level is a Roman numeral on the spell book's rank badge at its tile's corner, in place of pips (owner, ADR-463, ADR-493, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-463's level pips. The owner's note: show a skill's level the way the spell book shows a
spell's rank.

- **Badge**: a learned skill's tile carries the spell book's gilded roundel (`SpellBookArt.RankBadge`, its drawn fallback without the art)
  at its lower right corner, its level as I, II, III or IV (Basic … Master); the numeral is warm when an artifact adds to the level, a
  level III or IV one brighter. A skill not learned has none (its tile is dimmed). The badge scales with the tile (radius 9 … 17 px), so
  the hero screen's, the tavern's and the exchange's tiles all show it.
- **Where**: `SpellCell.DrawRankBadge` draws both the spell book's and the skills' badges; `SkillLevelBadge` lays it over a skill's tile
  (`HeroSkillIconsSection.Tile`). The tiles lose the pips' row, so the skill table is shorter.

### ADR-503: The exchange screen's sides are laid out as the hero screen: the portrait card with the skills, the doll with its machines and the backpack, the army at the foot (owner, ADR-407, ADR-461, 2026-12-06)
**Status**: implemented (2026-12-06), partly superseded by ADR-689 (transfer controls and narrow layout). Changes ADR-407's exchange layout (the compact card, the skills as small icons, the machines in a
column of their own). The owner's note: bring the hero exchange screen much closer to the hero screen in layout and structure.

- **A side** (the mover's on the left, the other mirrored on the right so the dolls face each other by the spine) is the hero screen's
  panels (`HeroScreenPanel.Frame`): the **card** (the crest beside the name in gold, which opens the hero's information, over the level and
  class; the portrait card at a 112 px portrait: stats, morale, luck, scouting, the preferred creature and specialty tiles, the bars; the
  skills by whole groups as 40 px tiles with their level badges, ADR-502), the **equipment** (the paper doll with the war machines upright on
  its spine side, the relics to Join or Take apart and Take off all under it, then the backpack in seven scrolling columns, as the hero
  screen's scrolls), and the **army** at the foot. The spine and the title row stay as they were.
- **Same parts**: the hero screen's sections (`HeroHeaderSection`, `HeroCardSection`, `HeroSkillIconsSection`, `HeroGearSection`,
  `WarMachineSlotsSection`) with sizes as parameters; the portrait card's compact mode and the exchange's skill strip are gone. The
  exchange's card shows no Open for waiting level-ups (the exchange is the question that waits).
- **Small windows**: two sides need about 1,600 px of width and 760 of height; below that the page scrolls (ADR-460), as the hero screen's
  does. Smoke `game-exchange*` (their points moved with the army and the dolls) and `exchange-screen-*` (now the blade's hover badge, which
  every size shows).

### ADR-505: The exchange screen's armies share a row under the sides with the action strip between them; the tavern's army is a read-only army row (owner, ADR-500, ADR-503, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-503's army at each side's foot and ADR-500's army column.

- **Exchange**: the two sides' card and equipment panels stand beside the spine; under them one row holds the left army, the action strip
  in three columns and the right army, the armies without the heroes' portraits (each side's card is its hero). The title row is one line:
  the title, the status, Revert and close.
- **Tavern**: the sheet's faction line is gone (the crest's tooltip names it); the army sits under the skills, spells and artifacts as the
  town's garrison row shows one, only to look at (`ArmyBar.ReadOnly`: no picking or dragging, a right or double click opens a stack's
  information).

### ADR-544: Artifact tiles share their rim boxes and build their tooltips when asked; the battle timeline is built once a frame (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12), superseded in part by ADR-757 (the rarity in the tooltip). Phase 4 of the
[fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: measured on the hero and exchange screens and the battle HUD. Every `ArtifactTile.Show` set six style overrides, each
  with a new pair of boxes, and Godot raises a theme change for every override call, an unchanged or absent one too; each change
  queued a `ThemedBevels` update. One refresh of the hero screen (113 tiles) cost 65–72 ms in those calls and about 2,700
  deferred bevel updates (85–135 ms, 3.7–5 MB) later in the frame. Every tile also worked out its whole tooltip at `Show`
  (about 85 KB a carried artifact). The battle view's `Idle` comes after every step it shows, so the timeline was rebuilt many
  times a frame (80 rebuilds in 4 frames of `game-battle-3d`, 64 in the one frame of a quick combat), most showing the same order.
  The spell book's two boxes a cell draw measured 208 B and 0.1–0.4 ms, and a cell draws only on change: left.
- **Decision**: a tile takes one box a rim colour and contrast, made once and shared by every tile and state (nothing edits a box
  once given). The two drop rings are shared the same way, by colour. It sets a style, the drop ring's box or the letters' look only when it changes, the six states as one bulk theme
  change. Its tooltip's details (what it gives, the relic or set, "Put on:") are worked out the first time the pointer or the
  focus comes to it, or Godot asks for the tooltip; the name and rarity are set at `Show`. `BattleTimeline.Show` works out the
  order at once (and so whether it shows) and builds the entries at the end of the frame, only when the order differs from what
  is shown (and not at all when the timeline has left the tree by then).
- **Not taken**: the timeline's entries updated in place (one build a changed frame is 2–10 ms); `BattleHud.Refresh` once a frame
  (it would run after `BattleInputController`'s hover on `Idle`, and the prompt would overwrite the hover's line); shared boxes in
  `SpellCell._Draw`; `HeroPortraitCard` updated in place (4–6 ms, 340 KB and 40 nodes a refresh: in the plan's open list).
- **Checked**: deferred bevel updates a scenario 13,796 to 1,247 on the hero screen, 12,296 to 1,077 on the exchange, 9,577 to
  1,055 for an artifact drag; a hero refresh's bytes 1.21 to 0.66 MB and its time on a quiet run 70–146 to 10–13 ms; tooltip
  details built 141 to 5; timeline builds 80 to 4 (`game-battle-3d`), 65 to 2 (`game-auto-combat`), 55 to 25 (`game-ai-spells`).
  Frames of 28 scenarios unchanged, the new `game-artifact-tooltip` among them (the tooltip and the status bar's line on hover
  match the code before frame for frame).

### ADR-689: Hero and exchange previews (2026-12-20)
**Status**: implemented. Extends ADR-407, ADR-462 and ADR-505. Supersedes parts of the layouts in ADR-463 and ADR-503. The skills' focus
caption superseded by ADR-755.

Apply the [approved hero and exchange designs](../../docs/design/presentation.md#hero-and-exchange-screens).
A visitor must keep a creature while a garrison may empty. A weapon can replace another on a direct drop
or go into a backpack on a quick transfer. Show the planned result for each side before sending the existing
commands. Preserve the exchange opening as the single Undo point. On narrow screens give both inventories
priority and let the player bring both portrait cards forward together.

Use the battle deployment calculation for the formation diagram so large stacks and additional columns stay
accurate. Give skills a focus caption and distinguish a siege-only machine from one ready in the field.
Keep dismissal beside the hero's identity and name the losses before confirmation so an inventory change
cannot be confused with removing a hero.

### ADR-701: Might and Magic paper dolls (2026-12-20)
**Status**: implemented. Slot placement superseded by ADR-704. Supersedes HXS-7 of ADR-407. Extends ADR-461 and ADR-503.

The owner asked for male and female figures for both Might and Magic. Use four painted costumes on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens). The hero's class
selects the costume family. The [roster](../../docs/technical/development.md#editing-heroes) associates the
cut with the displayed portrait so renamed heroes and map portrait overrides work without new saved state.
The figure is an art choice even for nonhuman portraits and has no effect on equipment rules.

In the game camera a central head slot covered the entire visor or hood. Flanking the figure with the
equipment keeps both visible and gives the four costumes the same drop targets. Muting the figure
during a transfer leaves the highlighted destinations easy to distinguish on both sides.

### ADR-702: Weapons and shields on paper dolls (2026-12-20)
**Status**: superseded by ADR-704. Extends ADR-701.

The owner asked to see equipped weapons and shields on all four figures. Reuse each artifact's painting
on the [hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens) so the item
in hand matches its slot. Fit each weapon by the grip and each costume by the hand. This keeps changes of
gear visible without separate paintings for every combination. A relic that occupies both hands shows
the corresponding pieces because its combined icon depicts the whole outfit. Keep the interaction and
the complete relic icon on the existing tiles.

### ADR-704: Artifact slots over the four paper dolls (2026-12-20)
**Status**: implemented. Supersedes the layout in ADR-701 and all of ADR-702.

After reviewing the equipped figures, the owner chose the original artifact positions on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens).
Keep the four costumes from ADR-701 behind the tiles. The tiles alone show equipment, so the hero
can change appearance with the portrait and class while the familiar drop targets stay in place.

### ADR-707: Paper doll stance and empty slots (2026-12-20)
**Status**: implemented. Extends ADR-704.

The empty helmet and armour glyphs doubled the painted details and the boots slot sat between widely
spaced feet. The owner chose a narrower stance and blank empty cells on the
[hero and exchange screens](../../docs/design/presentation.md#hero-and-exchange-screens).
Keep the slot outlines and original targets so players can still see where to drop equipment.

### ADR-708: Paper doll proportions and tailoring (2026-12-20)
**Status**: implemented. Extends ADR-707.

The owner asked for more natural robe openings and adult proportions across the four figures.
Paint the folds, lining and boots together so the cloth hangs around the legs. Fit each costume to
the [hero panel](../../docs/design/presentation.md#hero-and-exchange-screens) using estimated inseam
and knee positions. As a visual reference, the [FAA anthropometry tables](https://hf.tc.faa.gov/hfds/download-hfds/hfds_pdfs/Ch14_Anthropometry_and_biomechanics_Oct2009.pdf#page=25)
(measurements 34, 38 and 49) give ratios of roughly 47–48% and 28–29% of stature above the floor
from the male and female medians. Allow for headgear and preserve the original equipment targets.

### ADR-710: War machines above miscellaneous artifacts (2026-12-20)
**Status**: implemented. Supersedes the hero screen's machine placement in ADR-461.

The owner wanted a larger figure without losing equipment space. Combining the two side columns
lets the figure grow while the artifact targets stay the size of backpack cells. The exchange
still fits two heroes side by side. See the [equipment layout](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-712: Shared equipment column (2026-12-20)
**Status**: implemented. Extends ADR-710 and supersedes exchange machine placement in ADR-461.

The owner wanted both heroes in an exchange to use the same equipment layout as the hero screen.
Anchoring the two groups at opposite ends separates machines from artifacts and keeps the lower
edge aligned with the actions. See the [equipment layout](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-714: Equipment actions beside the boots (2026-12-20)
**Status**: implemented. Extends ADR-712.

The owner asked for the same controls on both screens. Flanking the boots leaves more height for
the figure. In exchange the book supports inspection while a transfer is pending, so spells cannot
interrupt that decision. See the [equipment actions](../../docs/design/presentation.md#hero-and-exchange-screens).

### ADR-845: Mounted hero concepts and models (2026-12-30)

**Status**: implemented, superseded in part by ADR-852 (use in play).

Use one mounted figure for each faction, class and gender combination in the
[painted sheets](../../docs/content/art/mounted-heroes/README.md). Conflux uses Magic and
Dragon Utopia uses Might. The resulting 36 designs can share a pose and mount across
individual heroes while preserving the faction silhouette. A taller standard carries
the pennant behind the rider to keep it clear of the face in profile.

Keep a skinned combat master and a close-view LOD0 with each study. The
[model brief](../../tools/haven/heroes/README.md) budgets both tiers for the entire
mounted figure so that armour, hair and tack compete for the same detail allowance.
These idle studies leave the live map assets and travel budgets in ADR-842 unchanged.
