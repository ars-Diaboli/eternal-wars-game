using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game.Conditions;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Decides when players are eliminated and when the game is won (ADR-057). <see cref="Evaluate"/> runs after the game
/// starts and after every accepted command, so rules react to anything that happened, in any order of causes. Special
/// victory conditions are checked first, then defeats (special ones and the default elimination), then the default
/// victory: one team left standing, in a game that began with several.
/// </summary>
public sealed class GameFlowService(GameState state, IEventPublisher events)
{
    private readonly DecisionSteps _steps = new(state, events);

    /// <summary>
    /// Before the game starts: a player with more heroes than it may have (a map made that way, ADR-068) loses the surplus, the newest heroes (highest
    /// ids) first. Each one is reported with <see cref="HeroRemoved"/>.
    /// </summary>
    internal void RemoveSurplusHeroes()
    {
        foreach (var player in state.Players)
        {
            foreach (var surplus in state.HeroesOf(player.Id).OrderBy(h => h.Id.Value).Skip(state.HeroLimit(player.Id)).ToList())
            {
                state.RemoveHero(surplus);
                events.Publish(new HeroRemoved(surplus.Id));
            }
        }
    }

    /// <summary>
    /// The computer plays <paramref name="player"/> from now on (ADR-195). Refused for a computer player, a player that is out, and the last player
    /// still in the game that a person plays.
    /// </summary>
    internal void HandToComputer(PlayerId player)
    {
        var who = state.GetPlayer(player);
        if (!who.IsHuman)
        {
            throw new CommandRefusedException($"The computer already plays {who.Name}.");
        }

        if (who.IsDefeated)
        {
            throw new CommandRefusedException($"{who.Name} is out of the game.");
        }

        if (!state.Players.Any(p => p.Id != player && p.IsHuman && !p.IsDefeated))
        {
            throw new CommandRefusedException("A person must play at least one player.");
        }

        who.IsHuman = false;
        events.Publish(new PlayerHandedToComputer(player));
    }

    /// <summary>A person plays <paramref name="player"/> from now on (ADR-233). Refused for a player a person plays already and for one that is out.</summary>
    internal void HandToPerson(PlayerId player)
    {
        var who = state.GetPlayer(player);
        if (who.IsHuman)
        {
            throw new CommandRefusedException($"A person already plays {who.Name}.");
        }

        if (who.IsDefeated)
        {
            throw new CommandRefusedException($"{who.Name} is out of the game.");
        }

        who.IsHuman = true;
        events.Publish(new PlayerHandedToPerson(player));
    }

    /// <summary>
    /// Who is in the game: players with a hero or a town at the start; how many teams they make; what heroes there are (for hero conditions,
    /// <see cref="GameState.Tracking"/>).
    /// </summary>
    internal void Begin()
    {
        foreach (var player in state.Players)
        {
            player.TookPart = state.HeroesOf(player.Id).Any() || OwnsTown(player);
            player.HadTown = OwnsTown(player);
            player.StartTown = state.ObjectsOf<Town>().Where(t => t.Owner == player.Id).OrderBy(t => t.Id.Value).FirstOrDefault()?.TownType;
            player.TownlessSince = null;
        }

        var heroes = ScenarioTracking.EmptyHeroes.ToBuilder();
        foreach (var hero in state.Heroes)
        {
            heroes[hero.Id] = new TrackedHero(hero.Owner, hero.Name);
        }

        state.Tracking = new ScenarioTracking(
            state.Players.Where(p => p.TookPart).Select(p => p.Team).Distinct().Count(), heroes.ToImmutable(), ScenarioTracking.EmptyPrisoners);
    }

