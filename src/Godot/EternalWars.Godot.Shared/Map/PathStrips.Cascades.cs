using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class PathStrips
{
    // Append after the normal joints so the fall and its foam use the existing material and draw call.
    private void Cascades(int cx, int cy, SortedDictionary<(int Kind, bool Joint), Surface> surfaces)
    {
        foreach (var piece in _curves.GetValueOrDefault((cx, cy)) ?? [])
        {
            var link = _bed.Reach(piece);
            if (link.A.X != piece.X || link.A.Y != piece.Y || link.Cascade(_map, _roadBed.Visible) is not { } drop
                || (drop.Head == link.End) != _bed.Flow.Reversed(piece))
            {
                continue;
            }

            AddDrop(link.A, drop);
        }

        foreach (var (x, y) in _nodes.GetValueOrDefault((cx, cy)) ?? [])
        {
            var tile = new MapPosition(x, y, _level);
            if (!_bed.Upstream(tile) && RiverReach.Mouth(_map, tile, _roadBed.Visible) is { } mouth)
            {
                AddDrop(tile, mouth);
            }
        }

        void AddDrop(MapPosition tile, RiverDrop drop)
        {
            var kind = KindAt(tile);
            if (LookOf(kind)?.Joint is null)
            {
                return;
            }

            var surface = Get(surfaces, (kind, true));
            var start = new Vector2(drop.Head.X, drop.Head.Y);
            var end = new Vector2(drop.Foot.X, drop.Foot.Y);
            var along = (end - start).Normalized();
            var across = new Vector2(-along.Y, along.X);
            var floor = -_level * MapSpace.LevelSpacing;
            // Foam spreads over the water plane, keeping the landing clear of the cliff's outer shelves.
            var head = floor + ((drop.High - .064f) * MapSpace.TileSize);
            var foot = floor + ((drop.Coastal ? .002f : drop.Low - .048f) * MapSpace.TileSize);
            var force = Mathf.SmoothStep(.15f, 1.12f, drop.Drop);
            var tint = new Color(drop.Coastal ? 1f : 0f, (RiverBed.Seed(tile.X, tile.Y) & 255) / 255f, 0f);
            var lip = drop.Coastal ? .33f : .09f;
            var rows = drop.Falling ? 14 : 8;
            const int columns = 10;
            var first = surface.Vertices.Count;
            for (var j = 0; j <= rows; j++)
            {
                var t = (float)j / rows;
                var flight = Math.Max(0, (t - lip) / (1 - lip));
                var progress = float.Lerp(t, flight * flight, force);
                var y = float.Lerp(head, foot, progress);
                var curve = Mathf.Sin(t * Mathf.Pi);
                var centre = start.Lerp(end, t) + (across * (tint.G - .5f) * curve * .117f);
                var width = .293f - (.042f * flight) + (.162f * force * flight * flight);
                // The edges lag the centre, splitting the veil into narrow strands over the lip.
                var slope = Math.Max(0, head - foot) * flight * 2f;
                var normal = new Vector3(along.X * slope, 1f, along.Y * slope).Normalized();
                for (var i = 0; i <= columns; i++)
                {
                    var u = (float)i / columns;
                    var flute = Mathf.Sin((u * 21f) + (t * 2.8f) + (tint.G * 5f));
                    var spread = ((2 * u) - 1) * width;
                    var at = centre + (across * (spread + (.028f * flight * flute)));
                    at += along * ((.024f * flute) - (.15f * Mathf.Pow(u - .5f, 2))) * Mathf.Sin(Mathf.Pi * t);
                    var p = at * MapSpace.TileSize;
                    var ground = MapSpace.GroundY(_map, _level, p.X, p.Y);
                    var clearance = drop.Coastal ? .028f : -.024f;
                    var lift = float.Lerp(-.064f, clearance, Mathf.SmoothStep(0f, .29f, t));
                    var height = Math.Max(y + (curve * force * .054f * flute), ground + lift);
                    surface.Vertices.Add(new Vector3(p.X, height, p.Y));
                    surface.Normals.Add(normal);
                    surface.Uvs.Add(new Vector2(u, t));
                    surface.Profile.Add(new Vector2(2f, force));
                    surface.Regions.Add(tint);
                }
            }

            Grid(surface, first, flip: true, rows: rows, columns: columns);
            PlungePool(surface, end, along, across, foot, force, tint, drop.Coastal);
            if (drop.Falling && drop.Coastal)
            {
                Spray(surface, end, along, across, foot, force, tint);
            }
        }
    }

    // A few tiny crests above the point of impact. The shader loops their short ballistic arcs.
    private static void Spray(Surface surface, Vector2 centre, Vector2 along, Vector2 across, float foot, float force, Color tint)
    {
        for (var i = 0; i < 17; i++)
        {
            var first = surface.Vertices.Count;
            var phase = Mathf.PosMod((i * .618f) + tint.G, 1f);
            var radius = .019f + (.031f * phase);
            var origin = centre + (across * ((i - 8) * .026f));
            for (var j = 0; j < 4; j++)
            {
                var uv = new Vector2(j % 2, j / 2);
                var at = (origin + (((uv.X - .5f) * across) + ((uv.Y - .5f) * along)) * radius) * MapSpace.TileSize;
                surface.Vertices.Add(new Vector3(at.X, foot + .04f, at.Y));
                surface.Normals.Add(Vector3.Up);
                surface.Uvs.Add(uv);
                surface.Profile.Add(new Vector2(4f, force));
                surface.Regions.Add(new Color(.5f + (.5f * along.X), phase, .5f + (.5f * along.Y)));
            }

            Grid(surface, first, flip: true, rows: 1, columns: 1);
        }
    }

    private void PlungePool(Surface surface, Vector2 centre, Vector2 along, Vector2 across, float foot, float force, Color tint, bool coastal)
    {
        var first = surface.Vertices.Count;
        var radius = coastal ? .56f + (.19f * force) : .284f;
        const int steps = 8;
        for (var j = 0; j <= steps; j++)
        {
            for (var i = 0; i <= steps; i++)
            {
                var uv = new Vector2((float)i / steps, (float)j / steps);
                var d = (uv - (Vector2.One * .5f)) * 2f;
                var at = centre + (((across * d.X) + (along * (d.Y + .085f))) * radius);
                var p = at * MapSpace.TileSize;
                var y = coastal ? foot : MapSpace.GroundY(_map, _level, p.X, p.Y) - .036f;
                var swell = Math.Max(0, 1f - d.Length()) * (.011f + (.109f * force));
                surface.Vertices.Add(new Vector3(p.X, y + swell, p.Y));
                surface.Normals.Add(Vector3.Up);
                surface.Uvs.Add(uv);
                surface.Profile.Add(new Vector2(3f, force));
                surface.Regions.Add(tint);
            }
        }

        Grid(surface, first, flip: true, rows: steps, columns: steps);
    }
}
