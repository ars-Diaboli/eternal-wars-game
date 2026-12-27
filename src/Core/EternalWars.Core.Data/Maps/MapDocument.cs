using System.Text.Json.Serialization;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Data.Maps;

/// <summary>
/// On-disk representation of a map (<c>*.ewmap.json</c>). Terrain and roads are stored as one string per
/// row, one character per tile (see <see cref="TerrainCodes"/>, <see cref="RoadCodes"/>), so maps stay
/// readable and diff well in git.
/// </summary>
/// <remarks>
/// Version history: 1 = terrain, players, heroes. 2 = + description, map objects.
/// 3 = + roads, teams, one-way gates. 4 = + hero armies and stats, monsters, mine guards, guard mode,
/// optional chest values (omitted = rolled). 5 = + terrain codes b (beach), i (ice), = (shallow water),
/// c (cursed lands), k (rocky ground) (ADR-045); heroes may name a roster entry (<c>type</c>) and carry skill levels
/// (<c>skills</c>, replacing <c>tactics</c>) (ADR-048). 6 = + towns (<c>town</c> objects: owner, name, buildings, dwellings,
/// waiting creatures, garrison; ADR-046). 7 = + hero morale and luck (ADR-053). 8 = + hero Spell Power and Knowledge (ADR-055). 9 = + hero war machines (ADR-056). 10 = + victory and defeat conditions (ADR-057). 11 = + hero artifacts (worn and backpack) and artifact pickups (ADR-061). 12 = + creature dwellings (ADR-054).
/// 13 = guard mode per monster (<c>mode</c> on monsters) instead of the map-wide <c>guardMode</c>, which v4–v12 maps still
/// load onto every monster (ADR-065). 14 = + map marketplaces (<c>marketplace</c> objects, ADR-067).
/// 15 = + the most heroes a player may have (<c>rules.maxHeroes</c>, omitted = 8; ADR-068). 16 = + resource providers (<c>provider</c> objects:
/// water wheel, warehouses, windmill, mystical garden; ADR-068). 17 = + loot sites (<c>loot</c> objects: campfire, supply crates, traveler's wagon,
/// corpse, lean-to, warrior's tomb; ADR-068). 18 = + buff sites (<c>buff</c>) and training sites (<c>training</c>) and a player's own hero limit
/// (<c>maxHeroes</c> on a player slot; ADR-068). 19 = + signs (<c>sign</c>, with a message), observatories, hill forts, town gates, war machine
/// factories (<c>observatory</c>, <c>hillFort</c>, <c>townGate</c>, <c>factory</c>) and prisons (<c>prison</c>, optional hero and level; ADR-068).
/// 20 = + creature banks (<c>bank</c>; the tier is rolled when the game starts, ADR-068). 21 = a resource pile's <c>amount</c> may be left out,
/// to be rolled when the game starts (ADR-068). 22 = a resource provider may have an <c>owner</c> (ADR-079, TOWN-9) and the map may have
/// <c>rivers</c> (same shape as <c>roads</c>; ADR-079, MAP-26); + the Den of Thieves and the sanctuary (<c>denOfThieves</c>, <c>sanctuary</c>) and scenery (<c>scenery</c>, from <c>scenery.csv</c>); + cartographers, artifact merchants, refugee camps, sacrificial altars, sphinxes
/// (an optional riddle) and witch huts (optional skills). 23 = + deposits (<c>deposit</c>), Windows and Eyes of the Magi (<c>magiWindow</c>,
/// <c>magiEye</c>), Keymaster's Tents and border posts (<c>keymaster</c>, <c>borderPost</c>), map taverns (<c>tavern</c>) and garrisons
/// (<c>garrison</c>, optional owner and troops; ADR-082); the undead bank <c>bank.ruins</c> is <c>bank.crypt</c> (older ids still load).
/// 24 = + week and month events (<c>rules.weekEvents</c>: on or off, weeks skipped, factions; omitted = the default) and the Astrologer's Tower
/// (<c>astrologersTower</c>; ADR-084). 25 = + conditions to capture a map object, obtain or lose an artifact and release a prisoner, and deadlines
/// on victory conditions (<c>target</c>, <c>artifact</c>, <c>deadline</c>; ADR-094). 26 = + the map's difficulty (<c>rules.difficulty</c>, the
/// complexity the map's starting resources stand for in the ranking; omitted = Normal; ADR-101). 27 = + Pandora's Boxes (<c>pandorasBox</c>:
/// contents, an optional guard and message; ADR-100). 28 = + the team counts a game of the map may have (<c>minTeams</c>, <c>maxTeams</c>;
/// omitted = no limit; ADR-117). 29 = + a hero's spell book and spells (<c>spellBook</c>, <c>spells</c>; omitted = the roster's) and shrines
/// (<c>shrine</c>, an optional spell; ADR-120). 30 = + a town's fixed mage guild spells (<c>guildSpells</c> on a town: spell ids of the town's
/// school, at most 3 / 3 / 2 / 2 per level; omitted = all drawn when the game starts). 31 = + map events (<c>events</c>: the event tree, the variables and the event cells; omitted = none;
/// ADR-115). 32 = + quests (an event's <c>stages</c>) and the quest objects (<c>questSite</c>: Seer's Hut, Quest Guard, Quest Gate, each naming
/// its <c>quest</c>; ADR-115, EVT-5). 33 = + the loop and run actions (<c>repeat</c>, <c>while</c>, <c>runEvent</c>) and a Pandora's Box's hero
/// <c>event</c> (ADR-115, MAP-35). 34 = + campaign variables (the events' <c>keptVariables</c> and <c>takenVariables</c>: names of declared
/// variables; omitted = none; EVT-1 f). 35 = + map bans (<c>rules.bans</c>: heroes, artifacts, spells, skills; ADR-126), random monsters
/// (<c>randomTier</c> on a monster: 0 any tier, 1–7 that tier), random towns (<c>random</c> on a town) and hero placeholders (<c>placeholder</c> on a
/// hero), all drawn when the game starts. 36 = + the University and the War Academy (<c>skillSchool</c>; ADR-139). 37 = + the buried Grail
/// (<c>grail</c>: a cell; omitted = drawn when the game starts on a map with obelisks) and obelisks (<c>obelisk</c>; ADR-140). 38 = + the arena
/// switch (<c>rules.arena</c>; omitted = off) and combat places (<c>combatPlace</c>; ADR-097, ADR-100). 39 = + the ground's height
/// (<c>heights</c>, one character per tile corner, ADR-182; omitted = flat at 0; older maps get their terrain's heights). 40 = + start zones (<c>startZones</c>, one
/// character per tile: <c>.</c> none, <c>0</c>–<c>7</c> the player's number; omitted = none; MP-4, ADR-197). 41 = the difficulty's names (<c>rules.difficulty</c>)
/// are HoMM3's, Easy … Master; older maps' names move up one (ADR-225). 42 = + the map events' captured and battle events, dialogues and
/// the end of the game (<c>dialogue</c>, <c>endGame</c>; ADR-242). 43 = + how scenery lies (<c>turns</c>: quarter turns clockwise, 1 to 3, and
/// <c>mirrored</c> on a <c>scenery</c> object; omitted = as its definition draws it; ADR-252). 44 = + the map's rumours (<c>rules.rumours</c>),
/// the factions a player may take (<c>factions</c> on a player slot), a name on any object (<c>name</c>, which towns had already) and a hero's
/// <c>biography</c> and <c>portrait</c> (ADR-257). 45 = + the tournament switch (<c>rules.tournament</c>; omitted = off; ADR-366). 46 = + terrain codes t (tundra), o (stone circles),
/// m (coal mine) (ADR-473). 47 = + a map event message's <c>hint</c> (ADR-474; false in older maps). 48 = shallow water's bed under the water's surface: an older map's corners
/// round shallow water move below the sea level (ADR-478; an upgrade step). 49 = + the highest object id the map has given (<c>highestObjectId</c>,
/// when a removed object had it; omitted = the highest id on the map; ADR-522). 50 = the same for heroes (<c>highestHeroId</c>, ADR-568). 51 = optional atmosphere runs (ADR-574).
/// 52 = outside mine entrances with compact sites for tight older maps (ADR-599).
/// 53 = adjacent sites, facing and preserved older layouts (ADR-803). Older versions still
/// load: <see cref="MapSerializer"/> upgrades their JSON first (<see cref="MapMigrations"/>, ADR-174), so this record is the current format only.
/// </remarks>
public sealed record MapDocument
{
    public const int CurrentFormatVersion = 53;

