using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Trace the approaches once when dressing a layout. The land carries the same paths from village to
/// Capitol. Route in metres, then paint at four samples per metre so the bends survive a close view.
/// </summary>
internal sealed class TownLanes
{
    private const int Width = 112;
    private const int Depth = 96;
    private const int Samples = 4;
    private const int Blocked = 255;
    private static readonly Vector2 Origin = new(-56, -56);
    private static readonly int[] Neighbours = [-Width, Width, -1, 1, -Width - 1, -Width + 1, Width - 1, Width + 1];

    private readonly byte[] _pixels = new byte[Width * Depth * Samples * Samples * 2];
    private readonly byte[] _cost = new byte[Width * Depth];
    private readonly bool[] _road = new bool[Width * Depth];
    private readonly int[] _distance = new int[Width * Depth];
    private readonly int[] _next = new int[Width * Depth];
    private readonly PriorityQueue<int, int> _queue = new();
    private readonly List<(Vector2 Door, float Radius)> _doors = [];

    public void Paint(ShaderMaterial material, Node3D layout, string town)
    {
        Banks(town);
        var landing = Vector2.Zero;
        if (layout.GetNodeOrNull<Node3D>("Town") is { } plots)
        {
            foreach (var marker in plots.GetChildren().OfType<Marker3D>())
            {
                var name = marker.Name.ToString();
                if (name.StartsWith(TownOverview.PlotNodePrefix, StringComparison.Ordinal))
                {
                    if (name == "plot_fort")
                    {
                        landing = TownApproach.Foot(marker, town);
                    }
                    Plot(marker, name, 6);
                }
                else if (name is "ReserveA" or "ReserveB")
                {
                    Plot(marker, null, 5);
                }
            }
        }

        if (layout.GetNodeOrNull<Node3D>("Scenery/Streets") is { } streets)
        {
            foreach (var house in streets.FindChildren("House*", nameof(Marker3D), owned: false).OfType<Marker3D>())
            {
                Plot(house, "house", 4);
            }
        }

        _road[Cell(landing)] = true;
        Connect(new Vector2(Approach(town), 30), 2.15f);
        // Join the market and wagon yards first. Lesser paths branch off the nearest existing lane.
        foreach (var (door, radius) in _doors.OrderByDescending(d => d.Radius))
        {
            Connect(door, radius);
        }

        using var image = Image.CreateFromData(Width * Samples, Depth * Samples, false, Image.Format.Rg8, _pixels);
        using var texture = ImageTexture.CreateFromImage(image);
        material.SetShaderParameter("lanes", texture);
        var offset = new Vector2(.5f / Samples, .5f / Samples) - Origin;
        material.SetShaderParameter("lane_uv", new Vector4(1f / Width, 1f / Depth, offset.X / Width, offset.Y / Depth));
    }

    // The main approach enters from the foreground. Keep traffic on the dry side of the banks.
    private static float Approach(string town) => town switch
    {
        TownIds.Academy => 18,
        TownIds.Sylvan => -23,
        TownIds.Necropolis => 5,
        TownIds.Dungeon => -9,
        TownIds.Inferno => 16,
        TownIds.Stronghold => -20,
        TownIds.SwampBestiary => -22,
        _ => -3,
    };

    private void Banks(string town)
    {
        for (var z = 0; z < Depth; z++)
        {
            for (var x = 0; x < Width; x++)
            {
                var edge = x == 0 || z == 0 || x == Width - 1 || z == Depth - 1;
                var p = Origin + new Vector2(x, z);
                if (edge || Water(town, p))
                {
                    _cost[z * Width + x] = Blocked;
                }
            }
        }
    }

    // Approximate the shore and side channels in town_ground without the small waves.
    private static bool Water(string town, Vector2 p) => town switch
    {
        TownIds.Haven or TownIds.Academy => p.X < -18 - 13 * (1 - Mathf.SmoothStep(-11, 6, p.Y))
            - 15 * (1 - Mathf.SmoothStep(-45, -28, p.Y)) - 1.7f * Mathf.Sin(p.Y * .32f) - 1.25f * Mathf.Sin(p.Y * .11f),
        TownIds.SwampBestiary or TownIds.Inferno => Mathf.Abs(p.X + 27 + 2.8f * Mathf.Sin(.22f * p.Y)) < 2.5f
            || Mathf.Abs(p.X - 45 + 3.2f * Mathf.Sin(.16f * p.Y)) < 2.5f,
        _ => false,
    };

    private void Plot(Marker3D marker, string? name, float fallback)
    {
        var size = (Vector3)marker.GetMeta("size", new Vector3(fallback, 0, fallback));
        var centre = new Vector2(marker.Position.X, marker.Position.Z);
        var forward = new Vector2(marker.Basis.Z.X, marker.Basis.Z.Z).Normalized();
        // Built sizes include eaves and ornaments. Leave an extra metre for verges around reserved sites.
        var sizeOnGround = new Vector2(size.X * marker.Scale.X, size.Z * marker.Scale.Z);
        var half = name is null ? sizeOnGround * .5f + Vector2.One : sizeOnGround * .38f;
        Foundation(centre, forward, half, name is not null);
        if (name is null or "house" or "plot_fort" or "plot_town-hall" or "plot_shell-wall")
        {
            return;
        }

        var radius = name switch
        {
            "plot_marketplace" => 1.85f,
            "plot_caravan" => 1.7f,
            "plot_tavern" or "plot_blacksmith" or "plot_stables" => 1.5f,
            _ => 1.08f,
        };
        _doors.Add((centre + forward * (half.Y + .7f), radius));
    }

