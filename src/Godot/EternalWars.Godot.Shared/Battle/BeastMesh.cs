using EternalWars.Core.Domain.Presentation;
using Godot;
using Finish = EternalWars.Godot.Shared.Battle.CreatureMesh.Finish;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Four-legged bodies share a diagonal gait and a single skin with their rider or wings (ADR-749).</summary>
internal sealed class BeastMesh(CreatureMesh mesh)
{
    private static readonly Color Ivory = new("ffe4b2");
    private static readonly Color Coal = new("201b24");
    private static readonly Color Ember = new("ff6022");
    private static readonly Color Bronze = new("ca8c42");
    private static readonly Color Leather = new("563321");

    internal void Build(string id, CreatureRig rig)
    {
        switch (rig)
        {
            case CreatureRig.Courser: Courser(id); break;
            case CreatureRig.Gorgon: Gorgon(id == "swamp-bestiary.mighty-gorgon"); break;
            case CreatureRig.Mammoth: Mammoth(); break;
            default: Predator(id, rig); break;
        }
    }

    private void Legs(Color coat, Color foot, float height, float width, float radius, bool paws, Finish finish)
    {
        foreach (var side in new[] { -1, 1 })
        foreach (var row in new[] { -1, 1 })
        {
            var hip = new Vector3(row * 0.238f, height, side * width);
            var knee = hip + new Vector3(-row * (paws ? 0.068f : 0.026f), -height * 0.47f, 0);
            var ankle = new Vector3(hip.X + 0.055f * row * side, 0.065f, hip.Z);
            var thigh = mesh.Bone($"Leg{row}_{side}", 0, hip, row > 0 ? CreatureJoint.Foreleg : CreatureJoint.Haunch, side);
            var shin = mesh.Bone($"Hock{row}_{side}", thigh, knee, CreatureJoint.Hock, side * row);
            mesh.Link(thigh, coat, hip, knee, radius * 1.48f, radius * 0.82f, 6, finish);
            mesh.Link(shin, coat, knee, ankle, radius * 0.84f, radius * 0.56f, 5, finish);
            if (paws)
            {
                mesh.Link(shin, foot, ankle + Vector3.Down * 0.014f, ankle + new Vector3(0.114f, -0.024f, 0),
                    0.063f, 0.046f, 5, finish);
            }
            else
            {
                var hoof = radius * 0.85f;
                mesh.Link(shin, foot, ankle + Vector3.Up * 0.026f, ankle + new Vector3(0.02f, -0.065f, 0),
                    hoof * 0.76f, hoof, 6, foot == Ember ? Finish.Glow : Finish.Hide);
            }
        }
    }