    /// <summary>The format the document is in; a file read through <see cref="MapSerializer"/> has been upgraded to the current one.</summary>
    public int FormatVersion { get; init; } = CurrentFormatVersion;

    public required string Name { get; init; }

    public string Description { get; init; } = "";

    public required int Width { get; init; }

    public required int Height { get; init; }

    /// <summary>One entry per level (surface first); each is <see cref="Height"/> rows of <see cref="Width"/> chars.</summary>
    public required IReadOnlyList<IReadOnlyList<string>> Terrain { get; init; }

    /// <summary>Same shape as <see cref="Terrain"/>; omitted when the map has no roads.</summary>
    public IReadOnlyList<IReadOnlyList<string>>? Roads { get; init; }

    /// <summary>Same shape as <see cref="Terrain"/> (<see cref="RiverCodes"/>); omitted when the map has no rivers (v22).</summary>
    public IReadOnlyList<IReadOnlyList<string>>? Rivers { get; init; }

    /// <summary>
    /// The ground's height per tile corner (v39, ADR-182, <see cref="HeightCodes"/>): one entry per level, each <see cref="Height"/> + 1 rows of
    /// <see cref="Width"/> + 1 chars. Omitted when every corner is 0 (ground never shaped). A map older than v39 is upgraded with its terrain's
    /// heights (<see cref="MapMigrations"/>).
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>>? Heights { get; init; }

