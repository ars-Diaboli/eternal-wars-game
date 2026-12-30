using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>A closed strip around the last row of terrain vertices, in clockwise order (ADR-613).</summary>
internal static class MapCliffs
{
    // Copy the outside ring before the ground arrays return to their pool. The four
    // terrain strips share endpoints. Only one of the two copies is needed.
    public static Vector3[] Rim(ReadOnlySpan<Vector3> terrain, int width, int height)
    {
        const int steps = AdventureMapView.Subdivisions;
        const int apron = AdventureMapView.ApronTiles;
        var across = (width + (2 * apron)) * steps;
        var down = (height + (2 * apron)) * steps;
        var rim = new Vector3[2 * (across + down)];
        for (var i = 0; i < terrain.Length; i++)
        {
            var v = terrain[i];
            var x = (v.X + apron + 0.5f) * steps;
            var z = (v.Z + apron + 0.5f) * steps;
            const float epsilon = 0.01f;
            if (z < epsilon)
            {
                rim[Mathf.RoundToInt(x)] = v;
            }
            else if (x > across - epsilon)
            {
                rim[across + Mathf.RoundToInt(z)] = v;
            }
            else if (z > down - epsilon)
            {
                rim[(2 * across) + down - Mathf.RoundToInt(x)] = v;
            }
            else if (x < epsilon)
            {
                rim[rim.Length - Mathf.RoundToInt(z)] = v;
            }
        }

        return rim;
    }