    private void Predator(string id, CreatureRig rig)
    {
        var lion = rig == CreatureRig.Manticore;
        var hound = rig == CreatureRig.Hound;
        var mounted = rig == CreatureRig.WolfMount;
        var triple = id == "inferno.cerberus";
        var coat = id switch
        {
            "neutral.wolf" => new Color("ad9e89"),
            "neutral.dire-wolf" => new Color("51494c"),
            "dungeon.manticore" => new Color("a45a39"),
            "dungeon.scorpicore" => new Color("7e3440"),
            "inferno.hell-hound" => new Color("803d31"),
            "inferno.cerberus" => new Color("5b2925"),
            _ => new Color("b19572"),
        };
        var mantle = coat.Darkened(0.36f);
        mesh.Oval(0, coat, new(-0.02f, 0.445f, 0), new(0.405f, 0.177f, 0.171f), 8, Finish.Fur);
        mesh.Oval(0, mantle, new(0.179f, 0.49f, 0), new(0.228f, 0.212f, 0.18f), 7, Finish.Fur);
        Legs(coat, coat.Lightened(0.14f), 0.48f, 0.116f, lion || hound ? 0.098f : 0.083f, true, Finish.Fur);
        if (hound)
        {
            for (var i = 0; i < 6; i++)
            {
                var spine = new Vector3(0.157f - 0.084f * i, 0.641f - 0.023f * i, 0);
                mesh.Link(0, Coal, spine, spine + new Vector3(-0.109f, 0.149f, 0), 0.063f, 0, 5);
                mesh.Link(0, Ember, spine, spine + new Vector3(-0.082f, -0.115f, 0.165f), 0.021f, 0, 4, Finish.Glow);
            }
        }
        if (triple)
        {
            Muzzle(coat, -1, true, false, 0.81f);
            Muzzle(coat, 1, true, false, 0.81f);
        }
        Muzzle(coat, 0, hound, lion, triple ? 0.92f : 1);
        if (lion)
        {
            foreach (var side in new[] { -1, 1 }) mesh.Wing(side, new Color("493041"), mantle, false);
            Stinger(coat, id == "dungeon.scorpicore");
        }
        else
        {
            var tail = mesh.Bone("Brush", 0, new(-0.29f, 0.47f, 0), CreatureJoint.Tail);
            var bend = new Vector3(-0.51f, hound ? 0.72f : 0.351f, 0.06f);
            mesh.Link(tail, mantle, new(-0.29f, 0.47f, 0), bend, 0.052f, hound ? 0.035f : 0.104f, 5, Finish.Fur);
            mesh.Link(tail, coat, bend, new(hound ? -0.34f : -0.645f, hound ? 0.88f : 0.158f, 0.11f),
                hound ? 0.036f : 0.107f, 0, 6, Finish.Fur);
        }
        if (mounted) WolfRider(id == "stronghold.wolf-raider");
    }

    private void Muzzle(Color coat, int side, bool hound, bool lion, float size)
    {
        var root = new Vector3(0.176f, 0.49f, 0.054f * side);
        var neck = mesh.Bone($"Neck{side}", 0, root, CreatureJoint.Bite, side);
        // Stagger the outer heads in depth and reach so all three read in projection.
        var centre = side switch
        {
            -1 => new Vector3(0.454f, 0.491f, -0.236f),
            1 => new Vector3(0.301f, 0.624f, 0.258f),
            _ => size < 1 ? new Vector3(0.273f, 0.953f, 0) : new Vector3(0.352f, 0.691f, 0),
        };
        var head = mesh.Bone($"Head{side}", neck, centre, CreatureJoint.Skull);
        var hinge = centre + new Vector3(0.048f, -0.068f, 0) * size;
        var jaw = mesh.Bone($"Jaw{side}", head, hinge, CreatureJoint.Jaw);
        var nose = centre + new Vector3(lion ? 0.177f : 0.248f, -0.046f, 0) * size;
        var mane = coat.Darkened(0.31f);
        var mask = hound ? new Color("bc5830") : coat.Lightened(0.26f);
        mesh.Link(neck, mane, root, centre, 0.163f * size, 0.141f * size, 7, Finish.Fur);
        mesh.Oval(head, coat, centre, new Vector3(0.155f, 0.153f, 0.138f) * size, 7, Finish.Fur);
        mesh.Link(head, mask, centre + Vector3.Right * 0.076f, nose, 0.091f * size, 0.049f * size, 6, Finish.Fur);
        mesh.Link(head, Coal, nose, nose + Vector3.Right * 0.029f, 0.051f * size, 0.033f * size, 5);
        var chin = nose + new Vector3(-0.016f, -0.113f, 0) * size;
        mesh.Link(jaw, mask, hinge, chin, 0.064f * size, 0.033f * size, 5);
        for (var i = 0; i < (lion ? 14 : 6); i++)
        {
            var angle = i * Mathf.Tau / (lion ? 14 : 6);
            var dir = new Vector3(0, Mathf.Cos(angle), Mathf.Sin(angle));
            var fur = centre - Vector3.Right * 0.07f + dir * (0.117f * size);
            mesh.Link(neck, i % 2 == 0 ? mane : coat, fur, fur + (dir * (lion ? 0.137f : 0.062f)
                + new Vector3(-0.148f, -0.056f, 0)) * size, 0.072f * size, 0, 4, Finish.Fur);
        }
        foreach (var flank in new[] { -1, 1 })
        {
            var ear = centre + new Vector3(-0.05f, 0.091f, flank * 0.071f) * size;
            mesh.Link(head, mane, ear, ear + new Vector3(hound ? -0.134f : -0.038f, lion ? 0.08f : 0.149f, flank * 0.031f) * size,
                0.061f * size, 0, 5);
            var eye = centre + new Vector3(0.098f, 0.033f, flank * 0.098f) * size;
            var cheek = centre + new Vector3(0.039f, -0.028f, flank * 0.102f) * size;
            mesh.Link(head, mask, cheek, cheek + new Vector3(-0.131f, -0.084f, flank * 0.071f) * size, 0.05f * size, 0, 5, Finish.Fur);
            mesh.Link(head, Coal, eye + Vector3.Up * 0.02f, eye + new Vector3(-0.09f, 0.039f, flank * 0.046f) * size,
                0.022f, 0.034f, 4);
            mesh.Link(head, hound ? Ember : Bronze, eye, eye + new Vector3(0.04f, -0.01f, -flank * 0.018f),
                0.024f, 0.013f, 4, Finish.Glow);
            var tooth = nose + new Vector3(-0.064f, -0.027f, flank * 0.044f) * size;
            mesh.Link(head, Ivory, tooth, tooth - Vector3.Up * 0.094f * size, 0.018f, 0, 4);
            if (hound)
                mesh.Link(neck, Ember, root + Vector3.Back * (flank * 0.15f), ear, 0.019f, 0, 4, Finish.Glow);
        }
    }

