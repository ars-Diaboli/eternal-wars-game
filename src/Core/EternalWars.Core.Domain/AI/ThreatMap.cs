using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// The danger enemy heroes pose to the player's heroes and towns: the visible enemy heroes, their army power as the player knows it and the
/// tiles each can reach in a day (ADR-184); whether a place holds against the strongest of them (<see cref="AiWeights.SafeShare"/>), and when
/// a hero stays to defend a town or moves into its garrison (ADR-112). On an arena's preparation day nothing is in danger (ADR-160).
/// </summary>
internal sealed class ThreatMap(AiContext ai)
{
    private readonly GameState _state = ai.State;
    private readonly Dictionary<PlayerId, List<(Hero Enemy, long Power, IReadOnlySet<MapPosition> Reach)>> _threats = [];
    private int _threatsAt = -1;
    private readonly Dictionary<(HeroId, MapPosition), IReadOnlySet<MapPosition>> _reach = [];
    private PathFinder? _paths;
    private PathFinder.CostMap? _flood;

    /// <summary>How many objects the map held when <see cref="_reach"/> was worked out: a guard beaten or a thing taken can open the way.</summary>
    private int _reachObjects = -1;

    /// <summary>Forgets the enemies' reach at the start of a turn (it holds while the enemy does not move and no object leaves the map).</summary>
    public void BeginTurn() => _reach.Clear();

    /// <summary>
    /// Visible enemy heroes, their army power and the tiles each can reach in a day. Kept until the next command runs (only commands change the
    /// game), as every candidate target and flooded tile asks for it.
    /// </summary>
    public IReadOnlyList<(Hero Enemy, long Power, IReadOnlySet<MapPosition> Reach)> Threats(PlayerId owner) => ThreatList(owner);

    /// <summary><see cref="Threats"/> as the list it is, which the questions of every tile walk without an enumerator.</summary>
    private List<(Hero Enemy, long Power, IReadOnlySet<MapPosition> Reach)> ThreatList(PlayerId owner)
    {
        if (_threatsAt != ai.Session.CommandLog.Count)
        {
            _threats.Clear();
            _threatsAt = ai.Session.CommandLog.Count;
        }

        if (!_threats.TryGetValue(owner, out var threats))
        {
            threats = ListThreats(owner);
            _threats[owner] = threats;
        }

        return threats;
    }

    /// <summary>The list <see cref="Threats"/> keeps (a method of its own, so a question it answers from the list makes no closure).</summary>
    private List<(Hero Enemy, long Power, IReadOnlySet<MapPosition> Reach)> ListThreats(PlayerId owner)
    {
        WorkCounters.ThreatList();
        return [.. _state.Heroes
            .Where(h => _state.AreEnemies(owner, h.Owner) && _state.CanSee(owner, h) && _state.Fog.IsExplored(owner, h.Position))
            .Select(h => (h, ai.ArmyPower(ai.Seen(h)), ReachOf(h)))];
    }

    /// <summary>
    /// The tiles an enemy hero can reach with a day's full movement (ADR-184): <see cref="PathFinder.DayReach"/>, the game's own route rule for
    /// that hero (<see cref="RouteRules"/>) with its step costs, in the <see cref="RouteView.Full"/> mode (the AI does not know the enemy's fog,
    /// so it assumes the enemy knows the ground and every hero). Its routes stop at a hero (whoever's: the place counts as one it could strike
    /// at), an object's entrance and a guarded tile, whose monster it reaches too; a border post it has no key for and a Quest Gate whose quest
    /// it does not meet it does not reach; it passes its own and allied garrisons and goes through gates. It reads the enemy's real keys and
    /// quest, as its path finder would. Kept for the turn (the enemy does not move during it) while no object leaves the map.
    /// </summary>
    public IReadOnlySet<MapPosition> ReachOf(Hero enemy)
    {
        if (_reachObjects != _state.Objects.Count)
        {
            _reach.Clear();
            _reachObjects = _state.Objects.Count;
        }

        if (_reach.TryGetValue((enemy.Id, enemy.Position), out var known))
        {
            return known;
        }

        var started = WorkClock.Now();
        var budget = Math.Max(1, MovementAllowance.Daily(_state, enemy)); // its next day: what its army allows
        _paths ??= new PathFinder(_state);
        var reach = _paths.DayReach(enemy, budget, RouteView.Full, _flood ??= new PathFinder.CostMap());
        _reach[(enemy.Id, enemy.Position)] = reach;
        WorkCounters.EnemyReach(started);
        return reach;
    }

