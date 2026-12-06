namespace EternalWars.Core.Domain.Map;

/// <summary>
/// The relief's limits (ADR-075, ADR-182 h, ADR-478, ADR-483), in eighths of a cell width. A corner's range follows the tiles that share it: dry
/// walkable ground 0–4 cell widths, water (deep or shallow) below 0, impassable rock above 4. Where water meets dry ground the corner is the
/// shoreline: at the water's surface (<see cref="SeaLevel"/>) a beach, above it the lip of a cliff coast (up to 4 cells, as the ground). Where
/// water meets only rock the corner is 0, the rock's cliff rising inside it. Where rock meets dry ground the corner is the cliff's foot and
/// belongs to the ground (0–4): the cliff rises inside the rock. Nothing more is enforced.
/// </summary>
public static class ReliefLimits
{
    /// <summary>Heights are stored in steps of 1/8 cell width.</summary>
    public const int StepsPerCell = 8;

    /// <summary>The top of walkable ground: 4 cell widths.</summary>
    public const int WalkableMax = 4 * StepsPerCell;

    /// <summary>The lowest stored height: −2 cell widths.</summary>
    public const int StoredMin = -2 * StepsPerCell;

    /// <summary>The highest stored height: just under 8 cell widths.</summary>
    public const int StoredMax = (8 * StepsPerCell) - 1;

    /// <summary>The water's surface on every level, in eighths: the shoreline's height (ADR-478).</summary>
    public const int SeaLevel = 0;

    /// <summary>How deep the shaper takes deep water's bed, in eighths: 1.5 cells (ADR-478).</summary>
    public const int DeepestBed = -12;

    /// <summary>The range a corner of <paramref name="map"/> may take, from the tiles around it.</summary>
    public static (int Min, int Max) RangeAt(AdventureMap map, int level, int cx, int cy)
    {
        var around = GroundKinds.Around(map, level, cx, cy);
        return around switch
        {
            _ when around.HasWater && around.HasDry => (SeaLevel, WalkableMax),
            _ when around.HasWater && around.HasRock => (SeaLevel, SeaLevel),
            _ when around.HasWater => (StoredMin, SeaLevel - 1),
            _ when around.HasDry => (0, WalkableMax),
            _ => (WalkableMax + 1, StoredMax),
        };
    }

    /// <summary>Clamps <paramref name="eighths"/> to the range of corner (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
    public static int Clamp(AdventureMap map, int level, int cx, int cy, int eighths)
    {
        var (min, max) = RangeAt(map, level, cx, cy);
        return Math.Clamp(eighths, min, max);
    }
}

/// <summary>
/// The kinds of ground among the (up to four) tiles around a tile corner (ADR-478): dry walkable ground, shallow or deep water, impassable rock.
/// </summary>
public readonly record struct GroundKinds(bool HasDry, bool HasShallow, bool HasDeep, bool HasRock)
{
    /// <summary>Shallow or deep water.</summary>
    public bool HasWater => HasShallow || HasDeep;

    /// <summary>Only dry walkable ground: no water or rock.</summary>
    public bool IsDry => HasDry && !HasWater && !HasRock;

    /// <summary>Only rock.</summary>
    public bool IsRock => HasRock && !HasDry && !HasWater;

    /// <summary>Only water, shallow or deep.</summary>
    public bool IsWater => HasWater && !HasDry && !HasRock;

    /// <summary>The kinds of ground among the tiles around corner (<paramref name="cx"/>, <paramref name="cy"/>) inside the map.</summary>
    public static GroundKinds Around(AdventureMap map, int level, int cx, int cy)
    {
        bool dry = false, shallow = false, deep = false, rock = false;
        for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, map.Height - 1); y++)
        {
            for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, map.Width - 1); x++)
            {
                switch (map.GetTerrain(new(x, y, level)))
                {
                    case TerrainType.Water:
                        deep = true;
                        break;
                    case TerrainType.ShallowWater:
                        shallow = true;
                        break;
                    case TerrainType.Rock:
                        rock = true;
                        break;
                    default:
                        dry = true;
                        break;
                }
            }
        }

        return new GroundKinds(dry, shallow, deep, rock);
    }
}
