using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private void Cavalry(string id, bool winged = false)
    {
        var champion = id == "haven.champion";
        var death = id == "necropolis.death-knight";
        var dark = death || id == "necropolis.dark-knight";
        var plate = new Color(dark ? "51485e" : champion ? "adb2bb" : "a3a2aa");
        var trim = new Color(dark ? "a4a4b9" : "ecb857");
        var coat = new Color(dark ? "332e3b" : champion ? "bc946e" : "886957");
        var cloth = new Color(dark ? death ? "992c41" : "3c354a" : champion ? "334478" : "786659");
        var leather = new Color(dark ? "241e32" : "643821");
        if (winged)
        {
            var silver = id == "sylvan.silver-pegasus";
            plate = new Color(silver ? "d6dbe0" : "776443");
            trim = new Color(silver ? "fcdf88" : "c8ad65");
            coat = new Color(silver ? "dfe5e8" : "d4c8b3");
            cloth = new Color(silver ? "1d5951" : "475c2b");
        }
        var mane = winged ? new Color("fff0d6") : dark ? new Color("201a29") : leather;
        var rump = new Vector3(-0.26f, 0.41f, 0);
        Oval(0, coat, new(0, 0.41f, 0), new(0.39f, 0.175f, 0.15f), 10);
        Oval(0, coat, rump, new(0.174f, 0.172f, 0.156f));
        Oval(0, leather, new(-0.04f, 0.57f, 0), new(0.21f, 0.072f, 0.171f));
        var tail = Bone("Tail", 0, rump, CreatureJoint.Tail);
        Link(tail, mane, new(-0.36f, 0.48f, 0), new(-0.49f, 0.36f, 0), 0.046f, 0.065f);
        Link(tail, mane, new(-0.49f, 0.38f, 0), new(-0.57f, 0.092f, 0), 0.066f, 0.014f);
        HorseLegs(coat, leather, cloth, trim, winged);
        var neck = Bone("Bridle", 0, new(0.21f, 0.45f, 0), CreatureJoint.Rein);
        Link(neck, coat, new(0.22f, 0.44f, 0), new(0.34f, 0.73f, 0), 0.145f, 0.085f, 9);
        Link(neck, mane, new(0.14f, 0.53f, 0), new(0.30f, 0.82f, 0), 0.097f, 0.056f);
        Oval(neck, plate, new(0.396f, 0.73f, 0), new(0.136f, 0.104f, 0.094f), 8, Finish.Metal);
        var nose = new Vector3(0.55f, 0.616f, 0);
        Link(neck, coat, new(0.42f, 0.73f, 0), nose, 0.089f, 0.059f);
        Link(neck, leather, nose, nose + new Vector3(-0.04f, 0.034f, 0), 0.068f, 0.065f);
        foreach (var side in new[] { -1, 1 })
        {
            Link(neck, plate, new(0.36f, 0.79f, side * 0.05f), new(0.353f, 0.914f, side * 0.067f), 0.034f, 0, 5);
            Link(neck, leather, new(0.36f, 0.789f, side * 0.09f), nose + Vector3.Back * (side * 0.058f),
                0.017f, 0.013f, 5);
            Oval(neck, dark ? new Color("47fff5") : mane, new(0.46f, 0.75f, side * 0.08f),
                new(0.024f, 0.016f, 0.012f), 5, dark ? Finish.Glow : Finish.Hide);
        }
        Rider(neck, plate, trim, leather, cloth, champion, dark, death);
    }

    private void HorseLegs(Color coat, Color leather, Color cloth, Color trim, bool winged)
    {
        foreach (var side in new[] { -1, 1 })
        foreach (var row in new[] { -1, 1 })
        {
            var hip = new Vector3(row * 0.24f, 0.41f, side * 0.098f);
            var knee = new Vector3(hip.X + row * 0.03f, 0.22f, hip.Z);
            var hoof = new Vector3(knee.X + row * side * 0.06f, 0.036f, hip.Z);
            var motion = winged ? (row == 1 ? CreatureJoint.Talon : CreatureJoint.HindLeg) : CreatureJoint.Thigh;
            var thigh = Bone($"Thigh{row}_{side}", 0, hip, motion, side * row);
            var shin = Bone($"Shin{row}_{side}", thigh, knee, CreatureJoint.Shin, side * row);
            Link(thigh, coat, hip, knee, 0.066f, 0.038f);
            Link(shin, coat, knee, hoof, 0.036f, 0.022f);
            Link(shin, leather, hoof + Vector3.Up * 0.039f, hoof - Vector3.Up * 0.033f, 0.038f, 0.048f);
            var centre = new Vector3(hip.X, 0.35f, side * 0.152f);
            Link(0, cloth, hip + Vector3.Up * 0.122f, centre - Vector3.Up * 0.077f,
                0.073f, 0.12f, 7);
            Link(0, trim, centre - Vector3.Up * 0.058f, centre - Vector3.Up * 0.087f,
                0.12f, 0.126f, 7, Finish.Metal);
            Oval(0, trim, centre + Vector3.Back * (side * 0.084f), new(0.042f, 0.045f, 0.018f), 6, Finish.Metal);
            Sail(0, trim, centre + new Vector3(0, -0.072f, side * 0.112f),
                centre + new Vector3(0.036f, 0.025f, side * 0.083f),
                centre + new Vector3(-0.036f, 0.025f, side * 0.083f), 0, Finish.Metal);
        }
    }

    private void Rider(int neck, Color plate, Color trim, Color leather, Color cloth, bool champion, bool dark, bool death)
    {
        var seat = new Vector3(-0.06f, 0.59f, 0);
        var rider = Bone("Rider", 0, seat, CreatureJoint.Rider);
        Link(rider, plate, seat, new(-0.06f, 0.861f, 0), 0.095f, 0.15f, 9, Finish.Metal);
        Link(rider, trim, seat, seat + Vector3.Up * 0.053f, 0.112f, 0.11f, 8, Finish.Metal);
        Oval(rider, plate, new(-0.055f, 0.966f, 0), new(0.105f, 0.13f, 0.097f), 9, Finish.Metal);
        Link(rider, new Color("221e29"), new(-0.018f, 0.965f, 0), new(0.024f, 0.997f, 0), 0.095f, 0.089f);
        Link(rider, plate, new(0.013f, 0.885f, 0), new(0.03f, 0.961f, 0), 0.066f, 0.093f, 7, Finish.Metal);
        Link(rider, trim, new(-0.055f, 0.997f, 0), new(-0.055f, 1.025f, 0), 0.114f, 0.111f, 8, Finish.Metal);
        for (var i = -2; i <= 2 && champion; i++)
            Link(rider, trim, new(-0.06f, 1.05f, 0), new(-0.11f + i * 0.073f, 1.24f - 0.025f * Math.Abs(i), 0),
                0.032f, 0, 5, Finish.Metal);

        foreach (var side in new[] { -1, 1 })
        {
            if (death)
                Link(rider, trim, new(-0.06f, 1.02f, side * 0.076f), new(-0.12f, 1.207f, side * 0.15f), 0.036f, 0);
            Oval(rider, plate, new(-0.07f, 0.829f, side * 0.129f), new(0.106f, 0.085f, 0.084f), 7, Finish.Metal);
            Oval(rider, trim, new(-0.07f, 0.807f, side * 0.13f), new(0.109f, 0.026f, 0.089f), 7, Finish.Metal);
            var knee = new Vector3(0.036f, 0.49f, side * 0.172f);
            Link(0, plate, seat, knee, 0.074f, 0.055f, 6, Finish.Metal);
            Link(0, leather, knee, new(-0.02f, 0.299f, side * 0.17f), 0.053f, 0.039f);
            var edge = new Vector3(-0.46f, 0.48f, side * 0.16f);
            Sail(rider, death ? cloth : plate.Darkened(0.36f), new(-0.12f, 0.86f, side * 0.11f),
                edge, edge with { Z = 0 }, 0);
        }
        var reins = new Vector3(0.147f, 0.714f, -0.128f);
        Link(rider, plate, new(-0.07f, 0.82f, -0.13f), reins, 0.06f, 0.044f, 6, Finish.Metal);
        Link(rider, leather, reins, new(0.505f, 0.622f, -0.066f), 0.012f, 0.01f, 4, tip: neck);
        var shoulder = new Vector3(-0.068f, 0.82f, 0.14f);
        var arm = Bone("Arm", rider, shoulder, CreatureJoint.Arm);
        var hand = new Vector3(0.089f, 0.674f, 0.196f);
        var elbow = new Vector3(-0.11f, 0.66f, 0.18f);
        Link(arm, plate, shoulder, elbow, 0.067f, 0.045f, 6, Finish.Metal);
        Link(arm, plate, elbow, hand, 0.052f, 0.039f, 6, Finish.Metal);
        var weapon = Bone("Weapon", arm, hand, CreatureJoint.Lance);
        var axis = new Vector3(0.70f, 0.714f, 0);
        var point = hand + axis * (dark ? 0.53f : 0.76f);
        Link(weapon, dark ? trim : leather, hand - axis * (dark ? 0.14f : 0.30f), point, dark ? 0.044f : 0.024f,
            0.019f, 6, dark ? Finish.Metal : Finish.Hide);
        Link(weapon, trim, point, point + axis * 0.15f, 0.049f, 0, 5, Finish.Metal);
        Link(weapon, trim, hand + axis * 0.076f, hand + axis * 0.136f,
            0.053f, 0.09f, 7, Finish.Metal);
        Sail(weapon, Colors.White, point, point - new Vector3(0.23f, 0.035f, 0),
            point - new Vector3(0.103f, 0.113f, 0), weapon, Finish.Team);
    }
}
