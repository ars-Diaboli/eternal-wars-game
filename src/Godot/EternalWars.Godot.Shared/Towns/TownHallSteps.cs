using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Town hall terrace stair and the run used to connect its foot to the street.</summary>
internal static class TownHallSteps
{
    internal static float Run(Marker3D hall) => 4 + 2 * hall.Position.Y;

    // The hall has its own terrace. Keep the stair in metres so its pitch is independent of the facade.
    internal static void Dress(Node3D plots, Marker3D hall, float depth, Color stone, Color post)
    {
        var stairs = new RelicMesh();
        var height = hall.Position.Y;
        var count = Mathf.CeilToInt(height / .24f);
        var tread = (Run(hall) - 4) / count;
        stairs.Block(new(0, height * .5f, 1.5f), new(10, height, 5), stone, taper: 1);
        for (var i = 0; i < count; i++)
        {
            var h = height * (count - i) / count;
            var z = 4 + (i + .5f) * tread;
            stairs.Block(new(0, h * .5f, z), new(9, h, tread), stone.Darkened(.065f + .065f * Mathf.Sin(i * 47.317f + Mathf.Cos(i * 1.34f) * 29)), taper: 1);
            if (i % 4 != 0) continue;
            for (var side = -1; side <= 1; side += 2)
            {
                stairs.Block(new(side * 4.65f, h * .5f, z), new(.82f, h + 1.2f, .82f), post);
            }
        }
        var front = hall.Basis.Z.Normalized();
        using var facing = TownGround.Rock();
        plots.AddChild(new MeshInstance3D
        {
            Name = "HallApproach", Mesh = stairs.Finish(facing),
            Basis = hall.Basis.Orthonormalized(),
            Position = (hall.Position with { Y = 0 }) + front * (depth * .5f),
        });
    }
}
