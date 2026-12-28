using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One remembered doorway, including the actual facing of a turned or mirrored model.</summary>
public readonly record struct Doorway(Vector2 Point, Vector2 Facing, int Level, float Radius, bool Wheels)
{
    public bool Town { get; init; }
    public bool Worn { get; init; }
    public bool Passage { get; init; }
    public MapPosition Tile => Cell(Point, Level);

    internal static MapPosition Cell(Vector2 at, int level) => new((int)MathF.Floor(at.X + .5f), (int)MathF.Floor(at.Y + .5f), level);

    public static Doorway Hamlet(Vector2 point, Vector2 facing, int level) => new(point, facing, level, .19f, false);

    /// <summary>Start at the interaction cell even if the opening is off centre or blocked.</summary>
    public static Doorway? Site(KnownObject known, Vector2 facing)
    {
        ArgumentNullException.ThrowIfNull(known);
        var fp = known.Footprint;
        var treatment = SiteGrounding.For(known.Definition);
        var small = fp.Width == 1 && fp.Height == 1;
        if (!fp.HasVisit || treatment == SiteGround.Loose || (small && treatment != SiteGround.Foundation))
        {
            return null;
        }

        var town = known.Definition.Town.HasValue;
        var haul = known.Definition.IsMineSite;
        var at = known.VisitPosition;
        var width = treatment != SiteGround.Foundation ? .23f : town ? .54f : haul ? .41f : small ? .20f : .32f;
        return new Doorway(new Vector2(at.X, at.Y), facing, at.Level, width, town || haul)
        {
            Town = town,
            Worn = treatment == SiteGround.Foundation,
            Passage = known.Definition.CanRotate,
        };
    }
}

