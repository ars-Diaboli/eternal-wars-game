using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Read the Haven GLB's bind data once. Combat drives these joints on its own event clock.</summary>
internal static class HavenActor
{
    public const string CreatureIdPrefix = "haven.";

    public static CreatureMesh.Model Load(string id)
    {
        var path = $"res://shared/scenes/battle/haven/{id[CreatureIdPrefix.Length..]}.glb";
        var scene = GD.Load<PackedScene>(path).Instantiate();
        try
        {
            var instance = (MeshInstance3D)scene.FindChildren("*", nameof(MeshInstance3D), owned: false).Single();
            var mesh = (ArrayMesh)instance.Mesh;
            var skeleton = instance.GetNode<Skeleton3D>(instance.Skeleton);
            var joints = new CreatureMesh.Joint[skeleton.GetBoneCount()];
            for (var i = 0; i < joints.Length; i++)
            {
                var name = skeleton.GetBoneName(i);
                var parts = name.Split('_');
                var motion = Enum.Parse<CreatureJoint>(parts[0]);
                var side = parts[1] switch
                {
                    "L" => -1, "C" => 0, "R" => 1,
                    _ => throw new InvalidDataException($"Unknown joint side in {path} on {name}"),
                };
                var rest = skeleton.GetBoneGlobalRest(i);
                joints[i] = new(name, skeleton.GetBoneParent(i), rest.Origin, motion, side);
            }

            // The common Body pivot is 0.39 battle units above the floor, exported in metres.
            var metres = joints.Single(j => j.Motion == CreatureJoint.Body).Pivot.Y / 0.39f;
            return new(mesh, instance.Skin, joints, mesh.SurfaceGetArrayIndexLen(0) / 3, metres);
        }
        finally
        {
            scene.Free();
        }
    }
}
