using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// Leaving a battle early (ADR-070, CMB-1; built ADR-081). A hero may <b>retreat</b> from any battle but the defence of a siege (ADR-464): its army is lost, the hero waits in
/// its player's taverns. It may <b>surrender</b> to a player (never to neutrals) for half the gold cost of its surviving creatures, paid to
/// that player: it keeps its army. Computer players retreat when their army is almost beaten; they do not surrender. Nobody leaves a battle locked by
/// an artifact, nor a tournament's battle (ADR-366).
/// </summary>
public static class SurrenderRules
{
    /// <summary>The AI retreats once its army is worth this share of the enemy's or less (tuning, combat.md).</summary>
    public const double RetreatBelowShare = 0.2;

    /// <summary>Half the gold cost of the side's surviving creatures (war machines are free), rounded up.</summary>
    public static int Price(BattleState battle, BattleSide side) =>
        (int)Math.Min(int.MaxValue, (battle.OwnedArmyOf(side).Sum(u => (long)u.Count * u.Creature.Cost.Gold) + 1) / 2);

    /// <summary>Whether a hero's artifact (the Shackles of War, ADR-111) keeps both sides on the field: no retreat, no surrender.</summary>
    public static bool IsLocked(BattleState battle) => battle.Attacker.Bonus.NoRetreat || battle.Defender.Bonus.NoRetreat;

    public const string LockedRefusal = "Nobody may leave this battle.";

    /// <summary>Why nobody leaves a tournament's battle: the greyed buttons' hover text, and the battle's first prompt (ADR-366).</summary>
    public const string TournamentRefusal = "No retreat or surrender in the tournament's battle.";

    /// <summary>Why the side cannot retreat now, or null when it can.</summary>
    public static string? CheckRetreat(BattleState battle, BattleSide side) =>
        battle.Participant(side).Hero is null ? "Only a hero can retreat."
        : IsGarrisonHero(battle.Participant(side)) ? GarrisonRefusal
        : battle.Siege is not null && side == BattleSide.Defender ? SiegeRefusal
        : battle.NoLeaving ? TournamentRefusal
        : IsLocked(battle) ? LockedRefusal
        : null;

    public const string GarrisonRefusal = "A garrison hero does not leave its town.";

    /// <summary>Why the defenders of a siege stay (ADR-464): a town under siege is held to the end, or surrendered.</summary>
    public const string SiegeRefusal = "The defenders of a siege do not retreat.";

    /// <summary>A town's garrison hero (ADR-112): a hero side that also holds the town; it neither retreats nor surrenders.</summary>
    public static bool IsGarrisonHero(BattleParticipant participant) => participant is { Hero: not null, Guard: not null };

    /// <summary>Why the side cannot surrender now, or null when it can.</summary>
    public static string? Check(GameState state, BattleState battle, BattleSide side)
    {
        var participant = battle.Participant(side);
        if (participant.Hero is null || participant.Owner is not { } owner)
        {
            return "Only a hero can surrender.";
        }

        if (IsGarrisonHero(participant))
        {
            return GarrisonRefusal;
        }

        if (battle.NoLeaving)
        {
            return TournamentRefusal;
        }

        if (IsLocked(battle))
        {
            return LockedRefusal;
        }

        if (battle.Participant(side.Opponent()).Owner is null)
        {
            return "Neutral creatures do not take surrenders.";
        }

        var price = Price(battle, side);
        return state.GetPlayer(owner).Resources.Gold >= price ? null : $"Surrendering costs {price} gold.";
    }

    /// <summary>
    /// Whether a computer player's hero gives the battle up (ADR-070): its army is worth at most <see cref="RetreatBelowShare"/> of the
    /// enemy's. War machines do not count.
    /// </summary>
    public static bool ShouldRetreat(BattleState battle, BattleSide side) =>
        CheckRetreat(battle, side) is null && Worth(battle, side) <= Worth(battle, side.Opponent()) * RetreatBelowShare;

    private static long Worth(BattleState battle, BattleSide side) => battle.LivingArmyOf(side).Sum(u => (long)u.Count * u.Creature.FightValue);
}
