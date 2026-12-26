# Eternal Wars beside HoMM5 and Olden Era

> Part of the [game design](overview.md) (ADR-008, ADR-559). Eternal Wars' rules live in the linked docs. This page sets them beside
> two reference games and says where we differ on purpose and why. New twists are proposed in
> [open-questions.md](../../memory-bank/open-questions.md); what other games have and we lack is in [missing-mechanics.md](missing-mechanics.md).
>
> **The reference games** are named only as reference points; every design here is our own.
> - **HoMM5**: *Heroes of Might and Magic V* (Nival, Ubisoft, 2006) with *Hammers of Fate* (2006) and *Tribes of the East* (2007).
> - **Olden Era**: *Heroes of Might & Magic: Olden Era* (Unfrozen; Ubisoft with Hooded Horse), in Early Access on PC since 30 April 2026
>   (patch 0.82 in November 2026; no 1.0 date). Its rules still change.
>
> † marks an Olden Era fact that no official source (Unfrozen's devlogs, Steam posts, Ubisoft) confirmed; — means nothing was found.
> [Sources](#sources) are at the end.

## 1. Adventure map and movement

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Ground | Smooth 3D relief over a square tile grid, an optional grid overlay ([presentation](presentation.md#art-direction)) | 3D map over a square tile grid | — |
| Size | Square presets 48 … 256, surface and underground, up to 8 players ([adventure map](adventure-map.md#size-and-levels)) | Up to 8 players, surface and underground | Up to 8 players; no underground yet (planned) |
| Water | Nothing to sail: deep water and rock are impassable, rivers and shallows are scenery | Boats, shipyards and sea objects | Sailing was planned for Early Access; not confirmed in play |
| Terrain cost | Every terrain penalises a non-native army; each town has one or more native terrains; roads 50 / 65 / 75 | Rough ground costs more, roads less; Pathfinding cuts the penalty | — |
| Daily movement | From the slowest creature's map speed; one last step whatever it costs | Logistics and artifacts add to it | By army speed (2024 devlog); now the hero's own value with bonuses † |
| Fog of war | Per game: permanent reveal, or refog with each player's memory of what it saw ([fog](adventure-map.md#fog-of-war)) | Permanent reveal | Fog of war, shared by allies |
| Intel | Counts as amount words; Scouting shows exact counts, stats, skills, dwellings | Counts as amount words | — |
| Control | Flags on towns, mines, providers and dwellings | Flags | Regions held through their main town, guards at their borders †; Remote Footholds keep armies and artifacts |
| Neutral guards | Per stack: classic zone of control or a fully guarded 3×3 area; five dispositions decide joining and fleeing | Zone of control; stacks may join or flee | — |

**Where we differ, and why**
- **No sea travel** (ADR-051): boats double the work of pathfinding, the AI and the generator for little play; water shapes the land instead.
- **Every terrain has a price, and towns share terrains** (ADR-045, ADR-068): what an army is made of matters on the road, and a mixed
  army walks slower. Native ground also gives +1 Attack, Defense and Speed in battle.
- **Refog as an option** (ADR-017, ADR-031, ADR-541, ADR-542): scouting stays worth something after the first look; routes and the
  computer players plan only over what their player remembers, and bumping into an unseen enemy is an ambush. Neither reference game
  hides the map again.
- **Area guards** (ADR-065) let a map author guard a treasure so it cannot be stolen from the edge, beside the classic passage guard.
- **No regions**: land is held object by object, not through a region's town as Olden Era does it.

## 2. Towns and economy

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Playable towns | 8 in three lore groups, plus 2 non-playable (Conflux, Dragon Utopia) for campaigns and neutrals ([factions](factions.md)) | 8 (6, then Fortress and Stronghold) | 6: Temple, Necropolis, Grove, Dungeon, Hive, Schism; more planned |
| Resources | 6: gold, lumber, ore, crystal, mercury, sulfur; no base income ([economy](towns-and-economy.md#resources)) | 7 (with gems) | 7 †: gems, and alchemical dust instead of sulfur; law and astrology points beside them |
| Building | One building a town a day; one Capitol a player; town hall and fort levels as in HoMM3 | One building a town a day | Town hall and fort levels offer a choice of bonus † |
| Moving troops | Caravans from owned dwellings and between own towns, virtual: unseen, unattackable, reach-limited ([caravans](towns-and-economy.md#map-dwellings-and-caravans)) | Caravans (Hammers of Fate) cross the map and can be intercepted | Remote Footholds; caravans not found |
| Trade | Marketplace rates by the player's marketplace towns; resource for resource; sending to allies | Marketplace by the number of marketplaces | Resource trading between allies |
| Player progression | None beyond heroes and towns; unique buildings, governors (Stewardship) | Racial skills on the heroes | **Faction Laws**: law points (guard fights, captured dwellings, town halls) become Seals that enact laws in tiers, for the starting faction |
| Week events | Week of a creature (75 %), a monthly creature, plague or starvation, all switchable a map ([events](towns-and-economy.md#week-and-month-events)) | Named weeks with their own effects | — |

**Where we differ, and why**
- **Six resources** (ADR-019): gems added a rare-resource chase without a new decision; every magic resource ties to a school's spell
  building instead (ADR-071).
- **No base income** (ADR-025): every coin comes from a source on the map or in a town, so the map is worth fighting over from day one.
- **Caravans that cannot be caught** (ADR-054): they replace the walk to far dwellings without an escort mini-game; their limits are
  reach, speed and a count a town (TOWN-10).
- **Governors** (ADR-063) give a hero that stays home a job.
- **Groups have no rule effect** (ADR-028, ADR-029): no alliances by lore and no hate damage; rivalry lives in the story, and the
  [ring](factions.md) only ranks taverns and level-up offers. A faction-wide progression like Olden Era's laws is an open twist (below).

## 3. Creatures and growth

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Tiers | 5 tiers; 9 dwellings a town (two alternatives at tiers 1–4), a town builds **7 of the 9**, for good ([tech tree](towns-and-economy.md#creature-tech-tree)) | 7 tiers, one line each | 7 tiers a faction †; neutral tier 8 planned |
| Upgrades | One upgrade a creature; it never lowers a stat and does not raise growth | One upgrade; two alternatives a creature in Tribes of the East | Two alternative upgrades a creature |
| Worth | Measured in battle against a fixed yardstick; a tier about 2.5 of the one below, growth against worth within a tier | Set by the designers | — |
| Abilities | At most 5 rules a creature, HoMM4-style capabilities, passive or with casts a battle ([capabilities](combat.md#creature-capabilities)) | Many abilities a creature | Active abilities paid with **Focus**, earned by dealing and taking damage |
| Map dwellings | Grow every week, owned or not | Grow weekly | Growth piles up week after week |

**Where we differ, and why**
- **The choice is in the dwelling, not the upgrade** (ADR-030, ADR-050): two lines at each lower tier, seven built of nine, locked for
  good, so two towns of one faction can field different armies and the choice is made in the build order. HoMM5 (Tribes of the East)
  and Olden Era put the choice into the upgrade instead.
- **Five tiers** (ADR-030) keep the 7-slot army equal to the 7 creatures a town fields.
- **Few abilities a creature** (ADR-042) keep every unit readable at a glance (pillar 2); nothing charges up during a battle.
- **Worth by measurement** (ADR-187, ADR-507, ADR-509): fight values follow played battles, so starter armies, guards and the AI's
  estimates stay in step with what fights do.

## 4. Heroes and skills

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Roster | 16 heroes a town: a mage and a warrior for each tier 1–4 line, that line their preferred creature ([heroes](heroes.md#roster)) | One class a faction; heroes differ by specialty | 18 heroes a faction; might and magic classes †; a specialty that grows with level |
| Skills | Groups of three skills (HoMM4-like), at most 6 groups, levels Basic … Master; a point a level for one of three offers ([skills](heroes.md#skills-and-levels)) | 5 skills and a racial skill, levels Basic … Expert (the racial one to Ultimate), each with abilities that need others first (the skill wheel), an ultimate ability | 8 skills, the faction's own among the first; each with subskills, one of three at Advanced, one of two at Expert; a level gives a skill and a primary stat (reworked twice in 2026) |
| Classes | Mage or warrior, fixed | One a faction | Two subclasses a class, unlocked by skills and subskills |
| Hiring | A pool a player and faction, ranked by the ring; a starter army of equal worth; a retreated hero waits as it was | A tavern in each town | — |
| In battle | The hero casts once a round and never stands on the field | The hero acts on the turn order: strikes a stack or casts | The hero casts and uses Focus and faction abilities |
| Artifacts | 13 slots and a backpack of 50; assembled relics; spell scrolls | Slots, a backpack, artifact sets | Common to Legendary; no assembly, a set's bonus grows with each piece worn |

**Where we differ, and why**
- **Skill groups instead of a wheel or subskills** (ADR-048, ADR-069): a level-up asks one simple question (one of three offers); depth comes
  from which six groups a hero builds, not from perk prerequisites. A mage and a warrior for each line give the roster the variety of
  classes.
- **Preferred creatures** (ADR-048, ADR-499) tie a hero to a line of its town, and a starter army of fixed worth keeps hires fair.
- **The hero stays off the field** (ADR-071): its spell is an extra on a unit's turn, so the battle is about the stacks.
- **The arch-rival's school is rare** (ADR-072): it comes in 5 % of level-ups.

## 5. Magic

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Schools | Six, one a ring town (Light, Nature, Arcana, Death, Chaos, Shadow); Stronghold and Bestiary have warcries without mana ([magic](magic.md#schools)) | Four (Light, Dark, Destructive, Summoning), Fortress runes, Stronghold warcries | Four (Daylight, Nightshade, Primal, Arcane) and **neutral magic** (Town Portal, Dimension Door and others) opened by hero level, not by a school |
| Levels and ranks | 4 levels, 17 spells a school (18 for Nature); every spell 3 ranks by Mastery; an element across the schools | 5 levels; a school's mastery decides what can be learned | Levels I–IV, V planned; III and up need the school's skill |
| Guilds | 4 levels, the town's own school, drawn at game start; two spell buildings for the neighbouring schools | 5 levels, spells of several schools | The player **researches a chosen spell** a day for resources; guilds differ by town |
| Mana | 10 × Knowledge and more; daily regain and cost by Attunement ([mana](magic.md#mana)) | 10 × Knowledge | 10 × Knowledge |
| Adventure spells | Each costs mana and 500 movement points; Town Portal and Dimension Door are level-4 spells of their schools | Town Portal and others | In neutral magic |

**Where we differ, and why**
- **A school a town** (ADR-047, ADR-063): magic is part of a faction's identity; a hero learns another school only through that school's
  skill group, so a mage's school is a choice it lives with.
- **Ranks by skill, cost by attunement** (ADR-069, ADR-071): the power and the economy of magic are two separate investments.
- **Warcries without mana** (ADR-063, ADR-067, ADR-069), and Interference against enemy casters, make the two towns without magic play
  differently, not just worse at spells.
- **Guild spells are drawn, not researched** (ADR-071, ADR-123): a town's spells are part of its luck, which a map may fix.

## 6. Combat

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Grid | Square cells, 30 × 24 (36 wide in sieges; Tactics picks 28–34) ([battlefield](combat.md#battlefield)) | Square cells, a small field | Hexes, as in HoMM3, under an orthographic camera |
| Sizes | Creatures take 2×2, 3×3 or 4×4 cells (4×4 only dragons); size drives blocking, cover and how many attackers fit | 1 cell or 2×2 | — (a breath hits the hex behind †) |
| Movement | Any placement within Speed + 0.25 cells as a circle, the way round obstacles | Cell by cell | — |
| Turn order | Initiative orders the round; every stack acts **once** a round, on a timeline ([turn order](combat.md#turn-order)) | Initiative on a timeline (ATB): a faster stack acts more often | Rounds ordered by Initiative, Speed for movement and ties †; an initiative bar |
| Damage | Attack against Defense, +5 % a point (to +300 %), −2.5 % (to −70 %) | Attack against Defense | Attack against Defense, about +4 % for the first point and less for each next |
| Ranged | One penalty from distance and every blocker in the line of fire; above 7/8 no shot; shots counted | A distance penalty; walls in sieges | A distance penalty that grows gradually; unlimited shots |
| Morale and luck | Morale: act twice, lose the turn, or ±50 % initiative for the round; luck: both sides roll, +75 % or −50 % | Good morale acts again sooner, bad skips; good luck doubles a blow | Both, with long streaks of either limited |
| War machines | Every hero owns its town's offensive machine, which is also its siege engine; tent and cart bought | Ballista, tent, cart; catapult in sieges | — |
| Before and after | Deployment by Tactics; retreat, or surrender for half the survivors' gold | Tactics; retreat, surrender | A tactics phase; fleeing at a cost; siege traps |

**Where we differ, and why**
- **Big creatures on a fine grid** (ADR-005, ADR-021, ADR-037, ADR-070): 2×2 to 4×4 footprints make size a rule (blocking, cover, how
  many can strike a dragon) instead of a look, which one- and two-cell units cannot do.
- **One action a round** (ADR-009): Initiative decides the order, never how often; a battle is read in rounds, durations count in rounds,
  and nothing gets two turns to the enemy's one except good morale. Olden Era's rounds are close to ours; HoMM5's timeline lets fast stacks
  act more often.
- **Cover counts every blocker** (ADR-035, ADR-070, ADR-072): shooters must find a line of fire, so placement matters.
- **The town's own war machine** (ADR-056, ADR-121): no free catapult; the four machines are tuned to the same damage per initiative.
- **Tactics fights Tactics** (ADR-069, ADR-072): the enemy's Tactics lowers yours, and Tactics may change the field's width.

## 7. AI

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Adventure AI | Plays only through commands and draws no random numbers; targets only what its player remembers; fights checked by playing them on a copy (ADR-059, ADR-206, ADR-549) | — | — |
| Battle AI | Scores blows by Fight Value and threat; spells chosen by playing each out to the next round (ADR-188) | — | — |
| Difficulty | Sets starting resources and the score, never how the computer plays (ADR-225) | Easy … Heroic | A setting of the generator's maps |

**Where we differ, and why**
- **A fair, deterministic computer** (ADR-036, ADR-059, ADR-549): it sees what its player sees and replays exactly, so the simulator can
  balance the factions with it (`sim balance`, ADR-495). A computer that plays better at a higher difficulty is a
  [missing mechanic](missing-mechanics.md#game-modes-and-flow).

## 8. Random maps and the editor

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Generator | Templates (zones, connections, guards, treasure by density, mirrored layouts, teams, tournaments) in the game and the editor; a seed shares a map ([random maps](random-maps.md)) | A generator from Hammers of Fate | Templates of zones with fixed and random content, biomes on or off, guard strength, even distances to the valuable zones; since September 2026 also maps without a template (size, players, teams, richness, density, symmetry, win conditions, one hero) |
| Templates | A template editor in our map editor; fairness rules a template (enforced, advisory or off), small gaps repaired (ADR-550, ADR-551) | Fixed templates | Many, rotated in ranked play; a template editor announced; mirrored templates after the underground |
| Map editor | Ships with the game: undoable, a validator, events and quests without scripting ([tools](tools.md)) | Ships with the game, with scripting | In Early Access; sharing maps planned for 1.0 |

**Where we differ, and why**
- **The generator fills an editable map** (ADR-023, ADR-064, ADR-086, ADR-087): a generated map can start a hand-made one, and templates
  are data a player edits.
- **Measured fairness** (ADR-117, ADR-550, ADR-551): mines, treasure and the guards on the way are measured for every start, not assumed.

## 9. Multiplayer and modes

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Play | Against the computer, hot-seat, a story campaign, LAN; no internet play ([modes](victory-and-modes.md#game-modes)) | Hot-seat, LAN, internet, campaigns | Skirmish, scenarios, a campaign (Act 1 of 3), hot-seat, online lobbies of up to 8 with ranked ladders a mode; no LAN yet |
| Short PvP | **Arena**: a day of buying and building, then one battle; **Tournament**: two players build up apart with one hero each, then fight once | Duel mode with ready-made armies | **Arena**: draft a hero, skills, artifacts, spells and an army in about five minutes, then one battle; **Single Hero**: lose the hero, lose the game |
| Waiting | A simultaneous first week over the LAN, the day replayed turn by turn when two players touch; one turn timer | Simultaneous turns until the first contact; ghost mode for the waiting player | Simultaneous turns until players can meet, always on online; chess-clock timers |
| Teams | 2 to 8 teams; allies send resources; a team wins while one of its people stands | Teams | 2v2 and cooperation against the computer, shared fog and win |
| After the game | Score, ranking, achievements, replays of every game with "Play from here" | — | Spectating; replays planned |
| Victory | Several victory and defeat conditions a map | A preset condition a map; more by script | Win conditions in the generator |

**Where we differ, and why**
- **LAN, not internet** (ADR-088, ADR-098): a host that hides the fog is enough for the game's scope.
- **Tournament** (ADR-366): a build-up the opponent cannot see or disturb tests the economy and the army alone; the arena (ADR-097,
  ADR-158) tests the army.
- **Deterministic replays** (pillar 4, ADR-164, ADR-185): every game and battle can be watched back and played on from any point.

## 10. Presentation

| | Eternal Wars | HoMM5 | Olden Era |
|---|---|---|---|
| Look | Grim, dark fantasy, realistic light, PBR, desaturated scenes under saturated player colours ([presentation](presentation.md#art-direction)) | Bright, stylised 3D | — |
| Camera | Tilted 15–30° from vertical, rotatable ±45°, readable as a 2D map | Free 3D camera | Orthographic in battle |
| Light and time | The map's light follows the day of the week, dawn on day 1 to dusk on day 7 | Fixed light a map | — |
| Battle view | A 3D field under the adventure HUD's frames, a timeline, health bars | A 3D field with an initiative bar | A hex field with an initiative bar |

**Where we differ, and why**
- **Dark and realistic, still readable** (ADR-008, ADR-022, ADR-489): atmosphere is our identity, but the default camera keeps the map as
  legible as a 2D one (pillar 2).

## Open twists
Candidates for further differences, for the owner to accept or drop (each would become an open question):
1. **A kingdom's progression** beside the heroes': a faction tree fed by battles, dwellings and town halls (what Olden Era's laws do), or
   a town's choice of bonus at each town hall and fort level.
2. **Spell research**: swap or pick a guild spell for resources (Olden Era researches by choice; the HotA-style swap is a
   [missing-mechanics](missing-mechanics.md#towns-and-economy) candidate).
3. **Charged abilities**: a creature ability paid with a charge earned in the battle, beside the passive capabilities.
4. **Hero subclasses**: a title and a bonus for a given pair of skill groups at Expert, on top of the groups.
5. **Caravans at risk**: an option to make caravans walk the map, seen and attackable.
6. **Simultaneous turns until contact** in every LAN game, not only the first week, and a chess-clock timer.
7. **Single-hero games** outside the tournament: one hero, whose fall loses the game.
8. **Artifact sets that grow** with each piece worn, beside the assembled relics.
9. **Travel magic for everyone**: Town Portal and Dimension Door outside the schools, opened by hero level.
10. **Town conversion** to the captor's faction (HoMM5).

## Sources
Olden Era (official): Unfrozen's devlogs on Steam (#1 game modes, #2 Classic and Single Hero, #5 Arena, #6 random maps, #10 magic, #11
skills and subclasses, #14 Faction Laws), the Steam FAQ posts (August and December 2024), the Early Access date and launch posts, the
alliances and generator post (September 2026), the damage formula post (October 2026), patch 17 (November 2026), the
[Steam page](https://store.steampowered.com/app/3105440/), [Unfrozen's news](https://unfrozen.studio/news/) and its
[Early Access roadmap](https://unfrozen.studio/news/building-the-future-homm-olden-era-s-early-access-roadmap-is-here/),
[Ubisoft's Gamescom reveal](https://news.ubisoft.com/en-us/article/62HpoWQkAIVogVkoVk8JuJ/heroes-of-might-and-magic-olden-era-unveiled-at-gamescom).
Olden Era (community, the † facts): the [Hooded Horse wiki](https://wiki.hoodedhorse.com/Heroes_of_Might_and_Magic_Olden_Era/Morale),
[heroes3wog.net](https://heroes3wog.net/mechanics-differences-olden-era-and-homm-3/), resource and upgrade guides, Wikipedia.
HoMM5: the game and its manual; [Wikipedia](https://en.wikipedia.org/wiki/Heroes_of_Might_and_Magic_V) (release, skills, the
expansions' factions, caravans, generator and alternative upgrades).
