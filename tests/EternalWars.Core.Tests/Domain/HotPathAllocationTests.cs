using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The adventure AI's and the path finder's hot paths allocate nothing once warm (guardrail G6, ADR-538): a cost map asked again with nothing
/// changed, a reverse cost map, a route cost the valuer has kept, a target scored again, the enemies' danger asked again and a step's direction;
/// where rules outside them allocate, a named ceiling says what for. What the work answers is summed into a field, so it cannot be left out, and
/// the work is a method of the test, so its delegate is made once.
/// </summary>
public class HotPathAllocationTests
{
    private GameState _state = null!;
    private PathFinder _finder = null!;
    private PathFinder.CostMap? _costs;
    private PathFinder.ReverseCostMap? _reverse;
    private TargetValuer _values = null!;
    private ThreatMap _threats = null!;
    private TargetScan _scan = null!;
    private (MapObject Object, IAiTargetValuer Valuer)[] _targets = [];
    private long _sum;

    /// <summary>
    /// Grass with rough ground, swamp, water and rock and a road; two monsters side by side (tiles guarded by both), a gold pile behind one of
    /// them and another in the open, linked two-way gates, Blue's town with creatures waiting and Blue's hero A, Red's hero B within a day of
    /// the town.
    /// </summary>
    private static GameState World()
    {
        var state = Create(
            "..........rr..~~....",
            "..........rr..~~....",
            "...ss.........##....",
            "...ss...........B...",
            "....................",
            "......##............",
            "......##..A.........",
            "....................",
            "........rr..........",
            "....................");
        Road(state, 7, 0, 19);
        Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 14, 6).Creature = BuiltInCreatures.Footman;
        var area = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 15, 6);
        (area.Creature, area.Mode) = (BuiltInCreatures.Footman, GuardMode.Area); // it guards the pile at (16, 7) too
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 16, 7);
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Ore), 12, 2);
        Link(Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 17, 0), Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 1, 8));
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var line = state.Creatures.BaseCreaturesOf(TownIds.Haven).First();
        town.SetDwelling(line.Id, 1);
        town.SetAvailable(line.Id, 10);
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 30));
        return state;
    }

    private void Begin()
    {
        _state = World();
        var session = Start(_state);
        _state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 5000, Lumber: 10, Ore: 10);
        _finder = new PathFinder(_state);
        var ai = new AiContext(session, AiWeights.Default, controlHumanSlots: true);
        _threats = new ThreatMap(ai);
        _values = new TargetValuer(ai, _threats);
        _scan = new TargetScan(_values, ai, _state.GetHero(A));
        _targets = [.. _state.Objects.Where(o => o is ResourcePile or Town).Select(o => (o, AiTargetValuers.For(o.Kind)!))];
    }

    [Fact]
    public void ACostMap_AskedAgainWithNothingChanged_AllocatesNothingATile()
    {
        Begin();

        Assert.InRange(Allocations.Of(WholeCostMap), 0, OnceASearchBytes);
        Assert.True(_sum > 0);
    }

    [Fact]
    public void AReverseCostMap_AskedAgainWithNothingChanged_AllocatesNothingATile()
    {
        Begin();

        Assert.InRange(Allocations.Of(WholeReverseCostMap), 0, OnceASearchBytes);
        Assert.True(_sum > 0);
    }

    [Fact]
    public void ARouteCost_TheValuerKept_AllocatesNothing()
    {
        Begin();

        Assert.Equal(0, Allocations.Of(EveryWalkCost));
        Assert.True(_sum > 0);
    }

    [Fact]
    public void ATargetScore_AskedAgain_AllocatesNothing()
    {
        Begin();
        _targets = [.. _targets.Where(t => t.Object.VisitPosition == new MapPosition(12, 2))]; // the pile in the open

        Assert.Equal(0, Allocations.Of(ScoreTargets));
        Assert.True(_sum > 0);
    }

    [Fact]
    public void AnOwnTownsScore_AskedAgain_AllocatesOnlyInTheTownAndArtifactRules()
    {
        // Its need: the enemy's danger, the garrison it keeps, what the gold would buy of the creatures waiting.
        Begin();
        _targets = [.. _targets.Where(t => t.Object is Town)];

        Assert.InRange(Allocations.Of(ScoreTargets), 0, TownRulesBytes);
        Assert.True(_sum > 0);
    }

    [Fact]
    public void AGuardedTargetScore_AskedAgain_AllocatesOnlyTheGuardsArmy()
    {
        // The target carries its guards as an army of its own (AiTarget.Opponent): the army, its slots and the stacks' array, nothing else.
        Begin();
        _targets = [.. _targets.Where(t => t.Object.VisitPosition == new MapPosition(16, 7))];

        Assert.InRange(Allocations.Of(ScoreTargets), 1, GuardArmyBytes);
        Assert.True(_sum > 0);
    }

    [Fact]
    public void TheDanger_AskedAgain_AllocatesNothing()
    {
        Begin();

        Assert.Equal(0, Allocations.Of(EveryDanger));
        Assert.True(_sum > 0);
    }

    [Fact]
    public void ADirection_FromItsOffset_AllocatesNothing()
    {
        Assert.Equal(0, Allocations.Of(EveryDirection));
        Assert.Equal(8, _sum);
    }

    /// <summary>The most a guarded target's own army takes: an <see cref="Army"/> of one stack (the object, its slot list, the stacks' array).</summary>
    private const long GuardArmyBytes = 256;

    /// <summary>
    /// What a search allocates once, whatever the tiles it answers: the hero's cost of each terrain, worked out at its first step on it by
    /// <see cref="MovementRules"/> (the army's town and the hero's statuses read through LINQ), and whether the owner sees a hero on the way
    /// (<see cref="GameState.CanSee"/>: the Veil's rank read through LINQ). A tile's answer allocates nothing.
    /// </summary>
    private const long OnceASearchBytes = 2048;

    /// <summary>
    /// What an own town's score allocates outside the AI: whether the hero carries the Grail (<c>HeroArtifacts.Has</c> reads the worn slots
    /// through LINQ), the creatures waiting (<see cref="Town.Available"/> enumerated as an interface) and what the gold buys of them
    /// (<see cref="TownRules.MaxAffordable"/> through LINQ).
    /// </summary>
    private const long TownRulesBytes = 3072;

    private void WholeCostMap()
    {
        _costs = _finder.CostsFrom(A, reuse: _costs);
        _sum = 0;
        for (var y = 0; y < _state.Map.Height; y++)
        {
            for (var x = 0; x < _state.Map.Width; x++)
            {
                _sum += _costs.CostTo(new MapPosition(x, y)) ?? 0;
            }
        }
    }

    private void WholeReverseCostMap()
    {
        _reverse = _finder.CostsTo(A, new MapPosition(18, 9), reuse: _reverse);
        _sum = 0;
        for (var y = 0; y < _state.Map.Height; y++)
        {
            for (var x = 0; x < _state.Map.Width; x++)
            {
                // Origins a hero can stand on; one on an object's entrance is asked of a route search, whose route is a result of its own.
                var origin = new MapPosition(x, y);
                if (MovementRules.CheckTile(_state, origin) == MoveResult.Moved && _state.ObjectCellAt(origin) is null)
                {
                    _sum += _reverse.CostFrom(origin) ?? 0;
                }
            }
        }
    }

    private void EveryWalkCost()
    {
        var hero = _state.GetHero(A);
        _sum = 0;
        for (var y = 0; y < _state.Map.Height; y++)
        {
            for (var x = 0; x < _state.Map.Width; x++)
            {
                // Not a hero's tile: whether the owner sees the hero there is the rules' (GameState.CanSee, OnceASearchBytes).
                if (_state.HeroAt(new MapPosition(x, y)) is null)
                {
                    _sum += _values.WalkCost(hero, new MapPosition(x, y)) ?? 0;
                }
            }
        }
    }

    private void ScoreTargets()
    {
        _sum = 0;
        foreach (var (target, valuer) in _targets)
        {
            _sum += (long)(valuer.Value(_scan, target, target.VisitPosition)?.Value ?? 0);
        }
    }

    private void EveryDanger()
    {
        _sum = 0;
        for (var y = 0; y < _state.Map.Height; y++)
        {
            for (var x = 0; x < _state.Map.Width; x++)
            {
                _sum += _threats.Danger(Blue, new MapPosition(x, y));
            }
        }
    }

    private void EveryDirection()
    {
        _sum = 0;
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                _sum += DirectionExtensions.FromOffset(dx, dy) is { } direction && direction.ToOffset() == (dx, dy) ? 1 : 0;
            }
        }
    }
}
