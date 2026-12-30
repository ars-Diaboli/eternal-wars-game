# Adventure map

> Part of the [game design](overview.md). Everything here is built unless tagged *(planned)*; numbers are drafts. Open items ❓:
> [open-questions.md](../../memory-bank/open-questions.md).

## Size and levels
- Square presets **48, 72, 96, 128, 160, 192, 256** (max), each with an optional underground level; **up to 8 players** (ADR-020).
- Square grid, surface + underground, connected by subterranean gates.

## Movement
HoMM3 rules. No sea travel: water and rock are impassable on foot (ADR-051).
- A step costs the terrain of the tile being **left**; 8-way, diagonals ×1.41.
- **Terrain costs** (ADR-045, `TerrainCatalog`): **100 for an all-native army**, else the terrain's cost. No terrain is free for everyone.

  | Terrain | Non-native cost | Native towns |
  |---|---|---|
  | Grass | 125 | Haven, Sylvan |
  | Highlands | 125 | Haven, Conflux |
  | Forest floor | 125 | Sylvan |
  | Cursed lands | 125 | Necropolis |
  | Subterranean | 125 | Dungeon |
  | Sand (desert), beach | 125 | – |
  | Dirt | 150 | – |
  | Rough, wasteland | 150 | Stronghold |
  | Lava | 150 | Inferno |
  | Rocky ground | 150 | Dragon Utopia |
  | Tundra, stone circles, coal mine | 150 | – |
  | Ice | 175 | Academy |
  | Shallow water | 175 | Bestiary |
  | Snow | 200 | Academy |
  | Swamp | 200 | Bestiary |
  | Water (deep), rock (cliffs) | impassable | – |

  - **Native = the whole army**: the penalty is waived only if every creature belongs to one of the terrain's native towns; neutrals are
    non-native (`MovementRules.ArmyTown`).
  - **Pathfinding** skill cuts the non-native penalty by 25 / 50 / 75 / 100 % (swamp 200 → 175 / 150 / 125 / 100); artifacts reduce it or
    make terrains native (ADR-061). Applied in `MovementRules.StepCost`, shared by routes and steps.
- **Roads** (ADR-024, ADR-032): a layer over terrain, painted in the editor or laid by the [generator](random-maps.md#pipeline). **Dirt 50,
  gravel 65, cobblestone 75**; replaces the terrain cost and ignores native penalties, only for a step **from a road tile to a road tile**.
- **Last step**: a walking hero with any movement points left may make one more step, whatever it costs, and ends with 0.
- **Stop moving** (ADR-770) with a left or right click anywhere on the map or press Escape. The hero
  finishes the current walking step and keeps unused movement. The input only stops travel.
- **Resume travel** (ADR-771) with Space, Move or another click on the original destination.
  Each hero keeps a destination across interruptions, hero and town switches, turns and save/load (ADR-772).
  Loading restores the selected hero if they had a plan. Movement waits for the player's input.
  The preview updates from the hero's current position. If the destination becomes unreachable, a blocked
  marker replaces the route until a path is available. Right-click while stationary to cancel the plan.
- **Fly** (ADR-767, ADR-768, ADR-769) applies to ordinary routes and directional movement until the end of the day. Each tile costs
  100 movement points (141 diagonally), with road discounts and no terrain or river penalty. The hero must pay
  the full cost to land. A route may cross explored water and blocked scenery, but never impassable rock.
  The hero stays airborne throughout the move and scouts along the route. Passing over clear ground, a pickup
  or a guard zone does not trigger a visit or a fight. To collect a pickup, land on a neighbouring tile
  and pay for the interaction from there. A direction key over an obstacle continues straight to
  the first landing. Land on a walk-on gate or beside an adjacent one-way entrance to use it.
  On a manual stop or sighting an enemy under refog, the hero lands on the current tile if possible, otherwise on
  the first passable tile ahead on the route. If only the destination allows landing, the move finishes normally.
  A guard covering the landing tile intercepts the hero there.
  Tomorrow's route uses walking rules.
- **Daily movement points** = base from the **slowest creature's map speed** (`MapSpeed`, HoMM3 scale, separate from battlefield Speed,
  ADR-037): ≤3: 1500, 4: 1560, 5: 1630, 6: 1700, 7: 1760, 8: 1830, 9: 1900, 10: 1960, ≥11: 2000; × (100 % + skill bonus, e.g. Logistics) +
  flat artifact bonus. Recomputed at the owner's turn start; 1500 without an army.

## Pathfinding
Routes take the cheapest explored path around visible heroes and blocked object cells. Most entrances end the route.
Gates continue on the other side. Mine and deposit visits stop beside the site. Only older walk-on mines
allow travel across the entrance (ADR-803). Every step carries a day index for day markers. Heroes the player can't see don't affect the plan; movement
stops when it bumps into one.

A route is planned over the objects **as the player remembers them** (ADR-542): what changed out of sight does not show in it. A monster
beaten unseen still guards its tiles and a pile taken still ends the route there; a monster or anything else that appeared unseen is not there;
a garrison flies the flag it was seen with (an own or allied one is a pass); a border guard that left unseen still bars a player without its
key. The player's own routes, the cursor and the computer players' routes all plan so. The
computer's guess of where an enemy hero can go uses the map as it is.

Quest sites keep their last observed stage until seen or revealed again (ADR-686). A remembered Quest Guard still blocks
the way. A route can cross a Quest Gate if its last observed requirement is active and the hero now meets it. The preview
can use the hero, the player's resources and holdings, player and team details, the date and difficulty. If any part
depends on a map variable, a particular town's owner or a defeat record, plan up to the gate. Trying to enter checks the
actual requirement. The computer also skips prospective quest rewards that depend on those hidden inputs
or call another event whose availability can change out of sight.

The computer players also choose their targets from what they remember (ADR-549): an object never seen is no target, nor one seen gone.
The monsters a computer player weighs around a target are the ones it remembers there. Each counts as it is when in sight, and with the
count it was last seen with when out of sight. So a monster beaten or weakened unseen still guards at its old strength, and one that
appeared unseen or stands on unexplored ground guards nothing. What a target holds (a pile's amount, a dwelling's creatures) and whose flag
it flies are read as they are: a player knows what it holds and what it lost.