    /// <summary>
    /// Each player's start zone (v40, MP-4, ADR-197): same shape as <see cref="Terrain"/>, one character per tile, <c>.</c> for none and
    /// <c>0</c>–<c>7</c> for the player's number. Omitted when the map has none.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>>? StartZones { get; init; }

    public IReadOnlyList<PlayerSlotDocument> Players { get; init; } = [];

    /// <summary>The setup screen may not change the teams in <see cref="Players"/>.</summary>
    public bool TeamsLocked { get; init; }

    /// <summary>The fewest teams a game of the map may have, 2 to 8 (v28, ADR-117); null = no limit.</summary>
    public int? MinTeams { get; init; }

    /// <summary>The most teams a game of the map may have, 2 to 8 (v28, ADR-117); null = no limit.</summary>
    public int? MaxTeams { get; init; }

    /// <summary>Victory and defeat conditions (v10); omitted = the default: defeat every enemy.</summary>
    public ScenarioRulesDocument? Rules { get; init; }

    public IReadOnlyList<HeroPlacementDocument> Heroes { get; init; } = [];

    public IReadOnlyList<MapObjectDocument> Objects { get; init; } = [];

    /// <summary>The map events (v31, ADR-115), written as the domain's tree (<see cref="MapEventJson"/>); omitted = none.</summary>
    public Domain.MapEvents.MapEventSet? Events { get; init; }

    /// <summary>Where the author buried the Grail (v37, ADR-140); omitted = drawn when the game starts, on a map with obelisks.</summary>
    public CellDocument? Grail { get; init; }

    /// <summary>
    /// The highest id an object of the map has had (v49, ADR-522), written when it is above every id in <see cref="Objects"/> (the newest object
    /// was removed), so a new object never takes a removed one's id after a reload; omitted = the highest id in <see cref="Objects"/>.
    /// </summary>
    public int? HighestObjectId { get; init; }

    /// <summary>The highest id assigned to a hero when the hero holding that id has been removed.</summary>
    public int? HighestHeroId { get; init; }

