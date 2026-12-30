using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>Which way a <see cref="MapSketch"/> mirrors what it places: none, left to right, or top to bottom.</summary>
internal enum MirrorAxis
{
    None,
    X,
    Y,
}

/// <summary>
/// Builds a hand-made map in code (the shipped maps, ADR-180): the terrain from rows of letters, roads and rivers from the corners they
/// turn at, objects by their top-left cell. While <see cref="Mirror"/> is set, every cell given is mirrored across the map, so one side's
/// layout written once makes the other side's.
/// </summary>
internal sealed class MapSketch
{
    private readonly ContentCatalogs _content;
    private readonly List<MapObject> _objects = [];

    public MapSketch(ContentCatalogs content, string name, string description, IReadOnlyList<string> rows)
    {
        _content = content;
        Map = new AdventureMap(rows[0].Length, rows.Count, 1) { Name = name, Description = description };
        for (var y = 0; y < rows.Count; y++)
        {
            if (rows[y].Length != Map.Width)
            {
                throw new ArgumentException($"Row {y} is {rows[y].Length} cells wide, not {Map.Width}.", nameof(rows));
            }

            for (var x = 0; x < Map.Width; x++)
            {
                Map.SetTerrain(new MapPosition(x, y), Terrain(rows[y][x]));
            }
        }
    }

    public AdventureMap Map { get; }

    /// <summary>The mirror applied to the cells given from now on.</summary>
    public MirrorAxis Mirror { get; set; }

    /// <summary>
    /// The terrain letters: g grass, d dirt, r rough, h highlands, f forest floor, w wasteland, s snow, l lava, a sand, m swamp, k rocky ground,
    /// i ice, c cursed lands, o coal mine, ~ water, # rock.
    /// </summary>
    public static TerrainType Terrain(char letter) => letter switch
    {
        'g' => TerrainType.Grass,
        'd' => TerrainType.Dirt,
        'r' => TerrainType.Rough,
        'h' => TerrainType.Highlands,
        'f' => TerrainType.ForestFloor,
        'w' => TerrainType.Wasteland,
        's' => TerrainType.Snow,
        'l' => TerrainType.Lava,
        'a' => TerrainType.Sand,
        'm' => TerrainType.Swamp,
        'k' => TerrainType.RockyGround,
        'i' => TerrainType.Ice,
        'c' => TerrainType.CursedLands,
        'o' => TerrainType.CoalMine,
        '~' => TerrainType.Water,
        '#' => TerrainType.Rock,
        _ => throw new ArgumentOutOfRangeException(nameof(letter), letter, "Unknown terrain letter."),
    };

    /// <summary>Left half, middle and the left half mirrored: rows of a map whose two sides are each other's mirror image.</summary>
    public static IReadOnlyList<string> MirroredX(IReadOnlyList<string> half, IReadOnlyList<string> middle) =>
        half.Select((row, y) => row + middle[y] + new string(row.Reverse().ToArray())).ToList();

    /// <summary>The cell given, mirrored by <see cref="Mirror"/>, for something <paramref name="width"/> × <paramref name="height"/> placed there.</summary>
    public MapPosition At(int x, int y, int width = 1, int height = 1) => Mirror switch
    {
        MirrorAxis.X => new MapPosition(Map.Width - x - width, y),
        MirrorAxis.Y => new MapPosition(x, Map.Height - y - height),
        _ => new MapPosition(x, y),
    };

    public MapObject Place(string definitionId, int x, int y)
    {
        var definition = _content.Objects.Get(definitionId);
        var mapObject = MapObject.Create(new MapObjectId(_objects.Count + 1), definition, At(x, y, definition.Footprint.Width, definition.Footprint.Height));
        if (Mirror == MirrorAxis.X && definition.CanMirror)
        {
            mapObject.WithOrientation(new Orientation(0, mirrored: true));
        }

        _objects.Add(mapObject);
        return mapObject;
    }

    /// <summary>Scenery rows, each by its top-left cell.</summary>
    public void Scenery(params ReadOnlySpan<(string Row, int X, int Y)> pieces)
    {
        foreach (var (row, x, y) in pieces)
        {
            Place($"scenery.{row}", x, y);
        }
    }

    /// <summary>A road through the cells given, straight or diagonal from each to the next.</summary>
    public void Road(RoadType road, params ReadOnlySpan<(int X, int Y)> corners) => Trace(corners, cell => Map.SetRoad(cell, road));

    /// <summary>A river through the cells given, straight or diagonal from each to the next.</summary>
    public void River(RiverType river, params ReadOnlySpan<(int X, int Y)> corners) => Trace(corners, cell => Map.SetRiver(cell, river));