The hero walks the map as it is. Sight runs ahead of it, so most changes are seen before they are met; when what the player remembers changes
on the way and the rest of the route no longer holds, the hero stops ("The way changed"), and a new route plans with what it now knows. What is
still met unseen is the rule's: a cell blocked in truth stops the hero before it with its movement kept; a tile guarded in truth starts the
encounter; an entrance the route walked over (a garrison that changed flags) is visited and the walk stops there. That happens beside a gate's
exit or past a level's stairs, which need not have been in sight when the route was planned.

A player's hero walks one tile at a time (ADR-761). Each stride spends movement and reveals ground. A
[map click](presentation/controls-and-navigation.md#moving-a-hero) stops the hero on the way. What it has walked stays walked.

## Map objects
Each interactable footprint has one interaction cell (ADR-802). **V** is a walk-on entrance.
**A** blocks movement and allows interaction from any of its eight neighbours. A hero can target
it, but cannot stand on it, walk through it or land on it. The editor’s passability overlay shows
walk-on entrances in white and adjacent interactions in blue. The object decides whether it stays
or disappears after a visit.

**Pickups** (ADR-801) use **A** for resource piles, treasure chests, loose artifacts, campfires, supply crates,
travelers’ wagons and mage’s chests. Target the pickup itself. The hero stops on the last neighbouring
tile, including diagonals, and pays the normal cost of the final step to interact. The usual last-step
rule applies. No ground is revealed by the interaction. A chest choice costs nothing extra. A full
backpack leaves a loose artifact in place. Entering the cleared tile later costs a separate step.
The [guard rules](#neutral-monsters) still apply. Pandora’s Box, border and quest guards, prisons
and most service and resource sites also have adjacent entrances. Their own conditions, battles and
rewards still apply. A one-way portal takes its visitor directly to the exit.

An adjacent service requires a paid visit. Standing beside a shop does not open it. For each player
the latest visitor at that site uses its services until moving, making another adjacent visit or
being replaced by another of that player's heroes. An interaction that removes an object clears its cells.

- **Town**: 7×7 with the corners free, entrance bottom-middle (`.BBBBB.`, five rows `BBBBBBB`, `.BBVBB.`; ADR-046, ADR-050). Entering an
  enemy or neutral town fights its garrison, if any, and captures it; an own hero on the entrance is the town's visiting hero.
- **Marketplace**: opens the trading screen for the hero's owner at a fixed rate ([rates](towns-and-economy.md#marketplace)); not flaggable,
  any number of visits.
- **Mines and deposits** use a 3×2 yard (`BBB`, `BAB`). Visit the front centre to flag a working
  mine or buy a deposit. Any defenders fight before the first flagging. The approach outside the
  yard can hold an independent guard. A deposit or abandoned mine retains its cells on conversion.
- **Border and quest gates** span three cells with a walk-on passage between the two posts.
  The editor can turn them across either axis. Asymmetric sites can be mirrored left to right.
  The [site planner](../technical/asset-pipeline.md#site-footprint-planner) shows every current layout.

<a id="planned-objects-adr-068"></a><a id="second-object-catalogue-adr-069"></a><a id="third-object-catalogue-adr-077"></a>
## Shared object rules
Objects from the owner's lists ADR-068, ADR-069 (built ADR-082, ADR-120) and ADR-077 (built ADR-079, ADR-080, ADR-084); questions `MAP-n`.
The generator places them as treasure by value ([random-maps.md](random-maps.md#pipeline)).

- **Artifact tiers** progress from **Treasure** through **Minor** and **Major** to **Relic** (ADR-596).
  Assembled relics enter play through their pieces (ADR-121).
  Relics are drawn from a pool without repeats, refilled when empty, so a hero may hold two copies.
- **Visit scopes** (data of the object definition, state in the map format): *weekly* (a per-object counter reset on Monday: one reward a
  week unless someone took it; an emptied object says so), *once per hero* (visited-by set), *first visitor* (spent after one visit),
  *vanishing* (removed after the visit).
- **Temporary effects** are hero statuses (setting one is a published event) that belong to the visiting hero only. "Until the end of the
  day" ends at the owner's next turn start, "the rest of the week" when the next week starts, "the next battle" when that battle ends,
  whatever the outcome or enemy (hero, neutrals, garrison, bank, mine guard). A second status of the same kind from the same object
  replaces the first; different objects add up; battles cap morale and luck at ±5 (ADR-053, MAP-10). Each hero takes a buff once a day
  (Stables once a week), so walking off and on gives nothing.
- **Random rewards** draw from `GameState.Random` at the visit; a map author may fix the outcome.
- "Random resource" never means gold ([resource groups](towns-and-economy.md#resources)).

## Neutral monsters
ADR-040. A creature stack on a tile; stepping onto it attacks it, and it guards the 8 tiles around it. **Guard mode** per stack (ADR-065,
editor inspector or generator):
- **Classic** (HoMM3, default; passage guards): entering a guarded tile starts the encounter, but pickups on guarded tiles can be grabbed
  from outside ("stealing").
- **Area** (treasure guards): touching anything inside the 3×3, pickups included, starts the fight.
- A pickup next to several stacks can be stolen only if all are Classic; otherwise the first Area stack defends it. Anything else in a
  guarded tile is defended by the first guard (lowest id). Mine guards have no mode: they defend only their mine.
- **Dispositions** (HoMM3 names, deterministic): Compliant, Friendly, Aggressive, Hostile, Savage decide whether the stack offers to
  **join** (free, needs room) or **flees** from a much stronger army (≥ 3×), else fights. The player accepts or fights. Unset counts are
  rolled by tier at game start.
- A stack (or a mine's or dwelling's guard) that wins keeps the creatures of its own that lived; one that wins with none of its own left
  (only summoned ones, such as a Breeder's imps, stood) leaves the map, and a mine or dwelling is then unguarded (ADR-422). A stack that
  leaves so counts as beaten by the player whose hero fought it, for the map events and quests that wait on it.

## Meeting heroes
Moving onto another hero's tile is an interaction, so routes may **end** there (never pass through):
- **Own**: the **exchange screen** (the mover stays on its adjacent tile; ADR-153; its look:
  [presentation.md](presentation.md#hero-screen)) shows both heroes side by side: stacks (`MoveStackCommand`: split, merge, swap; a hero
  keeps one stack), artifacts and [war machines](combat.md#war-machines). An artifact is clicked, then where it goes: a slot of the other
  hero's paper doll puts it on (the one worn there goes to that hero's backpack), its backpack carries it; the own paper doll or backpack
  puts it on or takes it off. An artifact can also be dragged there and let go (ADR-162). Relics can be assembled there too. With a hero
  selected, a click on another own hero it can reach shows the route, and the second click walks there and meets it (ADR-465). In one move
  (ADR-407): give the whole army (one creature of the weakest stack stays), swap the armies, give the war machines, give every artifact
  (worn where the other hero's slot is free, else carried) or swap the worn ones, or everything at once. **Revert** puts both heroes back
  as they were when the screen opened. In a town the visitor and the garrison hero meet on the same screen (HXS-6).
- **Enemy**: a battle; the loser (or a hero that retreats) leaves the map.
- **Allied** ([teams](victory-and-modes.md#game-options)): no interaction, the tile is blocked (ADR-027).
- Under refog a moving hero **stops** when an enemy hero comes into sight; bumping into an unseen one starts a battle (**ambush**, no
  bonus; ADR-031, ADR-038).

## Gates and teleporters
Every link is fixed in the map; no random-exit portals (ADR-026). "Portal" and "monolith" are the same thing (MAP-18).

| Kind | Behaviour |
|---|---|
| **Two-way gate / Portal** | A linked pair, **exactly two ends** (no groups); visiting either end moves the hero to the other. Subterranean gates connect levels |
| **One-way gate / One-Way Portal** | An entrance linked to one exit; several entrances may share an exit. The exit is a landing spot only: visiting does nothing, routes may walk over it |

Routes go through both (one-way only forwards); a hero on the exit blocks the teleport. The editor links them; the validator flags unlinked
gates and unused exits. Templates may link zones with portals.

<a id="fog-of-war-implemented-adr-017-adr-031"></a>
## Fog of war
ADR-017, ADR-031. Two modes, chosen at game creation (`GameOptions.FogMode`):
1. **Permanent reveal** (HoMM3): once explored, terrain, objects and units stay visible.
2. **Refog**: terrain and objects stay revealed (out of sight, in their **last known state**, `ObjectMemory`: the flag, a monster's
   figure and caption, a town's name, a dwelling's creature as they were seen, ADR-541; a monster beaten out of sight still stands
   there until its place is seen again, and the player's routes plan with it, ADR-542; a monster's caption names its creature, never its
   count, which only the editor shows); other
   players' heroes show only on tiles **in sight**: within an observer's radius, dropping out when blocked or beyond radius + **refog margin**
   (default 2; set only by the tools, ADR-225). **What a reveal shows, the player has seen at that moment**: an Observatory, a Magi
   window's eye, the Crypt, a Cartographer, View Terrain or a map event's reveal explores its area without putting it in sight, and every
   object with a cell there is remembered as it then is (one gone from there is forgotten), so the map draws it and routes plan with it;
   what changes there afterwards stays unseen until the place is in sight or shown again.
   The status bar and the information window show the day the player last saw a remembered object (ADR-636, ADR-755).
   Losing sight of its last visible cell or seeing it through another reveal dates the memory, even if the object was unchanged.

Impassable rock blocks local reveals and live sight, including Scouting detail and the refog margin (ADR-765).
Trace from the observer or reveal centre to the target tile centre. A rock tile is visible itself but hides
tiles beyond it. Touching only its corner leaves sight clear. Another observer with a clear line can still
see the target. Water, rocky ground and scenery do not block sight. Cartographer maps cover the whole level.

Observers: heroes radius 5; owned towns radius 10 from the town's centre cell (7 past its walls, ADR-141), an Academy with the Observatory
24 (ADR-143); owned mines, providers, map dwellings and garrisons radius 2 from their entrance. Scouting adds 2 / 4 / 6 to a hero's radius,
revealed at once when learned. An object that changes hands reveals the ground it watches to its new owner at once; under refog the old
owner's sight there ends. Whoever loses a garrison still sees its new flag, so its routes no longer count on the pass (ADR-520).

**What a player is shown of armies it does not own** (ADR-125, ADR-142; `AdventureIntel.ScoutHero` / `ScoutMonster` / `ScoutStacks` /
`ScoutTown`): every count as an **amount word with its range**: a few (1–4), several (5–9), a pack (10–19), lots (20–49), a horde
(50–99), a throng (100–249), a swarm (250–499), zounds (500–999), a legion (1000+). The best Scouting among the player's heroes whose
sight circle reaches the army shows more:

| Scouting | Shows |
|---|---|
| Basic | exact counts of neutral stacks and guards; an enemy hero's level and primary stats |
| Advanced | exact counts of other players' heroes, town garrisons and map garrisons; a hero's artifacts and war machines |
| Expert | a hero's skills and known spells; the creatures waiting in a town's dwellings |

Veil I hides a hero's counts from Scouting below Expert, Veil II its artifacts from everyone. A town's buildings are not shown (Eavesdrop
shows them). The information spells (Distant Vision, Ledger of Ages, Eavesdrop, Detect Magic, Grave Whisper) keep their exact counts.
Right-clicking another player's hero, a neutral stack or a town opens its information window with what Scouting shows (ADR-154). The adventure AI plans with the same view, taking each hidden count for the middle of its range (a legion as 1000).

## Mines and resource providers
| Object | Effect |
|---|---|
| Gold Mine, Sawmill, Ore Mine, Alchemist's Lab, Crystal Pond, Sulfur Dune | Flagged; daily **+1000 gold, +2 lumber, +2 ore, +1 mercury, +1 crystal, +1 sulfur**; optional guard of any kind |
| Abandoned mines | Separate objects (MAP-2), guarded by Troglodytes, **150–295** at the gold mine, **100–245** elsewhere, rolled at game start (a map's guard is kept). Beaten, it becomes the normal mine flagged for the winner. Gold and ore fight on **subterranean** ground (Troglodytes native, [combat.md](combat.md#damage)), the others on their own terrain |
| Deposits | A visiting hero pays and the deposit becomes its mine, flagged for the player (asked first; any hero; may have a normal guard; MAP-21). Gold Vein → Gold Mine **5000 gold + 10 ore**; Wood Pile → Sawmill **2000 + 5 ore**; Ore Deposit → Ore Mine **2000 + 5 lumber**; Crystal Vein → Crystal Pond, Cinnabar Deposit → Alchemist's Lab, Sulfur Vent → Sulfur Dune **3000 + 5 ore** |
| Water Wheel | A week: **500 gold** in the game's first week, **1000** after |
| Warehouse of Wood / Ore | A week: **8** lumber / ore **or 500 gold**, at random each week (ADR-079) |
| Warehouse of Sulfur / Mercury / Crystal | A week: **5** of it **or 500 gold**, at random |
| Warehouse of Gold | A week: **2000 gold** |
| Windmill | A week: **3–6** of one random non-gold resource |
| Mystical Garden | A week: **500 gold or 5 of one random magic resource**, even odds (MAP-3) |

**Providers** (ADR-079, TOWN-9) are flagged like mines. While flagged, a week's output is added to the provider's store every week start (and
at game start when owned from the start); it piles up. The first flagging of a neutral provider brings one week at once; capturing an enemy's
takes its store. An own hero's visit takes the whole store, or a caravan fetches it ([towns-and-economy.md](towns-and-economy.md#map-dwellings-and-caravans)).
A defeated player's providers turn neutral and keep their store.

## Treasure and one-time loot
| Object | Effect |
|---|---|
| Resource Pile | An amount the map leaves open is rolled at game start: **5–10** lumber / ore, **3–7** magic, **500–1000** gold in hundreds; vanishes |
| Treasure Chest | Player chooses gold or XP: 30 % 1000 / 500 XP; 30 % 1500 / 1000; 25 % 2000 / 1500; 10 % 2500 / 2000; **5 % a Minor artifact** (taken at once); vanishes. Map authors and the generator may fix gold and XP; a fixed chest never holds an artifact |
| Artifact | Picked up into a slot or the backpack (ADR-061) |
| Campfire | 400 / 500 / 600 gold and **4–6** of one random non-gold resource; vanishes |
| Supply Crates | Two different random non-gold resources, **4–6** of each; vanishes |
| Traveler's Wagon | First visitor: 10 % nothing, 30 % Minor artifact, 60 % 2–5 of one random non-gold resource; vanishes |
| Mage's Chest | 5 % nothing, 5 % Major, 60 % Minor, 30 % Minor and 500–1000 gold; vanishes (MAP-15) |
| Corpse | First visitor: 80 % nothing, 20 % Minor; stays |
| Warrior's Tomb | First visitor: 80 % Minor, 15 % Major, 5 % Relic, and **−3 morale for the next battle**; later visitors only the −3 |
| Lean To | First visitor: 1–6 of one random non-gold resource; stays |
| Prison | A hero joins the visitor's player; vanishes. Level **30 % 1, 30 % 5, 20 % 10, 15 % 20, 5 % 30**, or set by the author; above level 1 the game picks its level-ups. On a generated map its **faction is random** and the hero is never a chosen starting hero or one already on the map. At the hero limit the visit fails with a message and the prison stays |

## Creature dwellings
A map dwelling is one creature line with its own growth (ADR-054; recruiting and caravans: [towns-and-economy.md](towns-and-economy.md#map-dwellings-and-caravans)).
- All cells block travel. Heroes pay the approach cost and visit the marked gate from a neighbouring cell
  to fight, flag or recruit (ADR-863). Simply standing beside the gate does not grant recruitment.
  Tiers 1–2 use `BB/BA` (2 × 2) and tiers 3–5 use `BBB/BAB` (3 × 2).
  In both layouts the gate `A` is one tile right and one tile down from the top left.
- A neutral dwelling of **tier 3 / 4 / 5** is guarded by **9 / 6 / 3** base creatures of its line, set at game start; tiers 1–2 and owned
  dwellings are unguarded. The guard always fights; beating it flags the dwelling (ADR-068).
- **Base creatures only** (ADR-073): the editor refuses an upgrade, the validator reports one, and loading turns it into the line's base.

## Creature banks
- Entering fights the guard, which **always fights**; a hero without an army cannot enter. Default width, no Tactics choice or deployment.
  Each creature kind is split into a few stacks (at most seven).
- Reward only on victory; the bank is then **plundered** and **refills 4 weeks later**, guard re-rolled, whole reward back (MAP-7, MAP-14).
  Retreat or defeat leaves the guard **intact**.
- Guard row rolled at game start (30 / 30 / 30 / 10 %), **hidden**, not fixable by the author. Guards are **2–3 types of one faction**
  (neutrals count as one), rewards about 25–60 % of the guard's gold worth (ADR-112, MAP-22; `CreatureBank.cs`). "N each" = N of every named
  resource; "a fifth" = half the time a fifth of the first type is upgraded.

| Bank | Guard rows (30 / 30 / 30 / 10 %) and reward |
|---|---|
| Churchyard | Skeletons + Ghouls: 40 / 30, 3000 gold, Minor · 60 / 40, 4500, Minor · 80 / 50, 6000, Minor · 100 / 70, 8000, Major. A later visit to the plundered bank: **−1 morale for the next battle** (only bank with a penalty) |
| Mansion | Vampires + Vampire Lords: 25 / 15, 8000 gold, 2 each mercury / sulfur / crystal, Major · 35 / 25, 12000, 3 each, Major · 45 / 35, 16000, 4 each, Major · 60 / 50, 22000, 5 each, Major |
| Crypt (`bank.crypt`; old maps' `bank.ruins`) | Skeletons + Wights + Liches: 30 / 12 / 1, 2000 gold · 40 / 20 / 2, 3500 · 50 / 24 / 3, 5000 · 60 / 36 / 4, 7000. Also **removes the fog within 12 tiles**, on every visit |
| Dwarven Treasury | the Academy's Dwarves + neutral Thanes: 120 / 5, 3000 gold, 2 crystal · 180 / 8, 4500, 4 · 240 / 12, 6000, 6 · 330 / 18, 8500, 10. A fifth Dwarf Defenders |
| Imp Cache | Imps + Horned Demons: 80 / 20, 1500 gold, 2 mercury · 120 / 30, 2000, 4 · 160 / 40, 3000, 6 · 240 / 60, 4000, 8. A fifth Familiars |
| Medusa Stores | Medusas + Minotaurs: 12 / 5, 2000 gold, 4 sulfur · 20 / 8, 3000, 6 · 28 / 12, 4000, 8 · 38 / 16, 5000, 10. A fifth Putrid Medusas |
| Naga Bank | Nagas + Gargoyles: 4 / 15, 3500 gold · 8 / 20, 6500 · 12 / 30, 10000 · 16 / 40, 13000. A fifth Naga Queens |
| Ruins (`bank.orc-ruins`) | Orcs + Goblins + Ogres: 15 / 20 / 0, 20 / 30 / 2, 30 / 40 / 3, 40 / 50 / 5; 2000–6000 gold |
| Lair | Spectators + Troglodytes: 3 / 20 … 10 / 40; 2000–6000 gold and a Minor (top row Major). A fifth Beholders |
| Keep | Pikemen + Archers + Griffins: 20 / 10 / 0 … 60 / 30 / 5; 1500–5000 gold and a Minor (top row Major) |
| Hideout | Bandits + Trolls: 12 / 2 … 40 / 6; 1500–5000 gold |
| Forest Glen | Wolves + Mammoths: 25 / 1 … 80 / 3; 1500–4500 gold and 5–20 lumber. A fifth Dire Wolves |
| Dragon City | Black / Red / Green Dragons: 2 / 0 / 2, 3 / 2 / 0, 4 / 2 / 2, 5 / 3 / 3; 10000–30000 gold, a Relic and 1 / 1 / 2 / 3 Major artifacts. By far the strongest |

## Permanent hero power-ups
Once per hero. A paid power-up offers only prices the player can pay and may be left unpaid; a visit that trains nothing does not count.

| Object | Effect |
|---|---|
| Learning Stone | **+1000 experience** |
| Gazebo | Pay **1500 gold** for **2500 experience** |
| Library of Enlightenment | **+2** to all four primary skills, hero **level 10+** (lower: a message) |
| Tree of Knowledge | Once per hero per tree: experience to the next level for **2500 gold or 5 crystal + 5 mercury + 5 sulfur**, player's choice (MAP-9) |
| Arena | **+2 Attack or +2 Defense**, player's choice |
| Colosseum of the Magi | **+2 Spell Power or +2 Knowledge**, player's choice |
| Dream Teacher | 500 experience, +500 for every other Dream Teacher the hero has visited on this map |
| Training Grounds / Marletto Tower / Star Axis / Garden of Revelation | +1 Attack / Defense / Spell Power / Knowledge |

## Temporary buffs
Rules: [shared object rules](#shared-object-rules).

| Object | Effect |
|---|---|
| Faerie Ring, Clover Field | +1 luck, next battle |
| Rainbow | +2 luck, next battle |
| Fountain of Youth | +400 movement today, +1 morale next battle |
| Mineral Spring | +600 movement today, +1 luck next battle |
| Rally Flag | +400 movement today, +1 luck and +1 morale next battle |
| Temple | +2 morale next battle, **+3 on day 7** of the week (calendar day, MAP-10) |
| Stables | +400 movement at once and a day for the rest of the week (once a week per hero); upgrades Lancers to Champions free on every visit |

## Utilities and travel
| Object | Effect |
|---|---|
| Sign | Shows the author's message |
| Observatory | Reveals the terrain within **20 tiles**, every visit |
| Hill Fort | Upgrades tiers **1–3**, stack by stack, for **150 % of the price difference**; tiers 4–5 only in towns (MAP-11) |
| Town Gate | Teleports to one of **its owner's towns** (not teammates'), no movement cost, picked from a list; a town with an occupied entrance is listed but unavailable; routes do not plan through it (MAP-12) |
| War Machine Factory | Sells the hero **its own offensive machine** (ADR-056), the ammo cart and the healing tent at blacksmith prices; not one it already has (MAP-13) |
| Window / Eye of the Magi | Four colours (red, green, blue, black). A Window reveals **radius 6** around every Eye of its colour on every visit, with at most **4 Eyes** per colour (ADR-073). Placed in authored scenarios and in the editor. Random maps omit them. |
| Tavern | Four offers. The visitor stays beside the entrance. The new hero appears on a free cell next to the entrance, preferring the cell below. Hiring fails at the hero limit or without a free cell. Each tavern rolls its own pool from all factions weekly (ADR-071, TOWN-4). |
| Garrison | Flagged like a mine and watching the ground around it like one, captured by beating its guards (from the map or generator). The owner's heroes pass both ways and may leave or take creatures; enemies must beat the guards (MAP-19). Generator connection guard |
| Keymaster's Tent | Four colours; a visit gives the **player** that key. A **border guard** of the colour vanishes after the first key holder passes; a **border gate** stays and lets every key holder through (MAP-20). Generator connection guard |

## Magic
| Object | Effect |
|---|---|
| Magic Well | Restores 100 % of the hero's mana, once a day |
| Fountain of Magic | Restores 50 % of the maximum, once a week per hero |
| Mana Vortex | Mana to **twice the maximum** until spent, once a week per hero (MAP-23) |
| Spell shrine (levels 1–3) | Teaches one spell to any visiting hero with a spell book and sufficient Magic in that school. The same spell remains available on later visits. The school emblem identifies the lesson’s school before a visit (ADR-120, ADR-825). |
| Warcry site (levels 1–3) | The horn teaches Rally. The drums add Intimidate. The fire court adds Terror. A visit grants every call through the site's level, even without a spell book. A lower or repeated lesson cannot reduce what the hero knows. The Warcry skill limits use in battle (ADR-825). |

Each school has one shrine per level. A fixed spell must match both level and school.
At game start a shrine without a fixed spell draws once from its level, following the
map’s ban rules. A school-specific shrine draws only from that school. A random-school
shrine uses the full level pool and shows the chosen spell’s school. The spell itself
follows the usual scouting and visit rules.

## Special sites
| Object | Rules |
|---|---|
| Sphinx | One riddle per hero (author's or `riddles.csv`, three answers). Right: a **Major artifact or 5000 experience** (even odds). Wrong: movement ends for the day and **−3 morale** next battle (MAP-27) |
| Sanctuary | The visiting hero **cannot be attacked** while sheltered. A hero must actually visit to gain protection (MAP-28, ADR-803). |
| Sacrificial Altar | Necropolis, Inferno, Dungeon heroes sacrifice creatures for **hit points × 2** experience (keeping one); Haven, Sylvan, Academy heroes artifacts for **2000 / 5000 / 10 000** by tier; Stronghold and Bestiary either; any number of times; a whole assembled relic is refused (MAP-29, ADR-121) |
| Refugee Camp | Each week a random **tier 3–5 base creature** of the playable towns, one week's growth, normal price; not flaggable; unsold creatures leave (MAP-30) |
| Den of Thieves | The **whole** [Thieves' Guild](towns-and-economy.md#thieves-guild) table on every visit |
| Cartographer | Surface or underground: **3000 gold** reveals that level, once per player (MAP-31) |
| Astrologer's Tower | Shows next week's event (MAP-32) |
| Artifact Merchant | **7** Minor or Major artifacts (pieces, never whole relics) at **twice their worth** (Minor 2000, Major 5000), restocked on each month's first day; a sold slot stays empty until then (MAP-33) |
| Witch Hut | **Two skills** (map-set or rolled); a visit raises one a level, or the same group's next skill where it cannot; **one lesson per hero level** (MAP-34) |
| University / War Academy | Lessons in the magic schools / the six general groups (never Primal Fury), drawn per hero on its first visit with the level-up weights and kept: up to **2 new groups** (the group's first skill at Basic) and **2 skills of its learned groups** one level up; any number a visit, each **1000 gold + 5 crystal, mercury and sulfur**; learned lessons and new groups past the 6-group limit shown disabled (ADR-139). Generator value 2500, one of each per map |
| Obelisk | Once per player: opens pieces of the **puzzle map** (below); at most **25** a map (ADR-140) |
| Combat place | One blocked marker. In an [arena](victory-and-modes.md#game-modes) the champions use neighbouring positions on day 2 (ADR-803). In a scenario, step onto the tile directly south of a [challenge marker](../technical/map-composing.md#optional-routes-and-challenges) to consider the offered fight (ADR-818). |

**The Grail** (ADR-126, ADR-140, MAP-36):
- **Where**: buried on diggable ground at least **10 cells from every edge** (maps under 24×24 have none), placed by the author or drawn at
  game start on maps with obelisks, more than 10 cells from every town where it can.
- **Digging** (G): the hero's whole day's movement, not on roads, objects or an old hole; the hole stays. A full backpack leaves the Grail
  buried.
- **The Grail**: never sold, traded or sacrificed; carried into an own town without one, it raises that town's **Grail building** at once
  ([town-buildings.md](../content/town-buildings.md), ADR-130).
- **Puzzle map** (P), one per player: **20×20 cells** in **100 pieces of 2×2**, placed so the Grail lies in its centre 4×4 cells. It shows
  terrain and the objects that stay, without owners; not piles, chests, artifacts, loot, boxes, monsters, prisons or quest guards.
  Closed pieces show the picture of the player's starting faction in a wooden frame (parchment for a faction without one).
  The counters show personal visits and uncovered pieces. The level and cross appear only on a complete puzzle while the Grail
  remains buried. There are no world coordinates or map jumps. LAN clients receive the opened cells relative to the frame (ADR-687).
- **Obelisks** (at most 25): the 100 pieces split evenly over them, the first visits opening the smaller shares (11 obelisks: ten 9s, then
  10). The first half of a player's visits (rounded down) open random pieces of the outer ring (outside the middle 6×6 pieces), the next
  ones but the last pieces of the outer and mid rings, the last the rest with the centre, where a cross marks the spot. Allies' visits do
  not count.
- **Generator**: 25 obelisks a map by default, or the template's count per zone.

<a id="scenery-and-rivers-adr-077-built-adr-079"></a>
## Scenery and rivers
- **Scenery** (MAP-25, `scenery.csv`): static objects with no entrance (rocks, trees, dead trees, ponds, bushes, mushrooms, flowers,
  fissures, mounds, ruins, bones, castle walls; each in two or more sizes). **Every cell blocks.** Castle walls are 1×N straight pieces
  (horizontal, vertical, both diagonals). The **large kinds** (ADR-416), each in two or three sizes up to 6×4 and shaped with free cells, not
  boxes: mountains (rough, highlands, rocky ground, lava, snow, subterranean), forests (grass, forest floor, highlands, snow, swamp), lakes
  (grass, forest floor, swamp, snow), craters (wasteland, lava, cursed lands, sand), volcanoes (lava), ice ridges (snow, ice), dune
  ridges (sand, beach), cave pillars (subterranean, rocky ground), mires (swamp); until their art exists they stand as blocks of their
  kind's colour and height. Each row lists the terrains it suits; the generator fills the ground off its free paths with fitting scenery,
  the large pieces first ([random maps](random-maps.md#free-paths-and-obstacle-fill)), mostly trees and rocks: trees in forests, rocks
  on broken ground, dead trees on blighted land; walls and ruins seldom (ADR-157).
- **Nature models** (ADR-554, `scenery-models.csv`): trees, dead trees, shrubs, obstacles, remains, farm buildings and ground plants,
  each listed for two grounds or more (never one alone). A tree, forest, dead-tree, bush, mushroom, bones or flower piece is drawn from
  them: a model a blocked cell, made for that cell's ground. A wood is mostly the one or two species of the 7 × 7 stand it grows in, with a
  few others. Where four cells meet a lower shrub can break up the tree canopy. Shrubs cluster in sheltered patches
  and thin out on steep lips. A lone tree sometimes has a shrub or a stone at its foot. Each model gets up to 10% variation
  in size before the [canopy and foothill adjustments](presentation.md#art-direction). One made to be seen from the
  front turns at most 45° off the way its piece lies; one larger than a tile lies along its footprint (end for end, a square one any
  quarter). The editor and game share the same placement rules. The game uses only the viewer's known surroundings.
  The **obstacles** are one model a row, each with its own row: cacti, marsh plants, thickets and relics of one cell, outcrops and
  deadwood from one cell to their model's outline (up to six), a fallen tree of two. The **giant skeletons** (a whale, a mammoth, a dragon's skull, a coiled wyrm, horned and plated giants) and the **hamlet**
  (cottages, longhouses, barns, a mill, a windmill, a chapel, an inn, granaries, huts, ruins: 24 buildings) block their outline, from 2 to
  12 cells; the **farmyard** (carts and wagons, a hay rick, a cider press, a well, a loom, beehives, a mill stone, hurdles, a net boat, a
  kiln) of one cell to four goes with them. The **backwater** (mangroves, cypresses, willows, snags and root rafts, reed and lotus beds, a weir, a
  sunken arcade, a ruined landing: 28 pieces for shallow water and swamp) stands at the water's surface over water; the **tors** (riven,
  capped and twin tors, scree, erratics, a basalt stack, a sea window: 13) and the **treeline** (wind-cut pine, larch, spruce, fir,
  birch, juniper and rowan stands on rock: 20) belong to the tundra and go with the snow, highlands and rocky ground (ADR-561, ADR-564),
  where granite, schist, limestone, gneiss and basalt set pieces of up to six cells join the outcrops. The thin grounds have their own (ADR-562): the **scrub** (creosote, saltbush, agave, yucca,
  sage, bunchgrass, tumbleweeds, thornbushes, a flat-top acacia, a fan palm; dune grass, sea holly, tamarisk, juniper, buckthorn, a dune
  rose: 37) on sand, beach and wasteland, and the **buttes** (a rust arch, a fortress mesa, caprock twins, ironstone fins, a split
  monolith, banded spires, honeycomb sandstone, gypsum rosettes: 8, of two cells to six) as rare red-rock formations on sand, wasteland,
  rough and rocky ground; the
  **shore** (a stranded hull, a driftwood jam, an upturned root, a broken groyne, creels, a tide stump, a kelp basin) on the beach; the
  **blight** (thorn thickets, ashen bushes, a bramble wheel, blighted trees from a crooked locust to a shrouded larch, webbed trees,
  nests and dens: 29) and the **graveyard** (graves, tombs, a gate, a memorial, a font, a belfry, a pyre, a hearse, a vault, an ossuary
  wall, an urn, a cage, chapel ruins: 31) on the cursed lands and wasteland,
  with sandstone, basalt and slate outcrops and a fallen wyrm among the giant skeletons. Most grounds draw stones, shells, small bones
  or driftwood made with the packs among their ground clutter, a few kinds a square.
- **Rivers** (MAP-26): a tile overlay, four looks (clear, icy, muddy, lava). **Leaving a river tile costs 25 % more** (Pathfinding does
  not cut it); a road-to-road step is a bridge and ignores it. Caravans ignore rivers.

<a id="pandoras-box-and-map-events-adr-096-planned"></a>
## Pandora's Box and map events
- **Pandora's Box** (ADR-096, ADR-100, ADR-105): the author fills it (resources, experience, skills, artifacts, creatures, spells, …); a
  visiting hero is asked whether to open it; it opens once and vanishes. Gains only; an optional guard is fought (like a bank's) after "open?"
  and the box opens only on victory; optional message; gains the hero has no room for are lost. Contents hidden until opened (the AI knows
  them); an empty box is a validator error. The generator places boxes of gold, experience or creatures from a value of 5000.
- **Map events** (ADR-096, ADR-115, ADR-124, ADR-127, ADR-128, ADR-129, ADR-131, ADR-132, ADR-242, ADR-474, ADR-547): HotA-like extended events, a tree of conditions and actions over map-wide whole-number
  variables, stored in the map file (`events`; the node types are in `MapEvents/MapEventData.cs`).
  - **Triggers**: hero events run when a hero steps onto one of their invisible cells (every step, until the event disables or removes
    itself; routes ignore cells and stop only for a message, a question or a battle); player events at every player's turn start after
    income, growth and the week's event; town events at the owner's turn start, neutral towns' at the start of the day; captured events
    when a town they name falls to a player (for the new owner and the hero at its gate); battle events after every battle won on the map
    (for the winner and its hero; not after a map event's own battle). Several at one moment run in list order; who triggers is a condition.
  - **Conditions**: and / or / not, comparisons of expressions (numbers, variables, random numbers, + − × ÷, the player's resources, the
    hero's army, stats, skills, artifacts, level, mana and movement, the date, the difficulty (the game's, else the map's, else Normal; Easy 0 … Master 4), hero and town counts), the hero, its class,
    the player, human or computer, its faction, team and allies, a town's owner, and who beat a monster or hero an event names.
  - **Actions**: branches, stop, variables, enable or disable an event, remove the cell; messages (with reward lines, given once read) and
    questions with two or three answers; resources, creatures (a person's full army chooses what to keep, a computer keeps its strongest),
    creatures to hire, buildings (free, with what they need; a dwelling of a line the 7-of-9 rule has closed is skipped, so a town
    never holds more than seven lines, while a second Capitol of the owner is built, ADR-547), experience, primary and secondary skills (gains only), artifacts, war machines,
    spell book and spells, mana, movement, morale and luck until the next battle, a battle (won: the event goes on; lost, fled or
    surrendered: it stops), reveal an area, give a roster hero; a dialogue (lines with a speaker, read one at a time); the end of the game
    for the event's player (won: its team wins; lost: it is defeated). A computer player sees no messages or dialogues. A message may be a
    **hint** (`hint`, map format v47), a lesson on how to play: a person who turned "Hints" off (the F10 menu's "Settings" tab, on by default)
    is not shown it, and its rewards are given as if it were read.
  - **Quests**: an event of its own kind with stages done one after another; a stage has a requirement (no random numbers), a proposal,
    an optional progress text and completion question, and the actions run on completion (what it takes, then the rewards). Ready forms
    write HoMM3's quests (level, stats, artifacts, creatures, resources, beat a monster or hero, be a hero, class or player). Each quest
    object names its own quest; the stage reached is shared by all players.
    - **Seer's Hut**: shows the proposal (later the progress) or, when met, asks to complete; then shows the next stage; empty after the last.
    - **Quest Guard**: a one-tile barrier every hero bumps into; it leaves after its last stage.
    - **Quest Gate**: a one-tile barrier with one stage that takes nothing; heroes meeting it walk through, the others bump and see it.
    - **Quest log** (Q, ADR-687) groups the stages shown to this player under Active, Completed and Failed. A rival completing
      a shared stage moves the player's offer to Failed. A later visit can start the next stage without erasing that history.
      Select an entry to read its proposal, requirements, any payment and the offered reward. Variable or conditional effects
      stay uncertain. Show on map centres the remembered entrance on its own level only when explored and within reach.
      A guard known to have gone keeps its journal entry with the jump disabled.
  - **Loops and shared events**: a repeat (its count drawn once) and a while loop, each at most 100 rounds; "run another event" runs that
    event's actions for the same hero, player and town (a disabled one is skipped, a stop in it ends only it, at most 16 deep).
  - **A Pandora's Box** may name a hero event, run for the opener after the contents.
  - **Game app** uses [adventure cards](presentation.md#camera-and-ui) for messages, questions and a full army's choices.
    Hidden hints are acknowledged automatically.
  - **The AI** answers a question with the answer worth the most (random numbers as their average, a battle by the estimator, a lost one
    worst), does a quest stage only when what it gives is worth more than what it takes (a Quest Guard also for the way it opens), treats Quest
    Guards and Gates as obstacles until its hero meets them, and does not look ahead at events (cells, player and town events, a box's event).
  - **Editor**: the "Events" tab (the events in run order, a chosen event's cells, towns or quest objects, its tree, a node edited as the
    map file's text, the map variables), simple forms that write HoMM3's timed events, event cells and town events as event trees, event
    cells drawn on the map, "New" and "Edit" links in the inspector, and validator errors and warnings (an event that runs itself or that
    nothing runs, a quest no object asks or that cannot be met, a variable nothing reads, …). The editor opens a map whose events do not fit;
    the game does not.
  - **Campaign variables**: a map variable may be "kept for the next map" (its value at the end is what a campaign carries on) and / or
    "taken from the last map" (it starts with the carried value, else its own); ticked in the Events tab. A campaign carries them from a won
    map to the next (ADR-241).
  - **Ranking**: an event that gives something only to people (a condition only people meet, such as a ready form with "computer may
    trigger" left off) makes the map campaign-like, so it is not ranked; the validator warns ([victory and modes](victory-and-modes.md)).
  - **Turn-start camera**: a turn-start message or question moves the camera to what it concerns: a place its rewards reveal or give a
    hero at, else the last area the event revealed or hero it gave, else the town of a town event.

## Map bans and random placeholders
HoMM3 and HotA (ADR-126, built ADR-133; map format v35).
- **Bans**: the map's rules list banned heroes, artifacts, spells and skills. Every pool and roll skips them: the taverns (town and map),
  prisons and hero placeholders; the artifact rolls (pickups left open, chests, banks, loot, merchants, sphinxes, a battle's loot); the guild
  and spell building draws; shrines; level-up offers; witch huts (their draw and the stand-in skill of a group). What the author places by
  hand stays (a hero, an artifact, a prisoner, a shrine's spell, a guild's fixed spell, a witch hut's skill) and the validator warns; a banned
  skill a hero starts with stays but is never offered; a ban that would empty a pool leaves that pool whole. The University and the War
  Academy skip them too.
- **Random monster**: of one tier (1–7) or any tier; at game start it becomes a creature of that tier, base or upgraded, of the playable
  towns' and the neutral lines. A count set by the author stays; otherwise it is rolled by the drawn creature's tier.
- **Random town**: at game start an owned town takes its owner's faction (chosen on the new-game screen, else one drawn for the player and
  shared by all its random towns), a neutral one a playable faction of its own. It keeps its id, place, owner, garrison and a name of the
  author's; buildings carry over and dwellings move to the faction's lines of the same tier, as with the editor's type change. Making a town
  random drops its fixed guild spells.
- **Hero placeholder**: at game start it becomes a free roster hero (not on the map, in a prison or waiting in a tavern; not banned) of its
  owner's faction: the type of the owner's first town, else the faction chosen on the new-game screen, else one drawn; the choice and the
  draw keep to the factions the map lets the player take (ADR-257). Any free hero when its
  faction has none. It keeps its place, army and artifacts and takes the roster hero's name, class, stats, skills and spells; an empty army
  gets the hero's starter army. A campaign puts a carried hero there first (ADR-241).
- **Order**: the placeholders are drawn first when the game starts, from the game's random numbers: towns, then monsters, then heroes; then
  everything else (prisons, guilds, pickups).
- **Editor**: the map settings window's "Bans" tab (one list per kind with a filter; ticking bans), "Random faction" on a town, "Random" (any tier or a tier) on a
  monster, "Placeholder" on a hero; the map shows random towns and monsters by caption.
