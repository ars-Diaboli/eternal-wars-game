using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// A single surveyed surface under the town. At 1440p a 1.6 m cell spans 7–32 px in the
/// playable fan. Budget 375k triangles for 720 x 661 m, including both camera returns.
/// Build once and discard the height grid after the last vegetation batch.
/// </summary>
internal sealed class TownRelief
{
    private const int Columns = 450, Rows = 413, Stride = Columns + 1;
    private const float Step = 1.6f, Left = -357, Back = -560, HeroZ = 171;
    private readonly float[] _heights = new float[Stride * (Rows + 1)];

    // Keep the full survey for placement, even where flat ground needs fewer triangles.
    internal float Height(float x, float z)
    {
        float a = (x - Left) / Step, b = (z - Back) / Step;
        int i = (int)a, j = (int)b;
        if (i < 0 || j < 0 || i >= Columns || j >= Rows) return 0;
        int k = j * Stride + i;
        float u = a - i, v = b - j;
        float diagonal = Mathf.Min(u, v);
        return (1 - Mathf.Max(u, v)) * _heights[k] + diagonal * _heights[k + Stride + 1]
            + (u - diagonal) * _heights[k + 1] + (v - diagonal) * _heights[k + Stride];
    }

    // Read markers on the scene thread. Run the returned work once the traffic
    // mask is complete, then post its upload action back to the scene thread.
    internal Func<Action<Node3D, ShaderMaterial>> Plan(Node3D layout, string town, Func<Vector2, float> traffic)
    {
        var lots = new List<Lot>();
        if (layout.GetNodeOrNull<Node3D>("Town") is { } plots)
        {
            foreach (var marker in plots.GetChildren().OfType<Marker3D>())
            {
                string name = marker.Name;
                if (name.StartsWith("plot_", StringComparison.Ordinal) || name is "ReserveA" or "ReserveB")
                    lots.Add(Snapshot(marker, town, name));
            }
        }
        if (layout.GetNodeOrNull<Node3D>("Scenery/Streets") is { } streets)
        {
            foreach (var house in streets.FindChildren("House*", nameof(Marker3D), owned: false).OfType<Marker3D>())
                lots.Add(Snapshot(house, town, "house"));
        }

        return () =>
        {
            var tiles = Build(town, lots, traffic);
            return (target, ground) =>
            {
                Attach(target, ground, tiles);
                Settle(target, town);
            };
        };
    }

    private TileData[] Build(string town, List<Lot> lots, Func<Vector2, float> traffic)
    {
        var (seed, amplitude, tilt) = town switch
        {
            TownIds.Haven => (41, 1.08f, .29f),
            TownIds.Sylvan => (129, .94f, -.72f),
            TownIds.Academy => (265, 1.13f, -.4f),
            TownIds.Inferno => (188, 1.21f, .92f),
            TownIds.Necropolis => (361, .97f, -.17f),
            TownIds.Stronghold => (489, 1.27f, .56f),
            TownIds.Dungeon => (594, 1.22f, -.6f),
            _ => (623, .73f, .53f),
        };

        // Broad folds run obliquely to the roads. Near the upper town the relief
        // becomes a succession of spurs separated by runnels and shallow saddles.
        // The lanes are fully painted. Each worker reads the same traffic mask
        // and writes independent rows before any plot grading begins.
        var limit = new float[_heights.Length];
        Parallel.For(0, Rows + 1, j =>
        {
            float z = Back + Step * j;
            var banks = TownLanes.BanksAt(town, z);
            float rear = Mathf.SmoothStep(-30, 365, -z);
            float middle = Mathf.SmoothStep(20, 198, -z);
            for (int i = 0; i <= Columns; i++)
            {
                float x = Left + Step * i;
                int at = j * Stride + i;
                float dry = Dry(town, x, z, banks);
                if (dry <= 0) { limit[at] = 0; continue; }

                float side = Mathf.Abs(x - 3);
                float flank = Mathf.SmoothStep(60, 130, side - .37f * (36 - z));
                float a = x + tilt * z + seed, b = z - tilt * x;
                float warp = Field(a / 58, b / 64) * 13;
                float spine = 1 - Mathf.Abs(Field((a + warp) / 61, b / 109));
                float ledge = Field((a + warp) / 24, (b - warp) / 15);
                float stone = Field(a / 7, b / 9);
                float ridge = .18f + .82f * spine * spine;
                float rise = 1.4f + 4.8f * middle + 12 * rear + flank * (7 + 19 * rear);
                float wear = traffic(new Vector2(x, z));
                float hill = rise * ridge + ledge * (.71f + 1.8f * rear) + stone * (.29f + .4f * rear);
                if (town is TownIds.Stronghold or TownIds.Inferno)
                {
                    float layer = hill / 3.6f;
                    hill += (Mathf.SmoothStep(.25f, .75f, layer - Mathf.Floor(layer)) - (layer - Mathf.Floor(layer))) * 2;
                }
                _heights[at] = dry * amplitude * Mathf.Max(0, hill) * (1 - .15f * wear);
                // Keep both sides of each inlet at a single water level after fairing.
                limit[at] = dry * 60;
            }
        });

        foreach (var lot in lots)
            Grade(lot, limit);

        // Carry the grade into the adjoining land without seams at lot edges.
        var work = new float[_heights.Length];
        Smooth(_heights, work, limit);
        Smooth(work, _heights, limit);
        Smooth(_heights, work, limit);
        Smooth(work, _heights, limit);
        return SampleTiles();
    }

