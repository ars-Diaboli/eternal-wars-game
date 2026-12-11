using System.Text;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Scenarios;

namespace EternalWars.Core.Tests.Domain;

public sealed class DemoScenarioTests
{
    private static readonly string Pin = Path.Combine(Pinned.Folder(), "DemoScenario.surface.txt");

    /// <summary>
    /// The demo map is the one place the rules draw from <c>System.Random</c> (ADR-521): a save or a replay of it builds the map again
    /// from its seed, so the numbers a seeded one gives must not move under them. One letter a tile, a row a line.
    /// </summary>
    [Fact]
    public void TheDemoMapsSurface_IsTheOneItsSeedHasAlwaysDrawn()
    {
        var map = DemoScenario.Create().Map;
        var text = new StringBuilder();
        for (var y = 0; y < map.Height; y++)
        {
            for (var x = 0; x < map.Width; x++)
            {
                text.Append(Letter(map.GetTerrain(new MapPosition(x, y, 0))));
            }

            text.Append('\n');
        }

        Pinned.Check(
            Pin,
            text.ToString(),
            "The demo map's terrain changed: saved games and replays of the demo map rebuild it from its seed and would no longer match.");
    }

    [Fact]
    public void TheSameSeed_DrawsTheSameMapTwice()
    {
        var first = DemoScenario.Create(seed: 7).Map;
        var second = DemoScenario.Create(seed: 7).Map;

        Assert.All(first.Positions(level: 0), position => Assert.Equal(first.GetTerrain(position), second.GetTerrain(position)));
    }

    private static char Letter(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => '~',
        TerrainType.Rock => '#',
        TerrainType.Grass => '.',
        TerrainType.Swamp => 'm',
        TerrainType.Sand => 's',
        TerrainType.Rough => 'r',
        TerrainType.Dirt => 'd',
        TerrainType.Highlands => 'H',
        TerrainType.Wasteland => 'W',
        _ => throw new InvalidOperationException($"The demo map has no {terrain}."),
    };
}
