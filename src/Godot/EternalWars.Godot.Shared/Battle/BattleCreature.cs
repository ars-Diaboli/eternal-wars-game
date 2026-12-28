using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One skeleton per stack. Bind data, mesh and paint are immutable and shared across battles.</summary>
internal sealed class BattleCreature
{
    private static readonly Dictionary<string, CreatureMesh.Model> Models = [];
    private static ShaderMaterial? _paint;
    private readonly Skeleton3D _skeleton = new() { Name = "Skeleton" };
    private readonly MeshInstance3D _skin = new() { Name = "Skin", ExtraCullMargin = 2 };
    private readonly CreatureMesh.Joint[] _bones;
    private readonly float _metresPerUnit;
    private readonly float _scale;
    private CreaturePose _pose;

    public BattleCreature(Node3D body, string id, CreatureRig rig, float extent, RankSpacing spacing, Color side)
    {
        if (!Models.TryGetValue(id, out var model))
            Models[id] = model = id.StartsWith(HavenActor.CreatureIdPrefix, StringComparison.Ordinal)
                ? HavenActor.Load(id)
                : new CreatureMesh().Build(id, rig);
        _metresPerUnit = model.MetresPerUnit;
        _bones = model.Bones;
        for (var i = 0; i < _bones.Length; i++)
        {
            var j = _bones[i];
            _skeleton.AddBone(j.Name);
            var position = j.Pivot;
            if (j.Parent >= 0)
            {
                _skeleton.SetBoneParent(i, j.Parent);
                position -= _bones[j.Parent].Pivot;
            }
            _skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, position));
        }
        _skeleton.ResetBonePoses();
        var flying = rig is CreatureRig.Dragon or CreatureRig.Manticore || CreaturePose.Feathered(rig);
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
        _skin.MaterialOverride = _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_creature.gdshader") };
        _skin.SetInstanceShaderParameter("metres_per_unit", _metresPerUnit);
        _skin.Skin = model.Skin;
        _skin.Skeleton = new NodePath("..");
        SetSide(side);
        _skeleton.AddChild(_skin);
        body.AddChild(_skeleton);
        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
            GD.Print($"Battle rig: {id} {_bones.Length} bones {model.Triangles} triangles");
    }

    public float Height { get; }

    // Full draw is level with the shoulder. Include the rearward shift at the release frame.
    public Vector3 Muzzle(Vector3 direction, CreatureRig rig)
    {
        var reach = rig switch { CreatureRig.Crossbow => 0.61f, CreatureRig.Cleric => 0.48f, _ => 0.54f };
        return _skeleton.Position + Vector3.Up * (0.88f * _scale) + direction * (reach * _scale - 0.055f);
    }

    public void SetSide(Color colour)
    {
        var c = colour.SrgbToLinear();
        _skin.SetInstanceShaderParameter("heraldry", new Vector3(c.R, c.G, c.B));
    }

    public void Flash(float amount) => _skin.SetInstanceShaderParameter("battle_flash", amount);

    public void Pose(CreaturePose pose)
    {
        if (pose == _pose) return;
        _pose = pose;
        for (var i = 0; i < _bones.Length; i++)
        {
            var a = pose.Rotation(_bones[i].Motion, _bones[i].Side);
            if (_bones[i].Motion == CreatureJoint.Nock)
            {
                var rest = _skeleton.GetBoneRest(i).Origin;
                _skeleton.SetBonePosePosition(i, rest - CreatureMesh.BowAxis * (0.25f * _metresPerUnit * pose.Pull));
            }
            _skeleton.SetBonePoseRotation(i, Quaternion.FromEuler(new Vector3(a.Roll, a.Yaw, a.Pitch)));
        }
    }
}