    internal void Evaluate()
    {
        // Every battle in progress is settled first (on a simultaneous day each open turn may fight one, ADR-366); a scenario without any
        // participant has nothing to decide.
        if (!state.IsStarted || state.IsOver || state.OpenBattles.Count > 0)
        {
            return;
        }

        // An arena or a tournament ends with its deciding battle alone (ADR-097, ADR-366): no conditions, no eliminations before it. A map
        // event's end of the game counts for nothing either, and is dropped so the map's events go on (ADR-242).
        if (DecidingBattles.Decides(state.Rules))
        {
            state.ScriptedEnd = null;
            EvaluateDecidingBattle();
            return;
        }

        if (state.Tracking.TeamsAtStart == 0)
        {
            return;
        }

        var rules = state.Rules;
        Track();
        if (state.ScriptedEnd is { } scripted)
        {
            // A map event ended the game for its player (ADR-242): won, its team wins; lost, it is out and the usual checks go on.
            state.ScriptedEnd = null;
            var by = state.GetPlayer(scripted.Player);
            if (scripted.Won && !by.IsDefeated)
            {
                End(by.Team, scripted.Reason.Length > 0 ? scripted.Reason : $"{by.Name} achieved the map's goal.");
                return;
            }

            if (!scripted.Won && !by.IsDefeated)
            {
                Defeat(by, scripted.Reason.Length > 0 ? scripted.Reason : $"{by.Name} failed the map's goal.");
            }
        }

        foreach (var player in InGame())
        {
            if (rules.Victory.Where(c => c.Player is null || c.Player == player.Id).FirstOrDefault(c => HoldsFor(c, player)) is { } won)
            {
                End(player.Team, ScenarioRules.Achieved(state, player, won, HeroNameOf(won)));
                return;
            }
        }

        foreach (var player in InGame().ToList())
        {
            TrackGrace(player);
            if (DefeatReason(player) is { } reason)
            {
                Defeat(player, reason);
            }
        }

        var left = InGame().ToList();
        if (left.Count == 0)
        {
            End(null, "Every player was defeated.");
        }
        else if (rules.StandardVictory && state.Tracking.TeamsAtStart > 1 && left.Select(p => p.Team).Distinct().Count() == 1)
        {
            End(left[0].Team, "Every enemy was defeated.");
        }
    }

    private IEnumerable<Player> InGame() => state.Players.Where(p => p.TookPart && !p.IsDefeated);

    /// <summary>
    /// The deciding battle's winner's team wins the game; a draw, or no battle at all, is a loss for everyone (ADR-097, ADR-100, ADR-366). The
    /// reasons name the battle (<see cref="DecidingBattles.Name"/>).
    /// </summary>
    private void EvaluateDecidingBattle()
    {
        var name = DecidingBattles.Name(state.Rules);
        switch (state.DecidingBattle)
        {
            case { Result: DecidingBattleResult.Won, Winner: { } winner, Reason: var why }:
                var player = state.GetPlayer(winner);
                End(player.Team, why is null ? $"{player.Name} won the {name}." : $"{player.Name} won the {name}. {why}");
                break;
            case { Result: DecidingBattleResult.Draw, Reason: var why }:
                End(null, why is null ? $"The {name} ended in a draw: both armies fell." : $"The {name} ended in a draw. {why}");
                break;
            case { Result: DecidingBattleResult.NoBattle, Reason: var reason }:
                End(null, reason ?? $"No {name} was fought.");
                break;
        }
    }

    /// <summary>Whether the victory condition holds for the player (its kind's handler, <see cref="ScenarioConditionHandlers"/>).</summary>
    private bool HoldsFor(ScenarioCondition c, Player player) => ScenarioConditionHandlers.Find(c.Kind)?.WonBy(state, c, player) ?? false;

    private string? DefeatReason(Player player)
    {
        foreach (var c in state.Rules.Defeat)
        {
            var handler = ScenarioConditionHandlers.Find(c.Kind);
            var applies = c.Player == player.Id || (c.Player is null && handler is { DefeatsEveryone: true });
            if (applies && handler is not null && handler.LostBy(state, c, player))
            {
                return ScenarioRules.Lost(state, c, HeroNameOf(c));
            }
        }

        // A victory condition with a deadline not met in time (ADR-073); met in time, the game would have ended above.
        if (state.Rules.Victory.FirstOrDefault(c => c.Deadline is { } day && state.Date.AbsoluteDay > day && (c.Player is null || c.Player == player.Id)) is { } missed)
        {
            return ScenarioRules.Missed(state, missed);
        }

        if (!state.Rules.Elimination)
        {
            return null;
        }

        if (!state.HeroesOf(player.Id).Any() && !OwnsTown(player))
        {
            return "Lost every town and hero.";
        }

        return player.TownlessSince is { } since && state.Rules.GraceDays > 0 && state.Date.AbsoluteDay >= since.AbsoluteDay + state.Rules.GraceDays
            ? $"Held no town for {state.Rules.GraceDays} days."
            : null;
    }

    private bool OwnsTown(Player player) => state.ObjectsOf<Town>().Any(t => t.Owner == player.Id);

