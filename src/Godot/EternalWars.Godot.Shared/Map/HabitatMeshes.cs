using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Low, broken silhouettes for the open ground. Each form, including its outlying chips, is a single shared mesh.</summary>
internal sealed class HabitatMeshes
{
    private static readonly StandardMaterial3D Finish = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        Roughness = 0.91f,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];

    public static Mesh Create(LocalDetail detail)
    {
        var piece = new HabitatMeshes();
        switch (detail)
        {
            case LocalDetail.DesertBloom: piece.Blooms(false); break;
            case LocalDetail.ThornPods: piece.Thorns(); break;
            case LocalDetail.ShellDrift: piece.Shells(); break;
            case LocalDetail.Kelp: piece.Kelp(); break;
            case LocalDetail.SnowStems: piece.SnowStems(); break;
            case LocalDetail.FrostBush: piece.FrostBush(); break;
            case LocalDetail.Rime: piece.Rime(); break;
            case LocalDetail.FrozenShale: piece.FrozenShale(); break;
            case LocalDetail.Cinders: piece.Cinders(); break;
            case LocalDetail.CharredRoot: piece.CharredRoot(); break;
            case LocalDetail.WidowFlower: piece.Blooms(true); break;
            case LocalDetail.GhostFungus: piece.GhostFungus(); break;
            case LocalDetail.CaveShelf: piece.CaveShelf(); break;
            case LocalDetail.Calcite: piece.Calcite(); break;
            case LocalDetail.ClayFlakes: piece.ClayFlakes(); break;
            case LocalDetail.Husk: piece.Husk(); break;
            case LocalDetail.RustSeam: piece.RustSeam(); break;
            case LocalDetail.PitSplinters: piece.PitSplinters(); break;
            case LocalDetail.FrozenReeds: piece.Stalks(true); break;
            case LocalDetail.SootGrass: piece.Stalks(false); break;
            case LocalDetail.AshRosette: piece.AshRosette(); break;
            case LocalDetail.CaveMoss: piece.CaveMoss(); break;
            case LocalDetail.Crowberry: piece.Berries(false); break;
            case LocalDetail.WinterBerries: piece.Berries(true); break;
            default: throw new ArgumentOutOfRangeException(nameof(detail));
        }

        return piece.ToMesh(detail);
    }

    private void Stalks(bool frozen)
    {
        var stem = new Color(frozen ? "827a61" : "544833");
        var tip = new Color(frozen ? "c1dada" : "afa06a");
        for (var i = 0; i < 13; i++)
        {
            var axis = Direction(i * 2.4f);
            var root = axis * (0.023f + 0.014f * (i % 5));
            var end = root + axis * (frozen ? 0.06f : 0.102f)
                + Vector3.Up * ((frozen ? 0.145f : 0.051f) + 0.024f * (i % 4));
            Leaf(root, end, frozen ? 0.009f : 0.016f, frozen ? 0.013f : 0.058f, stem.Lerp(tip, (i % 4) * 0.18f));
            if (i % 4 == 0)
            {
                Twig(end, end + Vector3.Up * 0.049f + axis * 0.021f, 0.014f, 0.007f, tip);
            }
        }
    }

    private void AshRosette()
    {
        // Shrivelled outer leaves around a paler, pointed centre.
        for (var i = 0; i < 18; i++)
        {
            var age = i / 18f;
            var axis = Direction(i * 2.4f);
            var tip = axis * (0.054f + age * 0.145f) + Vector3.Up * (0.162f - age * 0.15f);
            Leaf(axis * 0.015f, tip, 0.032f, 0.041f, new Color("b19569").Lerp(new Color("57423e"), age));
        }
    }

    private void CaveMoss()
    {
        for (var i = 0; i < 6; i++)
        {
            var axis = Direction(i * 2.4f);
            var foot = axis * (i * 0.029f);
            Chip(foot, 0.094f, 0.065f, 0.051f, i, new("203e3d"), new("47715c"));
            if (i % 2 == 0)
            {
                var neck = foot + Vector3.Up * (0.139f - i * 0.012f) + axis * 0.024f;
                Twig(foot, neck, 0.012f, 0.007f, new("79927a"));
                Chip(neck, 0.034f, 0.027f, 0.019f, i, new("588679"), new("91b59b"));
            }
        }
    }

    private void Berries(bool winter)
    {
        var leaf = new Color(winter ? "739086" : "506338");
        var berry = new Color(winter ? "a83d30" : "3d3049");
        for (var i = 0; i < 5; i++)
        {
            var axis = Direction(i * 2.4f);
            var end = axis * 0.144f + Vector3.Up * (0.061f + 0.025f * (i % 3));
            Twig(Vector3.Zero, end, 0.017f, 0.007f, new("6b4c37"));
            for (var j = 0; j < 5; j++)
            {
                var basePoint = end * (0.28f + 0.16f * j);
                var reach = Direction(i * 2.4f + (j % 2 == 0 ? 0.89f : -0.89f));
                Leaf(basePoint, basePoint + reach * 0.092f + Vector3.Up * 0.022f, 0.027f, 0.025f,
                    winter && j == 2 ? new Color("d2e3e1") : leaf.Lightened(0.038f * j));
            }
            Chip(end, 0.024f, 0.024f, 0.038f, i, berry.Darkened(0.25f), berry);
        }
    }

    // Two offset rosettes with fleshy leaves in the dunes, drooping dark petals on the blighted ground.
    private void Blooms(bool cursed)
    {
        var leaf = new Color(cursed ? "503450" : "878459");
        var petal = new Color(cursed ? "893953" : "cf8059");
        Rosette(new(-0.085f, 0, 0.035f), 1f, 0);
        Rosette(new(0.111f, 0, -0.035f), 0.65f, 1.8f);
        Leaf(new(0.051f, 0, 0.03f), new(0.163f, 0.023f, 0.139f), 0.025f, 0.04f, leaf);

        void Rosette(Vector3 basePoint, float size, float angle)
        {
            var head = basePoint + (new Vector3(0.024f, 0.102f, -0.012f) * size);
            Twig(basePoint, head, 0.016f * size, 0.009f * size, leaf.Darkened(0.27f));
            for (var i = 0; i < 10; i++)
            {
                var axis = Direction(angle + (2.4f * i));
                var tip = (axis * (0.11f + (0.024f * (i % 3)))) + (Vector3.Up * (0.019f + (0.012f * (i % 4))));
                Leaf(basePoint, basePoint + (tip * size), (cursed ? 0.02f : 0.029f) * size, 0.035f * size, leaf);
            }

            for (var i = 0; i < 6; i++)
            {
                var end = (Direction(angle + (i * Mathf.Tau / 6)) * 0.073f) + (Vector3.Up * (cursed ? -0.045f : 0.023f));
                Leaf(head, head + (end * size), 0.029f * size, 0.019f * size, petal);
            }

            Chip(head, 0.022f * size, 0.02f * size, 0.024f * size, angle, petal, new(cursed ? "361f34" : "e8c479"));
        }
    }

    private void Thorns()
    {
        var wood = new Color("806146");
        Vector3 joint = new(-0.07f, 0.052f, 0.034f);
        Vector3 fork = new(0.095f, 0.071f, -0.012f);
        Twig(new(-0.21f, 0.01f, -0.047f), joint, 0.017f, 0.012f, wood);
        Twig(joint, fork, 0.013f, 0.009f, wood);
        Twig(fork, new(0.231f, 0, 0.021f), 0.01f, 0, wood);
        Twig(joint, new(-0.04f, 0.092f, 0.182f), 0.01f, 0, wood);
        Twig(fork, new(0.171f, 0.145f, -0.12f), 0.01f, 0, wood);
        for (var i = 0; i < 6; i++)
        {
            var a = joint.Lerp(fork, i / 6f);
            Twig(a, a + new Vector3(-0.036f, 0.028f, i % 2 == 0 ? 0.038f : -0.038f), 0.009f, 0, wood.Lightened(0.16f));
        }

        Pod(joint, new(-0.104f, 0.12f, -0.074f));
        Pod(fork, new(0.151f, 0.132f, 0.061f));
        Pod(new(-0.005f, 0.013f, -0.102f), new(0.072f, 0.018f, -0.144f));
    }

    private void Shells()
    {
        Fan(new(-0.141f, 0.009f, -0.041f), 0.142f, 0.036f, 0.76f, 1.94f, new("c09682"), new("eed7bc"), true);
        Fan(new(0.082f, 0.006f, 0.012f), 0.111f, 0.029f, -1.08f, 1.96f, new("ae8781"), new("ddc5bc"), true);
        Fan(new(0.143f, 0.009f, 0.098f), 0.066f, 0.024f, 2.45f, 1.56f, new("c5afa6"), new("ebe0ca"), true);
        Chip(new(-0.19f, 0, 0.056f), 0.048f, 0.023f, 0.026f, 0.72f, new("967b68"), new("cfb995"));
        Chip(new(0.184f, 0, -0.032f), 0.032f, 0.021f, 0.021f, -0.5f, new("998374"), new("ecd7c7"));
    }

    private void Kelp()
    {
        Vector3 holdfast = new(-0.193f, 0.008f, 0.028f);
        Chip(holdfast, 0.04f, 0.029f, 0.034f, -0.8f, new("392f22"), new("655536"));
        for (var i = 0; i < 5; i++)
        {
            var heading = -0.58f + (i * 0.245f);
            var axis = Direction(heading);
            var across = axis.Cross(Vector3.Up);
            var pigment = new Color(i % 2 == 0 ? "786733" : "575b2d");
            var left = holdfast;
            var right = holdfast;
            for (var j = 1; j <= 9; j++)
            {
                var wave = i + (1.25f * j);
                var length = 0.048f - (i * 0.004f);
                var mid = holdfast + (axis * (length * j)) + (across * (0.038f * MathF.Sin(wave))) +
                    (Vector3.Up * (0.026f + (0.025f * MathF.Cos(wave))));
                var rim = (across * (j == 9 ? 0.004f : 0.024f)) + (Vector3.Up * (0.009f * MathF.Sin(wave)));
                if (j > 1)
                {
                    Face(left, mid - rim, right, pigment.Darkened(0.18f));
                }

                Face(right, mid - rim, mid + rim, pigment);
                left = mid - rim;
                right = mid + rim;
            }
        }
    }

    private void SnowStems()
    {
        for (var i = 0; i < 11; i++)
        {
            var axis = Direction(i * 2.4f);
            var root = axis * new Vector3(0.125f, 0, 0.063f);
            var bend = root + (axis * 0.028f) + (Vector3.Up * (0.051f + ((i % 4) * 0.023f)));
            var ear = bend + new Vector3(0.081f, 0.058f, 0);
            Twig(root, bend, 0.011f, 0.006f, new("795d44"));
            Twig(bend, ear, 0.006f, 0, new("a7895e"));
            if (i % 3 == 0)
            {
                Leaf(bend, ear, 0.014f, 0.022f, new("c2b9a2"));
            }
        }
    }

    private void FrostBush()
    {
        for (var i = 0; i < 8; i++)
        {
            var axis = Direction(i * 2.4f);
            var elbow = (axis * 0.098f) + (Vector3.Up * (0.043f + (0.018f * (i % 4))));
            var tip = elbow + (axis * 0.093f) + (Vector3.Up * 0.097f);
            var split = elbow + (axis.Cross(Vector3.Up) * 0.079f) + (Vector3.Up * 0.083f);
            Twig(Vector3.Zero, elbow, 0.019f, 0.014f, new("554956"));
            Twig(elbow, tip, 0.015f, 0, new("8d939e"));
            Twig(elbow, split, 0.011f, 0, new("77808f"));
            Leaf(elbow, tip, 0.025f, 0.035f, new("e5eef5"));
            Leaf(elbow, split, 0.018f, 0.024f, new("bfcfdc"));
        }
    }

    private void Rime()
    {
        // Ice feathers branch at a shallow angle along a seam.
        for (var i = 0; i < 3; i++)
        {
            var axis = Direction(-0.92f + (i * 0.72f));
            var across = axis.Cross(Vector3.Up);
            Vector3 start = new(-0.179f + (i * 0.067f), 0.005f, 0);
            var reach = (axis * (0.355f - (i * 0.036f))) + (Vector3.Up * 0.02f);
            Twig(start, start + reach, 0.015f, 0, new("bbdeeb"));
            for (var j = 0; j < 11; j++)
            {
                var origin = start + (reach * (j * 0.073f));
                var rib = (axis * 0.103f) + (across * (j % 2 == 0 ? 0.072f : -0.072f));
                Leaf(origin, origin + (rib * (1f - (j * 0.041f))), 0.011f, 0.012f, new("d1f1f5"));
            }
        }
    }

    private void FrozenShale()
    {
        for (var i = 0; i < 6; i++)
        {
            var at = new Vector3(-0.18f + (0.067f * i), 0, 0.062f * MathF.Sin(i * 2.44f));
            var radius = 0.056f + (0.026f * (i % 3));
            Chip(at, radius, 0.047f, 0.052f, 0.98f, new("364e61"), new("668b9f"));
            Chip(at + new Vector3(0.012f, 0.026f, 0), radius * 0.89f, 0.04f, 0.031f, 1f, new("8cb3ca"), new("b7ddeb"));
        }
    }

    private void Cinders()
    {
        for (var i = 0; i < 10; i++)
        {
            var at = Direction(2.4f * i) * new Vector3(0.022f * i, 0, 0.012f * i);
            var radius = 0.083f - (i * 0.006f);
            Chip(at, radius, radius * 0.73f, radius * 0.85f, i, new(i % 3 == 0 ? "ab4529" : "3b2022"), new("655452"));
        }
    }

    private void CharredRoot()
    {
        Vector3 a = new(-0.201f, 0.01f, 0.045f);
        Vector3 b = new(-0.015f, 0.061f, -0.008f);
        Vector3 c = new(0.112f, 0.028f, 0.078f);
        Twig(a, b, 0.055f, 0.041f, new("483531"));
        Twig(b, c, 0.043f, 0.03f, new("352b2d"));
        Twig(c, new(0.247f, 0, 0.082f), 0.031f, 0, new("493836"));
        Twig(b, new(0.086f, 0.017f, -0.181f), 0.025f, 0, new("443633"));
        Twig(b, new(-0.06f, 0.006f, -0.164f), 0.019f, 0, new("72554a"));
        Twig(c, new(0.121f, 0, 0.19f), 0.017f, 0, new("392825"));
        for (var i = 0; i < 4; i++)
        {
            Chip(a.Lerp(b, i * 0.24f), 0.019f, 0.053f, 0.04f, 0.24f, new("8b3528"), new("4b403f"));
        }
    }

    private void GhostFungus()
    {
        for (var i = 0; i < 4; i++)
        {
            var foot = Direction(i * 2.4f) * new Vector3(0.123f, 0, 0.072f);
            var cap = foot + new Vector3(0.011f, 0.047f + (0.022f * i), -0.02f);
            Twig(foot, cap, 0.017f, 0.01f, new("928d80"));
            Fan(cap, 0.042f + (0.012f * i), 0.064f, i, Mathf.Tau, new("aaa6b5"), new("797082"));
        }
    }

    private void CaveShelf()
    {
        Chip(Vector3.Zero, 0.185f, 0.086f, 0.135f, 0.12f, new("373b45"), new("576566"));
        for (var i = 0; i < 4; i++)
        {
            var foot = new Vector3(0.102f - (i * 0.062f), 0.019f + (i * 0.026f), 0.012f);
            Fan(foot, 0.166f - (i * 0.017f), 0.043f, (i % 2 == 0 ? 1.14f : -1.5f) + (i * 0.18f), 2.52f,
                new(i % 2 == 0 ? "877268" : "806157"), new("bfa587"));
        }
    }

    private void Calcite()
    {
        for (var i = 0; i < 5; i++)
        {
            var foot = new Vector3(-0.158f + (0.073f * i), 0, 0.07f * MathF.Cos(i * 2.45f));
            var rise = 0.065f + (0.022f * (i % 3));
            Chip(foot, 0.077f, 0.089f, rise, i, new("4d6467"), new("869992"));
            Chip(foot + (Vector3.Up * (rise * 0.61f)), 0.061f, 0.041f, rise * 0.52f, i, new("899f9b"), new("c0beaa"));
        }
    }

    private void ClayFlakes()
    {
        for (var i = 0; i < 8; i++)
        {
            var foot = Direction(i * 2.4f) * new Vector3(0.03f * i, 0, 0.017f * i);
            var radius = 0.094f - (i * 0.007f);
            Chip(foot, radius, radius * 0.64f, 0.033f, i, new("81452d"), new(i % 2 == 0 ? "c68552" : "dfa665"));
        }
    }

    private void Husk()
    {
        Vector3 root = new(-0.061f, 0.009f, 0.017f);
        Twig(new(-0.24f, 0.011f, -0.08f), root, 0.009f, 0.016f, new("7b4a31"));
        for (var i = 0; i < 6; i++)
        {
            var tip = root + (Direction(-1.3f + (0.47f * i)) * 0.189f) + (Vector3.Up * (0.017f + (0.02f * (i % 3))));
            Leaf(root, tip, 0.028f, 0.083f, new(i % 2 == 0 ? "875635" : "a86c40"));
        }

        Pod(new(0.124f, 0.018f, -0.15f), new(0.2f, 0.011f, -0.089f));
        Pod(new(0.202f, 0.011f, -0.045f), new(0.143f, 0.017f, 0.012f));
    }

    private void RustSeam()
    {
        for (var i = 0; i < 4; i++)
        {
            var basePoint = new Vector3(-0.12f + (i * 0.075f), 0, MathF.Sin(i * 2.3f) * 0.07f);
            var depth = 0.153f - (0.019f * i);
            Chip(basePoint, 0.051f, depth, 0.061f, 0.46f, new("2b2227"), new("584547"));
            Chip(basePoint + (Vector3.Up * 0.035f), 0.036f, depth * 0.84f, 0.05f, 0.39f, new("8f5133"), new("aa724b"));
            Chip(basePoint + (Vector3.Up * 0.064f), 0.028f, depth * 0.67f, 0.04f, 0.28f, new("493438"), new("555357"));
        }
    }

    private void PitSplinters()
    {
        for (var i = 0; i < 5; i++)
        {
            var basePoint = new Vector3(-0.146f + (i * 0.055f), 0.018f, MathF.Sin(i * 2.9f) * 0.111f);
            var axis = Direction(0.24f + (0.7f * MathF.Sin(i * 3.8f)));
            var split = basePoint + (axis * (0.151f - (i * 0.023f))) + (Vector3.Up * 0.026f);
            Twig(basePoint, split, 0.025f, 0.017f, new("715343"));
            Twig(split, split + (axis * 0.088f), 0.015f, 0, new("9e8059"));
            Twig(split, split + (axis * 0.052f) + new Vector3(0, 0.027f, -0.026f), 0.011f, 0, new("846145"));
            Chip(basePoint, 0.037f, 0.049f, 0.047f, i, new("25252e"), new("4a4b51"));
        }
    }

    private static Vector3 Direction(float angle) => new(MathF.Cos(angle), 0, MathF.Sin(angle));

    private void Pod(Vector3 root, Vector3 tip)
    {
        var waist = root.Lerp(tip, 0.62f);
        Twig(root, waist, 0.006f, 0.027f, new("774b31"));
        Twig(waist, tip, 0.027f, 0, new("ab7744"));
    }

    // Narrow stems have a triangular section and taper to a point where the branch ends.
    private void Twig(Vector3 root, Vector3 tip, float thick, float thin, Color wood)
    {
        var axis = (tip - root).Normalized();
        var side = axis.Cross(Vector3.Up).Normalized();
        var up = side.Cross(axis);
        Vector3 Corner(int i) => i switch
        {
            1 => (side * 0.866f) - (up * 0.5f),
            2 => (-side * 0.866f) - (up * 0.5f),
            _ => up,
        };
        for (var i = 0; i < 3; i++)
        {
            var a = Corner(i);
            var b = Corner(i + 1);
            var colour = wood.Darkened(i == 1 ? 0.29f : i * 0.047f);
            Face(root + (a * thick), tip + (a * thin), root + (b * thick), colour);
            if (thin > 0)
            {
                Face(root + (b * thick), tip + (a * thin), tip + (b * thin), colour);
            }
        }

        Face(root + (up * thick), root + (Corner(1) * thick), root + (Corner(2) * thick), wood.Darkened(0.27f));
        if (thin > 0)
        {
            Face(tip + (up * thin), tip + (Corner(2) * thin), tip + (Corner(1) * thin), wood.Lightened(0.08f));
        }
    }

    private void Leaf(Vector3 root, Vector3 tip, float width, float arch, Color blade)
    {
        var mid = root.Lerp(tip, 0.55f) + (Vector3.Up * arch);
        var side = (tip - root).Cross(Vector3.Up).Normalized() * width;
        var ridge = mid + (Vector3.Up * (0.56f * width));
        Face(root, mid - side, ridge, blade.Darkened(0.26f));
        Face(root, ridge, mid + side, blade.Darkened(0.14f));
        Face(ridge, mid - side, tip, blade);
        Face(mid + side, ridge, tip, blade.Lightened(0.09f));
    }

    // A fluted rib across a shell, or a dark mantle with a pale rolled lip on a bracket fungus.
    private void Fan(Vector3 root, float radius, float height, float turn, float arc, Color body, Color rim, bool ribbed = false)
    {
        const int steps = 8;
        var centre = root + (Vector3.Up * (ribbed ? 0.003f : height));
        Vector3 middle = default;
        Vector3 outer = default;
        Vector3 edge = default;
        for (var i = 0; i <= steps; i++)
        {
            var angle = turn + (arc * ((i / (float)steps) - 0.5f));
            var arch = ribbed ? MathF.Sin(i * Mathf.Pi / steps) : 0.63f;
            var ripple = i % 2 == 0 ? 1f : 0.9f;
            var spoke = Direction(angle) * radius * ripple;
            var waist = root + (spoke * 0.66f) + (Vector3.Up * (height * arch * ripple));
            var lip = root + (spoke * 0.92f) + (Vector3.Up * (height * 0.32f));
            var end = root + spoke;
            if (i > 0)
            {
                var colour = i % 2 == 0 ? body : body.Lightened(ribbed ? 0.23f : 0.07f);
                Face(centre, middle, waist, colour.Darkened(0.12f));
                Face(middle, outer, lip, colour);
                Face(middle, lip, waist, colour);
                Face(outer, edge, end, rim);
                Face(outer, end, lip, rim);
            }

            (middle, outer, edge) = (waist, lip, end);
        }
    }

    // Offset bevels keep each flake asymmetrical. An open underside seats into the ground or the layer below.
    private void Chip(Vector3 foot, float radius, float depth, float height, float angle, Color stone, Color cap)
    {
        var axis = Direction(angle) * radius;
        var across = Direction(angle + (Mathf.Pi / 2)) * depth;
        var up = Vector3.Up * height;
        var peak = foot + (axis * 0.19f) + (across * 0.12f) + up;
        ReadOnlySpan<Vector2> rim = [new(1f, 0.28f), new(-0.15f, 1f), new(-0.93f, 0.45f), new(-0.71f, -0.83f), new(0.51f, -0.92f)];
        var lower = foot + (axis * rim[^1].X) + (across * rim[^1].Y);
        var upper = foot.Lerp(lower, 0.74f) + (up * 0.65f);
        for (var i = 0; i < rim.Length; i++)
        {
            var corner = foot + (axis * rim[i].X) + (across * rim[i].Y);
            var bevel = foot.Lerp(corner, 0.74f) + (up * (0.65f + (0.087f * MathF.Sin(i * Mathf.Pi / 2))));
            Face(lower, corner, upper, stone.Darkened(0.14f));
            Face(upper, corner, bevel, stone);
            Face(peak, upper, bevel, cap.Darkened(0.042f * (i % 3)));
            (lower, upper) = (corner, bevel);
        }
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Color colour)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        _points.AddRange([a, b, c]);
        _normals.AddRange([normal, normal, normal]);
        _colours.AddRange([colour, colour, colour]);
    }

    private Mesh ToMesh(LocalDetail detail)
    {
        var bounds = new Aabb(_points[0], Vector3.Zero);
        foreach (var point in _points)
        {
            bounds = bounds.Expand(point);
        }

        var span = Math.Max(bounds.Size.X, bounds.Size.Z);
        var limit = detail >= LocalDetail.FrozenReeds ? 256 : 999;
        if (_points.Count > limit * 3 || !bounds.Size.IsFinite() || span is < 0.1f or > 0.65f || bounds.Size.Y is <= 0 or > 0.34f)
        {
            throw new InvalidOperationException($"Invalid ground detail {detail}, {_points.Count / 3} triangles, bounds {bounds}.");
        }

        var centre = bounds.Position + (bounds.Size * new Vector3(0.5f, 0, 0.5f));
        var scale = Math.Clamp(span, 0.28f, 0.55f) / span;
        for (var i = 0; i < _points.Count; i++)
        {
            _points[i] = (_points[i] - centre) * scale;
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
        var mesh = new ArrayMesh { ResourceName = detail.ToString() };
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, Finish);
        return mesh;
    }
}
