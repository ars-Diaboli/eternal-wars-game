using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class DwellingCapacityTests
{
    [Fact]
    public void EveryHavenSubset_IsLegalOnlyIfItCanReachACompleteTown()
    {
        var state = Create([.. Enumerable.Repeat("............", 7), "...A.......B"]);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var lines = TownRules.Lines(state, town);
        Assert.Equal(9, lines.Count);
        var map = MapConverter.ToDocument(state);
        var original = Assert.Single(map.Objects.OfType<TownDocument>());

        // Independent oracle: enumerate final towns, then accept exactly their subsets.
        var masks = Enumerable.Range(0, 512).ToArray();
        var complete = masks.Where(mask =>
        {
            var chosen = lines.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
            return chosen.Length == 7 && chosen.Select(line => line.Tier).ToHashSet().SetEquals([1, 2, 3, 4, 5]);
        }).ToArray();
        Assert.Equal(24, complete.Length);

        foreach (var mask in masks)
        {
            var valid = complete.Any(final => (mask & final) == mask);
            var levels = lines.Where((_, i) => (mask & (1 << i)) != 0).ToDictionary(line => line.Id, _ => 1);
            var refusal = TownRules.CheckDwellings(lines, line => levels.GetValueOrDefault(line.Id));
            Assert.True(valid == (refusal is null), $"Dwelling mask {mask:B9}");
            var document = map with { Objects = [original with { Name = "Castlebridge", Dwellings = levels }] };
            if (valid)
            {
                var loaded = Assert.IsType<Town>(MapConverter.ToGameState(document).GetObject(town.Id));
                Assert.Equal(levels, loaded.Dwellings);
            }
            else
            {
                var error = Assert.Throws<FormatException>(() => MapConverter.ToGameState(document));
                Assert.Contains("Castlebridge", error.Message);
                Assert.Contains(levels.Count > 7 ? "at most 7" : "no room for a tier", error.Message);
            }
        }
    }

    [Fact]
    public void MapCountsUpgradesOnceAndRejectsForeignOrUpgradedLineIds()
    {
        var state = Create([.. Enumerable.Repeat("............", 7), "...A.......B"]);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var map = MapConverter.ToDocument(state);
        var original = Assert.Single(map.Objects.OfType<TownDocument>());
        var levels = new Dictionary<CreatureId, int>
        {
            ["haven.footman"] = 2, ["haven.pikeman"] = 1, ["haven.archer"] = 1, ["haven.zealot"] = 1,
            ["haven.griffin"] = 1, ["haven.monk"] = 0, ["haven.lancer"] = 1, ["haven.radiant-spirit"] = 1,
        };
        var document = map with { Objects = [original with { Dwellings = levels }] };
        var loaded = Assert.IsType<Town>(MapConverter.ToGameState(document).GetObject(town.Id));
        Assert.Equal(2, loaded.DwellingLevel("haven.footman"));
        foreach (var id in new CreatureId[] { "sylvan.pixie", "haven.crusader" })
        {
            var invalid = document with { Objects = [original with { Dwellings = new Dictionary<CreatureId, int> { [id] = 1 } }] };
            Assert.Contains(id.Value, Assert.Throws<FormatException>(() => MapConverter.ToGameState(invalid)).Message);
        }
    }
}
