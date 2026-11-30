using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.UI.Setup;

namespace EternalWars.Game;

/// <summary>
/// The moves between the app's screens and games that composers of other areas make (ADR-452): to the main menu, the Multiplayer screen, the
/// saved-game screen and the new-game screen's choices, and starting, showing or leaving a game. <see cref="Main"/> hands each to the composer
/// that owns it, so the composers need not know each other in a circle.
/// </summary>
internal interface IGameFlow
{
    /// <inheritdoc cref="SetupComposer.ShowMainMenu"/>
    void ShowMainMenu();

    /// <inheritdoc cref="NetworkComposer.ShowMultiplayer"/>
    void ShowMultiplayer();

    /// <inheritdoc cref="SetupComposer.BindNewGame"/>
    void BindNewGame(NewGameScreen setup);

    /// <inheritdoc cref="SaveComposer.ShowSavedGame"/>
    void ShowSavedGame(LanHosting? lan, LoadedSave? loaded, Action<SavedGameScreen>? wire = null, string note = "");

    /// <inheritdoc cref="SessionComposer.StartGame"/>
    void StartGame(GameState state);

    /// <inheritdoc cref="SessionComposer.BeginGame"/>
    void BeginGame(GameSession session, MapDocument initialMap, bool resume);

    /// <inheritdoc cref="SessionComposer.LeaveGame"/>
    void LeaveGame();
}
