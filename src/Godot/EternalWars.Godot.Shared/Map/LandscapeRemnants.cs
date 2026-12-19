using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal static class LandscapeRemnants
{
    private static readonly Color Stone = new("918475");
    private static readonly Color Timber = new("795235");
    private static readonly Color Rust = new("835336");

    public static Mesh Create(Remnant kind)
    {
        var m = new RelicMesh();
        switch (kind)
        {
            case Remnant.Wash:
            case Remnant.Slide:
                DrawWash(m, kind);
                break;
            case Remnant.Paving:
            case Remnant.Procession:
                DrawPaving(m, kind);
                break;
            case Remnant.Foundation:
                DrawFoundation(m);
                break;
            case Remnant.Wagon:
                DrawWagon(m);
                break;
            case Remnant.Camp:
                DrawCamp(m);
                break;
            case Remnant.Battlefield:
                DrawBattlefield(m);
                break;
            case Remnant.Dig:
                DrawDig(m);
                break;
        }

        return m.Finish();
    }

    private static void DrawWash(RelicMesh m, Remnant kind)
    {
        // Low shingle banks, a few larger stones at the head of the slip.
        for (var i = 0; i < 21; i++)
        {
            var x = (i - 10) * .039f;
            var size = kind == Remnant.Slide ? .12f - (.008f * (i % 10)) : .052f + (.019f * (i % 3));
            var z = (.076f * Mathf.Sin(i * 1.9f)) + ((i % 2 == 0 ? 1 : -1) * (.13f + (.07f * x)));
            m.Block(new(x, .003f, z), new(size * 1.48f, size, size), kind == Remnant.Wash
                ? new Color("cda670").Darkened(.07f * (i % 4)) : Stone.Darkened(.06f * (i % 5)), i, .12f, .56f);
        }
    }

    private static void DrawPaving(RelicMesh m, Remnant kind)
    {
        for (var i = 0; i < 7; i++)
        {
            var x = ((i / 2) - 1.5f) * .20f;
            var z = i % 2 == 0 ? -.084f : .087f;
            if (i == 3 && kind == Remnant.Paving) continue;
            m.Block(new(x, -.024f + (.011f * Mathf.Cos(4 * i)), z + (.033f * Mathf.Sin(i))),
                new(.17f, .06f + (.006f * (i % 3)), .122f + (.024f * (i % 3))),
                Stone.Darkened(.043f * (i % 4)), .34f * Mathf.Cos(i), .136f * Mathf.Sin(i), .74f);
        }
        if (kind == Remnant.Procession)
        {
            foreach (var side in new[] { -.26f, .26f })
                m.Block(new(0, .026f, side), new(.13f, .16f, .13f), Stone, .12f, .11f, .6f);
        }
    }

    private static void DrawFoundation(RelicMesh m)
    {
        for (var i = 0; i < 11; i++)
        {
            var edge = i / 4;
            var x = ((i % 4) - 1.5f) * .156f;
            m.Block(new(edge == 1 ? .298f : x, .006f, edge == 1 ? x : (edge - 1) * .268f),
                new(.158f, .09f + (.025f * (i % 3)), .10f), Stone.Darkened(.05f * (i % 4)), edge * 1.57f + (i * .012f));
            if (i % 3 == 0) m.Block(new(x, .078f, -.26f), new(.13f, .046f, .108f), new Color("69703a"), i);
        }
    }

    private static void DrawWagon(RelicMesh m)
    {
        for (var i = -2; i <= 2; i++)
            m.Block(new(-.12f, .057f, i * .064f), new(.41f - (.033f * Math.Abs(i)), .047f, .054f), Timber, 0, -.19f);
        m.Block(new(-.23f, .073f, 0), new(.053f, .05f, .49f), Timber.Darkened(.26f));
        m.Block(new(.17f, .029f, -.12f), new(.37f, .038f, .04f), Timber, .3f);
        for (var i = 0; i < 12; i++)
        {
            var a = i * Mathf.Tau / 12;
            m.Block(new(.225f + (.132f * Mathf.Cos(a)), .021f, .173f + (.132f * Mathf.Sin(a))),
                new(.028f, .045f, .07f), Timber.Darkened(.13f), -a);
            if (i < 3) m.Block(new(.225f, .025f, .173f), new(.25f, .027f, .019f), Timber, 2 * a);
        }
    }

    private static void DrawCamp(RelicMesh m)
    {
        for (var i = 0; i < 10; i++)
        {
            var a = i * .6283f;
            m.Block(new(-.09f + (.162f * Mathf.Cos(a)), .017f, .162f * Mathf.Sin(a)),
                new(.096f, .076f, .091f), Stone.Darkened(.24f), i, .15f, .56f);
        }
        for (var i = 0; i < 3; i++)
            m.Block(new(-.09f, .03f, 0), new(.227f, .037f, .046f), new Color("493c32"), i);
        m.Block(new(.254f, .03f, -.11f), new(.13f, .083f, .39f), Timber, .32f);
    }

    private static void DrawBattlefield(RelicMesh m)
    {
        m.Block(new(0, .034f, -.07f), new(.74f, .034f, .035f), Timber, -.31f);
        m.Block(new(.33f, .04f, .04f), new(.12f, .033f, .078f), Rust, -.31f);
        for (var i = -2; i <= 2; i++)
            m.Block(new(-.08f, .05f, .13f + (i * .06f)), new(.35f - (.027f * i * i), .06f, .061f),
                i == 0 ? Rust : new Color("645044"), 0, .16f);
        m.Block(new(-.08f, .085f, .13f), new(.1f, .06f, .1f), Rust, .5f, 0, .52f);
    }

    private static void DrawDig(RelicMesh m)
    {
        for (var i = -2; i <= 2; i++)
            m.Block(new(.13f * i, .007f, .01f * i), new(.074f, .064f, .45f), Timber.Darkened(.2f), .04f * i);
        m.Block(new(.016f, .042f, -.143f), new(.68f, .047f, .043f), Rust);
        m.Block(new(-.12f, .037f, .137f), new(.43f, .042f, .043f), Rust, .12f);
    }

    // Only on a blocked 3x2 ruin. Rubble fills the openings so they don't read as passages.
    public static SceneryModel Aqueduct()
    {
        var m = new RelicMesh();
        var sand = new Color("dbac7e");
        for (var i = 0; i < 3; i++)
        {
            var x = (i - 1) * .94f;
            for (var j = 0; j < 5; j++)
                m.Block(new(x, .066f + (.136f * j), -.21f), new(.39f - (.027f * j), .14f, .49f - (.027f * j)),
                    sand.Darkened(.052f * ((i + j) % 4)), .02f * j);
        }
        for (var i = 0; i < 2; i++)
        {
            var x = (i - .5f) * .94f;
            for (var j = 0; j < 11; j++)
            {
                if (i == 1 && j is >= 3 and <= 6) continue;
                var a = (j + .5f) * Mathf.Pi / 11;
                m.Block(new(x + (.47f * Mathf.Cos(a)), .66f + (.47f * Mathf.Sin(a)), -.21f),
                    new(.217f, .138f, .357f), sand.Darkened(.045f * (j % 4)), 0, a);
            }
        }
        for (var i = 0; i < 7; i++)
        {
            var x = -1.05f + (.174f * i);
            m.Block(new(x, 1.21f, -.21f), new(.18f, .145f, .42f), sand.Darkened(.16f + (.035f * (i % 3))), .031f * i);
            // A recessed conduit and a ragged coping instead of a flat strip.
            m.Block(new(x, 1.304f, -.382f), new(.17f, .13f, .102f), sand.Darkened(.06f * (i % 4)), .045f * i, .06f * i);
            if (i is not (1 or 6))
                m.Block(new(x, 1.297f, -.038f), new(.179f, .106f, .097f), sand.Darkened(.11f * (i % 3)), -.02f * i);
        }
        for (var i = 0; i < 29; i++)
            m.Block(new(1.16f * Mathf.Sin(i * 5), .016f, .15f + (.5f * Mathf.Cos(i * 1.4f))),
                new(.14f + (.053f * (i % 4)), .115f + (.036f * (i % 4)), .193f), sand.Darkened(.08f * (i % 4)), i, i * .27f, .7f);
        var stone = new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>("res://shared/models/nature/256/textures/obstacle_sandstone_steps_rock_albedo.png"),
            VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .93f,
        };
        return new SceneryModel([(m.Finish(stone), new Transform3D(new Basis(Vector3.Up, .21f), Vector3.Zero))]);
    }
}
