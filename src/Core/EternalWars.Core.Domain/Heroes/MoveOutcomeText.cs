using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Pathfinding;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>A hero's move, step or planned route in words, for the adventure map's status line.</summary>
public static class MoveOutcomeText
{
    /// <summary>What a map command did: its outcome described, or the refusal.</summary>
    public static string Of(CommandResult result) => result.IsAccepted ? Describe(result.Outcome) : Texts.Line("common.refused", ("reason", result.Error));

    /// <summary>A step's or a move's result (a <see cref="MovementOutcome"/> or a <see cref="MoveResult"/>); empty for none.</summary>
    public static string Describe(object? outcome) => outcome switch
    {
        MovementOutcome move => move.Arrived
            ? Texts.Plural("move.arrived", move.StepsTaken)
            : Texts.Plural("move.stopped", move.StepsTaken, ("reason", Describe(move.StopReason))),
        MoveResult reason => reason switch
        {
            MoveResult.Moved => Texts.Line("move.moved"),
            MoveResult.NotYourTurn => Texts.Line("move.not-your-turn"),
            MoveResult.DecisionPending => Texts.Line("move.decision-pending"),
            MoveResult.OutOfBounds => Texts.Line("move.out-of-bounds"),
            MoveResult.Impassable => Texts.Line("move.impassable"),
            MoveResult.Blocked => Texts.Line("move.blocked"),
            MoveResult.Occupied => Texts.Line("move.occupied"),
            MoveResult.NotEnoughMovementPoints => Texts.Line("move.no-movement"),
            MoveResult.NoPath => Texts.Line("move.no-path"),
            MoveResult.Interrupted => Texts.Line("move.interrupted"),
            MoveResult.Met => Texts.Line("move.met"),
            MoveResult.BattleStarted => Texts.Line("move.battle"),
            MoveResult.EnemySpotted => Texts.Line("move.enemy-spotted"),
            MoveResult.GuardEncountered => Texts.Line("move.guards"),
            MoveResult.CollectedFromAdjacent => Texts.Line("move.picked-up"),
            MoveResult.NoArmy => Texts.Line("move.no-army"),
            MoveResult.QuestVisited => Texts.Line("move.quest"),
            _ => reason.Name(),
        },
        null => "",
        _ => outcome.ToString() ?? "",
    };

    /// <summary>A previewed route: its length and the days it takes.</summary>
    public static string Route(HeroPath path) => Texts.Line("move.route",
        ("steps", Texts.Plural("move.steps", path.Steps.Count)), ("days", Texts.Plural("move.days", path.Turns)));
}
