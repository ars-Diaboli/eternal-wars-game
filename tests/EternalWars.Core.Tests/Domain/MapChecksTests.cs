using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Editing.Checks;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// Every validator check is registered once (<see cref="MapChecks"/>), in the order the editor lists their issues: a check left out would let its
/// problems through unnoticed.
/// </summary>
public sealed class MapChecksTests
{
    private static readonly Type[] CheckTypes =
        [.. typeof(IMapCheck).Assembly.GetTypes().Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(IMapCheck))).OrderBy(t => t.FullName, StringComparer.Ordinal)];

    public static TheoryData<string> Checks() => [.. CheckTypes.Select(t => t.Name)];

    [Theory]
    [MemberData(nameof(Checks))]
    public void EveryCheck_IsRegisteredOnce(string check) => Assert.Single(MapChecks.All, c => c.GetType().Name == check);

    [Fact]
    public void TheChecks_RunInTheEditorsOrder() =>
        Assert.Equal(
            [
                typeof(HeroCheck), typeof(ObjectCheck), typeof(NameCheck), typeof(GroundCheck), typeof(ColourCheck), typeof(StartCheck), typeof(FactionsCheck),
                typeof(GracePeriodCheck),
                typeof(HeroLimitCheck), typeof(RulesCheck), typeof(BansCheck), typeof(PlaceholderCheck), typeof(EventCheck), typeof(GrailCheck),
                typeof(ArenaCheck), typeof(TournamentCheck), typeof(StartZoneCheck),
            ],
            MapChecks.All.Select(c => c.GetType()));

    [Fact]
    public void Validate_ListsTheChecksIssuesInOrder()
    {
        var scenario = TestEditor.Blank().Scenario;
        Assert.Equal(MapChecks.All.SelectMany(c => c.Check(scenario).Select(issue => issue with { Kind = c.Kind })), MapValidator.Validate(scenario));
    }

    /// <summary>The Problems panel filters by kind: an issue carries the kind of the check that found it.</summary>
    [Fact]
    public void Validate_MarksEveryIssueWithItsChecksKind()
    {
        var editor = TestEditor.Blank();
        editor.Map.SetRules(editor.Scenario.Rules with { Arena = true }); // an arena without a combat place: a Rules error

        var issues = MapValidator.Validate(editor.Scenario);

        Assert.Contains(issues, i => i.Kind == IssueKind.Rules && i.Message.Contains("combat place", StringComparison.Ordinal));
        Assert.Equal(MapChecks.All.SelectMany(c => c.Check(editor.Scenario).Select(_ => c.Kind)), issues.Select(i => i.Kind));
    }

    /// <summary>A river through a mountain range is one issue at its first tile, not one a tile (ADR-467); a stretch apart is another.</summary>
    [Fact]
    public void Ground_GroupsTouchingTilesOnImpassableTerrainIntoOneIssue()
    {
        var map = TestEditor.Blank().Scenario;
        for (var x = 2; x <= 6; x++)
        {
            map.Map.SetTerrain(new MapPosition(x, 3), TerrainType.Rock);
            map.Map.SetRiver(new MapPosition(x, 3), RiverType.Clear);
        }

        map.Map.SetTerrain(new MapPosition(7, 4), TerrainType.Rock); // touches (6, 3) on the diagonal: the same stretch
        map.Map.SetRiver(new MapPosition(7, 4), RiverType.Clear);
        map.Map.SetTerrain(new MapPosition(10, 8), TerrainType.Rock); // a stretch of its own, a road on it too
        map.Map.SetRiver(new MapPosition(10, 8), RiverType.Clear);
        map.Map.SetRoad(new MapPosition(10, 8), RoadType.Dirt);

        var issues = new GroundCheck().Check(map).ToList();

        Assert.Equal(
            [
                ("River on impassable terrain (6 tiles).", new MapPosition(2, 3)),
                ("Road on impassable terrain.", new MapPosition(10, 8)),
                ("River on impassable terrain.", new MapPosition(10, 8)),
            ],
            issues.Select(i => (i.Message, i.Position!.Value)));
    }
}
