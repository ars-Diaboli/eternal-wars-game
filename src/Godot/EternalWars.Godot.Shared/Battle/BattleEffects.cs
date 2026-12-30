using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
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
    private static PlaneMesh? _ripple;
    private static MultiMesh? _bolt;
    private static MultiMesh? _ember;
    private static readonly Color Amber = new("ffc275");
    private static readonly Color Violet = new("aa7bff");

    // Called only at the end of animated travel. Keep the impact at the feet and the
    // brighter fracture motif for damage. The battle's effects parent owns both paths.
    public static void Footfall(Node3D effects, Vector3 at, TerrainType? terrain, float span, bool flying)
    {
        if (terrain == TerrainType.ShallowWater)
        {
            var wave = new MeshInstance3D
            {
                Mesh = Ripple, Position = at + Vector3.Up * 0.006f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            effects.AddChild(wave);
            var tween = wave.CreateTween();
            tween.TweenMethod(Callable.From<float>(u =>
            {
                wave.Scale = Vector3.One * (span + u * (flying ? 0.98f : 0.64f));
                wave.Transparency = u;
            }), 0f, 1f, 0.43f);
            tween.TweenCallback(Callable.From(wave.QueueFree));
            return;
        }

        var dust = Vfx.Dust(terrain switch
        {
            TerrainType.Grass => new Color("ad9d68"),
            TerrainType.ForestFloor => new Color("a36736"),
            TerrainType.Snow or TerrainType.Ice => new Color("d3e2ef"),
            TerrainType.Swamp => new Color("6f6341"),
            TerrainType.Sand or TerrainType.Beach => new Color("cfb180"),
            _ => new Color("ab926d"),
        });
        dust.SpeedScale = flying ? 1f : 1.5f;
        Vfx.Play(effects, dust, at + Vector3.Back * (span * 0.32f));
    }

    public static void Land(Node3D effects, Vector3 at, bool heavy)
    {
        Vfx.Play(effects, Vfx.Dust(new Color("ab926d")), at);
        if (heavy) Ring(effects, at, Amber, Motif.Fracture, 1.85f);
    }

    public static void Burst(Node3D effects, Vector3 at, Color tint) =>
        Vfx.Play(effects, Vfx.Burst(tint), at);

    public static void Portal(Node3D effects, Vector3 at) => Ring(effects, at, Violet, Motif.Portal, 2.1f);

    public static void Play(Node3D effects, IEvent e, BattleStage stage, SpellCatalog spells)
    {
        Color Colour(Core.Domain.Common.SpellId id) =>
            Vfx.ElementColour(spells.TryGet(id, out var definition) ? definition.Element : SpellElement.All);

        switch (e)
        {
            case BattleSpellCast cast:
                // A click can carry both a cell and its occupant. Summons use the actual arrival event below.
                var effect = spells.TryGet(cast.Spell, out var spell) ? spell.Effect : null;
                if (effect?.Kind == SpellEffectKind.Summon) break;
                var tint = Colour(cast.Spell);
                if (cast.Target is { } unit && effect?.Reach != SpellReach.Area) At(unit, tint, Motif.Seal);
                else if (cast.Cell is { } cell)
                {
                    var at = BattleSpace.ToWorld(cell);
                    Ring(effects, at, tint, Motif.Seal, 2.7f);
                    if (cast.Spell.Value != "chaos.meteor-shower")
                        Vfx.Play(effects, Vfx.Burst(tint, 1.2f), at + (Vector3.Up * 0.36f));
                }
                break;
            case BattleUnitSpellDamaged damage:
                if (damage.Spell.Value is "nature.call-lightning" or "nature.chain-lightning"
                    && stage.Units.TryGetValue(damage.Unit, out var struck))
                {
                    Lightning(effects, struck.Position + struck.CenterOffset);
                }

                At(damage.Unit, Colour(damage.Spell), Motif.Fracture);
                break;
            case BattleSpellApplied applied:
                At(applied.Unit, Colour(applied.Spell), Motif.Seal, true);
                break;
            case BattleSpellResisted resisted:
                At(resisted.Unit, new Color("c8ecff"), Motif.Seal);
                break;
            case BattleSpellDispelled dispelled:
                At(dispelled.Unit, Colour(dispelled.Spell), Motif.Portal);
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
                var arrival = BattleSpace.Center(summon.Unit.Rect);
                Portal(effects, arrival);
                Vfx.Play(effects, Vfx.Aura(Colour(summon.Spell)), arrival);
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

    // One draw for a bright head and its tapered trail. All three stones share this mesh.
    private static MultiMesh Ember()
    {
        var ember = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, InstanceCount = 6,
            Mesh = new SphereMesh
            {
                Radius = 0.14f, Height = 0.36f, RadialSegments = 8, Rings = 3,
                Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            },
        };
        for (var i = 0; i < ember.InstanceCount; i++)
        {
            var u = i / 5f;
            var width = 1f - (u * 0.92f);
            ember.SetInstanceTransform(i, new Transform3D(Basis.FromScale(new Vector3(width, 1, width)), Vector3.Up * (u * 1.18f)));
            ember.SetInstanceColor(i, new Color(4f, 2.4f, 0.6f).Lerp(new Color(0.9f, 0.045f, 0.005f), Mathf.Sqrt(u)));
        }
        return ember;
    }

    public static void Meteors(Tween tween, Node3D effects, Vector3 at, float duration)
    {
        var stones = new MultiMeshInstance3D[3];
        tween.TweenCallback(Callable.From(() =>
        {
            foreach (var stone in stones) stone.Show();
        }));
        for (var i = -1; i <= 1; i++)
        {
            var end = at + new Vector3(i * 0.55f, 0.08f, Math.Abs(i) * 0.56f);
            var path = new Vector3(-1.7f, 4, 0) * (1f + (i * 0.14f));
            var stone = stones[i + 1] = new MultiMeshInstance3D
            {
                Position = end + path, Rotation = Vector3.Back * 0.40f, Visible = false,
                Multimesh = _ember ??= Ember(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            effects.AddChild(stone);
            tween.Parallel().TweenProperty(stone, TweenPaths.Position, end, duration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }

        tween.TweenCallback(Callable.From(() =>
        {
            foreach (var stone in stones)
            {
                Burst(effects, stone.Position, Amber);
                stone.QueueFree();
            }
        }));
    }

    private static PlaneMesh Pulse => _pulse ??= new PlaneMesh
    {
        Size = Vector2.One,
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_pulse.gdshader") },
    };

    private static PlaneMesh Ripple => _ripple ??= MakeRipple();

    private static PlaneMesh MakeRipple()
    {
        var texture = Vfx.RoundTexture(0f);
        texture.Gradient.SetColor(0, new Color(1, 1, 1, 0));
        texture.Gradient.AddPoint(0.73f, new Color(1, 1, 1, 0));
        texture.Gradient.AddPoint(0.81f, new Color(1, 1, 1, 0.55f));
        texture.Gradient.AddPoint(0.89f, new Color(1, 1, 1, 0));
        return new PlaneMesh
        {
            Size = Vector2.One,
            Material = new StandardMaterial3D
            {
                AlbedoTexture = texture, AlbedoColor = new Color("add5cb"),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
            },
        };
    }

    public static IEnumerable<Node3D> Samples() =>
    [
        new MeshInstance3D { Mesh = Pulse, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off },
        new MeshInstance3D { Mesh = Ripple, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off },
        new MultiMeshInstance3D { Multimesh = _ember ??= Ember(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off },
    ];

    private static void Ring(Node3D effects, Vector3 at, Color tint, Motif motif, float size)
    {
        var ring = new MeshInstance3D
        {
            Mesh = Pulse,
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