    public static IEnumerable<ArrayMesh> Build(Vector3[] rim, int width, int height, float sea, Material terrain)
    {
        // Each section shares its vertices with both neighbours. Vary the width
        // over several columns, break individual blocks, then step out into talus.
        const int crest = 2;
        const int capRows = crest + 1;
        const int wallRows = 14 - crest;
        var outcrops = new Outcrops();
        // Sample the silhouette twice per terrain segment. Keep outcrops at the original spacing.
        var columns = rim.Length * 2;
        var points = new Vector3[columns * wallRows];
        var uv = new Vector2[points.Length];
        var cap = new Vector3[columns * capRows];
        var profile = new Vector2[cap.Length];
        using var noise = new FastNoiseLite { Frequency = 1f, FractalOctaves = 2 };
        for (var i = 0; i < columns; i++)
        {
            var v = rim[i / 2];
            if (i % 2 != 0)
            {
                v = v.Lerp(rim[((i / 2) + 1) % rim.Length], 0.5f);
            }
            var outward = new Vector3(v.X - Math.Clamp(v.X, -0.5f, width - 0.5f), 0,
                v.Z - Math.Clamp(v.Z, -0.5f, height - 0.5f)).Normalized();
            float Sample(float scale) => 0.5f + (0.5f * noise.GetNoise2D(v.X * scale, v.Z * scale));
            var ridge = (0.65f * Sample(0.16f)) + (0.35f * Sample(0.38f));
            var block = Sample(1.7f);
            var chip = Sample(7.1f);
            var lip = 0.5f + (1.95f * Mathf.SmoothStep(0.22f, 0.81f, ridge)) + (0.26f * block);
            var top = Math.Max(sea, v.Y) + (0.74f * ridge * ridge) + (0.11f * block);
            // A buttress widens a local patch of the wall. Every section descends
            // continuously from the same lip, including the tops of the outcrops.
            var buttress = Mathf.SmoothStep(0.32f, 0.78f, Sample(0.51f));
            var shelf = 1.15f + (1.55f * block) + (0.45f * chip);
            var shoulder = lip + 0.95f + (0.72f * block) + (0.26f * chip);
            var face = shoulder + 0.12f + (1.18f * buttress);
            var brink = lip - 0.07f;
            Vector3 Point(int row, float distance, float y)
            {
                var point = new Vector3(v.X, y, v.Z) + (outward * distance);
                if (row >= crest)
                {
                    var index = (i * wallRows) + row - crest;
                    points[index] = point;
                    uv[index] = new Vector2(top - y, block);
                }

                // The terrain wraps over the bevel to the crest. UV2 carries distance
                // inland and the same stone shade as the adjoining face (ADR-630).
                if (row <= crest)
                {
                    var index = (i * capRows) + row;
                    cap[index] = point;
                    // Compress the blend on narrow ledges so it always ends before the apron.
                    var inland = row == 0 ? Math.Max(1f, brink) : brink - distance;
                    profile[index] = new Vector2(inland, 0.5f + block);
                }

                return point;
            }

            Point(0, 0, v.Y);
            var bevel = Point(1, lip - 0.24f, top - (0.16f * chip));
            Point(crest, brink, top);
            Point(3, lip, top - (0.09f + (0.16f * chip)));
            // Two recessed beds in the upper wall, with a deeper, fractured base.
            Point(4, lip + 0.19f, top - 0.47f);
            Point(5, lip + 0.13f, top - 0.56f);
            Point(6, lip + 0.48f, top - 0.61f);
            Point(7, lip + 0.68f, top - 1.03f);
            var ledge = Point(8, shoulder, top - shelf);
            Point(9, face, top - shelf - 0.19f - (0.24f * chip));
            Point(10, face + 0.36f, top - 3.65f - (0.45f * ridge));
            Point(11, face + 0.91f + (0.35f * block), top - 6.4f);
            Point(12, face + 1.47f, Math.Min(top - 8.6f, sea - 7f));
            Point(13, face + 1.84f, sea - 12f);

            if (i % 2 == 0 && chip > 0.59f)
            {
                outcrops.Add(bevel + (Vector3.Up * 0.065f), outward, 0.06f + (0.18f * block), 0.38f, chip);
            }

            if (i % 2 == 0 && block > 0.44f)
            {
                var crown = ledge + (Vector3.Up * (0.12f + (0.92f * chip)));
                outcrops.Add(crown, outward, 0.17f + (0.34f * buttress), 2.1f + (1.35f * chip), block);
            }
        }

        var sections = new Dictionary<Vector2I, ArrayMesh>();
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_cliffs.gdshader") };
        material.SetShaderParameter("rock", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        Append(sections, points, WallNormals(points, wallRows), uv, StripIndices(columns, wallRows), material);
        Append(sections, cap, Enumerable.Repeat(Vector3.Up, cap.Length).ToArray(), profile,
            StripIndices(columns, capRows), terrain, Mesh.ArrayType.TexUV2);
        outcrops.AppendTo(sections, material);
        return sections.Values;
    }

    // Keep the continuous strip's normals and UVs at every seam. Each triangle
    // belongs to exactly one section, including at the four corners.
    private static void Append(Dictionary<Vector2I, ArrayMesh> sections, IReadOnlyList<Vector3> points,
        IReadOnlyList<Vector3> normals, IReadOnlyList<Vector2> uv, IReadOnlyList<int> indices,
        Material material, Mesh.ArrayType channel = Mesh.ArrayType.TexUV)
    {
        const int tiles = 16;
        var groups = new Dictionary<Vector2I, List<int>>();
        for (var i = 0; i < indices.Count; i += 3)
        {
            var a = indices[i];
            var b = indices[i + 1];
            var c = indices[i + 2];
            var centre = (points[a] + points[b] + points[c]) / 3f;
            var cell = new Vector2I(Mathf.FloorToInt(centre.X / tiles), Mathf.FloorToInt(centre.Z / tiles));
            if (!groups.TryGetValue(cell, out var group)) groups[cell] = group = [];
            group.Add(a);
            group.Add(b);
            group.Add(c);
        }

        var local = new Dictionary<int, int>();
        foreach (var (cell, group) in groups)
        {
            if (!sections.TryGetValue(cell, out var mesh)) sections[cell] = mesh = new ArrayMesh();
            local.Clear();
            var faces = new int[group.Count];
            for (var i = 0; i < faces.Length; i++)
            {
                var vertex = group[i];
                if (!local.TryGetValue(vertex, out var slot)) local.Add(vertex, slot = local.Count);
                faces[i] = slot;
            }

            var positions = new Vector3[local.Count];
            var directions = new Vector3[local.Count];
            var coords = new Vector2[local.Count];
            foreach (var (vertex, slot) in local)
            {
                positions[slot] = points[vertex];
                directions[slot] = normals[vertex];
                coords[slot] = uv[vertex];
            }

            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = positions;
            arrays[(int)Mesh.ArrayType.Normal] = directions;
            arrays[(int)channel] = coords;
            arrays[(int)Mesh.ArrayType.Index] = faces;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);
        }
    }

