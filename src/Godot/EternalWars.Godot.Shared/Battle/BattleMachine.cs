using EternalWars.Core.Domain.Battles;
using EternalWars.Godot.Shared.Art;
using Godot;
using static EternalWars.Godot.Shared.Art.FigurePaint;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One fixed surface and one moving surface for the weapon. Local +X is downrange.</summary>
internal sealed class BattleMachine
{
    // Each kind has a fixed footprint. Pose and colours stay on the instances.
    private sealed record Kit(Mesh Frame, Mesh? Weapon, Vector3 Pivot, Vector3 Muzzle);
    private static readonly Dictionary<WarMachineKind, Kit> Kits = [];
    private readonly WarMachineKind _kind;
    private readonly MeshInstance3D _frame;
    private readonly MeshInstance3D? _weapon;
    private readonly Vector3 _pivot;
    private readonly float _scale;
    public Vector3 Muzzle { get; }

    public BattleMachine(Node3D body, WarMachineKind kind, float scale, Color wood, Color side)
    {
        _kind = kind;
        _scale = scale;
        if (!Kits.TryGetValue(kind, out var kit))
        {
            kit = Build(kind, wood);
            Kits.Add(kind, kit);
        }

        _pivot = kit.Pivot;
        Muzzle = (_pivot + kit.Muzzle) * scale;
        _frame = Instance(kit.Frame);
        if (kind == WarMachineKind.HealingTent) _frame.RotationDegrees = new Vector3(0, -38, 0);
        if (kit.Weapon is { } weapon)
        {
            _weapon = Instance(weapon);
            _weapon.Position = _pivot * scale;
        }

        MeshInstance3D Instance(Mesh mesh)
        {
            var node = new MeshInstance3D { Mesh = mesh, Scale = Vector3.One * scale };
            FigureMesh.Body(node, wood);
            FigureMesh.Side(node, side);
            body.AddChild(node);
            return node;
        }
    }

    private static Kit Build(WarMachineKind kind, Color wood)
    {
        var pivot = Vector3.Zero;
        var chassis = new List<FigurePart>();
        var moving = new List<FigurePart>();
        var muzzle = Vector3.Zero;
        if (kind == WarMachineKind.HealingTent)
        {
            Canvas(chassis);
        }
        else
        {
            Carriage(chassis, kind);
            switch (kind)
            {
                case WarMachineKind.AmmoCart:
                    Supplies(chassis);
                    break;
                case WarMachineKind.Cannon:
                    pivot = new Vector3(0, 0.39f, 0);
                    Cannon(moving);
                    muzzle = new Vector3(0.47f, 0.07f, 0);
                    break;
                case WarMachineKind.Catapult:
                    pivot = new Vector3(0, 0.48f, 0);
                    Catapult(chassis, moving);
                    muzzle = new Vector3(-0.37f, 0.19f, 0).Rotated(Vector3.Back, Throw);
                    break;
                default:
                    pivot = new Vector3(0, 0.45f, 0);
                    Bow(chassis, moving, kind == WarMachineKind.Glaivethrower);
                    muzzle = new Vector3(0.45f, 0.08f, 0);
                    break;
            }
        }

        return new Kit(FigureMesh.GeometryOf(chassis, wood, Colors.White),
            moving.Count > 0 ? FigureMesh.GeometryOf(moving, wood, Colors.White) : null, pivot, muzzle);
    }

    private const float Throw = -1.16f;

    public void Recoil(float force)
    {
        if (_weapon is null) return;
        if (_kind == WarMachineKind.Catapult)
        {
            _weapon.Rotation = Vector3.Back * (Throw * force);
        }
        else
        {
            var kick = _kind == WarMachineKind.Cannon ? 0.14f : 0.078f;
            _weapon.Position = (_pivot + (Vector3.Left * kick * force)) * _scale;
        }
    }

    public void Tint(Color colour)
    {
        FigureMesh.Body(_frame, colour);
        if (_weapon is not null) FigureMesh.Body(_weapon, colour);
    }

    private static FigurePart Box(FigurePaint paint, Vector3 size, Vector3 at, Vector3 turn = default) =>
        new(FigureShape.Box, size, at, turn, paint);

