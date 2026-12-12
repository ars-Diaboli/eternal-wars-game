using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A map event's Build and the town's building rules (ADR-547): a dwelling of a line the 7-of-9 rule (ADR-030) has closed is skipped, a second
/// Capitol is built, and the editor warns about a Build that will be skipped.
/// </summary>
public class MapEventBuildTests
{
    /// <summary>The Haven's lines in the order the event builds them: the Griffin and the Paladin come when their lines are closed.</summary>
    private static readonly string[] Lines =
    [
        BuiltInCreatures.Footman, BuiltInCreatures.Pikeman, BuiltInCreatures.Zealot, BuiltInCreatures.Archer, BuiltInCreatures.Monk,
        BuiltInCreatures.Griffin, BuiltInCreatures.Lancer, BuiltInCreatures.Paladin, BuiltInCreatures.RadiantSpirit,
    ];

    private static GameState World(out Town town, out Town second)
    {
        var state = Create(Enumerable.Repeat("....................", 10).Append("A..................B").ToArray());
        town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        second = AddTown(state, TownIds.Haven, 10, 0, Blue);
        return state;
    }

    private static MapEventDefinition TownEvent(Town town, params EventAction[] actions) =>
        new("rise", MapEventKind.Town, actions) { Towns = [town.Id.Value] };

    [Fact]
    public void ABuild_SkipsADwellingOfAClosedLine_SoTheTownHoldsSevenLines()
    {
        var state = World(out var town, out _);
        state.Setup.SetMapEvents(new MapEventSet { Events = [TownEvent(town, [.. Lines.Select(l => new BuildAction(l))])] });
        foreach (var player in state.Players)
        {
            state.Fog.RevealAll(player.Id);
        }

        var session = new GameSession(state);
        var built = new List<DwellingBuilt>();
        session.Events.Subscribe<DwellingBuilt>(built.Add);

        session.Start();

        Assert.Equal(
            Lines.Except([BuiltInCreatures.Griffin, BuiltInCreatures.Paladin]),
            Lines.Where(l => town.DwellingLevel(l) > 0));
        Assert.Equal(TownRules.MaxDwellings, built.Count(b => b.Town == town.Id));
        Assert.DoesNotContain(built, b => b.Line == BuiltInCreatures.Griffin || b.Line == BuiltInCreatures.Paladin);
    }

    [Fact]
    public void ABuild_GivesASecondCapitol()
    {
        var state = World(out var town, out var second);
        foreach (var each in new[] { town, second })
        {
            foreach (var line in Lines.Take(6))
            {
                each.SetDwelling(line, 1);
            }
        }

        var capitol = new BuildAction(BuiltInBuildings.TownHall, BuiltInBuildings.CapitolLevel);
        state.Setup.SetMapEvents(new MapEventSet { Events = [TownEvent(town, capitol) with { Towns = [town.Id.Value, second.Id.Value] }] });

        Start(state);

        Assert.Equal(BuiltInBuildings.CapitolLevel, town.Level(BuiltInBuildings.TownHall));
        Assert.Equal(BuiltInBuildings.CapitolLevel, second.Level(BuiltInBuildings.TownHall));
        Assert.DoesNotContain(MapEventChecks.Warnings(state, state.MapEvents.Set), w => w.Message.Contains("skipped", StringComparison.Ordinal));
    }

    [Fact]
    public void TheEditor_WarnsAboutABuildThatWillBeSkipped_ByTheTownsDwellingsAndTheEventsEarlierBuilds()
    {
        var state = World(out var town, out _);
        foreach (var line in Lines.Take(4))
        {
            town.SetDwelling(line, 1);
        }

        var set = new MapEventSet
        {
            Events =
            [
                TownEvent(town, new BuildAction(BuiltInCreatures.Monk), new BuildAction(BuiltInCreatures.Griffin), new BuildAction(BuiltInCreatures.Lancer)),
            ],
        };

        var skipped = MapEventChecks.Warnings(state, set).Where(w => w.Message.Contains("skipped", StringComparison.Ordinal)).ToList();

        var warning = Assert.Single(skipped);
        Assert.Equal("rise", warning.Event);
        Assert.Contains("Griffin", warning.Message, StringComparison.Ordinal);

        // Without the Monk first, the Griffin fills tier 3 and nothing is skipped.
        set = new MapEventSet { Events = [TownEvent(town, new BuildAction(BuiltInCreatures.Griffin), new BuildAction(BuiltInCreatures.Lancer))] };
        Assert.DoesNotContain(MapEventChecks.Warnings(state, set), w => w.Message.Contains("skipped", StringComparison.Ordinal));
    }
}
