using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Visibility;

public enum MinimapMarker
{
    None,
    Object,
    Hero,
}

/// <summary>One tile's known ground and occupancy. Undiscovered tiles have no data. Height is in tile widths.</summary>
public readonly record struct MinimapCell(
    bool Explored, TerrainType Terrain, MinimapMarker Marker, PlayerId? Owner,
    bool Remembered = false, bool Forest = false, RoadType Road = RoadType.None, RiverType River = RiverType.None, float Height = 0);

/// <summary>Strategic symbols drawn over the minimap's terrain.</summary>
public enum MinimapPictogramKind
{
    Town,
    Hero,
    Mine,
    Guard,
    Portal,
    Underground,
}

/// <summary>A symbol centred on its footprint. A remembered site carries only its last known details.</summary>
public readonly record struct MinimapPictogram(
    double X, double Y, MinimapPictogramKind Kind, PlayerId? Owner,
    HeroId? Hero = null, ResourceType? Resource = null, bool Remembered = false, bool Guarded = false);

public static class Minimap
{
    private static readonly Dictionary<MapObjectKind, MinimapPictogramKind> Symbols = new()
    {
        [MapObjectKind.Town] = MinimapPictogramKind.Town,
        [MapObjectKind.Mine] = MinimapPictogramKind.Mine,
        [MapObjectKind.Monster] = MinimapPictogramKind.Guard,
        [MapObjectKind.Garrison] = MinimapPictogramKind.Guard,
        [MapObjectKind.TwoWayGate] = MinimapPictogramKind.Portal,
        [MapObjectKind.OneWayGateEntrance] = MinimapPictogramKind.Portal,
        [MapObjectKind.OneWayGateExit] = MinimapPictogramKind.Portal,
        [MapObjectKind.TownGate] = MinimapPictogramKind.Portal,
    };

    /// <summary>
    /// Builds a row-major (<c>y * width + x</c>) snapshot of one level as seen by <paramref name="viewer"/>
    /// (null = omniscient, e.g. the editor). Objects come from the viewer's <see cref="ObjectMemory"/>,
    /// so under refog they show their last known state.
    /// </summary>
    public static MinimapCell[] Build(GameState state, PlayerId? viewer, int level)
    {
        var map = state.Map;
        var cells = new MinimapCell[map.Width * map.Height];
        foreach (var position in map.Positions(level))
        {
            cells[(position.Y * map.Width) + position.X] = Ground(state, viewer, position);
        }

        var objects = viewer is { } who ? state.Memory.Of(who) : state.Objects.Select(KnownObject.Of);
        foreach (var known in objects)
        {
            foreach (var position in known.Cells().Where(p => p.Level == level))
            {
                var index = (position.Y * map.Width) + position.X;
                cells[index] = Mark(cells[index], known);
            }
        }

        foreach (var hero in state.Heroes.Where(h => h.Position.Level == level))
        {
            var index = (hero.Position.Y * map.Width) + hero.Position.X;
            if (viewer is not { } player || state.CanSee(player, hero))
            {
                cells[index] = cells[index] with { Marker = MinimapMarker.Hero, Owner = hero.Owner };
            }
        }

        return cells;
    }

    /// <summary>
    /// Strategic sites in stable id order, then visible heroes. A player sees sites only through their memory, the editor sees all.
    /// </summary>
    public static IReadOnlyList<MinimapPictogram> Pictograms(GameState state, PlayerId? viewer, int level)
    {
        ArgumentNullException.ThrowIfNull(state);
        var objects = viewer is { } who ? state.Memory.Of(who) : state.Objects.Select(KnownObject.Of);
        var sites = new SortedDictionary<int, MinimapPictogram>();
        foreach (var known in objects)
        {
            if (known.Position.Level == level && Site(state, viewer, known) is { } symbol)
            {
                sites.Add(known.Id.Value, symbol);
            }
        }

        var pictograms = new List<MinimapPictogram>(sites.Values);
        foreach (var hero in state.Heroes.Where(h => h.Position.Level == level && (viewer is not { } player || state.CanSee(player, h))))
        {
            pictograms.Add(Flag(hero));
        }

        return pictograms;
    }

    internal static MinimapCell Ground(GameState state, PlayerId? viewer, MapPosition position)
    {
        if (viewer is { } player && !state.Fog.IsExplored(player, position))
        {
            return default;
        }

        var map = state.Map;
        var terrain = map.GetTerrain(position);
        return new MinimapCell(true, terrain, MinimapMarker.None, null,
            viewer is { } who && !state.Fog.IsInSight(who, position), terrain == TerrainType.ForestFloor,
            map.GetRoad(position), map.GetRiver(position), map.GroundHeightAt(position));
    }

    internal static MinimapCell Mark(MinimapCell cell, KnownObject known)
    {
        if (!cell.Explored)
        {
            return default;
        }

        var trees = !known.Definition.Footprint.HasVisit && SceneryTable.KindSpan(known.Definition) is "tree" or "forest";
        return cell with { Marker = MinimapMarker.Object, Owner = known.Owner, Forest = cell.Terrain == TerrainType.ForestFloor || trees };
    }

    internal static MinimapPictogram Flag(Hero hero) =>
        new(hero.Position.X, hero.Position.Y, MinimapPictogramKind.Hero, hero.Owner, Hero: hero.Id);

    internal static MinimapPictogram? Site(GameState state, PlayerId? viewer, KnownObject known)
    {
        if (!Symbols.TryGetValue(known.Definition.Kind, out var kind))
        {
            return null;
        }

        if (known.Definition.Id == BuiltInMapObjects.SubterraneanGate)
        {
            kind = MinimapPictogramKind.Underground;
        }

        // As in ObjectMemory, seeing any occupied cell refreshes the entire site, including its flag.
        var cells = known.Footprint.OccupiedCells;
        var visible = viewer is null;
        int x = 0, y = 0;
        foreach (var (dx, dy, _) in cells)
        {
            var tile = known.Position.Offset(dx, dy);
            x += tile.X;
            y += tile.Y;
            visible = visible || (viewer is { } player && state.Fog.IsInSight(player, tile));
        }

        return new MinimapPictogram((double)x / cells.Count, (double)y / cells.Count, kind, known.Owner,
            Resource: known.Definition.Resource, Remembered: !visible, Guarded: known.Look.MineGuarded);
    }
}
