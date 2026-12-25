using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// Who commands the open battle from one screen (ADR-452): the persons who play at it (<see cref="Here"/>: every person on one computer, only a
/// LAN game's own colours on each of its computers, ADR-195), so a battle view knows who chooses the width, deploys or acts now, whom it waits
/// for, who may hand the battle to quick combat, and which battles it opens. The replay viewer's seats (<see cref="Watching"/>) command nothing
/// and open every battle (ADR-164). The seats only read the game; a view adds its own conditions (the battle shown, its animations caught up,
/// its result on screen). Made by <see cref="BattleService.Seats"/>.
/// </summary>
public sealed class BattleSeats
{
    private static readonly BattleSide[] Sides = [BattleSide.Attacker, BattleSide.Defender];

    private readonly GameState _state;
    private readonly BattleService _battles;

    internal BattleSeats(GameState state, BattleService battles, Func<PlayerId, bool>? playsHere, bool watching)
    {
        _state = state;
        _battles = battles;
        PlaysHere = playsHere;
        Watching = watching;
    }

    /// <summary>Whether a person plays at this screen; null on one computer, where every person does.</summary>
    public Func<PlayerId, bool>? PlaysHere { get; }

    /// <summary>The replay viewer's seats: nobody commands or deploys from this screen.</summary>
    public bool Watching { get; }

    /// <summary>Whether <paramref name="player"/> plays at this screen (every player on one computer).</summary>
    public bool Here(PlayerId player) => PlaysHere?.Invoke(player) ?? true;

    /// <summary>The persons commanding the open battle's sides, the attacker's first; none outside a battle or when the computer fights both.</summary>
    public IReadOnlyList<PlayerId> People => _state.Battle is null ? [] : [.. Sides.Select(_battles.Commander).OfType<PlayerId>()];

    /// <summary>Who chooses the battlefield's width now (ADR-072), if they play here; else null.</summary>
    public PlayerId? WidthChooser =>
        !Watching && _state.Battle is { Phase: BattlePhase.ChoosingWidth, WidthChooser: { } side } ? CommanderHere(side) : null;

    /// <summary>Who places stacks now: the deployer's commander during the deployment step, if they play here; else null.</summary>
    public PlayerId? Deployer =>
        !Watching && _state.Battle is { Phase: BattlePhase.Deploying, Deployer: { } side } ? CommanderHere(side) : null;

    /// <summary>Who may act now: the commander of the active unit, if they play here; else null.</summary>
    public PlayerId? Commander =>
        !Watching && _state.Battle is { Phase: BattlePhase.Fighting, ActiveUnit: { } active } ? CommanderHere(active.Side) : null;

    /// <summary>The person who deploys or acts now when they play on another computer (the screen waits for their move); else null.</summary>
    public PlayerId? WaitingFor =>
        !Watching && _state.Battle is { Phase: BattlePhase.Fighting or BattlePhase.Deploying } battle
        && (battle.Phase == BattlePhase.Deploying ? battle.Deployer : battle.ActiveUnit?.Side) is { } side
        && _battles.Commander(side) is { } commander && !Here(commander)
            ? commander
            : null;

    /// <summary>
    /// Who may hand the battle to quick combat: the first side's commander, when every person commanding a side plays here (a battle with a side
    /// commanded on another computer is fought by hand, ADR-195); else null.
    /// </summary>
    public PlayerId? QuickCombatPlayer => !Watching && People is { Count: > 0 } people && people.All(Here) ? people[0] : null;

    /// <summary>
    /// Whether this screen opens <paramref name="battle"/>: the replay viewer every battle, any other screen one whose side a person here commands
    /// (ADR-195). On one computer it also opens a battle no person fights when <paramref name="viewer"/>, whose sight the map is drawn with (null
    /// sees everything), sees it fought (ADR-760), and the one that decides the game. A tournament never does (ADR-366): the players learn nothing
    /// of each other before their battle.
    /// </summary>
    public bool Shows(BattleState battle, PlayerId? viewer)
    {
        if (Watching || new[] { battle.Attacker, battle.Defender }.Any(p => !p.IsComputer && p.Owner is { } owner && Here(owner)))
        {
            return true;
        }

        return PlaysHere is null && !_state.Rules.Tournament
            && (_state.DecidingBattle is { Result: DecidingBattleResult.Fighting } || viewer is not { } eyes || Sees(eyes, battle));
    }

    /// <summary>The sides of <paramref name="battle"/> played at this screen, for the result's title (<see cref="BattleSummary.SidesPlayedHere"/>; none when watching).</summary>
    public IReadOnlySet<BattleSide> SidesPlayedHere(BattleState battle) =>
        Watching ? new HashSet<BattleSide>() : BattleSummary.SidesPlayedHere(_state, battle, PlaysHere);

    /// <summary>
    /// The place is in sight, and so is each side's hero, whose presence the battle would give away: one on the map as the map shows it (the
    /// attacker still stands beside the place, perhaps in the fog), one in a garrison unless Veil III hides it (ADR-120).
    /// </summary>
    private bool Sees(PlayerId viewer, BattleState battle) =>
        _state.Fog.IsInSight(viewer, battle.Location)
        && new[] { battle.Attacker, battle.Defender }.All(p => p.Hero is not { } id
            || (_state.MapHero(id) is { } rider ? _state.CanSee(viewer, rider)
                : _state.FindHero(id) is not { } garrisoned || !AdventureMagic.VeilConcealsAt(_state, garrisoned, viewer, battle.Location)));

    private PlayerId? CommanderHere(BattleSide side) => _battles.Commander(side) is { } commander && Here(commander) ? commander : null;
}
