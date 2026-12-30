using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Ivory flower clusters on Sylvan's two sacred trees. At 1440p allow
/// 3,850 triangles on the Elder Grove's 185 × 160 px crown and 680 on the
/// Heartwood's 72 × 60 px sprays. Each tree uses one surface.</summary>
internal static class TownBlossoms
{
    public static void Attach(Node3D tree, bool elder)
    {
        using var flowers = new SurfaceTool();
        flowers.Begin(Mesh.PrimitiveType.Triangles);
        // Follow the live tips of tools/town_sylvan.py and town_citadels.py in
        // model space. Leave the ancient tree's broken western branches bare.
        if (elder)
        {
            for (int i = 0; i < 13; i++)
            {
                float angle = (i - 6) * .223f;
                float y = 18.279f + i * 3 % 7 * .81f;
                float x = 6.924f * Mathf.Cos(angle);
                float z = 4.144f * Mathf.Sin(angle);
                Spray(new(x + .47f * Mathf.Sin(i), y - .508f, z), 1.46f, i);
                Spray(new(.51f * x + .31f, y - .664f, .468f * z - .592f), 1.56f, i + 13);
            }
            Spray(new(1.02f, 23.19f, -.94f), 1.77f, 26);
            Spray(new(2.18f, 22.20f, .16f), 1.77f, 27);
            Spray(new(.66f, 22.16f, .92f), 1.77f, 28);
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.36f + side * .619f;
                Spray(new(side * (1.39f + .36f * Mathf.Cos(a)), 7.47f + .591f * i,
                    1.34f * Mathf.Sin(a)), .68f, i + 6 * side);
            }
        }

        using var petals = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = .86f,
        };
        flowers.SetMaterial(petals);
        tree.AddChild(new MeshInstance3D
        {
            Name = "Blossoms", Mesh = flowers.Commit(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        void Spray(Vector3 centre, float radius, int seed)
        {
            // Spiral small cupped heads over the sunward half of each leafy lobe.
            int count = elder ? 25 : 11;
            for (int i = 0; i < count; i++)
            {
                float a = 2.4f * i + seed;
                float y = .11f + .89f * i / count;
                float spread = Mathf.Sqrt(1 - y * y);
                var axis = new Vector3(Mathf.Cos(a) * spread, y, Mathf.Sin(a) * spread);
                var head = centre + axis * (radius * (.87f + .12f * Mathf.Sin(7 * a)));
                var across = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                var along = axis.Cross(across);
                float size = radius * ((elder ? .14f : .184f) + .059f * Mathf.Cos(a * 3.7f));
                var ivory = new Color("fff8e4").Lerp(new Color("a4b7aa"), .46f + .44f * Mathf.Cos(a));
                for (int k = 0; k < 5; k++)
                {
                    flowers.SetNormal(axis);
                    flowers.SetColor(new Color("9c6a22"));
                    flowers.AddVertex(head);
                    flowers.SetColor(ivory);
                    Petal(k);
                    Petal(k + 1);
                }

                void Petal(int k)
                {
                    float t = a + k * Mathf.Tau / 5;
                    var edge = across * Mathf.Cos(t) + along * Mathf.Sin(t);
                    flowers.SetNormal((axis + edge * .66f).Normalized());
                    flowers.AddVertex(head + size * (edge + axis * (.41f + .25f * Mathf.Sin(3 * t))));
                }
            }
        }
    }
}
