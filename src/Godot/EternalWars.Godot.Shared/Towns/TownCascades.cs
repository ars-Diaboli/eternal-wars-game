using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// A spring in the cliffs of Haven and a broken basalt spillway in Inferno.
/// At 1440p the headland fills about 300 × 400 px. Allow 20k triangles of
/// stone (35 per pillar) and 4k for the falls and spray on the near faces.
/// </summary>
internal static class TownCascades
{
    public static void Dress(Node3D layout, string town)
    {
        if (town is not (TownIds.Haven or TownIds.Inferno)) return;
        var lava = town == TownIds.Inferno;
        using var stone = new SurfaceTool();
        using var falls = new SurfaceTool();
        stone.Begin(Mesh.PrimitiveType.Triangles);
        falls.Begin(Mesh.PrimitiveType.Triangles);

        // Each pair marks the stream entering a ledge and hitting the pool below.
        // The brow of the cliff is set back from the splash to expose the drop.
        if (lava)
        {
            Ledge(new(-232, 60, -375), new(-210, 37, -334), 10, 4);
            Ledge(new(-210, 37, -334), new(-206, 15, -293), 15, 5);
            Ledge(new(-206, 15, -293), new(-179, .3f, -250), 8, 8);
        }
        else
        {
            Ledge(new(-236, 64, -368), new(-210, 17, -309), 13, 12);
            Ledge(new(-210, 17, -309), new(-185, .3f, -270), 18, 19);
        }

        using var rock = TownGround.Rock();
        rock.SetShaderParameter("shelf", new Color(lava ? "634537" : "657637"));
        rock.SetShaderParameter("cover", lava ? 0f : .76f);
        rock.SetShaderParameter("bedding", lava ? 0f : .52f);
        using var flow = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_cascade.gdshader") };
        flow.SetShaderParameter("lava", lava);
        Add(stone, rock, "Headland");
        Add(falls, flow, lava ? "LavaFalls" : "Waterfalls");

        void Add(SurfaceTool surface, Material material, string name)
        {
            surface.SetMaterial(material);
            layout.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = surface.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        void Ledge(Vector3 start, Vector3 basin, float width, int seed)
        {
            var lip = start.Lerp(basin, .7f);
            lip.Y = start.Y - 1.4f;
            // Taller outer spurs, then lower shelves and talus on the town side.
            for (var i = 0; i < 10; i++)
            {
                var t = i / 9f;
                var centre = start.Lerp(lip, t);
                for (var j = -5; j <= 4; j++)
                {
                    var n = seed + i * 18 + j;
                    var offset = Mathf.Abs(j);
                    var p = centre + new Vector3(j * 5, 0, Noise(n) * 3 - 3.5f);
                    if (offset > 1)
                    {
                        var crest = (j < 0 ? 1.32f : .91f) - .17f * (offset - 2);
                        p.Y *= crest * (.78f + .44f * Noise(n + 51)) * (1 - .41f * t * t);
                        p.Y += 4 * Noise(n - 13);
                        p.Z += (20 * Noise(n + 46) - 7) * t;
                    }
                    else p.Y -= 1.2f + Noise(n);
                    // Leave the Hell Charger platform and its approach clear below the last lip.
                    if (lava && p.X > -173 && p.Z > -285) continue;
                    Pillar(stone, p, 4.5f + 2.8f * Noise(n - 16), lava, n);
                }
            }

            Ribbon(start, lip, width, width * .88f, false);
            Ribbon(lip, basin, width * .88f, width * 1.19f, true);
            if (basin.Y < 1)
            {
                var outlet = basin + new Vector3(4, -.16f, 11);
                Ribbon(basin, outlet, width * 1.19f, width * 1.58f, false);
            }
            for (var i = 0; i < 6; i++)
            {
                var drift = new Vector3(width * (Noise(seed + i) - .47f), 1.1f + 3 * Noise(seed - i), 2 + i);
                var extent = new Vector3(width * .86f, 5 + 6 * Noise(i), 0);
                Spray(falls, basin + drift, extent, i);
            }
        }

        void Ribbon(Vector3 a, Vector3 b, float w0, float w1, bool plunge)
        {
            const int Rows = 10;
            const int Columns = 6;
            for (var i = 0; i < Rows; i++)
            for (var j = 0; j < Columns; j++)
            {
                Point(i, j);
                Point(i + 1, j);
                Point(i, j + 1);
                Point(i, j + 1);
                Point(i + 1, j);
                Point(i + 1, j + 1);
            }

            void Point(int row, int column)
            {
                var u = column / (float)Columns;
                var t = row / (float)Rows;
                var p = a.Lerp(b, t);
                if (plunge) p.Y = Mathf.Lerp(a.Y, b.Y, t * t);
                p.X += (u - .5f) * Mathf.Lerp(w0, w1, t);
                p.Z += .56f * Noise(column) + .27f * Mathf.Sin(t * Mathf.Tau + column);
                // One downstream coordinate across all shelves, including the vertical drops.
                falls.SetUV(new(u, p.Z - p.Y));
                falls.SetColor(new Color(plunge ? 1 : 0, 0, a.Y < 1 ? t : 0));
                falls.AddVertex(p);
            }
        }
    }

    private static void Spray(SurfaceTool surface, Vector3 p, Vector3 extent, int seed)
    {
        surface.SetColor(new Color(0, 1, seed / 6f));
        Point(0, 0);
        Point(0, 1);
        Point(1, 0);
        Point(1, 0);
        Point(0, 1);
        Point(1, 1);

        void Point(float u, float v)
        {
            surface.SetUV(new(u, v));
            surface.AddVertex(p + new Vector3(extent.X * (2 * u - 1), extent.Y * (2 * v - 1), 0));
        }
    }

    private static float Noise(int n) => Mathf.PosMod(Mathf.Sin(n * 78.23f + .91f) * 4579, 1f);

    private static void Pillar(SurfaceTool stone, Vector3 p, float radius, bool lava, int seed)
    {
        var rock = new Color(lava ? "54433f" : "847c70").Darkened(.32f * Noise(seed));
        var crown = lava ? rock.Lightened(.06f) : rock.Lerp(new Color("657637"), .49f + .46f * Noise(seed));
        const int Sides = 7;
        Span<Vector3> corners = stackalloc Vector3[Sides * 3];
        for (var i = 0; i < Sides; i++)
        {
            var angle = seed + i * Mathf.Tau / Sides;
            var ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius * (.86f + .27f * Noise(seed + i));
            var foot = new Vector3(p.X, -1, p.Z);
            corners[i] = foot + ray * (lava ? 1.1f : 1.6f);
            corners[i + Sides] = foot.Lerp(p, .68f + .21f * Noise(seed - i)) + ray;
            corners[i + 2 * Sides] = p + ray * (lava ? .85f : .65f) - Vector3.Up * (1.7f * Noise(seed + i));
        }

        for (var i = 0; i < Sides; i++)
        {
            var next = (i + 1) % Sides;
            for (var ring = 0; ring < 2; ring++)
            {
                var a = ring * Sides + i;
                var b = ring * Sides + next;
                Face(corners[a], corners[b], corners[b + Sides], rock);
                Face(corners[a], corners[b + Sides], corners[a + Sides], ring == 0 ? rock : rock.Lerp(crown, .45f));
            }

            Face(p, corners[i + 2 * Sides], corners[next + 2 * Sides], crown);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            stone.SetNormal((c - a).Cross(b - a).Normalized());
            stone.SetColor(tint);
            stone.AddVertex(a);
            stone.AddVertex(b);
            stone.AddVertex(c);
        }
    }
}
