using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One idle loop per visible creature type, shared by every region and every copy on the map.</summary>
internal static class GuardSkin
{
    private const int Frames = 80;

    public static SceneryModel Create(CreatureDefinition creature, PackedScene scene, Resource? levels)
    {
        var model = CreatureMesh.Read(scene);
        var bounds = model.Mesh.GetAabb();
        var scale = GuardIdle.Scale(model.MetresPerUnit, bounds.Size.Y, Math.Max(bounds.Size.X, bounds.Size.Z));
        var place = new Transform3D(Basis.FromScale(Vector3.One * scale), Vector3.Down * (bounds.Position.Y * scale));
        var finish = CreatureMesh.Paint("map_guard");
        finish.SetShaderParameter("combat_surface", GD.Load<Texture2D>("res://shared/textures/guard_surfaces.png"));
        var style = model.StyleFor(creature.Id.Value);
        finish.SetShaderParameter("idle_bones", Bake(model, style, creature.IsFlying));
        finish.SetShaderParameter("idle_seconds", style.Period);
        var c = Palette.Neutral.SrgbToLinear();
        finish.SetShaderParameter("heraldry", new Vector3(c.R, c.G, c.B));
        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
            GD.Print($"Map guard: {creature.Id.Value} {model.Bones.Length} bones {model.Triangles} triangles");
        var mesh = levels is null ? model.Mesh : SceneryLod.PrepareActor(model.Mesh, levels, skinned: true);
        return new SceneryModel([(mesh, place)], finish);
    }

    // Store three affine rows per skin bind. The mesh indexes binds, which may be
    // named and in a different order from the skeleton. Each row wraps in time.
    private static ImageTexture Bake(CreatureMesh.Model model, MotionStyle style, bool flying)
    {
        var joints = model.Bones;
        var order = new int[model.Skin.GetBindCount()];
        for (var i = 0; i < order.Length; ++i)
        {
            var index = model.Skin.GetBindBone(i);
            if (index < 0)
            {
                var name = model.Skin.GetBindName(i).ToString();
                index = Array.FindIndex(joints, j => j.Name == name);
            }
            if ((uint)index >= joints.Length) throw new InvalidDataException($"Missing guard joint for bind {i}");
            order[i] = index;
        }

        var transforms = new Transform3D[joints.Length];
        using var image = Image.CreateEmpty(3 * order.Length, Frames, false, Image.Format.Rgbah);
        for (var frame = 0; frame < Frames; ++frame)
        {
            var idle = new CreatureRest(style, (float)frame / Frames, flying);
            for (var i = 0; i < joints.Length; ++i)
            {
                var joint = joints[i];
                var a = idle.Rotation(joint.Channel.Joint, joint.Channel.Side, joint.Channel.Offset);
                var rotation = Basis.FromEuler(new(a.Roll, a.Yaw, a.Pitch));
                // Creature bind axes are aligned. Rotate about the rest pivot,
                // then apply the parent's deformation, including the root lift.
                var local = new Transform3D(rotation, joint.Pivot - rotation * joint.Pivot);
                transforms[i] = joint.Parent < 0
                    ? local.Translated(Vector3.Up * (idle.Lift * model.MetresPerUnit))
                    : transforms[joint.Parent] * local;
            }

            for (var i = 0; i < order.Length; ++i)
            {
                var basis = transforms[order[i]].Basis;
                var origin = transforms[order[i]].Origin;
                image.SetPixel(3 * i, frame, new Color(basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X));
                image.SetPixel(3 * i + 1, frame, new Color(basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y));
                image.SetPixel(3 * i + 2, frame, new Color(basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }
}
