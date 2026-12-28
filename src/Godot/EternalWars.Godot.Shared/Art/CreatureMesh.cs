using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>Read a creature's mesh and joints for the battlefield or a batch of adventure guards.</summary>
internal static class CreatureMesh
{
    internal readonly record struct Joint(string Name, int Parent, Vector3 Pivot, CreatureJoint Motion, float Side);
    internal sealed record Model(ArrayMesh Mesh, Skin Skin, Joint[] Bones, int Triangles, float MetresPerUnit, Vector3? Muzzle);
    internal static readonly Vector3 BowAxis = new(Mathf.Cos(0.48f), -Mathf.Sin(0.48f), 0);

    public static string PathFor(string id) => $"res://shared/scenes/battle/{id.Replace('.', '/')}.glb";

    public static ShaderMaterial Paint(string shader)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shared/shaders/{shader}.gdshader") };
        material.SetShaderParameter("creature_livery", GD.Load<Texture2D>("res://shared/textures/creature_livery.png"));
        return material;
    }

    public static Model Read(PackedScene source)
    {
        var scene = source.Instantiate();
        try
        {
            var instance = (MeshInstance3D)scene.FindChildren("*", nameof(MeshInstance3D), owned: false).Single();
            var mesh = (ArrayMesh)instance.Mesh;
            var skeleton = instance.GetNode<Skeleton3D>(instance.Skeleton);
            var joints = new Joint[skeleton.GetBoneCount()];
            for (var i = 0; i < joints.Length; i++)
            {
                var name = skeleton.GetBoneName(i);
                var parts = name.Split('_');
                var motion = Enum.Parse<CreatureJoint>(parts[0]);
                var side = parts[1] switch
                {
                    "L" => -1, "C" => 0, "R" => 1,
                    _ => throw new InvalidDataException($"Unknown joint side in {source.ResourcePath} on {name}"),
                };
                var rest = skeleton.GetBoneGlobalRest(i);
                joints[i] = new(name, skeleton.GetBoneParent(i), rest.Origin, motion, side);
            }

            // The common Body pivot is 0.39 battle units above the floor, exported in metres.
            var metres = joints.Single(j => j.Motion == CreatureJoint.Body).Pivot.Y / 0.39f;
            return new(mesh, instance.Skin, joints, mesh.SurfaceGetArrayIndexLen(0) / 3, metres, Muzzle(joints, metres));
        }
        finally
        {
            scene.Free();
        }
    }

    // The projectile's path is scheduled before the arm rises. Sample the full-draw
    // transform of its socket in advance, working outwards from the hand to the root.
    private static Vector3? Muzzle(Joint[] joints, float metres)
    {
        var index = Array.FindIndex(joints, j => j.Name.EndsWith("_muzzle", StringComparison.Ordinal));
        if (index < 0) return null;
        var pose = CreaturePose.Shot(1, releasing: false);
        var p = joints[index].Pivot;
        while (index >= 0)
        {
            var joint = joints[index];
            var a = pose.Rotation(joint.Motion, joint.Side);
            var rotation = Quaternion.FromEuler(new Vector3(a.Roll, a.Yaw, a.Pitch));
            p = joint.Pivot + rotation * (p - joint.Pivot);
            if (joint.Motion == CreatureJoint.Nock) p -= BowAxis * (0.25f * metres);
            index = joint.Parent;
        }
        return p / metres;
    }
}
