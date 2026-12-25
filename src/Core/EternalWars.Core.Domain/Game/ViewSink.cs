using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Turns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The one way into a LAN client's game (ADR-193, ADR-218): puts what the host sent into the state of a session that follows the host
/// (<see cref="GameSession.ViewSink"/>), past the rules, which never run there. Nothing else outside the Domain changes a game but
/// <see cref="GameSession.Execute"/>.
/// </summary>
public interface IViewSink
{
    /// <summary>The game as a whole: its date, week, whose turn it is, its outcome, the question and the battle the player is shown.</summary>
    void ShowGame(GameView game);

    /// <summary>What the player is shown of <paramref name="player"/>.</summary>
    void ShowPlayer(PlayerId player, PlayerView view);

    /// <summary>A hero comes into the view.</summary>
    void AddHero(Hero hero);

    /// <summary>A hero leaves the view.</summary>
    void RemoveHero(Hero hero);

    /// <summary>The hero in <paramref name="town"/>'s garrison leaves the view, which goes on showing the town as last seen.</summary>
    void RemoveGarrisonHero(Town town);

    /// <summary>A hero in the view took the host's values in place, its place among them, past its setters.</summary>
    void HeroChanged(Hero hero);

    /// <summary>An object comes into the view, at <paramref name="index"/> in the objects' order (the end when null).</summary>
    void AddObject(MapObject mapObject, int? index);

    /// <summary>An object leaves the view; its place in the objects' order.</summary>
    int RemoveObject(MapObject mapObject);

    /// <summary><paramref name="player"/> remembers <paramref name="known"/> as last seen.</summary>
    void Remember(PlayerId player, KnownObject known);

    /// <summary><paramref name="player"/> no longer remembers the object.</summary>
    void Forget(PlayerId player, MapObjectId mapObject);

    /// <summary><paramref name="player"/>'s retired heroes are now <paramref name="heroes"/>.</summary>
    void ReplaceRetiredHeroes(PlayerId player, IEnumerable<Hero> heroes);

    /// <summary><paramref name="player"/>'s caravans are now <paramref name="caravans"/>.</summary>
    void ReplaceCaravans(PlayerId player, IEnumerable<Caravan> caravans);

    /// <summary><paramref name="player"/> explored <paramref name="positions"/>.</summary>
    void MarkExplored(PlayerId player, IEnumerable<MapPosition> positions);

    /// <summary><paramref name="player"/> sees <paramref name="positions"/> now, and nothing else.</summary>
    void SetSight(PlayerId player, IEnumerable<MapPosition> positions);

    /// <summary>Apply one change to the joining snapshot, in event order.</summary>
    void ChangeSight(PlayerId player, IReadOnlyList<MapPosition> entered, IReadOnlyList<MapPosition> left);
}

/// <summary>The sink of a session that follows the host: it writes straight into its state.</summary>
internal sealed class ViewSink(GameState state) : IViewSink
{
    /// <summary>How many writes the host's view made: part of <see cref="GameSession.ChangeStamp"/>, so a route cached before one is planned again.</summary>
    public long Writes { get; private set; }

    public void ShowGame(GameView game)
    {
        Writes++;
        state.Date = game.Date;
        state.WeekEvent = game.WeekEvent;
        state.CurrentPlayerIndex = game.CurrentPlayerIndex;
        state.IsStarted = game.IsStarted;
        state.Outcome = game.Outcome;
        state.DecidingBattle = game.DecidingBattle;
        state.PendingDecision = game.Decision;
        state.Battle = game.Battle;
        state.Memory.HostPasses = [.. game.QuestPasses];
        state.HostAdventure = game.Adventure;
    }

    public void ShowPlayer(PlayerId player, PlayerView view)
    {
        Writes++;
        var shown = state.GetPlayer(player);
        shown.Name = view.Name;
        shown.IsHuman = view.IsHuman;
        shown.Team = view.Team;
        shown.IsDefeated = view.IsDefeated;
        shown.MaxHeroes = view.MaxHeroes;
        shown.TownlessSince = view.TownlessSince;
        shown.StartTown = view.StartTown;
        shown.Resources = view.Resources;
        shown.AutoCombat = view.AutoCombat;
    }

    public void AddHero(Hero hero)
    {
        Writes++;
        state.AddHero(hero);
    }

    public void RemoveHero(Hero hero)
    {
        Writes++;
        state.RemoveHero(hero);
    }

    public void RemoveGarrisonHero(Town town)
    {
        Writes++;
        town.GarrisonHero = null;
    }

    public void HeroChanged(Hero hero)
    {
        Writes++;
        state.ForgetHeroPlaces();
    }

    public void AddObject(MapObject mapObject, int? index)
    {
        Writes++;
        state.AddObject(mapObject, index);
    }