    private void Stinger(Color coat, bool barbed)
    {
        var rump = new Vector3(-0.275f, 0.45f, 0.058f);
        var tail = mesh.Bone("Sting", 0, rump, CreatureJoint.Sting);
        var previous = rump;
        for (var i = 1; i <= 8; i++)
        {
            var angle = i * 0.456f;
            var point = rump + new Vector3(-0.379f * Mathf.Sin(angle), 0.485f * (1 - Mathf.Cos(angle)), i * 0.029f);
            mesh.Link(tail, i % 2 == 0 ? coat : coat.Darkened(0.29f), previous, point, 0.072f, 0.055f, 6);
            previous = point;
        }
        var barb = mesh.Bone("Barb", tail, previous, CreatureJoint.Barb);
        mesh.Oval(barb, coat.Darkened(0.36f), previous, new(0.124f, 0.087f, 0.088f));
        mesh.Link(barb, barbed ? new Color("8dff92") : Ivory, previous, previous + new Vector3(0.194f, -0.241f, 0),
            0.069f, 0, 6, barbed ? Finish.Glow : Finish.Hide);
    }

    private void WolfRider(bool raider)
    {
        var seat = new Vector3(-0.109f, 0.602f, 0);
        var rider = mesh.Bone("Rider", 0, seat, CreatureJoint.Rider);
        var plate = raider ? Bronze : Leather;
        var skin = new Color("9b9b52");
        var shoulder = seat + Vector3.Up * 0.228f;
        var head = shoulder + new Vector3(0.055f, 0.116f, 0);
        mesh.Oval(0, Leather, seat, new(0.211f, 0.062f, 0.181f));
        mesh.Link(rider, Leather, seat, shoulder, 0.109f, 0.148f, 7);
        mesh.Link(rider, Colors.White, seat, seat + Vector3.Up * 0.054f, 0.124f, 0.128f, 7, Finish.Team);
        mesh.Oval(rider, skin, head, new(0.119f, 0.122f, 0.103f));
        mesh.Link(rider, plate, head + Vector3.Up * 0.038f, head + Vector3.Up * 0.147f, 0.138f, 0.052f, 7, Finish.Metal);
        foreach (var side in new[] { -1, 1 })
        {
            var knee = seat + new Vector3(0.115f, -0.083f, side * 0.188f);
            mesh.Link(rider, Leather, seat, knee, 0.081f, 0.056f, 5);
            mesh.Link(rider, plate, knee, knee + new Vector3(-0.066f, -0.156f, 0), 0.067f, 0.048f, 5, Finish.Metal);
            var ear = head + Vector3.Back * (side * 0.077f);
            mesh.Link(rider, skin, ear, ear + new Vector3(-0.117f, 0.049f, side * 0.09f), 0.047f, 0, 4);
            if (raider)
                mesh.Link(rider, Ivory, ear + Vector3.Up * 0.062f, ear + new Vector3(-0.106f, 0.198f, side * 0.074f),
                    0.04f, 0, 5);
        }
        mesh.Link(rider, skin, shoulder - Vector3.Back * 0.107f, new(0.185f, 0.71f, -0.157f), 0.061f, 0.043f, 5);
        var start = shoulder + Vector3.Back * 0.134f;
        var arm = mesh.Bone("SwordArm", rider, start, CreatureJoint.Arm);
        var hand = start + new Vector3(0.199f, -0.106f, 0.082f);
        mesh.Link(arm, plate, start, hand, 0.082f, 0.045f, 6, Finish.Metal);
        var grip = mesh.Bone("Sword", arm, hand, CreatureJoint.Lance);
        mesh.Blade(grip, hand, false, false);
    }

