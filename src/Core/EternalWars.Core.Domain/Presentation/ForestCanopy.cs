using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The wood known to one viewer, including adjoining pieces. Only the four sharing a side affect a tree.
/// A clearing therefore keeps its own rim, even when it lies between several different obstacles.
/// </summary>
public sealed class ForestCanopy
{
    private static readonly (int X, int Y)[] Sides = [(0, -1), (1, 0), (0, 1), (-1, 0)];
    private readonly Dictionary<MapPosition, MapObjectId> _wood = [];
    private readonly HashSet<MapObjectId> _changed = [];

    public IReadOnlyCollection<MapObjectId> Changed => _changed;

    public void ClearChanges() => _changed.Clear();

    public void MarkChanged(MapObjectId id) => _changed.Add(id);

    public void Plant(MapPosition tile, MapObjectId owner)
    {
        _wood[tile] = owner;
        _changed.Add(owner);
        MarkNeighbours(tile);
    }

    public void Remove(MapPosition tile, MapObjectId owner)
    {
        if (_wood.TryGetValue(tile, out var current) && current == owner)
        {
            _wood.Remove(tile);
            MarkNeighbours(tile);
        }
    }

    public void MarkNeighbours(MapPosition tile)
    {
        foreach (var (x, y) in Sides)
        {
            if (_wood.TryGetValue(tile.Offset(x, y), out var neighbour))
            {
                _changed.Add(neighbour);
            }
        }
    }

    /// <summary>A bank can only influence growth once the viewer has explored the water.</summary>
    public static bool BesideWater(AdventureMap map, MapPosition tile, bool rivers, Func<MapPosition, bool> explored)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(explored);
        foreach (var (x, y) in Sides)
        {
            var bank = tile.Offset(x, y);
            if (map.Contains(bank) && explored(bank) && (map.GetTerrain(bank) is TerrainType.ShallowWater or TerrainType.Water ||
                rivers && map.GetRiver(bank) is RiverType.Clear or RiverType.Muddy))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A sheltered interior grows tall. Lower the most exposed tips, keeping isolated landmark trees
    /// and some mature trees on the rim. Age varies independently of the species draw.
    /// </summary>
    public (float Width, float Height) Growth(MapPosition tile, bool bank = false)
    {
        var neighbours = 0;
        foreach (var (x, y) in Sides)
        {
            if (_wood.ContainsKey(tile.Offset(x, y)))
            {
                neighbours++;
            }
        }

        var age = SceneryDressing.Sample(tile, 31);
        var height = neighbours switch
        {
            0 => 1f,
            1 => 0.62f + (0.32f * age),
            2 => 0.76f + (0.24f * age),
            3 => 0.91f + (0.16f * age),
            _ => 1.04f + (0.16f * age),
        };
        // Waterside trees have a fuller, lower crown. Keep their height below the forest interior.
        if (bank)
        {
            return (0.93f + (0.1f * age), Math.Min(1f, height * 1.08f));
        }

        // Retain a substantial crown over every blocked cell. Only sheltered trees grow wider.
        return (1f + ((height - 1f) * 0.55f), height);
    }
}
