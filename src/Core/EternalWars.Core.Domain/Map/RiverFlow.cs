using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>One drainage direction per continuous river, independent of drawing order and local bumps (ADR-646).</summary>
public sealed class RiverFlow
{
    private readonly HashSet<PathCurves.Piece> _reversed = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<MapPosition, Vector2> _headings = [];

    private RiverFlow() { }

    public bool Reversed(PathCurves.Piece piece) => _reversed.Contains(piece);

    /// <summary>Direction through the centre of a junction or end pool, towards the outlet.</summary>
    public Vector2 Heading(MapPosition tile) => _headings.GetValueOrDefault(tile);

    public static RiverFlow Trace(AdventureMap map, int level, PathCurves.Layout layout)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(layout);
        var pieces = layout.Pieces;
        var branches = new Dictionary<MapPosition, List<Branch>>();
        // A chain runs all the way from one node to the next, through bends, tile kinds and chunk edges.
        for (var start = 0; start < pieces.Count;)
        {
            var end = start + 2;
            while (end < pieces.Count && pieces[end].StartLength > 0)
            {
                end += 2;
            }

            var a = new MapPosition(pieces[start].X, pieces[start].Y, level);
            var b = new MapPosition(pieces[end - 1].X, pieces[end - 1].Y, level);
            if (a != b) // A closed circuit has no downhill end. Keep its continuous spline order.
            {
                Attach(a, new(b, start, end, true));
                Attach(b, new(a, start, end, false));
            }

            start = end;
        }

        // Visit each network from its best outlet inland. Each tributary drains into a node
        // already closer to the outlet. Discovery order also breaks ties on braided channels.
        var flow = new RiverFlow();
        var reached = new HashSet<MapPosition>();
        var pending = new Queue<MapPosition>();
        foreach (var root in branches.Keys.OrderBy(p => Rank(map, p)))
        {
            pending.Enqueue(root);
            while (pending.TryDequeue(out var downstream))
            {
                if (!reached.Add(downstream))
                {
                    continue;
                }

                foreach (var branch in branches[downstream])
                {
                    if (!reached.Contains(branch.Other))
                    {
                        flow.Direct(pieces, downstream, branch);
                        pending.Enqueue(branch.Other);
                    }
                }
            }
        }

        return flow;

        void Attach(MapPosition tile, Branch branch)
        {
            if (!branches.TryGetValue(tile, out var links))
            {
                branches[tile] = links = [];
            }

            links.Add(branch);
        }
    }

    private static (int Outlet, float Height, int Mountains, int Edge, int Y, int X) Rank(AdventureMap map, MapPosition tile)
    {
        if (!BitOperations.IsPow2((uint)PathLinks.Rivers(map, tile)))
        {
            return (3, map.GroundHeightAt(tile), 0, 0, -tile.Y, -tile.X);
        }

        var water = map.GetTerrain(tile) is TerrainType.Water or TerrainType.ShallowWater;
        var outlet = water || RiverReach.Outlet(map, tile, false) != null ? 0 : 2;
        var mountains = Upland(map.GetTerrain(tile));
        var edge = 1;
        foreach (var (dx, dy) in PathLinks.Directions)
        {
            var next = tile.Offset(dx, dy);
            if (map.Contains(next))
            {
                var terrain = map.GetTerrain(next);
                mountains += Upland(terrain);
                // A river running sideways into a shore still drains there, even
                // if the shore is too tight for the open mouth and waterfall mesh.
                if (outlet == 2 && (dx == 0 || dy == 0) && terrain is TerrainType.Water or TerrainType.ShallowWater)
                {
                    outlet = 1;
                }
            }
            else
            {
                edge = 0;
            }
        }

        return (outlet, map.GroundHeightAt(tile), mountains, edge, -tile.Y, -tile.X);

        static int Upland(TerrainType terrain) => terrain switch
        {
            TerrainType.Rock => 3,
            TerrainType.Highlands => 1,
            _ => 0,
        };
    }

    private void Direct(IReadOnlyList<PathCurves.Piece> pieces, MapPosition downstream, Branch branch)
    {
        var first = pieces[branch.Start].Tangents[0];
        var last = pieces[branch.End - 1].Tangents[^1];
        if (branch.Reverse)
        {
            for (var i = branch.Start; i < branch.End; i++)
            {
                _reversed.Add(pieces[i]);
            }
        }

        _headings.TryAdd(branch.Other, branch.Reverse ? -last : first);
        _headings.TryAdd(downstream, branch.Reverse ? -first : last);
    }

    private readonly record struct Branch(MapPosition Other, int Start, int End, bool Reverse);
}
