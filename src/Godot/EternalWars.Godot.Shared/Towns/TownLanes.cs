using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Trace the approaches once when dressing a layout. The land carries the same paths from village to
/// Capitol. Route in metres, then paint at three samples per metre so the bends survive a close view.
/// </summary>
internal sealed class TownLanes
{
    // Include the 500 m rear span, the arc at Z = -482.37 and the approach to Z = 90.
    private const int Width = 520;
    private const int Depth = 592;
    private const float SideSlope = .37363236f; // 175 m outward over sqrt(500² - 175²) m of depth.
    private const int Samples = 3;
    private const int Blocked = 255;
    private static readonly Vector2 Origin = new(-257, -494);
    private static readonly int[] Neighbours = [-Width, Width, -1, 1, -Width - 1, -Width + 1, Width - 1, Width + 1];

    private readonly byte[] _pixels = new byte[Width * Depth * Samples * Samples * 2];
    private readonly byte[] _cost = new byte[Width * Depth];
    private readonly bool[] _road = new bool[Width * Depth];
    private readonly int[] _distance = new int[Width * Depth];
    private readonly int[] _next = new int[Width * Depth];
    private readonly PriorityQueue<int, int> _queue = new();
    private readonly List<(Vector2 Door, float Radius)> _doors = [];
    private readonly TownRelief _relief = new();

    internal float Height(float x, float z) => _relief.Height(x, z);

