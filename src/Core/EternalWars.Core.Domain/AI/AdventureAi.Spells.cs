using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// The adventure spells the computer casts (ADR-184), each through <see cref="CastAdventureSpellCommand"/> like a player: Town Portal to a
/// threatened town or to troops waiting far away, Dimension Door or Fly to shorten a long route, Pathfinder's Call and Ashwalk when today's route
/// crosses enough of their terrain, View Terrain over unexplored ground, Grave Whisper for a necromancer, Veil on the main hero once an enemy
/// hero is in sight. The spells that only show something (Distant Vision, Detect Magic, Ledger of Ages, Eavesdrop) are not cast: the AI reads
/// what its player knows from the state (ADR-125), so they would tell it nothing new.
/// </summary>
public sealed partial class AdventureAi
{
    private readonly Dictionary<HeroId, int> _doorChecks = [];

    /// <summary>Whether the hero could cast the spell now (before picking any cell).</summary>
    private bool CanCast(Hero hero, Common.SpellId spell) => AdventureMagic.Refusal(_state, hero, spell, null, aimed: false) is null;

    /// <summary>
    /// Whether the hero can spare the mana for a convenience spell: what is left still pays for its dearest battle spell (a fight may come
    /// today).
    /// </summary>
    private bool Spares(Hero hero, Common.SpellId spell)
    {
        var keep = MagicRules.Known(hero, _state.Spells).Where(k => !k.Spell.IsAdventure)
            .Select(k => ManaRules.SpellCost(hero, k.Spell.Mana)).DefaultIfEmpty(0).Max();
        return hero.Mana - AdventureMagic.Cost(_state, hero, spell) >= keep;
    }

    private bool Cast(PlayerId player, Hero hero, Common.SpellId spell, MapPosition? target = null) =>
        _ai.Execute(new CastAdventureSpellCommand(player, hero.Id, spell, target)).IsAccepted;

    /// <summary>The spells cast before the hero picks where to go: they change what it knows (View Terrain) or last past today.</summary>
    private void CastBeforeMoving(PlayerId player, Hero hero)
    {
        if (_ai.Preparing || hero.Army.IsEmpty)
        {
            return;
        }

        // Grave Whisper: the next victory raises more undead; it lasts until then or the week's end.
        if (hero.SkillLevelOf(NecromancyRules.Skill) > SkillLevel.None && AdventureMagic.NecromancyPercent(hero) == 0
            && CanCast(hero, AdventureMagic.GraveWhisper) && Spares(hero, AdventureMagic.GraveWhisper))
        {
            Cast(player, hero, AdventureMagic.GraveWhisper);
        }

        // Veil: once an enemy hero is in sight, the main army's counts are hidden from it for the week.
        if (_ai.Active(player) && hero.Id == _ai.Main && AdventureMagic.VeilRank(hero) == 0 && _threats.Threats(player).Count > 0
            && CanCast(hero, AdventureMagic.Veil) && Spares(hero, AdventureMagic.Veil))
        {
            Cast(player, hero, AdventureMagic.Veil);
        }

        if (_ai.Active(player) && CanCast(hero, AdventureMagic.ViewTerrain) && Spares(hero, AdventureMagic.ViewTerrain)
            && UnexploredShare(hero.Owner, hero.Position, AdventureMagic.ViewTerrainRadius(AdventureMagic.RankOf(_state, hero, AdventureMagic.ViewTerrain))) >= _weights.ViewTerrainShare)
        {
            Cast(player, hero, AdventureMagic.ViewTerrain);
        }
    }

    /// <summary>The share of the map's cells within <paramref name="radius"/> of <paramref name="center"/> that the player has not explored.</summary>
    private double UnexploredShare(PlayerId owner, MapPosition center, int radius)
    {
        var (all, unexplored) = (0, 0);
        for (var y = center.Y - radius; y <= center.Y + radius; y++)
        {
            for (var x = center.X - radius; x <= center.X + radius; x++)
            {
                var cell = new MapPosition(x, y, center.Level);
                if (_state.Map.Contains(cell))
                {
                    all++;
                    unexplored += _state.Fog.IsExplored(owner, cell) ? 0 : 1;
                }
            }
        }

        return all == 0 ? 0 : (double)unexplored / all;
    }

    /// <summary>
    /// Fly if the route to <paramref name="target"/> saves its casting cost. Otherwise consider native terrain spells
    /// and Dimension Door. A change of movement rules invalidates the previous route.
    /// </summary>
    private bool CastForRoute(PlayerId player, Hero hero, MapPosition target)
    {
        if (_ai.Preparing)
        {
            return false;
        }

        if (hero.IsFlying)
        {
            return false;
        }

        if (CanCast(hero, AdventureMagic.Fly) && Spares(hero, AdventureMagic.Fly)
            && new PathFinder(_state).Plan(hero, target, respectFog: true, from: null, hero.MovementPoints - AdventureMagic.MovementCost) is { } flight
            && (_values.WalkCost(hero, target) is not { } walk || flight.TotalCost + AdventureMagic.MovementCost < walk)
            && Cast(player, hero, AdventureMagic.Fly))
        {
            return true;
        }

        foreach (var spell in new[] { AdventureMagic.PathfindersCall, AdventureMagic.Ashwalk })
        {
            if (_ai.Active(player) && !hero.Statuses.Any(s => s.Source == spell) && CanCast(hero, spell) && Spares(hero, spell)
                && _session.Movement.FindPath(hero.Id, target) is { } path)
            {
                var rank = AdventureMagic.RankOf(_state, hero, spell);
                var extra = rank >= 3 ? hero.MaxMovementPoints * AdventureMagic.NativeWalkMovementPercent / 100 : 0;
                if (NativeSaving(hero, path, AdventureMagic.NativeTerrains(spell, rank)) + extra >= AdventureMagic.MovementCost + _weights.NativeWalkSaving)
                {
                    Cast(player, hero, spell);
                }
            }
        }

        return _ai.Active(player) && DoorTowards(player, hero, target);
    }

