using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Mends small fairness gaps before an attempt is thrown away (ADR-551). An attempt whose only problems are enforced gaps (ADR-550), each at most
/// <see cref="SmallGapPercent"/> % of its group's average beyond the allowed band, is repaired and checked again, up to <see cref="Rounds"/>
/// times; whatever is still wrong then fails the attempt as before. A repair never changes a tile: it changes what an object holds or swaps two
/// objects of one zone, so connectivity, the relief and every other stage's work stay as they were, and it draws no random number (ties go by
/// object id), so a seed still gives one map.
/// <list type="bullet">
/// <item><b>Treasure</b> (<see cref="Treasure"/>): the unguarded resource piles and chests in a short team's start zones are made worth more, in a
/// rich team's less, each by at most <see cref="TreasureChangePercent"/> % of its worth, nearest the team's starts first, until the team's
/// number is inside the band by <see cref="MarginPercent"/> % of it; the piles beside the mines keep their day of output (ADR-557).</item>
/// <item><b>Mines</b> (<see cref="Mines"/>): two working mines of one zone trade places (each keeping its guard), both or neither on the roads' list,
/// the swap that most narrows the groups' gaps first, up to <see cref="MineSwaps"/> swaps; the piles beside a place become the new mine's.</item>
/// <item><b>Guard way</b> (<see cref="GuardWay"/>): the monster guards on a team's least-guarded way to a rival are made stronger (a way too weak) or
/// weaker (too strong), each by at most <see cref="GuardChangePercent"/> % of its count and within its tier's counts.</item>
/// </list>
/// A mirrored template's zones hold the same on every side, so there only the mines' swap runs (it keeps each zone's mines and their places,
/// in another order; mirrored zones' objects are alike, not exact images, ADR-117); a gap in its treasure or guard way fails the attempt as before.
/// </summary>
public static class FairnessRepairs
{
    /// <summary>A gap is small when it lies at most this share of its group's average beyond the allowed band (about half the tolerance of 15 %).</summary>
    public const int SmallGapPercent = 8;

    /// <summary>A repaired treasure item's worth changes by at most this share of it.</summary>
    public const int TreasureChangePercent = 50;

    /// <summary>A repaired guard's count changes by at most this share of it.</summary>
    public const int GuardChangePercent = 25;

    /// <summary>A repair aims this share of the allowed band inside it, so the group's average moving with the repair leaves the team inside.</summary>
    public const int MarginPercent = 25;

    /// <summary>How many times an attempt is repaired and checked again.</summary>
    public const int Rounds = 2;

    /// <summary>How many swaps of mines one repair makes at most.</summary>
    public const int MineSwaps = 2;