    private static float Dry(string town, float x, float z, (float Left, float Right) banks)
    {
        float distance = town switch
        {
            TownIds.Haven or TownIds.Academy => x - banks.Left,
            TownIds.Sylvan => Mathf.Abs(x - banks.Left + 11) - 12,
            TownIds.Inferno or TownIds.SwampBestiary =>
                Mathf.Min(Mathf.Abs(x - banks.Left + 5), Mathf.Abs(x - banks.Right - 5)) - 6,
            _ => 40,
        };
        if (town is TownIds.Inferno or TownIds.SwampBestiary)
        {
            var rear = -489.37f + .0008f * (x - 3) * (x - 3);
            distance = Mathf.Min(distance, Mathf.Abs(z - rear - 4 * Mathf.Sin(.085f * x)) - 7);
            if (town == TownIds.SwampBestiary)
                distance = Mathf.Min(distance, TownWilds.Floodplain(x, z));
        }
        return Mathf.SmoothStep(1, 17, distance);
    }

    private readonly record struct Lot(Vector3 Position, Vector2 Half, Vector2 Front,
        (Vector2 Top, Vector2 Foot, float Width)? Access);

    private static Lot Snapshot(Marker3D marker, string town, string name)
    {
        var p = marker.Position;
        var centre = new Vector2(p.X, p.Z);
        var size = marker.GetMeta("size", new Vector3(5, 0, 5)).AsVector3();
        var half = new Vector2(size.X * marker.Scale.X, size.Z * marker.Scale.Z) * .5f;
        var front = new Vector2(marker.Basis.Z.X, marker.Basis.Z.Z).Normalized();
        return new Lot(p, half, front, name switch
        {
            "plot_town-hall" => (centre + front * half.Y, centre + front * (half.Y + TownHallSteps.Run(marker)), 6f),
            "plot_fort" => (centre + front * (half.Y * .74f), TownApproach.Foot(marker, town), 9f),
            _ => null,
        });
    }

