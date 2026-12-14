using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The scenario's settings (<see cref="ScenarioSetup"/>, ADR-451): taken before the game starts, every one refused after it.</summary>
public class ScenarioSetupTests
{
    /// <summary>Each setting, by its method's name, as map loading or game setup gives it.</summary>
    private static readonly Dictionary<string, Action<ScenarioSetup>> Settings = new()
    {
        [nameof(ScenarioSetup.SetHeroLimit)] = s => s.SetHeroLimit(Blue, 3),
        [nameof(ScenarioSetup.SetFactions)] = s => s.SetFactions(Blue, null),
        [nameof(ScenarioSetup.AssignTeams)] = s => s.AssignTeams(new Dictionary<PlayerId, TeamId> { [Blue] = new TeamId(0), [Red] = new TeamId(1) }),
        [nameof(ScenarioSetup.AssignControllers)] = s => s.AssignControllers(new Dictionary<PlayerId, bool> { [Blue] = true }),
        [nameof(ScenarioSetup.SetTeamCounts)] = s => s.SetTeamCounts(2, null),
        [nameof(ScenarioSetup.SetTeamsLocked)] = s => s.SetTeamsLocked(false),
        [nameof(ScenarioSetup.SetGrail)] = s => s.SetGrail(new MapPosition(2, 1)),
        [nameof(ScenarioSetup.SetMapEvents)] = s => s.SetMapEvents(new MapEventSet()),
        [nameof(ScenarioSetup.SetRules)] = s => s.SetRules(ScenarioRules.Default),
        [nameof(ScenarioSetup.SetHighestHeroId)] = s => s.SetHighestHeroId(40),
        [nameof(ScenarioSetup.SetHighestObjectId)] = s => s.SetHighestObjectId(40),
    };

    public static TheoryData<string> Names => [.. Settings.Keys];

    [Fact]
    public void EverySetting_IsListedHere()
    {
        var methods = typeof(ScenarioSetup).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Select(m => m.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(Settings.Keys.Order(StringComparer.Ordinal), methods);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ASetting_IsTakenBeforeTheStart_AndRefusedAfterIt(string name)
    {
        var state = Create("A.....", "......", ".....B");
        Settings[name](state.Setup);

        Start(state);
        var refused = Assert.Throws<InvalidOperationException>(() => Settings[name](state.Setup));
        Assert.EndsWith(" before the game starts.", refused.Message, StringComparison.Ordinal);
    }
}
