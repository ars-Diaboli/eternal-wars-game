using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Break up runs of identical natural scenery without drawing another footprint (ADR-795).
/// One instance per fill. The original draw still controls spacing, affinity and mirrored fits.
/// </summary>
public sealed class SceneryVariation
{
    private const int Radius = 3;
    private readonly AdventureMap _map;
    private readonly GameRandom _random;
    private readonly Dictionary<string, MapObjectDefinition[]> _choices = new(StringComparer.Ordinal);
    private readonly Dictionary<MapPosition, MapObjectDefinition> _seen = [];
    private readonly HashSet<string> _near = new(StringComparer.Ordinal);
    private readonly List<MapObjectDefinition> _fitting = [];

    public SceneryVariation(AdventureMap map, IEnumerable<MapObjectDefinition> scenery, ulong seed)
    {
        _map = map;
        _random = new SeedStreams(seed).For("scenery-variety");
        var pools = scenery.Where(d => MapLayers.Of(d.Kind) == MapLayer.Scenery && !d.Footprint.HasVisit
                && d.Footprint.OccupiedCells.Count == d.Footprint.Width * d.Footprint.Height && !SceneryVariants.IsNamed(d.Id))
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .GroupBy(d => (Family: Family(d), d.Footprint.Width, d.Footprint.Height));
        foreach (var pool in pools)
        {
            if (pool.Key.Family is null) continue;
            var choices = pool.ToArray();
            foreach (var definition in choices) _choices.Add(definition.Id, choices);
        }
    }

    // Only natural accents join the secondary choice. Keep landmarks, settlements, water and
    // named scenes out, including pieces which drive Landscape.Record or have per-zone caps.
    private static string? Family(MapObjectDefinition piece)
    {
        var id = piece.Id;
        if (id.Contains(".authored-", StringComparison.Ordinal)
            && !id.Contains(".authored-woodlot-", StringComparison.Ordinal)
            && !id.Contains(".authored-winter-", StringComparison.Ordinal)
            && !id.Contains(".authored-cinder-", StringComparison.Ordinal)
            && !id.Contains(".authored-delve-", StringComparison.Ordinal)
            && !id.Contains(".authored-tidal-", StringComparison.Ordinal)
            && !id.Contains(".authored-regional-", StringComparison.Ordinal))
        {
            return null;
        }

        return SceneryPlacer.KindOf(piece) switch
        {
            "tree" or "treeline" or "bush" => "woods",
            "thicket" when id is "scenery.thicket.fungal-bloom" or "scenery.thicket.puffball-bank"
                or "scenery.thicket.scarlet-caps" or "scenery.thicket.authored-woodlot-morels"
                or "scenery.thicket.authored-delve-shelves" => "fungi",
            "thicket" => "woods",
            "mushrooms" => "fungi",
            "rock" or "tor" or "outcrop" => "stone",
            "dead-tree" or "deadwood" or "blight" => "deadwood",
            "scrub" or "cactus" => "desert",
            "marsh" or "backwater" => SceneryPlacer.KindOf(piece),
            _ => null,
        };
    }

    /// <summary>Remember a fixed placement without changing it.</summary>
    public void Keep(MapObjectDefinition definition, MapPosition at)
    {
        if (_choices.ContainsKey(definition.Id)) _seen[at] = definition;
    }

    /// <summary>Choose and remember the visible piece for one unturned, automatically filled origin.</summary>
    public MapObjectDefinition Choose(MapObjectDefinition original, MapPosition at)
    {
        if (!_choices.TryGetValue(original.Id, out var choices)) return original;
        _near.Clear();
        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                if (_seen.TryGetValue(at.Offset(x, y), out var neighbour)) _near.Add(neighbour.Id);
            }
        }

        var choice = _near.Contains(original.Id) ? Alternative(original, at, choices) : original;
        _seen[at] = choice;
        return choice;
    }

    private MapObjectDefinition Alternative(MapObjectDefinition original, MapPosition at, MapObjectDefinition[] choices)
    {
        _fitting.Clear();
        var accentNearby = _near.Any(id => id.Contains(".authored-", StringComparison.Ordinal));
        var low = SceneryPlacer.KindOf(original) is "bush" or "thicket";
        var pine = original.Id.StartsWith("scenery.tree.pine-", StringComparison.Ordinal);
        foreach (var candidate in choices)
        {
            if (_near.Contains(candidate.Id)) continue;
            // A canopy on a low thorn barrier can hide the treasure immediately behind it.
            if (low && SceneryPlacer.KindOf(candidate) is "tree" or "treeline") continue;
            if (pine && candidate.Id.StartsWith("scenery.tree.pine-", StringComparison.Ordinal)) continue;
            if (accentNearby && candidate.Id.Contains(".authored-", StringComparison.Ordinal)) continue;
            if (Fits(candidate, at)) _fitting.Add(candidate);
        }

        return _fitting.Count == 0 ? original : _fitting[_random.Next(_fitting.Count)];
    }

    private bool Fits(MapObjectDefinition candidate, MapPosition at)
    {
        foreach (var cell in candidate.Footprint.OccupiedCells)
        {
            if (!Suits(candidate, at.Offset(cell.Dx, cell.Dy))) return false;
        }

        return true;
    }

    // The first listed ground is the regional piece's home. Its other grounds are for map authors.
    private bool Suits(MapObjectDefinition candidate, MapPosition cell)
    {
        var ground = _map.GetTerrain(cell);
        return candidate.Terrains.Contains(ground)
            && (candidate.Terrains[0] == ground || !candidate.Id.Contains(".authored-regional-", StringComparison.Ordinal));
    }

    // Fit the logical piece first, including its original orientation and any terrain substitution.
    // Carry the source's variation across only when every transformed cell supports it.
    internal MapObjectDefinition Image(Scenery source, MapObjectDefinition fitted, MapPosition at, List<MapPosition> cells)
    {
        if (source.Definition == fitted && _choices.ContainsKey(fitted.Id) && _seen.TryGetValue(source.Position, out var choice)
            && cells.All(p => Suits(choice, p)))
        {
            fitted = choice;
        }

        Keep(fitted, at);
        return fitted;
    }
}