    private void Grade(Lot lot, float[] limit)
    {
        var (p, half, front, access) = lot;
        var centre = new Vector2(p.X, p.Z);
        var right = new Vector2(front.Y, -front.X);
        var pad = Mathf.Max(0, p.Y - .6f);
        bool tall = p.Y > 12;
        float blend = tall ? 38 : 10 + p.Y;
        var extent = half.Length() + blend + 3;
        for (int j = Start(p.Z - extent, Back); j <= End(p.Z + extent, Back, Rows); j++)
        for (int i = Start(p.X - extent, Left); i <= End(p.X + extent, Left, Columns); i++)
        {
            var delta = new Vector2(Left + i * Step, Back + j * Step) - centre;
            var offset = new Vector2(Mathf.Abs(delta.Dot(right)), Mathf.Abs(delta.Dot(front))) - half;
            float d = offset.Max(Vector2.Zero).Length();
            int k = j * Stride + i;
            // Keep each level footprint clear and bring earth up to the shoulder
            // of a high outcrop. The road can climb to the lower dwellings.
            limit[k] = Mathf.Min(limit[k], pad + Mathf.Max(0, d - 2) * .47f);
            float shoulder = Mathf.Min(pad, .51f * p.Y + 1);
            _heights[k] = Mathf.Max(_heights[k], shoulder * (1 - Mathf.SmoothStep(0, blend, d)));
        }

        if (access is { } path)
            Approach(path.Top, path.Foot, path.Width, p.Y, limit);
        else if (!tall)
            ClearSightline(p, half, limit);
    }

    // Keep the near crest below the view to the sill. Ease out across the sides
    // of the street so this does not carve a straight trench through the hills.
    private static void ClearSightline(Vector3 p, Vector2 half, float[] limit)
    {
        float distance = HeroZ - p.Z;
        float reach = Mathf.Min(92, distance * .31f);
        float grade = (45 - p.Y) / distance;
        float width = Mathf.Max(half.X, half.Y);
        for (int j = Start(p.Z, Back); j <= End(p.Z + reach, Back, Rows); j++)
        {
            float run = Back + Step * j - p.Z;
            float centre = Mathf.Lerp(p.X, 3, run / distance);
            float spread = width + .16f * run;
            float ceiling = p.Y + run * grade * .85f + 14 * Mathf.SmoothStep(.71f * reach, reach, run);
            for (int i = Start(centre - spread - 18, Left); i <= End(centre + spread + 18, Left, Columns); i++)
            {
                float across = Mathf.Max(0, Mathf.Abs(Left + Step * i - centre) - spread);
                int k = j * Stride + i;
                limit[k] = Mathf.Min(limit[k], ceiling + .052f * across * across);
            }
        }
    }

    private static void Approach(Vector2 top, Vector2 foot, float width, float height, float[] limit)
    {
        var run = top - foot;
        float length = Mathf.Max(1, run.Length());
        for (int j = Start(Mathf.Min(foot.Y, top.Y) - 48, Back); j <= End(Mathf.Max(foot.Y, top.Y) + 48, Back, Rows); j++)
        for (int i = Start(Mathf.Min(foot.X, top.X) - 48, Left); i <= End(Mathf.Max(foot.X, top.X) + 48, Left, Columns); i++)
        {
            var v = new Vector2(Left + i * Step, Back + j * Step) - foot;
            float t = Mathf.Clamp(v.Dot(run) / (length * length), 0, 1);
            float d = (v - t * run).Length();
            float max = Mathf.Max(0, t * height * .78f - 2) + Mathf.Max(0, d - width) * .47f;
            int k = j * Stride + i;
            limit[k] = Mathf.Min(limit[k], max);
        }
    }

    private static int Start(float x, float origin) => Math.Max(0, (int)((x - origin) / Step));
    private static int End(float x, float origin, int extent) => Math.Min(extent, Mathf.CeilToInt((x - origin) / Step));

    private static void Smooth(float[] input, float[] output, float[] limit)
    {
        // Each pass finishes before the next reads its neighbours.
        Parallel.For(0, Rows + 1, j =>
        {
            int row = j * Stride;
            for (int i = 0; i <= Columns; i++)
            {
                int k = row + i;
                float h = input[k];
                if (j is > 0 and < Rows && i is > 0 and < Columns)
                    h = .46f * h + .135f * (input[k + 1] + input[k - 1] + input[k - Stride] + input[k + Stride]);
                output[k] = Mathf.Min(h, limit[k]);
            }
        });
    }

