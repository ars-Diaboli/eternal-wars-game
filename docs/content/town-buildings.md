# Town buildings and tech tree

Every town building, what it costs, what it needs and what it does, and the creature dwellings of each playable town.
Rules: ADR-030 (7 of 9 dwellings), ADR-046 (building list), ADR-050 (towns in play), ADR-054 (caravan, map
dwellings), ADR-056 (blacksmith), ADR-060 (tavern), ADR-063 (governors and Stewardship), ADR-070 (per-town lists, Capitol,
Brotherhood price, Necromancy Amplifier), ADR-071 (growth buildings, guild offers, spell book, warcry building), ADR-112 (growth buildings and the war lodge built, per-town rows), ADR-764 (prices after HoMM3 and HoMM5). All towns share one building list, except their own growth buildings, the Necropolis's Necromancy Amplifier and Stronghold and Bestiary's war lodge in place of the mage guild (the table gives a town its own rows, ADR-074); their dwellings come from their creature lines. Numbers are a draft.

Sources: `src/Core/data/buildings.csv` (columns in
[development.md](../technical/development.md#editing-town-buildings)) and `creatures.csv`, embedded in core (ADR-071). Update the
tables on this page when those files change.

Status: ✅ works in play · ⏳ built and paid for, effect waits for a feature · ❓ not decided yet.

## Town rules

- **One building per town per day**, on the owner's turn, if its requirements are built and the owner can pay
  (`BuildCommand`, `BuildDwellingCommand`). Higher levels need the level below.
- **New towns** start with **Village Hall, Fort and Tavern** (level 1), also when a map does not list buildings. The editor
  can pre-build more, but keeps the requirements.
- **Nothing is demolished.** Choices are final per town; another town of the same type may choose differently.
- **Income**: an owned town pays every day the income of the highest level of each building.
- **Town turn**: build, recruit into the garrison or the visiting hero, upgrade stacks for the price difference, move
  stacks between the garrison (7 slots) and the visiting hero (an own hero on the entrance).
- **Governor** (ADR-063): a hero with Stewardship can govern one own town (appointed, or by itself when it visits a town
  without one). Only a governed town gets the discount, at the governor's level: buildings **5 / 10 / 15 %** cheaper,
  creatures **10 / 15 / 20 %** (recruiting and upgrading; rounded up per resource; `StewardshipRules`).

## Buildings

| Id | Level | Name | Cost | Requires | Income a day |
|---|---|---|---|---|---|
| `town-hall` | 1 | Village Hall | 1 000 gold, lumber 5, ore 5 | – | gold 500 |
| `town-hall` | 2 | Town Hall | 2 500 gold | blacksmith 1, marketplace 1, mage-guild 1 | gold 1000 |
| `town-hall` | 3 | City Hall | 5 000 gold | fort 2 | gold 2000 |
| `town-hall` | 4 | Capitol | 10 000 gold | fort 3, six dwellings of tiers 1–4 (in code, ADR-291) | gold 4000 (placeholder) |
| `fort` | 1 | Fort | 5 000 gold, lumber 10, ore 10 | tavern 1 | – |
| `fort` | 2 | Citadel | 3 000 gold, lumber 10, ore 10 | – | – |
| `fort` | 3 | Castle | 5 000 gold, lumber 10, ore 10 | – | – |
| `blacksmith` | 1 | Blacksmith | 1 000 gold, lumber 5 | – | – |
| `marketplace` | 1 | Marketplace | 500 gold, lumber 5 | – | – |
| `marketplace` | 2 | Resource Silo | 5 000 gold, ore 5 | – | lumber 1, ore 1 |
| `mage-guild` | 1 | Mage Guild | 2 000 gold, lumber 5, ore 5 | – | – |
| `mage-guild` | 2 | Mage Guild 2 | 1 000 gold, lumber 5, ore 5, each magic resource 2 | – | – |
| `mage-guild` | 3 | Mage Guild 3 | 1 000 gold, lumber 5, ore 5, each magic resource 4 | – | – |
| `mage-guild` | 4 | Mage Guild 4 | 1 000 gold, lumber 5, ore 5, each magic resource 6 | – | – |
| `caravan` | 1 | Caravan | 1 000 gold, lumber 5 | town-hall 2 | – |
| `tavern` | 1 | Tavern | 500 gold, lumber 5 | – | – |
| `tavern` | 2 | Brotherhood | 1 000 gold, ore 5 | fort 1 | – |
| `necromancy-amplifier` | 1 | Necromancy Amplifier (Necropolis only) | 1 500 gold, mercury 5 | mage-guild 1 | – |
| `undead-transformer` | 1 | Undead Transformer (Necropolis only) | 1 000 gold, mercury 5 | dwelling-1 1 | – |
| `observatory` | 1 | Observatory (Academy only) | 2 500 gold, ore 5, mercury 5 | mage-guild 1 | – |
| `war-lodge` | 1 | War Lodge / Totem Circle (Stronghold / Bestiary only, no mage guild there) | 2 000 gold, lumber 5, ore 5 | – | – |
| `war-lodge` | 2 | Hall of Warcries / Spirit Totems | 1 000 gold, lumber 5, ore 5, crystal 3 (Bestiary: sulfur 3) | – | – |
| `war-lodge` | 3 | Drums of the Horde / Elder Totem | 1 000 gold, lumber 5, ore 5, crystal 6 (Bestiary: sulfur 6) | – | – |
| `growth-1` | 1 | the town's own name (below) | 1 000 gold, lumber 5 | dwelling-1 1 | – (tier 1 +5 a week) |
| `growth-2` | 1 | the town's own name (below) | 1 500 gold, ore 5, 2 of the town's rare resource | dwelling-2 1 | – (tier 2 +2 a week) |

In Stronghold and Bestiary, Town Hall needs `war-lodge 1` instead of `mage-guild 1`.

| Building | Effect | Status |
|---|---|---|
| Village Hall … Capitol | gold income: 500 / 1000 / 2000 / 4000 a day. The **Capitol** (level 4) is one per player: a second one cannot be built, and a captured one drops to City Hall when the captor already has one (ADR-070, ADR-074). It needs six dwellings of tiers 1–4 (`TownRules.CheckCapitolDwellings`, ADR-291) | ✅ |
| Fort | Fort: needed for every dwelling; Citadel: town dwellings grow +50 % (bonus rounded down); Castle: +100 % (`TownRules.WeeklyGrowth`). Sieges: Fort = town wall and gate, Citadel adds a keep, Castle towers and stronger walls (ADR-066) | ✅ dwellings, growth; ⏳ fortifications (sieges before 1.0, ADR-099) |
| Blacksmith | sells the healing tent, the ammo cart and a lost offensive machine to the visiting hero (ADR-056) | ✅ |
| Marketplace | level 2 (Resource Silo): +1 lumber, +1 ore a day; trading gold against resources, rates by the number of marketplace towns (ADR-067, [towns-and-economy.md](../design/towns-and-economy.md#marketplace-implemented-adr-067)) | ✅ silo and trading |
| Mage Guild | spells of its level, of the town's own school: 3 each at levels 1 and 2, 2 each at levels 3 and 4 (ADR-047, ADR-071); sells a spell book for **500 gold**; a hero in a town with a guild refills its mana (ADR-071); level 4 is a placeholder | ⏳ magic (Phase 5) |
| Tavern | hire 2 heroes (1 native + 1 adjacent); Brotherhood (**1000 gold + 5 ore**): 4 heroes (2 native, 2 adjacent). Stronghold and Bestiary (no ring): 1 native + 1 warrior of another town; Brotherhood 2 native + 2 warriors (`TavernRules.Slots`). 2500 gold each (ADR-060); the pool is per player and faction, hired heroes get a starter army of equal worth (ADR-499), retreated and surrendered heroes come back as they were (ADR-070, ADR-081). Not built: the map tavern has its own weekly pool of 4 random heroes of any faction, shared by all players (ADR-071) ([towns-and-economy.md](../design/towns-and-economy.md#tavern-implemented-adr-060)) | ✅ (ADR-081); map tavern ⏳ |
| Caravan | hire creatures from owned map dwellings; move troops between towns (ADR-054); cost and requirement are placeholders | ✅ |
| War Lodge | Stronghold and Bestiary instead of the mage guild: a visiting hero (or one in town when it is built) learns the warcries up to the lodge's level, Rally 1, Intimidate 2, Terror 3, and uses those its Warcry skill allows (ADR-112) | ✅ |
| Growth buildings | +5 a week to every tier-1 dwelling / +2 to every tier-2 dwelling of the town, flat, after the fort's percent (ADR-071, ADR-112) | ✅ |
| Necromancy Amplifier | Necropolis only, the first town-specific building: +5 % Necromancy for every hero of its owner with Death attunement; more than one adds nothing; a captured one helps its new owner (ADR-069, ADR-070, TOWN-6) | ✅ (ADR-078) |
| Undead Transformer | Necropolis only: turns stacks of the garrison and the visiting hero into undead, several at once, free. A living tier 1–2 creature becomes the tier-1 undead of its class (A Skeletons, B Zombies), tier 3–4 the tier-2 undead (A Ghouls, B Wights), one for one; never constructs, elementals or tier 5; a creature without a class picks the line. The Necropolis's tier 1–2 undead swap to the other line of their tier for 75 % (rounded down, at least 1). An upgrade counts as its base; the result is upgraded when the town has that undead line's upgraded dwelling (ADR-137, ADR-143) | ✅ (ADR-143) |
| Observatory | Academy only: the town sees 24 cells from its centre instead of 10 (ADR-143) | ✅ (ADR-143) |
| Unique buildings, first set (working names) | one per town (ADR-126, ADR-138). "Once" is once per hero per town, given on every visit of an own hero (entering, hired there, a night there, or there when it is built); the record stays with the town. The siege bonus goes to the hero defending the town in a siege (on its entrance or in its garrison); Knowledge lends 10 mana for the battle. Haven **Stables**: the map Stables without the Lancer upgrade; Stronghold **Proving Ring**: +1 Attack once, +1 Attack in sieges; Bestiary **Shell Wall**: +1 Defense / +1 Defense; Academy **Hall of Records**: +1 Knowledge / +1 Knowledge; Inferno **Altar of Brimstone**: +1 Spell Power / +1 Spell Power; Sylvan **Elder Grove**: +1000 experience once / +1 luck; Dungeon **Mana Spring**: mana +75 % of the maximum, once a week per hero / +1 morale. Draft cost 2000 gold, 5 ore, 5 of the town's rare resource, Fort 1 (Stables: town hall 2). More per town: TOWN-12 | ✅ (ADR-138) |

## Tech tree

Arrows point from a requirement to what it unlocks. Each level also needs the level below it.

```mermaid
graph LR
  TH1[Village Hall] --> TH2[Town Hall]
  BS[Blacksmith] --> TH2
  MP1[Marketplace] --> TH2
  MG1[Mage Guild 1] --> TH2
  TH2 --> TH3[City Hall] --> TH4[Capitol]
  TV[Tavern] --> F1[Fort]
  F1 --> TV2[Brotherhood]
  F1 --> DW[Dwellings, every tier]
  F1 --> F2[Citadel]
  F2 --> TH3
  F2 --> F3[Castle]
  F3 --> TH4
  DW -- six of tiers 1–4 --> TH4
  MP1 --> MP2[Resource Silo]
  MG1 --> MG2[Mage Guild 2] --> MG3[Mage Guild 3] --> MG4[Mage Guild 4]
  TH2 --> CV[Caravan]
```

Since every town starts with Village Hall, Fort and Tavern, the shortest way to the Capitol is Blacksmith, Marketplace and
Mage Guild 1 (Town Hall), then Citadel, City Hall and Castle, the six cheapest dwellings the Capitol needs (both of tiers 1 and 2, one each
of tiers 3 and 4), and the Capitol: fourteen days and 39 900 gold, 60 lumber, 50 ore and 1 of each magic resource (the fourteen buildings' costs added
up). Every dwelling needs the Fort (`fort 1` on the `dwelling-*` level-1 rows, ADR-066);
new towns have it, so this only matters for towns a map places without a fort.

## Dwellings

Each playable town has **nine creature lines**: two alternatives at each of tiers 1–4 and one at tier 5, all
upgradeable.

- A town builds **at most 7 of its 9 dwellings**, with **at least one per tier** (ADR-030). A build that would leave a
  tier with no room is refused: with 6 built and tier 3 still empty, only a tier 3 dwelling may be built. So every
  town ends with the tier 5 dwelling, both lines at two tiers and one line at the other two. The two unbuilt lines
  are locked in that town.
- A dwelling's **level 2 is its upgrade**: it sells both the base and the upgraded creature from the same pool, and
  stacks of that line can be upgraded in the town for the price difference.
- **Dwellings need the Fort** (ADR-066), in play and in the editor.
- **Growth**: a new dwelling opens with one week of creatures; every Monday each built dwelling adds its creature's
  weekly growth, owned or not, and unbought creatures accumulate; a growth of 2.5 is 2 in the game's odd weeks and 3 in the even ones
  (ADR-509). The upgrade does not raise growth. The fort raises
  the growth of the town's dwellings (opening week included): **Citadel +50 %, Castle +100 %**, the bonus rounded down
  (growth 1 stays 1 with a Citadel, 2 with a Castle; ADR-066). Map dwellings never get it. The growth numbers in the
  tables below are the base growth.
- Locked-out creatures can still be found in other towns of the same type and in map dwellings (ADR-054).

Every dwelling of a tier costs the same (the `dwelling-1` … `dwelling-5` rows; [why these prices](../design/towns-and-economy.md#building-prices)):

| Tier | Build | Upgrade |
|---|---|---|
| 1 | 500 gold | 1 000 gold |
| 2 | 1 200 gold, lumber 5, ore 5 | 2 000 gold, lumber 5, ore 5 |
| 3 | 2 500 gold, lumber 5, ore 5 | 4 000 gold, lumber 5, ore 5, each magic resource 1 |
| 4 | 5 000 gold, lumber 10, ore 10, each magic resource 1 | 7 500 gold, lumber 10, ore 10, each magic resource 3 |
| 5 | 15 000 gold, lumber 10, ore 10, each magic resource 5 | 20 000 gold, lumber 10, ore 10, each magic resource 8 |

Creature prices below are per creature; full stats are in `creatures.csv`. Each town splits its tier 1–4 lines into **class A** and **class
B**, one of each a tier (the `category` column, ADR-135); an upgrade has its base's class, tier 5 has none. Necromancy uses it.

### Haven

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Footman (18, 55 gold) | Crusader (70 gold) |
| 1 | Pikeman (16, 60 gold) | Guardian (80 gold) |
| 2 | Zealot (9, 185 gold) | Inquisitor (240 gold) |
| 2 | Archer (10, 165 gold) | Marksman (210 gold) |
| 3 | Monk (5, 450 gold) | Priest (580 gold) |
| 3 | Griffin (5, 450 gold) | Royal Griffin (580 gold) |
| 4 | Lancer (2.5, 1 320 gold) | Champion (1 740 gold) |
| 4 | Paladin (2.5, 1 320 gold) | Sacred Warrior (1 740 gold) |
| 5 | Radiant Spirit (1, 3 300 gold, crystal 1) | Seraph (4 300 gold, crystal 2) |

### Sylvan

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Pixie (20, 50 gold) | Sprite (65 gold) |
| 1 | Satyr (16, 60 gold) | Satyr Warrior (80 gold) |
| 2 | Blade Dancer (8, 210 gold) | War Dancer (270 gold) |
| 2 | Hunter (9, 185 gold) | Arcane Archer (240 gold) |
| 3 | Druid (5, 450 gold) | Druid Elder (580 gold) |
| 3 | Pegasus (5, 450 gold) | Silver Pegasus (580 gold) |
| 4 | Moon Doe (2.5, 1 320 gold) | Unicorn (1 740 gold) |
| 4 | Treant (2, 1 650 gold) | Ancient Treant (2 150 gold) |
| 5 | Fire Bird (1, 3 300 gold, mercury 1) | Phoenix (4 300 gold, mercury 2) |

### Academy

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Gremlin (20, 50 gold) | Gremlin Master (65 gold) |
| 1 | Dwarf (15, 65 gold) | Dwarf Defender (85 gold) |
| 2 | Gargoyle (9, 185 gold) | Obsidian Gargoyle (240 gold) |
| 2 | Iron Golem (8, 210 gold) | Animated Armor (270 gold) |
| 3 | Snow Maiden (5, 450 gold) | Enchantress (580 gold) |
| 3 | Sorcerer (5, 450 gold) | Mage (580 gold) |
| 4 | Djinn (2.5, 1 320 gold) | Djinn Sultan (1 740 gold) |
| 4 | Naga (2, 1 650 gold) | Naga Queen (2 150 gold) |
| 5 | Colossus (1, 3 300 gold, mercury 1) | Titan (4 300 gold, mercury 2) |

### Necropolis

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Skeleton (20, 50 gold) | Skeleton Warrior (65 gold) |
| 1 | Zombie (15, 65 gold) | Flesh Golem (85 gold) |
| 2 | Ghoul (9, 185 gold) | Alghoul (240 gold) |
| 2 | Wight (9, 185 gold) | Wraith (240 gold) |
| 3 | Vampire (5, 450 gold) | Vampire Lord (580 gold) |
| 3 | Death Weaver (5, 450 gold) | Fate Weaver (580 gold) |
| 4 | Dark Knight (2.5, 1 320 gold) | Death Knight (1 740 gold) |
| 4 | Lich (2.5, 1 320 gold) | Arch Lich (1 740 gold) |
| 5 | Bone Dragon (1, 3 300 gold, mercury 1) | Ghost Dragon (4 300 gold, mercury 2) |

### Inferno

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Imp (20, 50 gold) | Familiar (65 gold) |
| 1 | Horned Demon (15, 65 gold) | Horned Overseer (85 gold) |
| 2 | Hell Hound (8, 210 gold) | Cerberus (270 gold) |
| 2 | Tormentor (9, 185 gold) | Lacerator (240 gold) |
| 3 | Succubus (5, 450 gold) | Succubus Mistress (580 gold) |
| 3 | Hell Charger (5, 450 gold) | Nightmare (580 gold) |
| 4 | Pit Fiend (2, 1 650 gold) | Pit Lord (2 150 gold) |
| 4 | Juggernaut (2.5, 1 320 gold) | Ravager (1 740 gold) |
| 5 | Devil (1, 3 300 gold, mercury 1) | Arch Devil (4 300 gold, mercury 2) |

### Dungeon

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Troglodyte (18, 55 gold) | Deep Troglodyte (70 gold) |
| 1 | Scout (15, 65 gold) | Stalker (85 gold) |
| 2 | Medusa (8, 210 gold) | Putrid Medusa (270 gold) |
| 2 | Minotaur (8, 210 gold) | Minotaur Guard (270 gold) |
| 3 | Dark Raider (5, 450 gold) | Grim Raider (580 gold) |
| 3 | Shadow Mistress (5, 450 gold) | Shadow Matriarch (580 gold) |
| 4 | Manticore (2.5, 1 320 gold) | Scorpicore (1 740 gold) |
| 4 | Spectator (2.5, 1 320 gold) | Beholder (1 740 gold) |
| 5 | Shadow Horror (1, 3 300 gold, sulfur 1) | Shadow Reaper (4 300 gold, sulfur 2) |

### Stronghold

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Goblin (20, 50 gold) | Hobgoblin (65 gold) |
| 1 | Harpy (15, 65 gold) | Fury (85 gold) |
| 2 | Orc (9, 185 gold) | Orc Berserker (240 gold) |
| 2 | Wolf Rider (8, 210 gold) | Wolf Raider (270 gold) |
| 3 | Centaur (5, 450 gold) | Centaur Warchief (580 gold) |
| 3 | Ogre (5, 450 gold) | Ogre Mage (580 gold) |
| 4 | Roc (2.5, 1 320 gold) | Thunderbird (1 740 gold) |
| 4 | Cyclops (2.5, 1 320 gold) | Cyclops King (1 740 gold) |
| 5 | Behemoth (1, 3 300 gold, crystal 1) | Ancient Behemoth (4 300 gold, crystal 2) |

### Bestiary

| Tier | Creature (growth a week, price) | Upgrade (price) |
|---|---|---|
| 1 | Lizardman (16, 60 gold) | Lizard Warrior (80 gold) |
| 1 | Kappa (15, 65 gold) | Kappa Shaman (85 gold) |
| 2 | Shaman (8, 210 gold) | Witch Doctor (270 gold) |
| 2 | Mantis (9, 185 gold) | Serpent Fly (240 gold) |
| 3 | Basilisk (5, 450 gold) | Greater Basilisk (580 gold) |
| 3 | Owlbear (5, 450 gold) | Elder Owlbear (580 gold) |
| 4 | Gorgon (2.5, 1 320 gold) | Mighty Gorgon (1 740 gold) |
| 4 | Wyvern (2.5, 1 320 gold) | Wyvern Monarch (1 740 gold) |
| 5 | Hydra (1, 3 300 gold, sulfur 1) | Chaos Hydra (4 300 gold, sulfur 2) |

## Open

- The mage guild 4 stays a placeholder (ADR-070). The fort's fortifications only take effect with sieges (before 1.0 since ADR-099; ADR-066).
- The caravan's cost and place in the tree (ADR-054): placeholders, tune after play-testing.
- **Per-town names and costs** (ADR-070, ADR-112): the `town` column is built (ADR-074); the growth buildings and the war lodge have a row
  per town with its own name and rare resource, and Stronghold and Bestiary's town hall and (removed) mage guild rows. The unique
  buildings' first set is ADR-126, more per town: TOWN-12. The Grail buildings (ADR-130, ADR-140): one `grail` row with a name per town, raised only by bringing the
  Grail into the town, never bought.
- The Capitol's income is a placeholder.
- **Growth buildings** (ADR-071, TOWN-1; placeholders, built ADR-112): `growth-1` adds **+5 a week** to tier-1 growth (1000 gold +
  5 lumber, needs a tier-1 dwelling), `growth-2` **+2** to tier-2 (1500 gold + 5 ore + 2 of the town's rare resource, needs a tier-2
  dwelling); each dwelling of the tier gets the bonus (ADR-073). Names: Haven Drill Yard / Cloister of Vigil, Sylvan Moonlit Glade /
  Hunters' Lodge, Academy Workshop Annex / Sculptors' Hall, Necropolis Unearthed Graves / Charnel Pit, Inferno Birthing Pools / Cages of
  Torment, Dungeon Mushroom Rings / Labyrinth, Stronghold Warren / Mess Hall, Bestiary Spawning Pools / Overgrown Thicket.
- **Spell buildings** (ADR-071, MAG-2; built ADR-114): two more buildings add spells of other schools by the magic circle (HoMM4-like,
  ADR-072, MAG-12): one for each of the two schools next to the town's own on the ring, each adding **1 spell per guild level**
  the town has; placeholder cost **2000 gold + 5 of the school's resource** (the rare resource of the school's town: Light crystal,
  Shadow sulfur, the others mercury), needs **mage guild 2**. Names: Chapel of Dawn (Light), Grove of Whispers (Nature), Arcane Archive
  (Arcana), Shadow Library (Shadow), Bone Scriptorium (Death), Brimstone Altar (Chaos); ids `school-<town>`. Each level's spell is picked
  once from the game seed, the town and the school (`MagicRules.SchoolSpells`), not from the game's random numbers. Stronghold and Bestiary get the **war lodge** instead of a mage guild (built ADR-112):
  War Lodge / Hall of Warcries / Drums of the Horde (Bestiary: Totem Circle / Spirit Totems / Elder Totem), priced as the
  guild's levels with half their magic resources (table above); a visiting hero learns the warcries up to its level (Rally, Intimidate, Terror).
