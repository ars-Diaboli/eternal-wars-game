using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using Godot;
using static EternalWars.Godot.Shared.Map.PlaceholderLooks;

namespace EternalWars.Godot.Shared.Map;

internal static class SceneryLooks
{
    // ---- Scenery ----

    /// <summary>A scenery object by its kind (<see cref="SceneryTable.KindOf"/>): landforms here, the rest in <see cref="Growth"/>.</summary>
    internal static void Scenery(Kit kit, string kind, string id)
    {
        switch (kind)
        {
            case "mountain":
                Peaks(kit, Paint.Rock, 0.7f, 1.5f, snow: true);
                break;
            case "volcano":
                Peaks(kit, new Color(0.32f, 0.24f, 0.2f), 0.6f, 1.6f, snow: false);
                var top = kit.Mid + new Vector3(0, 1.95f, 0);
                kit.Cone(0.32f, 0.12f, top, new Color(0.18f, 0.12f, 0.1f));
                kit.Ball(0.2f, 0.08f, top + new Vector3(0, 0.12f, 0), new Color(1f, 0.45f, 0.1f));
                break;
            case "ice-ridge":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var n = kit.Noise(dx, dy, 5);
                    kit.Add(ModelShape.Pyramid, new Vector3(0.45f, 0.6f + (0.6f * n), 0), new Vector3(dx, 0.3f + (0.3f * n), dy) + kit.Jitter(dx, dy, 0.12f), new Color(0.8f, 0.88f, 0.96f).Darkened(0.12f * n), new Vector3(0, 40 * n, 6));
                }

                break;
            case "dune":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.75f, 0.25f + (0.2f * kit.Noise(dx, dy, 6)), new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.15f), new Color(0.86f, 0.75f, 0.5f));
                }

                break;
            case "pillars":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var height = 1.1f + (0.6f * kit.Noise(dx, dy, 7));
                    kit.Cyl(0.24f, height, new Vector3(dx, 0, dy), new Color(0.48f, 0.45f, 0.5f));
                    kit.Box(new Vector3(0.56f, 0.1f, 0.56f), new Vector3(dx, height, dy), new Color(0.42f, 0.4f, 0.45f));
                }

                break;
            case "crater":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy);
                    if (kit.IsEdge(dx, dy))
                    {
                        kit.Ball(0.6f, 0.3f, at, new Color(0.36f, 0.3f, 0.25f));
                    }
                    else
                    {
                        kit.Cyl(0.62f, 0.03f, at, new Color(0.16f, 0.13f, 0.11f));
                    }
                }

                break;
            case "lake" or "pond":
                Water(kit, new Color(0.2f, 0.42f, 0.7f));
                break;
            case "mire":
                Water(kit, new Color(0.26f, 0.32f, 0.18f));
                foreach (var (dx, dy) in kit.Blocked)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        kit.Cyl(0.02f, 0.35f, new Vector3(dx, 0, dy) + kit.Jitter(dx + (7 * i), dy, 0.4f), new Color(0.45f, 0.42f, 0.22f));
                    }
                }

                break;
            default:
                Growth(kit, kind, id);
                break;
        }
    }

    /// <summary>Scenery that grows: trees, forests, bushes, mushrooms, flowers.</summary>
    private static void Growth(Kit kit, string kind, string id)
    {
        switch (kind)
        {
            case "forest":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    Tree(kit, new Vector3(dx - 0.2f, 0, dy - 0.15f) + kit.Jitter(dx, dy, 0.1f), 0.8f + (0.4f * kit.Noise(dx, dy, 8)), pine: kit.Noise(dx, dy, 9) < 0.6f);
                    Tree(kit, new Vector3(dx + 0.25f, 0, dy + 0.2f) + kit.Jitter(dy, dx, 0.1f), 0.6f + (0.3f * kit.Noise(dy, dx, 8)), pine: kit.Noise(dy, dx, 9) < 0.6f);
                }

                break;
            case "tree":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    Tree(kit, new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.12f), 0.9f + (0.3f * kit.Noise(dx, dy, 8)), pine: id.Contains("pine", StringComparison.Ordinal) || kit.Noise(dx, dy, 9) < 0.4f);
                }

                break;
            case "dead-tree":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.1f);
                    var bark = new Color(0.38f, 0.33f, 0.28f);
                    kit.Add(ModelShape.Cone, new Vector3(0.09f, 1.0f, 0), at + new Vector3(0, 0.5f, 0), bark, new Vector3(0, 0, 4));
                    kit.Add(ModelShape.Box, new Vector3(0.04f, 0.45f, 0.04f), at + new Vector3(0.12f, 0.62f, 0), bark, new Vector3(0, 0, -45));
                    kit.Add(ModelShape.Box, new Vector3(0.04f, 0.35f, 0.04f), at + new Vector3(-0.1f, 0.5f, 0.02f), bark, new Vector3(0, 30, 50));
                }

                break;
            case "bush":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        kit.Ball(0.22f + (0.08f * kit.Noise(dx, dy, i)), 0.18f, new Vector3(dx, 0.08f, dy) + kit.Jitter(dx + (5 * i), dy, 0.25f), new Color(0.22f, 0.42f, 0.2f).Lightened(0.08f * i));
                    }
                }

                break;
            case "mushrooms":
                Mushrooms(kit, kit.Mid, kit.Blocked.Count > 1 ? 0.55f : 0.2f, kit.Blocked.Count > 1 ? 8 : 3);
                break;
            case "flowers":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.42f, 0.05f, new Vector3(dx, 0, dy), new Color(0.3f, 0.55f, 0.25f));
                    var blooms = new[] { new Color(0.9f, 0.3f, 0.35f), new Color(0.95f, 0.85f, 0.3f), new Color(0.6f, 0.4f, 0.9f), Colors.White };
                    for (var i = 0; i < 5; i++)
                    {
                        kit.Ball(0.06f, 0, new Vector3(dx, 0.08f, dy) + kit.Jitter(dx + (3 * i), dy + i, 0.3f), blooms[i % blooms.Length]);
                    }
                }

                break;
            default:
                Remains(kit, kind);
                break;
        }
    }

    /// <summary>The rest of the scenery: fissures, mounds, ruins, bones, walls, and rocks for any kind without a look of its own.</summary>
    private static void Remains(Kit kit, string kind)
    {
        switch (kind)
        {
            case "fissure":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var turn = kit.Turn(dx, dy);
                    var length = turn % 90 == 0 ? 1.1f : 1.5f;
                    kit.Add(ModelShape.Box, new Vector3(length + 0.05f, 0.04f, 0.32f), new Vector3(dx, 0.02f, dy), new Color(0.08f, 0.06f, 0.05f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(length, 0.1f, 0.12f), new Vector3(dx, 0.05f, dy) + kit.Across(turn, 0.24f), Paint.Rock.Darkened(0.1f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(length, 0.1f, 0.12f), new Vector3(dx, 0.05f, dy) - kit.Across(turn, 0.24f), Paint.Rock.Darkened(0.1f), new Vector3(0, turn, 0));
                }

                break;
            case "mound":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.72f, 0.35f + (0.15f * kit.Noise(dx, dy, 10)), new Vector3(dx, 0, dy), Paint.Earth.Lerp(new Color(0.35f, 0.45f, 0.25f), 0.4f));
                }

                break;
            case "ruins":
                Ruins(kit, Paint.Stone);
                break;
            case "bones":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy);
                    for (var i = 0; i < 4; i++)
                    {
                        kit.Add(ModelShape.Box, new Vector3(0.04f, 0.4f, 0.04f), at + new Vector3(-0.25f + (i * 0.15f), 0.15f, 0), Paint.Bone, new Vector3(0, 0, 30 - (i * 3)));
                    }

                    kit.Add(ModelShape.Cylinder, new Vector3(0.04f, 0.7f, 0), at + new Vector3(0, 0.05f, 0.05f), Paint.Bone, new Vector3(0, 0, 90));
                    kit.Ball(0.13f, 0.11f, at + new Vector3(0.38f, 0.1f, 0.15f), Paint.Bone);
                }

                break;
            case "wall":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var turn = kit.Turn(dx, dy);
                    var length = turn % 90 == 0 ? 1.0f : 1.42f;
                    kit.Add(ModelShape.Box, new Vector3(length, 0.6f, 0.26f), new Vector3(dx, 0.3f, dy), Paint.Stone, new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(0.2f, 0.14f, 0.28f), new Vector3(dx, 0.67f, dy) + kit.Along(turn, 0.25f), Paint.Stone.Darkened(0.05f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(0.2f, 0.14f, 0.28f), new Vector3(dx, 0.67f, dy) - kit.Along(turn, 0.25f), Paint.Stone.Darkened(0.05f), new Vector3(0, turn, 0));
                }

                break;
            default: // rocks, and any kind without a look of its own
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var n = kit.Noise(dx, dy, 11);
                    kit.Ball(0.4f + (0.12f * n), 0.3f + (0.15f * n), new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.1f), Paint.Rock.Lightened(0.1f * n));
                    kit.Ball(0.22f, 0.16f, new Vector3(dx + 0.3f, 0, dy + 0.25f) + kit.Jitter(dy, dx, 0.08f), Paint.Rock.Darkened(0.08f));
                }

                break;
        }
    }

    /// <summary>A range of peaks, the highest in the middle of the footprint; the tallest snow-capped.</summary>
    private static void Peaks(Kit kit, Color rock, float low, float rise, bool snow)
    {
        var reach = kit.Blocked.Max(c => (new Vector3(c.Dx, 0, c.Dy) - kit.Mid).Length()) + 0.5f;
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.15f);
            var n = kit.Noise(dx, dy, 12);
            var height = low + (rise * (1 - ((at - kit.Mid).Length() / reach))) + (0.3f * n);
            var radius = 0.7f + (0.15f * n);
            kit.Cone(radius, height, at, rock.Lightened(0.1f * (n - 0.5f)));
            if (snow && height > 1.3f)
            {
                kit.Cone(radius * 0.36f, height * 0.36f, at + new Vector3(0, height * 0.64f, 0), new Color(0.92f, 0.93f, 0.95f));
            }
        }
    }

    /// <summary>Water over the footprint, a disc a tile, with a sandy edge round the shore tiles.</summary>
    private static void Water(Kit kit, Color water)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy);
            if (kit.IsEdge(dx, dy))
            {
                kit.Cyl(0.8f, 0.03f, at, new Color(0.62f, 0.56f, 0.4f));
            }

            kit.Cyl(0.72f, 0.05f, at + new Vector3(0, 0.01f, 0), water);
        }
    }

    /// <summary>A tree <paramref name="height"/> high: a pine's stacked cones, or a broadleaf's round crown on its trunk.</summary>
    internal static void Tree(Kit kit, Vector3 at, float height, bool pine)
    {
        var bark = new Color(0.36f, 0.26f, 0.18f);
        if (pine)
        {
            kit.Cyl(0.06f, height * 0.3f, at, bark);
            kit.Cone(0.36f * height, 0.6f * height, at + new Vector3(0, 0.22f * height, 0), new Color(0.14f, 0.32f, 0.18f));
            kit.Cone(0.26f * height, 0.5f * height, at + new Vector3(0, 0.55f * height, 0), new Color(0.16f, 0.36f, 0.2f));
            return;
        }

        kit.Cyl(0.07f, height * 0.5f, at, bark);
        kit.Ball(0.38f * height, 0.32f * height, at + new Vector3(0, 0.72f * height, 0), new Color(0.22f, 0.44f, 0.18f));
    }

    internal static void Mushrooms(Kit kit, Vector3 at, float radius, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.Tau / count;
            var spot = at + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
            var height = 0.14f + (0.1f * kit.Noise(i, count, 13));
            kit.Cyl(0.03f, height, spot, new Color(0.9f, 0.86f, 0.78f));
            kit.Ball(0.09f, 0.05f, spot + new Vector3(0, height, 0), i % 2 == 0 ? new Color(0.75f, 0.2f, 0.15f) : new Color(0.6f, 0.45f, 0.3f));
        }
    }

    /// <summary>Broken walls round the footprint's edge, a fallen column and rubble.</summary>
    internal static void Ruins(Kit kit, Color stone)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy);
            var n = kit.Noise(dx, dy, 14);
            if (kit.IsEdge(dx, dy))
            {
                kit.Box(new Vector3(0.9f, 0.2f + (0.6f * n), 0.2f), at + new Vector3(0, 0, -0.3f), stone.Darkened(0.1f * n));
            }

            if (n > 0.6f)
            {
                kit.Add(ModelShape.Cylinder, new Vector3(0.12f, 0.8f, 0), at + new Vector3(0, 0.12f, 0.1f), Paint.Marble.Darkened(0.2f), new Vector3(0, 30, 90));
            }
            else
            {
                kit.Ball(0.18f, 0.12f, at + kit.Jitter(dx, dy, 0.3f), stone.Darkened(0.15f));
            }
        }
    }
}