    /// <summary>
    /// The movement today's part of the route would save with <paramref name="terrains"/> native: each step that leaves such a tile off a road
    /// would cost the native price (rivers and diagonals included).
    /// </summary>
    private int NativeSaving(Hero hero, HeroPath path, IReadOnlySet<TerrainType> terrains)
    {
        var map = _state.Map;
        var saving = 0;
        var from = hero.Position;
        foreach (var step in path.Steps)
        {
            if (step.Day > 0)
            {
                break;
            }

            if (step.Kind == PathStepKind.Walk && terrains.Contains(map.GetTerrain(from))
                && !(map.GetRoad(from) != RoadType.None && map.GetRoad(step.Position) != RoadType.None))
            {
                var native = map.GetRiver(from) != RiverType.None ? RiverRules.WithPenalty(TerrainCatalog.NativeCost) : TerrainCatalog.NativeCost;
                var diagonal = from.X != step.Position.X && from.Y != step.Position.Y;
                saving += Math.Max(0, step.Cost - (diagonal ? MovementRules.DiagonalCost(native) : native));
            }

            from = step.Position;
        }

        return saving;
    }

    /// <summary>
    /// Dimension Door towards <paramref name="target"/> when the hero cannot walk there today: the landing (within range, in one of the eight
    /// directions for Dimension Door, safe from enemy heroes too strong for it) whose route to the target is cheapest, if it saves <see cref="AiWeights.DoorSaving"/> beyond
    /// the cast's 500 movement points.
    /// </summary>
    private bool DoorTowards(PlayerId player, Hero hero, MapPosition target)
    {
        const string spell = AdventureMagic.DimensionDoor;
        if (!CanCast(hero, spell) || _doorChecks.GetValueOrDefault(hero.Id) >= _weights.DoorChecksPerHero)
        {
            return false;
        }

        _doorChecks[hero.Id] = _doorChecks.GetValueOrDefault(hero.Id) + 1;
        var walk = _values.WalkCost(hero, target);
        if (walk is { } cost && cost <= hero.MovementPoints)
        {
            return false;
        }

        var rank = AdventureMagic.RankOf(_state, hero, spell);
        var bestCost = walk is { } w ? w - AdventureMagic.MovementCost - _weights.DoorSaving : int.MaxValue;
        MapPosition? best = null;
        PathFinder.ReverseCostMap? fromLandings = null;
        foreach (var tile in Landings(hero.Position, rank))
        {
            if (AdventureMagic.Refusal(_state, hero, spell, tile) is not null
                || !_threats.Holds(_ai.ArmyPower(hero.Army), _threats.Danger(hero.Owner, tile)))
            {
                continue;
            }

            fromLandings ??= _values.CostsTo(hero, target);
            if (fromLandings.CostFrom(tile) is { } costFromTile && costFromTile < bestCost)
            {
                (best, bestCost) = (tile, costFromTile);
            }
        }

        return best is { } destination && Cast(player, hero, spell, destination);
    }

    private static IEnumerable<MapPosition> Landings(MapPosition origin, int rank)
    {
        var range = AdventureMagic.DimensionDoorRange(rank);
        foreach (var direction in DirectionExtensions.All)
        {
            var landing = origin;
            for (var distance = 1; distance <= range; distance++)
            {
                landing = landing.Step(direction);
                yield return landing;
            }
        }
    }

    /// <summary>
    /// Town Portal (ADR-120, ADR-184), to the town the hero would go to (from rank II any own town, else the nearest): one threatened by an enemy
    /// the garrison alone cannot hold but the two together can, or one whose waiting troops call the hero home (<see cref="TargetValuer.TownNeed"/>) when the
    /// walk there takes more than a day. Not when the hero could walk to a threatened town today.
    /// </summary>
    private bool PortalHome(PlayerId player, Hero hero)
    {
        if (_ai.Preparing || !CanCast(hero, AdventureMagic.TownPortal))
        {
            return false;
        }

        var rank = AdventureMagic.RankOf(_state, hero, AdventureMagic.TownPortal);
        var towns = rank >= 2
            ? _state.ObjectsOf<Town>().Where(t => AdventureMagic.PortalTown(_state, hero, t.VisitPosition) == t).ToList()
            : AdventureMagic.PortalTown(_state, hero) is { } nearest ? [nearest] : [];
        foreach (var town in towns.OrderByDescending(t => _values.TownNeed(hero, t)).ThenBy(t => t.Id.Value))
        {
            var need = _values.TownNeed(hero, town);
            if (need <= 0)
            {
                continue;
            }

            var danger = _threats.Danger(player, town.VisitPosition);
            var walk = _values.WalkCost(hero, town.VisitPosition);
            var worth = danger > 0
                ? walk is not { } cost || cost > hero.MovementPoints
                : walk is not { } far || far > hero.MaxMovementPoints;
            if (worth)
            {
                return Cast(player, hero, AdventureMagic.TownPortal, rank >= 2 ? town.VisitPosition : null);
            }
        }

        return false;
    }
}