    public int RemoveObject(MapObject mapObject)
    {
        Writes++;
        return state.RemoveObject(mapObject);
    }

    public void Remember(PlayerId player, KnownObject known)
    {
        Writes++;
        state.Memory.Set(player, known);
        // A one-time reveal can refresh a site without ever putting it back in sight for an object update.
        if (known.QuestStage is { } stage && state.FindObject(known.Id) is QuestSite site)
        {
            site.Stage = stage;
        }
    }

    public void Forget(PlayerId player, MapObjectId mapObject)
    {
        Writes++;
        state.Memory.Forget(player, mapObject);
    }

    public void ReplaceRetiredHeroes(PlayerId player, IEnumerable<Hero> heroes)
    {
        Writes++;
        state.RemoveRetiredHeroesOf(player);
        foreach (var hero in heroes)
        {
            state.Retire(hero);
        }
    }

    public void ReplaceCaravans(PlayerId player, IEnumerable<Caravan> caravans)
    {
        Writes++;
        state.RemoveCaravansOf(player);
        foreach (var caravan in caravans)
        {
            state.AddCaravan(caravan);
        }
    }

    public void MarkExplored(PlayerId player, IEnumerable<MapPosition> positions)
    {
        Writes++;
        state.Fog.MarkExplored(player, positions);
    }

    public void SetSight(PlayerId player, IEnumerable<MapPosition> positions)
    {
        Writes++;
        state.Fog.SetSight(player, positions);
    }

    public void ChangeSight(PlayerId player, IReadOnlyList<MapPosition> entered, IReadOnlyList<MapPosition> left)
    {
        Writes++;
        state.Fog.ChangeSight(player, entered, left);
    }
}

/// <summary>One remembered Quest Gate the viewer's hero may route through, without the quest script (ADR-686).</summary>
public readonly record struct QuestPass(MapObjectId Gate, HeroId Hero);

/// <summary>The game as a whole, as one player may see it (ADR-193).</summary>
public sealed record GameView(
    GameDate Date, WeekEvent WeekEvent, int CurrentPlayerIndex, bool IsStarted, GameOutcome? Outcome, DecidingBattle? DecidingBattle,
    PendingDecision? Decision, BattleState? Battle, IReadOnlyList<QuestPass> QuestPasses, AdventureReport Adventure)
{
    /// <summary>
    /// The game as <paramref name="viewer"/> sees it: on a simultaneous day (ADR-197) whose turn is open, it is the current player on its own
    /// computer; a question is shown only to the player it asks, a battle only to the players fighting it, each its own when several are open at
    /// once (ADR-366).
    /// </summary>
    public static GameView Of(GameState state, PlayerId viewer)
    {
        ArgumentNullException.ThrowIfNull(state);
        var current = state.OpenTurns.Contains(viewer) ? state.IndexOf(viewer) : state.CurrentPlayerPlace;
        return new(state.Date, state.WeekEvent, current, state.IsStarted, state.Outcome, state.DecidingBattle, state.DecisionFor(viewer), state.BattleOf(viewer),
            Passes(state, viewer), AdventureReport.Of(state, viewer));
    }

    // Hero stats, resources and the date can change even when no gate is in sight. Recheck only remembered gates.
    private static IReadOnlyList<QuestPass> Passes(GameState state, PlayerId viewer)
    {
        List<QuestPass>? passes = null;
        foreach (var gate in state.ObjectsById<QuestSite>())
        {
            if (!gate.IsGate || state.Memory.Get(viewer, gate.Id) is null)
            {
                continue;
            }

            foreach (var hero in state.Heroes)
            {
                if (hero.Owner == viewer && QuestRules.CanPlanThrough(state, hero, gate.Id))
                {
                    (passes ??= []).Add(new QuestPass(gate.Id, hero.Id));
                }
            }
        }

        return passes ?? [];
    }

    /// <summary>Whom a question asks: its hero's owner, else the current player (whose turn asked it).</summary>
    public static PlayerId Asks(GameState state, PendingDecision decision)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(decision);
        return state.FindHero(decision.Hero)?.Owner ?? state.CurrentPlayer.Id;
    }
}

/// <summary>A player as another may see it (ADR-193): never another's resources.</summary>
public sealed record PlayerView(
    string Name, bool IsHuman, TeamId Team, bool IsDefeated, int? MaxHeroes, GameDate? TownlessSince, Common.TownTypeId? StartTown, ResourceSet Resources,
    AutoCombatMode AutoCombat)
{
    public static PlayerView Of(Player player, PlayerId viewer)
    {
        ArgumentNullException.ThrowIfNull(player);
        var own = player.Id == viewer;
        return new(player.Name, player.IsHuman, player.Team, player.IsDefeated, player.MaxHeroes, player.TownlessSince, player.StartTown,
            own ? player.Resources : default, own ? player.AutoCombat : default);
    }
}
