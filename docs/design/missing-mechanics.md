# Missing mechanics: what HoMM3 (with HotA) and HoMM5 have that we do not

A planning list (ADR-116), not a plan; updated 2026-11-04. Rows leave when built. Deliberate departures are in
[departures.md](departures.md).

**Status**: **Missing** (nothing decided) · **Planned** (roadmap or ADR) · **Partly** (some exists) · **Dropped** (decided against).
**Candidate** in Notes marks a good next pick (small, fits what exists).

## Adventure map

| Mechanic | From | Status | Notes |
|---|---|---|---|
| Sea travel: boats, shipyards, whirlpools, sea objects | HoMM3, HotA | Dropped (ADR-051) | Rivers and shallow water are scenery (ADR-077); Fly crosses water (ADR-766). Water Walk is absent |
| Grail, obelisks, puzzle map, digging | HoMM3, HoMM5 | Yes | ADR-126, ADR-140 |
| Spell scrolls (an artifact holding one spell) | HoMM3 | Yes | ADR-126, ADR-136 |
| Seer's Huts, Quest Guards / Gates, map events with conditions and variables | HoMM3, HotA | Yes | events (ADR-124), quests (ADR-127), loops, run events, the game app's windows and quest log (ADR-128), the editor's Events tab and the AI (ADR-129) |
| University (buy secondary skills) | HoMM3 | Yes | ADR-126, ADR-139, with a War Academy for the general groups |
| Scholar (one-time stat, skill or spell) | HoMM3 | Missing | Small one-time object like the Learning Stone |
| Pyramid (a level-4 spell behind a guard) | HoMM3 | Missing | Shrines exist (ADR-120); a guarded spell object is the step up; **candidate** |
| Freelancer's Guild / selling creatures | HoMM3 | Missing | The Sacrificial Altar takes creatures for experience instead |
| Tavern rumours | HoMM3 | Done | The map's rumours, one a week in every tavern (ADR-257); without them the rumour table's, per player (ADR-296) |
| Hero sleep / wake; next-hero cycle skips sleepers | HoMM3 | Missing | UI only |
| Town conversion to your own faction | HoMM5 | Missing | Big rule; needs the per-town building tables mapped |
| Castle Gate town building (move between own towns) | HoMM3, HoMM5 | Partly | The map's Town Gate (ADR-068) and Town Portal spell (ADR-120) exist |
| Simultaneous turns | HotA | Planned | LAN, simultaneous first week (MP-2, ADR-098) |

## Towns and economy

| Mechanic | From | Status | Notes |
|---|---|---|---|
| Each town's unique buildings | HoMM3, HoMM5 | Partly | The first set built, one per town (ADR-126, ADR-138); the Undead Transformer and the Academy's Observatory (ADR-137, ADR-143); more open (TOWN-12) |
| Grail building | HoMM3, HoMM5 | Yes | +5000 gold, +50 % growth, siege bonus (ADR-130, ADR-140) |
| Alternative creature upgrades (pick one of two) | HoMM5 TotE | Missing | One upgrade per line now |
| Resource silo per faction resource | HoMM3 | Partly | Ours gives lumber and ore (ADR-046) |
| Artifact merchant as a town building | HoMM3 | Partly | Only the map's Artifact Merchant (ADR-079) |
| Mage guild spell research (swap a spell for gold) | HotA | Missing | Guild spells can be fixed by the map (ADR-123); **candidate** |
| Hero portraits in the tavern | HoMM3 | Partly | Tavern screen exists (ADR-114); portraits wait for art |

## Heroes and skills

| Mechanic | From | Status | Notes |
|---|---|---|---|
| Information by skill: seeing more of enemy armies and the map | HoMM4 Scouting, HoMM3 count words | Yes | ADR-125, ADR-142 |
| Skill perks and the skill wheel | HoMM5 | Missing | Our skills have four levels and no perks; a big redesign |
| Racial skills (Training, Gating, Counterstrike, Irresistible Magic, Avenger, Artificer, Runelore) | HoMM5 | Partly | Necromancy and Primal Fury exist |
| Diplomacy (cheaper surrender, more creatures join) | HoMM3 | Missing | Joining by disposition exists (ADR-040) |
| Eagle Eye, Scholar, Learning, Intelligence, Sorcery, Mysticism | HoMM3 | Dropped (ADR-069) | Attunement and Mastery cover mana, cost and ranks; Healing covers First Aid |
| Heroes exchanging spells | HoMM3 (Scholar) | Missing | |
| The hero as a unit in battle | HoMM5 | Missing | Our hero casts and uses warcries, like HoMM3 |
| Artifact crafting (Artificer, runes) | HoMM5 | Partly | Assembled relics exist (ADR-121) |
| Creature specialties that grow with level | HoMM3 | Partly | Flat preferred-creature bonus (ADR-048) |

## Combat

| Mechanic | From | Status | Notes |
|---|---|---|---|
| Stack health bars | HoMM5 | Built | ADR-118, ADR-145: top creature's hit points, green / yellow / red |
| Obstacles that split the field | HoMM3 | Built | ADR-118, ADR-146: cliffs with two gaps on rough and rocky ground |
| Terrain-themed and special battlefields | HoMM3 | Partly | Native-terrain bonus exists (ADR-068); themes are a roadmap follow-up |
| Field walls and zones (Fire Wall, Bone Wall, Thornwall, Consecrate, Darkness) | HoMM3, HoMM5 | Built | ADR-149 |
| Control changes (Hypnotize, Puppet Master, Berserk-like Frenzy) | HoMM3, HoMM5 | Built | ADR-150 |
| Teleport and life drain spells (two-click aiming) | HoMM3, HoMM5 | Built | ADR-151 |
| Raise Dead, clones | HoMM3, HoMM5 | Built | ADR-152: Mirror Image, Raise Dead, Martyrdom, Clockwork Precision, Blood Price |
| Creature abilities at scale (aging, poison, death stare, petrify, …) | HoMM3, HoMM5 | Partly | HoMM4-style capabilities, at most 5 a creature (ADR-042) |
| Battle replay viewer | HotA | Yes | The replay viewer plays games and battles back; "Play from here" in a battle and on the map (ADR-164, ADR-185) |

## Game modes and flow

| Mechanic | From | Status | Notes |
|---|---|---|---|
| Campaigns with cutscenes and carried-over heroes | HoMM3, HoMM5 | Partly | chained maps, carried heroes and variables, dialogues (ADR-241, ADR-242); no cutscenes |
| Tutorial | HoMM5 | Partly | The prologue, Border Watch's first map, with hints a setting turns off (CAMP-1, ADR-118, ADR-474); no scripted camera or highlights |
| AI difficulty levels (how well it plays) | HoMM3, HoMM5 | Missing | The difficulty sets resources and the score only (ADR-063, ADR-225) |
| Duel mode / arena | HoMM5, HotA | Planned | Before 1.0 (ADR-097, ADR-100) |
| Online lobby | HotA, HoMM5 | Planned | LAN before 1.0 (ADR-098); online later |
