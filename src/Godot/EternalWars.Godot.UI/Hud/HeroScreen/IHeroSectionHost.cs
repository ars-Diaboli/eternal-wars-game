using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>What the hero screen's sections (<see cref="HeroSection"/>) need from the screen that holds them.</summary>
internal interface IHeroSectionHost
{
    GameSession Session { get; }

    /// <summary>The hero the sections show: the open hero while the screen is in sight and the hero is the current player's.</summary>
    Hero? Shown { get; }

    /// <summary>Runs a command; a refusal shows on the status line.</summary>
    void Run(GameCommand command);

    /// <summary>Runs the commands in order, stopping at the first refused one, whose reason the status line shows; whether all were taken.</summary>
    bool RunAll(IReadOnlyList<GameCommand> commands);

    /// <summary>Writes a line on the status line (a refusal found before sending, what an arrangement left behind).</summary>
    void ShowStatus(string text);

    /// <summary>An aimed adventure spell was picked: the screen closes and the map takes the next click.</summary>
    void ArmAdventureSpell(HeroId hero, string spell);

    void ReopenLedger(HeroId hero);

    void ReopenEavesdrop(HeroId hero, MapObjectId town);
}