    // Existing instanced trees, bushes, ruins and boulders are rooted at sea level.
    // Leave the separate bridge deck and marsh pools at their authored elevations.
    private void Settle(Node3D layout, string town)
    {
        var land = layout.GetNodeOrNull<Node3D>(town == TownIds.Haven ? "Town" : "Land");
        if (land is null) return;
        foreach (var batch in land.GetChildren().OfType<MultiMeshInstance3D>())
        {
            var group = batch.Multimesh;
            if (group.Mesh is PrimitiveMesh) continue;
            for (int i = 0; i < group.InstanceCount; i++)
            {
                var place = group.GetInstanceTransform(i);
                var p = place.Origin;
                place.Origin.Y += Height(p.X, p.Z) * .92f;
                group.SetInstanceTransform(i, place);
            }
        }
    }

    private TileData[] SampleTiles()
    {
        // Fit one central strip to the widest part of each band in the 16:9
        // hero shot. The half-width grows by tan(15°) * 16/9 * cos(6°) per
        // metre, plus just over 2 m for camera height. Keep both flanks as
        // independent meshes for turns and wider displays. Never clip terrain.
        const int band = 18;
        var strips = new List<(int Left, int Back, int Width, int Depth)>();
        for (int j = 0; j < Rows; j += band)
        {
            int depth = Math.Min(band, Rows - j);
            float halfWidth = .475f * (HeroZ - (Back + j * Step)) + 3;
            int flank = Math.Max(0, (int)(Columns / 2 - halfWidth / Step)) & ~1;
            strips.Add((flank, j, Columns - 2 * flank, depth));
            if (flank == 0) continue;
            strips.Add((0, j, flank, depth));
            strips.Add((Columns - flank, j, flank, depth));
        }

        // Workers only sample the finished survey into managed arrays. Upload
        // the results in strip order on the scene thread.
        var tiles = new TileData[strips.Count];
        Parallel.For(0, strips.Count, i =>
        {
            var (left, back, width, depth) = strips[i];
            tiles[i] = SampleTile(left, back, width, depth);
        });
        return tiles;
    }

    private static void Attach(Node3D layout, Material material, TileData[] tiles)
    {
        var floor = new Node3D { Name = "ValleyFloor" };
        layout.AddChild(floor);
        foreach (var tile in tiles)
            Upload(floor, material, tile);
    }

    private readonly record struct TileData(Vector3[] Points, Vector3[] Normals, Color[] Shade, int[] Indices);

    private TileData SampleTile(int left, int back, int width, int depth)
    {
        int stride = width + 1;
        var points = new Vector3[stride * (depth + 1)];
        var normals = new Vector3[points.Length];
        var shade = new Color[points.Length];
        int vertex = 0;
        for (int j = back; j <= back + depth; j++)
        for (int i = left; i <= left + width; i++)
        {
            // Sample across tile boundaries so shared vertices have identical lighting.
            int k = j * Stride + i;
            points[vertex] = new Vector3(Left + i * Step, _heights[k], Back + j * Step);
            float occlusion = 0;
            if (i >= 12 && i <= Columns - 12 && j >= 12 && j <= Rows - 12)
            {
                // Near gullies and broad slopes occlude different parts of the sky.
                // Include diagonals to avoid stripes across oblique spurs.
                float basin = .86f * Enclosure(k, 2) + Enclosure(k, 5) + .82f * Enclosure(k, 12);
                occlusion = Mathf.Min(.41f, .14f * basin);
            }
            shade[vertex] = new Color(1 - occlusion, 1 - .86f * occlusion, 1 - .7f * occlusion);
            var dx = _heights[i == 0 ? k : k - 1] - _heights[i == Columns ? k : k + 1];
            var dz = _heights[j == 0 ? k : k - Stride] - _heights[j == Rows ? k : k + Stride];
            normals[vertex++] = new Vector3(dx, 2 * Step, dz).Normalized();
        }
        return new TileData(points, normals, shade, Triangulate(width, depth, points, normals, shade));
    }

