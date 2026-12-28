using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Reusable geometry, with one flight transform per live missile. Local X follows the tangent.</summary>
internal static class BattleMissile
{
    private enum Shape { Arrow, Bolt, Shot, Stone, Glaive }
    private static readonly Dictionary<Shape, Mesh> Meshes = [];

    public static void Shoot(Tween tween, Node3D effects, Vector3 start, Vector3 end, float seconds, BattleUnitView? shooter, Vector3 aim)
    {
        var kind = shooter?.Machine;
        var shape = kind switch
        {
            WarMachineKind.Cannon => Shape.Shot,
            WarMachineKind.Catapult => Shape.Stone,
            WarMachineKind.Glaivethrower => Shape.Glaive,
            WarMachineKind.Ballista => Shape.Bolt,
            _ => Shape.Arrow,
        };
        var missile = Create(shape);
        effects.AddChild(missile);
        var delta = end - start;
        // Keep the bearing used by Launch. A hand or shoulder can sit off the missile's line of travel.
        var rise = BattleMotion.ShotRise(kind, delta.Length());
        var delay = seconds * (shooter is { Machine: null } ? 1f / 3 : 0.18f);
        tween.TweenMethod(Callable.From<float>(u =>
        {
            if (shooter is null) return;
            if (kind == WarMachineKind.Catapult) shooter.Recoil(u);
            else if (kind is null) shooter.AimShot(aim, -u, u, releasing: false);
        }), 0f, 1f, delay);
        tween.TweenCallback(Callable.From(() =>
        {
            missile.Visible = true;
            if (kind == WarMachineKind.Cannon)
            {
                BattleEffects.Burst(effects, start, new Color("ffaf52"));
            }
        }));
        tween.TweenMethod(Callable.From<float>(u =>
        {
            var tangent = delta + (Vector3.Up * (4 * rise * (1 - (2 * u))));
            var yaw = Mathf.Atan2(-tangent.Z, tangent.X);
            var pitch = Mathf.Atan2(tangent.Y, new Vector2(tangent.X, tangent.Z).Length());
            var basis = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Back, pitch);
            if (shape == Shape.Glaive) basis *= new Basis(Vector3.Up, u * Mathf.Tau * 2);
            if (shape == Shape.Bolt) basis = basis.Scaled(Vector3.One * 1.52f);
            missile.Transform = new Transform3D(basis, start + (delta * u) + (Vector3.Up * rise * BattleMotion.Arc(u)));
            if (shooter is null) return;
            if (kind is null)
            {
                var release = u;
                var brace = BattleMotion.Arc(release) * 0.6f - (1 - release);
                shooter.AimShot(aim, brace, 1 - release, releasing: true);
            }
            else shooter.Recoil(kind == WarMachineKind.Catapult ? 1 - u : BattleMotion.Arc(Math.Min(1, u * 1.8f)));
        }), 0f, 1f, seconds - delay);
        tween.TweenCallback(Callable.From(() =>
        {
            missile.QueueFree();
            shooter?.ResetPose();
        }));
    }

    private static MeshInstance3D Create(Shape shape)
    {
        var wood = new Color("9b6434");
        var steel = new Color("d3c9ae");
        MeshInstance3D node;
        if (Meshes.TryGetValue(shape, out var mesh))
        {
            node = new MeshInstance3D { Mesh = mesh };
            FigureMesh.Body(node, wood);
            FigureMesh.Side(node, steel);
        }
        else
        {
            var parts = new List<FigurePart>();
            switch (shape)
            {
                case Shape.Glaive:
                    BattleMachine.Blades(parts, Vector3.Zero);
                    break;
                case Shape.Shot:
                case Shape.Stone:
                    parts.Add(new(FigureShape.Sphere, new(shape == Shape.Shot ? 0.113f : 0.155f, 0, 0), default, default,
                        shape == Shape.Shot ? FigurePaint.Trim : FigurePaint.Metal));
                    parts.Add(new(FigureShape.Cylinder, new(0.077f, 0, 0.45f), new(-0.25f, 0, 0), new(0, 0, -90), FigurePaint.Glow));
                    break;
                default:
                    parts.Add(new(FigureShape.Box, new(0.56f, 0.038f, 0.038f), default, default, FigurePaint.Glow));
                    parts.Add(new(FigureShape.Cylinder, new(0, 0.07f, 0.18f), new(0.30f, 0, 0), new(0, 0, -90), FigurePaint.Metal));
                    parts.Add(new(FigureShape.Box, new(0.14f, 0.026f, 0.115f), new(-0.24f, 0, 0), default, FigurePaint.Bone));
                    break;
            }

            node = FigureMesh.Build(parts, 1, wood, steel);
            Meshes[shape] = node.Mesh;
        }

        node.Name = shape.ToString();
        node.Visible = false;
        node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return node;
    }
}
