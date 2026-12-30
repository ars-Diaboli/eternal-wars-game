using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

// Short runs of grave railings or stock pens on the lower slopes. At 1440p each
// 24 m frontage spans 160–260 px. Allow 1,500 triangles per yard, one batch per town.
internal static class TownYards
{
    public static void Dress(Node3D root, string town, TownLanes lanes)
    {
        if (town is not (TownIds.Necropolis or TownIds.Stronghold)) return;
        bool crypt = town == TownIds.Necropolis;
        var mesh = new RelicMesh();
        var post = new Color(crypt ? "52505a" : "8d5532");
        var trim = new Color(crypt ? "827e79" : "bc864d");
        var rail = new Color(crypt ? "393746" : "59331f");
        if (crypt)
        {
            Yard(-19, -108, .29f);
            Yard(45, -112, -.41f);
            Yard(23, -12, -.18f);
        }
        else
        {
            Yard(-56, -144, -.4f);
            Yard(48, -104, .31f);
            Yard(-27, -16, -.18f);
        }
        root.AddChild(new MeshInstance3D { Name = crypt ? "Churchyards" : "StockPens", Mesh = mesh.Finish() });

        void Yard(float x, float z, float yaw)
        {
            var along = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
            Vector3? previous = null;
            for (int i = -4; i <= 4; i++)
            {
                var p = new Vector2(x, z) + along * (3 * i);
                if (i == 0 || !lanes.Clear(p, 1.65f))
                {
                    previous = null;
                    continue;
                }
                var foot = new Vector3(p.X, lanes.Height(p.X, p.Y), p.Y);
                // Omit an isolated post if the lane cuts off both rail runs.
                if (previous is null && (i is -1 or 4 || !lanes.Clear(p + along * 3, 1.65f))) continue;
                bool gate = Math.Abs(i) == 1;
                float height = gate ? 4.4f : 2.4f + .24f * Mathf.Cos(i * 5 + x);
                float width = gate ? 1.12f : .52f;
                mesh.Block(foot + Vector3.Up * (height * .5f - .35f), new(width, height + .7f, width), post, yaw);
                mesh.Block(foot + Vector3.Up * height, new(width * 1.19f, .32f, width * 1.19f), trim, yaw);
                mesh.Block(foot + Vector3.Up * (height + .62f), new(width, 1, width), post, yaw, taper: .08f);
                if (previous is { } start)
                {
                    var rise = foot.Y - start.Y;
                    float angle = Mathf.Atan2(rise, 3);
                    for (int j = 0; j < 2; j++)
                        mesh.Block((start + foot) * .5f + Vector3.Up * (.62f + j * 1.14f),
                            new(foot.DistanceTo(start), crypt ? .14f : .32f, .19f), rail, yaw, angle, 1);
                    for (int j = 1; j <= 5; j++)
                    {
                        var at = start.Lerp(foot, j / 6f);
                        float h = crypt ? 2.13f : 1.53f + .6f * Mathf.Cos(i * j);
                        mesh.Block(at + Vector3.Up * (h * .5f - .24f), new(crypt ? .12f : .35f, h + .48f, .14f),
                            crypt ? rail : post, yaw, taper: crypt ? .87f : .53f);
                        if (crypt)
                            mesh.Block(at + Vector3.Up * (h + .16f), new(.26f, .42f, .26f), trim, yaw, taper: .07f);
                    }
                }
                previous = foot;
                if (!crypt || gate) continue;
                var grave = p + along.Orthogonal() * (3.8f + .83f * Mathf.Sin(i * x));
                if (!lanes.Clear(grave, 1.65f)) continue;
                var basePoint = new Vector3(grave.X, lanes.Height(grave.X, grave.Y), grave.Y);
                mesh.Block(basePoint + Vector3.Up * 1.22f, new(1.7f, 3.2f, .68f), post, yaw, .09f * i, 1.08f);
                mesh.Block(basePoint + Vector3.Up * 2.86f, new(2.15f, .6f, .93f), trim, yaw, taper: .55f);
            }
        }
    }
}