    /// <summary>Starts the countdown when a player that had a town has none, and stops it when it has one again.</summary>
    private void TrackGrace(Player player)
    {
        if (!state.Rules.Elimination || state.Rules.GraceDays <= 0)
        {
            return;
        }

        if (OwnsTown(player))
        {
            player.HadTown = true;
            if (player.TownlessSince is not null)
            {
                player.TownlessSince = null;
                events.Publish(new GracePeriodEnded(player.Id));
            }
        }
        else if (player.HadTown && player.TownlessSince is null)
        {
            player.TownlessSince = state.Date;
            events.Publish(new GracePeriodStarted(player.Id, new GameDate(state.Date.AbsoluteDay + state.Rules.GraceDays)));
        }
    }

    /// <summary>The hero the end's reason tells of (<see cref="IScenarioConditionHandler.HeroName"/>).</summary>
    private string? HeroNameOf(ScenarioCondition c) => ScenarioConditionHandlers.Find(c.Kind)?.HeroName(state, c);

    /// <summary>What the game remembers for each victory condition before it is checked (<see cref="IScenarioConditionHandler.Track"/>).</summary>
    private void Track()
    {
        var tracking = state.Rules.Victory.Aggregate(state.Tracking, (t, c) => ScenarioConditionHandlers.Find(c.Kind)?.Track(state, c, t) ?? t);
        if (!ReferenceEquals(tracking, state.Tracking))
        {
            state.Tracking = tracking;
        }
    }

    /// <summary>A defeated player leaves: its heroes, on the map and in garrisons, are removed, its towns and mines turn neutral.</summary>
    private void Defeat(Player player, string reason)
    {
        player.IsDefeated = true;
        foreach (var hero in state.AllHeroesOf(player.Id).ToList())
        {
            if (state.GarrisonOf(hero.Id) is { } garrisoned)
            {
                garrisoned.GarrisonHero = null;
            }
            else
            {
                state.RemoveHero(hero);
            }

            if (state.PendingDecision is { } decision && decision.Hero == hero.Id)
            {
                _steps.Resolve(decision);
            }

            // A question of the hero in another open turn's slot (a simultaneous day, ADR-366) goes too.
            foreach (var (_, slot) in state.Slots.ToList())
            {
                if (slot.Decision is { } asked && asked.Hero == hero.Id)
                {
                    slot.Decision = null;
                    slot.DecisionPlayer = null;
                    events.Publish(new DecisionResolved(asked));
                }
            }

            events.Publish(new HeroDefeated(hero.Id, hero.Owner, Retreated: false));
        }

        // Heroes waiting in its taverns go back to the roster (ADR-081).
        state.RemoveRetiredHeroesOf(player.Id);

        foreach (var town in state.ObjectsOf<Town>().Where(t => t.Owner == player.Id).ToList())
        {
            town.Owner = null;
            events.Publish(new TownOwnerChanged(town.Id, player.Id, null));
        }

        foreach (var mine in state.ObjectsOf<Mine>().Where(m => m.Owner == player.Id).ToList())
        {
            mine.Owner = null;
            events.Publish(new MineOwnerChanged(mine.Id, player.Id, null));
        }

        foreach (var dwelling in state.ObjectsOf<CreatureDwelling>().Where(d => d.Owner == player.Id).ToList())
        {
            dwelling.Owner = null;
            events.Publish(new DwellingOwnerChanged(dwelling.Id, player.Id, null));
        }

        foreach (var provider in state.ObjectsOf<ResourceProvider>().Where(p => p.Owner == player.Id).ToList())
        {
            provider.Owner = null;
            events.Publish(new ProviderOwnerChanged(provider.Id, player.Id, null));
        }

        // A defeated player's garrisons turn neutral and keep their troops (ADR-082).
        foreach (var garrison in state.ObjectsOf<MapGarrison>().Where(g => g.Owner == player.Id).ToList())
        {
            garrison.Owner = null;
            events.Publish(new GarrisonOwnerChanged(garrison.Id, player.Id, null));
        }

        state.RemoveCaravansOf(player.Id);
        events.Publish(new PlayerDefeated(player.Id, reason));
    }

    /// <summary>
    /// Ends the game for the team's players still in it. While one of its human players survives, the team's eliminated human players share the
    /// win (ADR-073); eliminated computer players never do, and a computer ally's survival alone wins nothing for eliminated humans.
    /// </summary>
    private void End(TeamId? winningTeam, string reason)
    {
        IReadOnlyList<PlayerId> winners = winningTeam is { } team
            ? state.Players.Where(p => p.TookPart && p.Team == team)
                .Where(p => !p.IsDefeated || (p.IsHuman && InGame().Any(o => o.Team == team && o.IsHuman)))
                .Select(p => p.Id).ToList()
            : [];
        state.Outcome = new GameOutcome(winners, reason, state.Date);
        events.Publish(new GameEnded(winners, reason, state.Date));
    }
}