    private void Courser(string id)
    {
        var doe = id == "sylvan.moon-doe";
        var nightmare = id == "inferno.nightmare";
        var hot = nightmare || id == "inferno.hell-charger";
        var coat = new Color(hot ? "41323a" : doe ? "b6d6ee" : "efe8da");
        var mane = hot ? Coal : coat.Darkened(0.21f);
        var glow = hot ? Ember : new Color("a2edff");
        var neck = mesh.Bone("Neck", 0, new(0.21f, 0.537f, 0), CreatureJoint.Ram);
        var brow = new Vector3(0.363f, 0.899f, 0);
        var muzzle = brow + new Vector3(0.191f, -0.136f, 0);
        mesh.Oval(0, coat, new(0, 0.503f, 0), new(0.426f, doe ? 0.164f : 0.201f, 0.156f), 9, Finish.Fur);
        Legs(coat, hot ? Ember : mane, 0.503f, 0.102f, doe ? 0.05f : 0.068f, false, Finish.Fur);
        mesh.Link(neck, coat, new(0.212f, 0.529f, 0), brow, doe ? 0.109f : 0.154f, 0.078f, 8, Finish.Fur);
        mesh.Oval(neck, coat, brow, new(0.118f, 0.109f, 0.09f), 7, Finish.Fur);
        mesh.Link(neck, coat, brow, muzzle, 0.09f, 0.057f, 6, Finish.Fur);
        mesh.Link(neck, mane, muzzle, muzzle + Vector3.Down * 0.041f, 0.059f, 0.046f, 6);
        var tail = mesh.Bone("Tail", 0, new(-0.309f, 0.534f, 0), CreatureJoint.Tail);
        for (var i = 0; i < 5; i++)
        {
            var crest = brow - new Vector3(0.04f + i * 0.031f, i * 0.056f, 0);
            var shade = nightmare && i % 2 == 0 ? Ember : mane;
            mesh.Link(neck, shade, crest, crest - new Vector3(0.238f, 0.047f + i * 0.019f, 0),
                doe ? 0.041f : 0.088f, 0, 6, shade == Ember ? Finish.Glow : Finish.Fur);
            var lockStart = new Vector3(-0.322f, 0.546f, (i - 2) * 0.025f);
            var bend = lockStart + new Vector3(-0.195f, -0.064f - i * 0.022f, 0);
            mesh.Link(tail, mane, lockStart, bend, 0.039f, 0.053f, 4, Finish.Fur);
            mesh.Link(tail, shade, bend, bend + new Vector3(-0.14f + i * 0.029f, -0.294f, 0),
                0.054f, 0, 5, shade == Ember ? Finish.Glow : Finish.Fur);
        }
        if (!hot && !doe)
            mesh.Link(neck, Ivory, brow, brow + new Vector3(0.267f, 0.274f, 0), 0.049f, 0, 6, Finish.Metal);
        foreach (var side in new[] { -1, 1 })
        {
            var ear = brow + new Vector3(-0.05f, 0.048f, side * 0.044f);
            mesh.Link(neck, coat, ear, ear + new Vector3(-0.047f, 0.131f, side * 0.047f), 0.041f, 0, 5);
            var eye = brow + new Vector3(0.078f, 0.015f, side * 0.066f);
            mesh.Link(neck, glow, eye, eye + Vector3.Right * 0.029f, 0.019f, 0.012f, 4, Finish.Glow);
            if (doe || hot)
            {
                var joint = ear + new Vector3(-0.052f, 0.17f, side * 0.102f);
                var horn = hot ? Bronze : Ivory;
                mesh.Link(neck, horn, ear, joint, 0.042f, 0.022f, 5);
                mesh.Link(neck, horn, joint, joint + new Vector3(hot ? -0.178f : 0.092f, 0.135f, 0), 0.023f, 0, 5);
                if (doe) mesh.Link(neck, Ivory, joint, joint + new Vector3(-0.108f, 0.109f, side * 0.044f), 0.021f, 0, 5);
            }
            if (!nightmare) continue;
            foreach (var row in new[] { -1, 1 })
            {
                var pad = new Vector3(0.244f * row, 0.529f, side * 0.106f);
                mesh.Oval(0, Bronze, pad, new(0.164f, 0.191f, 0.099f), 6, Finish.Metal);
                mesh.Oval(0, Coal, pad + Vector3.Back * (side * 0.039f), new(0.137f, 0.16f, 0.082f), 6, Finish.Metal);
                mesh.Link(0, Bronze, pad, pad + new Vector3(-0.069f, 0.247f, side * 0.102f), 0.071f, 0, 5, Finish.Metal);
            }
        }
    }

