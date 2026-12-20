using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The new-game screen's preview of a hand-made map (P27): what it showed of the map loaded, taken once and kept.</summary>
public class MapPreviewTests
{
    [Fact]
    public void APreview_ShowsTheMapAndItsPlayersAsLoaded()
    {
        var state = TownsScenario.Create();
        state.Setup.SetTeamCounts(2, 2);

        var preview = MapPreview.Of(state);

        Assert.Equal((state.Map.Width, state.Map.Height, state.Map.Levels), (preview.Width, preview.Height, preview.Levels));
        Assert.Equal(state.Map.Description, preview.Description);
        Assert.Equal((state.TeamsLocked, 2, 2), (preview.TeamsLocked, preview.MinTeams, preview.MaxTeams));
        Assert.Equal((state.Rules.Difficulty, state.Rules.Arena, state.Rules.Tournament), (preview.Difficulty, preview.Arena, preview.Tournament));
        Assert.Equal(state.Map.StartZoneOwners, preview.StartZoneOwners);
        Assert.Equal(state.Players.Count, preview.Players.Count);
        foreach (var (player, shown) in state.Players.Zip(preview.Players))
        {
            Assert.Equal((player.Id, player.Name, player.Colour, player.IsHuman, player.Team), (shown.Id, shown.Name, shown.Colour, shown.IsHuman, shown.Team));
            Assert.Equal(PlayerFactions.Allowed(player), shown.Factions);
            var first = state.ObjectsOf<Town>().Where(t => t.Owner == player.Id).OrderBy(t => t.Id.Value).FirstOrDefault();
            Assert.False(shown.TownOpen);
            Assert.Equal(first?.TownType, shown.TownType);
        }

        Assert.Contains(preview.Players, p => p.TownType is not null);
    }

    [Fact]
    public void AFactionIsOpen_ForARandomTownOrAPlaceholderHeroWithoutATown()
    {
        var state = Create("A..B");
        state.GetHero(A).IsPlaceholder = true;

        var preview = MapPreview.Of(state);

        Assert.True(preview.Players[Blue.Value].TownOpen); // a placeholder and no town
        Assert.False(preview.Players[Red.Value].TownOpen);
        Assert.Null(preview.Players[Red.Value].TownType);

        var towns = TownsScenario.Create();
        var town = towns.ObjectsOf<Town>().First(t => t.Owner is not null);
        town.IsRandom = true;
        Assert.True(MapPreview.Of(towns).Players[town.Owner!.Value.Value].TownOpen);
    }

    [Fact]
    public void APlayersStartingHero_IsShownWithItsPortrait_AndAPlaceholderAsOne()
    {
        var march = EmberMarchScenario.Create(ContentCatalogs.Default);
        var preview = MapPreview.Of(march);

        foreach (var shown in preview.Players)
        {
            var hero = march.HeroesOf(shown.Id).OrderBy(h => h.Id.Value).First();
            Assert.Equal(new MapPreviewHero(hero.Name, hero.PortraitHero, Placeholder: false), shown.Hero);
            Assert.NotNull(shown.Hero!.Portrait);
        }

        var state = Create("A..B");
        state.GetHero(A).IsPlaceholder = true;
        var placeholder = MapPreview.Of(state).Players.Single(p => p.Hero is { Placeholder: true }).Hero!;
        Assert.Null(placeholder.Portrait);
    }

    [Fact]
    public void APlayerWithoutAHero_HasNoStartingHero()
    {
        var preview = MapPreview.Of(Create("A..."));

        Assert.Null(preview.Players[Red.Value].Hero);
        Assert.Equal(new MapPreviewHero("Alpha", null, Placeholder: false), preview.Players[Blue.Value].Hero);
    }

    [Fact]
    public void AnArenaPreview_SaysItIsAnArena()
    {
        var arena = ArenaScenarios.All[0].Create(ContentCatalogs.Default);

        Assert.True(MapPreview.Of(arena).Arena);
    }

    [Fact]
    public void APreview_CachesSurfaceTerrainAndVictoryAndDefeatObjectives()
    {
        var state = Create("A..B");
        state.Map.SetTerrain(new MapPosition(1, 0), TerrainType.Snow);
        state.Setup.SetRules(new([ScenarioCondition.SurviveUntilDay(7)], [ScenarioCondition.TimeLimit(20)]));

        var preview = MapPreview.Of(state);

        Assert.Equal(state.Map.Width * state.Map.Height, preview.SurfaceTerrain.Count);
        Assert.Equal(TerrainType.Snow, preview.SurfaceTerrain[1]);
        Assert.True(preview.StandardVictory);
        Assert.Equal(
            [new MapPreviewObjective("Survive until day 7", Victory: true), new MapPreviewObjective("Fail to win by day 20", Victory: false)],
            preview.Objectives);

        state.Map.SetTerrain(new MapPosition(1, 0), TerrainType.Grass);
        Assert.Equal(TerrainType.Snow, preview.SurfaceTerrain[1]);
    }
}
