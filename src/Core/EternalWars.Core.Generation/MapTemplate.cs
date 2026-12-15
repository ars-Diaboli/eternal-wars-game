using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Turns;

namespace EternalWars.Core.Generation;

/// <summary>What a zone is for (docs/design/random-maps.md).</summary>
public enum ZoneType
{
    /// <summary>A player's starting area; <see cref="TemplateZone.Owner"/> says whose.</summary>
    PlayerStart,

    /// <summary>A start area only the computer can take (the slot is left empty for humans).</summary>
    AiStart,

    /// <summary>Rich ground worth fighting for.</summary>
    Treasure,

    /// <summary>A crossing: little in it, many ways through.</summary>
    Junction,
}

/// <summary>How hard the neutral monsters of a zone are, relative to the creature tiers (the generator turns it into army power, ADR-064 follow-up).</summary>
public enum MonsterStrength
{
    None,
    Weak,
    Average,
    Strong,
}

/// <summary>
/// The map's monster strength (RMG-17, ADR-420), chosen at game start and on the editor's Generate panel as in HoMM3: it multiplies the power of
/// every guard the generator places (<see cref="MapMonsters.Percent"/>) on top of each zone's own <see cref="MonsterStrength"/>.
/// </summary>
public enum MapMonsterStrength
{
    /// <summary>The template's guards as they are.</summary>
    Normal,

    Weak,

    Strong,
}

/// <summary>What the map's monster strength does to a guard's power (ADR-420; placeholders for step 6's tuning).</summary>
public static class MapMonsters
{
    /// <summary>The choices in the order the screens offer them.</summary>
    public static IReadOnlyList<MapMonsterStrength> Choices { get; } = [MapMonsterStrength.Weak, MapMonsterStrength.Normal, MapMonsterStrength.Strong];

    /// <summary>The share of a guard's power the strength gives: weak 50 %, normal 100 %, strong 150 %.</summary>
    public static int Percent(MapMonsterStrength strength) => strength switch
    {
        MapMonsterStrength.Weak => 50,
        MapMonsterStrength.Strong => 150,
        _ => 100,
    };

    /// <summary>A guard's power under the strength: <paramref name="power"/> × <see cref="Percent"/>, at least 1 for a guard that has any.</summary>
    public static int Apply(int power, MapMonsterStrength strength) =>
        power <= 0 ? power : Math.Max(1, (int)Math.Round(power * Percent(strength) / 100.0, MidpointRounding.AwayFromZero));
}

/// <summary>How two zones are joined.</summary>
public enum ConnectionKind
{
    /// <summary>A passage on the border, guarded by <see cref="TemplateConnection.GuardValue"/> of neutral army power.</summary>
    Normal,

    /// <summary>A wide, unguarded passage.</summary>
    Wide,

    /// <summary>A pair of linked two-way gates, one in each zone (also the way across levels), guarded like a normal passage.</summary>
    Gate,

    /// <summary>
    /// Format v7 (ADR-112, RMG-11): a pair of linked portals (two-way monoliths) anywhere in the two zones, on any levels; the zones need not touch
    /// (the layout ignores the connection). Guarded on both ends like a gate.
    /// </summary>
    Portal,
}

/// <summary>What guards the passages of a normal connection (format v7, ADR-112, RMG-11, MAP-20).</summary>
public enum ConnectionGuard
{
    /// <summary>A neutral stack of <see cref="TemplateConnection.GuardValue"/> on the passage (the only guard of gates and portals).</summary>
    Monsters,

    /// <summary>A neutral garrison in the passage holding troops of <see cref="TemplateConnection.GuardValue"/>; whoever beats them flags it.</summary>
    Garrison,

    /// <summary>
    /// A border guard of <see cref="TemplateConnection.Colour"/> on the passage, which leaves after the first key holder; the Keymaster's Tent of that
    /// colour stands in the <see cref="TemplateConnection.From"/> zone, guarded by <see cref="TemplateConnection.GuardValue"/>.
    /// </summary>
    BorderGuard,

    /// <summary>Like <see cref="BorderGuard"/>, but a border gate: it stays and lets every key holder through.</summary>
    BorderGate,
}

/// <summary>
/// How a mirrored template's map is symmetric (format v8, ADR-070 RMG-9, ADR-117): zones and their <see cref="TemplateZone.Mirror"/> are laid out as images
/// of each other and share their rolls. Two players by an axis, four or eight (with the underground) by a quarter turn around the centre.
/// </summary>
public enum TemplateSymmetry
{
    None,