    /// <summary>
    /// Whether a repair is worth trying: the report has problems, every one an enforced gap that is small (<see cref="IsSmall"/>) in a measure the
    /// template's maps can be repaired in.
    /// </summary>
    public static bool Mendable(MapTemplate template, FairnessReport report)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(report);
        return report.Problems.Count > 0 && report.OnlyGaps
            && report.Gaps.Where(g => !g.Advisory).All(g => IsSmall(g) && (g.Measure == FairnessMeasure.MineDistance || template.Symmetry == TemplateSymmetry.None));
    }

    /// <summary>Whether the gap lies at most <see cref="SmallGapPercent"/> % of its group's average beyond the allowed band.</summary>
    public static bool IsSmall(FairnessGap gap)
    {
        ArgumentNullException.ThrowIfNull(gap);
        return gap.Excess <= gap.Average * SmallGapPercent / 100;
    }

    /// <summary>
    /// Repairs the map while <see cref="Mendable"/> says so and a repair changes something, checking it again after each round; the last check's
    /// report. What each round changed is in <see cref="GeneratedMap.Repairs"/>.
    /// </summary>
    internal static FairnessReport Mend(MapTemplate template, GeneratedMap map, FairnessReport report, MapFairness.Survey survey)
    {
        for (var round = 0; round < Rounds && Mendable(template, report); round++)
        {
            var enforced = report.Gaps.Where(g => !g.Advisory).ToList();
            var changed = 0;
            foreach (var gap in enforced.Where(g => g.Measure == FairnessMeasure.TreasureValue))
            {
                changed += Treasure(map, survey, gap);
            }

            if (enforced.Any(g => g.Measure == FairnessMeasure.MineDistance))
            {
                changed += Mines(template, map, survey);
            }

            var touched = new HashSet<MapObjectId>();
            foreach (var gap in enforced.Where(g => g.Measure == FairnessMeasure.GuardPower))
            {
                changed += GuardWay(template, map, survey, gap, touched);
            }

            if (changed == 0)
            {
                break;
            }

            var buffers = survey.Buffers;
            report = MapFairness.Check(template, map, out survey, buffers);
        }

        return report;
    }

    /// <summary>
    /// How far the team's number is to move to come inside the band by the margin. A team alone off its group moves the group's average with it
    /// (by a share of one in the group's teams), so it moves that much further; teams off on both sides move the average about as much each way.
    /// </summary>
    private static double Need(FairnessGap gap)
    {
        var margin = gap.Allowed * MarginPercent / 100;
        var need = gap.Low ? gap.Average - gap.Allowed + margin - gap.Value : gap.Value - (gap.Average + gap.Allowed - margin);
        return gap.Failing == 1 && gap.Teams > 1 ? need * gap.Teams / (gap.Teams - 1) : need;
    }

    /// <summary>The indices (into the survey's starts) of the team's starts.</summary>
    private static List<int> Members(MapFairness.Survey survey, FairnessGap gap) =>
        [.. Enumerable.Range(0, survey.Starts.Count).Where(i => gap.Slots.Contains(survey.Starts[i].Slot!.Value))];

    /// <summary>
    /// Makes the unguarded resource piles and chests of the team's start zones worth more (a short team) or less (a rich one); the number of
    /// objects changed.
    /// </summary>
    private static int Treasure(GeneratedMap map, MapFairness.Survey survey, FairnessGap gap)
    {
        var members = Members(survey, gap);
        var zones = members.Select(i => survey.Starts[i].Zone).ToHashSet();
        var guarded = map.Piles.Where(p => p.Guard is not null).SelectMany(p => p.Objects).ToHashSet();
        var items = map.Objects
            .Where(o => o is ResourcePile or TreasureChest && map.TreasureValues.ContainsKey(o.Id) && !guarded.Contains(o.Id) && !map.MinePiles.ContainsKey(o.Id)
                        && map.Map.Contains(o.VisitPosition)
                        && zones.Contains(map.Layout.ZoneAt(o.VisitPosition.X, o.VisitPosition.Y, o.VisitPosition.Level)))
            .Select(o =>
            {
                var (weights, total) = survey.Shares(o.VisitPosition);
                return (Item: o, Share: total == 0 ? 0 : members.Sum(i => weights[i]) / total);
            })
            .Where(x => x.Share > 0)
            .OrderByDescending(x => x.Share).ThenBy(x => x.Item.Id.Value)
            .ToList();
        var need = Need(gap);
        var (changed, moved) = (0, 0);
        foreach (var (item, share) in items)
        {
            if (need <= 0)
            {
                break;
            }

            var worth = map.TreasureValues[item.Id];
            var change = Math.Min(worth * TreasureChangePercent / 100.0, need / share);
            var (replacement, now) = Revalued(item, (int)Math.Round(gap.Low ? worth + change : worth - change));
            if (now == Held(item) || (gap.Low ? now <= worth : now >= worth))
            {
                continue; // the rounded amount is what the object already holds, or would move the team the wrong way
            }

            map.Exchange(item, replacement, now);
            need -= Math.Abs(now - worth) * share;
            moved += now - worth;
            changed++;
        }

        if (changed > 0)
        {
            map.Repaired(Texts.Plural("gen.repair.treasure", changed, ("start", gap.Team), ("worth", HeroCard.Signed(moved))));
        }

        return changed;
    }

    /// <summary>What the item holds now in gold (the treasure stage records the worth it drew; the object holds it rounded); -1 when it is left open.</summary>
    private static int Held(MapObject item) => item switch
    {
        ResourcePile { Amount: { } amount } pile => amount * TreasurePlacer.GoldValue(pile.Resource),
        TreasureChest { FixedValues: { } values } => values.Gold,
        ResourcePile or TreasureChest => -1, // left open (rolled when the game starts): any fixed worth is a change
        _ => throw new ArgumentException($"{item} is no resource pile or chest.", nameof(item)),
    };

    /// <summary>The item made worth about <paramref name="worth"/> (whole resources, chests in hundreds of gold as the treasure stage makes them) and what it is worth now.</summary>
    private static (MapObject Item, int Worth) Revalued(MapObject item, int worth)
    {
        switch (item)
        {
            case ResourcePile pile:
            {
                var unit = TreasurePlacer.GoldValue(pile.Resource);
                var amount = Math.Max(1, (int)Math.Round((double)worth / unit));
                return (new ResourcePile(pile.Id, pile.Definition, pile.Position, amount), amount * unit);
            }

            case TreasureChest chest:
            {
                var gold = Math.Max(600, (int)Math.Round(worth / 100.0) * 100);
                return (new TreasureChest(chest.Id, chest.Definition, chest.Position, new ChestValues(gold, gold - 500)), gold);
            }

            default:
                throw new ArgumentException($"{item} is no resource pile or chest.", nameof(item));
        }
    }

    /// <summary>
    /// The piles beside the mine at <paramref name="here"/>'s place (ADR-557) become piles of the mine that took the place,
    /// <paramref name="moved"/>: its resource, a day of its output, treasure of that worth. They stay where they are.
    /// </summary>
    private static void MinePilesOf(GeneratedMap map, Mine here, Mine moved)
    {
        var piles = map.Objects.OfType<ResourcePile>().Where(p => map.MinePiles.TryGetValue(p.Id, out var mine) && mine == here.Id).ToList();
        var definition = map.Definition(BuiltInMapObjects.PileId(moved.Resource));
        var amount = SettlementPlacer.MinePileAmount(moved.Definition);
        foreach (var pile in piles.Where(p => p.Footprint.OccupiedCells.SequenceEqual(definition.Footprint.OccupiedCells)))
        {
            map.Exchange(pile, new ResourcePile(pile.Id, definition, pile.Position, amount), amount * TreasurePlacer.GoldValue(moved.Resource));
        }
    }

    /// <summary>
    /// Swaps mines of one zone (both or neither on the roads' list, each keeping its guard) while a swap narrows the groups' gaps in mine distance,
    /// each mine's piles taking the resource of the mine that took its place (ADR-557); the number of mines changed.
    /// </summary>
    private static int Mines(MapTemplate template, GeneratedMap map, MapFairness.Survey survey)
    {
        var mines = map.Objects.OfType<Mine>().Where(m => map.Map.Contains(m.VisitPosition)).ToList();
        var starts = survey.Starts.Count;
        var cost = mines.Select(m => Enumerable.Range(0, starts).Select(s => survey.At(s, m.VisitPosition)).ToArray()).ToArray();
        var zone = mines.Select(m => map.Layout.ZoneAt(m.VisitPosition.X, m.VisitPosition.Y, m.VisitPosition.Level)).ToArray();
        var roads = template.Roads.Enabled ? template.Roads.Mines.ToHashSet() : [];
        var resources = mines.Select(m => m.Resource).Distinct().Order().ToList();
        var groups = MapFairness.Groups(template, survey.Starts);

        // Only working mines trade places: an abandoned mine is treasure, kept by its id (ADR-418).
        var swappable = mines.Select(m => m.Definition.Id == BuiltInMapObjects.MineId(m.Resource) && !map.TreasureValues.ContainsKey(m.Id)).ToArray();

        // Which mine stands at each place: a swap trades the identities of two places.
        var at = Enumerable.Range(0, mines.Count).ToArray();
        double Score()
        {
            var sums = new int[starts];
            for (var s = 0; s < starts; s++)
            {
                var total = 0L;
                foreach (var resource in resources)
                {
                    var nearest = int.MaxValue;
                    for (var place = 0; place < mines.Count; place++)
                    {
                        if (mines[at[place]].Resource == resource && cost[place][s] < nearest)
                        {
                            nearest = cost[place][s];
                        }
                    }

                    total += nearest == int.MaxValue ? 0 : nearest;
                }

                sums[s] = (int)(total / 2);
            }

            return groups.Sum(group => MapFairness.Excess([.. group.Select(team => (int)Math.Round(team.Average(s => sums[s])))], MapFairness.DistanceSlack));
        }

        var score = Score();
        var swaps = new List<string>();
        for (var swap = 0; swap < MineSwaps && score > 0; swap++)
        {
            (int A, int B, double Score)? best = null;
            for (var a = 0; a < mines.Count; a++)
            {
                for (var b = a + 1; b < mines.Count; b++)
                {
                    var (first, second) = (mines[at[a]], mines[at[b]]);
                    if (!swappable[a] || !swappable[b] || zone[a] != zone[b] || first.Resource == second.Resource
                        || roads.Contains(first.Resource) != roads.Contains(second.Resource)
                        || !first.Footprint.OccupiedCells.SequenceEqual(second.Footprint.OccupiedCells))
                    {
                        continue;
                    }

                    (at[a], at[b]) = (at[b], at[a]);
                    var tried = Score();
                    (at[a], at[b]) = (at[b], at[a]);
                    if (tried < (best?.Score ?? score))
                    {
                        best = (a, b, tried);
                    }
                }
            }

            if (best is not { } chosen)
            {
                break;
            }

            var (one, other) = (mines[at[chosen.A]], mines[at[chosen.B]]);
            swaps.Add(Texts.Line("gen.repair.mines", ("mine", one.Definition.Name), ("at", mines[chosen.A].VisitPosition),
                ("other", other.Definition.Name), ("other-at", mines[chosen.B].VisitPosition)));
            (at[chosen.A], at[chosen.B]) = (at[chosen.B], at[chosen.A]);
            score = chosen.Score;
        }

        var changed = 0;
        for (var place = 0; place < mines.Count; place++)
        {
            if (at[place] == place)
            {
                continue;
            }

            var (here, moved) = (mines[place], mines[at[place]]);
            map.Exchange(here, new Mine(here.Id, moved.Definition, here.Position, moved.Owner, moved.Guard));
            changed++;
            MinePilesOf(map, here, moved);
        }

        foreach (var line in swaps)
        {
            map.Repaired(line);
        }

        return changed;
    }

    /// <summary>
    /// Makes the monster guards on each of the team's least-guarded ways stronger (a way too weak) or weaker (too strong); the number of guards
    /// changed. A guard already changed this round (<paramref name="touched"/>) is left as it is.
    /// </summary>
    private static int GuardWay(MapTemplate template, GeneratedMap map, MapFairness.Survey survey, FairnessGap gap, HashSet<MapObjectId> touched)
    {
        var creatures = map.Content.Creatures;
        var byId = map.Objects.ToDictionary(o => o.Id.Value);
        var need = Need(gap);
        var changed = 0;
        foreach (var member in Members(survey, gap))
        {
            var rivals = MapFairness.Rivals(template, survey.Starts, member);
            var way = new List<int>();
            if (rivals.Count == 0 || survey.Walk.LeastGuard(survey.Starts[member].Town.VisitPosition, rivals, way) == 0)
            {
                continue;
            }

            var guards = way.Select(id => byId.GetValueOrDefault(id)).OfType<MonsterGuard>()
                .Where(g => g.Count is not null && creatures.TryGet(g.Creature, out _) && !touched.Contains(g.Id)).ToList();
            var power = guards.Sum(g => Domain.Analysis.MapAnalysis.GuardPower(g, creatures));
            if (power <= 0)
            {
                continue;
            }

            var share = Math.Min(need / power, GuardChangePercent / 100.0);
            foreach (var guard in guards)
            {
                var (low, high) = GuardPicker.CountsFor(creatures.Get(guard.Creature).Tier);
                var count = guard.Count!.Value;
                var now = Math.Clamp((int)Math.Round(count * (gap.Low ? 1 + share : 1 - share)), Math.Min(low, count), Math.Max(high, count));
                if (now == count)
                {
                    continue;
                }

                map.Exchange(guard, new MonsterGuard(guard.Id, guard.Definition, guard.Position, guard.Creature, now, guard.Disposition, guard.NeverFlees, guard.Mode, guard.RandomTier));
                touched.Add(guard.Id);
                map.Repaired(Texts.Line("gen.repair.guards", ("start", gap.Team), ("creature", creatures.Get(guard.Creature).Name),
                    ("at", guard.Position), ("before", count), ("now", now)));
                changed++;
            }
        }

        return changed;
    }
}