    // Average along the perimeter while retaining the changes of slope at each rock bed.
    private static Vector3[] WallNormals(Vector3[] points, int rows)
    {
        var normals = new Vector3[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var along = points[(i + rows) % points.Length] - points[(i + points.Length - rows) % points.Length];
            var down = i % rows == rows - 1 ? points[i] - points[i - 1] : points[i + 1] - points[i];
            normals[i] = along.Cross(down).Normalized();
        }

        return normals;
    }

    private static int[] StripIndices(int columns, int rows)
    {
        var indices = new int[columns * (rows - 1) * 6];
        var next = 0;
        for (var i = 0; i < columns; i++)
        {
            var left = i * rows;
            var right = ((i + 1) % columns) * rows;
            for (var row = 1; row < rows; row++)
            {
                var a = left + row;
                var b = right + row;
                indices[next++] = a - 1;
                indices[next++] = a;
                indices[next++] = b;
                indices[next++] = a - 1;
                indices[next++] = b;
                indices[next++] = b - 1;
            }
        }

        return indices;
    }

    // Chipped blocks grow out of the lip and individual shelves. A short bevel
    // catches light on their crowns. The base sinks back into the parent face.
    private sealed class Outcrops
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Vector2> _uv = [];
        private readonly List<int> _indices = [];

        public void Add(Vector3 crown, Vector3 outward, float radius, float height, float chip)
        {
            var sides = height > 1f ? 10 : 6;
            var first = _points.Count;
            var tangent = outward.Cross(Vector3.Up);
            for (var side = 0; side < sides; side++)
            {
                var angle = (side + chip) * Mathf.Tau / sides;
                var radial = (outward * Mathf.Cos(angle)) + (tangent * Mathf.Sin(angle));
                var offset = radial * radius * (1f + (0.17f * Mathf.Sin((side * 7.3f) + (chip * 9f))));
                var tilt = Vector3.Up * radius * 0.21f * Mathf.Sin(angle + chip);
                var a = first + (side * 3);
                var b = first + (((side + 1) % sides) * 3);
                _points.Add(crown + (offset * 0.76f) + tilt);
                _points.Add(crown + offset + tilt - (Vector3.Up * radius * 0.31f));
                _points.Add(crown + (offset * 1.12f) - (Vector3.Up * height) - (outward * radius * 0.42f));
                _normals.Add(Vector3.Up);
                _normals.Add((radial + (Vector3.Up * 0.35f)).Normalized());
                _normals.Add(radial);
                _uv.Add(new Vector2(0, chip));
                _uv.Add(new Vector2(radius * 0.31f, chip));
                _uv.Add(new Vector2(height, chip));
                _indices.AddRange([a, b, a + 1, b, b + 1, a + 1, a + 1, b + 1, a + 2, b + 1, b + 2, a + 2]);
                if (side > 0 && side < sides - 1)
                {
                    _indices.AddRange([first, a, b]);
                }
            }
        }

        public void AppendTo(Dictionary<Vector2I, ArrayMesh> sections, Material material) =>
            Append(sections, _points, _normals, _uv, _indices, material);
    }
}