    private void Gorgon(bool mighty)
    {
        var coat = new Color(mighty ? "3c5a50" : "777342");
        var scale = new Color(mighty ? "34444e" : "8a7943");
        var horn = new Color("dfbd79");
        var hump = new Vector3(0.126f, 0.648f, 0);
        mesh.Oval(0, coat, new(-0.066f, 0.513f, 0), new(0.425f, 0.299f, 0.245f), 9);
        mesh.Oval(0, coat, hump, new(0.255f, 0.228f, 0.211f), 8);
        Legs(coat, Coal, 0.488f, 0.147f, 0.107f, false, Finish.Hide);
        var neck = mesh.Bone("Charge", 0, hump, CreatureJoint.Ram);
        var head = new Vector3(0.376f, 0.699f, 0);
        mesh.Link(neck, scale, hump, head, 0.214f, 0.164f, 8);
        mesh.Oval(neck, coat, head, new(0.184f, 0.177f, 0.181f));
        mesh.Link(neck, scale, head, head + new Vector3(0.215f, -0.126f, 0), 0.148f, 0.091f, 7);
        foreach (var side in new[] { -1, 1 })
        {
            var brow = head + new Vector3(0, 0.113f, side * 0.101f);
            var turn = brow + new Vector3(-0.078f, 0.039f, side * 0.164f);
            mesh.Link(neck, horn, brow, turn, 0.069f, 0.039f, 6);
            mesh.Link(neck, horn, turn, turn + new Vector3(0.185f, 0.192f, side * 0.05f), 0.042f, 0, 6);
            var eye = head + new Vector3(0.103f, 0.047f, side * 0.134f);
            mesh.Link(neck, Ember, eye, eye + Vector3.Right * 0.043f, 0.022f, 0.012f, 4, Finish.Glow);
            for (var i = 0; i < 6; i++)
            {
                var point = hump + new Vector3(0.079f - i * 0.1f, 0.016f - i * 0.012f, side * 0.166f);
                var tip = point + new Vector3(-0.116f, mighty ? 0.196f : 0.137f, side * 0.044f);
                mesh.Link(0, i < 3 ? scale : coat, point, tip, 0.118f, mighty ? 0 : 0.059f, 5, Finish.Metal);
                mesh.Link(0, scale, point, point + new Vector3(-0.086f, -0.214f, side * 0.071f), 0.091f, 0, 5);
            }
        }
    }