    /// <summary>Left and right are mirror images (the axis runs top to bottom).</summary>
    Vertical,

    /// <summary>Top and bottom are mirror images.</summary>
    Horizontal,

    /// <summary>Mirror images across the diagonal from the top left to the bottom right.</summary>
    Diagonal,

    /// <summary>One of the three axes, drawn from the seed.</summary>
    RandomAxis,

    /// <summary>A half turn around the map centre (two images).</summary>
    HalfTurn,

    /// <summary>A quarter turn around the map centre (four images).</summary>
    QuarterTurn,
}

/// <summary>How much rock lies about inside a zone besides the walls on its borders.</summary>
public enum ObstacleDensity
{
    None,
    Sparse,
    Normal,
    Dense,
}

/// <summary>Whether the mines of a zone have a guard on them.</summary>
public enum MineGuarding
{
    /// <summary>HoMM3 style: guarded by the zone's monster strength, except in start zones (and where the strength is none).</summary>
    Auto,

    /// <summary>Always guarded (a zone with no monsters uses weak ones).</summary>
    Always,

    Never,
}

/// <summary>A minimum and a maximum count (both inclusive).</summary>
public sealed record CountRange(int Min = 0, int Max = 0)
{
    public static CountRange None { get; } = new();

    public static CountRange Exactly(int count) => new(count, count);
}

/// <summary>
/// Treasure of a zone: piles (<see cref="TreasurePiles"/>) worth between <see cref="MinValue"/> and <see cref="MaxValue"/> gold each, either
/// <see cref="Count"/> of them or, from format v11 (ADR-418, RMG-21), <see cref="Density"/> per <see cref="TreasurePlacer.DensityArea"/> tiles of
/// the zone (HoMM3's meaning, so bigger zones get more). A band has exactly one of the two (<see cref="TemplateValidator"/>).
/// </summary>
public sealed record TreasureBand(int MinValue, int MaxValue, int? Count = null, int? Density = null)
{
    /// <summary>How many piles the band gives a zone of <paramref name="zoneTiles"/> tiles: its count, else its density per area, rounded.</summary>
    public int Piles(int zoneTiles) =>
        Count ?? (Density is { } density ? (int)Math.Round((double)Math.Max(0, zoneTiles) * density / TreasurePlacer.DensityArea, MidpointRounding.AwayFromZero) : 0);
}

/// <summary>
/// One area of the map. Its weight (<see cref="Size"/>) is relative to the other zones: the layout gives every zone a share of
/// the map in proportion.
/// </summary>
public sealed record TemplateZone
{
    /// <summary>Optional per-zone atmosphere (v14). A seeded choice uses the zone's biome palette.</summary>
    public ZoneAtmosphere? Atmosphere { get; init; }

    public bool? RandomAtmosphere { get; init; }

    public required string Id { get; init; }

    public ZoneType Type { get; init; } = ZoneType.Treasure;

    /// <summary>Player slot (0-based) of a start zone; null for the other types.</summary>
    public int? Owner { get; init; }

    /// <summary>
    /// Default team of a start zone's player (format v4, RMG-6): start zones with the same number are allies; none on every zone = free for all.
    /// Players may change teams at setup unless <see cref="MapTemplate.TeamsLocked"/>.
    /// </summary>
    public int? Team { get; init; }

    /// <summary>Relative size, at least 1.</summary>
    public int Size { get; init; } = 1;

    /// <summary>Map level: 0 is the surface, 1 the underground (only with <see cref="MapTemplate.Underground"/>).</summary>
    public int Level { get; init; }

    /// <summary>Towns of the zone owner's start (start zones: at least one).</summary>
    public CountRange PlayerTowns { get; init; } = CountRange.None;

    /// <summary>Towns nobody owns at the start.</summary>
    public CountRange NeutralTowns { get; init; } = CountRange.None;

    /// <summary>Town types the zone's neutral towns may be; null or empty = any playable town. A start zone's own town always follows its player.</summary>
    public IReadOnlyList<string>? TownTypes { get; init; }

    /// <summary>
    /// Start zones (format v3): buildings the player's towns have built at the start besides the default start (building id → level, e.g.
    /// <c>fort: 2</c>); dwellings go in <see cref="StartDwellings"/>.
    /// </summary>
    public IReadOnlyDictionary<string, int>? StartBuildings { get; init; }