    /// <summary>Optional horizontal runs of atmosphere overrides. Missing cells use the biome default (v51).</summary>
    public IReadOnlyList<AtmosphereRun>? Atmospheres { get; init; }
}

/// <summary>A cell of the map (v37): column, row and level.</summary>
public sealed record CellDocument(int X, int Y, int Level = 0);

/// <summary>
/// How a scenario is won and lost (v10, ADR-057). <see cref="StandardVictory"/> (the last team standing wins) and
/// <see cref="Elimination"/> (no towns and no heroes: out) are on unless set to false; <see cref="GraceDays"/> omitted = 7
/// (the days a player that lost its last town has to own one again; 0 = no countdown). <see cref="MaxHeroes"/> (v15) omitted = 8
/// (the most heroes a player may have at once). <see cref="WeekEvents"/> (v24) omitted = the default week and month events.
/// <see cref="Difficulty"/> (v26) omitted = none (counts as Normal; names before v41 were one step lower, ADR-225). <see cref="Arena"/> (v38, ADR-097) true makes the map an
/// arena (a day of preparation, then one battle decides the game; the conditions do not count); omitted = off. <see cref="Rumours"/> (v44,
/// ADR-257) the taverns tell one a week; omitted = none. <see cref="Tournament"/> (v45, ADR-366) true makes the map a tournament (two players build
/// up apart, then their heroes fight one battle); omitted = off.
/// </summary>
public sealed record ScenarioRulesDocument(
    IReadOnlyList<ConditionDocument>? Victory = null,
    IReadOnlyList<ConditionDocument>? Defeat = null,
    bool StandardVictory = true,
    bool Elimination = true,
    int? GraceDays = null,
    int? MaxHeroes = null,
    WeekEventsDocument? WeekEvents = null,
    Difficulty? Difficulty = null,
    BansDocument? Bans = null,
    bool? Arena = null,
    IReadOnlyList<string>? Rumours = null,
    bool? Tournament = null);

/// <summary>The map's bans (v35, ADR-126): roster hero, artifact, spell and skill ids; each list omitted when empty, the whole omitted when nothing is banned.</summary>
public sealed record BansDocument(
    IReadOnlyList<string>? Heroes = null,
    IReadOnlyList<string>? Artifacts = null,
    IReadOnlyList<string>? Spells = null,
    IReadOnlyList<string>? Skills = null);

/// <summary>
/// Week and month events (v24, ADR-073, ADR-075): <see cref="Enabled"/> false turns them off; <see cref="SkipWeeks"/> (0–8, omitted = 1) weeks pass
/// before the first; the factions (town ids or <c>neutral</c>) whose creatures may be picked, omitted = the playable towns.
/// </summary>
public sealed record WeekEventsDocument(
    bool Enabled = true,
    int? SkipWeeks = null,
    IReadOnlyList<string>? WeeklyFactions = null,
    IReadOnlyList<string>? MonthlyFactions = null);

/// <summary>
/// One condition; which fields apply depends on <see cref="Kind"/> (see <see cref="ConditionKind"/>). <see cref="Target"/> (an object or a
/// prison), <see cref="Artifact"/> and a victory condition's <see cref="Deadline"/> (an absolute day) are v25 (ADR-094).
/// </summary>
public sealed record ConditionDocument(
    ConditionKind Kind,
    int? Player = null,
    int? Town = null,
    int? Hero = null,
    ResourceType? Resource = null,
    int? Amount = null,
    int? Day = null,
    int? Target = null,
    Domain.Common.ArtifactId? Artifact = null,
    int? Deadline = null);

/// <param name="Name">Player name.</param>
/// <param name="IsHuman">Human or AI by default.</param>
/// <param name="Team">Default team; null = a team of its own (free-for-all).</param>
/// <param name="MaxHeroes">The player's own hero limit (v18, ADR-068); null = the map's.</param>
/// <param name="Factions">The factions (town types) the player may take (v44, ADR-257); null = any.</param>
public sealed record PlayerSlotDocument(string Name, bool IsHuman, int? Team = null, int? MaxHeroes = null, IReadOnlyList<Domain.Common.TownTypeId>? Factions = null);

