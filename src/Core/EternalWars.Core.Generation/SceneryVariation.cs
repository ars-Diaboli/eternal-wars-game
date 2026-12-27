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
    // Keep the family choice separate from its final appearance. A new small detail must
    // not affect the regional landmark spacing or advance the family random stream.
    private readonly record struct Placement(MapObjectDefinition Choice, MapObjectDefinition Visible);
    private readonly Dictionary<MapPosition, Placement> _seen = [];
    private readonly GameRandom _detail;
    private readonly Dictionary<string, MapObjectDefinition[]> _details = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _near = new(StringComparer.Ordinal);
    private readonly List<MapObjectDefinition> _fitting = [];

    public SceneryVariation(AdventureMap map, IEnumerable<MapObjectDefinition> scenery, ulong seed)
    {
        _map = map;
        _random = new SeedStreams(seed).For("scenery-variety");
        _detail = new SeedStreams(seed).For("scenery-detail");
        var pieces = scenery.Where(d => MapLayers.Of(d.Kind) == MapLayer.Scenery && !d.Footprint.HasVisit && !SceneryVariants.IsNamed(d.Id))
            .OrderBy(d => d.Id, StringComparer.Ordinal).ToArray();
        var pools = pieces.Where(d => d.Footprint.OccupiedCells.Count == d.Footprint.Width * d.Footprint.Height)
            .GroupBy(d => (Family: Family(d), d.Footprint.Width, d.Footprint.Height));
        foreach (var pool in pools)
        {
            if (pool.Key.Family is null) continue;
            var choices = pool.ToArray();
            foreach (var definition in choices) _choices.Add(definition.Id, choices);
        }

        var details = pieces.Where(d => d.Id.Contains(".authored-wild-", StringComparison.Ordinal)).ToArray();
        foreach (var piece in pieces)
        {
            if (DetailSet(piece.Id) is not { } set) continue;
            var matches = details.Where(d => d.Id.StartsWith(set, StringComparison.Ordinal)
                && d.Footprint.OccupiedCells.SequenceEqual(piece.Footprint.OccupiedCells)).ToArray();
            if (matches.Length > 0) _details.Add(piece.Id, matches);
        }
    }

    // Only the listed natural blockers can trade places with these details. In particular
    // a low hedge never becomes a conifer, and the two open corners of a fault stay open.
    private static string? DetailSet(string id) => id switch
    {
        "scenery.outcrop.milky-quartz" or "scenery.rock.small" => "scenery.outcrop.authored-wild-ice-",
        "scenery.thicket.charred-fork" => "scenery.thicket.authored-wild-lava-",
        "scenery.mushrooms.small" or "scenery.thicket.fungal-bloom" or "scenery.thicket.puffball-bank"
            or "scenery.thicket.scarlet-caps" => "scenery.thicket.authored-wild-fungi-",
        "scenery.fissure.long" or "scenery.fissure.down" => "scenery.fissure.authored-wild-rift-",
        "scenery.mound.small" => "scenery.mound.authored-wild-mound-",
        "scenery.tree.pine-1" or "scenery.tree.pine-2" or "scenery.tree.pine-3" or "scenery.tree.pine-4" => "scenery.treeline.authored-wild-pine-",
        "scenery.thicket.bramble-wall" or "scenery.bush.small" => "scenery.thicket.authored-wild-under-",
        "scenery.blight.coiled-bracken" or "scenery.blight.crook-locust" or "scenery.blight.rust-sumac" => "scenery.blight.authored-wild-curse-",
        _ => null,
    };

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
        if (_choices.ContainsKey(definition.Id) || _details.ContainsKey(definition.Id)
            || definition.Id.Contains(".authored-wild-", StringComparison.Ordinal)) _seen[at] = new(definition, definition);
    }

    /// <summary>Choose and remember the visible piece for one unturned, automatically filled origin.</summary>
    public MapObjectDefinition Choose(MapObjectDefinition original, MapPosition at)
    {
        if (!_choices.TryGetValue(original.Id, out var choices) && !_details.ContainsKey(original.Id)) return original;
        Neighbours(at);
        var choice = choices is not null && _near.Contains(original.Id) ? Alternative(original, at, choices) : original;
        return Detail(choice, at);
    }

    private void Neighbours(MapPosition at)
    {
        _near.Clear();
        _counts.Clear();
        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                if (!_seen.TryGetValue(at.Offset(x, y), out var neighbour)) continue;
                _near.Add(neighbour.Choice.Id);
                var look = Look(neighbour.Visible.Id);
                _counts[look] = _counts.GetValueOrDefault(look) + 1;
            }
        }
    }

    // The pine rows draw from one stand. Generic mushrooms also draw from the three named clusters.
    private static string Look(string id) => id switch
    {
        "scenery.mushrooms.small" or "scenery.thicket.fungal-bloom" or "scenery.thicket.puffball-bank" or "scenery.thicket.scarlet-caps" => "fungi",
        _ => id.StartsWith("scenery.tree.pine-", StringComparison.Ordinal) ? "pine" : id,
    };

    private MapObjectDefinition Detail(MapObjectDefinition piece, MapPosition at, List<MapPosition>? image = null)
    {
        _seen[at] = new(piece, piece);
        if (!_details.TryGetValue(piece.Id, out var choices) || !_counts.TryGetValue(Look(piece.Id), out var repetitions)) return piece;
        var least = repetitions - 1;
        _fitting.Clear();
        foreach (var candidate in choices)
        {
            var count = _counts.GetValueOrDefault(candidate.Id);
            if (count > least) continue;
            if (image is null ? !Fits(candidate, at) : !SuitsAll(candidate, image)) continue;
            if (count < least)
            {
                _fitting.Clear();
                least = count;
            }

            _fitting.Add(candidate);
        }

        if (_fitting.Count == 0) return piece;
        var detail = _fitting[_detail.Next(_fitting.Count)];
        _seen[at] = new(piece, detail);
        return detail;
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

    private bool SuitsAll(MapObjectDefinition candidate, List<MapPosition> cells)
    {
        foreach (var cell in cells)
        {
            if (!Suits(candidate, cell)) return false;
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
        if (source.Definition == fitted && (_choices.ContainsKey(fitted.Id) || _details.ContainsKey(fitted.Id))
            && _seen.TryGetValue(source.Position, out var placement) && SuitsAll(placement.Choice, cells))
        {
            var visible = placement.Visible == placement.Choice || SuitsAll(placement.Visible, cells) ? placement.Visible : placement.Choice;
            _seen[at] = new(placement.Choice, visible);
            return visible;
        }

        // A terrain substitution can turn a whole mirrored hillside into the same first
        // fitting rock or shrub. Vary that substitute on its actual (possibly rotated) cells.
        if (source.Definition != fitted && _details.ContainsKey(fitted.Id))
        {
            Neighbours(at);
            return Detail(fitted, at, cells);
        }

        Keep(fitted, at);
        return fitted;
    }
}
