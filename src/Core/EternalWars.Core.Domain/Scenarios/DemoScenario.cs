using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>
/// Small deterministic sandbox used by the game, the 2D harness and tests until real maps exist:
/// two players with Haven and Inferno armies, resource piles, mines (one guarded), a chest, neutral monsters,
/// and an underground level reached through linked gates.
/// </summary>
public static class DemoScenario
{
    public const string Name = "Demo Valley";

    public static GameState Create(int width = 24, int height = 18, int seed = 1, bool withUnderground = true, ContentCatalogs? content = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 16);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 12);
        content ??= ContentCatalogs.Default;

        var map = new AdventureMap(width, height, withUnderground ? 2 : 1) { Name = DemoScenario.Name };
        // The one System.Random in the rules (ADR-521): the demo map's terrain has been drawn with it from the start, and a saved game or a
        // replay of this map builds it again from its seed, so another generator would break them. A seeded System.Random has kept its
        // numbers across platforms and .NET versions so far (.NET keeps the old algorithm for a seeded one), which is not a promise:
        // DemoScenarioTests pins the map it draws. Nothing after the map is built draws from it.
#pragma warning disable RS0030
        var random = new Random(seed);
        foreach (var position in map.Positions(level: 0))
        {
            map.SetTerrain(position, random.Next(100) switch
            {
                < 6 => TerrainType.Water,
                < 10 => TerrainType.Rock,
                < 16 => TerrainType.Rough,
                < 20 => TerrainType.Sand,
                < 23 => TerrainType.Swamp,
                < 27 => TerrainType.Highlands,
                < 30 => TerrainType.Wasteland,
                < 40 => TerrainType.Dirt,
                _ => TerrainType.Grass,
            });
        }

        if (withUnderground)
        {
            foreach (var position in map.Positions(level: 1))
            {
                map.SetTerrain(position, random.Next(100) < 25 ? TerrainType.Rock : TerrainType.Subterranean);
            }
        }
#pragma warning restore RS0030

        var players = new[]
        {
            new Player(new PlayerId(0), "Blue", isHuman: true),
            new Player(new PlayerId(1), "Red", isHuman: true),
        };

        var blueStart = new MapPosition(2, 2);
        var redStart = new MapPosition(width - 3, height - 3);
        var heroes = new[]
        {
            new Hero(
                new HeroId(1), "Orrin", players[0].Id, blueStart,
                Army.Of(new(BuiltInCreatures.Pikeman, 20), new(BuiltInCreatures.Archer, 12), new(BuiltInCreatures.Griffin, 4)),
                attack: 2, defense: 1, tactics: SkillLevel.Basic),
            new Hero(
                new HeroId(2), "Sandro", players[1].Id, redStart,
                Army.Of(new(BuiltInCreatures.HornedDemon, 22), new(BuiltInCreatures.HellHound, 8), new(BuiltInCreatures.Succubus, 5)),
                attack: 1, defense: 2),
        };

        var catalog = content.Objects;
        var objects = new List<MapObject>();
        Place(BuiltInMapObjects.PileId(ResourceType.Lumber), new MapPosition(4, 3));
        Place(BuiltInMapObjects.PileId(ResourceType.Gold), new MapPosition(3, 5));
        Place(BuiltInMapObjects.PileId(ResourceType.Ore), redStart.Offset(-2, -1));
        Place(BuiltInMapObjects.PileId(ResourceType.Sulfur), redStart.Offset(-1, -3));
        Place(BuiltInMapObjects.MineId(ResourceType.Lumber), new MapPosition(6, 1));
        Place(BuiltInMapObjects.MineId(ResourceType.Ore), redStart.Offset(-6, -1));
        Place(BuiltInMapObjects.MineId(ResourceType.Gold), new MapPosition((width / 2) - 1, (height / 2) - 1));
        Place(BuiltInMapObjects.TreasureChest, new MapPosition(width / 2, 2));

        // Neutrals: wolves near the blue start guard a gold pile, bandits sit on the road, trolls guard the centre mine.
        Monster(BuiltInCreatures.Wolf, 12, GuardDisposition.Aggressive, new MapPosition(4, 5));
        Place(BuiltInMapObjects.PileId(ResourceType.Gold), new MapPosition(5, 6));
        Monster(BuiltInCreatures.Bandit, null, GuardDisposition.Hostile, new MapPosition((width / 2) + 4, 6));
        ((Mine)objects.Single(o => o.Definition.Id == BuiltInMapObjects.MineId(ResourceType.Gold))).Guard = new GuardStack(BuiltInCreatures.Troll, 6);

        // A one-way shortcut from the blue side towards red.
        var entrance = (OneWayGateEntrance)Place(BuiltInMapObjects.OneWayMonolithEntrance, new MapPosition(1, 9));
        var exit = Place(BuiltInMapObjects.OneWayMonolithExit, new MapPosition(width - 2, 4));
        entrance.Exit = exit.Id;

        if (withUnderground)
        {
            var surfaceGate = (TwoWayGate)Place(BuiltInMapObjects.SubterraneanGate, new MapPosition(2, height - 4));
            var undergroundGate = (TwoWayGate)Place(BuiltInMapObjects.SubterraneanGate, new MapPosition(2, height - 4, 1));
            surfaceGate.LinkedGate = undergroundGate.Id;
            undergroundGate.LinkedGate = surfaceGate.Id;
            Place(BuiltInMapObjects.MineId(ResourceType.Crystal), new MapPosition(width - 6, 2, 1));
            Place(BuiltInMapObjects.PileId(ResourceType.Mercury), new MapPosition(5, height - 5, 1));
        }

        // A dirt road across the valley.
        for (var x = 1; x < width - 1; x++)
        {
            var tile = new MapPosition(x, 7);
            MakeWalkable(tile);
            map.SetRoad(tile, RoadType.Dirt);
        }

        // Starting tiles and object surroundings must be walkable whatever the random terrain was.
        foreach (var hero in heroes)
        {
            MakeWalkable(hero.Position);
        }

        ReliefShaper.Shape(map, objects);
        return new GameState(map, players, heroes, objects, content: content);

        void Monster(Common.CreatureId creature, int? count, GuardDisposition disposition, MapPosition position)
        {
            var monster = (MonsterGuard)Place(BuiltInMapObjects.Monster, position);
            (monster.Creature, monster.Count, monster.Disposition) = (creature, count, disposition);
        }

        MapObject Place(string definitionId, MapPosition topLeft)
        {
            var mapObject = MapObject.Create(new MapObjectId(objects.Count + 1), catalog.Get(definitionId), topLeft);
            var footprint = mapObject.Definition.Footprint;
            // The outside entrance already sits in the original walkable border (keep the demo terrain stable).
            var bottom = footprint == BuiltInMapObjects.MineFootprint ? footprint.Height - 1 : footprint.Height;
            for (var dy = -1; dy <= bottom; dy++)
            {
                for (var dx = -1; dx <= footprint.Width; dx++)
                {
                    MakeWalkable(topLeft.Offset(dx, dy));
                }
            }

            objects.Add(mapObject);
            return mapObject;
        }

        void MakeWalkable(MapPosition position)
        {
            if (map.Contains(position) && !content.Terrains.IsPassable(map.GetTerrain(position)))
            {
                map.SetTerrain(position, position.Level == 0 ? TerrainType.Grass : TerrainType.Subterranean);
            }
        }
    }
}
