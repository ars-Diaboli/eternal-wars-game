using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class AdventureMapView
{
    /// <summary>
    /// A chunk's surface heights on its grid of samples (<see cref="Surface"/>), kept from one rebuild to the next: worked out whole the first
    /// time, then only over the tiles whose shown ground <paramref name="moved"/> (from left, top to right, bottom), two tiles more on every
    /// side; each sample is worked out exactly as the whole grid works it out (ADR-533).
    /// </summary>
    private float[]? Heights(int cx, int cy, (int Left, int Top, int Right, int Bottom)? moved)
    {
        const int steps = Subdivisions * 2;
        const float step = MapSpace.TileSize / steps;
        var map = _map!;
        var (x0, y0) = (cx * _chunkTiles, cy * _chunkTiles);
        var (columns, rows) = ((Math.Min(_chunkTiles, map.Width - x0) * steps) + 3, (Math.Min(_chunkTiles, map.Height - y0) * steps) + 3);
        var (firstX, firstZ) = (((x0 - 0.5f) * MapSpace.TileSize) - step, ((y0 - 0.5f) * MapSpace.TileSize) - step);
        var (kept, hadCoast) = _heights[cx, cy];
        var coast = TouchesCliff(map, x0, y0);
        var topologyChanged = _triangulation!.Refresh(x0, y0, _chunkTiles);
        if (kept is null || moved is not { } tiles)
        {
            kept = new float[columns * rows];
            Sample(kept, columns, firstX, firstZ, 0, 0, columns, rows);
            _heights[cx, cy] = (kept, coast);
            return kept;
        }

        // Sample i lies at x0 - 1/2 - 1/6 + i/6 tiles: tile t's samples are 6 (t - x0) + 1 to 6 (t - x0 + 1) + 1, one more each way here.
        var (i0, j0) = (Math.Max(steps * (tiles.Left - MovedMargin - x0), 0), Math.Max(steps * (tiles.Top - MovedMargin - y0), 0));
        var (i1, j1) = (Math.Min((steps * (tiles.Right + MovedMargin - x0 + 1)) + 2, columns - 1), Math.Min((steps * (tiles.Bottom + MovedMargin - y0 + 1)) + 2, rows - 1));
        if (i0 > i1 || j0 > j1)
        {
            return kept;
        }

        var changed = Sample(kept, columns, firstX, firstZ, i0, j0, i1 - i0 + 1, j1 - j0 + 1);
        _heights[cx, cy] = (kept, coast);
        // Normals and ledges depend on these samples. A cliff also reads its own shore
        // profile, which can change (or disappear) even at identical world heights.
        return changed || coast || hadCoast || topologyChanged ? kept : null;
    }

    // Include the boundary vertices shared with the next chunk (ReliefSurface.CoastProfile).
    private bool TouchesCliff(AdventureMap map, int left, int top)
    {
        if (ShownRelief.Coast(map, _level) is not { } coast) return false;

        var right = Math.Min(map.Width - 1, left + _chunkTiles);
        var bottom = Math.Min(map.Height - 1, top + _chunkTiles);
        for (var y = Math.Max(0, top - 1); y <= bottom; y++)
        {
            for (var x = Math.Max(0, left - 1); x <= right; x++)
            {
                if (coast.Tiles[(y * map.Width) + x]) return true;
            }
        }

        return false;
    }

    // Keep the finished world heights, including the beds. Path edits expand the dirty area by
    // four tiles and toggling a path layer refreshes the whole map. Use the original grid origin
    // even for a partial update so shared vertices and their normals round identically.
    private bool Sample(float[] ys, int stride, float firstX, float firstZ, int i0, int j0, int width, int height)
    {
        const float step = MapSpace.TileSize / (Subdivisions * 2);
        var floor = MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y;
        var changed = false;
        var part = LandscapeSurface.Grid(_map!, _level, firstX / MapSpace.TileSize, firstZ / MapSpace.TileSize,
            step / MapSpace.TileSize, i0, j0, width, height);
        for (var j = j0; j < j0 + height; j++)
        {
            for (var i = i0; i < i0 + width; i++)
            {
                var at = new Vector2(firstX + (i * step), firstZ + (j * step)) / MapSpace.TileSize;
                var cut = Math.Max(_bed.Cut(at), _roadBed.Cut(at));
                var sample = floor + ((part[i - i0, j - j0] - cut) * MapSpace.TileSize);
                var index = (j * stride) + i;
                changed |= ys[index] != sample;
                ys[index] = sample;
            }
        }

        return changed;
    }

    // Rewrite only the live index range. The apron never comes through this path.
    private GroundSurface SimplifyGround(GroundSurface ground, int fanEnd, float water)
    {
        var indices = ground.Indices;
        var write = 0;
        for (var t = 0; t < fanEnd; t += 12)
        {
            var centre = indices[t + 2];
            var tile = MapSpace.ToMap(ground.Vertices[centre], _level);
            if (_triangulation!.IsPlain(tile.X, tile.Y))
            {
                var (a, b, d, c) = (indices[t], indices[t + 3], indices[t + 6], indices[t + 9]);
                switch (GroundTriangulation.Choose(Sample(a), Sample(b), Sample(c), Sample(d), Sample(centre), water))
                {
                    case GroundTriangulation.Split.TopLeftToBottomRight:
                        Triangle(a, b, d);
                        Triangle(a, d, c);
                        continue;
                    case GroundTriangulation.Split.TopRightToBottomLeft:
                        Triangle(a, b, c);
                        Triangle(b, d, c);
                        continue;
                }
            }

            if (write != t) Array.Copy(indices, t, indices, write, 12);
            write += 12;
        }

        if (write == fanEnd) return ground;
        // CliffLedges appends its own triangles after the regular squares.
        var tail = ground.IndexCount - fanEnd;
        Array.Copy(indices, fanEnd, indices, write, tail);
        return ground with { IndexCount = write + tail };

        GroundTriangulation.Sample Sample(int i)
        {
            var p = ground.Vertices[i];
            var n = ground.Normals[i];
            return new(new(p.X, p.Y, p.Z), new(n.X, n.Y, n.Z), ground.Profile is { } profile && profile[i] != Vector2.Zero);
        }

        void Triangle(int i, int j, int k)
        {
            indices[write++] = i;
            indices[write++] = j;
            indices[write++] = k;
        }
    }

    /// <summary>How many tiles past those whose shown ground moved a chunk's heights are worked out again.</summary>
    private const int MovedMargin = 2;
}
