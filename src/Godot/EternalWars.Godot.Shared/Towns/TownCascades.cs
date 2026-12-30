using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Haven’s cliff spring, Inferno’s basalt spillway and Sylvan’s terrace falls.
/// At 1440p the headland fills about 300 × 400 px. Allow 28k for Haven's
/// headland and pines or 88k for three volcanic steps, plus 8k for flow and mist.
/// </summary>
internal static class TownCascades
{
    public static void Dress(Node3D layout, string town, TownLanes lanes)
    {
        if (town is not (TownIds.Haven or TownIds.Inferno or TownIds.Sylvan)) return;
        var lava = town == TownIds.Inferno;
        var stone = new TownLakeside.Stone();
        using var falls = new SurfaceTool();
        falls.Begin(Mesh.PrimitiveType.Triangles);

        // Each pair marks the stream entering a ledge and hitting the pool below.
        // The brow of the cliff is set back from the splash to expose the drop.
        if (town == TownIds.Sylvan)
        {
            if (layout.GetNodeOrNull<Marker3D>("Town/plot_fort") is not { } fort) return;
            // Three 8-column channels including a fork, their spray and eight
            // mossy shoulders. At 1440p allow 1,000 triangles for ~32 x 85 px per stream.
            Spring(falls, stone, lanes, fort.Transform, -8.7f, 15.6f, 6.4f);
            Spring(falls, stone, lanes, fort.Transform, 8.3f, 14.2f, 8.1f);
            Spring(falls, stone, lanes, fort.Transform, 9.55f, 14.1f, 3.3f);
            using var moss = TownGround.Rock();
            moss.SetShaderParameter("shelf", new Color("49724a"));
            moss.SetShaderParameter("cover", .9f);
            moss.SetShaderParameter("bedding", .33f);
            stone.Add(layout, "SpringBanks", moss);
        }
        else if (lava)
        {
            Ledge(new(-232, 57, -375), new(-210, 36, -334), 7, 4);
            Ledge(new(-210, 36, -334), new(-206, 15, -293), 9, 5);
            Ledge(new(-206, 15, -293), new(-179, .3f, -250), 6, 8);
        }
        else
        {
            Ledge(new(-232, 43, -368), new(-207, 10, -309), 6, 12);
            Ledge(new(-207, 10, -309), new(-185, .3f, -270), 9, 19);
        }

        if (town != TownIds.Sylvan)
        {
            using var rock = TownGround.Rock();
            rock.SetShaderParameter("shelf", new Color(lava ? "492d35" : "657637"));
            rock.SetShaderParameter("cover", lava ? 0f : .76f);
            rock.SetShaderParameter("bedding", lava ? 0f : .52f);
            stone.Add(layout, "Headland", rock);
        }
        using var flow = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_cascade.gdshader") };
        flow.SetShaderParameter("lava", lava);
        falls.SetMaterial(flow);
        layout.AddChild(new MeshInstance3D
        {
            Name = lava ? "LavaFalls" : "Waterfalls", Mesh = falls.Commit(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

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
                        var crest = (j < 0 ? 1.03f : .81f) - .16f * (offset - 2);
                        p.Y *= crest * (.81f + .33f * Noise(n + 51)) * (1 - .33f * t * t);
                        p.Y += 4 * Noise(n - 13);
                        p.Z += (20 * Noise(n + 46) - 7) * t;
                    }
                    else p.Y -= 1.2f + Noise(n);
                    // Leave the Hell Charger platform and its approach clear below the last lip.
                    if (lava && p.X > -173 && p.Z > -285) continue;
                    var radius = 4.5f + 2.8f * Noise(n - 16);
                    Pillar(stone, p, radius, lava, n);
                    if (lava)
                    {
                        // Fused columns break into smaller lengths of hot clinker, staggered out of line.
                        for (var k = 0; k < 3; k++)
                        {
                            var chip = n * 13 + k;
                            var ray = Vector2.FromAngle(chip) * radius;
                            var toe = p + new Vector3(ray.X, 0, ray.Y + 3);
                            toe.Y *= .25f + .65f * Noise(chip);
                            Pillar(stone, toe, radius * (.26f + .39f * Noise(chip - 7)), true, chip);
                        }
                    }
                    else if (offset >= 2 && i % 2 == 0)
                    {
                        var lean = Vector2.FromAngle(n) * (.31f * radius);
                        Fir(stone, p + new Vector3(lean.X, -1, lean.Y), 6 + 9 * Noise(n), n);
                    }
                }
            }

            Ribbon(falls, start, lip, width, width * .88f, false);
            Ribbon(falls, lip, basin, width * .88f, width * 1.19f, true);
            if (basin.Y < 1)
            {
                var outlet = basin + new Vector3(4, -.16f, 11);
                Ribbon(falls, basin, outlet, width * 1.19f, width * 1.58f, false);
            }
            for (var i = 0; i < 6; i++)
            {
                var drift = new Vector3(width * (Noise(seed + i) - .47f), 1.1f + 3 * Noise(seed - i), 2 + i);
                var extent = new Vector3(width * 1.23f, 3 + 5 * Noise(i), 0);
                Spray(falls, basin + drift, extent, i);
            }
        }
    }

    private static void Spring(SurfaceTool falls, TownLakeside.Stone stone, TownLanes lanes, Transform3D bed, float x, float toe, float width)
    {
        // Let water well up below the arcade, running between mossy rocks
        // across the terrace before it spills over the front edge.
        var source = bed * new Vector3(x < 0 ? -8.9f : 8.46f, 0, 7.24f) + Vector3.Up * .36f;
        var brow = bed * new Vector3(x, 0, 9.18f) + Vector3.Up * .24f;
        var basin = bed * new Vector3(x + (x < 0 ? 1.1f : .26f), 0, toe);
        basin.Y = lanes.Height(basin.X, basin.Z);
        Ribbon(falls, source, brow, width * .62f, width, false, 4, 8);
        Ribbon(falls, brow, basin - Vector3.Up, width, width * 1.36f, true, 13, 8);
        if (width > 4)
        {
            for (int i = 0; i < 4; i++)
            {
                int seed = i + (x < 0 ? 30 : 60);
                var side = (i % 2 == 0 ? 1 : -1) * width;
                var at = source.Lerp(brow, i < 2 ? .4f : .87f);
                at.X += side * (i < 2 ? .41f : .54f);
                SpringRock(stone, at, 1.6f + Noise(seed), seed);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            var drift = new Vector3(width * (Noise(i) - .5f), i * .68f, 1 + i);
            Spray(falls, basin + drift, new Vector3(width * 1.12f, 4 + i, 0), i);
        }
    }

    private static void SpringRock(TownLakeside.Stone stone, Vector3 at, float radius, int seed)
    {
        var crown = at + Vector3.Up * radius * (.61f + .46f * Noise(seed + 11));
        var tint = new Color("667050").Darkened(.21f * Noise(seed - 3));
        for (int j = 0; j < 6; j++)
        {
            var a = Rim(j);
            var b = Rim((j + 1) % 6);
            var c = crown.Lerp(a, .67f);
            var d = crown.Lerp(b, .67f);
            c.Y = crown.Y - .3f * radius;
            d.Y = c.Y;
            stone.Face(a, b, d, tint);
            stone.Face(a, d, c, tint);
            stone.Face(crown, c, d, new Color("577a42"));
        }

        Vector3 Rim(int i)
        {
            var ray = Vector2.FromAngle(seed + i * Mathf.Tau / 6) * (radius * (.78f + .34f * Noise(seed + i)));
            return at + new Vector3(ray.X, -1.6f, ray.Y);
        }
    }

    private static void Ribbon(SurfaceTool falls, Vector3 a, Vector3 b, float w0, float w1, bool plunge, int rows = 24, int columns = 14)
    {
        for (var i = 0; i < rows; i++)
        for (var j = 0; j < columns; j++)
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
            var u = column / (float)columns;
            var t = row / (float)rows;
            var p = a.Lerp(b, t);
            if (plunge) p.Y = Mathf.Lerp(a.Y, b.Y, t * t);
            var curve = Mathf.Sin(t * Mathf.Pi);
            var edge = Mathf.Abs(u - .5f);
            var flute = curve * Mathf.Sin(u * 23 + t * 1.7f);
            p.X += (u - .5f) * Mathf.Lerp(w0, w1, t) + curve * (plunge ? .46f : 1.06f);
            p.Z += .43f * flute - 1.5f * edge * curve;
            p.Z += .56f * Noise(column) + .27f * Mathf.Sin(t * Mathf.Tau + column);
            // One downstream coordinate across all shelves, including the vertical drops.
            falls.SetUV(new(u, p.Z - p.Y));
            falls.SetColor(new Color(plunge ? 1 : 0, 0, a.Y < 1 ? t : 0));
            falls.AddVertex(p);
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

    private static void Pillar(TownLakeside.Stone stone, Vector3 p, float radius, bool lava, int seed)
    {
        var rock = new Color(lava ? "352631" : "6a6e62").Darkened(.32f * Noise(seed));
        var crown = lava ? rock.Lightened(.06f) : rock.Lerp(new Color("566638"), .49f + .46f * Noise(seed));
        TownLakeside.Crag(stone, new(p.X, p.Z), radius, p.Y, rock, crown, seed, lava);
    }

    // Small fir silhouettes above the spring. Each whorl has a different rotation
    // and ragged lower edge. The roots follow the same lean as the rocky crown.
    private static void Fir(TownLakeside.Stone stone, Vector3 root, float height, int seed)
    {
        var tint = new Color("213e33").Lightened(.06f * Noise(seed - 5));
        for (var layer = 0; layer < 9; layer++)
        {
            var centre = root + Vector3.Up * (height * layer * .086f);
            var peak = centre + Vector3.Up * (.31f * height);
            var spread = (.2f - .016f * layer) * height;
            for (var j = 0; j < 12; j++)
            {
                stone.Face(Bough(j), Bough((j + 1) % 12), peak, tint.Darkened(.23f * Noise(seed + j)));
            }

            Vector3 Bough(int j)
            {
                var ray = Vector2.FromAngle(seed + j * Mathf.Tau / 12 + layer);
                var branch = j % 2 == 0 ? 1 : .53f;
                return centre + new Vector3(ray.X, Noise(seed + j + layer) * .35f, ray.Y) * (branch * spread);
            }
        }
    }
}
