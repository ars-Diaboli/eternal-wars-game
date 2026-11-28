using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// A hero screen: the old <see cref="HeroPanel"/>, or the new <see cref="HeroScreenPanel"/> (ADR-407), which takes its place with
/// <c>--hero-screen=new</c> while it is built.
/// </summary>
public interface IHeroScreen
{
    /// <summary>Whether the screen is in sight.</summary>
    bool Visible { get; }

    /// <summary>The hero the screen shows, if it is open.</summary>
    HeroId? CurrentHero { get; }

    /// <summary>Builds the screen for <paramref name="session"/>; once, when the HUD is built.</summary>
    void Bind(GameSession session);

    /// <summary>Shows a hero of the player whose turn it is.</summary>
    void Open(HeroId hero);

    void Close();

    event Action? Closed;

    /// <summary>
    /// An adventure spell that is aimed at a cell was picked for the hero (Dimension Door, Distant Vision, Eavesdrop, Town Portal from rank II):
    /// the map's next click is its cell. The screen closes.
    /// </summary>
    event Action<HeroId, string>? AdventureSpellArmed;

    /// <summary>Ledger of Ages III is open on the hero for the week: read it again (no cost).</summary>
    event Action<HeroId>? LedgerReopened;

    /// <summary>Eavesdrop III listens to a town for the week: show it again (no cost).</summary>
    event Action<HeroId, MapObjectId>? EavesdropReopened;
}

/// <summary>What the hero screen's sections (<see cref="HeroSection"/>) need from the screen that holds them.</summary>
internal interface IHeroSectionHost
{
    GameSession Session { get; }

    /// <summary>The hero the sections show: the open hero while the screen is in sight and the hero is the current player's.</summary>
    Hero? Shown { get; }

    /// <summary>Runs a command; a refusal shows in the screen's status line.</summary>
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
