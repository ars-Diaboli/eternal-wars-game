using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private void Bird(string id, CreatureRig rig)
    {
        var colour = Plumage.For(id);
        var griffin = rig == CreatureRig.Griffin;
        var fire = rig == CreatureRig.Firebird;
        var royal = id == "haven.royal-griffin";
        var bright = fire || id == "stronghold.thunderbird";
        var brass = new Color("dfa74c");
        var breast = new Vector3(0.13f, 0.55f, 0);
        var rump = new Vector3(griffin ? -0.29f : -0.22f, 0.43f, 0);
        Oval(0, colour.Back, new(-0.057f, 0.49f, 0), new(0.35f, 0.21f, 0.18f), 10);
        Oval(0, colour.Breast, breast, new(0.191f, 0.235f, 0.18f), 9);
        if (griffin) Haunches(rump, colour);
        else TailFan(rump, colour, fire, bright);
        FeatherWings(rig, colour, bright);
        var skull = new Vector3(fire ? 0.21f : 0.305f, fire ? 1.05f : griffin ? 0.958f : 0.815f, 0);
        var neck = Bone("Neck", 0, breast, CreatureJoint.Neck);
        var bend = breast.Lerp(skull, 0.58f) - Vector3.Right * (fire ? 0.086f : 0.042f);
        Link(neck, colour.Breast, breast, bend, 0.166f, 0.117f, 8);
        Link(neck, colour.Breast, bend, skull, 0.12f, 0.093f, 8);
        if (royal)
        {
            Link(neck, brass, bend, bend.Lerp(skull, 0.20f), 0.143f, 0.137f, 9, Finish.Metal);
            Oval(neck, Colors.White, bend + Vector3.Right * 0.14f, new(0.04f, 0.055f, 0.045f), 6, Finish.Team);
        }
        foreach (var side in new[] { -1, 1 })
        {
            var outward = Vector3.Back * side;
            for (var i = 0; i < 5; i++)
            {
                var a = bend.Lerp(skull, i * 0.19f) + outward * 0.068f;
                Plume(neck, a, a + new Vector3(-0.16f, -0.097f, side * 0.078f),
                    0.054f, colour.Breast, colour.Crest, outward);
            }
            Talons(side, griffin, colour, brass);
        }
        Beak(neck, skull, colour, brass, fire, bright);
    }

    private void Beak(int neck, Vector3 at, Plumage colour, Color brass, bool fire, bool bright)
    {
        var skull = Bone("Skull", neck, at, CreatureJoint.Skull);
        var hinge = at + new Vector3(0.092f, -0.023f, 0);
        var jaw = Bone("Beak", skull, hinge, CreatureJoint.Jaw);
        var hook = at + new Vector3(fire ? 0.217f : 0.25f, 0.005f, 0);
        var bill = fire ? new Color("9b4524") : brass;
        Oval(skull, colour.Breast, at, new(0.161f, 0.138f, 0.131f), 9);
        Link(skull, bill, hinge + Vector3.Up * 0.054f, hook, 0.074f, 0.039f, 7);
        Link(skull, bill, hook, hook + new Vector3(0.012f, -0.094f, 0), 0.041f, 0, 6);
        Link(jaw, bill.Darkened(0.30f), hinge, hook + new Vector3(-0.033f, -0.061f, 0), 0.048f, 0.016f);
        foreach (var side in new[] { -1, 1 })
        {
            var brow = at + new Vector3(0.088f, 0.052f, side * 0.10f);
            Oval(skull, new Color("302327"), brow, new(0.05f, 0.036f, 0.025f), 6);
            Oval(skull, bright ? colour.Tip : brass, brow + Vector3.Back * (side * 0.021f),
                new(0.029f, 0.022f, 0.015f), 5, Finish.Glow);
            for (var i = 0; i < 3; i++)
            {
                var length = (fire ? 0.34f : 0.24f) - i * 0.044f;
                Plume(skull, brow + Vector3.Up * 0.029f,
                    at + new Vector3(-length, (fire ? 0.256f : 0.18f) - i * 0.119f, side * 0.087f),
                    0.049f, colour.Breast, colour.Crest, Vector3.Back * side, bright);
            }
        }
    }

    private void Talons(int side, bool griffin, Plumage colour, Color brass)
    {
        var hip = new Vector3(griffin ? 0.18f : 0.018f, 0.425f, side * 0.106f);
        var ankle = hip + new Vector3(0.012f, -0.20f, side * 0.026f);
        var foot = ankle + new Vector3(0.08f - side * 0.052f, -0.127f, 0);
        var leg = Bone($"Leg{side}", 0, hip, CreatureJoint.Talon);
        var toe = Bone($"Claw{side}", leg, foot, CreatureJoint.Toe);
        Link(leg, colour.Back, hip, ankle, 0.095f, 0.057f);
        Link(leg, brass, ankle, foot, 0.054f, 0.032f);
        for (var i = -1; i <= 1; i++)
        {
            var knuckle = foot + new Vector3(0.138f - 0.025f * Math.Abs(i), 0, i * 0.076f);
            Link(toe, brass, foot, knuckle, 0.035f, 0.017f, 5);
            Link(toe, new Color("3c2820"), knuckle, knuckle + new Vector3(0.015f, -0.063f, 0), 0.021f, 0, 4);
        }
    }

    private void Haunches(Vector3 rump, Plumage colour)
    {
        Oval(0, colour.Back, rump, new(0.21f, 0.179f, 0.144f));
        foreach (var side in new[] { -1, 1 })
        {
            var hip = rump + Vector3.Back * (0.092f * side);
            var knee = hip + new Vector3(-0.112f, -0.205f, side * 0.035f);
            var paw = knee + new Vector3(0.083f + side * 0.05f, -0.158f, 0);
            var leg = Bone($"Haunch{side}", 0, hip, CreatureJoint.HindLeg);
            Link(leg, colour.Back, hip, knee, 0.126f, 0.061f);
            Link(leg, colour.Back, knee, paw, 0.055f, 0.039f);
            Oval(leg, colour.Breast, paw, new(0.096f, 0.051f, 0.065f), 6);
        }
        var tail = Bone("Tail", 0, rump, CreatureJoint.Tail);
        var end = new Vector3(-0.628f, 0.162f, 0.048f);
        var mid = new Vector3(-0.605f, 0.377f, 0.025f);
        Link(tail, colour.Back, rump, mid, 0.04f, 0.023f);
        Link(tail, colour.Back, mid, end, 0.023f, 0.022f);
        Link(tail, colour.Flight, end, end + new Vector3(0.044f, -0.11f, 0), 0.054f, 0);
    }

    private void TailFan(Vector3 rump, Plumage colour, bool fire, bool bright)
    {
        for (var i = -1; i <= 1; i++)
        {
            var tail = Bone($"Train{i}", 0, rump, CreatureJoint.Train, i);
            for (var j = -1; j <= 1; j++)
            {
                var spread = (i + j * 0.31f) / 1.31f;
                var length = (fire ? 0.50f : 0.36f) - Math.Abs(spread) * 0.17f;
                var end = rump + new Vector3(-length, -0.30f - spread * 0.088f, 0.15f * spread);
                var normal = new Vector3(0, 0.72f, 1);
                if (fire)
                {
                    // A long curved streamer extends past each of the shorter tail coverts.
                    var bend = rump.Lerp(end, 0.55f) + new Vector3(-0.015f, -0.071f, 0);
                    var ribbon = j == 0 ? colour.Tip : colour.Flight;
                    end += new Vector3(0.06f * Math.Abs(j), 0.07f * j, spread * 0.035f);
                    Plume(tail, bend.Lerp(rump, 0.38f), end, j == 0 ? 0.047f : 0.029f,
                        ribbon, colour.Crest, normal, true);
                    end = bend;
                }
                Plume(tail, rump, end, 0.071f, colour.Back, colour.Tip, normal, bright);
                Plume(tail, rump + Vector3.Up * 0.03f, end.Lerp(rump, 0.27f) + Vector3.Up * 0.047f,
                    0.061f, colour.Flight, colour.Breast, normal);
            }
        }
    }
}