/// <summary>
/// A starting hero. Stats and army are v4; older maps place heroes without an army. <see cref="Type"/> (v5) names a hero
/// of the roster, whose class, preferred creature and specialty come with it; <see cref="Skills"/> (v5) are skill levels
/// by skill id (v4's <c>tactics</c> is upgraded into them). <see cref="Level"/> is the map level (surface 0).
/// <see cref="Morale"/> and <see cref="Luck"/> (v7, −5…+5) are omitted when 0. <see cref="SpellPower"/> and
/// <see cref="Knowledge"/> (v8) are omitted when 0; a roster hero then keeps the roster's values. <see cref="WarMachines"/>
/// (v9) is omitted for the starting set (the offensive machine only). <see cref="Artifacts"/> (worn, each in the slot its
/// definition names) and <see cref="Backpack"/> are artifact ids (v11), omitted when empty. <see cref="SpellBook"/> and <see cref="Spells"/>
/// (v29, ADR-120) replace the roster's book and spells; omitted = the roster's. <see cref="Placeholder"/> (v35, ADR-126): the hero becomes a
/// random roster hero of its owner's faction when the game starts (its army, artifacts, place and level stay); omitted = false.
/// <see cref="Biography"/> and <see cref="Portrait"/> (v44, ADR-257): the author's story of the hero and the roster hero whose portrait it shows;
/// omitted = none and its own roster entry's.
/// </summary>
public sealed record HeroPlacementDocument(
    int Id,
    string Name,
    int Owner,
    int X,
    int Y,
    int Level = 0,
    int Attack = 0,
    int Defense = 0,
    IReadOnlyList<ArmySlotDocument>? Army = null,
    Domain.Common.HeroTypeId? Type = null,
    IReadOnlyDictionary<Domain.Common.SkillId, SkillLevel>? Skills = null,
    int? Morale = null,
    int? Luck = null,
    int? SpellPower = null,
    int? Knowledge = null,
    IReadOnlyList<WarMachineSlot>? WarMachines = null,
    IReadOnlyList<Domain.Common.ArtifactId>? Artifacts = null,
    IReadOnlyList<Domain.Common.ArtifactId>? Backpack = null,
    bool? SpellBook = null,
    IReadOnlyList<Domain.Common.SpellId>? Spells = null,
    bool? Placeholder = null,
    string? Biography = null,
    Domain.Common.HeroTypeId? Portrait = null);

/// <summary>One occupied army slot (0–6).</summary>
public sealed record ArmySlotDocument(int Slot, Domain.Common.CreatureId Creature, int Count);

/// <summary>A guard stack; <see cref="Count"/> omitted = rolled from the creature tier at game start.</summary>
public sealed record GuardDocument(Domain.Common.CreatureId Creature, int? Count = null);

/// <summary>
/// A placed object. <see cref="Definition"/> refers to a <c>MapObjectDefinition</c> id; the
/// <c>kind</c> discriminator selects the subtype carrying per-instance state; the names and subtypes are registered in
/// <see cref="MapConverter.ObjectCodecs"/> (ADR-166), not in attributes here.
/// </summary>
public abstract record MapObjectDocument
{
    /// <summary>Quarter turns clockwise after mirroring (v43 scenery, v53 gates).</summary>
    public int? Turns { get; init; }

    /// <summary>Flip the footprint and mesh left to right (v43 scenery, v53 asymmetric sites).</summary>
    public bool? Mirrored { get; init; }

    /// <summary>Keep the original entrance and occupied cells when an older map is saved again.</summary>
    public bool? LegacySite { get; init; }

    public required int Id { get; init; }

    public required string Definition { get; init; }

    public required int X { get; init; }

    public required int Y { get; init; }

    public int Level { get; init; }

    /// <summary>The name the author gave the object (v44, ADR-257; a town's since v6); omitted = none (a town: its definition's).</summary>
    public string? Name { get; init; }
}