    // Snapshot markers on the main thread. The worker uses only the surveyed
    // values and private arrays. All engine resources are attached by Paint.
    public Task<Action<Node3D, ShaderMaterial, SceneryModels>> Prepare(Node3D layout, string town)
    {
        var plotsToGrade = new List<(Vector2 Centre, Vector2 Forward, Vector2 Half, bool Shade)>();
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
                    Plot(plotsToGrade, marker, name, 6);
                }
                else if (name is "ReserveA" or "ReserveB")
                {
                    Plot(plotsToGrade, marker, null, 5);
                }
            }
        }

        if (layout.GetNodeOrNull<Node3D>("Scenery/Streets") is { } streets)
        {
            foreach (var house in streets.FindChildren("House*", nameof(Marker3D), owned: false).OfType<Marker3D>())
            {
                Plot(plotsToGrade, house, "house", 4);
            }
        }

        if (town == TownIds.Sylvan && layout.GetNodeOrNull<Node3D>("Land/Footbridge") is { } bridge)
        {
            // The final span of TownWilds.Crossing meets the town on the eastern bank.
            var end = bridge.Position + bridge.Basis.X * 6.5f;
            _doors.Add((new Vector2(end.X, end.Z), 2.2f));
        }
        var terrain = _relief.Plan(layout, town, Traffic);
        return Task.Run<Action<Node3D, ShaderMaterial, SceneryModels>>(() =>
        {
            Banks(town);
            foreach (var plot in plotsToGrade)
                Foundation(plot.Centre, plot.Forward, plot.Half, plot.Shade);
            Route(landing, town);
            var ground = terrain();
            var cover = TownUnderstory.Prepare(town, this);
            var trees = TownForest.Prepare(town, this);
            var cliffs = TownEscarpments.Prepare(town, this);

            // Groves and the other plants darken a shared channel by maximum.
            // Keep writes sequential, and retain the original scene order.
            return (root, material, models) =>
            {
                ground(root, material);
                cover(root);
                if (town == TownIds.Dungeon) TownFungi.Dress(root, this);
                else TownWoodland.Groves(root, town, models, this);
                trees(root);
                cliffs(root);
                Paint(material);
            };
        });
    }

    private void Route(Vector2 landing, string town)
    {
        _road[Cell(landing)] = true;
        Connect(new Vector2(Approach(town), 90), 3.2f);
        // Join the market and wagon yards first. Lesser paths branch off the nearest existing lane.
        foreach (var (door, radius) in _doors.OrderByDescending(d => d.Radius))
        {
            Connect(door, radius);
        }
    }

    private void Paint(ShaderMaterial material)
    {
        using var image = Image.CreateFromData(Width * Samples, Depth * Samples, false, Image.Format.Rg8, _pixels);
        using var texture = ImageTexture.CreateFromImage(image);
        material.SetShaderParameter("lanes", texture);
        var offset = new Vector2(.5f / Samples, .5f / Samples) - Origin;
        material.SetShaderParameter("lane_uv", new Vector4(1f / Width, 1f / Depth, offset.X / Width, offset.Y / Depth));
    }

    private float Traffic(Vector2 p)
    {
        int x = Mathf.RoundToInt(p.X - Origin.X), z = Mathf.RoundToInt(p.Y - Origin.Y);
        if (x < 0 || x >= Width || z < 0 || z >= Depth) return 0;
        return _pixels[(z * Width * Samples + x) * Samples * 2] / 255f;
    }

    // Sample in metres. The cost grid also contains the two unpainted reserve plots.
    internal bool Clear(Vector2 p, float radius) => Open(p)
        && Open(p + Vector2.Right * radius) && Open(p - Vector2.Right * radius)
        && Open(p + Vector2.Down * radius) && Open(p - Vector2.Down * radius);

    private bool Open(Vector2 point)
    {
        var cell = point - Origin;
        int x = Mathf.RoundToInt(cell.X), z = Mathf.RoundToInt(cell.Y);
        if (x < 0 || x >= Width || z < 0 || z >= Depth || _cost[z * Width + x] != 0) return false;
        int i = (z * Samples * Width * Samples + x * Samples) * 2;
        return _pixels[i] == 0;
    }

    // A dense root or boulder contact inside a softer canopy. Combine by maximum
    // so plants grouped beneath the same tree never compound into black circles.
    internal void Shade(Vector2 point, float radius)
    {
        var c = (point - Origin) * Samples;
        var r = radius * Samples;
        for (int z = Math.Max(0, (int)(c.Y - r)); z <= Math.Min(Depth * Samples - 1, c.Y + r); z++)
        {
            for (int x = Math.Max(0, (int)(c.X - r)); x <= Math.Min(Width * Samples - 1, c.X + r); x++)
            {
                var weight = 1 - c.DistanceSquaredTo(new Vector2(x, z)) / (r * r);
                var i = (z * Width * Samples + x) * 2 + 1;
                if (weight <= 0) continue;
                var core = Mathf.Max(0, 4 * weight - 3);
                _pixels[i] = Math.Max(_pixels[i], (byte)(weight * (164 * weight + 78 * core)));
            }
        }
    }

    // The main approach enters from the foreground. Keep traffic on the dry side of the banks.
    private static float Approach(string town) => town switch
    {
        TownIds.Academy => 30,
        TownIds.Sylvan => -36,
        TownIds.Necropolis => 9,
        TownIds.Dungeon => -16,
        TownIds.Inferno => 26,
        TownIds.Stronghold => -33,
        TownIds.SwampBestiary => -35,
        _ => -5,
    };

    private void Banks(string town)
    {
        for (var z = 0; z < Depth; z++)
        {
            var worldZ = Origin.Y + z;
            var banks = BanksAt(town, worldZ);
            // Skip the empty corners of the search grid, leaving a verge for paths outside the plots.
            var half = 85 + Mathf.Clamp((36 - worldZ) * SideSlope, 0, 175);
            var left = Math.Max(3 - half, banks.Left);
            var right = Math.Min(3 + half, banks.Right);
            for (var x = 0; x < Width; x++)
            {
                var edge = x == 0 || z == 0 || x == Width - 1 || z == Depth - 1;
                var worldX = Origin.X + x;
                if (edge || worldX < left || worldX > right)
                {
                    _cost[z * Width + x] = Blocked;
                }
            }
        }
    }

    // Dry interval across this row in town_ground, allowing for the width of the channels.
    // Cross channels still permit a causeway. Compute the bends only once per row.
    internal static (float Left, float Right) BanksAt(string town, float z)
    {
        if (town is TownIds.Haven or TownIds.Academy)
        {
            var point = 12 + 30 * (1 - Mathf.SmoothStep(-21, 17, z)) + 159 * (1 - Mathf.SmoothStep(-430, -20, z));
            var shore = -31 - point + 2.3f * Mathf.Sin((z - 17) * .16f) + 1.4f * Mathf.Sin((z - 17) * .06f);
            return (shore + 2, Width);
        }
        if (town == TownIds.Sylvan)
        {
            // The western bank is forest. Keep the lanes east of the footbridge.
            var along = Math.Min(z, 0) + 154;
            var bend = Mathf.Sin(.07f * along);
            return (-116 + SideSlope * along + 3 * bend * bend * bend + 11, Width);
        }
        if (town is TownIds.SwampBestiary or TownIds.Inferno)
        {
            var spread = Mathf.Clamp((36 - z) * SideSlope, 0, 175);
            if (town == TownIds.Inferno)
            {
                // Follow the winding channels in town_ground and leave a dry shoulder.
                var west = 5.2f * Mathf.Sin(.056f * z + 1.4f * Mathf.Sin(.019f * z)) + 1.7f * Mathf.Sin(.133f * z);
                var east = 6.1f * Mathf.Sin(.043f * z + 1.8f * Mathf.Sin(.027f * z)) + 2.3f * Mathf.Sin(.117f * z + .8f);
                return (-68 - spread - west, 80 + spread - east);
            }
            return (-70 - spread - 4.5f * Mathf.Sin(.11f * z), 82 + spread - 5 * Mathf.Sin(.08f * z));
        }
        return (-Width, Width);
    }

    private void Plot(List<(Vector2, Vector2, Vector2, bool)> plots, Marker3D marker, string? name, float fallback)
    {
        var size = (Vector3)marker.GetMeta("size", new Vector3(fallback, 0, fallback));
        var centre = new Vector2(marker.Position.X, marker.Position.Z);
        var forward = new Vector2(marker.Basis.Z.X, marker.Basis.Z.Z).Normalized();
        // Built sizes include eaves and ornaments. Leave a road's half-width around future sites.
        var sizeOnGround = new Vector2(size.X * marker.Scale.X, size.Z * marker.Scale.Z);
        var half = name is null ? sizeOnGround * .5f + Vector2.One * 3 : sizeOnGround * .38f;
        plots.Add((centre, forward, half, name is not null));
        if (name == "plot_town-hall")
        {
            _doors.Add((centre + forward * (sizeOnGround.Y * .5f + TownHallSteps.Run(marker) + 1), 3));
            return;
        }
        if (name is null or "house" or "plot_fort" or "plot_shell-wall")
        {
            return;
        }

        var radius = name switch
        {
            "plot_marketplace" => 2.8f,
            "plot_caravan" => 2.6f,
            "plot_tavern" or "plot_blacksmith" or "plot_stables" => 2.2f,
            _ => 1.65f,
        };
        _doors.Add((centre + forward * (half.Y + 1.1f), radius));
    }

    private void Foundation(Vector2 centre, Vector2 front, Vector2 half, bool shade)
    {
        var right = new Vector2(front.Y, -front.X);
        var extent = half.Length() + 3;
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
                    var cost = gap < 0 ? Blocked : gap < 1.25f ? 19 : gap < 2.5f ? 5 : 0;
                    _cost[i] = (byte)Math.Max(_cost[i], cost);
                }

                if (shade)
                {
                    var i = (z * Width * Samples + x) * 2 + 1;
                    // Ambient light reaches around corners. A narrow skirt at the wall
                    // gives way to a broader penumbra under the eaves.
                    var distance = dx > 0 && dz > 0 ? Mathf.Sqrt(dx * dx + dz * dz) : gap;
                    var wall = 1 - Mathf.SmoothStep(-.58f, 1.36f, distance);
                    var eaves = 1 - Mathf.SmoothStep(-.12f, 2.95f, distance);
                    _pixels[i] = Math.Max(_pixels[i], (byte)(135 * wall + 120 * eaves));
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
