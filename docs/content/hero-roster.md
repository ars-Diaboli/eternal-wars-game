# Hero roster

All 128 standard heroes of the eight playable towns and the 48 campaign heroes, with the rules that come with a hero. Rules:
ADR-048 (roster, skills, levels), ADR-055 (primary stats), ADR-056 (war machines). The roster is the table
`src/Core/data/heroes.csv` (columns in [development.md](../technical/development.md#editing-heroes); it moves to a core-owned
folder, ADR-071, not done yet); update this page when the table changes. Skill effects are listed in [skills.md](skills.md), towns
and dwellings in [town-buildings.md](town-buildings.md). Names and numbers are a draft.

See the [mounted hero concepts](art/mounted-heroes/README.md) for the adventure map appearance of each class and figure.

## What every hero has

- **Town and class**: every playable town has **16 heroes**, a **Might** hero and a **Magic** hero for each of its eight
  tier 1–4 creature lines.
- **Portrait**. The roster's `figure` column selects the [paper doll](../design/presentation.md#hero-and-exchange-screens)
  for the portrait, including a portrait assigned by a map author. It has no effect on the hero's stats or skills.
- **Campaign heroes** (ADR-298): four more per playable town and eight each for Conflux and Dragon Utopia (whose towns
  are not playable). Random draws never pick them (taverns, hero placeholders, random prisons, random starts); a map or campaign
  brings one into play by placing it (a hero on the map, a prison, a Give hero event). Each copies a standard hero's specialty,
  starting skills and stats (`campaign` column of `heroes.csv`).
- **Preferred creature**: that line, base and upgrade, gets **+2 Attack, +2 Defense and +1 battlefield speed** in the
  hero's army.
- **Specialty** (HoMM3-style): a daily resource, a skill or a spell ([skills.md](skills.md#specialties)). Since ADR-114 (the ADR-093 /
  ADR-107 draw, done once with a fixed seed): **4 heroes** give +350 gold a day (Elaith, Sythra, Ulric, Vorn: four towns), **6** give +1 rare
  resource a day (sulfur: Rowena, Kerrath; crystal: Neriah, Valeska; mercury: Mazga, Ysmera: six towns), **2 Necromancy specialists** (Sepulka,
  a Magic hero, and Corvane, a Might hero, both Necropolis) add +5 Necromancy points, and **2 Logistics specialists** (Maren, Faenor) move 10 %
  farther even without the skill. The other heroes that had a resource or Logistics specialty took their first starting skill with an
  effect (a school's Magic skill and Logistics skipped), at +5 % per hero level.
- **Starting skills**: two skills at Basic; a Magic hero with its school's attunement as specialty knows its school's magic and that
  attunement (ADR-510).
- **Starting spell**: a Magic hero of a town with a school starts with a spell book holding one spell: its specialty spell, else a level-1
  spell of its school that suits it (`spell` column of `heroes.csv`, ADR-511). Might heroes and Primal Fury Magic heroes start without a book.
- **Primary stats** (A / D / SP / K = Attack / Defense / Spell Power / Knowledge): every roster hero starts with
  5 points; Might heroes 2/1/1/1 or 1/2/1/1, Magic heroes 0/0/3/2 or 0/1/2/2. Each level adds 1 to one stat, with odds by class
  ([skills.md](skills.md#primary-stats)).
- **Hiring**: heroes are hired in a town's tavern for 2500 gold ([town-buildings.md](town-buildings.md)). A basic tavern
  offers a native hero and one of an adjacent town; the upgraded one (Brotherhood) two natives and two adjacent heroes (ADR-070). The towns form a ring, Sylvan – Haven – Academy – Dungeon – Necropolis – Inferno – back to Sylvan
  ([lore.md](lore.md)). Adjacent means the town's two ring neighbours (Sylvan: Inferno, Haven; Haven: Sylvan, Academy;
  Academy: Haven, Dungeon; Dungeon: Academy, Necropolis; Necropolis: Dungeon, Inferno; Inferno: Necropolis, Sylvan);
  opposing is the town across the ring (Sylvan–Dungeon, Academy–Inferno, Haven–Necropolis) and is offered last. Stronghold and Bestiary
  have no ring: a basic tavern offers a native and a Might hero of another town, the Brotherhood two natives and two
  Might heroes (`TavernRules.Slots`). Offers are shuffled per player and town faction every week (the
  player's towns of one faction share them), heroes on the map are not offered, and a player has at most 8 heroes, or the map's
  lower limit (ADR-060, ADR-068). A hired hero gets a **starter army** of equal worth (ADR-499): its preferred creature for half, its town's tier-1 creature for the rest; a hero that
  retreated or surrendered comes back as it was (ADR-070, ADR-081).
- **Morale and luck** 0 at the start (maps and the editor can set them, ADR-053).
- **Army**: up to 7 stacks. A hero without creatures cannot attack.
- **War machines**: its town's offensive machine from the start; the healing tent and ammo cart are bought (below).

The roster follows one template in every town: the hero for the same slot (for example the Might hero who prefers the
first tier 1 line) has the same kind of specialty, the same starting skills and the same stats everywhere; only the
town's school and creatures differ. In Stronghold and Bestiary (no school, ADR-063) "own magic" is the faction
group's first skill (`rage.first` = Blood Rage), and "a spell" / "own attunement" specialties are `skill rage.first` /
`skill rage.second` (= Warcry). Both towns have the Primal Fury group (working title, ADR-067, ADR-069; the ids stay `rage.*`).
Their Might heroes swap one starting skill so that every **Stronghold** Might hero starts with an **Offense** skill and every
**Bestiary** Might hero with a **Defense** skill (ADR-072, HERO-7); their tables below show it.

| Slot (preferred line) | Might: specialty · skills · stats | Magic: specialty · skills · stats |
|---|---|---|
| Tier 1, first line | Melee · Melee, Tactics · 2/1/1/1 | a spell · own magic, Treasury · 0/0/3/2 |
| Tier 1, second line | Armor (was +350 gold) · Armor, Melee · 1/2/1/1 | own attunement · own magic, own attunement · 0/1/2/2 |
| Tier 2, first line | Archery (was Logistics) · Logistics, Archery · 2/1/1/1 | a spell · own magic, Logistics · 0/0/3/2 |
| Tier 2, second line | War Tempo (was +2 ore) · War Tempo, Armor · 1/2/1/1 | own attunement (was +1 mercury) · own magic, own attunement · 0/1/2/2 |
| Tier 3, first line | Archery · Archery, Pathfinding · 2/1/1/1 | a spell · own magic, Prospecting · 0/0/3/2 |
| Tier 3, second line | Treasury (was +2 lumber) · Treasury, Tactics · 1/2/1/1 | own attunement · own magic, own attunement · 0/1/2/2 |
| Tier 4, first line | Tactics · Tactics, Armor · 2/1/1/1 | a spell · own magic, Pathfinding · 0/0/3/2 |
| Tier 4, second line | Scouting (was +350 gold) · Scouting, Melee · 1/2/1/1 | own attunement (was +350 gold) · own magic, own attunement · 0/1/2/2 |

Since ADR-069 / ADR-072 (built, ADR-078): Drill became War Tempo, Troop management was dropped (its tier-4 second-line Might heroes
start with **Scouting**, HERO-6), and the Bestiary's Adrenaline gave way to Primal Fury. Primal Fury Magic heroes start with it and
raise their stats with even odds; their Might heroes are offered it often (HERO-7). The rival school is the arch-rival across the
ring only (HERO-3). Old skill ids in maps, saves and replays read as the new skills.

"First" and "second" line follow the creature table's order. Open: whether heroes should differ more between towns
(per-town stat odds, as in HoMM3, are an option in ADR-055).

## War machines

Every hero has up to three machines (ADR-056). Draft numbers, tuned in ADR-121: the four offensive machines deal about the same damage per
initiative (average damage × shots × initiative / 10: ballista 47.5, cannon 45.5, catapult 46, glaivethrower 50.6; WarMachines.Throughput),
the glaivethrower with the least health:

| Machine | Slot | Towns | Attack / Defense | Damage | Health | Initiative | Notes |
|---|---|---|---|---|---|---|---|
| Ballista | offensive | Haven, Necropolis | 10 / 10 | 40–55 | 250 | 10 | |
| Cannon | offensive | Academy, Inferno | 12 / 8 | 55–75 | 220 | 7 | |
| Catapult | offensive | Stronghold, Bestiary | 10 / 10 | 45–70 | 260 | 8 | |
| Glaivethrower | offensive | Sylvan, Dungeon | 11 / 9 | 20–26 (was 25–35, ADR-121) | 200 | 11 (was 12) | shoots twice |
| Healing tent | tent | all | 0 / 5 | – | 150 | – | heals every own stack each round |
| Ammo cart | cart | all | 0 / 5 | – | 200 | – | extra or unlimited shots |

- Every hero starts with its town's offensive machine (custom heroes without a town: the ballista). It fights only in
  sieges until **Advanced Ballistics**, then in every battle.
- A town's **blacksmith** sells its faction's offensive machine (2500 gold) to visiting heroes who use that machine.
  Haven, Sylvan, Dungeon, Swamp Bestiary and Dragon Utopia also sell the healing tent (1000 gold). The other towns sell the ammo cart (750 gold).
- Machines stand at the back of the field, never move, fight in melee or retaliate, and are lost when destroyed.
  Skills: [skills.md](skills.md#war-machines-machines).

## Haven

School **Light** · native terrain highlands, grass · rival Necropolis (arch-rival, ADR-072) · offensive machine **Ballista**

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Aldric Vane | Might | Footman / Crusader (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Ansel Wren | Magic | Footman / Crusader (T1) | spell: Bless | Light magic Basic, Treasury Basic | Bless | 0 / 0 / 3 / 2 |
| Maren Holt | Might | Pikeman / Guardian (T1) | Logistics (flat +10 % movement) | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Ivo Varro | Magic | Pikeman / Guardian (T1) | Light attunement | Light magic Basic, Light attunement Basic | Shield of Faith | 0 / 1 / 2 / 2 |
| Corwin Ashby | Might | Zealot / Inquisitor (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Matthias Crane | Magic | Zealot / Inquisitor (T2) | spell: Heal | Light magic Basic, Logistics Basic | Heal | 0 / 0 / 3 / 2 |
| Bertram Stahl | Might | Archer / Marksman (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Rowena Pell | Magic | Archer / Marksman (T2) | +1 sulfur a day | Light magic Basic, Light attunement Basic | Purge | 0 / 1 / 2 / 2 |
| Edric Morrow | Might | Monk / Priest (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Fabian Lorne | Magic | Monk / Priest (T3) | spell: Smite | Light magic Basic, Prospecting Basic | Smite | 0 / 0 / 3 / 2 |
| Sabine Kell | Might | Griffin / Royal Griffin (T3) | Treasury | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Agathe Sorrel | Magic | Griffin / Royal Griffin (T3) | Light attunement | Light magic Basic, Light attunement Basic | Steadfast | 0 / 1 / 2 / 2 |
| Gerrit Hale | Might | Paladin / Sacred Warrior (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Cyprian Vey | Magic | Paladin / Sacred Warrior (T4) | spell: Sanctuary | Light magic Basic, Pathfinding Basic | Sanctuary | 0 / 0 / 3 / 2 |
| Osric Brand | Might | Lancer / Champion (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Elodie Marsh | Magic | Lancer / Champion (T4) | Light attunement | Light magic Basic, Light attunement Basic | Bless | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Leopold Ardent | Might | Gerrit Hale; prefers Lancer | The old Lord Marshal of the Sun Throne, who broke the first siege of the Ashen March |
| Isaura Voss | Magic | Cyprian Vey; prefers Griffin | A seer cast out by the Synod, who reads the future in eclipses |
| Tamsin Rook | Might | Corwin Ashby; prefers Archer | A poacher turned captain of the King's rangers |
| Benedikt Grau | Magic | Fabian Lorne | The Grand Inquisitor of the Synod, feared in every province |

## Sylvan

School **Nature** · native terrain forest floor, grass · rival Dungeon (arch-rival, ADR-072) · offensive machine **Glaivethrower**

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Thalion | Might | Pixie / Sprite (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Elowen | Magic | Pixie / Sprite (T1) | spell: Entangle | Nature magic Basic, Treasury Basic | Entangle | 0 / 0 / 3 / 2 |
| Faelar | Might | Satyr / Satyr Warrior (T1) | Armor | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Taeral | Magic | Satyr / Satyr Warrior (T1) | Nature attunement | Nature magic Basic, Nature attunement Basic | Wasp Swarm | 0 / 1 / 2 / 2 |
| Aerendil | Might | Blade Dancer / War Dancer (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Eredan | Magic | Blade Dancer / War Dancer (T2) | spell: Regrowth | Nature magic Basic, Logistics Basic | Regrowth | 0 / 0 / 3 / 2 |
| Caelwyn | Might | Hunter / Arcane Archer (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Faenor | Magic | Hunter / Arcane Archer (T2) | Logistics (flat +10 % movement) | Nature magic Basic, Nature attunement Basic | Pathfinder's Call | 0 / 1 / 2 / 2 |
| Sylvara | Might | Druid / Druid Elder (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Ithiel | Magic | Druid / Druid Elder (T3) | spell: Swarm | Nature magic Basic, Prospecting Basic | Swarm | 0 / 0 / 3 / 2 |
| Elaith | Might | Pegasus / Silver Pegasus (T3) | +350 gold a day | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Sariel | Magic | Pegasus / Silver Pegasus (T3) | Nature attunement | Nature magic Basic, Nature attunement Basic | Hunter's Sight | 0 / 1 / 2 / 2 |
| Varis | Might | Moon Doe / Unicorn (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Calen | Magic | Moon Doe / Unicorn (T4) | spell: Barkskin | Nature magic Basic, Pathfinding Basic | Barkskin | 0 / 0 / 3 / 2 |
| Neriah | Might | Treant / Ancient Treant (T4) | +1 crystal a day | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Nymara | Magic | Treant / Ancient Treant (T4) | Nature attunement | Nature magic Basic, Nature attunement Basic | Entangle | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Lithariel | Magic | Calen | The queen-mother of the Silverwood, who has outlived three forests |
| Rhovan | Might | Thalion | A wild elf of the deep forest who has never lived in a city |
| Siannon | Might | Caelwyn | The hunt-mistress of the outer glades |
| Orrindel | Magic | Taeral; prefers Druid | A hermit druid, the last who speaks the tongue of the oaks |

## Academy

School **Arcana** · native terrain snow, ice · rival Inferno (arch-rival, ADR-072) · offensive machine **Cannon**

Not all of the Academy's heroes are human (ADR-303): Stellan Frost, Kasimir Lode and Edvard Lunde are dwarves; Sesha is a naga;
Raziya, Layth, Qadir, Tariq and Nadia are djinn, ageless and always young; Talos is a golem.

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Corvin Halde | Might | Gremlin / Gremlin Master (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Aurelian Vex | Magic | Gremlin / Gremlin Master (T1) | spell: Magic Arrow | Arcana magic Basic, Treasury Basic | Magic Arrow | 0 / 0 / 3 / 2 |
| Stellan Frost | Might | Dwarf / Dwarf Defender (T1) | Armor | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Seraphine Lux | Magic | Dwarf / Dwarf Defender (T1) | Arcana attunement | Arcana magic Basic, Arcana attunement Basic | Arcane Ward | 0 / 1 / 2 / 2 |
| Ingrid Vael | Might | Gargoyle / Obsidian Gargoyle (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Tariq | Magic | Gargoyle / Obsidian Gargoyle (T2) | spell: Haste | Arcana magic Basic, Logistics Basic | Haste | 0 / 0 / 3 / 2 |
| Talos | Might | Iron Golem / Animated Armor (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Ivar Marrow | Magic | Iron Golem / Animated Armor (T2) | Arcana attunement | Arcana magic Basic, Arcana attunement Basic | Slow | 0 / 1 / 2 / 2 |
| Henrik Strom | Might | Snow Maiden / Enchantress (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Qadir | Magic | Snow Maiden / Enchantress (T3) | spell: Frost Bolt | Arcana magic Basic, Prospecting Basic | Frost Bolt | 0 / 0 / 3 / 2 |
| Kasimir Lode | Might | Sorcerer / Mage (T3) | Treasury | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Sesha | Magic | Naga / Naga Queen (T4) | Arcana attunement | Arcana magic Basic, Arcana attunement Basic | Magic Arrow | 0 / 1 / 2 / 2 |
| Raziya | Might | Djinn / Djinn Sultan (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Layth | Magic | Djinn / Djinn Sultan (T4) | spell: Dispel | Arcana magic Basic, Pathfinding Basic | Dispel | 0 / 0 / 3 / 2 |
| Dorian Quill | Might | Naga / Naga Queen (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Valeska Rune | Magic | Sorcerer / Mage (T3) | +1 crystal a day | Arcana magic Basic, Arcana attunement Basic | Detect Magic | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Magnus Hollin | Magic | Tariq; prefers Sorcerer | The Archmage of the White Spire, who bound the djinn to the city |
| Halvor Brenn | Magic | Seraphine Lux; prefers Snow Maiden | The White Spire's envoy to the dwarven holds |
| Edvard Lunde | Might | Talos | The dwarf master of the golem foundries |
| Nadia | Magic | Layth | A young djinn who unmade a storm over the White Spire |

## Necropolis

School **Death** · native terrain cursed lands · rival Haven (arch-rival, ADR-072) · offensive machine **Ballista**

Not all of the Necropolis's heroes are alike (ADR-307): Necrys, Sepulka and Ossian Grael are living humans; Morthal,
Vorlath, Malgrin and Thessaly are liches; Hespera, Kael Duskmire, Ulric Ashgrave, Ysmera, Maladrea and Aldous
Wraithe are vampires; Lethe is a ghost and Corvane a wraith; Grimwald is a ghoul, Vexa and Ozmund plague corpses,
Drusus a death knight and Ravenna a skeleton.

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Morthal | Might | Skeleton / Skeleton Warrior (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Necrys | Magic | Skeleton / Skeleton Warrior (T1) | spell: Raise Dead | Death magic Basic, Treasury Basic | Raise Dead | 0 / 0 / 3 / 2 |
| Vexa | Might | Zombie / Flesh Golem (T1) | Armor | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Sepulka | Magic | Zombie / Flesh Golem (T1) | Necromancy (+5 points) | Death magic Basic, Death attunement Basic | Grave Whisper | 0 / 1 / 2 / 2 |
| Grimwald | Might | Ghoul / Alghoul (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Vorlath | Magic | Ghoul / Alghoul (T2) | spell: Curse | Death magic Basic, Logistics Basic | Curse | 0 / 0 / 3 / 2 |
| Ulric Ashgrave | Might | Death Weaver / Fate Weaver (T3) | +350 gold a day | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Ysmera | Magic | Death Weaver / Fate Weaver (T3) | +1 mercury a day | Death magic Basic, Death attunement Basic | Weakness | 0 / 1 / 2 / 2 |
| Hespera | Might | Vampire / Vampire Lord (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Kael Duskmire | Magic | Vampire / Vampire Lord (T3) | spell: Drain Life | Death magic Basic, Prospecting Basic | Drain Life | 0 / 0 / 3 / 2 |
| Corvane | Might | Wight / Wraith (T2) | Necromancy (+5 points) | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Lethe | Magic | Wight / Wraith (T2) | Death attunement | Death magic Basic, Death attunement Basic | Curse | 0 / 1 / 2 / 2 |
| Drusus | Might | Dark Knight / Death Knight (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Ozmund | Magic | Dark Knight / Death Knight (T4) | spell: Plague | Death magic Basic, Pathfinding Basic | Plague | 0 / 0 / 3 / 2 |
| Malgrin | Might | Lich / Arch Lich (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Thessaly | Magic | Lich / Arch Lich (T4) | Death attunement | Death magic Basic, Death attunement Basic | Grave Chill | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Maladrea | Magic | Necrys | The vampire Pale Matriarch, who first bound the dead of the plague years |
| Aldous Wraithe | Might | Hespera; prefers Lich | A Haven crusader who fell at the Black Ford and rose again |
| Ravenna | Might | Morthal; prefers Dark Knight | A skeleton duellist who commands the skeleton legions |
| Ossian Grael | Magic | Kael Duskmire | The living gravekeeper of the old kings' crypts |

## Inferno

School **Chaos** · native terrain lava · rival Academy (arch-rival, ADR-072) · offensive machine **Cannon**

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Azgaroth | Might | Imp / Familiar (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Belzra | Magic | Imp / Familiar (T1) | spell: Fireball | Chaos magic Basic, Treasury Basic | Fireball | 0 / 0 / 3 / 2 |
| Brakka | Might | Horned Demon / Horned Overseer (T1) | Armor | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Nyxoth | Magic | Horned Demon / Horned Overseer (T1) | Chaos attunement | Chaos magic Basic, Chaos attunement Basic | Brand | 0 / 1 / 2 / 2 |
| Vorhaz | Might | Hell Hound / Cerberus (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Ashmedai | Magic | Hell Hound / Cerberus (T2) | spell: Inferno | Chaos magic Basic, Logistics Basic | Inferno | 0 / 0 / 3 / 2 |
| Skarn | Might | Tormentor / Lacerator (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Lilivex | Magic | Tormentor / Lacerator (T2) | Chaos attunement | Chaos magic Basic, Chaos attunement Basic | Bloodlust | 0 / 1 / 2 / 2 |
| Ixira | Might | Succubus / Succubus Mistress (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Pyrrhon | Magic | Succubus / Succubus Mistress (T3) | spell: Terror | Chaos magic Basic, Prospecting Basic | Terror | 0 / 0 / 3 / 2 |
| Malphor | Might | Hell Charger / Nightmare (T3) | Treasury | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Veshra | Magic | Hell Charger / Nightmare (T3) | Chaos attunement | Chaos magic Basic, Chaos attunement Basic | Firebolt | 0 / 1 / 2 / 2 |
| Zarduk | Might | Pit Fiend / Pit Lord (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Orzhul | Magic | Pit Fiend / Pit Lord (T4) | spell: Hellfire | Chaos magic Basic, Pathfinding Basic | Hellfire | 0 / 0 / 3 / 2 |
| Kezrath | Might | Juggernaut / Ravager (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Sythra | Magic | Juggernaut / Ravager (T4) | +350 gold a day | Chaos magic Basic, Chaos attunement Basic | Ashwalk | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Vazgoroth | Might | Zarduk | The Pit King's warmaster, who led the first breach of the Veil |
| Ishara | Magic | Belzra | A mortal sorceress who sold her soul and kept her face |
| Grizhak | Might | Vorhaz; prefers Juggernaut | A hell-hound master scarred by his own pack |
| Zethrax | Magic | Ashmedai | A demon scholar, keeper of the burning library |

## Dungeon

School **Shadow** · native terrain subterranean · rival Sylvan (arch-rival, ADR-072) · offensive machine **Glaivethrower**

Not all of the Dungeon's heroes are dark elves (ADR-305, ADR-413): Kharis, Vorn, Zesrin and Malaroth are minotaurs (all male);
Vaelrith, Nethra and Ilphar are troglodytes (eyeless cave-folk, not lizards); Ilvara is a medusa; Dryel and Kaelvorn are humans of the
surface. Four are women: Ilvara, Vhaeris, Phyrra and Seyrissa.

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Vaelrith | Might | Troglodyte / Deep Troglodyte (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Nethra | Magic | Troglodyte / Deep Troglodyte (T1) | spell: Blind | Shadow magic Basic, Treasury Basic | Blind | 0 / 0 / 3 / 2 |
| Zhaun | Might | Scout / Stalker (T1) | Armor | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Sabal | Magic | Scout / Stalker (T1) | Shadow attunement | Shadow magic Basic, Shadow attunement Basic | Forgetfulness | 0 / 1 / 2 / 2 |
| Ilvara | Might | Medusa / Putrid Medusa (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Ghaunis | Magic | Medusa / Putrid Medusa (T2) | spell: Shadow Step | Shadow magic Basic, Logistics Basic | Shadow Step | 0 / 0 / 3 / 2 |
| Kharis | Might | Minotaur / Minotaur Guard (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Zesrin | Magic | Minotaur / Minotaur Guard (T2) | Shadow attunement | Shadow magic Basic, Shadow attunement Basic | Shroud | 0 / 1 / 2 / 2 |
| Shyrran | Might | Dark Raider / Grim Raider (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Dryel | Magic | Dark Raider / Grim Raider (T3) | spell: Despair | Shadow magic Basic, Prospecting Basic | Despair | 0 / 0 / 3 / 2 |
| Vorn | Might | Manticore / Scorpicore (T4) | +350 gold a day | Treasury Basic, Tactics Basic | — | 1 / 2 / 1 / 1 |
| Vhaeris | Magic | Manticore / Scorpicore (T4) | Shadow attunement | Shadow magic Basic, Shadow attunement Basic | Veil | 0 / 1 / 2 / 2 |
| Lyrthas | Might | Shadow Mistress / Shadow Matriarch (T3) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Phyrra | Magic | Shadow Mistress / Shadow Matriarch (T3) | spell: Dark Bolt | Shadow magic Basic, Pathfinding Basic | Dark Bolt | 0 / 0 / 3 / 2 |
| Xundar | Might | Spectator / Beholder (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Ilphar | Magic | Spectator / Beholder (T4) | Shadow attunement | Shadow magic Basic, Shadow attunement Basic | Shadow Dart | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Malaroth | Might | Kharis | The minotaur Lord of the Labyrinth |
| Seyrissa | Magic | Phyrra; prefers Manticore | The oracle of the spider shrines |
| Kaelvorn | Might | Vaelrith; prefers Dark Raider | A human renegade who fought the surface wars for gold |
| Ozrael | Magic | Sabal | A blind seer who hears the deep |

## Stronghold

Faction group **Primal Fury** (no magic school, ADR-063, ADR-069) · native terrain rough, wasteland · rivals – · offensive machine **Catapult**

The Stronghold's heroes are of the clans' many peoples (ADR-412): Thrak, Kragash, Zhakar, Mograth, Ashka and Gorthak Ironjaw are orcs;
Grukk and Snikket are goblins; Urzog and Yazna are centaurs; Mazga is a harpy; Kurgh and Uthgar are ogres; Durgash is a cyclops;
Borka, Shara, Ugra, Vrolk, Nazgra and Sakra are humans. Five are women: Mazga, Shara, Yazna, Ashka and Sakra.

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Grukk | Might | Goblin / Hobgoblin (T1) | Melee | Melee Basic, Tactics Basic | — | 2 / 1 / 1 / 1 |
| Ugra | Magic | Goblin / Hobgoblin (T1) | Blood Rage | Primal Fury (1st) Basic, Treasury Basic | — | 0 / 0 / 3 / 2 |
| Mazga | Might | Harpy / Fury (T1) | +1 mercury a day | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Zhakar | Magic | Harpy / Fury (T1) | Warcry | Primal Fury (1st) Basic, Spell resistance Basic | — | 0 / 1 / 2 / 2 |
| Thrak | Might | Orc / Orc Berserker (T2) | Archery | Logistics Basic, Archery Basic | — | 2 / 1 / 1 / 1 |
| Mograth | Magic | Orc / Orc Berserker (T2) | Blood Rage | Primal Fury (1st) Basic, Logistics Basic | — | 0 / 0 / 3 / 2 |
| Kragash | Might | Wolf Rider / Wolf Raider (T2) | Treasury | Treasury Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Ashka | Magic | Wolf Rider / Wolf Raider (T2) | Warcry | Primal Fury (1st) Basic, Armor Basic | — | 0 / 1 / 2 / 2 |
| Urzog | Might | Centaur / Centaur Warchief (T3) | War Tempo | War Tempo Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Yazna | Magic | Centaur / Centaur Warchief (T3) | Blood Rage | Primal Fury (1st) Basic, Primal Fury (2nd) Basic | — | 0 / 1 / 2 / 2 |
| Borka | Might | Ogre / Ogre Mage (T3) | Archery | Archery Basic, Pathfinding Basic | — | 2 / 1 / 1 / 1 |
| Kurgh | Magic | Ogre / Ogre Mage (T3) | Blood Rage | Primal Fury (1st) Basic, Prospecting Basic | — | 0 / 0 / 3 / 2 |
| Shara | Might | Roc / Thunderbird (T4) | Tactics | Tactics Basic, Melee Basic | — | 2 / 1 / 1 / 1 |
| Vrolk | Magic | Roc / Thunderbird (T4) | Blood Rage | Primal Fury (1st) Basic, Pathfinding Basic | — | 0 / 0 / 3 / 2 |
| Durgash | Might | Cyclops / Cyclops King (T4) | Scouting | Scouting Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Nazgra | Magic | Cyclops / Cyclops King (T4) | Blood Rage | Primal Fury (1st) Basic, Primal Fury (2nd) Basic | — | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Gorthak Ironjaw | Might | Shara; prefers Orc | The Great Khan who united the clans |
| Sakra | Magic | Vrolk | A human storm-singer who calls the thunderbirds |
| Snikket | Might | Thrak; prefers Wolf Rider | A goblin cutthroat who rose to lead the raiders |
| Uthgar | Magic | Kurgh | An ogre magus who learned his spells from captured wizards |

## Bestiary

Faction group **Primal Fury** (no magic school, ADR-063, ADR-069) · native terrain swamp, shallow water · rivals – · offensive machine **Catapult**

Peoples: nine lizardfolk warriors and shamans, all male (Ssarkh, Vessk, Oszrak, Hissla, Sethek, Zhessk, Szask, Ssethrak, Krusk); the
minotaur Tharg; the elf ranger Ylsa; six human men (Kerrath, Mudjaw, Brakkis, Murrok, Gossk, Ruuk) and three human women (Ilthra,
Venna, Nhalla).

| Hero | Class | Preferred creature | Specialty | Starting skills | Starting spell | A / D / SP / K |
|---|---|---|---|---|---|---|
| Ssarkh | Might | Lizardman / Lizard Warrior (T1) | Melee | Melee Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Hissla | Magic | Lizardman / Lizard Warrior (T1) | Blood Rage | Primal Fury (1st) Basic, Treasury Basic | — | 0 / 0 / 3 / 2 |
| Kerrath | Might | Kappa / Kappa Shaman (T1) | +1 sulfur a day | Armor Basic, Melee Basic | — | 1 / 2 / 1 / 1 |
| Sethek | Magic | Kappa / Kappa Shaman (T1) | Warcry | Primal Fury (1st) Basic, Spell resistance Basic | — | 0 / 1 / 2 / 2 |
| Mudjaw | Might | Shaman / Witch Doctor (T2) | Archery | Archery Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Murrok | Magic | Shaman / Witch Doctor (T2) | Warcry | Primal Fury (1st) Basic, Logistics Basic | — | 0 / 0 / 3 / 2 |
| Vessk | Might | Mantis / Serpent Fly (T2) | War Tempo | War Tempo Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Zhessk | Magic | Mantis / Serpent Fly (T2) | Blood Rage | Primal Fury (1st) Basic, Primal Fury (2nd) Basic | — | 0 / 1 / 2 / 2 |
| Brakkis | Might | Basilisk / Greater Basilisk (T3) | Archery | Archery Basic, Leadership Basic | — | 2 / 1 / 1 / 1 |
| Ilthra | Magic | Basilisk / Greater Basilisk (T3) | Blood Rage | Primal Fury (1st) Basic, Prospecting Basic | — | 0 / 0 / 3 / 2 |
| Ylsa | Might | Owlbear / Elder Owlbear (T3) | Treasury | Treasury Basic, Spell resistance Basic | — | 1 / 2 / 1 / 1 |
| Gossk | Magic | Owlbear / Elder Owlbear (T3) | Warcry | Primal Fury (1st) Basic, Armor Basic | — | 0 / 1 / 2 / 2 |
| Tharg | Might | Gorgon / Mighty Gorgon (T4) | Tactics | Tactics Basic, Armor Basic | — | 2 / 1 / 1 / 1 |
| Venna | Magic | Gorgon / Mighty Gorgon (T4) | Blood Rage | Primal Fury (1st) Basic, Pathfinding Basic | — | 0 / 0 / 3 / 2 |
| Oszrak | Might | Wyvern / Wyvern Monarch (T4) | Scouting | Scouting Basic, Armor Basic | — | 1 / 2 / 1 / 1 |
| Szask | Magic | Wyvern / Wyvern Monarch (T4) | Blood Rage | Primal Fury (1st) Basic, Primal Fury (2nd) Basic | — | 0 / 1 / 2 / 2 |

Campaign heroes (ADR-298), never drawn at random; each copies a standard hero's specialty, skills and stats, and its preferred creature
unless the Copies column names another (ADR-518).

| Hero | Class | Copies | Who |
|---|---|---|---|
| Ssethrak | Might | Tharg | The Drowned King, oldest of the lizard lords |
| Nhalla | Magic | Hissla | A human witch of the sunken temple |
| Krusk | Might | Ssarkh | A lizardfolk champion of the fighting pits |
| Ruuk | Magic | Gossk | A human storm caller of the marsh villages |

## Conflux

The Firstborn's eight elemental wardens are all Magic campaign heroes (ADR-864). Conflux is a [non-playable town](lore.md). Each copies a standard mage's specialty,
starting skills and stats, magic school included; its preferred creature is its own element's line (the storm and frost wardens' are the air and
water spirits, whose upgrades are the Storm and Ice Elementals). Seven are elementals, one of each kind (earth, fire, void, energy,
magic, storm and ice), and Zephra is a djinn.

| Hero | Class | Preferred creature | Copies | Who |
|---|---|---|---|---|
| Orrath | Magic | Earth Spirit (T2) | Seraphine Lux (Academy) | An earth elemental, the warden of the mountain roots |
| Zephra | Magic | Wisp (T1) | Matthias Crane (Haven) | A djinn, the wind warden who rides the high storms |
| Ignar | Magic | Fire Spirit (T2) | Veshra (Inferno) | A fire elemental, the flame warden of the burning gate |
| Maerin | Magic | Void Elemental (T5) | Calen (Sylvan) | A void elemental, the warden of the dark beneath the drowned shore |
| Ilumiel | Magic | Void Elemental (T5) | Ansel Wren (Haven) | An energy elemental, the light warden, a voice of the Wheel itself |
| Kalderon | Magic | Psychic Elemental (T4) | Belzra (Inferno) | A magic elemental, the forge warden, smith of the elemental lords |
| Vaeyra | Magic | Air Spirit (T2) | Tariq (Academy) | A storm elemental, the storm warden of the high peaks |
| Hrimnar | Magic | Water Spirit (T2) | Qadir (Academy) | An ice elemental, the frost warden of the world's northern edge |

## Dragon Utopia

Dragon Utopia is a non-playable town. All eight campaign heroes are Might heroes who copy standard warriors (ADR-864). Five are dragons, two are
humans with patches of scales on the cheeks (no horns) and one is a dwarf (no horns).

| Hero | Class | Preferred creature | Copies | Who |
|---|---|---|---|---|
| Vharos | Might | Azure Dragon (T5) | Aldric Vane (Haven) | An old azure dragon, captain of the Wyrmguard |
| Seravyn | Might | Green Dragon (T5) | Ilvara (Dungeon) | A green dragon of the cliff eyries |
| Garundar | Might | Dragonyte (T4) | Faelar (Sylvan) | A dwarf, the old shield of the Utopia's gate |
| Kaira Ashwing | Might | Gold Dragon (T5) | Dorian Quill (Academy) | A human scout who maps the dragons' lost lands |
| Solvaric | Might | Haspid / Royal Haspid (T4) | Sabine Kell (Haven) | A wizard, the gold dragon's high priest |
| Nymeriss | Might | Faerie Dragon (T5) | Caelwyn (Sylvan) | A dark purple dragon, the faerie dragons' singer |
| Ruvak | Might | Red Dragon (T5) | Zarduk (Inferno) | A red dragon, the fire-speaker |
| Morvayne | Might | Black Dragon (T5) | Shyrran (Dungeon) | A black dragon, the keeper of old secrets |
