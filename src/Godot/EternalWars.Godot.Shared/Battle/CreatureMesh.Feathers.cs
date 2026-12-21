using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private readonly record struct Plumage(Color Back, Color Breast, Color Flight, Color Tip, Color Crest)
    {
        public static Plumage For(string id) => id switch
        {
            "haven.griffin" => new(new("ac7138"), new("b4a596"), new("493934"), new("99816e"), new("e6c997")),
            "haven.royal-griffin" => new(new("c39a65"), new("eee1c8"), new("b39676"), new("ffdf8a"), new("fff6db")),
            "sylvan.fire-bird" => new(new("a32d18"), new("e0541d"), new("c22b14"), new("ffae32"), new("ff8113")),
            "sylvan.phoenix" => new(new("de4e12"), new("fff1bb"), new("ffbc61"), new("ff9c12"), new("ff8b18")),
            "stronghold.roc" => new(new("735035"), new("b59873"), new("493c36"), new("96744b"), new("e6d3ad")),
            "stronghold.thunderbird" => new(new("354868"), new("95adc6"), new("283450"), new("80c6ff"), new("e4faff")),
            "sylvan.pegasus" => new(new("c2b9ab"), new("e1d9cb"), new("a79b8b"), new("fff0d9"), new("eddebb")),
            "sylvan.silver-pegasus" => new(new("b4bdcb"), new("e4edfa"), new("8293ad"), new("e7faff"), new("fffbdc")),
            _ => throw new ArgumentOutOfRangeException(nameof(id)),
        };
    }

    // A convex vane with a raised shaft. Bind the colour bands to the feather, including its tip.
    private void Plume(int bone, Vector3 start, Vector3 end, float width, Color baseColour, Color tip,
        Vector3 normal, bool luminous = false)
    {
        var axis = end - start;
        var across = normal.Cross(axis).Normalized() * width;
        var face = axis.Cross(across).Normalized();
        var index = _points.Count;
        Vertex(bone, start, face, baseColour.Darkened(0.30f), Finish.Hide);
        for (var i = 0; i < 2; i++)
        {
            var centre = start + axis * (i == 0 ? 0.39f : 0.80f);
            var tint = i == 0 ? baseColour : baseColour.Lerp(tip, 0.54f);
            var spread = across * (i == 0 ? 1 : 0.64f);
            Vertex(bone, centre + spread, face, tint.Darkened(0.26f), Finish.Hide);
            Vertex(bone, centre + face * (width * 0.42f), face, tint.Lightened(0.20f), Finish.Hide);
            Vertex(bone, centre - spread, face, tint.Darkened(0.15f), Finish.Hide);
        }
        Vertex(bone, end, face, luminous ? tip with { A = 0 } : tip, Finish.Hide);
        Face(index, index + 1, index + 2);
        Face(index, index + 2, index + 3);
        for (var j = index + 1; j <= index + 2; j++)
        {
            Face(j, j + 3, j + 1);
            Face(j + 1, j + 3, j + 4);
        }
        Face(index + 4, index + 7, index + 5);
        Face(index + 5, index + 7, index + 6);
    }

    private void FeatherWings(CreatureRig rig, Plumage colour, bool luminous)
    {
        var mount = rig == CreatureRig.Pegasus;
        var high = rig == CreatureRig.Raptor || rig == CreatureRig.Firebird;
        foreach (var side in new[] { -1, 1 })
        {
            var outward = Vector3.Back * side;
            var root = new Vector3(0.055f, mount ? 0.49f : 0.60f, side * 0.12f);
            var elbow = new Vector3(-0.24f, 0.79f, side * 0.20f);
            var wrist = new Vector3(mount ? -0.29f : -0.127f, high ? 1.055f : 0.99f, side * 0.26f);
            var arm = Bone($"Wing{side}", 0, root, CreatureJoint.Wing, side);
            var fore = Bone($"Forewing{side}", arm, elbow, CreatureJoint.Forewing, side);
            var hand = Bone($"Fan{side}", fore, wrist, CreatureJoint.Fan, side);
            Link(arm, colour.Back, root, elbow, 0.101f, 0.089f);
            Link(fore, colour.Breast, elbow, wrist, 0.090f, 0.053f);
            Oval(fore, colour.Back, elbow, new(0.10f, 0.109f, 0.10f), 6);
            Oval(hand, colour.Breast, wrist, new(0.091f, 0.086f, 0.076f), 6);
            // Secondaries follow the forearm. Layer the shorter coverts over both faces.
            for (var i = 0; i < 7; i++)
            {
                var t = i / 6f;
                var origin = elbow.Lerp(wrist, t);
                var edge = new Vector3(-0.43f - 0.34f * t, 0.59f + 0.44f * t, side * (0.205f + 0.125f * t));
                Coverts(fore, origin, edge, outward, colour, i, luminous);
            }

            // The outer primaries fan away from the much shorter inner feathers at the wrist.
            var inner = Bone($"Inner{side}", hand, wrist, CreatureJoint.Primary, -1);
            var outer = Bone($"Outer{side}", hand, wrist, CreatureJoint.Primary, 1);
            for (var i = 0; i < 8; i++)
            {
                var t = i / 7f;
                var origin = wrist + new Vector3(-0.085f * (1 - t), t * 0.065f, side * t * 0.036f);
                var top = high ? 1.52f : 1.40f;
                var tip = new Vector3(-0.79f + (mount ? 0.46f : 0.63f) * t * t,
                    1.03f + (top - 1.03f) * Mathf.Sin(1.73f * t), side * (0.34f + 0.065f * t));
                var group = i < 3 ? inner : i < 5 ? hand : outer;
                Coverts(group, origin, tip, outward, colour, i, luminous);
            }
            // Keep the shoulder covered as the elbow opens.
            for (var i = 0; i < 5; i++)
            {
                var t = i / 4f;
                var a = root.Lerp(elbow, t);
                Plume(arm, a + outward * 0.07f, a + new Vector3(-0.17f, -0.14f, side * 0.125f),
                    0.064f, colour.Back, colour.Breast, outward);
            }
        }
    }

    private void Coverts(int bone, Vector3 origin, Vector3 end, Vector3 outward, Plumage c, int order, bool luminous)
    {
        var offset = outward * (order * 0.006f);
        Plume(bone, origin, end + offset, 0.083f, c.Flight, c.Tip, outward, luminous);
        foreach (var sign in new[] { -1, 1 })
        {
            var lift = outward * (0.044f * sign);
            Plume(bone, origin + lift, origin.Lerp(end, 0.58f) + lift + offset, 0.066f,
                c.Back, c.Breast, outward * sign);
        }
    }
}
