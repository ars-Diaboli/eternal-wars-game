using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// Building art for one view. Only remembered gates influence the district, never live objects under fog.
/// A change of flag leaves the architecture intact. Dwellings advertise their recruits even abroad.
/// </summary>
public sealed class RegionalArchitecture(AdventureMap map, CreatureCatalog creatures)
{
    private const int Radius = 12;
    private static readonly string[] CivicStyles = BuiltInMapObjects.PlayableTowns.Select(t => t.Value).ToArray();
    private static readonly string[] FactionLodges = [.. CivicStyles, TownIds.Conflux, TownIds.DragonUtopia];
    // Only the shipped base lines have individual models. Custom recruits keep their faction's lodge.
    private static readonly Dictionary<(TownTypeId? Town, CreatureId Line), string> RecruitLodges =
        CreatureCatalog.Default.All.Where(c => !CreatureCatalog.Default.IsUpgrade(c.Id))
            .ToDictionary(c => (c.Town, c.Id), c => c.Id.Value.Replace('.', '_'));
    private static readonly string[] LodgeStyles = [.. FactionLodges, .. RecruitLodges.Values];
    private readonly Dictionary<MapObjectId, (MapPosition Gate, string Style)> _towns = [];
    private readonly Dictionary<MapObjectId, (KnownObject Site, string? Style)> _shown = [];

    /// <summary>Suffixes with authored models. No custom content id is used directly as a file name.</summary>
    public static IReadOnlyList<string> Styles(string id) =>
        id == BuiltInMapObjects.Dwelling ? LodgeStyles : IsRegional(id) ? CivicStyles : [];

    /// <summary>Pair every authored suffix with its actual layout for model intake and interaction checks.</summary>
    public static IEnumerable<(string Style, MapObjectDefinition Site)> VariantsOf(MapObjectDefinition site)
    {
        if (site.Id == BuiltInMapObjects.Dwelling)
        {
            foreach (var style in FactionLodges) yield return (style, site);
            foreach (var (key, style) in RecruitLodges) yield return (style, BuiltInMapObjects.DwellingFor(site, key.Line));
        }
        else
        {
            foreach (var style in Styles(site.Id)) yield return (style, site);
        }
    }

    // Art-only exteriors for previews and intake checks. These are outside the playable catalog.
    public static IEnumerable<MapObjectDefinition> NeutralTownArt()
    {
        foreach (TownTypeId type in new TownTypeId[] { TownIds.Conflux, TownIds.DragonUtopia })
        {
            yield return new(BuiltInMapObjects.TownId(type), BuiltInMapObjects.TownName(type),
                MapObjectKind.Town, BuiltInMapObjects.TownFootprint) { Town = type };
        }
    }

    private static bool IsRegional(string id) =>
        id is "mine.ore" or "mine.abandoned.ore" or "mine.lumber" or "mine.abandoned.lumber";

    /// <summary>Index a new viewer's gates before comparing any retained models, independent of drawing order.</summary>
    public void Reset(IEnumerable<KnownObject> visible)
    {
        _towns.Clear();
        foreach (var town in visible.Where(k => k.Definition.Town.HasValue))
        {
            Observe(town.Id, town);
        }
    }

    /// <summary>True when a gate appeared, moved, changed style or was forgotten.</summary>
    public bool Observe(MapObjectId id, KnownObject? known)
    {
        if (known?.Definition.Town is not { } town || known.Look.IsRandom || !CivicStyles.Contains(town.Value))
        {
            return _towns.Remove(id);
        }

        var gate = (known.VisitPosition, town.Value);
        if (_towns.TryGetValue(id, out var previous) && previous == gate) return false;
        _towns[id] = gate;
        return true;
    }

    public string? Variant(KnownObject known)
    {
        var id = known.Definition.Id;
        if (id == BuiltInMapObjects.Dwelling)
        {
            if (known.Look.Creature is not { } recruit || !creatures.TryGet(recruit, out var creature) || creatures.IsUpgrade(recruit))
                return null;
            if (RecruitLodges.TryGetValue((creature.Town, recruit), out var lodge)) return lodge;
            return creature.Town is { } origin && FactionLodges.Contains(origin.Value) ? origin.Value : null;
        }

        if (!IsRegional(id)) return null;
        var door = known.VisitPosition;
        string? style = null;
        var best = (Distance: (Radius * Radius) + 1, Y: 0, X: 0, Id: 0);
        foreach (var (key, (gate, candidate)) in _towns)
        {
            if (gate.Level != door.Level) continue;
            var dx = gate.X - door.X;
            var dy = gate.Y - door.Y;
            var rank = ((dx * dx) + (dy * dy), gate.Y, gate.X, key.Value);
            if (rank.CompareTo(best) >= 0) continue;
            best = rank;
            style = candidate;
        }

        return style ?? LocalStyle(map.GetTerrain(door));
    }

    // Only regional sites can change while their own remembered state stays identical.
    public string? Record(KnownObject known)
    {
        var style = Variant(known);
        if (IsRegional(known.Definition.Id))
        {
            _shown[known.Id] = (known, style);
        }

        return style;
    }

    public void Forget(MapObjectId id) => _shown.Remove(id);

    public bool Changed(KnownObject known) => _shown.TryGetValue(known.Id, out var drawn) && drawn.Style != Variant(known);

    public IEnumerable<MapObjectId> AffectedSites() => _shown.Values.Where(s => Changed(s.Site)).Select(s => s.Site.Id);

    private static string? LocalStyle(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass or TerrainType.Highlands or TerrainType.Dirt => TownIds.Haven,
        TerrainType.ForestFloor => TownIds.Sylvan,
        TerrainType.Snow or TerrainType.Ice or TerrainType.Tundra or TerrainType.StoneCircles => TownIds.Academy,
        TerrainType.CursedLands => TownIds.Necropolis,
        TerrainType.Lava => TownIds.Inferno,
        TerrainType.Subterranean or TerrainType.CoalMine => TownIds.Dungeon,
        TerrainType.Rough or TerrainType.Wasteland or TerrainType.RockyGround or TerrainType.Sand or TerrainType.Beach => TownIds.Stronghold,
        TerrainType.Swamp or TerrainType.ShallowWater => TownIds.SwampBestiary,
        _ => null,
    };
}
