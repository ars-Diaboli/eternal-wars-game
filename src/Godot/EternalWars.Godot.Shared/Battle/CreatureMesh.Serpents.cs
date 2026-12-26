using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private void Dragon(string id)
    {
        var skeleton = id is "necropolis.bone-dragon" or "necropolis.ghost-dragon";
        var ghost = id == "necropolis.ghost-dragon";
        var hide = new Color(id switch
        {
            "dragon-utopia.red-dragon" => "af4634",
            "dragon-utopia.green-dragon" => "597b3c",
            "dragon-utopia.azure-dragon" => "426eb4",
            "dragon-utopia.gold-dragon" => "d59839",
            "dragon-utopia.black-dragon" => "39344a",
            "necropolis.ghost-dragon" => "92bfce",
            _ => "baa98e",
        });
        var crest = skeleton ? new Color(ghost ? "d4f6ff" : "ffe5be") : hide.Lightened(0.39f);
        var belly = skeleton ? hide.Darkened(0.26f) : hide.Lerp(new Color("fac672"), 0.42f);
        var eye = new Color(skeleton || id == "dragon-utopia.azure-dragon" ? "58faff" : "ff9529");
        var breast = new Vector3(0.13f, 0.48f, 0);
        var rump = new Vector3(-0.23f, 0.38f, 0);
        if (skeleton)
        {
            Link(0, hide, rump, breast, 0.063f, 0.087f);
            Link(0, belly, new(-0.23f, 0.32f, 0), new(0.19f, 0.36f, 0), 0.035f, 0.04f);
            Oval(0, eye.Darkened(0.28f), breast, new(0.07f, 0.09f, 0.08f), 6, Finish.Glow);
            Ribs(hide, crest);
        }
        else
        {
            Oval(0, belly, new(0.06f, 0.39f, 0), new(0.24f, 0.16f, 0.16f), 10);
            Oval(0, hide, new(-0.05f, 0.455f, 0), new(0.37f, 0.19f, 0.18f), 12);
            foreach (var side in new[] { -1, 1 })
                Oval(0, hide.Lightened(0.12f), new(0.13f, 0.45f, side * 0.12f), new(0.14f, 0.17f, 0.093f));
        }
        for (var i = 0; i < 6; i++)
        {
            var p = new Vector3(-0.29f + 0.078f * i, (skeleton ? 0.45f : 0.54f) + i * 0.021f, 0);
            Link(0, crest, p, p + new Vector3(-0.065f, 0.106f, 0), 0.042f, 0, 5);
        }
        Tail(rump, hide, crest, skeleton);
        ReptileLegs(hide, crest, skeleton);
        foreach (var side in new[] { -1, 1 }) Wing(side, hide, crest, skeleton && !ghost);
        var skull = new Vector3(0.30f, 1.01f, 0);
        var neck = Bone("Neck", 0, breast, CreatureJoint.Neck);
        var mid = new Vector3(0.15f, 0.824f, 0);
        Link(neck, hide, breast, mid, skeleton ? 0.068f : 0.164f, skeleton ? 0.046f : 0.115f);
        Link(neck, hide, mid, skull, skeleton ? 0.05f : 0.115f, 0.079f);
        for (var i = 0; i < 5; i++)
        {
            var at = i < 3 ? breast.Lerp(mid, (i + 1) / 3f) : mid.Lerp(skull, (i - 2) / 3f);
            var radius = skeleton ? 0.069f : 0.118f - i * 0.008f;
            Oval(neck, i % 2 == 0 ? hide : belly, at, new(radius, 0.054f, radius), 6);
            if (!skeleton)
                Oval(neck, belly, at + new Vector3(radius * 0.74f, -0.049f, 0),
                    new(0.061f, 0.057f, radius * 0.75f), 6);
            Link(neck, crest, at, at + new Vector3(-0.14f, 0.078f, 0), 0.039f, 0, 5);
        }
        Head("Skull", neck, skull, 1.16f, hide, crest, eye);
    }

    private void Ribs(Color hide, Color crest)
    {
        foreach (var side in new[] { -1, 1 })
        for (var i = 0; i < 6; i++)
        {
            var x = 0.16f - i * 0.058f;
            var spine = new Vector3(x, 0.56f - 0.021f * i, 0);
            var outside = new Vector3(x - 0.033f, spine.Y - 0.065f, side * (0.157f - i * 0.011f));
            var end = new Vector3(x - 0.016f, 0.337f - i * 0.005f, side * 0.026f);
            Link(0, crest, spine, outside, 0.026f, 0.021f, 5);
            Link(0, hide, outside, end, 0.021f, 0.012f, 5);
        }
    }

    internal void Wing(int side, Color hide, Color crest, bool bare)
    {
        var root = new Vector3(0.092f, 0.53f, side * 0.105f);
        var elbow = new Vector3(-0.185f, 0.79f, side * 0.205f);
        var wrist = new Vector3(-0.14f, 1.225f, side * 0.315f);
        var shoulder = Bone($"Wing{side}", 0, root, CreatureJoint.Shoulder, side);
        var hand = Bone($"Wrist{side}", shoulder, wrist, CreatureJoint.Wrist, side);
        Link(shoulder, hide, root, elbow, 0.068f, 0.044f);
        Link(shoulder, crest, elbow, wrist, 0.046f, 0.028f);
        Link(hand, crest, wrist, wrist + new Vector3(0.062f, 0.087f, 0), 0.032f, 0);
        var previous = elbow;
        var bend = elbow;
        var cloth = hide.Darkened(0.24f);
        // Scalloped trailing edge between four jointed spars.
        for (var i = 0; i < 4; i++)
        {
            var tip = new Vector3(-0.455f - i * 0.088f, 0.46f + i * 0.179f, side * (0.24f + i * 0.095f));
            var joint = wrist.Lerp(tip, 0.64f) + new Vector3(-0.064f, 0.08f, 0);
            Link(hand, hide, wrist, joint, 0.031f, 0.019f, 5);
            Link(hand, crest, joint, tip, 0.020f, 0, 5);
            if (!bare)
            {
                var scallop = previous.Lerp(tip, 0.5f).Lerp(wrist, 0.17f);
                if (i == 0)
                {
                    Sail(shoulder, cloth, elbow, wrist, joint, hand);
                    Sail(shoulder, cloth, elbow, joint, scallop, hand);
                }
                else
                {
                    Sail(hand, cloth, wrist, bend, joint, hand);
                    Sail(hand, cloth, bend, previous, scallop, hand);
                    Sail(hand, cloth, bend, scallop, joint, hand);
                }
                Sail(hand, cloth, joint, scallop, tip, hand);
            }
            previous = tip;
            bend = joint;
        }
    }

    private void Head(string name, int neck, Vector3 at, float size, Color hide, Color crest, Color eye)
    {
        var skull = Bone(name, neck, at, CreatureJoint.Skull);
        var hinge = at + new Vector3(0.068f, -0.024f, 0) * size;
        var jaw = Bone(name + "Jaw", skull, hinge, CreatureJoint.Jaw);
        var snout = at + new Vector3(0.267f, -0.025f, 0) * size;
        Oval(skull, hide, at + Vector3.Right * (0.082f * size), new Vector3(0.145f, 0.10f, 0.104f) * size);
        Link(skull, hide, at + Vector3.Right * (0.11f * size), snout, 0.084f * size, 0.051f * size);
        Link(jaw, crest, hinge, snout - Vector3.Up * (0.111f * size), 0.044f * size, 0.019f * size);
        foreach (var side in new[] { -1, 1 })
        {
            var brow = at + new Vector3(0.134f, 0.044f, side * 0.075f) * size;
            Link(skull, crest, brow, brow + new Vector3(-0.20f, 0.135f, side * 0.048f) * size, 0.046f * size, 0, 5);
            var cheek = brow + new Vector3(-0.005f, -0.055f, side * 0.011f) * size;
            Link(skull, hide.Lightened(0.19f), cheek, cheek + new Vector3(-0.183f, 0.026f, side * 0.067f) * size,
                0.043f * size, 0, 5);
            Oval(skull, eye, brow + new Vector3(0.017f, -0.02f, side * 0.015f) * size,
                new Vector3(0.039f, 0.022f, 0.024f) * size, 5, Finish.Glow);
            var tooth = snout + new Vector3(-0.034f, -0.02f, side * 0.032f) * size;
            Link(skull, crest, tooth, tooth - Vector3.Up * (0.088f * size), 0.017f * size, 0, 4);
        }
    }

    private void Hydra(string id)
    {
        var chaos = id == "swamp-bestiary.chaos-hydra";
        var hide = new Color("61794f");
        var crest = new Color(chaos ? "e65464" : "31c7ac");
        var throat = new Color(chaos ? "923546" : "1a8176");
        Oval(0, hide, new(-0.055f, 0.31f, 0), new(0.335f, 0.205f, 0.245f), 10);
        ReptileLegs(hide, hide.Lightened(0.34f), false);
        Tail(new(-0.26f, 0.32f, 0), hide, crest, false);
        var pairs = chaos ? 2 : 1;
        for (var i = -pairs; i <= pairs; i++)
        {
            var fan = (float)i / pairs;
            var reach = Math.Abs(fan);
            var root = new Vector3(0.105f - 0.12f * reach, 0.35f, 0.14f * fan);
            var mid = new Vector3(0.119f - 0.48f * reach, 0.68f - 0.12f * reach, 0.33f * fan);
            var top = new Vector3(0.25f - 0.56f * reach + 0.11f * fan, 1.09f - 0.18f * reach, 0.375f * fan);
            var neck = Bone($"Neck{i}", 0, root, CreatureJoint.Neck, fan);
            Link(neck, hide, root, mid, 0.103f, 0.076f);
            Link(neck, throat, mid, top, 0.079f, 0.052f);
            for (var j = 0; j < 4; j++)
            {
                var p = mid.Lerp(top, j / 4f);
                Link(neck, crest, p, p + new Vector3(-0.108f, 0.068f, 0), 0.031f, 0, 4);
                var radius = 0.072f - j * 0.006f;
                Oval(neck, throat.Lerp(new Color("dbbe76"), 0.53f), p + Vector3.Right * (radius * 0.84f),
                    new(0.03f, 0.042f, radius * 0.75f), 5);
            }
            Head($"Head{i}", neck, top, chaos ? 0.76f : 0.87f, throat, crest, new Color("dbff4d"));
        }
    }

    private void Tail(Vector3 rump, Color hide, Color crest, bool thin)
    {
        var tail = Bone("Tail", 0, rump, CreatureJoint.Tail);
        var a = rump;
        for (var i = 1; i <= 8; i++)
        {
            var t = i / 8f;
            var b = rump + new Vector3(-0.36f * Mathf.Sin(t * 3.34f), -0.205f * Mathf.Sin(t * 2.4f), 0.34f * t);
            var r = (thin ? 0.043f : 0.091f) * (1.14f - t);
            Link(tail, hide, a, b, r * 1.22f, r, 5);
            Link(tail, crest, b, b + new Vector3(-0.044f, r + 0.057f, 0), r * 0.60f, 0, 4);
            a = b;
        }
    }

    private void ReptileLegs(Color hide, Color claw, bool thin)
    {
        foreach (var side in new[] { -1, 1 })
        foreach (var row in new[] { -1, 1 })
        {
            var start = new Vector3(row * 0.19f, 0.39f, side * 0.098f);
            var knee = new Vector3(row * 0.24f, 0.20f, side * 0.19f);
            var foot = new Vector3(row * 0.26f - 0.043f * side, 0.058f, side * 0.21f);
            var thigh = Bone($"Thigh{row}_{side}", 0, start, CreatureJoint.Thigh, row * side);
            var shin = Bone($"Shin{row}_{side}", thigh, knee, CreatureJoint.Shin, side * row);
            Link(thigh, hide, start, knee, thin ? 0.048f : 0.12f, thin ? 0.026f : 0.068f);
            Link(shin, hide, knee, foot, thin ? 0.035f : 0.066f, 0.038f);
            Oval(shin, hide, foot, new(0.104f, 0.055f, 0.068f), 6);
            for (var i = -1; i <= 1; i++)
                Link(shin, claw, foot + Vector3.Back * (i * 0.035f), foot + new Vector3(0.143f, -0.05f, i * 0.058f), 0.026f, 0, 4);
        }
    }
}