    private static void Upload(Node3D floor, Material material, TileData tile)
    {
        using var mesh = new ArrayMesh();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = tile.Points;
        arrays[(int)Mesh.ArrayType.Normal] = tile.Normals;
        arrays[(int)Mesh.ArrayType.Color] = tile.Shade;
        arrays[(int)Mesh.ArrayType.Index] = tile.Indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        floor.AddChild(new MeshInstance3D
        {
            Mesh = mesh, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    // Test a 2 x 2 block against the two triangles on its original diagonal.
    // Test the four edge midpoints and centre against tighter tolerances near
    // the street. The height tolerance is about 0.8 pixels at 1440p
    // in the hero view. The mesh stays fixed as the camera moves.
    private static int[] Triangulate(int width, int depth, Vector3[] points, Vector3[] normals, Color[] shade)
    {
        int stride = width + 1;
        var coarse = new bool[points.Length];
        for (int j = 0; j + 2 <= depth; j += 2)
        {
            float z = points[j * stride].Z;
            float rear = Mathf.Clamp(-z / 480f, 0, 1);
            float heightError = .00029f * Mathf.Min(660, HeroZ - z);
            float shadeError = .014f * (1 + rear);
            float normalError = .03f * (1 + rear);
            bool Flat(int k, int d) =>
                Mathf.Abs(points[k].Y - .5f * (points[k - d].Y + points[k + d].Y)) <= heightError
                && Mathf.Abs(shade[k].R - .5f * (shade[k - d].R + shade[k + d].R)) <= shadeError
                && (normals[k] - .5f * (normals[k - d] + normals[k + d])).LengthSquared() <= normalError * normalError;

            for (int i = 0; i + 2 <= width; i += 2)
            {
                int k = j * stride + i;
                coarse[k] = Flat(k + stride + 1, stride + 1)
                    && Flat(k + 1, 1) && Flat(k + 2 * stride + 1, 1)
                    && Flat(k + stride, stride) && Flat(k + stride + 2, stride);
            }
        }

        var indices = new int[width * depth * 6];
        int count = 0;
        for (int j = 0; j < depth; j++)
        for (int i = 0; i < width; i++)
        {
            int k = j * stride + i;
            if (!coarse[(j & ~1) * stride + (i & ~1)])
            {
                Face(k, k + 1, k + stride + 1);
                Face(k, k + stride + 1, k + stride);
            }
            else if (coarse[k])
            {
                // Retain every boundary sample against a fine block or another
                // tile. The same edge therefore has identical vertices on both sides.
                int far = k + 2 * stride + 2;
                Half(k, k + 2, far, j == 0 || !coarse[k - 2 * stride], !coarse[k + 2]);
                Half(far, k + 2 * stride, k, !coarse[k + 2 * stride], i == 0 || !coarse[k - 2]);
            }
        }
        Array.Resize(ref indices, count);
        return indices;

        void Face(int a, int b, int c)
        {
            indices[count++] = a;
            indices[count++] = b;
            indices[count++] = c;
        }

        void Half(int a, int b, int c, bool splitFirst, bool splitSecond)
        {
            if (splitFirst)
            {
                int mid = (a + b) / 2;
                Face(a, mid, c);
                a = mid;
            }
            if (splitSecond)
            {
                int mid = (b + c) / 2;
                Face(a, b, mid);
                b = mid;
            }
            Face(a, b, c);
        }
    }

    // Cancel a constant incline in each opposing pair, keeping the shelter of
    // a ridge even where the perpendicular slope falls away into an open valley.
    private float Enclosure(int k, int d)
    {
        float centre = 2 * _heights[k];
        float Pair(int offset) => Mathf.Max(0, _heights[k - offset] + _heights[k + offset] - centre);
        float axes = Pair(d) + Pair(d * Stride);
        float diagonals = Pair(d * (Stride - 1)) + Pair(d * (Stride + 1));
        return (axes + .707107f * diagonals) / (2 * d * Step);
    }

    private static float Field(float x, float z)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z);
        float u = Mathf.SmoothStep(0, 1, x - i), v = Mathf.SmoothStep(0, 1, z - j);
        return Mathf.Lerp(Mathf.Lerp(Sample(i, j), Sample(i + 1, j), u),
            Mathf.Lerp(Sample(i, j + 1), Sample(i + 1, j + 1), u), v);

        static float Sample(int x, int z)
        {
            uint a = unchecked((uint)(x * 1517 + z * 64763));
            a = unchecked((a ^ (a >> 13)) * 0x9e3779b9);
            return ((a ^ (a >> 16)) & 65535) / 32768f - 1;
        }
    }
}
