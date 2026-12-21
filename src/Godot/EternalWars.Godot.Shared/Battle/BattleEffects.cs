using EternalWars.Core.Domain.Events;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Effects;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One-shot accents. An event runs against the displayed poses at playback, before its end state.</summary>
internal static class BattleEffects
{
    private enum Motif { Seal, Life, Portal, Fracture }
    private static PlaneMesh? _pulse;
    private static MultiMesh? _bolt;
    private static SphereMesh? _ember;
    private static readonly Color Amber = new("ffc275");
    private static readonly Color Violet = new("aa7bff");

    public static void Land(Node3D effects, Vector3 at, bool heavy)
    {
        Vfx.Play(effects, Vfx.Dust(new Color("ab926d")), at);
        if (heavy) Ring(effects, at, Amber, Motif.Fracture, 1.85f);
    }

    public static void Burst(Node3D effects, Vector3 at, Color tint) =>
        Vfx.Play(effects, Vfx.Burst(tint), at);

    public static void Portal(Node3D effects, Vector3 at) => Ring(effects, at, Violet, Motif.Portal, 2.1f);

    public static void Play(Node3D effects, IEvent e, BattleStage stage, Func<Core.Domain.Common.SpellId, Color> colour)
    {
        switch (e)
        {
            case BattleSpellCast { Target: { } unit } cast:
                At(unit, colour(cast.Spell), Motif.Seal);
                break;
            case BattleSpellCast { Cell: { } cell } cast:
                var at = BattleSpace.ToWorld(cell);
                Ring(effects, at, colour(cast.Spell), Motif.Seal, 2.7f);
                if (cast.Spell.Value == "chaos.meteor-shower") Meteors(effects, at);
                else Vfx.Play(effects, Vfx.Burst(colour(cast.Spell), 1.2f), at + (Vector3.Up * 0.36f));
                break;
            case BattleUnitSpellDamaged damage:
                if (damage.Spell.Value is "nature.call-lightning" or "nature.chain-lightning"
                    && stage.Units.TryGetValue(damage.Unit, out var struck))
                {
                    Lightning(effects, struck.Position + struck.CenterOffset);
                }

                At(damage.Unit, colour(damage.Spell), Motif.Fracture);
                break;
            case BattleSpellApplied applied:
                At(applied.Unit, colour(applied.Spell), Motif.Seal, true);
                break;
            case BattleSpellResisted resisted:
                At(resisted.Unit, new Color("c8ecff"), Motif.Seal);
                break;
            case BattleSpellDispelled dispelled:
                At(dispelled.Unit, colour(dispelled.Spell), Motif.Portal);
                break;
            case BattleUnitHealed healed:
                At(healed.Unit, new Color("78ff83"), Motif.Life, true);
                break;
            case BattleUnitRevived revived:
                At(revived.Unit, new Color("fff39b"), Motif.Life, true);
                break;
            case BattleUnitReborn reborn:
                At(reborn.Unit, Amber, Motif.Life, true);
                break;
            case BattleUnitCopied copy:
                Portal(effects, BattleSpace.Center(copy.Unit.Rect));
                break;
            case BattleUnitSummoned summon:
                Portal(effects, BattleSpace.Center(summon.Unit.Rect));
                break;
            case BattleUnitRaised raised:
                Portal(effects, BattleSpace.Center(raised.Unit.Rect));
                break;
            case BattleUnitSplit split:
                Portal(effects, BattleSpace.Center(split.Unit.Rect));
                break;
            case SiegeStructureDamaged hit when stage.TryGetStructure(hit.Structure, out var wall):
                Land(effects, BattleSpace.Center(wall), hit.Health == 0);
                break;
        }

        void At(int id, Color tint, Motif motif, bool aura = false)
        {
            if (!stage.Units.TryGetValue(id, out var view)) return;
            var center = view.Position + view.CenterOffset;
            Ring(effects, center with { Y = view.Position.Y }, tint, motif, 0.9f + (view.Width * BattleSpace.CellSize));
            if (aura) Vfx.Play(effects, Vfx.Aura(tint), center);
            else Burst(effects, center, tint);
        }
    }

