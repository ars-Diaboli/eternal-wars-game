# Decisions: Heroes and skills

**Covers**: Primary stats, skills and levels, specialties, Necromancy, governors, the tavern.

**Current rules**: [docs/design/heroes.md](../../docs/design/heroes.md), [docs/content/skills.md](../../docs/content/skills.md), [docs/content/hero-roster.md](../../docs/content/hero-roster.md). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [048](#adr-048-heroes-skills-and-levels) | Heroes, skills and levels | accepted; superseded by ADR-062 |
| [055](#adr-055-primary-stat-growth) | Primary stat growth | accepted |
| [060](#adr-060-the-tavern-and-hiring-heroes) | The tavern and hiring heroes | accepted; the Tavern's price superseded by ADR-764 |
| [063](#adr-063-governors-complexity-mana-faction-groups-and-siege-ballistics-2026-10-17) | Governors, complexity, mana, faction groups and siege Ballistics (2026-10-17) | accepted |
| [069](#adr-069-skill-rework-necromancy-mana-by-level-one-faction-group-a-second-object-catalogue-2026-10-20) | Skill rework, Necromancy, mana by level, one faction group, a second object catalogue (2026-10-20) | accepted; partly superseded |
| [078](#adr-078-the-skill-rework-necromancy-and-the-necromancy-amplifier-implementation-2026-10-26) | The skill rework, Necromancy and the Necromancy Amplifier (implementation, 2026-10-26) | implemented |
| [081](#adr-081-surrender-the-ais-retreat-returning-heroes-tavern-pools-per-faction-the-brotherhood-price-and-starter-stacks-2026-10-26) | Surrender, the AI's retreat, returning heroes, tavern pools per faction, the Brotherhood price and starter stacks (2026-10-26) | implemented; starter stack superseded by ADR-499 |
| [093](#adr-093-rarer-resource-specialties-necromancy-and-logistics-specialties-2026-10-29) | Rarer resource specialties, Necromancy and Logistics specialties (2026-10-29) | accepted |
| [107](#adr-107-rarer-specialties-the-hero-8-proposals-for-now-2026-10-30) | Rarer specialties: the HERO-8 proposals, for now (2026-10-30) | accepted |
| [298](#adr-298-campaign-heroes-more-varied-portraits-about-a-third-women-owner-2026-11-22) | Campaign heroes, more varied portraits, about a third women (owner, 2026-11-22) | implemented |
| [303](#adr-303-academy-heroes-three-dwarves-five-djinn-a-naga-and-a-golem-owner-adr-298-2026-11-22) | Academy heroes: three dwarves, five djinn, a naga and a golem (owner, ADR-298, 2026-11-22) | implemented |
| [305](#adr-305-dungeon-heroes-four-minotaurs-three-troglodytes-a-medusa-and-two-humans-owner-adr-298-adr-303-2026-11-23) | Dungeon heroes: four minotaurs, three troglodytes, a medusa and two humans (owner, ADR-298, ADR-303, 2026-11-23) | implemented; partly superseded by ADR-413 |
| [307](#adr-307-necropolis-heroes-three-humans-four-liches-six-vampires-a-ghost-a-wraith-and-five-other-dead-owner-adr-298-adr-303-2026-11-23) | Necropolis heroes: three humans, four liches, six vampires, a ghost, a wraith and five other dead (owner, ADR-298, ADR-303, 2026-11-23) | implemented |
| [407](#adr-407-the-hero-and-exchange-screens-the-owners-answers-to-hxs-1--hxs-12-dismissing-a-hero-artifact-rarity-tints-owner-2026-11-28) | The hero and exchange screens: the owner's answers to HXS-1 … HXS-12, dismissing a hero, artifact rarity tints (owner, 2026-11-28) | accepted |
| [410](#adr-410-dragon-utopia-heroes-five-dragons-two-humans-and-a-dwarf-owner-adr-298-2026-11-28) | Dragon Utopia heroes: five dragons, two humans and a dwarf (owner, ADR-298, 2026-11-28) | accepted |
| [411](#adr-411-conflux-heroes-seven-elementals-one-of-each-kind-and-a-djinn-owner-adr-298-2026-11-28) | Conflux heroes: seven elementals, one of each kind, and a djinn (owner, ADR-298, 2026-11-28) | accepted |
| [412](#adr-412-stronghold-heroes-six-orcs-six-humans-two-goblins-two-centaurs-two-ogres-a-harpy-and-a-cyclops-owner-adr-298-adr-303-2026-11-28) | Stronghold heroes: six orcs, six humans, two goblins, two centaurs, two ogres, a harpy and a cyclops (owner, ADR-298, ADR-303, 2026-11-28) | accepted |
| [413](#adr-413-dungeon-heroes-troglodytes-as-eyeless-cave-folk-male-minotaurs-four-women-owner-adr-305-2026-11-28) | Dungeon heroes: troglodytes as eyeless cave-folk, male minotaurs, four women (owner, ADR-305, 2026-11-28) | accepted |
| [476](#adr-476-swamp-bestiary-heroes-nine-male-lizardfolk-a-minotaur-an-elf-ranger-and-nine-humans-dragon-utopias-dragons-all-male-owner-adr-410-2026-12-04) | Swamp Bestiary heroes: nine male lizardfolk, a minotaur, an elf ranger and nine humans; Dragon Utopia's dragons all male (owner, ADR-410, 2026-12-04) | accepted |
| [477](#adr-477-hero-portraits-carry-no-spell-effects-no-fireballs-sparks-motes-smoke-or-floating-things-belzra-redrafted-ishara-without-horns-owner-2026-12-04) | Hero portraits carry no spell effects: no fireballs, sparks, motes, smoke or floating things; Belzra redrafted, Ishara without horns (owner, 2026-12-04) | accepted |
| [499](#adr-499-starter-armies-of-equal-worth-the-preferred-creature-for-half-the-towns-tier-1-creature-for-the-rest-owner-adr-081-2026-12-06) | Starter armies of equal worth: the preferred creature for half, the town's tier-1 creature for the rest (owner, ADR-081, 2026-12-06) | implemented |
| [510](#adr-510-a-mage-whose-specialty-is-its-schools-attunement-starts-with-its-schools-magic-and-that-attunement-no-other-skill-owner-adr-114-2026-12-06) | A mage whose specialty is its school's attunement starts with its school's magic and that attunement, no other skill (owner, ADR-114, 2026-12-06) | implemented |
| [511](#adr-511-every-mage-with-a-spell-book-starts-with-one-spell-its-specialty-spell-else-a-level-1-spell-of-its-school-chosen-for-it-owner-adr-071-2026-12-06) | Every mage with a spell book starts with one spell: its specialty spell, else a level-1 spell of its school chosen for it (owner, ADR-071, 2026-12-06) | implemented |
| [518](#adr-518-the-owners-preferred-creatures-lines-swapped-among-havens-and-dungeons-heroes-sesha-and-valeska-rune-swapped-and-campaign-heroes-free-to-prefer-another-line-than-the-hero-they-copy-owner-adr-048-adr-298-2026-12-07) | The owner's preferred creatures: lines swapped among Haven's and Dungeon's heroes, Sesha and Valeska Rune swapped, and campaign heroes free to prefer another line than the hero they copy (owner, ADR-048, ADR-298, 2026-12-07) | implemented |
| [864](#adr-864-conflux-uses-magic-heroes-and-dragon-utopia-uses-might-heroes-2026-12-30) | Conflux uses Magic heroes and Dragon Utopia uses Might heroes (2026-12-30) | implemented |


### ADR-048: Heroes, skills and levels
**Status**: accepted (2026-10-16), from [ideas.md](../ideas.md); numbers are a draft; Treasury numbers superseded by ADR-062;
Stewardship (governors), attunement and the schools by ADR-063. Note: the rival schools in code are the sworn-enemy pairs of
`BuiltInSkills.Rivals` (`Skills.cs`; two per school town, none for Stronghold and Swamp Bestiary), not the lore ring
- **Roster**: every playable town has **16 heroes**, a **mage** and a **warrior** for each of its eight tier 1–4
  creature lines, which is that hero's **preferred creature**. The preferred line (base and upgrade) gets a **flat
  +2 Attack, +2 Defense and +1 battlefield speed** (user decision). Each hero also has a HoMM3-style **specialty**: a
  skill, a spell or a daily resource. The roster is a table like the creatures, `data/heroes.csv` (`HeroTable`,
  embedded as `HeroCatalog.Default`, read by the apps at start-up, `--heroes=` overrides; ADR-044 conventions). Map
  heroes may name a roster entry (`type`, map format v5) and take its identity, stats and starting skills.
- **Skills** (HoMM4-like): **groups of three skills**, **10 points** to learn a group fully (usually 4/3/3; magic 4/4/2);
  a hero learns **at most 6 groups**. Levels are **Basic, Advanced, Expert, Master** (3-level skills stop at Expert).
  Groups: offense (melee, archery, a third skill to decide), defense (armor, spell resistance, a third to decide),
  estates (treasury: gold; prospecting: other resources; stewardship: cheaper costs in the hero's town), pathfinding
  (logistics: movement; pathfinding: terrain penalty; troop management: army map speed), tactics (tactics: battlefield
  width; deployment: rearrange troops before battle; drill: battlefield speed), and the eight schools (ADR-047). The
  Tactics skill of ADR-033 is now `tactics.tactics`; maps keep loading their old `tactics` field.
- **Levels**: HoMM3's experience table (+20 % per level after 12). Each level gives **one skill point**: the player
  picks one of **three offered skills** (`LevelUpDecision`, `ChooseSkillCommand`). Offers are weighted by class
  (mages towards their own school, warriors towards the general groups, skills already started ×3) and drawn from the
  game RNG. A **rival town's school** (the lore ring) is offered in only **5 %** of level-ups (user decision), the one
  rule effect of rivalries (an exception to ADR-029, which is about combat). Choices happen in the owner's turn; a hero
  that levels up during another player's turn chooses when its owner's turn starts; computer players take the first
  offer. Primary stat growth per level: ADR-055.
- **Effects now** (`SkillEffects`): melee +10 % per level, archery +10/25/50 %, armor −5 % damage taken per level,
  treasury +100/200/350/500 gold a day, prospecting +1/+2 lumber and ore (Expert also one of each rare resource),
  logistics +10 % movement per level, pathfinding −25/50/75 % of the terrain penalty, troop management +1 army map speed
  per level, drill +1 battlefield speed per level, resource specialties pay daily (`HeroIncome`). Not implemented
  yet: stewardship (towns exist now; it is a Phase 3 roadmap item), skill specialties; waiting for magic or a
  deployment step: spell resistance, deployment, the school skills, spell specialties.

### ADR-055: Primary stat growth
**Status**: accepted (2026-10-16), answers the former open question 8 (user decision: HoMM3-style, odds by class); odds and
starting values are a draft; Knowledge sets mana (ADR-063)
- Heroes have four primary stats: **Attack**, **Defense**, **Spell Power** and **Knowledge**. Spell Power and Knowledge
  are new (`Hero.SpellPower`, `Hero.Knowledge`); they do nothing until magic (Phase 5: spell strength and mana).
- **Every level-up raises one primary stat by 1**, besides the skill point (ADR-048). The stat is drawn from the game
  RNG with odds by class (`StatGrowth`), one table for levels 2–9 and one from level 10:

  | Class | Levels 2–9 (A / D / SP / K) | Levels 10+ |
  |---|---|---|
  | Warrior | 35 / 45 / 10 / 10 % | 30 / 30 / 20 / 20 % |
  | Mage | 10 / 10 / 40 / 40 % | 20 / 20 / 30 / 30 % |

  HoMM3 has one table per hero class of every town; ours has one per class for now, and may get per-town tables.
- The stat is rolled together with the skill offers, so the level-up prompt shows it ("+1 Attack. Choose a skill")
  (`LevelUpDecision.Stat`); `HeroLeveledUp` carries the stat and its new value. Computer heroes get theirs too.
- **Starting values** (`data/heroes.csv`, new columns `spell_power` and `knowledge`): every roster hero has 5 points;
  warriors keep their 2/1 or 1/2 Attack/Defense and get 1/1, mages get 3/2 (with 0/0) or 2/2 (with 0/1).
- Map format **v8**: map heroes may set `spellPower` and `knowledge` (omitted = 0 for custom heroes, the roster's values
  for roster heroes); the editor inspector edits them. The state digest includes all four stats.

### ADR-060: The tavern and hiring heroes
**Status**: accepted (2026-10-16), from user decisions on who a tavern offers; cost, upgrade price, limit and placement
are drafts; the Brotherhood's price superseded by ADR-070, the Tavern's by ADR-764
- **Tavern levels**: the tavern is an upgradeable building (`data/buildings.csv`): **Tavern** (750 gold, 5 lumber; every
  new town has it) offers **2** heroes, **Brotherhood** (2000 gold, 5 lumber, 5 ore, needs the fort) offers **4**.
- **Ranks** (`TavernRules`): the six main towns sit on the **ring of towns** (user decision, [lore.md](../../docs/content/lore.md)): Sylvan, Haven,
  Academy, Dungeon, Necropolis, Inferno, and back to Sylvan. For a town, a hero is **0 native**, **1 adjacent** (the
  town's two ring neighbours: Sylvan: Inferno, Haven; Haven: Sylvan, Academy; Academy: Haven, Dungeon; Dungeon: Academy,
  Necropolis; Necropolis: Dungeon, Inferno; Inferno: Necropolis, Sylvan), **2 not opposing** (the two towns two steps
  away, Stronghold and Swamp Bestiary) or **3 opposing** (the town across the ring, user decision: Sylvan–Dungeon,
  Academy–Inferno, Haven–Necropolis). The pool order is that order. The first version of this ADR used another ring
  (the sworn-enemy ring) and was corrected by the user.
- **Slots**: basic = native + adjacent; upgraded = native, native, adjacent, not opposing. Opposing heroes come last,
  only when nothing else is left. A slot with nobody left in its rank takes the next ranks, then the earlier ones.
- **Stronghold and Swamp Bestiary** (user decision) have no ring: rank 0 native, **1 warriors of the other towns**, 2 all
  other heroes. Basic = native + warrior (our reading); upgraded = 2 native + 2 warriors.
- **The pool is per player and weekly**: `TavernRules.PoolOrder` shuffles the roster from the game seed, the player and the
  week, so every player sees other heroes, the offers change every Monday, and nothing is stored or drawn from the
  game's random numbers. A hero on the map (anyone's) is not offered; a defeated or retreated hero is back in the pool.
  Hiring lets the next hero of that rank step forward; there is no empty slot until Monday.
- **Hiring** (`HireHeroCommand`, `TownService.HireHero`): the owner's turn, an own town with a tavern, a hero the town
  offers now, **2500 gold**, the entrance free, at most **8 heroes** per player. The hero stands at the entrance with its
  roster stats and skills, no army, full movement. Heroes get ids never used before (`NextUnusedHeroId`).
  `HeroHired(Town, Hero, Definition)` is published; visibility reacts to it.
- **UI**: the town panel lists the offers with a hire button (and why a hire is refused).
- **AI**: it hires the best offer (warriors first) while it has fewer heroes than one more than its towns, at most four, and
  the gold beyond what it saves for a building allows; the new hero is the town's visiting hero, so recruits go to it.
- Open: the draft numbers, whether surrender comes with taverns (ADR-038), per-town pools, hiring when an own hero stands
  at the entrance, and hero level or starter stacks for hired heroes.

### ADR-063: Governors, complexity, mana, faction groups and siege Ballistics (2026-10-17)
**Status**: accepted (2026-10-17)
Supersedes parts of ADR-047 (eight schools), ADR-048 (Stewardship, attunement) and ADR-056 (Ballistics). Numbers are drafts.

- **Governors and Stewardship**: a hero with Stewardship can be appointed governor of an own town (`AppointGovernorCommand`,
  `DismissGovernorCommand`, event `GovernorChanged`); a hero governs one town, appointing it elsewhere moves it. The
  assignment persists while the hero roams; it is void when the hero is gone, changes owner or loses the skill
  (`StewardshipRules.GovernorOf`), and is cleared when the town is captured. A visiting own hero with the skill becomes
  governor of a governor-less town by itself (on arrival and at the start of the owner's turn) unless it governs
  another. Stewardship applies only to a town with a governor: buildings **5 / 10 / 15 %** cheaper, creatures
  **10 / 15 / 20 %** cheaper (recruiting and upgrading; rounded up per resource). Map dwellings use the recruiting hero's own level and caravans the
  destination town's governor (ADR-054). Not built yet: marketplace trading (a governed town values resources at **150 %**,
  `StewardshipRules.MarketplaceValuePercent`).
- **Complexity** (`GameOptions.Complexity`, null = the map's own resources): Beginner, Easy, Normal, Hard, Expert. At the
  start of the game every player gets `StartingResources.For(level)`: 10000 gold with 30 lumber, 30 ore and 10 of each rare
  resource; 7500, 20, 20, 6; 5000, 15, 15, 3; 3500, 12, 12, 1; Expert 2500 gold, 10 lumber, 10 ore, no rares (the
  designer's hardest set; the other four are guesses to tune). Chosen on the new-game screen; saved in replays.
- **Mana** (`ManaRules`, `Hero.Mana`): the pool is **10 x Knowledge** plus attunement; every day at the start of the owner's turn a hero
  regains **ceil(Knowledge / 10)** plus attunement (`HeroManaRestored`, only when the pool is not full); a spell costs its base
  minus attunement but never less than **25 % of the base, rounded up**. A hero that never spent mana has a full pool.
  Casting waits for Phase 5.
- **School attunement** (the second skill of each of the six schools, 4 levels):

  | Schools | Max mana | Mana a day | Spell cost |
  |---|---|---|---|
  | Arcana, Chaos | +12 / 25 / 37 / 50 | +1 / 2 / 3 / 4 | - |
  | Light, Death | - | +3 / 6 / 9 / 12 | -1 / 2 / 3 / 4 |
  | Nature, Shadow | +5 / 10 / 15 / 20 | +2 / 4 / 6 / 8 | - |

  Several attunements add up.
- **Stronghold and Swamp Bestiary have no magic school**: six schools remain. Each has a faction ability group instead,
  **Rage** (`rage`, Stronghold) and **Adrenaline** (`adrenaline`, Swamp Bestiary): three placeholder skills each
  (`rage.first/second/third`, 4 + 3 + 3 points) with no effect; the mechanics (stacks of rage / adrenaline or other
  faction abilities) are open. Only heroes of the town are offered them; their roster mages start with `.first`, and their
  former spell specialties are `skill rage.first` / `skill adrenaline.first` for now. The Shamanism and Primal spells in
  [spells.md](../../docs/content/spells.md) are drafts waiting to be reused as faction abilities.
- **Ballistics in sieges** (rules in `WarMachines`; fortifications and sieges do not exist yet, so nothing calls them in battle):
  without the skill the offensive machine **fires by itself, only at fortifications**; **Basic** gives control of it; **Advanced**
  lets it also target troops (and fields it in regular battles, as ADR-056 had it) and fires a second shot at an automatically
  chosen target when the first destroyed its structure; **Expert** never misses a fortification (otherwise 2 of 3 shots hit)
  and keeps the +25 % damage against troops; **Master** does **2-3** structure damage instead of 1-2 (and +50 % against troops).
  A fully upgraded fortification's defence structures have **3** hit points. Placeholder formulas.

### ADR-069: Skill rework, Necromancy, mana by level, one faction group, a second object catalogue (2026-10-20)
**Status**: accepted as a design (2026-10-20), user notes in `ideas.md`; **nothing implemented**. Numbers are drafts. Supersedes parts of ADR-048 (skill
numbers and groups), ADR-063 (attunement table, the Adrenaline group), ADR-067 (Leadership and Alertness ids and numbers, the faction spell resistance) and
ADR-038 (the ranged half-damage rule, if CMB-6 says so). Open points: HERO-4, HERO-6, HERO-7, CMB-6, MAG-7, MAG-8, TOWN-6, MAP-15 … MAP-24 in `open-questions.md`.
- **Skill groups** (every group keeps three skills and 4 + 3 + 3 points; the Master skill is the 4-point one):

  | Group | Skills (max level: Basic / Advanced / Expert / Master) |
  |---|---|
  | Offense | Melee (Master: +9 / 16 / 23 / 30 % melee damage), Archery (Expert: +15 / 25 / 35 % ranged damage), **Marksmanship** (new, Expert: ranged penalty −1/4 / −1/2 / −3/4) |
  | Defense | Armor (unchanged), Spell resistance (Expert: −10 / 15 / 20 % to hostile spells' damage or duration, Phase 5), **Leadership** (moved here from Offense, +1 / 2 / 3 morale) |
  | Pathfinding | **Pathfinding** (now Master: −25 / 50 / 75 / 100 % of the non-native penalty), **Logistics** (now Expert: +10 / 20 / 30 % movement), **Scouting** (new, Expert: +2 / 4 / 6 sight radius); Troop management is dropped |
  | Tactics | **War Tempo** (Drill renamed, Master: +1 / 2 / 3 / 4 battlefield speed), **Tactics** (Expert: Basic rearranges troops before battle; Advanced also chooses width 30 or 32; Expert 28–34; the deployment zone is 4 / 5 / 6 cells deep), **Alertness** (moved here from Defense, working title, Expert: **+1 / 2 / 3 initiative**, flat instead of percent) |

  - The Deployment skill is merged into Tactics. Tactics Basic no longer chooses a width (it was 30 / 32); Advanced loses 28.
  - **Distance penalty for ranged attacks**: every 10 cells of distance add a **1/8 ranged penalty**. How it meets cover and the 15-cell half-damage rule
    (ADR-038), and what Marksmanship reduces, is CMB-6.
  - Skill ids: `offense.marksmanship`, `defense.leadership`, `pathfinding.scouting`, `tactics.wartempo`, `tactics.alert`; the rest keep theirs. How older maps
    and saved games with `offense.third`, `defense.third`, `tactics.drill`, `tactics.deployment`, `pathfinding.troops` and `adrenaline.*` load is HERO-6.
- **Attunement** (replaces the ADR-063 table; several add up):

  | Schools | Max mana | Mana a day | Spell cost |
  |---|---|---|---|
  | Arcana, Chaos | +10 / 20 / 30 / 40 | +1 / 2 / 3 / 4 | – |
  | Light | – | +2 / 4 / 6 / 8 | −1 / 2 / 3 / 4 |
  | Death | – | +2 / 4 / 6 / 8 | – (Necromancy instead) |
  | Nature, Shadow | +5 / 10 / 15 / 20 | +2 / 4 / 6 / 8 | – |

- **Mana by level**: the pool also grows by **10 × ⌈level / 10⌉** (+10 at levels 1–10, +20 at 11–20, …).
- **Necromancy** (Death attunement): after a **victory**, 5 / 10 / 15 / 20 % (Basic … Master) of the **value of the enemy creatures slain** comes back as undead
  in the hero's army. The attunement level caps the undead tier and maps enemy tiers to it:

  | Level | Undead raised | Enemy tier → undead tier |
  |---|---|---|
  | Basic | tier 1 | all → 1 (tier-1 lines in random proportion) |
  | Advanced | tiers 1–2 | 1–3 → 1, 4–5 → 2 |
  | Expert | tiers 1–3 | 1–2 → 1, 3–4 → 2, 5 → 3 |
  | Master | tiers 1–4 | 1–2 → 1, 3 → 2, 4 → 3, 5 → 4 |

  - **Necromancy Amplifier**, a Necropolis building: +5 % Necromancy for **every hero of its owner** that has the skill (10 / 15 / 20 / 25 %); a second amplifier
    adds nothing. It would be the first town-specific building (TOWN-3). Details: MAG-7, TOWN-6.
- **Faction group**: Primal Fury is the group of **both Stronghold and Swamp Bestiary**; **Adrenaline is dropped** (answers most of HERO-2). Its skills:
  Blood Rage (unchanged), Warcry (working names "Warcry / Spiritual Totems", unchanged), and **Interference** (replaces the faction spell resistance, `rage.third`):
  the enemy hero's spells have −2 / −4 / −6 Spell Power and cost +1 / +2 / +2 mana (Phase 5). The group is for the towns' **mage** heroes; their **warrior**
  heroes start with the **Offense** group (HERO-7).
- **Second object catalogue** (the owner's list, written out in [adventure-map.md](../../docs/design/adventure-map.md)):
  - Loot: Mage's Chest (minor artifacts).
  - Utilities: Window and Eye of the Magi, Tavern, Portal, One-Way Portal (both exist as monoliths, ADR-026), Garrison, Keymaster's Tent with border guards
    and gates (RMG-11).
  - Deposits that become mines after paying: Wood Pile → Sawmill, Ore Deposit → Ore Pit, Gold Vein → Gold Mine, Crystal Vein → Crystal Mine, Cinnabar Deposit
    → Alchemist's Lab.
  - Creature banks: Ruins with orcs (the name is taken, MAP-22), Lair (evil eyes), Keep (crossbowmen and pikemen), Hideout (bandits), Forest Glen (wolves),
    Dragon City (Black Dragons).
  - Magic: Mana Vortex (doubles the maximum mana), Fountain of Magic (restores 50 %), Shrines of levels 1–3 (teach a spell; Phase 5).
  - Buffs: Clover Field (+1 luck), Rainbow (+2 luck), Rally Flag (+400 movement today, +1 luck and morale) for the next battle.
  - Power-ups: Dream Teacher (500 XP, +500 for each other Dream Teacher the hero visited; once per hero), Training Grounds (+1 Attack), Marletto Tower
    (+1 Defense), Star Axis (+1 Spell Power), Garden of Revelation (+1 Knowledge), once per hero.

### ADR-078: The skill rework, Necromancy and the Necromancy Amplifier (implementation, 2026-10-26)
**Status**: implemented (2026-10-26). Carries out ADR-069's skill rework with ADR-070's distance penalty, ADR-072's details (HERO-1 … HERO-7,
MAG-7 … MAG-10, CMB-6, TOWN-6) and ADR-073's Primal Fury mage odds; choices those ADRs left open are recorded here.

- **Ids** (HERO-6): `BuiltInSkills.Renamed` maps `offense.third` → `defense.leadership`, `defense.third` → `tactics.alert`, `tactics.drill` →
  `tactics.wartempo`, `tactics.deployment` → `tactics.tactics`, `pathfinding.troops` → `pathfinding.scouting` and `adrenaline.*` → `rage.*`.
  `Resolve`/`Migrate` apply it wherever skills are read: hero skills, the hero table (skills and specialties), map and save heroes, artifact
  effects and `ChooseSkillCommand` in old replays. A level above the new maximum drops to it; two old skills that became one keep the higher
  level. No map format bump. `heroes.csv` uses the new ids.
- **Groups**: 13 (six general, six schools, Primal Fury). `SkillGroup.Factions` lists the towns of a faction group (`BelongsTo`); Primal Fury
  belongs to Stronghold and Swamp Bestiary and weighs 6 in the offers for mages and warriors alike. Rivals: one arch-rival per town (HERO-3).
- **Numbers**: Melee 9/16/23/30 %, Archery 15/25/35 %, Pathfinding −25 % a level up to Master, Logistics 10/20/30 % up to Expert, Alertness
  +1/2/3 initiative added to the creature's before the warcry percentages, Tactics width only from Advanced (30/32; Expert 28–34). Troop
  management is gone without a replacement effect.
- **Scouting**: `Hero.ScoutingRadius` is the base radius (5, or what maps and artifacts set) plus 2/4/6. `VisibilityService` reveals the wider
  circle on `HeroLeveledUp` for Scouting *(choice made here: at once, not at the next step)*.
- **Ranged penalty** (CMB-6): `BattleGrid.RangedPenaltyEighths` = distance (cells between the footprints / 10, none for machines) + cover −
  Marksmanship (2/4/6 eighths, not below 0); above 7/8 there is no shot (`BattleState.MaxRangedPenaltyEighths`). A shot deals (8 − penalty)/8;
  `HitModifiers.PenaltyEighths` replaces `CoverEighths`, and the 15-cell halving (`LongRange`) is gone.
- **Primal Fury**: Interference (`rage.third`) carries the Spell Power penalty and the +1/2/3 spell cost (`HeroBattleBonuses.EnemySpellCostPenalty`),
  data until casting. Primal Fury mages roll 25/25/25/25 at every level (`StatGrowth.Odds` takes the hero's town). Their Spell Power does not
  strengthen Blood Rage and warcries yet (no numbers; roadmap). Roster: Stronghold warriors Urzog, Kragash and Shara now start with Melee
  instead of Armor or Tactics; Swamp Bestiary warriors Ssarkh, Mudjaw and Oszrak with Armor, Brakkis with Leadership and Ylsa with Spell
  resistance *(choices made here: one starting skill swapped, the specialty kept)*.
- **Mana**: the ADR-069 attunement table; `ManaRules.LevelMana` = 10 × ⌈level / 10⌉ added to the maximum only (MAG-8).
- **Necromancy** (`NecromancyRules`, applied in `BattleService.Finish`): only after the enemy was **defeated** (heroes and neutral guards); not
  when it retreated *(choice made here; surrender does not exist yet)*. Order: `BattleEnded`, the survivors' `ArmyChanged`, then the raised
  undead (`ArmyChanged` and `UndeadRaised(Hero, Raised)`), then `HeroExperienceGained` and level-ups. The random split of a tier between its two
  lines is 0–100 % in whole percent (one game-RNG draw per tier). `UndeadRaised` lists what joined, with the upgrade id where 3/4 went to an
  upgraded stack; nothing is published when nothing joined.
- **Necromancy screen**: `BattleHud` keeps the last `UndeadRaised` text; "Return to the map" (Enter) first shows it on the result panel, then
  closes the battle. Not run in Godot yet.
- **Necromancy Amplifier**: the first town row in `buildings.csv` (`necromancy-amplifier`, Necropolis, 1500 gold + 5 mercury, mage guild 1).
  `NecromancyRules.IsAmplified` asks whether the player owns any town with it, so a captured one helps its new owner.
- **AI**: computer heroes take Necromancy (Death attunement) whenever a level-up offers it, otherwise the first offer
  (`SkillOffers.ComputerChoice`) *(choice made here; how much the AI should value other skills is AI tuning)*.
- Tests: `SkillReworkTests`, `NecromancyTests` and updated battle, mana and progression tests; `sim selftest` passes with a new digest.

### ADR-081: Surrender, the AI's retreat, returning heroes, tavern pools per faction, the Brotherhood price and starter stacks (2026-10-26)
**Status**: implemented (2026-10-26); the starter stack superseded by ADR-499. Builds the ADR-070 / ADR-072 tavern and surrender answers (CMB-1, MAP-17 / TOWN-4 town taverns,
TOWN-7, TOWN-8); the map tavern stays with the second catalogue. Choices made here are marked *(choice)*; numbers are drafts.

- **Surrender** (`BattleSurrenderCommand`, `BattleService.Surrender`, `SurrenderRules`): during the fight, a side with a hero facing a
  player (a hero or an owned town's garrison, never neutrals) pays **half the gold cost of its surviving creatures**, rounded up (war
  machines free), **to the other player** *(choice, as HoMM3)*; refused without the gold. `HeroSurrendered(Hero, Owner, To, Gold)`, then
  `BattleEnded` with the new reason `Surrendered`. The winner gets the experience for what it killed, no hero bonus and no loot; the
  hero keeps its surviving creatures and machines.
- **Returning heroes** *(choice: HoMM3, needed for surrender to differ from a retreat)*: a roster hero that **retreats or surrenders** is not
  lost: it waits off the map (`GameState.RetiredHeroes`) as it was (level, experience, skills, artifacts, surviving machines; the army only
  after a surrender) and stops governing. Its player's taverns offer it **first**, in every town of the player, until it is hired; other
  players never see it. Hiring it (2500 gold) brings back the same hero with the same id. It does not count towards the hero limit; a
  defeated player's waiting heroes go back to the roster. Heroes made in the map editor without a roster entry still just leave.
  `HeroDefeated.Retreated` is true for both. Saves are replays; the digest lists waiting heroes only when there are any.
- **The AI retreats** (ADR-070): a computer player's hero, when one of its units is to act, gives the battle up once its army is worth
  **20 % of the enemy's or less** (creature value, machines excluded; `SurrenderRules.RetreatBelowShare`, tuning). Quick combat never
  retreats for a person; the AI's estimate fights go to the end (`BattleService.AiMayRetreat`). The AI does not surrender, and it hires
  its own returning heroes first.
- **Tavern pools** (ADR-070, TOWN-7): the weekly shuffle is per player **and town faction** (`TavernRules.PoolOrder(state, player,
  town)`), so the player's towns of one faction show the same offers and other factions their own. Basic tavern 1 native + 1 adjacent (from
  either ring neighbour, by the shuffle); the **Brotherhood 2 native + 2 adjacent** (`TavernRules.Slots`), for Stronghold and Swamp
  Bestiary 2 native + 2 warriors as before. Ranks with nobody left still fall through.
- **Brotherhood** costs **1000 gold + 5 ore** (`buildings.csv`).
- **Starter stack** (MAP-17): a hired hero with an empty army gets **one week's growth of its preferred creature** (`TavernRules.StarterStack`,
  placeholder *(choice)*); a returning hero that kept its army gets none. Freed prisoners get none.
- **Hero limit** (TOWN-8): prisoners never counted (they are objects); heroes in a town's garrison do not exist yet (no garrison hero
  slot), so that part waits for them. Waiting heroes do not count.
- UI: a "Surrender (N gold)" button in the battle HUD with the refusal as tooltip (S in the 2D harness); the result screen names a
  surrender; the town panel marks a returning hero with its level and "with its army" (not run in Godot yet).
- Tests: `SurrenderTests`, `TavernTests`.

### ADR-093: Rarer resource specialties, Necromancy and Logistics specialties (2026-10-29)
**Status**: accepted as a design (2026-10-29), owner notes in `ideas.md`; **nothing implemented**. The open points were HERO-8, answered
in ADR-107 (the proposals, for now). Changes the roster template (ADR-048) and the specialty table in `skills.md`.

- **Resource specialties become rare**: across the whole roster, **4 heroes** give **+350 gold a day** (picked at random, no two of one
  faction) and **6 heroes** give **+1 of a rare resource a day** (no two of one faction): 2 sulfur, 2 crystal, 2 mercury.
- **Necromancy specialty**: **2 heroes**, one mage and one warrior, raise a **flat +5 %** more with Necromancy.
- **Logistics specialty**: **2 heroes**, picked at random, move a **flat +10 %** farther.
- Today the roster template gives every town the same specialties: 3 heroes with +350 gold (24 in all), one each with +2 ore, +2 lumber and
  +1 mercury (8 each), 1 Logistics specialist (+5 % per level, 8 in all) and the Necropolis mages' Death attunement specialty (Necromancy's
  specialty effect is not built). What happens to the heroes that lose their specialty, and whether the flat bonuses replace the per-level
  ones, is HERO-8.
- Fits the core as it is: `HeroSpecialty` already has resource specialties (`HeroIncome`) and skill specialties; the change is mostly the table
  `heroes.csv`, plus a flat amount for a skill specialty (`HeroSpecialty.Amount`) and the Necromancy effect.

### ADR-107: Rarer specialties: the HERO-8 proposals, for now (2026-10-30)
**Status**: accepted for now (2026-10-30): the owner's answer to HERO-8 (ADR-093) is "use the proposals for now", so they may still change
once the roster is play-tested. **Nothing implemented.**

- **The whole roster** (a): ADR-093's numbers are for all 128 heroes and replace today's 48 resource specialists and 8 Logistics
  specialists: 4 heroes with +350 gold a day, 6 with +1 rare resource a day (2 sulfur, 2 crystal, 2 mercury), 2 Necromancy and 2 Logistics
  specialists.
- **No ore or lumber specialists** (b): their mines are common.
- **Heroes that lose their specialty** (c; about 50): get a specialty in their **first starting skill** (+5 % per hero level); its effect is
  built where it is missing (Armor, Treasury, War Tempo, …).
- **Drawn once** (d) into `heroes.csv` with a fixed seed (the same heroes every game), and listed in `hero-roster.md`.
- **Factions** (e): no two gold heroes and no two rare-resource heroes of one town, but a town may have one of each; all eight towns take
  part; any class.
- **Necromancy** (f): both specialists are Necropolis heroes: the mage slot that has Death attunement as its specialty today, and a warrior.
  **+5 points on top of the skill** (Basic 5 → 10 % … Master 20 → 25 %), stacking with the Necromancy Amplifier; only with the skill.
- **Logistics** (g): a flat **+10 % movement on land**, even without the Logistics skill. The other skill specialties (Melee, Archery,
  Tactics, the attunements) keep +5 % per hero level.

### ADR-298: Campaign heroes, more varied portraits, about a third women (owner, 2026-11-22)
**Status**: implemented.

- **Owner**, on the first Haven portraits: the women's faces were identical apart from the hair; every hero should differ in face,
  clothing style and colour, not all in armour and armour of different makes; no town colour scheme for clothing; a closer crop with
  less shoulder; no books, staves or vials. Fewer women: 5–8 of a town's 20 heroes, about a third. Four more heroes per town for
  campaigns, off in standard games, with specialties copied from existing heroes; eight each for Conflux and Dragon Utopia.
- **Campaign heroes**: a `campaign` column in `heroes.csv` (`yes` or empty, `HeroDefinition.Campaign`). Random draws use
  `HeroCatalog.Standard` (every hero but these): the tavern pool, the second-hand tavern, hero placeholders, random prisons, the
  generator's random start hero and the new-game hero list. A map or campaign brings one into play by placing it (a hero, a prison,
  Give hero, a carried hero). The one-mage-one-warrior-per-line check counts standard heroes only.
- **Roster**: 4 campaign heroes per playable town and 8 each for Conflux and Dragon Utopia (towns still not playable), 48 in all; each
  copies one standard hero's specialty, starting skills and stats, and in a playable town its preferred line too; the Conflux and
  Dragon Utopia heroes prefer a line of their own town and keep the copied hero's magic school.
- **Women**: 14 heroes of the first roster become men with new names and ids (`haven.brenna` → `haven.bertram`, the full list in
  [hero-roster.md](../../docs/content/hero-roster.md)); each town has 5 women among its 16 standard heroes and 6 or 7 among its 20.
  Old maps and saves that name a renamed id no longer find that hero. Generator version 13 (draws are ordered by id), maps re-pinned.
- **Portraits** ([hero-town-icon-prompts.md](../../docs/content/prompts/hero-town-icon-prompts.md)): close crop from the top of the head
  to the collarbones; the creature sheets' high-contrast light (ADR-289); every cell names face shape, nose, eyes, age, skin, hair and
  the hero's own clothes and colours; nothing held; the town looks no longer set clothing colours; the negative prompt adds identical
  faces, matching outfits, hands and props. Five sheets per playable town (the fifth its campaign heroes), two each for Conflux and
  Dragon Utopia: regenerate every hero sheet.
- Tests: `CampaignHeroTests`; the roster tests count standard heroes.

### ADR-303: Academy heroes: three dwarves, five djinn, a naga and a golem (owner, ADR-298, 2026-11-22)
**Status**: implemented.

- **Owner**: not all of the Academy's heroes should be human, as in the classic game; four dwarves, five djinn and one golem.
- **Dwarves**: Stellan Frost, Kasimir Lode and Edvard Lunde keep their names.
- **Djinn**: Runa Halvard, Lucan Esk, Cassius Thorne and Theodric Wynn are renamed Raziya, Layth, Qadir and Tariq (ids
  `academy.raziya`, `academy.layth`, `academy.qadir`, `academy.tariq`); Nadia Sorell is Nadia (id unchanged). Each has its own blue
  skin tone and glowing eyes.
- **Golem**: Tobias Rime is Talos (`academy.talos`). Specialties, skills, stats and preferred creatures are unchanged; the campaign
  heroes' "copies" follow the new names.
- **Djinn** (owner, on the sheets): less human, ageless and always young, no facial hair, faintly glowing skin; the Academy line and
  the five cells say so (Tariq is no longer old, Qadir loses his beard).
- **Liv Ostrander** (owner: too many dwarves among the campaign heroes) takes Mirela Quist's place among the standard heroes, with
  her class, preferred creature, specialty, skills and stats (`academy.mirela` is gone); the new campaign hero **Halvor Brenn**
  (`academy.halvor`), a human mage in his late forties, copies Seraphine Lux. Magnus Hollin is described as a tall human.
- **Sesha** (owner: replace the dwarf woman with a naga, as in the classic game, emotionless, very pale): Liv Ostrander
  becomes the naga Sesha (`academy.sesha`), a serpent-woman with a still face, bone-white scaled skin and slit gold eyes; her
  numbers are unchanged. The Academy line names the naga.
- **Aurelian Vex** (owner): paler skin, no floating arrow.
- **Random maps**: the ids feed the generator, so `MapGenerator.Version` goes to 14 and the pinned maps are re-pinned.
- **Prompts**: the Academy line names the peoples (bearded dwarf men, djinn shown from the chest up, a forged golem); the ten cells
  are rewritten; regenerate the five Academy sheets. [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-305: Dungeon heroes: four minotaurs, three troglodytes, a medusa and two humans (owner, ADR-298, ADR-303, 2026-11-23)
**Status**: implemented; partly superseded by ADR-413 (the troglodytes' look, Nethra a man, four women).

- **Owner**: like the Academy (ADR-303) and the classic game, the Dungeon is not all dark elves: two humans, four minotaurs, three
  troglodytes, one medusa, the rest dark elves.
- **Who**: minotaurs Kharis, Vorn, Zesrin and Malaroth (Kharis, Zesrin and Malaroth already lead minotaurs); troglodytes Vaelrith,
  Nethra and Ilphar (eyeless, as troglodytes are); the medusa Ilvara (she leads medusas); humans Dryel and Kaelvorn (the renegade
  of the surface wars). The other ten stay dark elves; six of the twenty are still women.
- **Data**: names, ids, specialties, skills, stats and preferred creatures are unchanged, so random maps do not change.
- **Prompts**: the Dungeon line names the peoples (minotaurs and troglodytes shown from the chest up, troglodytes eyeless); the ten
  cells are rewritten; regenerate the five Dungeon sheets. [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-307: Necropolis heroes: three humans, four liches, six vampires, a ghost, a wraith and five other dead (owner, ADR-298, ADR-303, 2026-11-23)
**Status**: implemented.

- **Owner**: like the Academy (ADR-303), the Dungeon (ADR-305) and the classic game: three humans, four liches, six vampires, two
  ghosts or wraiths, the rest other kinds of undead.
- **Who**: living humans Necrys, Sepulka and Ossian Grael; liches Morthal, Vorlath, Malgrin and Thessaly (Malgrin and Thessaly lead
  liches); vampires Hespera, Kael Duskmire, Ulric Ashgrave, Ysmera, Maladrea and Aldous Wraithe; the ghost Lethe and the wraith
  Corvane (both lead wights); the ghoul Grimwald (he leads ghouls), the plague corpses Vexa and Ozmund, the death knight Drusus (he
  leads dark knights) and the skeleton Ravenna.
- **Data**: names, ids, specialties, skills, stats and preferred creatures are unchanged, so random maps do not change.
- **Prompts**: the Necropolis line names the kinds (liches as bare skulls shown from the chest up); fifteen cells are rewritten
  (Hespera, Kael, Aldous, Lethe and Thessaly already fit); regenerate the five Necropolis sheets.

### ADR-407: The hero and exchange screens: the owner's answers to HXS-1 … HXS-12, dismissing a hero, artifact rarity tints (owner, 2026-11-28)
**Status**: accepted (2026-11-28); being built by [hero-screen-plan.md](../../docs/papers/hero-screen-plan.md#plan): step 1, the core,
built (2026-11-28). [ADR-701](presentation.md#adr-701-might-and-magic-paper-dolls-2026-12-20) supersedes HXS-7.

- **Owner**: the recommendations of [hero-screen-plan.md](../../docs/papers/hero-screen-plan.md#decisions) for every question except
  HXS-10, and an addition:
  - one page in three columns, with tabs only in the skills panel (HXS-1); double click is the information window everywhere (HXS-2);
  - "give the whole army" leaves one creature of the weakest stack (HXS-3); "give all artifacts" wears what fits and carries the rest
    (HXS-4); the exchange can be reverted (HXS-5) and held in a town between the garrison hero and the visitor (HXS-6);
  - one neutral paper-doll silhouette (HXS-7); the HotA-style mouse modifiers, each also a button (HXS-8); the backpack's sort is a
    view (HXS-9); stacks upgrade from the hero screen in an own town (HXS-11); no 3D hero for now (HXS-12).
- **Dismissing a hero** (HXS-10, owner; HoMM3 has it): from the hero screen, after a question. The army, war machines, spell book and
  every artifact are lost with the hero. The hero returns to its faction's tavern pool **reset to the roster's base** (level 1, base
  stats, starting skills and spells), not as a retired hero (ADR-081), and is hired again as a new hire with a starter stack.
  - *(choices)*: refused for the last hero of a player without a town, in a tournament (ADR-366), for a hero named by the map's
    victory or defeat conditions or events (or carrying an artifact a condition names) or carried onto the map by a campaign, and for a
    hero carrying the Grail. A garrison hero leaves the garrison's troops in its town. The computer players do not dismiss.
- **The revert's snapshot** (HXS-5, *choice*): the exchange's decision keeps both heroes as they stood when it opened. Saves need no
  format change, as the replayed record rebuilds it; two exchange decisions are equal, and digested, by their heroes and town only.
- **Artifact rarity tints** (HXS-13, owner; as in Diablo II): every artifact tile and name in its rarity's colour: minor **blue**,
  major **yellow**, relic (the tier, an assembled relic, the Grail) **orange**, a set's piece **green** whatever its tier. A corner mark
  per rarity, so colour is not the only cue. Presentation only, no rule.

### ADR-410: Dragon Utopia heroes: five dragons, two humans and a dwarf (owner, ADR-298, 2026-11-28)
**Status**: accepted.

- **Owner**: Dragon Utopia's campaign heroes are not all dragon-blooded humans: five dragons, two humans and one dwarf. The humans and
  the dwarf have no horns; the humans keep the patches of scales on their cheeks the first portraits gave them. The dragons look
  menacing.
- **Who**: dragons Vharos (an old azure dragon), Seravyn (green), Nymeriss (dark purple, violet frills behind the jaw), Ruvak (red)
  and Morvayne (black, as dark and high-contrast as the black dragon's portrait, ADR-408); the humans Solvaric (a wizard, gold cheek
  scales) and Kaira Ashwing (a scout, copper cheek scales like freckles); the dwarf Garundar, scaleless, in a grey dragon-scale
  collar.
- **Data**: names, ids, classes, specialties, skills, stats and preferred creatures are unchanged.
- **Prompts**: a dragon is a real dragon's head and the top of its neck, never a human face, as large in its cell as a hero's face,
  menacing without baring its teeth (the jaws closed, a cold stare under lowered brow ridges, the head low and thrust forward),
  without smoke, steam or vapour; the first sheet holds four dragons, the second Morvayne, the humans and the dwarf; regenerate both
  Dragon Utopia sheets. [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-411: Conflux heroes: seven elementals, one of each kind, and a djinn (owner, ADR-298, 2026-11-28)
**Status**: accepted.

- **Owner**: the Conflux heroes are elementals, one for each elemental (storm, ice, fire, earth, magic, void, energy), and one female
  djinn.
- **Who**: Orrath the earth elemental, Zephra the djinn, Ignar the fire elemental, Maerin the void elemental, Ilumiel the energy
  elemental, Kalderon the magic elemental, Vaeyra the storm elemental, Hrimnar the ice elemental.
- **Data**: names, ids, classes, specialties, skills, stats and preferred creatures are unchanged (Maerin keeps the water spirit).
- **Prompts**: an elemental is the same being as its Conflux creature portrait (ADR-403 to ADR-406), its head and shoulders, never a
  human face, at most two glowing hollows for eyes (the magic elemental its closed silver helm), with a collar of metal and crystal as
  the hero's mark and nothing floating around it; the djinn is half human like the Academy's djinn; regenerate both Conflux sheets.
  [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-412: Stronghold heroes: six orcs, six humans, two goblins, two centaurs, two ogres, a harpy and a cyclops (owner, ADR-298, ADR-303, 2026-11-28)
**Status**: accepted.

- **Owner**: like the Academy (ADR-303) and the Dungeon (ADR-305), the Stronghold is not all orcs: 2 goblins, 6 orcs, 2 centaurs, 1
  harpy, 2 ogres, 1 cyclops and 6 humans, and only five women.
- **Who**: orcs Thrak, Kragash, Zhakar, Mograth, Ashka and Gorthak Ironjaw; goblins Grukk and Snikket; centaurs Urzog and Yazna; the
  harpy Mazga; ogres Kurgh and Uthgar; the cyclops Durgash (grey, one eye, ADR-391); humans Borka, Shara, Ugra, Vrolk, Nazgra and
  Sakra. The women are Mazga, Shara, Yazna, Ashka and Sakra; Ugra, an old woman before, is now an old man.
- **Data**: names, ids, classes, specialties, skills, stats and preferred creatures are unchanged, so random maps do not change.
- **Prompts**: the Stronghold line names the peoples (centaurs from the chest up, the harpy a woman's face with feathered hair and
  wing tops); twelve cells are rewritten, Urzog a steppe rider (broad flat face, high cheekbones, narrow eyes, a drooping moustache,
  braids, a pointed fur-trimmed helmet with a horse-tail plume), Kurgh without his floating flame and Ashka no longer howling with her
  head thrown back; regenerate the five Stronghold sheets. [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-413: Dungeon heroes: troglodytes as eyeless cave-folk, male minotaurs, four women (owner, ADR-305, 2026-11-28)
**Status**: accepted.

- **Owner**: rework the troglodytes, who came out as eyeless lizards; no female minotaurs; fewer women.
- **Troglodytes**: Vaelrith, Nethra and Ilphar are pale hairless cave-folk, half human and not lizards: a human-shaped face with a
  heavy brow, smooth skin over empty eye sockets, slit nostrils, a wide mouth of small pointed teeth, large bat-like ears, mottled
  grey-blue skin, no scales and no snout. The troglodyte creature keeps its own look.
- **Minotaurs**: always bulls, never cows; Zesrin, who came out cow-like, is a young bull with a heavy masculine head.
- **Women**: four of the twenty: Ilvara, Vhaeris, Phyrra and Seyrissa. Nethra (the troglodyte seer) and Ghaunis (now an old dark elf
  with a thin beard, without the shadow smoke) are men.
- **Second take** (sheet Mages 1–4 redone whole): Nethra without the veil, bald, his eyelessness plain at once and his face less
  human; Sabal and Ghaunis plainly elven (long angular faces, slate-blue or ash-grey skin, white hair), not humans with pointed ears;
  Zesrin a fierce young bull (a broad brow and forelock, a deep blunt muzzle, a humped neck, wide horns, no earring).
- **Data**: names, ids, classes, specialties, skills, stats and preferred creatures are unchanged.
- **Prompts**: the Dungeon line and five cells rewritten; regenerate the sheets Warriors 1–4, Mages 1–4 and Mages 5–8.
  [hero-roster.md](../../docs/content/hero-roster.md) lists who is what.

### ADR-476: Swamp Bestiary heroes: nine male lizardfolk, a minotaur, an elf ranger and nine humans; Dragon Utopia's dragons all male (owner, ADR-410, 2026-12-04)
**Status**: accepted.

- **Owner**: Swamp Bestiary's heroes are lizardfolk and humans, not frog-, crocodile-, turtle-, owl-, cat-, heron- or insect-folk.
  Lizardfolk are always male, warriors or shamans; only the humans and the elf are women.
- **Who**: lizardfolk Ssarkh, Vessk, Oszrak, Krusk (warriors) and Hissla, Sethek, Zhessk, Szask, Ssethrak (Ssethrak the Drowned King);
  the minotaur Tharg (a bull); the elf ranger Ylsa; human men Kerrath, Mudjaw, Brakkis, Murrok, Gossk and Ruuk; human women Ilthra,
  Venna and Nhalla (the witch of the sunken temple).
- **Data**: Kethra is renamed Kerrath (`swamp-bestiary.kerrath`), a man now holding her slot; every other id, class, specialty,
  skill, stat and preferred creature is unchanged.
- **Dragon Utopia**: every dragon is male, heavy-jawed and broad-headed; Seravyn (green) and Nymeriss (dark purple), whose portraits
  came out slender and female-looking, are redrawn as heavy males of the same colour. Names and ids stay.
- **Prompts**: Swamp Bestiary's town line and all five sheets rewritten; Dragon Utopia's town line and two cells. Regenerate all
  five Swamp Bestiary sheets and the sheet Dragon Utopia · Dragons.

### ADR-477: Hero portraits carry no spell effects: no fireballs, sparks, motes, smoke or floating things; Belzra redrafted, Ishara without horns (owner, 2026-12-04)
**Status**: accepted.

- **Owner**: a hero's specialty is never shown as a spell effect: no ball of fire, sparks, motes, glowing orbs, smoke, vapour or
  anything floating beside the head. The telling detail is something worn or a feature of the head. Bodies made of an element (the
  Conflux elementals) and glowing eyes, seams or brands on the skin stay.
- **Prompts**: the style paragraph of every hero sheet and `NEG-HERO` say so; the cells that asked for an effect now ask for something
  worn: Belzra (redrafted whole: level chin, closed-lip smirk, ash-grey skin, a scorched leather collar), Ashmedai, Matthias Crane, a
  Haven priest's pendant, Sylvan's pixie and Taeral, Qadir, Vorhaz, the fire mane and flame beard of Inferno Mages 5–8, Inferno's smoke
  moustache, Phyrra, Mograth and Venna.
- **Ishara** (Inferno campaign, a mortal sorceress) has no horns.
- **Ozmund** (Necropolis Mages 5–8) redrafted: his first portrait came out drowsing with the head tipped back and a pet-like
  rat; now upright and staring, mouth shut, a plague-cloth hood and a collar of brass plague bells with a rat skull, no live rat.
- **Sepulka** (Necropolis Mages 1–4) redrafted: the toothless grin made a jolly grandmother; now a gaunt hooded grave-witch with a
  hooked nose, a hard mouth and a cold pale stare, never smiling.
- **Qadir** (Academy Mages 5–8) redrafted: his portrait read as a JRPG pretty boy (blown white mane, blazing eyes, glowing frost
  cracks); now severe and hard, a hooked nose, close-cut white hair under an indigo turban, a dull eye glow, matte skin, a grey wool
  coat. `NEG-HERO` adds JRPG character art and idealised pretty-boy faces.
- **Vorhaz** (Inferno Warriors 1–4) redrafted: his portrait looked up and away, smoke trailing from the mouth, a big skull pauldron
  filling the frame; now head low, eyes on the viewer, lips drawn over the fangs, ash-grey hide, a scorched leather hunter's hood
  and a cord of hell-hound teeth, no pauldron.
- **Ithiel** (Sylvan Mages 5–8): the insects drifting around him are gone (the amber amulet keeps its trapped insect); the rule
  and `NEG-HERO` now name flying insects, bees, flies and moths too.
- **Thalion** (Sylvan Warriors 1–4): no pixie perched at his ear.
- **Dragon Utopia's dragons** came out as one heavy head in four colours after ADR-476's "heavy, broad-headed" wording: each is now
  its own breed: Vharos a long flat pike-like head with four flat-lying horns and an icicle beard, Seravyn a tall horse-like head
  with a rhinoceros horn on the snout, Nymeriss a short cat-like head with ram horns and fanned frills, Ruvak a blocky head with an
  underslung tusked jaw and forward bull horns. The town line asks for a different breed per dragon and drops "never slender" (Morvayne stays gaunt).
- **Swamp Bestiary lizardfolk** came out slim, sleek and wide-eyed (feminine): the town line now makes them plainly masculine like big
  old male monitor lizards, tegus or iguanas (thick necks, heavy jowls, hard brows, knobbly scales, small hard eyes, flat mouths) and
  never dragons (no dragon horns, wings or frills; Oszrak's horns become short blunt spikes, Ssethrak's head a monitor's, not a
  crocodile's); every lizard cell rewritten to match. The human cells Kerrath, Mudjaw and Murrok of the first sheets are kept.
- **Regenerate**: Haven Mages 1–4; Sylvan Warriors 1–4, Mages 1–4 and Mages 5–8; Academy Mages 5–8; Inferno Warriors 1–4, Mages 1–4, Mages 5–8
  and Campaign 1–4; Necropolis Mages 1–4 and Mages 5–8; Dungeon Mages 5–8; Stronghold Mages 1–4; Swamp Bestiary Mages 5–8 (with ADR-476's sheets).

### ADR-499: Starter armies of equal worth: the preferred creature for half, the town's tier-1 creature for the rest (owner, ADR-081, 2026-12-06)
**Status**: implemented (2026-12-06). Supersedes ADR-081's starter stack. The owner's note: balance the starting armies of recruited heroes;
of three options (equal worth from the preferred and the tier-1 creature, HoMM3-style three stacks, one preferred stack sized by worth)
the owner chose the first.

- **Rule**: every hired roster hero brings troops worth the same, `TavernRules.StarterWorth` = 2000 fight value, whatever its preferred
  creature. Half of it buys the preferred creature, at most a week's growth; a tier 2 or 3 creature comes at least once, a tier 4 or
  higher one that alone costs more than half does not come. The town's first tier-1 creature fills the rest, as many as it buys (Goblins
  run to four weeks' growth). A hero preferring that tier-1 creature brings one stack of it for the whole worth. Every hero comes out at
  1,940 ... 1,999; before, one week of the preferred creature ran from 484 (22 Goblins) to 14,247 (3 Liches).
- **Why 2000**: near the old median (2,198), so hiring keeps its weight in the economy; at 1,500 the prologue's computer players stopped
  taking the keep within four weeks on one seed (`PrologueTests`).
- **Where**: `TavernRules.StarterArmy` (and `StarterArmyText`) for hiring, returning and dismissed heroes, placeholders, carried campaign
  heroes, the tavern's card and information sheet, and the editor's `HeroArmyFix` (now a list of stacks, one undo step).
- **Tests**: `StarterArmyTests` (equal worth, the order of the stacks, a tier-4 preferred creature, a tier-1 one, the sheet's words).

### ADR-510: A mage whose specialty is its school's attunement starts with its school's magic and that attunement, no other skill (owner, ADR-114, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-114's starting skills of the attunement specialists. The owner's note, on Sesha's hero
screen: make the specialty's skill learned from the start, so the hero knows two skills of its spell group; drop the other starting skill.

- **Rule**: every mage whose specialty is its town's attunement (`skill magic.<town>.attunement`, Sepulka's flat Necromancy one too) starts
  with `magic.<town>.spells Basic; magic.<town>.attunement Basic`. Twelve standard mages and three campaign copies lost Armor or Spell
  resistance for it; the ones who had both already are unchanged.
- **Not changed**: Corvane, the Necropolis warrior with the Necromancy specialty, keeps Treasury and Tactics (a warrior has no spell book).
- **Tests**: `SpecialtyTests.AttunementSpecialistMages_StartWithTheirSchoolsMagicAndAttunement_AndNothingElse`.

### ADR-511: Every mage with a spell book starts with one spell: its specialty spell, else a level-1 spell of its school chosen for it (owner, ADR-071, 2026-12-06)
**Status**: implemented (2026-12-06). Builds on ADR-071's spell book. The owner's note: every mage should have one starting spell, a
lore-friendly one for each.

- **Rule**: a mage of a town with a school (not Stronghold or Swamp Bestiary, ADR-072) starts with a book holding one spell: its specialty
  spell, else the roster's new `spell` column (`HeroDefinition.StartingSpell`; `FirstSpell` is whichever applies). The 27 mages without a
  spell specialty (attunement, resource and Logistics specialists, and their campaign copies) got a level-1 spell of their school that
  fits them, no two of a town alike: Haven Shield of Faith (Ivo), Purge (Rowena), Steadfast (Agathe), Bless (Elodie); Sylvan Wasp Swarm
  (Taeral), Pathfinder's Call (Faenor), Hunter's Sight (Sariel), Entangle (Nymara); Academy Arcane Ward (Seraphine), Slow (Ivar, the
  hourglass), Magic Arrow (Sesha), Detect Magic (Valeska); Necropolis Grave Whisper (Sepulka), Weakness (Ysmera), Curse (Lethe), Grave
  Chill (Thessaly); Inferno Brand (Nyxoth), Bloodlust (Lilivex), Firebolt (Veshra), Ashwalk (Sythra); Dungeon Forgetfulness (Sabal),
  Shroud (Zesrin), Veil (Vhaeris), Shadow Dart (Ilphar). Campaign copies take their original's.
- **Where**: `Hero.Apply` (hiring, placeholders, prisons, campaign heroes), the tavern's card and information sheet ("Starts with a spell
  book holding …"), `hero-roster.md`'s Starting spell column.
- **Tests**: `TavernTests.EverySpellBookMage_StartsWithOneSpellOfItsOwnSchool_AndOthersWithNone`.

### ADR-518: The owner's preferred creatures: lines swapped among Haven's and Dungeon's heroes, Sesha and Valeska Rune swapped, and campaign heroes free to prefer another line than the hero they copy (owner, ADR-048, ADR-298, 2026-12-07)
**Status**: implemented (2026-12-07). Changes ADR-298's campaign heroes, which copied their original's preferred creature too. The owner's
picks, over the heroes' table (portrait beside preferred creature): swap Cyprian Vey's and Osric Brand's; Tamsin Rook the Archer, Isaura
Voss the Griffin, Orrindel the Druid, Magnus Hollin the Mages, Halvor Brenn the "ice maiden", Ravenna the Death Knight, Aldous Wraithe the
Lich; swap Sesha's and Valeska Rune's. Then: Grizhak the Juggernaut, swap Vorn's and Phyrra's, Kaelvorn the Dark Raider, Snikket the
Wolf Raider, Gorthak Ironjaw the Orc, Zephra the Wisp. Then the Conflux's and Dragon Utopia's: Maerin and Ilumiel the energy / void
elementals, Vharos the Azure Dragon, Nymeriss the Faerie Dragon, Ruvak the Red Dragon, Morvayne the Black Dragon, Solvaric the Haspid,
Kaira Ashwing the Golden Dragon, Garundar the Dragonyte, Seravyn the Green Dragon.

- **Standard heroes** (ADR-048 holds: one Mage and one Warrior a tier 1–4 line): Cyprian Vey (Mage) the Paladin and Osric Brand (Warrior)
  the Lancer, as asked; so that each line keeps one of each, Gerrit Hale (Warrior) the Paladin and Elodie Marsh (Mage) the Lancer too
  (the owner was asked and did not answer; the recommended choice). Sesha the Naga and Valeska Rune the Sorcerer (both mages). The
  same in the Dungeon: Vorn (Warrior) the Manticore and Phyrra (Mage) the Shadow Mistress, as asked, and Vhaeris (Mage) the Manticore
  and Lyrthas (Warrior) the Shadow Mistress so each line keeps one of each.
- **Campaign heroes** copy their original's specialty, skills and stats, and its preferred creature unless the roster says otherwise
  (the notes column's "prefers …", the Copies column of `hero-roster.md`): Leopold Ardent the Lancer (Gerrit Hale's before this ADR),
  Isaura Voss the Griffin, Tamsin Rook the Archer, Orrindel the Druid, Magnus Hollin the Sorcerer (the line of the Mages), Halvor Brenn
  the Snow Maiden (the game's ice maiden), Aldous Wraithe the Lich, Ravenna the Dark Knight (the line of the Death Knights), Grizhak the
  Juggernaut, Kaelvorn the Dark Raider, Snikket the Wolf Rider (the line of the Wolf Raiders), Gorthak Ironjaw the Orc, Zephra the Wisp (the Conflux's
  table names each hero's line), and Seyrissa keeping the Manticore (Phyrra's before this ADR). A preferred
  creature is still a base line of the hero's own town (`HeroCatalog.Check`).
- **Tier 5 for campaign heroes**: Maerin and Ilumiel the Void Elemental (the line of the Energy Elementals), Vharos the Azure Dragon,
  Nymeriss the Faerie Dragon, Ruvak the Red Dragon, Morvayne the Black Dragon, Kaira Ashwing the Gold Dragon, Seravyn the Green Dragon;
  Solvaric the Haspid and Garundar the Dragonyte (tier 4). A campaign hero's line may be tier 5, a standard hero's stays tier 1–4 (the
  tavern draws those, ADR-048). The starter army (ADR-499) brings as many of the line as half its worth buys, none of a tier-5 one, so
  such a hero starts with its town's tier-1 creatures; the line's battle bonus and its school's town are the preferred creature's other
  uses, and take any tier. Test `HeroProgressionTests.ACampaignHero_MayPreferATierFiveLine_AStandardHeroMayNot`.

### ADR-864: Conflux uses Magic heroes and Dragon Utopia uses Might heroes (2026-12-30)

**Status**: implemented

The owner chose one class for each campaign-only town. All eight Conflux wardens use Magic and all eight
Dragon Utopia heroes use Might. This gives each town a single mounted hero type with both figures.

Keep the campaign copying rule from ADR-298. The eight heroes changing class take a standard hero's
specialty, skills, spells and primary stats together so their starting abilities fit their class. Preserve
identities, figures, preferred creatures (ADR-518) and campaign availability. See the
[roster](../../docs/content/hero-roster.md#conflux) and `CampaignHeroTests`.