    private static FigurePart Round(FigurePaint paint, float top, float bottom, float length, Vector3 at, Vector3 turn = default) =>
        new(FigureShape.Cylinder, new Vector3(top, bottom, length), at, turn, paint);

    private static void Carriage(List<FigurePart> parts, WarMachineKind kind)
    {
        parts.Add(Box(Body, new(0.71f, 0.115f, 0.41f), new(0, 0.20f, 0)));
        foreach (var s in new[] { -1, 1 })
        {
            parts.Add(Box(Wood, new(0.81f, 0.10f, 0.062f), new(0, 0.245f, s * 0.20f)));
            parts.Add(Box(FigurePaint.Side, new(0.17f, 0.12f, 0.065f), new(-0.22f, 0.28f, s * 0.21f)));
            var cart = kind == WarMachineKind.AmmoCart;
            var radius = cart ? 0.244f : 0.147f;
            foreach (var x in cart ? new[] { -0.07f } : new[] { -0.25f, 0.25f })
            {
                var place = new Vector3(x, radius, s * 0.27f);
                parts.Add(Round(Trim, radius, radius, 0.093f, place, new(90, 0, 0)));
                parts.Add(Round(Body, radius * 0.82f, radius * 0.82f, 0.104f, place, new(90, 0, 0)));
                parts.Add(Round(Gold, 0.054f, 0.054f, 0.136f, place, new(90, 0, 0)));
            }
        }
    }

    private static void Bow(List<FigurePart> frame, List<FigurePart> arm, bool glaive)
    {
        frame.Add(Round(Trim, 0.085f, 0.14f, 0.22f, new(0, 0.34f, 0)));
        arm.Add(Box(Body, new(0.79f, 0.105f, 0.145f), default));
        arm.Add(Box(FigurePaint.Side, new(0.21f, 0.12f, 0.16f), new(-0.27f, 0, 0)));
        foreach (var s in new[] { -1, 1 })
        {
            arm.Add(Box(glaive ? Metal : Wood, new(0.09f, 0.078f, 0.31f), new(0.23f, 0, s * 0.135f), new(0, -s * 24, 0)));
            arm.Add(Box(glaive ? Metal : Body, new(0.064f, 0.062f, 0.23f), new(0.085f, 0, s * 0.36f), new(0, -s * 46, 0)));
            arm.Add(Box(Bone, new(0.019f, 0.019f, 0.54f), new(-0.16f, 0.036f, s * 0.22f), new(0, s * 36, 0)));
            arm.Add(Round(Gold, 0.048f, 0.048f, 0.095f, new(0, 0, s * 0.44f)));
        }

        arm.Add(Box(Bone, new(0.72f, 0.03f, 0.03f), new(0.035f, 0.08f, 0)));
        arm.Add(Round(Metal, 0, 0.059f, 0.145f, new(0.41f, 0.08f, 0), new(0, 0, -90)));
        if (glaive)
        {
            Blades(arm, new(0.24f, 0.10f, 0));
        }
    }

    public static void Blades(List<FigurePart> parts, Vector3 center)
    {
        for (var i = 0; i < 3; i++)
        {
            var a = i * 120;
            var tip = new Vector3(0.135f, 0, 0).Rotated(Vector3.Up, Mathf.DegToRad(a));
            parts.Add(Box(Metal, new(0.25f, 0.036f, 0.085f), center + tip, new(0, a + 25, 0)));
        }

        parts.Add(Round(FigurePaint.Side, 0.04f, 0.09f, 0.085f, center));
    }

    private static void Cannon(List<FigurePart> parts)
    {
        var axis = new Vector3(0, 0, -81);
        var along = Vector3.Right.Rotated(Vector3.Back, Mathf.DegToRad(9));
        parts.Add(Round(Body, 0.116f, 0.157f, 0.74f, along * 0.06f, axis));
        foreach (var x in new[] { -0.29f, -0.12f, 0.19f, 0.41f })
        {
            var radius = x < 0 ? 0.17f : 0.143f;
            parts.Add(Round(x is -0.12f or 0.19f ? Trim : Gold, radius, radius, 0.063f, along * x, axis));
        }

        parts.Add(Round(Trim, 0.098f, 0.098f, 0.016f, along * 0.445f, axis));
        parts.Add(Round(Gold, 0.042f, 0.062f, 0.08f, along * -0.35f, axis));
    }

