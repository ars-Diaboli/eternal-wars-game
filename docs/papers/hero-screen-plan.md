# Hero and exchange screens: study and plan

The plan to rebuild the **hero screen** and the **exchange screen** (two own heroes meeting, ADR-153). The aim is the look and finish
of a current commercial strategy game, in the frames the rest of the game already has (ADR-310, ADR-311), with better organisation and
the quick army and artifact handling HoMM3 players know from HotA. It keeps this game's own rules.

The file has these parts:
- the **study**: what the game has today, what the references do, and the gaps;
- the **target**, then each **screen** with its layout;
- the **army and artifact shortcuts** that the town, hero and exchange screens share;
- the **technical design**, the **art**, the **plan** in steps, and the **decisions** (HXS-1 … HXS-12, answered by the owner, ADR-407).

Steps 1 and 2 are built: the core, and the shared widgets (the army row's gestures, the action strip, the split dialog's quick buttons, the artifact tile, paper doll, backpack grid and portrait card). The hero screen and the exchange screen are built behind `--hero-screen=new` (steps 3 and 4); the town screen's Exchange button needs no flag, as the old exchange panel takes a town exchange too. The owner took the recommendation on every question but one: a hero **can be dismissed** from the hero
screen (HXS-10). They also asked for **artifact rarity tints**, as in Diablo II. The screens below follow the answers. When every step
is built, this file stays in `papers/` as the report. The rules move into
[presentation.md](../design/presentation.md), [heroes.md](../design/heroes.md) and
[adventure-map.md](../design/adventure-map.md#meeting-heroes).

## Study

### What the game has today

**Hero screen.** `HeroPanel` (ADR-223) is a full-screen 2D panel that **scrolls**. It is one column of rows over an opaque background,
between the top bar and the status bar. It is built from `HeroSection`s, and each section rebuilds alone on its own events.

| Part today | What it does | What holds it back |
|---|---|---|
| Header (`HeroHeaderSection`) | "Previous hero", the crest, "Orrin, level 3 Knight (Haven)", "Next hero", × | No portrait, though portraits exist (`textures/ui/heroes/`). No hero list to jump to. Text buttons |
| Stats (`HeroStatsSection`) | Six badges (the four stats, mana, experience), then one text line with morale, luck, movement, scouting and level-ups waiting, then a line for "Artifacts: …", the specialty and the biography | Where a number comes from is only "12 (10 + 2)". Morale, luck and movement are plain text. There is no experience bar |
| Skills (`HeroSkillsSection`) | Each group with its points ("Might 3/6"), then each skill with its icon, its level and its full description | A tall list of paragraphs. The descriptions take most of the screen. Nothing is shown at a glance |
| Army (`HeroArmySection`) | An `ArmyBar` with drag, split, one creature and spread (ADR-294) | The shortcuts are only in the slot's tooltip. There is no dismiss, though `DismissStackCommand` takes a hero |
| War machines, spell book, adventure spells | Rows of icons and buttons | Three loose rows. The spell book is a list of buttons |
| Paper doll (`HeroArtifactsSection`) | A 4-column grid of text buttons ("Head: Helm of …"); Assemble / Take apart buttons | No figure and no icons. The slots carry no shape, and the doll reads like a table |
| Backpack | One text button per artifact ("Ring of … (Ring)") | 50 places as a flow of text. No sorting or filtering. No marks for what fits where, no comparison with what is worn |
| Status line | "Refused: …" under everything | Easy to miss after scrolling |

**Exchange screen.** `ExchangePanel` (ADR-153, ADR-162) shows two columns, one per hero. Each column holds the name, one line of the
four stats, the `ArmyBar`, a war-machine button each ("Ballista →"), a 3-column text paper doll, Assemble buttons and the backpack.
It scrolls.

| What holds it back |
|---|
| No portraits, specialties, skills or movement left: the things that decide who should carry what are missing |
| Nothing moves everything at once. Handing a whole army over takes one drag per stack, and handing over gear takes one per artifact |
| The two columns are lists, not mirrored panels. The doll and the backpack of the far hero are a long scroll away |
| The hint line changes with what is picked, but there is no mark on the places where a drag may land |

**The army row** (`ArmyBar`, ADR-294) is shared by the town, hero and exchange screens:
- drag a stack to move, merge or swap it;
- **Shift** + drag opens the split dialog, **Ctrl** + drag moves one creature;
- **Alt** + click spreads the stack evenly over the empty slots;
- a double or right click opens the stack's information;
- click a stack, then a slot, does any of these by keyboard or controller.

The town screen's bottom bar adds Split, Upgrade all, Swap and Dismiss. The core plans the spread
(`ArmyArrangements`) and runs it as one `ArrangeArmyCommand`. A hero never gives away its last stack, and never dismisses it.

### HoMM3 and HotA

- **Hero screen**:
  - one fixed page, with no scrolling;
  - the large portrait, name and class at the top left, then the four primary stats as big icons with the numbers under them, then
    the specialty, experience and spell points;
  - morale and luck as icons;
  - eight secondary-skill slots in a 2 × 4 grid, each an icon with its level written under it;
  - the paper doll on the right: a figure with the slots placed on the body, and the backpack as a row of five with arrows;
  - the army as seven slots along the bottom;
  - small buttons for the quest log, splitting, the formation (loose or grouped) and dismissing the hero.
- **Exchange screen**: the two heroes mirrored left and right. Each side has its portrait, stats, skill icons, war machines and seven
  slots, and the two paper dolls face each other in the middle. Stacks and artifacts move by drag or click.
- **HotA**:
  - in the army rows: split off one creature, split a stack evenly over the free slots, and gather every stack of one creature
    into one;
  - in the exchange window: buttons that move or swap the two armies and the two heroes' artifacts in one click;
  - hotkeys in most windows;
  - a larger, scrollable backpack.
- **What it gets right**:
  - the page never moves, so the eye learns where everything is;
  - icons with small numbers carry the state, and descriptions wait for a right click;
  - handing a whole army over (chaining heroes) is a few clicks in HotA.

### HoMM5 and current games (quality bar, not features)

- **HoMM5**: the hero screen's portrait is large and painted, and the skills are an icon grid with their perks. The inventory is a
  grid, sorted and filtered by slot in the expansion. The exchange screen mirrors two hero panels with army rows.
- **Recent 4X and tactics games with heroes** set the bar for finish:
  - stats with a breakdown on hover (base, level, skills, items, effects);
  - item tooltips that **compare** with what is worn ("+2 Attack, −1 Defence against your current helm");
  - the slots that fit a dragged item light up, and the others dim;
  - inventory sorting and filters;
  - a **revert** for the changes made since the screen opened;
  - one-click "give all" and "swap" buttons between characters;
  - every action confirmed by a sound and a short flash on the slots that changed.
- **Every screen works** with mouse, keyboard and controller (ADR-034, the Steam Deck), and at 1280 × 720 with the UI scale (ADR-313).

### Gap analysis

| Feature | HoMM3 / HotA | Current games | Ours today | Target |
|---|---|---|---|---|
| One page, no scrolling | Yes | Yes | Scrolls | Fits 1920 × 1080 between the top and status bars; at 1280 × 720 only the skills panel scrolls |
| Large portrait | Yes | Yes | None | The portrait card at the top left |
| Stats with a breakdown | No | Yes | "12 (10 + 2)" | Each stat's sources in its tooltip |
| Skills at a glance | Icon grid | Icon grid | Paragraphs | An icon grid by group; the description in the tooltip or the info window |
| Paper doll as a figure | Yes | Yes | Text grid | A silhouette with the slots on it |
| Artifact icons | Yes | Yes | None (text) | Icons, with a placeholder until they are drawn |
| Rarity at a glance | No | Yes (Diablo II's colours) | No | A tint per rarity on every artifact tile and name (HXS-13) |
| Backpack sort / filter | HotA (scroll only) | Yes | No | Sort and slot filter; a click on a doll slot filters the backpack to what fits |
| Item compare | No | Yes | No | The change in stats in the tooltip |
| Drop places marked | Partly | Yes | No | The places that take the dragged thing light up |
| Split off one / evenly / gather | HotA | Yes | One (Ctrl + drag), evenly (Alt + click) | All of them, with buttons too (see the shortcuts) |
| Move or swap the whole army | HotA | Yes | No | Buttons and keys on the exchange screen |
| Give all artifacts / swap gear | HotA | Yes | No | Buttons and keys on the exchange screen |
| Revert the exchange | No | Yes | No | Yes (HXS-5) |
| Dismiss a stack from the hero screen | Yes | Yes | No (the command exists) | Yes, with a question first |
| Dismiss the hero | Yes | — | No | Yes, with a question first (HXS-10) |
| Exchange of two heroes in a town | Yes | — | No (Swap only) | Yes (HXS-6) |

## Target

- **One look**: every panel, slot, button and tooltip is framed by the bevel shader (ADR-310, ADR-311). Windows use `WindowFrame`
  with the faction's accent on the rim (ADR-294). The army is the shared `ArmyBar`, and the hero's portrait is the hero card's.
- **One page**: nothing scrolls at 1920 × 1080. At 1280 × 720 and the largest UI scale, only the skills panel and the backpack grid
  scroll, never the page.
- **Numbers where the choice is made**: stats, movement, mana and experience show as numbers and bars. Where each comes from is one
  hover away, and the full text is one right click away (the information windows, ADR-154).
- **Two clicks or fewer** for every common move. Each shortcut also has a button (or an entry in the slot's menu) for the keyboard
  and the controller.
- **Rules in the core**: every shortcut is one command whose effect the core plans and checks, so a refusal changes nothing. LAN
  games, replays and the computer players see it like any other command (ADR-036).
- **Feedback**:
  - a short flash on each slot that changed;
  - a sound per kind of move (creatures, metal for artifacts, wood for machines);
  - a refusal on the status bar, and in the screen's own line until the next move.

## Screens

### Hero screen

```text
+-------------------------------------------------------------------------------------------------+
| top bar (resources)                                                                             |
+-------------------------------------------------------------------------------------------------+
| [<] [crest] Orrin, Knight of Haven - level 12     [hero strip: o o O o o]    [>] [dismiss] [x]  |
+------------------------------+-----------------------------------+------------------------------+
| +--------+  Attack  12       |        PAPER DOLL                 |  SKILLS            [Spells]  |
| |        |  Defense  9       |          [head]                   |  Might 4/6                   |
| |portrait|  Power    3       |   [neck]         [cloak]          |   [ic][ic][ic]               |
| |        |  Knowl.   4       |  [weapon] (figure) [shield]       |  Magic 2/6                   |
| +--------+                   |   [ring]  [body]   [ring]         |   [ic][ic]                   |
| xp  ======-----  41 200      |          [boots]                  |  Pathfinding 1/6             |
| mana ====------  14/40       |   [misc] [misc] [misc]            |   [ic]                       |
| move =========-  1 240/1 500 |   relic: Armour of ... 3/5  [Join]|  Specialty                   |
| morale +2  luck +1  scout 6  |                                   |   [ic] Archers +5% per level |
| level-ups waiting: 1 [Open]  |                                   |                              |
+------------------------------+-----------------------------------+------------------------------+
| ARMY [hero] [ ][ ][ ][ ][ ][ ][ ]  | machines [ ][ ][ ][ ]  | BACKPACK 17/50  [sort v][filter] |
| Split Spread Singles Gather Dismiss|                        | [ ][ ][ ][ ][ ][ ][ ][ ][ ][ ]   |
|                                    |                        | [ ][ ][ ][ ][ ][ ][ ][ ][ ][ ]   |
+-------------------------------------------------------------------------------------------------+
| status bar: what the pointer is over, the hotkey, a refusal                                     |
+-------------------------------------------------------------------------------------------------+
```

- **Title row**:
  - ◄ ► step through the player's heroes ([ and ], as on the town screen);
  - the crest, then the name, class, faction and level; a click on the name opens the hero's information window;
  - the **hero strip**: a small portrait of each of the player's heroes, the shown one raised; a click switches to that hero;
  - **Dismiss hero** (HXS-10), set apart from the arrows. It asks first and says what is lost: "Dismiss Orrin? The army, the war
    machines and 9 artifacts are lost; Orrin returns to the tavern at level 1." When dismissing is refused, the button is greyed and its
    tooltip gives the reason (see the rules under the technical design). It has no key, on purpose;
  - ×.
- **Portrait card** (left):
  - the portrait large, framed in the player's colour;
  - the four primary stats as icon and number, each tooltip listing its sources: base, levels, artifacts, skills, specialty,
    statuses and map bonuses (Core: `HeroStatSources`);
  - three thin bars with their numbers: experience to the next level (gold), mana (blue), movement left today (green), as on the
    hero card (ADR-309);
  - morale, luck and scouting as icons with signed values, each with its sources in the tooltip;
  - when level-ups wait, a line with "Open", which asks the level-up question.
- **Paper doll** (centre):
  - a dark **silhouette** of a figure, with the twelve slots placed on it: head, neck, cloak, body, weapon, shield, two rings,
    boots, three misc;
  - an empty slot shows its kind as a faint glyph. A slot a relic blocks shows the relic's icon dimmed, and its tooltip says
    "held by …";
  - under the figure, each relic or set the hero has pieces of: its progress ("3/5"), the bonus it gives in its tooltip, and Join / Take apart.
- **Skills** (right):
  - per group, its points ("Might 4/6") and its skills as icons, each with its level as pips;
  - an artifact's added level shows as a pip of another colour;
  - the full description is in the tooltip and the information window;
  - the specialty under them;
  - a **Spells** tab holds the spell book, as spell icons by school with their ranks, and the adventure spells as buttons that cast
    or aim, greyed with the reason;
  - a third tab, **Biography**, shows the map author's text (ADR-257) when there is one.
- **Bottom row**:
  - the **army** (`ArmyBar`) with its **action strip**: Split, Spread, Singles, Gather and Dismiss act on the picked stack (see the
    shortcuts);
  - the **war machines**, as four icon slots, empty ones dim;
  - the **backpack** as an icon grid of 10 × 2 per page, with its count ("17/50"), paging by the wheel or the arrows, a
    **sort** (slot, tier, value, newest) and a **filter** by slot kind. The view is sorted, not the backpack itself (HXS-9).
- **Rarity tints** (HXS-13): every artifact tile, on the doll, in the backpack and on the exchange screen, has a face washed in its
  rarity's colour and a rim of the same colour. The artifact's name in its tooltip and information window is written in that colour:
  - **minor**: blue;
  - **major**: yellow;
  - **relic** (the tier, an assembled relic and the Grail): orange;
  - **a set's piece**: green, whatever its tier, so a set reads as one family.

  A spell scroll takes its tier's colour. The colours are theme tokens, light enough to read on the near-black faces. Each rarity also
  has a small corner mark, so that the colour is never the only cue (high contrast, colour blindness). Sorting by tier groups the
  backpack by colour.
- **Artifact handling** (all ADR-162's moves stay):
  - while an artifact is dragged or picked, the doll slots and the backpack that take it light up, and the rest dim;
  - a click on an empty doll slot filters the backpack to the artifacts that fit it;
  - a **double click** puts a carried artifact on, or takes a worn one off;
  - a carried artifact's tooltip compares it with what it would replace: "+2 Attack, −1 Knowledge; takes off Helm of …";
  - a relic's piece names the relic and how many pieces are worn.
- **Status**: refusals go to the status bar (ADR-204). A short line under the action strip repeats the last one until the next move.

### Exchange screen

```text
+-------------------------------------------------------------------------------------------------+
| Exchange                                                                          [Revert] [x]  |
+----------------------------------------------+---+----------------------------------------------+
| [portrait] Orrin, Knight 12                  |   |                  Mara, Cleric 7 [portrait]   |
|  A 12  D 9  P 3  K 4   move 1 240  mana 14   |   |   A 4  D 5  P 6  K 7   move 300  mana 31     |
|  skills [ic][ic][ic][ic]  spec [ic]          |   |   skills [ic][ic]  spec [ic]                 |
| ARMY [ ][ ][ ][ ][ ][ ][ ]                   |>> |                  [ ][ ][ ][ ][ ][ ][ ] ARMY  |
|                                              |<> |                                              |
|                                              |<< |                                              |
| machines [ ][ ][ ][ ]                        |>  |                  [ ][ ][ ][ ] machines       |
|                                              |<  |                                              |
|   doll (figure, 12 slots)                    |>> |           doll (figure, 12 slots)            |
|                                              |<> |                                              |
|                                              |<< |                                              |
| backpack 17/50 [sort][filter] [grid 10 x 2]  |   |  [grid 10 x 2] [sort][filter] backpack 3/50  |
+----------------------------------------------+---+----------------------------------------------+
| status bar                                                                                      |
+-------------------------------------------------------------------------------------------------+
```

- **Two mirrored hero panels**, the mover on the left. Each panel shows:
  - the portrait;
  - the four stats, movement left and mana;
  - the skills as small icons;
  - the specialty icon (its text in the tooltip), so a creature or artifact specialty shows who should get what;
  - the army row, the war machines, the doll and the backpack, laid out as on the hero screen.
- **The middle spine**: one column of icon buttons for each band:
  - **Army**: give the whole army → (also ←), swap the armies ⇄;
  - **Machines**: give every machine the other hero lacks → (also ←);
  - **Artifacts**: give all → (also ←), swap the worn sets ⇄;
  - each button's name, key and, when greyed, the reason go to the status bar.
- **Give everything** (army, machines and artifacts) has its own key (Ctrl + → / Ctrl + ←), for the classic hand-over from a
  scout to the main hero.
- **On each stack, on hover**: an arrow badge pointing to the other hero sends the whole stack across, and Shift + click on the badge
  asks how many. Each artifact gets the same badge.
- **Revert** (HXS-5) puts both heroes back as they were when the screen opened. It is greyed until something has changed.
- **Close** or Escape ends the exchange (`CompleteExchangeCommand`), as now.

### Army shortcuts (town, hero and exchange screens)

The army row keeps every gesture it has, and gains these. Each one is also a button on the action strip (or a spine button), so the
keyboard and the controller reach it: pick the stack, then press the button.

| Action | Mouse | On the action strip | Where | Today |
|---|---|---|---|---|
| Move, merge or swap | Drag; or click, then click a slot | — | All | Yes |
| Split, choosing how many | Shift + drag; Shift + click on the target slot | Split | All | Yes |
| Move one creature | Ctrl + drag | — | All | Yes |
| **Split off one** into the first free slot | Ctrl + click | One | All | New |
| **Spread evenly** over the free slots | Alt + click | Spread | All | Yes |
| **Singles**: fill every free slot with one creature | Ctrl + Alt + click | Singles | All | New |
| **Gather** every stack of this creature into this one | Shift + Alt + click | Gather | All | New |
| **Send the stack** to the other army | The hover arrow badge; Shift + badge: how many | Send → | Exchange, town | New |
| **Send every stack of this creature** to the other army | Alt + drag onto the other row | Send all of this kind → | Exchange, town | New |
| **Dismiss** the stack (asks first) | Drag onto the dismiss button | Dismiss (Delete key) | Town, hero (the exchange's open question refuses it) | Town only |
| **Give the whole army** / **swap the armies** | The spine's buttons | — | Exchange (the town's Swap moves heroes) | New |
| Information | Right click; double click | — | All | Yes |

- **The split dialog** gains quick buttons: **1**, **Half**, **All but one** and **Even** (the spread). A number can be typed. Both
  sides' counts stay under the slider ("18 · 6"), as now.
- **Rules**:
  - a hero keeps one stack, as `MoveStackCommand` already insists. "Give the whole army" leaves one creature of the hero's weakest
    stack behind (the lowest tier, then the fewest, then the last slot; HXS-3). Sending a hero's last stack, or every stack of its only
    kind, leaves one creature of it; sending a chosen number that would take the whole last stack is refused;
  - a garrison may give everything, even with a garrison hero in the town (as a stack moved by hand may), and the two armies of a
    swap may be a garrison left empty, never a hero's;
  - when the other army has too few free slots, as much moves as fits: every stack merges onto the other army's stack of its
    creature, and the creatures without one take the free slots in slot order. The status bar says what stayed
    ("Two stacks stayed: no free slot").
- **Singles and spread** use only the army's free slots: nothing merges into another stack, and the source stack keeps what is left.
- **Gather** takes every stack of that creature in **this** army into the clicked slot.
- **Within one army** an arrangement works whenever the stacks may move: a hero's at any time on its turn (also during its exchange), a
  town's while no question waits. **Between two armies** they are two heroes whose exchange is open, or one town's garrison and visiting
  hero; nothing else.

### Artifact shortcuts (hero and exchange screens)

| Action | Mouse | Key / button | Where |
|---|---|---|---|
| Put on or take off | Double click; drag to the doll or the backpack | Enter on the focused artifact | Hero, exchange |
| Give to the other hero, worn where its slot is free | Drag to the other doll; the hover badge | — | Exchange |
| Give to the other hero's backpack | Drag to the other backpack; Shift + badge | — | Exchange |
| **Give all artifacts** (worn ones worn where the slot is free, the rest carried) | The spine's button | Shift + → / Shift + ← | Exchange |
| **Swap the worn sets** | The spine's button | Ctrl + Space | Exchange |
| **Take off everything** into the backpack | — | A button under the doll | Hero |
| Filter the backpack to a slot | Click an empty doll slot | — | Hero, exchange |

Spell scrolls are artifacts and travel with them. Relics move whole, and a relic that cannot be worn by the receiver goes into its
backpack.

### Hotkeys

The same keys work on both screens where they mean the same thing. They are input actions, like the town screen's (`TownScreenKeys`),
so they can be rebound later.

| Key | Hero screen | Exchange screen |
|---|---|---|
| Escape | Drops what is picked, else closes | Drops what is picked, else ends the exchange |
| H | Closes (it opened the screen) | — |
| [ / ] | Previous / next hero | — |
| Space | — | Swap the armies |
| Ctrl + Space | — | Swap the worn sets |
| → / ← with Alt | — | Give the whole army right / left |
| → / ← with Shift | — | Give all artifacts right / left |
| → / ← with Ctrl | — | Give everything right / left |
| Ctrl + Z | — | Revert (HXS-5) |
| Delete | Dismiss the picked stack (asks) | — (the status line says the open exchange refuses it) |
| Ctrl + Tab | Skills ⇄ Spells ⇄ Biography | — |
| The arrows, Enter | Move the focus and act (the focus order runs the panels left to right) | The same |

Controller: the d-pad moves the focus and A acts. X opens the picked stack's or artifact's action menu (the strip's buttons as a
list), Y is the information window and B is Escape. The shoulder buttons are previous and next hero, or give right and left on the
exchange screen.

### Input, layout and text

- **Sizes**: the screens are laid out for 1920 × 1080 within the top and status bars. At 1280 × 720, the portrait card and the skills
  panel shrink first, and the backpack shows 8 × 2.
- **Mirroring**: the adventure map's mirror (ADR-313) mirrors the hero screen's columns too, and the exchange screen keeps the mover
  on the left.
- **High contrast** keeps the flat boxes (ADR-311). Drop places are marked by a rim and a glyph, not only by brightness.
- **Text**: names and numbers on the panels, sentences only in tooltips and information windows. Every button has an icon, its name
  and its key on the status bar (ADR-204).

## Technical design

### Core (engine-free, tested)

- **Army shortcuts as commands**: `ArrangeArmyCommand(Player, Army, Slot, Arrangement, Other?)`, where `Arrangement` is one of
  `SplitOne`, `Spread`, `Singles`, `Gather`, `SendStack`, `SendKind`, `GiveAll` or `Swap`. `Army` names a hero's army or a town's
  garrison or visitor army: one small `ArmyRef`, which also lets the town's `MoveTownStackCommand` and the heroes' `MoveStackCommand`
  share one checker later.
  - The service plans the whole result first, from a pure planner (`ArmyArrangements`) that extends `StackSpread`.
  - It then checks the result: the creatures are the same in total, each hero keeps a stack, and stacks move between heroes only
    while their exchange is open.
  - It applies the result at once and publishes `ArmyChanged` for each army. A refusal changes nothing.
  - `StackSpread` becomes the `Spread` case, and the Alt + click path sends one command instead of several.
- **Artifact shortcuts**: `TransferArtifactsCommand(Player, From, To, Kind)`, where `Kind` is `All`, `Backpack` or `SwapWorn`.
  - It runs only while the exchange is open.
  - The service plans it with ADR-153's rules: worn where the receiver's slot is free and a relic's blocked slots allow, the rest
    carried, the backpack's 50 places checked first. The worn ones are placed most valuable first, an assembled relic whole; carried
    ones stay carried. When the receiver's backpack cannot take its part, the whole transfer is refused.
  - It publishes `ArtifactGiven` per artifact, as one give does now.
  - `UnequipAllCommand(Player, Hero)` covers the hero screen's "take off everything".
- **War machines**: `GiveWarMachinesCommand(Player, From, To)` gives every machine the receiver lacks.
- **Revert** (HXS-5): `HeroExchangeDecision` keeps the two heroes' armies (a garrison hero's is its town's garrison), war machines and
  artifacts, worn and carried, as they were when it opened (`ExchangeSide`). `RevertExchangeCommand` puts both back in one step, publishes
  `ArmyChanged` (or `GarrisonChanged`) for each army that moved, then `ExchangeReverted`, and leaves the exchange open. It is refused
  while nothing has changed (`HasChanged`, which also greys the button). Nothing else can change during the exchange (it is the pending
  decision), so the copy is always valid.
  - **No format bump**: a save is the game's command record, replayed on load (ADR-058), so the meeting rebuilds the copy. A LAN client
    gets it with the decision (ADR-193).
  - Two decisions are equal, and read in the state digest, by the heroes and the town alone, so older records keep their digest.
- **Read-outs**:
  - `HeroStatSources`: each primary stat, morale, luck, movement and scouting as lines (source, amount) that add up to the hero card's
    number:
    - a primary stat: the roster's base, then levels and visits (one "Hero" line for a hero without a roster entry);
    - each worn artifact (an assembled relic with its pieces' effects), each complete set;
    - Leadership for morale, the statuses by what gave them, the Scouting skill;
    - movement: the slowest creature's base, each percent source as the points it adds (the rounding with the last), then the flat ones.

    The army's own morale (mixed factions) is the battle's, not the hero's.
  - `ArtifactWearPreview`: what putting an artifact on would change: the numbers, the artifact it takes off when its slot is full (as
    putting it on does), the sets it completes or breaks, the relics it readies or unreadies, or why it cannot be worn. It has the
    tooltip's line too.
  - `ArtifactOrder`: the backpack's view order (its places) by slot, tier, value or newest, optionally filtered to one doll slot. It
    never changes the backpack, and artifacts equal under the sort keep the backpack's order.
- **Exchange in a town** (HXS-6): `OpenTownExchangeCommand(Player, Town)` opens a `HeroExchangeDecision` for the town's visitor and its
  garrison hero, with the town named on it, so the same screen and shortcuts work there.
  - The garrison is the garrison hero's army (ADR-112): the stacks move with the town's commands (`MoveTownStackCommand`, or
    `ArrangeArmyCommand` on the town's armies), which this exchange lets through; any other question still stops them.
  - Artifacts and machines move with the exchange's commands, which take a garrison hero; the artifact commands take one at any time.
  - Refused without both heroes there, or while a question waits.
- **Dismissing a hero** (HXS-10): `DismissHeroCommand(Player, Hero)`, the rule in [heroes.md](../design/heroes.md#dismissing-a-hero);
  `HeroDismissal.Check` gives the greyed reason and `HeroDismissal.Question` the question.
  - **What is lost**: the hero leaves the map with its army, war machines, spell book and every artifact, worn or carried. Nothing
    drops on the map, and an assembled relic is gone for the rest of the game. A garrison hero leaves the garrison's troops in its
    town *(choice)*: the town keeps its defence, and the place in the garrison or at the entrance is free. The hero stops governing
    (ADR-063), and its id is never given to a later hire.
  - **The tavern**: the hero is not kept as it was, as a hero that retreats is (ADR-081), and it is not offered first. It goes back
    into its faction's tavern pool as the roster defines it: level 1, base stats, starting skills and spells, its specialty. When hired
    again it is a new hire, with the starter stack (ADR-081). This needs no new state, because the pools already skip only the heroes
    on the map and the retired ones (`TavernRules.Taken`). Only a standard roster hero the map does not ban comes back
    (`TavernRules.OffersAgain`); a campaign's own hero, a banned one or one the map made is gone, and the question says so.
  - **Refused**, greyed with the reason, when:
    - it is the player's last hero and the player has no town, so dismissing would lose the game (where elimination is on);
    - the game is a tournament, where a hero is replaced only once fallen (ADR-366);
    - the map's victory or defeat conditions or its events name the hero, or a condition names an artifact it carries *(choice)*;
    - a campaign carried the hero onto this map (ADR-241), the one thing the game knows of what the campaign carries;
    - the hero carries the Grail, so that the map's Grail cannot be lost *(choice)*;
    - a decision is pending, as for every command, or a question or battle of the hero waits in another open turn.
  - It publishes `HeroDismissed`, which the views follow as they follow a hero's defeat (the map, the minimap, the hero list and panel,
    the spell book, the selection). On LAN its owner and whoever saw the hero or its town are told; the client's view drops the hero
    as for a defeat. The computer players do not dismiss heroes for now. LAN games and replays see the command like any other.
- **Artifact rarity** (HXS-13): `ArtifactRarity` is one of `Minor`, `Major`, `Relic` or `SetPiece`, read from the catalogue: a set
  piece first, then an assembled relic or the Grail as `Relic`, then the tier. It is presentation only, with no rule behind it.
  `ArtifactOrder`'s tier sort uses it: relics, set pieces, major, minor, then the most valuable first.
- **Tests**: every arrangement on full, empty and one-stack armies; the keep-one-stack rule; too few free slots; refusals changing
  nothing; artifact transfers with relics, full slots and a full backpack; revert after mixed moves; the read-outs against known
  heroes; a LAN exchange running the new commands (`LanTests`). For dismissing: what is lost, a garrison hero, a governor, the hero
  offered again at level 1 with a starter stack, and each refusal. Each artifact rarity from the built-in catalogue.

### Godot

- **New screens, sections kept** (ADR-223):
  - `HeroScreenPanel` replaces `HeroPanel`, and `ExchangeScreenPanel` replaces `ExchangePanel`;
  - while steps 3 and 4 are built, they sit behind `--hero-screen=new`, as the town screen's shell did (ADR-294);
  - the sections are reused where they fit: stats, skills, army, artifacts, magic.
- **Shared widgets** (`Widgets/`):
  - `ArtifactTile`: the artifact's icon or placeholder in a slot frame, with its rarity's tint, rim and corner mark, a drop-place
    highlight, the hover badge and the compare tooltip. The four rarity colours are `UiTheme` tokens, with high-contrast versions;
  - `PaperDoll`: the silhouette and the twelve placed tiles;
  - `BackpackGrid`: a paged grid with sort and filter;
  - `HeroPortraitCard`: the portrait, the stats, the bars and the icons, sized for either screen;
  - `ArmyActionStrip`: the buttons that act on the group's picked stack.
- **`ArmyBar`**: the new modifiers, the hover badge (when the group has an `Other` army) and the dismiss drop. `ArmyBarGroup` gains
  `Arrange` (the command for an arrangement) and `Dismiss`. The town screen gets all of it for free.
- **Keys**: `HeroScreenKeys` and `ExchangeScreenKeys` as input actions, with each button's hint on the status bar.
- **Feedback**: `SlotFlash` (a short glow on the slots an `ArmyChanged` or `ArtifactGiven` touched) and the move sounds, through the
  existing UI sound hooks.

### Checks

- **Smokes**:
  - `game-hero-screen` opens it, drags an artifact, puts one on by double click, sorts the backpack and uses the action strip;
  - `game-exchange` (on `smoke/exchange.ewmap.json`) runs give army, swap, give all artifacts and revert;
  - `game-hero-armies` and `game-town-armies` stay.
- Each screen is shot at 1920 × 1080, 1280 × 720 and the largest UI scale, mirrored and in high contrast.
- A LAN exchange runs on two processes (see the LAN check notes).

## Art

- **Artifact icons**: drawn from `artifact-icon-prompts.md` (one sheet per slot kind, cut by a script) into `textures/ui/artifacts/`, and shown
  on every tile. An artifact without an icon shows the name's initials on its rarity's tint.
- **Doll silhouette**: one dark, neutral figure behind the slots (HXS-7), with a faint rim light, in the aluminium look (ADR-312): `doll.png`,
  drawn in code where the file is missing.
- **Slot glyphs**: the empty-slot glyphs (head, neck, …) are drawn (`slot_*.png`); an empty war-machine slot shows its machine dimmed.
- **Rarity marks**: four small corner marks, one per rarity (HXS-13). The icons are drawn on a neutral ground, so the tile's tint shows
  around them and one icon works in any rarity.
- **Buttons**: the spine's and the strip's icons on the UI icon sheet (ADR-312). Give right and left (the arrows), revert (undo), filter and
  the backpack's pages use icons the sheet had; swap, split, split one, spread, singles, gather, send, send all, dismiss, dismiss hero,
  sort, take off all, join, take apart and the level-ups' open come from the army and artifact buttons of
  [icon-prompts.md](../content/prompts/icon-prompts.md), each small before its button's text (the spine's swap alone, as its arrows are).
  Give all is drawn too and waits: the spine's give buttons keep the arrows, which show the way.
- **Sounds**: creatures moving, artifacts (metal), machines (wood), refusal.
- **Slot flash**: `SlotFlash`, the short glow on the slots a move changed (see Feedback), comes with the sounds.

## Plan

| Step | What | Needs |
|---|---|---|
| 0 | **Decide**: the owner answers HXS-1 … HXS-12 (done, ADR-407) and may draw mockups from the prompts below | — |
| 1 | **Core**: the arrangements, artifact transfers, machines, revert, dismissing a hero, read-outs, rarity, tests | 0 |
| 2 | **Shared widgets**: `ArmyBar`'s shortcuts and badge, the action strip, the split dialog's quick buttons, `ArtifactTile` with the rarity tints, `PaperDoll`, `BackpackGrid`, `HeroPortraitCard`; the town screen uses the new army row | 1 |
| 3 | **Hero screen** behind `--hero-screen=new`: the layout, tabs, the compare, the filter by slot, dismissing the hero, keys, smoke | 2 |
| 4 | **Exchange screen**: the mirrored panels, the spine, the revert, keys, smoke; then the exchange in a town (HXS-6) | 2 |
| 5 | **Check**: every size, mirroring, high contrast, the controller, a LAN exchange; the flag goes; presentation.md, heroes.md and adventure-map.md updated | 3, 4 |
| 6 | **Art**: the sounds and the slot flash (the button icons, artifact icons, slot glyphs and silhouette are in) | prompts from 0 |

### Step 1: Core

1. `ArmyRef` and `ArmyArrangements` (pure), with tests per arrangement. *Done.*
2. `ArrangeArmyCommand` and its service; `StackSpread` folded in; the computer players and LAN untouched. *Done*: the three army rows'
   Alt + click sends one `ArrangeArmyCommand`; an Alt + click that cannot spread is refused on the status bar.
3. `TransferArtifactsCommand`, `UnequipAllCommand` and `GiveWarMachinesCommand`, with relic, full-slot and full-backpack tests. *Done.*
4. The revert snapshot and `RevertExchangeCommand` (HXS-5), with the format bump if the snapshot is saved. *Done*, with no format bump
   (the record rebuilds the copy).
5. `HeroStatSources`, `ArtifactWearPreview`, `ArtifactOrder` and `ArtifactRarity`, with tests. *Done.*
6. The exchange in a town (HXS-6): the command that opens it, with tests. *Done.*
7. `DismissHeroCommand` and `HeroDismissed` (HXS-10), with tests; the rule goes into heroes.md. *Done.*

### Step 2: Shared widgets

1. `ArmyBar`: the new modifiers, the hover badge, dismiss by drop; `ArmyBarGroup.Arrange` and `Dismiss`; the stacks that stayed are
   read from `ArmyArrangements.Plan` before the command is sent (a LAN client gets no outcome back); tooltips listing the
   gestures. *Done*: `ArmyArrangementPreview` gives the plan with the service's own checks, so a gesture the core would refuse is
   refused on the status line without being sent. With a stack picked, Ctrl + click on another slot moves one creature, as Ctrl + drag
   does. The dismiss drop is the strip's Dismiss button.
2. `ArmyActionStrip`, and the split dialog's quick buttons (1, Half, All but one, Even) and typed number. *Done*: the strip sits beside
   the old hero panel's army and under the exchange panel's columns until steps 3 and 4 replace them. The exchange has no Dismiss: its open
   question refuses it, and a revert would bring the stack back. Every count dialog takes a typed number.
3. `ArtifactTile` with the rarity tints and marks, `PaperDoll`, `BackpackGrid` and `HeroPortraitCard`, with placeholders in place
   of the missing art. Today's text artifact buttons on the hero and exchange panels take the rarity colour at once. *Done*: the marks
   are drawn in code (a dot, a diamond, a star, three leaves), a tile without an icon shows the name's initials, and the icons, the slot
   glyphs and the doll (`doll.png`, drawn in code where missing) are read from `textures/ui/artifacts/`. The widgets are placed by
   steps 3 and 4.
4. The town screen's bottom bar takes the strip; `game-town-armies` is extended. *Done*: the strip replaces the bar's own Split and
   Dismiss under the two rows; the smoke sends, gathers, makes singles, sends a kind and dismisses with Delete.

### Step 3: Hero screen

1. The three columns and the bottom row, the hero strip and the tabs. *Done*: `HeroScreenPanel` with the sections on an `IHeroSectionHost`
   (the old panel shares them). A hero has three war machines (ADR-056), so the bottom row shows three slots, not four. The Biography tab
   hides when the map gives no biography.
2. Drop places marked, double click, the filter by slot, the compare tooltip. *Done*: a click picks an artifact (a white ring) and a click
   on a ringed place moves it; dragging marks the same places. Only the place the core fills is ringed: the slot's first free place, else
   its first, which `EquipArtifactCommand` replaces. A double click moves only the artifact its first click picked, never one that click
   moved there. Escape drops what is picked. Take off all sits under the relics and sets, whose bonus is in the line's tooltip. While a
   question waits (a level-up), nothing can be picked and the status line says why.
3. The stat sources in the tooltips, level-ups waiting, the specialty. *Done*: the level-up question always waits over the map (the core
   asks it whenever none other waits), so Open closes the screen. Scouting shows with the Scouting skill's icon. The title names the
   faction ("Haven"). The specialty, with its skill's, spell's or resource's icon, ends the Skills tab.
4. Dismiss hero: the button, its question and its greyed reasons. *Done*: `HeroDismissSection`, set apart before ×. It asks with
   `HeroDismissal.Question` and sends `DismissHeroCommand`; greyed, its tooltip gives `HeroDismissal.Check`'s reason, read again when a
   question comes or goes, a hero is hired, a town changes hands or an artifact moves. The question has Cancel focused, so Enter alone
   loses nothing (B cancels it on the controller). The hero gone, the screen closes.
   A hero standing on an own town's entrance has the town screen's upgrade badge on each stack the town can upgrade (HXS-11).
5. Keys, focus order, status line; `game-hero-screen`, which also dismisses a hero and sees it offered in the tavern. *Done*: the keys are
   input actions (`HeroScreenKeys`, added by the game app): Escape, H, [ and ], Ctrl + Tab, and B and the shoulder buttons on the
   controller. Delete stays the action strip's. Tab walks the focus through the page in tree order (`FocusOrder`, chained again on each
   focus key, as sections rebuild alone; the hero strip stays out), the arrows to the nearest control that way; a focus outside the screen
   comes to its first control (its last going back), and opening the screen drops a focus left on the map. The keys stay off while a text
   field has the focus or a window covers the screen (Delete too). Enter on a focused artifact puts it on or takes it off. A refusal or
   note shows on the screen's own line and on the status bar (ADR-204), as on the town and exchange screens; clearing the line clears both. The arrows, the close button
   and the tabs name their keys on the status bar. The controller's X (the action menu) and Y (the information window) are left for
   step 5. `game-hero-screen`
   (`--hero-screen=new`, `smoke/hero-screen.ewmap.json`, with the town Brightwall) runs items 1 to 5 and the action strip's One: the hero is the roster's Elodie Marsh,
   whom the tavern offers again once she is dismissed (the scenario's fixed seed puts her first in the week's Haven pool).

### Step 4: Exchange screen

1. The mirrored panels with the specialty and skill icons, movement and mana. *Done*: `ExchangeScreenPanel` (`--hero-screen=new`) with an
   `ExchangeHeroPanel` per hero, built from the hero screen's sections over that hero: the compact portrait card (it has no Open, as the
   exchange is the question that waits), the specialty's icon then the skills as small icons, the army row, the war machines in a column, the
   relics with Take off all, the doll and the backpack on smaller tiles (48). The right-hand panel is mirrored, so the dolls face each other
   by the spine. The army's action strip and the status line sit in the title row, so the page fits 1600 × 900 without scrolling.
2. The spine with its buttons, keys and greyed reasons; the hover badges. *Done*: the spine has four bands, Everything, Army, Machines and
   Artifacts. Each button sends one command: `ArrangeArmyCommand` GiveAll or Swap, `GiveWarMachinesCommand`, or `TransferArtifactsCommand`
   All or SwapWorn. Everything sends each part the rules would take. A button the rules would refuse is greyed with their reason:
   `ArmyArrangementPreview`, or `ExchangeTransferPreview` in the core, whose checks the two services now refuse with. Its name, key and
   reason show on the status bar. The keys are input actions (`ExchangeScreenKeys`, added by the game app): Escape, Space, Ctrl + Space,
   and → / ← with Alt, Shift or Ctrl; on the controller, B and the shoulder buttons (give everything). The screen takes the spine's keys
   before the GUI, so Space is the swap and Enter presses the focused button; they stay off while a question is open, a text field has
   the focus or the game menu covers the screen (the hero screen's too). Machines have no key, as the plan's table has none. The
   hover badges: on each artifact (worn where the other hero's slot is free, else carried; Shift: carried) and on each machine the other hero
   lacks; the stacks' badges are the army row's. One artifact is picked at a time over both heroes, and the other hero's doll and backpack
   take it by click or drag. Give everything sends each part the rules take and says what stayed: the stacks without room and each part
   left out with its reason. The give buttons show the sheet's arrows; the swaps keep the ⇄ glyph until the sheet has a swap icon. Delete
   on a picked stack says the open exchange refuses dismissing. `game-exchange` (on `smoke/exchange.ewmap.json`) hovers a stack's and an
   artifact's badge, then runs Alt + →, Space, a refused Alt + ←, the spine's give-every-artifact button, Ctrl + Space, a drag across,
   Shift + ←, Ctrl + → and Escape; the badges' clicks, Shift + badge and Alt + drag are left to step 5's checks.
3. Revert; `game-exchange`. *Done*: Revert in the title row, before the close button, and Ctrl + Z send `RevertExchangeCommand`; the button
   is greyed with the service's reason while nothing has changed (`HasChanged`), and the revert shows both panels anew. `game-exchange`
   reverts its moves with Ctrl + Z, then clicks the greyed button.
4. The town's "Exchange" button between the garrison hero and the visitor (HXS-6). *Done*: Exchange on the town screen's bottom bar, under
   Swap, and X send `OpenTownExchangeCommand`; the button is greyed with `TownRules.CheckExchange`'s reason. The exchange screen opens over
   the town screen with the visitor on the left and the garrison hero, whose army is the garrison, on the right, and the town screen shows
   again once it ends. `game-town-exchange` (on `smoke/town-exchange.ewmap.json`) puts Orrin into Castlebridge's garrison, walks Valeska in
   and opens the exchange with X: her army and axe go across, Ctrl + Z reverts both, Ctrl + ← gives her the garrison and Orrin's artifacts,
   and Escape goes back to the town.

### Step 5: Check

1. Every size, mirroring and high contrast. *Done* (ADR-460), but for high contrast: both pages scroll only when the window is too small,
   and under 1,600 px of width the hero screen takes 56 px tiles, an 8 × 2 backpack and narrower side columns. The map's mirror runs the
   hero screen's columns and bottom row the other way; the exchange keeps the mover on the left. The `*-screen-*` scenarios shoot both
   screens at 1280 × 720 and 1920 × 1080 at 100 % and at 1920 × 1080 and 2560 × 1440 at 200 %, each mirrored. The game has no
   high-contrast switch yet (only the map editor's preferences turn it on), so that shot waits for one.
2. The controller. *Done*: Y opens and closes the focused control's information window; X (and the Menu key) lists the focused stack's
   or artifact's actions, refused ones greyed with the reason; a focused slot or tile shows a bright rim. `game-hero-screen-controller`.
   The LAN chat hides under the town, hero and exchange screens.
3. A LAN exchange. The core's `LanGameTests` run the new exchange commands and the revert from a client; the two-process run in Godot is
   still to do.
4. The flag goes. *Done*: `HeroPanel`, `ExchangePanel`, the sections only they used and `--hero-screen` are gone; the smokes that used the
   old screens run on the new ones.
5. presentation.md, heroes.md and adventure-map.md. *Done*.
6. The owner's notes on the new screen (ADR-461). *Done*: four misc slots, in a column left of the doll; the war machines in colour in a
   column right of it (no machines section); the army and the backpack each half the bottom row, the army without the hero's frame and
   its portraits filling the slots; no status line under the strip; the stats as icons over their values, morale, luck and scouting as
   a second row; the bars' icons with "current/total" inside; the preferred creature and the specialty on the portrait card.
7. The owner's rework and second round (ADR-462, ADR-463). *Done*: the owner moved the skills onto the portrait card, the spell book into a
   window (no tabs; the biography is in the hero's detailed information), the backpack beside the doll with a scroll, the heroes into a
   column on the right and the army under the doll; then 72 px artifacts, the close button on the resources' bar, panel padding of 16 / 12
   px, whole skill groups with the unlearned skills half visible, the backpack's scroll bar only when needed, and the army's formation.

## Decisions

The owner answered on 2026-11-28 (ADR-407): the recommendation everywhere except HXS-10, and one addition, HXS-13.

| Question | Decision |
|---|---|
| **HXS-1**: the hero screen's layout | One page in three columns. Only the skills panel has tabs (skills, spells, biography); the page never moves, as in HoMM3 |
| **HXS-2**: double click on a stack | Opens the information window everywhere, as now. Sending a stack across is the hover badge |
| **HXS-3**: what "give the whole army" leaves | One creature of the weakest stack (the lowest tier, then the fewest), the least the keep-one-stack rule allows |
| **HXS-4**: "give all artifacts" | Worn where the receiver's slot is free, the rest carried. Shift + badge sends one artifact to the backpack only |
| **HXS-5**: revert on the exchange screen | Yes: back to how both heroes were when it opened. The exchange keeps the copy, which the replayed record rebuilds |
| **HXS-6**: an exchange in a town | Yes: an "Exchange" button on the town screen's bottom bar, for the garrison hero and the visitor |
| **HXS-7**: the paper doll | One neutral silhouette for every hero, which can grow into one per class later |
| **HXS-8**: the mouse modifiers | As proposed: Alt + click spreads; Ctrl + click splits off one; Ctrl + Alt + click makes singles; Shift + Alt + click gathers; Alt + drag sends every stack of a kind. Each is also a button |
| **HXS-9**: the backpack's order | The sort is a view, remembered per screen. The backpack's own order never changes |
| **HXS-10**: dismissing a hero | **Yes**, from the hero screen, after a question. The army, war machines and artifacts are lost. The hero returns to the tavern reset to the roster's base: level 1, base stats, starting skills and spells. The rules are under the technical design |
| **HXS-11**: upgrading stacks on the hero screen | Yes, with the army row's arrow badge, when the hero stands in an own town that can upgrade them |
| **HXS-12**: the hero in 3D | Not now; the portrait card leaves room for it once hero models exist |
| **HXS-13** (the owner's addition): artifact rarity | Every artifact tile is tinted by its rarity, as in Diablo II: minor blue, major yellow, relic orange, a set's piece green |

## Mockup prompts

For step 0 (optional now that the questions are answered), one prompt per screen. Each keeps the game's look: near-black faces,
thin lit grey rims and aluminium icons (ADR-310 … ADR-312).

**Hero screen.** "A 1920 × 1080 hero screen for a dark-fantasy turn-based strategy game, in a UI of near-black bevelled panels with
thin, unevenly lit grey metal rims and light-grey aluminium icons; only faction crests carry colour. Layout: a title row with arrows,
a crest, 'Orrin, Knight of Haven — level 12', a strip of five small hero portraits and a small dismiss-hero button; left a large painted portrait card with Attack,
Defense, Spell Power and Knowledge as icons and numbers, thin bars for experience (gold), mana (blue) and movement (green), and morale
and luck icons; centre a dark silhouette of a standing figure with twelve square artifact slots placed on the body (head, neck, cloak,
body, weapon, shield, two rings, boots, three misc), some holding ornate artifact icons on tiles washed in a rarity colour (blue,
yellow, orange or green, as in classic action RPGs); right a skills panel grouped by school with
icons and level pips, and tabs 'Skills / Spells / Biography'; bottom an army row of seven creature portraits with counts and a small
strip of buttons (split, spread, singles, gather, dismiss), four war-machine slots, and a 10 × 2 backpack grid with sort and filter
controls. Clean, readable, AAA strategy-game polish, no text other than the labels named."

**Exchange screen.** "A 1920 × 1080 hero exchange screen for the same game and UI style. Two mirrored hero panels, left and right, each
with a portrait, four stats, movement and mana, skill icons, a specialty icon, an army row of seven creature portraits with counts,
four war-machine slots, a paper-doll silhouette with twelve artifact slots, and a 10 × 2 backpack grid. Between them a narrow vertical
spine of icon buttons in three bands (army: give right, swap, give left; machines: give right, give left; artifacts: give right, swap,
give left). One creature slot is hovered and shows a small arrow badge pointing to the other hero; the right doll's matching slots
glow as an artifact is dragged. A 'Revert' button and a close button top right."