    /// <summary>
    /// Start zones (format v3): one tier per dwelling the player's towns have built at the start (e.g. <c>[1, 2]</c>), each a line of that tier drawn
    /// from the seed. Without a tier-1 entry the player picks a tier-1 dwelling at setup (a computer player gets a random one).
    /// </summary>
    public IReadOnlyList<int>? StartDwellings { get; init; }

    /// <summary>At least this many mines of a resource (the generator may add more by richness).</summary>
    public IReadOnlyDictionary<ResourceType, int> Mines { get; init; } = new Dictionary<ResourceType, int>();

    /// <summary>Resource piles lying about besides the mines.</summary>
    public int ExtraPiles { get; init; }

    public IReadOnlyList<TreasureBand> Treasure { get; init; } = [];

    /// <summary>
    /// Obelisks in the zone (format v9, ADR-140, MAP-36): null = the generator's share of the map's <see cref="Domain.Objects.GrailRules.MaxObelisks"/>
    /// (split among the zones that leave it unset), 0 = none, else that many.
    /// </summary>
    public int? Obelisks { get; init; }

    public MonsterStrength Monsters { get; init; } = MonsterStrength.Average;

    /// <summary>Guards on the zone's mines (see <see cref="MineGuarding"/>).</summary>
    public MineGuarding MineGuards { get; init; } = MineGuarding.Auto;

    /// <summary>How much of the zone's ground off its free paths scenery fills (see <see cref="ObstacleFiller.SharePerMille"/>, ADR-416).</summary>
    public ObstacleDensity Obstacles { get; init; } = ObstacleDensity.Sparse;

    /// <summary>Terrains the zone may be painted with; null or empty = any passable terrain.</summary>
    public IReadOnlyList<TerrainType>? Terrains { get; init; }

    /// <summary>
    /// Mirrored templates (format v8, ADR-117): the zone this one turns into under one step of <see cref="MapTemplate.Symmetry"/> (the other side of the
    /// axis, the next quarter turn); null = its own image (a zone on the axis or in the centre). The zones of one cycle are alike in everything but
    /// the owner and team.
    /// </summary>
    public string? Mirror { get; init; }

    /// <summary>
    /// Template editor (format v8): where the zone's node stands in the zone graph, in graph units; null = laid out by the editor. Ignored by the
    /// generator.
    /// </summary>
    public double? GraphX { get; init; }

    public double? GraphY { get; init; }
}

/// <summary>
/// Roads the generator lays (stage 5, RMG-4): towns of a zone, passages between zones, and with a town in the zone its gates and the mines of
/// <see cref="Mines"/> closest to the town. The defaults are the user's: lumber mill and ore mine, gates on.
/// </summary>
public sealed record TemplateRoads
{
    public bool Enabled { get; init; } = true;

    public RoadType Type { get; init; } = RoadType.Dirt;

    /// <summary>For each resource, the zone's mine of it nearest the town gets a road.</summary>
    public IReadOnlyList<ResourceType> Mines { get; init; } = [ResourceType.Lumber, ResourceType.Ore];

    /// <summary>Whether gates of a zone with a town get a road.</summary>
    public bool Gates { get; init; } = true;
}

/// <summary>
/// The week and month events of a template's maps (format v6, ADR-073, ADR-075; as <see cref="WeekEventSettings"/> in a map): on or off, the
/// weeks before the first (0–8), the factions (town ids or <c>neutral</c>) whose creatures may be picked; null = the playable towns.
/// </summary>
public sealed record TemplateWeekEvents
{
    public bool Enabled { get; init; } = true;

    public int SkipWeeks { get; init; } = WeekEventSettings.DefaultSkipWeeks;

    public IReadOnlyList<string>? WeeklyFactions { get; init; }

    public IReadOnlyList<string>? MonthlyFactions { get; init; }

    public WeekEventSettings ToSettings() => new(Enabled, SkipWeeks, WeeklyFactions, MonthlyFactions);
}

/// <summary>A passage between two zones (undirected).</summary>
public sealed record TemplateConnection
{
    public required string From { get; init; }

    public required string To { get; init; }

    public ConnectionKind Kind { get; init; } = ConnectionKind.Normal;

    /// <summary>Neutral army power (creature value × count, as the AI measures it) guarding a normal or gate passage; 0 = unguarded.</summary>
    public int GuardValue { get; init; }