    private void Mammoth()
    {
        var coat = new Color("78452e");
        var mane = new Color("ac7245");
        mesh.Oval(0, coat, new(-0.082f, 0.589f, 0), new(0.478f, 0.394f, 0.293f), 10, Finish.Fur);
        mesh.Oval(0, mane, new(0.066f, 0.804f, 0), new(0.303f, 0.247f, 0.262f), 9, Finish.Fur);
        Legs(coat, Leather, 0.551f, 0.176f, 0.139f, false, Finish.Fur);
        var skull = mesh.Bone("TuskLift", 0, new(0.196f, 0.703f, 0), CreatureJoint.Tusk);
        var face = new Vector3(0.342f, 0.786f, 0);
        mesh.Oval(skull, coat, face, new(0.226f, 0.259f, 0.214f), 8, Finish.Fur);
        foreach (var side in new[] { -1, 1 })
        {
            mesh.Oval(skull, mane, face + new Vector3(-0.082f, 0, side * 0.184f), new(0.128f, 0.192f, 0.092f), 7, Finish.Fur);
            var eye = face + new Vector3(0.131f, 0.025f, side * 0.146f);
            mesh.Link(skull, Bronze, eye, eye + Vector3.Right * 0.05f, 0.022f, 0.011f, 4, Finish.Glow);
            for (var i = 0; i < 8; i++)
            {
                var tuft = new Vector3(0.174f - i * 0.083f, 0.748f - 0.032f * i, side * 0.216f);
                mesh.Link(0, i % 2 == 0 ? coat : mane, tuft, tuft + new Vector3(-0.078f, -0.395f, side * 0.047f),
                    0.095f, 0, 6, Finish.Fur);
            }
            var root = face + new Vector3(0.081f, -0.072f, side * 0.124f);
            var bend = root + new Vector3(0.118f, -0.269f, side * 0.085f);
            var point = bend + new Vector3(0.201f, 0.052f, side * 0.053f);
            mesh.Link(skull, Ivory, root, bend, 0.061f, 0.04f, 7);
            mesh.Link(skull, Ivory, bend, point, 0.04f, 0.025f, 7);
            mesh.Link(skull, Ivory, point, point + new Vector3(0.067f, 0.141f, 0), 0.025f, 0, 6);
        }
        var nose = face + Vector3.Right * 0.138f;
        var trunk = mesh.Bone("Trunk", skull, nose, CreatureJoint.Trunk);
        var mid = nose + new Vector3(0.103f, -0.331f, 0);
        var tip = mesh.Bone("TrunkTip", trunk, mid, CreatureJoint.TrunkTip);
        var end = mid + new Vector3(0.019f, -0.293f, 0.082f);
        mesh.Link(trunk, coat, nose, mid, 0.125f, 0.071f, 8);
        mesh.Link(tip, coat, mid, end, 0.071f, 0.048f, 7);
        mesh.Link(tip, coat, end, end + new Vector3(0.108f, 0.027f, 0), 0.048f, 0.044f, 6);
        for (var i = 1; i < 7; i++)
        {
            var upper = i <= 3;
            var at = upper ? nose.Lerp(mid, i / 3.5f) : mid.Lerp(end, (i - 3) / 3.5f);
            var radius = upper ? 0.13f - i * 0.014f : 0.075f - (i - 3) * 0.007f;
            mesh.Link(upper ? trunk : tip, coat.Darkened(0.24f), at, at + Vector3.Down * 0.022f, radius, radius, 6);
        }
    }
}
