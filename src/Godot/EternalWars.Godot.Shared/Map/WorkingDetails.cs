using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal static class WorkingDetails
{
    // Match the rock surface once per shared mesh. Prefer a central ledge above the foot.
    public static Vector3 Lip(SceneryModel model)
    {
        var centre = model.Bounds.GetCenter();
        var best = float.MinValue;
        var lip = centre;
        foreach (var (mesh, transform) in model.Parts)
        {
            for (var i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                using var arrays = mesh.SurfaceGetArrays(i);
                foreach (var vertex in arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var p = transform * vertex;
                    var score = p.Z - (.62f * Math.Abs(p.X - centre.X)) - (1.35f * Math.Abs(p.Y - centre.Y));
                    if (score > best) (best, lip) = (score, p);
                }
            }
        }

        return lip;
    }

    public static Mesh Create(SiteMechanism kind, Material material)
    {
        var m = new RelicMesh();
        var metal = new Color("5e5147");
        var wood = new Color("945931");
        switch (kind)
        {
            case SiteMechanism.Hammer:
                // The factory's open left bay. The ram and the bellows share the same crank.
                m.Block(new(-.74f, .22f, .13f), new(.32f, .44f, .21f), metal);
                m.Block(new(-.74f, .46f, .13f), new(.44f, .06f, .22f), new Color("aba09a"));
                m.Block(new(-1.04f, .52f, .13f), new(.115f, 1.04f, .136f), wood);
                m.Block(new(-.89f, 1.01f, .13f), new(.43f, .097f, .15f), wood);
                m.Group = new(1, 0);
                m.Block(new(-.74f, .81f, .13f), new(.076f, .52f, .075f), metal);
                m.Block(new(-.74f, .59f, .13f), new(.215f, .188f, .191f), metal.Lightened(.11f));
                for (var i = 0; i < 5; i++)
                {
                    m.Group = new(2, i / 5f);
                    m.Block(new(-1.18f, .40f + (.046f * i), .14f), new(.19f, .049f, .23f),
                        i % 2 == 0 ? wood : metal);
                }
                m.Group = new(3, 0);
                m.Block(new(-.74f, .505f, .13f), new(.31f, .033f, .07f), new Color("ff993b"));
                break;
            case SiteMechanism.Beacon:
                // A small lantern on the seaward dome. Its copper hood shields the ground.
                m.Block(new(-.414f, 1.413f, -.414f), new(.235f, .063f, .235f), metal);
                m.Block(new(-.414f, 1.64f, -.414f), new(.285f, .132f, .285f), new Color("836047"), .785f, 0, .13f);
                m.Group = new(3, 0);
                m.Block(new(-.414f, 1.51f, -.414f), new(.136f, .155f, .136f), new Color("ffce79"));
                m.Group = new(4, 0);
                m.Fan(new Color("ffe6ac"));
                break;
            case SiteMechanism.Thaw:
                for (var i = -2; i <= 2; i++)
                {
                    var length = i == 0 ? .30f : .127f + (.034f * (i + 2));
                    m.Block(new(.059f * i, -.39f * length, -.018f), new(.008f, length, .019f),
                        new Color("b0d6ed"), 0, .03f * i, 5f);
                }
                m.Group = new(5, 0);
                m.Block(new(0, -.27f, .012f), new(.029f, .042f, .028f), new Color("b9edff"));
                break;
            case SiteMechanism.Scree:
            case SiteMechanism.Litter:
                for (var i = 0; i < 4; i++)
                {
                    var rock = kind == SiteMechanism.Scree;
                    m.Group = new(rock ? 6 : 7, i / 4f);
                    m.Block(Vector3.Zero, rock ? new(.104f - (.013f * i), .068f, .086f) : new(.086f, .012f, .037f),
                        (rock ? new Color("867968") : new Color("b79751")).Darkened(.057f * i), i, i, .57f);
                }
                break;
            case SiteMechanism.Reclamation:
                for (var i = 0; i < 22; i++)
                {
                    var z = .72f - (.19f * (i % 5));
                    var x = (i % 2 == 0 ? -1 : 1) * (1.08f + (.19f * Mathf.Cos(i * 2.4f)));
                    var h = .21f + (.095f * (i % 4));
                    m.Group = new(8, i / 22f);
                    m.Block(new(x, .35f * h, z), new(.103f, h, .126f), new Color("637439").Darkened(.056f * (i % 5)),
                        i, .55f * Mathf.Cos(i), .28f);
                    m.Block(new(x + .032f, .26f * h, z), new(.09f, .71f * h, .15f), new Color("778243"),
                        i, -.73f * Mathf.Cos(i), .2f);
                }
                break;
        }

        var mesh = (ArrayMesh)m.Finish(material);
        mesh.CustomAabb = mesh.GetAabb().Grow(kind == SiteMechanism.Beacon ? 2f : 1.4f);
        return mesh;
    }
}