    /// <summary>The strongest enemy army that can reach the place within a day, leaving out the hero at <paramref name="except"/> (the one being attacked); 0 when none can.</summary>
    public long Danger(PlayerId owner, MapPosition position, MapPosition? except = null)
    {
        if (ai.Preparing)
        {
            return 0;
        }

        long? strongest = null;
        foreach (var (enemy, power, reach) in ThreatList(owner))
        {
            if (enemy.Position != except && reach.Contains(position) && (strongest is not { } s || power > s))
            {
                strongest = power;
            }
        }

        return strongest ?? 0;
    }

    /// <summary>What defends a place for the player: the hero's army, plus the garrison when it is the entrance of an own town.</summary>
    public long DefenceAt(Hero hero, MapPosition position) =>
        ai.ArmyPower(hero.Army) + (_state.ObjectCellAt(position) is { Object: Town town, Cell: FootprintCell.Visit } && town.Owner == hero.Owner ? ai.ArmyPower(town.Garrison) : 0);

    /// <summary>Whether <paramref name="defence"/> holds against <paramref name="danger"/>: no danger, or at least <see cref="AiWeights.SafeShare"/> of it.</summary>
    public bool Holds(long defence, long danger) => danger == 0 || defence >= danger * ai.Weights.SafeShare;

    /// <summary>
    /// What of a town's garrison stays when <paramref name="hero"/> takes the rest along: the weakest stack; or the fewest weakest stacks that
    /// hold the town against the strongest enemy hero the player sees (<see cref="Holds"/>, walls aside), when the hero still has
    /// <see cref="AiWeights.GuardSpareTimes"/> that enemy's power with the others (ADR-475). The stacks kept and their army power.
    /// </summary>
    public (int Stacks, long Power) GuardKept(Hero hero, Armies.Army garrison)
    {
        // The stacks' powers, weakest first.
        Span<long> powers = stackalloc long[Armies.Army.SlotCount];
        var stacks = 0;
        long all = 0;
        for (var slot = 0; slot < Armies.Army.SlotCount; slot++)
        {
            if (garrison[slot] is { } stack)
            {
                powers[stacks++] = ai.Power(stack);
                all = checked(all + powers[stacks - 1]);
            }
        }

        if (stacks == 0)
        {
            return (0, 0);
        }

        powers = powers[..stacks];
        powers.Sort();
        long enemy = 0;
        foreach (var threat in ThreatList(hero.Owner))
        {
            enemy = Math.Max(enemy, threat.Power);
        }

        var army = ai.ArmyPower(hero.Army) + all;
        long kept = 0;
        for (var count = 1; count <= stacks; count++)
        {
            kept += powers[count - 1];
            if (Holds(kept, enemy))
            {
                return army - kept >= enemy * ai.Weights.GuardSpareTimes ? (count, kept) : (1, powers[0]);
            }
        }

        return (1, powers[0]);
    }

    /// <summary>
    /// Whether a hero defending its town should move into the garrison (ADR-112): only a secondary hero while the main hero is out (a garrison hero
    /// never retreats, so the player's last hero does not go in), and only when the hero and the garrison together at least match the danger.
    /// </summary>
    public bool ShouldHoldGarrison(Hero hero, Town town) =>
        hero.Id != ai.Main && ai.Main is { } main && (_state.MapHero(main) is not null) && Defending(hero)
        && DefenceAt(hero, hero.Position) >= Danger(hero.Owner, hero.Position) && TownRules.CheckEnterGarrison(_state, town) is null;

    /// <summary>A hero in an own town that an enemy can reach stays there when the garrison alone could not hold it but the two together can.</summary>
    public bool Defending(Hero hero)
    {
        if (_state.ObjectCellAt(hero.Position) is not { Object: Town town, Cell: FootprintCell.Visit } || town.Owner != hero.Owner)
        {
            return false;
        }

        var danger = Danger(hero.Owner, hero.Position);
        return danger > 0 && !Holds(ai.ArmyPower(town.Garrison), danger) && Holds(DefenceAt(hero, hero.Position), danger);
    }
}
