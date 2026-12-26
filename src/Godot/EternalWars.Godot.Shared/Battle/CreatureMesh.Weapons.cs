using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private void Arms(string id, CreatureRig rig, Vector3 chest, float width, Color plate, Color trim, Finish finish)
    {
        var fiend = rig == CreatureRig.Fiend;
        var heavy = fiend || rig == CreatureRig.Construct;
        var fists = id is "academy.iron-golem" or "neutral.golden-golem";
        foreach (var side in new[] { -1, 1 })
        {
            var guard = side == -1;
            var shoulder = chest + Vector3.Back * (side * width);
            var elbow = shoulder + new Vector3(guard ? 0.044f : -0.07f, -0.235f, side * 0.058f);
            var hand = elbow + (fists || guard && heavy ? new Vector3(0.176f, -0.244f, 0)
                : new Vector3(0.226f, guard ? 0.126f : 0.047f, 0));
            var motion = guard ? CreatureJoint.Shield : fists ? CreatureJoint.Fist : CreatureJoint.UpperArm;
            var arm = Bone($"Arm{side}", 0, shoulder, motion, side);
            var fore = guard || fists ? arm : Bone("Elbow", arm, elbow, CreatureJoint.Elbow);
            var r = heavy ? 0.106f : 0.06f;
            Link(arm, plate, shoulder, elbow, r * 1.24f, r * 0.82f, 5, finish);
            Link(fore, plate, elbow, hand, r, r * 0.69f, 5, finish);
            Link(fore, trim, hand.Lerp(elbow, 0.33f), hand, r * 1.07f, r, 5, finish);
            if (heavy || trim == Brass)
            {
                Oval(arm, plate, shoulder, new(r * 1.4f, r * 1.27f, r * 1.32f), 6, finish);
                Link(arm, trim, shoulder.Lerp(elbow, 0.22f), shoulder.Lerp(elbow, 0.37f), r * 1.45f, r * 1.41f, 6, finish);
            }
            if (heavy)
            {
                Oval(fore, plate, hand, new(0.131f, 0.119f, 0.119f), 6, finish);
                if (fists)
                {
                    for (var i = -1; i <= 1; i++)
                    {
                        var knuckle = hand + new Vector3(0.051f, -0.086f, i * 0.057f);
                        Link(fore, plate.Lightened(0.19f), knuckle, knuckle + new Vector3(0.061f, 0.064f, 0),
                            0.039f, 0.041f, 4, Finish.Metal);
                    }
                }
            }
            if (guard && rig == CreatureRig.Swordsman) Shield(arm, hand, id == "haven.crusader");
            if (guard || fists) continue;
            var grip = Bone("Grip", fore, hand, fiend ? CreatureJoint.Cleaver : CreatureJoint.Sword);
            if (rig == CreatureRig.Hammer) Hammer(grip, hand, id == "haven.inquisitor");
            else Blade(grip, hand, fiend, id == "inferno.pit-lord");
        }
    }

    internal void Blade(int grip, Vector3 hand, bool fiend, bool burning)
    {
        var axis = new Vector3(1, fiend ? -0.82f : 0.96f, 0).Normalized();
        var edge = new Vector3(-axis.Y, axis.X, 0);
        var guard = hand + axis * 0.129f;
        var point = guard + axis * (fiend ? 0.631f : 0.618f);
        var steel = new Color(fiend ? "4b3943" : "f2faff");
        var gold = new Color(burning ? "ff5e19" : "f2bf62");
        Link(grip, Belt, hand - axis * 0.14f, guard, 0.033f, 0.033f, 5);
        Link(grip, gold, guard - edge * 0.13f, guard + edge * 0.13f, 0.034f, 0.029f, 5, Finish.Metal);
        foreach (var side in new[] { -1, 1 })
        {
            var heel = guard + edge * (side * (fiend ? 0.088f : 0.064f));
            var ridge = guard + Vector3.Back * 0.035f;
            Sail(grip, side > 0 ? steel : steel.Darkened(0.4f), ridge, heel, point, grip, Finish.Metal);
            Sail(grip, steel, guard - Vector3.Back * 0.035f, heel, point, grip, Finish.Metal);
            if (!fiend) continue;
            for (var i = 1; i < 5; i++)
            {
                var root = heel.Lerp(point, i * 0.17f);
                var thorn = root + edge * (side * 0.064f) - axis * 0.05f;
                Sail(grip, gold, thorn, root - axis * 0.087f, root + axis * 0.106f, grip,
                    burning ? Finish.Glow : Finish.Metal);
            }
        }
        if (burning) Link(grip, gold, guard, point, 0.042f, 0.015f, 4, Finish.Glow);
    }

    private void Hammer(int grip, Vector3 hand, bool hammer)
    {
        var axis = new Vector3(0.58f, 0.82f, 0);
        var head = hand + axis * 0.469f;
        Link(grip, Belt, hand - axis * 0.26f, head, 0.032f, 0.032f, 5);
        var cross = new Vector3(-axis.Y, axis.X, 0) * (hammer ? 0.143f : 0.075f);
        Link(grip, Iron, head - cross, head + cross, hammer ? 0.107f : 0.074f, 0.094f, hammer ? 4 : 6, Finish.Metal);
        Link(grip, Brass, head - axis * 0.132f, head + axis * 0.108f, 0.046f, 0.054f, 5, Finish.Metal);
    }

    private void Shield(int bone, Vector3 hand, bool kite)
    {
        var centre = hand + new Vector3(0.058f, 0, 0.033f);
        var axis = new Vector3(0.73f, 0, 0.68f).Normalized();
        var across = new Vector3(-axis.Z, 0, axis.X);
        var trim = kite ? Brass : Iron;
        var sides = kite ? 6 : 12;
        var boss = centre + axis * 0.097f;
        for (var i = 0; i < sides; i++)
        {
            var a = Rim(i);
            var b = Rim(i + 1);
            Sail(bone, kite ? new Color("fff3d4") : Belt, boss, a, b, bone);
            Sail(bone, trim, a, b, b - axis * 0.046f, bone, Finish.Metal);
            Sail(bone, trim, a, a - axis * 0.046f, b - axis * 0.046f, bone, Finish.Metal);
        }
        if (kite)
        {
            for (var i = 0; i < 8; i++)
            {
                var ray = Vector3.Up.Rotated(axis, Mathf.Tau * i / 8);
                var edge = across.Rotated(axis, Mathf.Tau * i / 8) * 0.038f;
                Sail(bone, Brass, centre + ray * 0.217f + axis * 0.053f, boss - edge, boss + edge, bone, Finish.Metal);
            }
        }
        Link(bone, trim, centre, boss + axis * 0.036f, 0.096f, 0.05f, 6, Finish.Metal);

        Vector3 Rim(int i)
        {
            var angle = Mathf.Tau * i / sides;
            var y = Mathf.Cos(angle);
            return centre + across * (0.25f * Mathf.Sin(angle))
                + Vector3.Up * (kite ? y * (y < -0.9f ? 0.47f : 0.30f) : y * 0.25f);
        }
    }

    private void Pike(Color plate, Color trim)
    {
        var pivot = new Vector3(0.264f, 0.735f, 0.024f);
        var shaft = Bone("Haft", 0, pivot, CreatureJoint.Pike);
        var axis = new Vector3(0.20f, 0.98f, 0);
        var head = pivot + axis * 0.58f;
        Link(shaft, Belt, pivot - axis * 0.681f, head, 0.024f, 0.021f, 5);
        Link(shaft, trim, head - axis * 0.084f, head, 0.047f, 0.045f, 5, Finish.Metal);
        Link(shaft, new Color("dae7ff"), head, head + axis * 0.258f, 0.063f, 0, 5, Finish.Metal);
        Sail(shaft, Colors.White, head - axis * 0.115f, head - Vector3.Right * 0.271f, head, shaft, Finish.Team);
        foreach (var side in new[] { -1, 1 })
        {
            var shoulder = new Vector3(0, 0.88f, side * 0.161f);
            var hand = pivot + axis * (side * 0.161f);
            var elbow = shoulder + new Vector3(0.083f, -0.192f + side * 0.076f, 0);
            Link(0, plate, shoulder, elbow, 0.087f, 0.063f, 6, Finish.Metal);
            Link(0, plate, elbow, hand, 0.063f, 0.045f, 5, Finish.Metal, shaft);
            Link(shaft, trim, hand - axis * 0.046f, hand + axis * 0.046f, 0.061f, 0.053f, 5, Finish.Metal);
        }
    }

    internal static readonly Vector3 BowAxis = new(Mathf.Cos(0.48f), -Mathf.Sin(0.48f), 0);

    private void Archer(string id, Color cloth, bool stock)
    {
        var shoulder = new Vector3(0, 0.88f, 0);
        var bow = Bone("Bow", 0, shoulder, stock ? CreatureJoint.Stock : CreatureJoint.Bow);
        var axis = stock ? new Vector3(Mathf.Cos(0.32f), -Mathf.Sin(0.32f), 0) : BowAxis;
        var centre = shoulder + axis * (stock ? 0.55f : 0.54f);
        var grip = centre - axis * (stock ? 0.19f : 0);
        var stringPoint = centre - axis * (stock ? 0.31f : 0.22f);
        var nock = stock ? bow : Bone("String", bow, stringPoint, CreatureJoint.Nock);
        var rear = shoulder + Vector3.Back * 0.156f;
        var draw = stock ? bow : Bone("Draw", 0, rear, CreatureJoint.DrawArm);
        var elbow = rear + new Vector3(0.066f, -0.207f, 0.04f);
        Link(bow, cloth, shoulder - Vector3.Back * 0.131f, grip, 0.084f, 0.042f, 6);
        Link(draw, cloth, rear, elbow, 0.084f, 0.061f, 5);
        Link(draw, Belt, elbow, stringPoint, 0.06f, 0.044f, 5, tip: nock);
        if (stock)
            Link(bow, Belt, shoulder, centre + axis * 0.061f, 0.062f, 0.037f, 5);
        else
        {
            Link(0, Belt, new(-0.109f, 0.55f, 0.058f), new(-0.236f, 0.954f, 0.091f), 0.049f, 0.081f, 5);
            Link(0, Brass, new(-0.236f, 0.954f, 0.091f), new(-0.328f, 1.091f, 0.11f), 0.038f, 0.052f, 4);
        }
        foreach (var side in new[] { -1, 1 })
        {
            var limb = (stock ? Vector3.Back : new Vector3(-axis.Y, axis.X, 0)) * side;
            var arcane = id == "sylvan.arcane-archer";
            var bend = centre + limb * (stock ? 0.26f : 0.291f) - axis * 0.036f;
            var tip = centre + limb * (stock ? 0.37f : 0.506f) - axis * 0.167f;
            Link(bow, stock ? Iron : Brass, centre, bend, 0.034f, 0.026f, 4, Finish.Metal);
            Link(bow, arcane ? new Color("72faff") : Brass, bend, tip, 0.027f, 0.013f, 4,
                arcane ? Finish.Glow : Finish.Metal);
            Link(bow, new Color("ffedc5"), tip, stringPoint, 0.009f, 0.008f, 3, tip: nock);
        }
    }
}