    private static StandardMaterial3D Light(Color colour) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        EmissionEnabled = true,
        Emission = colour,
        EmissionEnergyMultiplier = 2.4f,
    };

    private static void Lightning(Node3D effects, Vector3 at)
    {
        if (_bolt is null)
        {
            Vector3[] path = [new(0, 0, 0), new(-0.25f, 0.67f, 0.04f), new(0.03f, 0.62f, 0.05f),
                new(-0.32f, 1.48f, 0.12f), new(-0.21f, 1.40f, 0.13f), new(-0.66f, 2.28f, 0.05f),
                new(-0.52f, 2.37f, 0.14f), new(-1.23f, 3.64f, 0.32f)];
            var bolt = _bolt = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = new BoxMesh { Material = Light(new Color("91dfff")) },
                InstanceCount = path.Length + 2,
            };
            for (var i = 1; i < path.Length; i++) Segment(i - 1, path[i - 1], path[i], 0.041f);
            Segment(7, path[3], new Vector3(0.51f, 1.22f, 0), 0.021f);
            Segment(8, new Vector3(0.51f, 1.22f, 0), new Vector3(0.36f, 1.06f, 0), 0.021f);
            Segment(9, new Vector3(0.36f, 1.06f, 0), new Vector3(0.93f, 0.39f, 0), 0.017f);

            void Segment(int i, Vector3 a, Vector3 b, float thickness)
            {
                var orientation = new Basis(new Quaternion(Vector3.Up, (b - a).Normalized()));
                var size = new Vector3(thickness, a.DistanceTo(b) + thickness, thickness);
                bolt.SetInstanceTransform(i, new Transform3D(orientation * Basis.FromScale(size), (a + b) / 2));
            }
        }

        var arc = new MultiMeshInstance3D
        {
            Multimesh = _bolt, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        effects.AddChild(arc);
        var tween = arc.CreateTween();
        tween.TweenInterval(0.18);
        tween.TweenCallback(Callable.From(arc.QueueFree));
    }

    private static void Meteors(Node3D effects, Vector3 at)
    {
        _ember ??= new SphereMesh
        {
            Radius = 0.115f, Height = 0.50f, RadialSegments = 8, Rings = 3,
            Material = Light(new Color("ff882d")),
        };
        for (var i = -1; i <= 1; i++)
        {
            var end = at + new Vector3(i * 0.49f, 0.08f, Math.Abs(i) * 0.56f);
            var meteor = new MeshInstance3D
            {
                Position = end + new Vector3(-1.7f, 4, 0), Rotation = Vector3.Back * 0.40f,
                Mesh = _ember, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            effects.AddChild(meteor);
            var tween = meteor.CreateTween();
            tween.TweenProperty(meteor, TweenPaths.Position, end, 0.17f + ((i + 1) * 0.08f));
            tween.TweenCallback(Callable.From(() =>
            {
                Burst(effects, end, Amber);
                meteor.QueueFree();
            }));
        }
    }

    private static void Ring(Node3D effects, Vector3 at, Color tint, Motif motif, float size)
    {
        _pulse ??= new PlaneMesh
        {
            Size = Vector2.One,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_pulse.gdshader") },
        };
        var ring = new MeshInstance3D
        {
            Mesh = _pulse,
            Position = at + (Vector3.Up * 0.063f),
            Scale = Vector3.One * size,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        var rgb = tint.SrgbToLinear();
        ring.SetInstanceShaderParameter("tint", new Vector3(rgb.R, rgb.G, rgb.B));
        ring.SetInstanceShaderParameter("motif", (int)motif);
        effects.AddChild(ring);
        var tween = ring.CreateTween();
        tween.TweenMethod(Callable.From<float>(u => ring.SetInstanceShaderParameter("progress", u)), 0f, 1f, 0.52f);
        tween.TweenCallback(Callable.From(ring.QueueFree));
    }
}