/// <summary>A creature dwelling on the map (v12); <see cref="Available"/> omitted = one week's growth when the game starts.</summary>
public sealed record DwellingDocument : MapObjectDocument
{
    public required Domain.Common.CreatureId Creature { get; init; }

    public int? Owner { get; init; }

    public int? Available { get; init; }
}

/// <summary>A marketplace on the map (v14); it has no state besides its place.</summary>
public sealed record MarketplaceDocument : MapObjectDocument;

/// <summary>A resource provider (v16, ADR-068); what it gives comes from its definition, the weekly visits are game state.</summary>
public sealed record ResourceProviderDocument : MapObjectDocument
{
    public int? Owner { get; init; }
}

/// <summary>A loot site (v17, ADR-068); what it gives comes from its definition and is rolled on the first visit.</summary>
public sealed record LootSiteDocument : MapObjectDocument;

/// <summary>A buff site (v18, ADR-068); what it gives comes from its definition.</summary>
public sealed record BuffSiteDocument : MapObjectDocument;

/// <summary>A training site (v18, ADR-068); what it gives comes from its definition.</summary>
public sealed record TrainingSiteDocument : MapObjectDocument;

/// <summary>A sign post (v19, ADR-068) and its message.</summary>
public sealed record SignDocument : MapObjectDocument
{
    public string Message { get; init; } = "";
}

/// <summary>A creature bank (v20, ADR-068); which bank comes from its definition, the tier is rolled in the game.</summary>
public sealed record CreatureBankDocument : MapObjectDocument;

/// <summary>A deposit (v23, ADR-070): which mine it becomes and its price come from its definition.</summary>
public sealed record DepositDocument : MapObjectDocument
{
    public bool? Compact { get; init; }
}

/// <summary>A Window of the Magi (v23, ADR-070); the colour comes from its definition.</summary>
public sealed record MagiWindowDocument : MapObjectDocument;

/// <summary>An Eye of the Magi (v23, ADR-070); the colour comes from its definition.</summary>
public sealed record MagiEyeDocument : MapObjectDocument;

/// <summary>A Keymaster's Tent (v23, ADR-071); the colour comes from its definition, the keys players hold are game state.</summary>
public sealed record KeymasterDocument : MapObjectDocument;

/// <summary>A border guard or gate (v23, ADR-071); colour and kind come from its definition.</summary>
public sealed record BorderPostDocument : MapObjectDocument;

/// <summary>A Seer's Hut, Quest Guard or Quest Gate (v32, EVT-5; the kind comes from its definition): the quest event it runs (omitted = none).</summary>
public sealed record QuestSiteDocument : MapObjectDocument
{
    public string? Quest { get; init; }
}

/// <summary>A map tavern (v23, ADR-070); its weekly pool is drawn in the game.</summary>
public sealed record MapTavernDocument : MapObjectDocument;

/// <summary>A garrison (v23, ADR-070): its owner, if any, and the troops inside (a neutral garrison's guards).</summary>
public sealed record GarrisonDocument : MapObjectDocument
{
    public int? Owner { get; init; }

    public IReadOnlyList<ArmySlotDocument>? Troops { get; init; }
}

/// <summary>
/// A Pandora's Box (v27, ADR-100): what it gives (each field omitted when nothing), its <see cref="Guard"/> (omitted = none) and a
/// <see cref="Message"/> shown when it opens. <see cref="Skills"/> are levels by skill id; <see cref="Morale"/> and <see cref="Luck"/> last until the
/// next battle. <see cref="Event"/> (v33) names the hero event run for the opener (omitted = none).
/// </summary>
public sealed record PandorasBoxDocument : MapObjectDocument
{
    public string? Event { get; init; }

    public IReadOnlyDictionary<ResourceType, int>? Resources { get; init; }

    public int? Experience { get; init; }

    public int? Mana { get; init; }

    public int? Morale { get; init; }

    public int? Luck { get; init; }

    public int? Attack { get; init; }

    public int? Defense { get; init; }