    /// <summary>How many passages the connection makes through the border (or pairs of gates, for a gate), spread along it. At least 1.</summary>
    public int Passages { get; init; } = 1;

    /// <summary>What guards a normal connection's passages (format v7); null = the template's <see cref="MapTemplate.ConnectionGuard"/>.</summary>
    public ConnectionGuard? Guard { get; init; }

    /// <summary>The Keymaster colour of a border guard or gate (format v7); null = one drawn from the seed.</summary>
    public ObjectColour? Colour { get; init; }

    /// <summary>
    /// The chance in percent (1–100) that the connection is made (format v7, RMG-13), drawn from the seed; a dropped connection the zones need to stay
    /// connected is made anyway.
    /// </summary>
    public int Chance { get; init; } = 100;
}

/// <summary>
/// A random map template (ADR-023, docs/design/random-maps.md): the zone graph a map is generated from. Pure data; the
/// <see cref="TemplateValidator"/> checks it, the generator (later) turns it into a map for a size, a player count and a seed.
/// </summary>
public sealed record MapTemplate
{
    /// <summary>Version of the <c>*.ewtemplate.json</c> format this model reads and writes; older files keep loading (bump on a format change).</summary>
    public const int CurrentFormatVersion = 14;

    public int FormatVersion { get; init; } = CurrentFormatVersion;

    public required string Name { get; init; }

    public string Description { get; init; } = "";

    /// <summary>The player counts the template supports; the start zones are for <see cref="MaxPlayers"/>.</summary>
    public int MinPlayers { get; init; } = 2;

    public int MaxPlayers { get; init; } = 2;

    /// <summary>At most this many of the players may be human; null = no limit.</summary>
    public int? MaxHumans { get; init; }

    /// <summary>The map sizes (<see cref="MapSizes.Standard"/>) the template is made for.</summary>
    public IReadOnlyList<int> Sizes { get; init; } = MapSizes.Standard;

    /// <summary>Whether the map has an underground level.</summary>
    public bool Underground { get; init; }

    /// <summary>The start zones' teams (<see cref="TemplateZone.Team"/>) may not be changed at game setup (format v4; as maps, ADR-032).</summary>
    public bool TeamsLocked { get; init; }

    /// <summary>
    /// The fewest teams a game on the template's maps may have, 2 to 8 (format v8, ADR-070, ADR-117); null = no limit. Generated maps carry it
    /// (<see cref="Domain.Game.GameState.MinTeams"/>), and the map editor may change it there.
    /// </summary>
    public int? MinTeams { get; init; }

    /// <summary>The most teams, 2 to 8 (format v8, ADR-117); null = no limit.</summary>
    public int? MaxTeams { get; init; }

    /// <summary>
    /// The most heroes a player may have on a generated map, 1 to <see cref="ScenarioRules.HeroLimit"/> (format v5, ADR-068); the generator may
    /// override it. It becomes the scenario's <see cref="ScenarioRules.MaxHeroes"/>.
    /// </summary>
    public int MaxHeroes { get; init; } = ScenarioRules.HeroLimit;

    /// <summary>
    /// The week and month events of generated maps (format v6, ADR-073, ADR-075): on or off, the weeks skipped and the factions. They become the
    /// scenario's <see cref="ScenarioRules.WeekEvents"/>.
    /// </summary>
    public TemplateWeekEvents WeekEvents { get; init; } = new();

    /// <summary>What guards the normal connections that name no guard of their own (format v7, ADR-112, RMG-11); monsters by default.</summary>
    public ConnectionGuard ConnectionGuard { get; init; } = ConnectionGuard.Monsters;

    /// <summary>Mirrored templates (format v8, ADR-117): how the map is symmetric; the zones name their images (<see cref="TemplateZone.Mirror"/>).</summary>
    public TemplateSymmetry Symmetry { get; init; } = TemplateSymmetry.None;

    /// <summary>
    /// A tournament template (format v10, ADR-366): its maps are tournaments (<see cref="ScenarioRules.Tournament"/>) for exactly two players, each
    /// in a part of the map of its own: the zones its start zone's connections reach (<see cref="Reach"/>), with no connection, gate or portal to
    /// the other's. The generator makes each part the player's start zone and allows one hero a player.
    /// </summary>
    public bool Tournament { get; init; }

    /// <summary>
    /// How the maps are held to each fairness measure (format v12, ADR-550): enforced, advisory or off; an older file enforces all three.
    /// </summary>
    public TemplateFairness Fairness { get; init; } = new();

