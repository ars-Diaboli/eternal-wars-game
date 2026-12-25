using System.Runtime.CompilerServices;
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
    /// <summary>
    /// How each map the new-game screen generated was made, kept while the map lives; told on the generator's task (ADR-540), read when the
    /// game starts with that map.
    /// </summary>
    private readonly ConditionalWeakTable<GameState, GenerationInfo> _generated = [];

    /// <summary>The main menu; a game being played is left (its autosave stays).</summary>
    public void ShowMainMenu()
    {
        flow.LeaveGame();
        var menu = new MainMenuScreen();
        parts.Screens.ShowSetup(menu, back: null);
        var latest = GameSaves.List(parts.SettledSaveFolder()).FirstOrDefault(e => e.Info is not null);
        menu.ShowContinue(() => SaveSlotText.Continue(latest));
        menu.ContinueRequested += saves.Continue;
        menu.NewGameRequested += ShowNewGame;
        menu.LoadRequested += parts.Menu.Open;
        menu.MultiplayerRequested += flow.ShowMultiplayer;
        menu.CampaignRequested += campaigns.ShowCampaigns;
        menu.PrologueRequested += campaigns.StartPrologue;
        menu.WatchRequested += replays.ShowReplays;
        menu.LeaderboardRequested += ShowLeaderboard;
        menu.SettingsRequested += () =>
        {
            menu.Hide();
            parts.Menu.OpenPreferences(menu.ReturnFromSettings);
        };
        menu.QuitRequested += () => parts.Audio.Quit();
        NewGameChoices.Prepare();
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
        setup.Loading = parts.Screens.Loading;
        setup.Bind(
            NewGameChoices.Scenarios(), NewGameChoices.RandomMaps((state, info) => _generated.AddOrUpdate(state, info)), town => StartSlots.Heroes(GameContent.Heroes, town), town => StartSlots.Tier1Dwellings(GameContent.Creatures, town),
            parts.Interface.MapList());
        setup.MapListChanged += view =>
        {
            parts.Interface = parts.Interface.WithMapList(view);
            var window = parts.Root.GetWindow();
            parts.Menu.ShowInterface(parts.Interface, window.Size.Y, window.ContentScaleFactor); // the menu changes its copy of the interface settings, so it must hold this one
            settings.KeepSettings();
        };
        setup.Started += state =>
        {
            parts.Screens.CloseSetup();
            parts.Generated = _generated.TryGetValue(state, out var info) ? info : null;
            parts.Campaign = null;
            flow.StartGame(state);
        };
    }

    private void ShowLeaderboard()
    {
        var board = new LeaderboardPanel();
        parts.Screens.ShowSetup(board, back: ShowMainMenu);
        var folder = ProjectSettings.GlobalizePath("user://");
        var ranking = RankingFile.Load(Path.Combine(folder, RankingFile.FileName));
        var none = new HashSet<int>();
        board.Bind([SaveComposer.RankingViewOf(RankingTable.Maps, ranking.Maps, none, folder),
            SaveComposer.RankingViewOf(RankingTable.RandomMaps, ranking.RandomMaps, none, folder)]);
        board.WatchRequested += path => replays.Watch(path, board.SetMessage);
        board.BindRecords(ProfileRecordsFile.Load(parts.RecordsPath)); // ADR-491
        board.BackRequested += ShowMainMenu;
    }
}