    public int? SpellPower { get; init; }

    public int? Knowledge { get; init; }

    public IReadOnlyDictionary<Domain.Common.SkillId, SkillLevel>? Skills { get; init; }

    public IReadOnlyList<Domain.Common.ArtifactId>? Artifacts { get; init; }

    public IReadOnlyList<StackDocument>? Creatures { get; init; }

    public IReadOnlyList<StackDocument>? Guard { get; init; }

    public string? Message { get; init; }
}

/// <summary>A creature stack outside an army's slots (a Pandora's Box's creatures and guard, v27).</summary>
public sealed record StackDocument(Domain.Common.CreatureId Creature, int Count);

/// <summary>A Den of Thieves (v22, ADR-079).</summary>
public sealed record DenOfThievesDocument : MapObjectDocument;

/// <summary>An Astrologer's Tower (v24, ADR-084).</summary>
public sealed record AstrologersTowerDocument : MapObjectDocument;

/// <summary>A sanctuary (v22, ADR-079).</summary>
public sealed record SanctuaryDocument : MapObjectDocument;

/// <summary>Scenery (v22, ADR-079): which piece comes from its definition.</summary>
public sealed record SceneryDocument : MapObjectDocument;

/// <summary>A cartographer (v22, ADR-079); the level comes from its definition.</summary>
public sealed record CartographerDocument : MapObjectDocument;

/// <summary>An artifact merchant (v22, ADR-079); its stock is rolled in the game.</summary>
public sealed record ArtifactMerchantDocument : MapObjectDocument;

/// <summary>A refugee camp (v22, ADR-079); its creatures are rolled every week.</summary>
public sealed record RefugeeCampDocument : MapObjectDocument;

/// <summary>A sacrificial altar (v22, ADR-079).</summary>
public sealed record SacrificialAltarDocument : MapObjectDocument;

/// <summary>A sphinx (v22, ADR-079); a riddle of the author's needs all four texts, none = drawn from the riddle table.</summary>
public sealed record SphinxDocument : MapObjectDocument
{
    public string? Question { get; init; }

    public string? Answer { get; init; }

    public string? Wrong1 { get; init; }

    public string? Wrong2 { get; init; }
}

/// <summary>A shrine (v29, ADR-120); <see cref="Spell"/> omitted = one of its level drawn when the game starts.</summary>
public sealed record ShrineDocument : MapObjectDocument
{
    public Domain.Common.SpellId? Spell { get; init; }
}

/// <summary>A University or War Academy (v36, ADR-139; which one comes from its definition); the lessons are drawn in the game.</summary>
public sealed record SkillSchoolDocument : MapObjectDocument;

/// <summary>An obelisk (v37, ADR-140); the players' visits are made in the game.</summary>
public sealed record ObeliskDocument : MapObjectDocument;

/// <summary>An arena's combat place (v38, ADR-097); which way the attacker comes from comes from its definition.</summary>
public sealed record CombatPlaceDocument : MapObjectDocument;

/// <summary>A witch hut (v22, ADR-079); <see cref="Skills"/> omitted = two rolled when the game starts.</summary>
public sealed record WitchHutDocument : MapObjectDocument
{
    public IReadOnlyList<Domain.Common.SkillId>? Skills { get; init; }
}

/// <summary>An observatory (v19, ADR-068).</summary>
public sealed record ObservatoryDocument : MapObjectDocument;

/// <summary>A hill fort (v19, ADR-068).</summary>
public sealed record HillFortDocument : MapObjectDocument;

/// <summary>A town gate (v19, ADR-068).</summary>
public sealed record TownGateDocument : MapObjectDocument;

/// <summary>A war machine factory (v19, ADR-068).</summary>
public sealed record WarMachineFactoryDocument : MapObjectDocument;

/// <summary>A prison (v19, ADR-068); <see cref="Hero"/> (a roster id) and <see cref="PrisonerLevel"/> omitted = drawn when the game starts.</summary>
public sealed record PrisonDocument : MapObjectDocument
{
    public Domain.Common.HeroTypeId? Hero { get; init; }

