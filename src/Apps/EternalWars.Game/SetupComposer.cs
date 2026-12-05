using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The screens before a game (ADR-101, UI-2, ADR-452): the main menu, the new-game screen with its maps and templates (ADR-204) and the
/// leaderboard. Their Escape goes back as <see cref="GameScreens"/> says.
/// </summary>
internal sealed class SetupComposer(
    GameParts parts, IGameFlow flow, SettingsComposer settings, SaveComposer saves, CampaignComposer campaigns, ReplayComposer replays)
{
    /// <summary>The last map the new-game screen had generated and how; used when that is the state the game starts with.</summary>
    private (GameState State, GenerationInfo Info)? _lastGenerated;

    /// <summary>The main menu; a game being played is left (its autosave stays).</summary>
    public void ShowMainMenu()
    {
        flow.LeaveGame();
        var menu = new MainMenuScreen();
        parts.Screens.ShowSetup(menu, back: null);
        var latest = GameSaves.List(parts.SettledSaveFolder()).FirstOrDefault(e => e.Info is not null);
        menu.ShowContinue(SaveSlotText.Continue(latest));
        menu.ContinueRequested += saves.Continue;
        menu.NewGameRequested += ShowNewGame;
        menu.LoadRequested += parts.Menu.Open;
        menu.MultiplayerRequested += flow.ShowMultiplayer;
        menu.CampaignRequested += campaigns.ShowCampaigns;
        menu.PrologueRequested += campaigns.StartPrologue;
        menu.WatchRequested += replays.ShowReplays;
        menu.LeaderboardRequested += ShowLeaderboard;
        menu.QuitRequested += () => parts.Root.GetTree().Quit();
    }

    public void ShowNewGame()
    {
        var setup = new NewGameScreen();
        parts.Screens.ShowSetup(setup, back: ShowMainMenu);
        BindNewGame(setup);
        setup.BackRequested += ShowMainMenu;
    }

    /// <summary>
    /// The new-game screen's maps and templates, sorted and filtered as kept in the settings file (ADR-204); its Start starts the game (a LAN host's
    /// lobby's too).
    /// </summary>
    public void BindNewGame(NewGameScreen setup)
    {
        setup.Bind(
            NewGameChoices.Scenarios(), NewGameChoices.RandomMaps((state, info) => _lastGenerated = (state, info)), town => StartSlots.Heroes(GameContent.Heroes, town), town => StartSlots.Tier1Dwellings(GameContent.Creatures, town),
            parts.Interface.MapList());
        setup.MapListChanged += view =>
        {
            parts.Interface = parts.Interface.WithMapList(view);
            parts.Menu.ShowInterface(parts.Interface); // the menu changes its copy of the interface settings, so it must hold this one
            settings.KeepSettings();
        };
        setup.Started += state =>
        {
            parts.Screens.CloseSetup();
            parts.Generated = _lastGenerated is { } last && ReferenceEquals(last.State, state) ? last.Info : null;
            parts.Campaign = null;
            flow.StartGame(state);
        };
    }

    private void ShowLeaderboard()
    {
        var board = new LeaderboardPanel();
        parts.Screens.ShowSetup(board, back: ShowMainMenu);
        var ranking = RankingFile.Load(Path.Combine(ProjectSettings.GlobalizePath("user://"), RankingFile.FileName));
        var none = new HashSet<int>();
        board.Bind([SaveComposer.RankingViewOf(RankingTable.Maps, ranking.Maps, none), SaveComposer.RankingViewOf(RankingTable.RandomMaps, ranking.RandomMaps, none)]);
        board.BindRecords(ProfileRecordsFile.Load(parts.RecordsPath)); // ADR-491
        board.BackRequested += ShowMainMenu;
    }
}