    private void Foundation(Vector2 centre, Vector2 front, Vector2 half, bool shade)
    {
        var right = new Vector2(front.Y, -front.X);
        var extent = half.Length() + 2;
        var c = (centre - Origin) * Samples;
        var reach = Mathf.CeilToInt(extent * Samples);
        var left = Math.Max(0, (int)c.X - reach);
        var top = Math.Max(0, (int)c.Y - reach);
        var bottom = Math.Min(Depth * Samples, (int)c.Y + reach);
        var end = Math.Min(Width * Samples, (int)c.X + reach);
        for (var z = top; z < bottom; z++)
        {
            for (var x = left; x < end; x++)
            {
                var p = (new Vector2(x, z) - c) / Samples;
                var dx = Mathf.Abs(p.Dot(right)) - half.X;
                var dz = Mathf.Abs(p.Dot(front)) - half.Y;
                var gap = Math.Max(dx, dz);
                if (x % Samples == 0 && z % Samples == 0)
                {
                    var i = z / Samples * Width + x / Samples;
                    var cost = gap < 0 ? Blocked : gap < .75f ? 19 : gap < 1.5f ? 5 : 0;
                    _cost[i] = (byte)Math.Max(_cost[i], cost);
                }

                if (shade)
                {
                    var i = (z * Width * Samples + x) * 2 + 1;
                    var light = Mathf.SmoothStep(-.9f, 1.9f, gap + .25f * Math.Max(0, Math.Min(dx, dz) + 1));
                    _pixels[i] = Math.Max(_pixels[i], (byte)(255 * (1 - light)));
                }
            }
        }
    }

    // A projecting roof or a close neighbour can cover a threshold. Start on its nearest open side.
    private int Cell(Vector2 point)
    {
        var p = point - Origin;
        var x = Math.Clamp(Mathf.RoundToInt(p.X), 1, Width - 2);
        var z = Math.Clamp(Mathf.RoundToInt(p.Y), 1, Depth - 2);
        var cell = z * Width + x;
        if (_cost[cell] != Blocked)
        {
            return cell;
        }

        var nearest = float.MaxValue;
        for (var j = Math.Max(1, z - 6); j <= Math.Min(Depth - 2, z + 6); j++)
        {
            for (var i = Math.Max(1, x - 6); i <= Math.Min(Width - 2, x + 6); i++)
            {
                var d = p.DistanceSquaredTo(new Vector2(i, j));
                if (d < nearest && _cost[j * Width + i] != Blocked)
                {
                    nearest = d;
                    cell = j * Width + i;
                }
            }
        }
        return cell;
    }

    private void Connect(Vector2 door, float radius)
    {
        var start = Cell(door);
        Array.Fill(_distance, int.MaxValue);
        _distance[start] = 0;
        _queue.Clear();
        _queue.Enqueue(start, 0);
        while (_queue.TryDequeue(out var i, out var d))
        {
            if (d != _distance[i])
            {
                continue;
            }
            if (_road[i])
            {
                Trace(i, start, radius);
                return;
            }

            for (var k = 0; k < Neighbours.Length; k++)
            {
                var other = i + Neighbours[k];
                var cost = d + (k < 4 ? 10 : 14) + _cost[other];
                if (_cost[other] != Blocked && cost < _distance[other])
                {
                    _next[other] = i;
                    _distance[other] = cost;
                    _queue.Enqueue(other, cost);
                }
            }
        }
    }

    private static Vector2 Point(int i) => new(i % Width, i / Width);

    private void Trace(int i, int stop, float radius)
    {
        var end = Point(i);
        while (i != stop)
        {
            i = _next[i];
            _road[i] = true;
            var start = end;
            end = i == stop ? Point(i) : .25f * (start + 2 * Point(i) + Point(_next[i]));
            for (var t = 0; t < Samples; t++)
            {
                Stamp(start.Lerp(end, t / (float)Samples), radius);
            }
        }
        Stamp(end, radius);
    }

    private void Stamp(Vector2 p, float radius)
    {
        var c = p * Samples;
        var r = radius * Samples;
        var left = Math.Max(0, (int)(c.X - r));
        var top = Math.Max(0, (int)(c.Y - r));
        var bottom = Math.Min(Depth * Samples - 1, (int)(c.Y + r));
        var end = Math.Min(Width * Samples - 1, (int)(c.X + r));
        for (var z = top; z <= bottom; z++)
        {
            for (var x = left; x <= end; x++)
            {
                var d = c.DistanceSquaredTo(new Vector2(x, z)) / (r * r);
                var i = (z * Width * Samples + x) * 2;
                _pixels[i] = Math.Max(_pixels[i], (byte)(255 * Math.Max(0, 1 - d)));
            }
        }
    }
}