    /// <summary>
    /// Whether the generator lays resource piles beside the mines' entrances (format v13, RMG-23, ADR-557: <see cref="SettlementPlacer.MinePileCount"/>);
    /// on by default, so an older file gets them.
    /// </summary>
    public bool MinePiles { get; init; } = true;

    public IReadOnlyList<TemplateZone> Zones { get; init; } = [];

    public IReadOnlyList<TemplateConnection> Connections { get; init; } = [];

    /// <summary>Roads (format v2; a v1 file gets the defaults).</summary>
    public TemplateRoads Roads { get; init; } = new();

    public int Levels => Underground ? 2 : 1;

    public TemplateZone? Zone(string id) => Zones.FirstOrDefault(z => z.Id == id);

    /// <summary>The zones the connections (of every kind) reach from zone <paramref name="from"/>, itself included; empty for an unknown zone.</summary>
    public IReadOnlySet<string> Reach(string from)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (Zone(from) is null)
        {
            return seen;
        }

        seen.Add(from);
        var queue = new Queue<string>([from]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in Connections.Where(c => c.From == current || c.To == current).Select(c => c.From == current ? c.To : c.From))
            {
                if (Zone(next) is not null && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return seen;
    }

    /// <summary>The guard a connection's passages get: its own, else the template's; only a normal connection has other than monsters.</summary>
    public ConnectionGuard GuardOf(TemplateConnection connection) =>
        connection.Kind == ConnectionKind.Normal ? connection.Guard ?? ConnectionGuard : ConnectionGuard.Monsters;

    /// <summary>The symmetry a map of this seed gets: <see cref="TemplateSymmetry.RandomAxis"/> becomes one of the three axes (stream <c>symmetry</c>).</summary>
    public TemplateSymmetry SymmetryFor(ulong seed) => Symmetry == TemplateSymmetry.RandomAxis
        ? new SeedStreams(seed).For("symmetry").Next(3) switch { 0 => TemplateSymmetry.Vertical, 1 => TemplateSymmetry.Horizontal, _ => TemplateSymmetry.Diagonal }
        : Symmetry;

    /// <summary>How many images a symmetry has (1 = none).</summary>
    public static int Order(TemplateSymmetry symmetry) => symmetry switch
    {
        TemplateSymmetry.None => 1,
        TemplateSymmetry.QuarterTurn => 4,
        _ => 2,
    };

    /// <summary>Each zone's image (index) under one step of the symmetry; the zone itself without symmetry, without a mirror or with an unknown one.</summary>
    public int[] MirrorOf()
    {
        var result = new int[Zones.Count];
        for (var i = 0; i < Zones.Count; i++)
        {
            var target = Symmetry == TemplateSymmetry.None || Zones[i].Mirror is not { } mirror ? -1 : Zones.ToList().FindIndex(z => z.Id == mirror);
            result[i] = target < 0 ? i : target;
        }

        return result;
    }

    /// <summary>
    /// The zone whose random rolls a zone uses (ADR-117, "mirrored zones share their rolls"): the first zone of its cycle under the symmetry; the zone
    /// itself in a template without symmetry, so such maps do not change.
    /// </summary>
    public int RollZone(int zone)
    {
        if (Symmetry == TemplateSymmetry.None)
        {
            return zone;
        }

        var mirror = MirrorOf();
        var least = zone;
        for (int next = mirror[zone], steps = 0; next != zone && steps < Zones.Count; next = mirror[next], steps++)
        {
            least = Math.Min(least, next);
        }

        return least;
    }

    /// <summary>The connection whose rolls (presence, guard, places) a connection uses: the first of its images; itself without symmetry.</summary>
    public int RollConnection(int connection)
    {
        if (Symmetry == TemplateSymmetry.None)
        {
            return connection;
        }

        var least = connection;
        var (a, b) = (Connections[connection].From, Connections[connection].To);
        var mirror = MirrorOf();
        int Index(string id) => Zones.ToList().FindIndex(z => z.Id == id);
        for (var step = 0; step < Order(TemplateSymmetry.QuarterTurn); step++)
        {
            (a, b) = (Zones[mirror[Index(a)]].Id, Zones[mirror[Index(b)]].Id);
            var image = Connections.ToList().FindIndex(c => (c.From == a && c.To == b) || (c.From == b && c.To == a));
            if (image >= 0)
            {
                least = Math.Min(least, image);
            }
        }

        return least;
    }
}