    public int? PrisonerLevel { get; init; }
}

/// <summary>An artifact on the map (v11); <see cref="Artifact"/> omitted = rolled from the definition's tier at game start.</summary>
public sealed record ArtifactPickupDocument : MapObjectDocument
{
    public Domain.Common.ArtifactId? Artifact { get; init; }
}

public sealed record ResourcePileDocument : MapObjectDocument
{
    /// <summary>The fixed amount; left out (v21) when it is rolled at game start (ADR-068). Every pile before v21 has one.</summary>
    public int? Amount { get; init; }
}

public sealed record MineDocument : MapObjectDocument
{
    public bool? Compact { get; init; }

    public int? Owner { get; init; }

    public GuardDocument? Guard { get; init; }
}

/// <summary>Gold and experience are both set (fixed by the author) or both omitted (rolled when opened, v4).</summary>
public sealed record TreasureChestDocument : MapObjectDocument
{
    public int? Gold { get; init; }

    public int? Experience { get; init; }
}

/// <summary>A two-way gate (subterranean gate, two-way monolith). Kept as "gate" for v2 compatibility.</summary>
public sealed record GateDocument : MapObjectDocument
{
    public int? LinkedGate { get; init; }
}

public sealed record GateEntranceDocument : MapObjectDocument
{
    public int? Exit { get; init; }
}

public sealed record GateExitDocument : MapObjectDocument;

/// <summary>A neutral monster (v4).</summary>
public sealed record MonsterDocument : MapObjectDocument
{
    public required Domain.Common.CreatureId Creature { get; init; }

    /// <summary>Omitted = rolled from the creature tier at game start.</summary>
    public int? Count { get; init; }

    public GuardDisposition Disposition { get; init; } = GuardDisposition.Aggressive;

    public bool NeverFlees { get; init; }

    /// <summary>How this stack guards its surroundings (v13, ADR-065); omitted = <see cref="GuardMode.Classic"/>.</summary>
    public GuardMode? Mode { get; init; }

    /// <summary>
    /// A random monster (v35, ADR-126): 0 = any tier, 1–7 = that tier; its creature is drawn when the game starts and <see cref="Creature"/> only
    /// shows it in the editor. Omitted = the creature as placed.
    /// </summary>
    public int? RandomTier { get; init; }
}

/// <summary>
/// A town (v6). <see cref="Buildings"/> omitted = the default start (town hall 1, fort 1, tavern 1); <see cref="Dwellings"/> map
/// creature lines (base creature ids) to 1 built or 2 upgraded; <see cref="Available"/> are creatures waiting per line.
/// </summary>
public sealed record TownDocument : MapObjectDocument
{
    public int? Owner { get; init; }

    public IReadOnlyDictionary<Domain.Common.BuildingId, int>? Buildings { get; init; }

    public IReadOnlyDictionary<Domain.Common.CreatureId, int>? Dwellings { get; init; }

    public IReadOnlyDictionary<Domain.Common.CreatureId, int>? Available { get; init; }

    public IReadOnlyList<ArmySlotDocument>? Garrison { get; init; }

    /// <summary>Absolute day of the town's last build (saved games; one build per day).</summary>
    public int? LastBuilt { get; init; }

    /// <summary>
    /// The spells the town's mage guild is fixed to teach (v30): spell ids of the town's school, at most 3 / 3 / 2 / 2 per spell level; the rest of
    /// each level is drawn when the game starts. Omitted = everything drawn. The spell buildings of other schools always draw theirs.
    /// </summary>
    public IReadOnlyList<Domain.Common.SpellId>? GuildSpells { get; init; }

    /// <summary>
    /// A random town (v35, ADR-126): its faction is drawn when the game starts (an owned town takes its owner's chosen faction); the definition
    /// only shows it in the editor. Omitted = false.
    /// </summary>
    public bool? Random { get; init; }
}

public sealed record AtmosphereRun(int Level, int X, int Y, int Length, ZoneAtmosphere Settings);