/// <summary>Local visual links between known doors and the visible road network. No live object or pathfinding queries.</summary>
public sealed class EntrancePaths(AdventureMap map, Doorway door, Func<MapPosition, bool> explored,
    Func<MapPosition, bool> free, Func<MapPosition, Doorway?> neighbour)
{
    // Allow a tile for the flared verge and another for the last bend beyond a five-tile approach.
    public const int Reach = 7;

    /// <summary>Where traffic has no known destination it fades just beyond the sill.
    /// Both sides of a through gate follow the rotated lane.</summary>
    public IReadOnlyList<EntrancePath> Approaches()
    {
        if (!door.Worn) return Trace();
        var front = Approach();
        if (!door.Passage) return front;

        var reverse = new EntrancePaths(map, door with { Facing = -door.Facing }, explored, free, neighbour);
        return [.. front, .. reverse.Approach()];
    }

    private IReadOnlyList<EntrancePath> Approach()
    {
        var paths = Trace();
        if (paths.Count > 0) return paths;
        if (!Dry(door.Tile) || !free(door.Tile)) return [];

        var distance = door.Wheels ? 1.12f : .88f;
        var end = door.Point + (door.Facing * distance);
        var scuff = new EntrancePath(door.Point, (door.Point + end) * .5f, end, door.Radius, .14f, door.Wheels)
        {
            Fades = true,
        };
        return Clear(scuff, null) ? [scuff] : [];
    }

    public IReadOnlyList<EntrancePath> Trace()
    {
        var start = door.Tile;
        if (!Dry(start) || !free(start))
        {
            return [];
        }

        var range = door.Town ? 5 : 4;
        var best = float.MaxValue;
        EntrancePath? path = null;
        MapPosition road = default;
        for (var y = -range; y <= range; y++)
        {
            for (var x = -range; x <= range; x++)
            {
                var tile = start.Offset(x, y);
                if (!Road(tile.X, tile.Y) || !Dry(tile) || !free(tile))
                {
                    continue;
                }

                var end = Centre(tile);
                var delta = end - door.Point;
                var length = delta.Length();
                var ahead = Vector2.Dot(delta, door.Facing);
                if (length > range + .35f || (tile != start && ahead < (door.Passage ? .5f : -.25f)) || length >= best)
                {
                    continue;
                }

                // Leave the doorway along its normal. On steep ground or beside an obstruction try both flanks.
                var mid = (door.Point + end) * .5f;
                var control = Vector2.Lerp(mid, door.Point + (door.Facing * Math.Min(1.38f, length * .63f)), .68f);
                var side = new Vector2(-door.Facing.Y, door.Facing.X);
                if (door.Worn && !door.Passage && length > 1f)
                {
                    // Foot traffic wanders a little, but still bends back to the real road centre.
                    control += side * ((SceneryDressing.Sample(start, 35) - .5f) * .46f);
                }
                for (var bend = 0; bend < 3; bend++)
                {
                    var elbow = control + (side * (bend == 0 ? 0f : bend == 1 ? 1.57f : -1.57f));
                    var score = length + ((length - ahead) * .5f) + (bend == 0 ? 0f : .87f);
                    if (score >= best)
                    {
                        break;
                    }

                    var width = door.Town ? .37f : door.Worn ? door.Radius * .82f : door.Radius + .025f;
                    var candidate = new EntrancePath(door.Point, elbow, end, door.Radius, width, door.Wheels);
                    if (Clear(candidate, null))
                    {
                        (path, best, road) = (candidate, score, tile);
                        break;
                    }
                }
            }
        }

        if (path is not { } link)
        {
            return AcrossYard();
        }

        if (!door.Town)
        {
            return [link];
        }

        return Flare(link, road);
    }

    private IReadOnlyList<EntrancePath> Flare(EntrancePath link, MapPosition road)
    {
        // Continue a little way along each connected arm. The verge tapers back to its normal width.
        var result = new List<EntrancePath> { link };
        var mask = PathLinks.Of(Road, road.X, road.Y);
        for (var i = 0; i < PathLinks.Directions.Count; i++)
        {
            var (dx, dy) = PathLinks.Directions[i];
            var next = road.Offset(dx, dy);
            if ((mask & (1 << i)) == 0 || !Dry(next) || !free(next))
            {
                continue;
            }

            var end = Centre(next);
            var flare = new EntrancePath(link.End, (link.End + end) * .5f, end, .46f, .29f, false);
            if (Clear(flare, null))
            {
                result.Add(flare);
            }
        }

        return result;
    }

    private bool Dry(MapPosition tile) => map.Contains(tile) && explored(tile) && map.GetRiver(tile) == RiverType.None
        && map.GetTerrain(tile) is not (TerrainType.Rock or TerrainType.Water or TerrainType.ShallowWater);

    private bool Road(int x, int y)
    {
        var tile = new MapPosition(x, y, door.Level);
        return map.Contains(tile) && explored(tile) && map.GetRoad(tile) != RoadType.None;
    }

    // A rounded corner misses the tile centre by one sixth of the two links (the B-spline at t = 0).
    private Vector2 Centre(MapPosition tile)
    {
        var point = new Vector2(tile.X, tile.Y);
        var links = PathLinks.Of(Road, tile.X, tile.Y);
        if (BitOperations.PopCount((uint)links) == 2 && !PathLinks.IsStraight(links))
        {
            while (links != 0)
            {
                var i = BitOperations.TrailingZeroCount((uint)links);
                var (dx, dy) = PathLinks.Directions[i];
                point += new Vector2(dx, dy) / 6f;
                links &= links - 1;
            }
        }

        return PathCurves.BendRoad(point);
    }

    private bool Clear(EntrancePath line, MapPosition? other)
    {
        var previous = Doorway.Cell(line.Start, door.Level);
        var height = map.GroundHeightAt(previous);
        for (var i = 0; i <= 24; i++)
        {
            var p = Doorway.Cell(line.At(i / 24f), door.Level);
            if (p == previous && i > 0)
            {
                continue;
            }

            if (!Open(p) || (i > 0 && p.X != previous.X && p.Y != previous.Y &&
                (!Open(previous with { X = p.X }) || !Open(previous with { Y = p.Y }))))
            {
                return false;
            }

            var next = map.GroundHeightAt(p);
            if (Math.Abs(next - height) > .72f)
            {
                return false;
            }

            (previous, height) = (p, next);
        }

        return true;

        bool Open(MapPosition tile) => Dry(tile) && (tile == other || free(tile));
    }

    // Short shared walks between neighbouring frontages when no road reaches this group.
    private IReadOnlyList<EntrancePath> AcrossYard()
    {
        var start = door.Tile;
        var distance = 4.25f;
        EntrancePath? walk = null;
        for (var y = -4; y <= 4; y++)
        {
            for (var x = -4; x <= 4; x++)
            {
                var tile = start.Offset(x, y);
                if (tile == start || !Dry(tile) || neighbour(tile) is not { } other || other.Tile != tile)
                {
                    continue;
                }

                var delta = other.Point - door.Point;
                var gap = delta.Length();
                // Neighbouring buildings may each turn up to 15 degrees along a common street.
                if (gap >= distance || gap < 1.1f || Vector2.Dot(delta, door.Facing) < (door.Passage ? .5f : -.33f * gap) || Vector2.Dot(delta, other.Facing) > .33f * gap)
                {
                    continue;
                }

                var outwards = Math.Min(1.62f, gap * .5f);
                var candidate = new EntrancePath(door.Point, door.Point + (door.Facing * outwards), other.Point, .22f, .22f, false)
                {
                    Arrival = other.Point + (other.Facing * outwards),
                };
                if (Clear(candidate, tile))
                {
                    (walk, distance) = (candidate, gap);
                }
            }
        }

        return walk is { } trail ? [trail] : [];
    }
}
