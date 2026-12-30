using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests;

/// <summary>
/// Builds small worlds from ASCII art so tests read like the situation they describe.
/// Legend: <c>.</c> grass, <c>d</c> dirt, <c>s</c> swamp, <c>r</c> rough, <c>l</c> lava, <c>~</c> water, <c>#</c> rock,
/// <c>A</c>/<c>C</c> heroes <see cref="A"/>/<see cref="C"/> (player 0), <c>B</c> hero <see cref="B"/> (player 1), all on grass.
/// Every hero starts with <see cref="DefaultArmy"/> (map speed 3, so 1500 movement points a day).
/// Roads: <see cref="Road"/>.
/// </summary>
internal static class TestWorld
{
    public static readonly HeroId A = new(1);
    public static readonly HeroId B = new(2);
    public static readonly HeroId C = new(3);
    public static readonly PlayerId Blue = new(0);
    public static readonly PlayerId Red = new(1);

    /// <summary>10 footmen: slow enough (map speed 3) to keep the no-army movement base of 1500.</summary>
    public static Army DefaultArmy() => Army.Of(new CreatureStack(BuiltInCreatures.Footman, 10));

    /// <summary>
    /// For AI tests whose Red hero B only stands in as an enemy within a day's reach: Blue's AI reads B's 10 footmen as "a pack" (10–19) and
    /// takes them for 14 (ADR-125), so A gets 12 footmen, enough to hold against that without daring to attack it.
    /// </summary>
    public static void Steady(GameState state) => state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 12));

    public static GameState Create(params string[] rows) => CreateLevels(rows);

    public static GameState Create(GameOptions options, params string[] rows) => CreateLevels(options, rows);

    public static GameState CreateLevels(params string[][] levels) => CreateLevels(GameOptions.Default, levels);

    public static GameState CreateLevels(GameOptions options, params string[][] levels)
    {
        var map = new AdventureMap(levels[0][0].Length, levels[0].Length, levels.Length);
        var heroes = new List<Hero>();
        for (var level = 0; level < levels.Length; level++)
        {
            for (var y = 0; y < levels[level].Length; y++)
            {
                for (var x = 0; x < levels[level][y].Length; x++)
                {
                    var position = new MapPosition(x, y, level);
                    var symbol = levels[level][y][x];
                    map.SetTerrain(position, symbol switch
                    {
                        'd' => TerrainType.Dirt,
                        's' => TerrainType.Swamp,
                        'r' => TerrainType.Rough,
                        'l' => TerrainType.Lava,
                        '~' => TerrainType.Water,
                        '#' => TerrainType.Rock,
                        _ => TerrainType.Grass,
                    });

                    if (symbol == 'A')
                    {
                        heroes.Add(new Hero(A, "Alpha", Blue, position, DefaultArmy()));
                    }
                    else if (symbol == 'B')
                    {
                        heroes.Add(new Hero(B, "Bravo", Red, position, DefaultArmy()));
                    }
                    else if (symbol == 'C')
                    {
                        heroes.Add(new Hero(C, "Charlie", Blue, position, DefaultArmy()));
                    }
                }
            }
        }

        var players = new[] { new Player(Blue, "Blue", true), new Player(Red, "Red", true) };
        return new GameState(map, players, heroes, options: options);
    }

    /// <summary>Starts a session; by default every tile is pre-explored so fog does not interfere.</summary>
    public static GameSession Start(GameState state, bool revealAll = true)
    {
        if (revealAll)
        {
            foreach (var player in state.Players)
            {
                state.Fog.RevealAll(player.Id);
            }
        }

        var session = new GameSession(state);
        session.Start();
        return session;
    }

    public static T Add<T>(GameState state, string definitionId, int x, int y, int level = 0)
        where T : MapObject => Add<T>(state, MapObjectCatalog.Default.Get(definitionId), x, y, level);

    /// <summary>Choose the recruit before indexing the dwelling so its occupied cells match its line.</summary>
    public static CreatureDwelling AddDwelling(GameState state, CreatureId creature, int x, int y, int level = 0)
    {
        var site = state.ObjectCatalog.Get(BuiltInMapObjects.Dwelling);
        var dwelling = new CreatureDwelling(state.NextObjectId(), site, new MapPosition(x, y, level), creature);
        state.AddObject(dwelling);
        return dwelling;
    }

    /// <summary>Anchor a visit at a fixed point in the ASCII map, regardless of the building around it.</summary>
    public static T AddAtEntrance<T>(GameState state, string definitionId, int x, int y, int level = 0)
        where T : MapObject
    {
        var definition = MapObjectCatalog.Default.Get(definitionId);
        var (dx, dy) = definition.Footprint.VisitOffset;
        return Add<T>(state, definition, x - dx, y - dy, level);
    }

    /// <summary>For scenarios that specifically exercise the approach or occupancy of a pre-v53 map.</summary>
    public static T AddLegacy<T>(GameState state, string definitionId, int x, int y, int level = 0)
        where T : MapObject => Add<T>(state, BuiltInMapObjects.Legacy(MapObjectCatalog.Default.Get(definitionId)), x, y, level);

    private static T Add<T>(GameState state, MapObjectDefinition definition, int x, int y, int level)
        where T : MapObject
    {
        var mapObject = MapObject.Create(state.NextObjectId(), definition, new MapPosition(x, y, level));
        state.AddObject(mapObject);
        return (T)mapObject;
    }

    /// <summary>
    /// Every player looks again at what it sees, as when a rule places an object (VisibilityService): objects added once the game runs are then
    /// remembered by whoever sees them, so the players' routes know them (ADR-542).
    /// </summary>
    public static void LookAgain(GameState state)
    {
        foreach (var player in state.Players)
        {
            state.Memory.Refresh(state, player.Id);
        }
    }

    /// <summary>Places a town of <paramref name="townType"/> with its top-left at (x, y); its entrance is (x + 3, y + 6).</summary>
    public static Town AddTown(GameState state, string townType, int x, int y, PlayerId? owner = null)
    {
        var town = Add<Town>(state, BuiltInMapObjects.TownId(townType), x, y);
        town.Owner = owner;
        return town;
    }

    /// <summary>Lays a road on row <paramref name="y"/> from <paramref name="fromX"/> to <paramref name="toX"/> inclusive.</summary>
    public static void Road(GameState state, int y, int fromX, int toX, RoadType type = RoadType.Dirt)
    {
        for (var x = fromX; x <= toX; x++)
        {
            state.Map.SetRoad(new MapPosition(x, y), type);
        }
    }

    public static void Link(TwoWayGate first, TwoWayGate second)
    {
        first.LinkedGate = second.Id;
        second.LinkedGate = first.Id;
    }
}
