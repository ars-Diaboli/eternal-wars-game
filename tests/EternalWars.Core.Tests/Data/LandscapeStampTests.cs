using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Stamps;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;

namespace EternalWars.Core.Tests.Data;

public class LandscapeStampTests
{
    [Fact]
    public void TheBrowserHasDistinctNamesAndPreviewKeys()
    {
        var entries = BuiltInStamps.All;
        Assert.Equal(14, entries.Count);
        Assert.Distinct(entries.Select(s => s.Key), StringComparer.OrdinalIgnoreCase);
        Assert.Distinct(entries.Select(s => s.Document.Name), StringComparer.OrdinalIgnoreCase);
        Assert.Equal(entries.OrderBy(s => s.Document.Name, StringComparer.Ordinal), entries);
    }

    public static IEnumerable<object[]> Keys => BuiltInStamps.All.Select(s => new object[] { s.Key });

    [Theory]
    [InlineData("landing", 'b', "scenery.shore.lobster-creels", "loot.supply-crates")]
    [InlineData("fishery", 'w', "scenery.relic.willow-creels", "loot.lean-to")]
    public void FishingSettlementsKeepTheHutAndTrapsOnTheirOwnBank(string key, char bank, string traps, string site)
    {
        var document = BuiltInStamps.All.Single(s => s.Key == key).Document;
        var fragment = StampSerializer.ToFragment(document, BlankScenario.Create(40, 30));
        foreach (var id in new[] { "scenery.hamlet.fisher-stilts", traps })
        {
            var prop = Assert.Single(fragment.Objects, o => o.Definition.Id == id);
            Assert.All(prop.OccupiedCells(), c => Assert.Equal(bank, document.Terrain[c.Position.Y][c.Position.X]));
        }

        Assert.Contains(document.Objects, o => o.Definition == site);
        if (key == "fishery") Assert.Contains(document.Objects, o => o.Definition == "scenery.shore.log-jam");
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void RepeatedPlacementCopiesTheSitesAndUndoesOneLandscapeAtATime(string key)
    {
        var entry = BuiltInStamps.All.Single(s => s.Key == key);
        var editor = new MapEditorSession(BlankScenario.Create(40, 30), copier: MapObjectCopier.Instance);
        var scenario = editor.Scenario;
        string Snapshot() => MapSerializer.Serialize(MapConverter.ToDocument(scenario));
        var empty = Snapshot();
        var fragment = StampSerializer.ToFragment(entry.Document, scenario);
        Assert.NotEmpty(entry.Sites(scenario.ObjectCatalog));
        Assert.Equal(fragment.Tiles.Select(t => t.Terrain).Distinct().Order(), entry.Terrains.Order());
        Assert.True(fragment.Tiles.Count < fragment.Width * fragment.Height);
        Assert.Equal(EditResult.Ok, editor.Fragments.Paste(fragment, new MapPosition(2, 2)));
        var first = Snapshot();
        Assert.Equal(EditResult.Overlaps, editor.Fragments.Paste(fragment, new MapPosition(2, 2)));
        Assert.Equal(first, Snapshot());
        Assert.Equal(EditResult.Ok, editor.Fragments.Paste(fragment, new MapPosition(21, 2)));
        var both = Snapshot();
        Assert.Equal(fragment.Objects.Count * 2, scenario.Objects.Count);
        Assert.Distinct(scenario.Objects.Select(o => o.Id));
        Assert.True(editor.Undo());
        Assert.Equal(first, Snapshot());
        Assert.True(editor.Redo());
        Assert.Equal(both, Snapshot());
        Assert.True(editor.Undo());
        Assert.True(editor.Undo());
        Assert.Equal(empty, Snapshot());
        Assert.Equal(EditResult.Ok, editor.Fragments.Paste(fragment, new MapPosition(2, 2), FragmentLayers.Objects));
        Assert.Equal(fragment.Objects.Count, scenario.Objects.Count);
        Assert.True(editor.Undo());
        Assert.Equal(empty, Snapshot());
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryEntranceHasAnApproachFromTheEdgeAndNoSceneryBlocksARoad(string key)
    {
        var scenario = BlankScenario.Create(40, 30);
        var document = BuiltInStamps.All.Single(s => s.Key == key).Document;
        var fragment = StampSerializer.ToFragment(document, scenario);
        var cells = fragment.Objects.SelectMany(o => o.OccupiedCells()).ToDictionary(c => c.Position, c => c.Cell);
        var ground = fragment.Tiles.Where(t => scenario.Terrains.IsPassable(t.Terrain))
            .Select(t => new MapPosition(t.X, t.Y)).ToHashSet();
        var roads = fragment.Tiles.Where(t => t.Road != RoadType.None).Select(t => new MapPosition(t.X, t.Y)).ToList();
        var reached = new HashSet<MapPosition>();
        var pending = new Queue<MapPosition>(roads.Where(p => p.X == 0 || p.Y == 0 || p.X == fragment.Width - 1 || p.Y == fragment.Height - 1));
        while (pending.TryDequeue(out var p))
        {
            if (!ground.Contains(p) || cells.GetValueOrDefault(p) == FootprintCell.Blocked || !reached.Add(p)
                || cells.GetValueOrDefault(p) == FootprintCell.Visit)
            {
                continue;
            }

            pending.Enqueue(p.Offset(-1, 0));
            pending.Enqueue(p.Offset(1, 0));
            pending.Enqueue(p.Offset(0, -1));
            pending.Enqueue(p.Offset(0, 1));
        }

        Assert.All(roads, road => Assert.Contains(road, reached));
        Assert.All(cells.Where(c => c.Value == FootprintCell.Visit), cell => Assert.Contains(cell.Key, reached));
    }
}
