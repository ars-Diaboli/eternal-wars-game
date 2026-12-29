using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One skeleton per stack. Live stacks of the same creature share their mesh, binds and paint.</summary>
internal sealed class BattleCreature
{
    private sealed record Resources(CreatureMesh.Model Model, ShaderMaterial Paint);
    // Let dense meshes and their 2K textures go after the last stack leaves play.
    private static readonly Dictionary<string, WeakReference<Resources>> Models = [];
    private readonly Resources _resources;
    private readonly Skeleton3D _skeleton = new() { Name = "Skeleton" };
    private readonly MeshInstance3D _skin = new() { Name = "Skin", ExtraCullMargin = 2 };
    private readonly float _metresPerUnit;
    private readonly float _scale;
    private readonly Vector3 _muzzle;
    private readonly bool _flying;
    private double _clock;
    private CreatureRest _idle;
    private bool _acting;

    public MotionStyle Style { get; }

    public BattleCreature(Node3D body, string id, CreatureRig rig, float extent, RankSpacing spacing, Color side, bool flying, int unit)
    {
        if (!Models.TryGetValue(id, out var cached) || !cached.TryGetTarget(out var resources))
        {
            var paint = CreatureMesh.Paint("battle_creature");
            paint.SetShaderParameter("combat_surface", GD.Load<Texture2D>($"res://shared/textures/combat/{id}.png"));
            resources = new(CreatureMesh.Read(GD.Load<PackedScene>(CreatureMesh.BattlePathFor(id))), paint);
            Models[id] = new(resources);
        }
        _resources = resources;
        var model = resources.Model;
        // The original Haven weapons have a fixed full-draw height.
        var reach = rig switch { CreatureRig.Crossbow => 0.61f, CreatureRig.Cleric => 0.48f, _ => 0.54f };
        _muzzle = model.Muzzle ?? new Vector3(reach, 0.88f, 0);
        Style = model.StyleFor(id);
        _flying = flying;
        // Nearby stacks should not salute or take a breath at the same instant.
        _clock = (Math.Abs(unit * .61803398875) % 1) * Style.Period;
        _idle = new(Style, (float)_clock / Style.Period, flying);
        _metresPerUnit = model.MetresPerUnit;
        for (var i = 0; i < model.Bones.Length; i++)
        {
            var j = model.Bones[i];
            _skeleton.AddBone(j.Name);
            var position = j.Pivot;
            if (j.Parent >= 0)
            {
                _skeleton.SetBoneParent(i, j.Parent);
                position -= model.Bones[j.Parent].Pivot;
            }
            _skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, position));
        }
        _skeleton.ResetBonePoses();
        _scale = extent * (spacing switch
        {
            RankSpacing.Packed => 0.53f,
            RankSpacing.Close => 0.63f,
            _ => flying ? 0.84f : 0.97f,
        });
        var hover = flying ? extent * (spacing == RankSpacing.Open ? 0.11f : 0.035f) : 0;
        _skeleton.Position = Vector3.Up * (0.049f + hover);
        _skeleton.Scale = Vector3.One * (_scale / _metresPerUnit);
        var height = rig switch
        {
            CreatureRig.Steed or CreatureRig.WolfMount => 1.37f,
            CreatureRig.Wolf or CreatureRig.Gorgon => 0.95f,
            CreatureRig.Hound when id == "inferno.hell-hound" => 0.95f,
            _ => 1.25f,
        };
        Height = 0.049f + hover + _scale * height;
        _skin.Mesh = model.Mesh;
        _skin.MaterialOverride = resources.Paint;
        _skin.Skin = model.Skin;
        _skin.Skeleton = new NodePath("..");
        SetSide(side);
        _skeleton.AddChild(_skin);
        body.AddChild(_skeleton);
        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
            GD.Print($"Battle rig: {id} {model.Bones.Length} bones {model.Triangles} triangles");
    }

    public float Height { get; }
    public float TravelScale => _scale;

    // Mirror the socket with the defender. Include the rearward shift at release.
    public Vector3 Muzzle(Vector3 direction, float facing)
    {
        var flank = direction.Cross(Vector3.Up) * facing;
        return _skeleton.Position + (_muzzle.X * direction + _muzzle.Y * Vector3.Up + _muzzle.Z * flank) * _scale
            - direction * 0.055f;
    }

    public void SetSide(Color colour)
    {
        var c = colour.SrgbToLinear();
        _skin.SetInstanceShaderParameter("heraldry", new Vector3(c.R, c.G, c.B));
    }

    public void Flash(float amount) => _skin.SetInstanceShaderParameter("battle_flash", amount);

    // Only the presentation clock advances here. Action tweens own the skeleton
    // until they return to idle or the queue resets a cancelled step.
    public void Tick(double delta)
    {
        _clock = (_clock + delta) % Style.Period;
        _idle = new(Style, (float)_clock / Style.Period, _flying);
        if (!_acting) Reset();
    }

    public void Reset()
    {
        _acting = false;
        Sample(_idle, 0, 0);
    }

    public void Play<T>(in T movement, float strength, float pull = 0) where T : struct, ICreatureMovement
    {
        if (strength <= 0)
        {
            Reset();
            return;
        }
        _acting = true;
        Sample(movement, 1 - StepEasing.Smooth(Math.Min(1, strength)), pull);
    }

    private void Sample<T>(in T movement, float rest, float pull) where T : struct, ICreatureMovement
    {
        var lift = _acting ? rest * _idle.Lift : _idle.Lift;
        _skeleton.SetBonePosePosition(0, _skeleton.GetBoneRest(0).Origin + Vector3.Up * (lift * _metresPerUnit));
        var bones = _resources.Model.Bones;
        for (var i = 0; i < bones.Length; i++)
        {
            var (joint, side, offset) = bones[i].Channel;
            if (joint == CreatureJoint.Nock)
            {
                var pivot = _skeleton.GetBoneRest(i).Origin;
                _skeleton.SetBonePosePosition(i, pivot - CreatureMesh.BowAxis * (0.25f * _metresPerUnit * pull));
            }

            // Action poses already ease to zero at their ends. Fade out only
            // the breathing layer, fully clearing it at contact and release.
            var a = movement.Rotation(joint, side, offset);
            var rotation = new Vector3(a.Roll, a.Yaw, a.Pitch);
            if (rest > 0)
            {
                var b = _idle.Rotation(joint, side, offset);
                rotation += new Vector3(b.Roll, b.Yaw, b.Pitch) * rest;
            }
            _skeleton.SetBonePoseRotation(i, Quaternion.FromEuler(rotation));
        }
    }
}