    /// <summary>A town of <paramref name="type"/>, or a random one (ADR-126) that takes its owner's faction chosen on the new-game screen.</summary>
    public Town AddTown(TownTypeId? type, int x, int y, PlayerId? owner, string name)
    {
        var town = (Town)Place(BuiltInMapObjects.TownId(type ?? TownIds.Haven), x, y);
        (town.Owner, town.IsRandom) = (owner, type is null);
        town.Rename(name);
        return town;
    }

    /// <summary>A start town's first dwellings: every tier-1 line of its faction built, with a week's growth to hire.</summary>
    public void OpenFirstDwellings(Town town)
    {
        foreach (var line in _content.Creatures.BaseCreaturesOf(town.TownType).Where(l => l.Tier == 1))
        {
            town.SetDwelling(line.Id, 1);
            town.SetAvailable(line.Id, TownRules.WeeklyGrowth(_content.Buildings, town, line));
        }
    }

    public void Mine(ResourceType resource, int x, int y, PlayerId? owner = null, GuardStack? guard = null)
    {
        var mine = (Mine)Place(BuiltInMapObjects.MineId(resource), x, y);
        (mine.Owner, mine.Guard) = (owner, guard);
    }

    /// <summary>A signpost read from a neighbouring cell.</summary>
    public void Sign(int x, int y, string text) => ((SignPost)Place(BuiltInMapObjects.Sign, x, y)).Message = text;

    public void Pile(ResourceType resource, int x, int y, int amount) => ((ResourcePile)Place(BuiltInMapObjects.PileId(resource), x, y)).Amount = amount;

    public void Monster(Common.CreatureId creature, int count, int x, int y, GuardDisposition disposition = GuardDisposition.Hostile)
    {
        var monster = (MonsterGuard)Place(BuiltInMapObjects.Monster, x, y);
        (monster.Creature, monster.Count, monster.Disposition) = (creature, count, disposition);
    }

    public void Box(int x, int y, BoxContents contents, params CreatureStack[] guard)
    {
        var box = (PandorasBox)Place(BuiltInMapObjects.PandorasBox, x, y);
        (box.Contents, box.Guard) = (contents, guard);
    }

    public void WitchHut(int x, int y, string first, string second) => ((WitchHut)Place(BuiltInMapObjects.WitchHut, x, y)).Skills = [first, second];

    public void Dwelling(Common.CreatureId creature, int x, int y)
    {
        var site = BuiltInMapObjects.DwellingFor(_content.Objects.Get(BuiltInMapObjects.Dwelling), creature);
        _objects.Add(new CreatureDwelling(new MapObjectId(_objects.Count + 1), site, At(x, y, site.Footprint.Width, site.Footprint.Height), creature));
    }

    /// <summary>
    /// A hero placeholder (ADR-126): a random hero of its owner's faction. It keeps <paramref name="army"/> rather than its own starter
    /// stack, which ranges from a few tier-4 creatures to a tier-1 stack, so every player starts the arena with the same troops.
    /// </summary>
    public Hero AddRandomHero(int id, PlayerId owner, int x, int y, Army army) =>
        Hero.Create(new HeroId(id), owner, At(x, y), army, definition: null, new HeroSetup { Placeholder = true });

    public Hero AddHero(int id, PlayerId owner, int x, int y, string roster, Army army) =>
        Hero.Create(new HeroId(id), owner, At(x, y), army, _content.Heroes.Get(roster));

    /// <summary>
    /// <paramref name="owner"/>'s start zone (MP-4, ADR-199): the <paramref name="width"/> × <paramref name="height"/> tiles from the cell given,
    /// mirrored with the rest, so a LAN game may play the preparation day at once.
    /// </summary>
    public void StartZone(PlayerId owner, int x, int y, int width, int height)
    {
        var corner = At(x, y, width, height);
        for (var dy = 0; dy < height; dy++)
        {
            for (var dx = 0; dx < width; dx++)
            {
                Map.SetStartZone(corner.Offset(dx, dy), owner);
            }
        }
    }

    private void Trace(ReadOnlySpan<(int X, int Y)> corners, Action<MapPosition> paint)
    {
        var (x, y) = corners[0];
        paint(At(x, y));
        foreach (var (toX, toY) in corners[1..])
        {
            while ((x, y) != (toX, toY))
            {
                (x, y) = (x + Math.Sign(toX - x), y + Math.Sign(toY - y));
                paint(At(x, y));
            }
        }
    }

    /// <summary>The map with its players, heroes and the objects placed, its ground shaped (ADR-182).</summary>
    public GameState Build(IEnumerable<Player> players, IEnumerable<Hero> heroes)
    {
        ReliefShaper.Shape(Map, _objects);
        return new GameState(Map, players, heroes, _objects, content: _content);
    }

    /// <summary>The map, with the arena switch on (ADR-158).</summary>
    public GameState BuildArena(IEnumerable<Player> players, IEnumerable<Hero> heroes)
    {
        var state = Build(players, heroes);
        state.Setup.SetRules(ScenarioRules.Default with { Arena = true });
        return state;
    }
}
