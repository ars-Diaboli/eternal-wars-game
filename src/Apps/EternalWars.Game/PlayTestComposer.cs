using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared;
using Godot;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Game;

/// <summary>
/// A play-test from the map editor (EDIT-5, ADR-267, ADR-452): with <c>--player=</c> the game starts the <c>--map=</c> at once with the
/// play-test's rules (<see cref="PlayTestArguments"/>) instead of opening a menu; with <c>--cheats</c> the HUD shows the cheat panel
/// (<see cref="HudComposer.BuildCheats"/>).
/// </summary>
internal sealed class PlayTestComposer(GameParts parts, IGameFlow flow)
{
    /// <summary>Where a play-test's saves and autosaves go: in the system's temporary folder, apart from the player's games.</summary>
    public static string PlayTestSaves => Path.Combine(Path.GetTempPath(), "EternalWars", "playtest-saves");

    /// <summary>
    /// Starts the play-test the launch arguments ask for; when it cannot start (an argument, the map or the start), the main menu opens with a
    /// window that says why.
    /// </summary>
    public void StartPlayTest(PlayTestArguments? test, string? error)
    {
        GameState? state = null;
        var path = LaunchArguments.MapPath;
        if (test is not null && path is null)
        {
            error = Texts.Line("game.play-test.needs-map");
        }
        else if (test is not null && path is not null)
        {
            try
            {
                parts.Screens.Loading.Begin(Texts.Line("loading.playtest"));
                parts.Screens.Loading.Stage(Texts.Line("loading.map"), 0.08f);
                var options = GameOptions.Default with { Seed = LaunchArguments.Seed ?? (ulong)System.Random.Shared.NextInt64(), PlayTest = test.Rules };
                state = MapConverter.ToGameState(MapSerializer.Load(path), GameContent.All, options);
                test.Prepare(state);
            }
            catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or InvalidOperationException
                or NotSupportedException or System.Text.Json.JsonException)
            {
                (state, error) = (null, e.Message);
            }
        }

        if (state is null || test is null)
        {
            parts.Screens.Loading.Clear();
            flow.ShowMainMenu();
            var alert = new AcceptDialog { Title = Texts.Key("game.play-test.not-started"), DialogText = error ?? "" };
            parts.Root.AddChild(alert);
            alert.PopupCentered();
            return;
        }

        parts.Generated = null;
        parts.Campaign = null;
        flow.StartGame(state);

        // A hero of the play-tester on the start tile is the one selected (the first hero was put there when the game started).
        if (test.Start is { } tile && state.Heroes.FirstOrDefault(h => h.Position == tile && h.Owner == test.PlayerId) is { } hero)
        {
            parts.MapInput.Select(hero.Id, focus: true);
        }

        parts.Status.Text = Texts.Line(test.Others == PlayTestOthers.Off ? Texts.Key("game.play-test.status-alone")
            : Texts.Key("game.play-test.status"), ("map", state.Map.Name), ("player", test.Player));
    }
}