    private static void Catapult(List<FigurePart> frame, List<FigurePart> arm)
    {
        foreach (var s in new[] { -1, 1 })
        {
            foreach (var end in new[] { -1, 1 })
            {
                frame.Add(Box(Body, new(0.068f, 0.36f, 0.072f), new(end * 0.105f, 0.373f, s * 0.168f), new(0, 0, end * 41)));
            }
        }

        frame.Add(Round(Gold, 0.06f, 0.06f, 0.49f, new(0, 0.48f, 0), new(90, 0, 0)));
        arm.Add(Box(Wood, new(0.72f, 0.079f, 0.09f), new(-0.043f, 0.018f, 0), new(0, 0, -23)));
        arm.Add(Round(Body, 0.15f, 0.078f, 0.11f, new(-0.37f, 0.16f, 0), new(0, 0, -23)));
        arm.Add(Box(Metal, new(0.14f, 0.13f, 0.17f), new(0.25f, -0.11f, 0)));
    }

    private static void Supplies(List<FigurePart> parts)
    {
        foreach (var s in new[] { -1, 1 })
        {
            parts.Add(Box(Wood, new(0.46f, 0.062f, 0.059f), new(0.29f, 0.15f, s * 0.146f), new(0, 0, -18)));
            parts.Add(Box(Body, new(0.61f, 0.23f, 0.056f), new(-0.06f, 0.33f, s * 0.20f)));
            parts.Add(Box(Body, new(0.06f, 0.23f, 0.43f), new(-0.06f + (s * 0.29f), 0.33f, 0)));
        }

        for (var i = -1; i <= 1; i++)
        {
            var x = (0.18f * i) - 0.06f;
            parts.Add(Round(Gold, 0.089f, 0.06f, 0.21f, new(x, 0.41f, 0)));
            for (var j = -1; j <= 1; j++)
            {
                var at = new Vector3(x, 0.59f + (0.023f * i * j), j * 0.079f);
                parts.Add(Box(Wood, new(0.03f, 0.28f, 0.032f), at, new(j * 12, 0, 0)));
                parts.Add(Box(Bone, new(0.043f, 0.092f, 0.06f), at + (Vector3.Up * 0.106f), new(j * 12, 0, 0)));
            }
        }
    }

    private static void Canvas(List<FigurePart> parts)
    {
        foreach (var s in new[] { -1, 1 })
        {
            parts.Add(Box(Bone, new(0.84f, 0.04f, 0.72f), new(0, 0.32f, s * 0.18f), new(s * 60, 0, 0)));
            parts.Add(Box(Body, new(0.042f, 0.73f, 0.036f), new(0.42f, 0.32f, s * 0.18f), new(-s * 30, 0, 0)));
            // A band of dyed canvas folds over the ridge and down both sides.
            var stripe = new Vector3(0, 0.34f, s * 0.21f);
            parts.Add(Box(FigurePaint.Side, new(0.15f, 0.015f, 0.42f), stripe, new(s * 60, 0, 0)));
            parts.Add(Box(FigurePaint.Side, new(0.40f, 0.018f, 0.14f), stripe, new(s * 60, 0, 0)));
            foreach (var x in new[] { -0.31f, 0.31f })
            {
                parts.Add(Box(Body, new(0.032f, 0.052f, 0.73f), new(x, 0.32f, s * 0.18f), new(s * 60, 0, 0)));
            }

            parts.Add(Box(Cloth, new(0.034f, 0.33f, 0.13f), new(0.39f, 0.23f, s * 0.18f), new(-s * 28, 0, 0)));
        }

        parts.Add(Round(Wood, 0.023f, 0.026f, 0.84f, new(0.31f, 0.42f, 0)));
        parts.Add(Box(FigurePaint.Side, new(0.28f, 0.15f, 0.032f), new(0.17f, 0.76f, 0)));
        parts.Add(Box(Gold, new(0.82f, 0.035f, 0.054f), new(0, 0.64f, 0)));
    }
}
