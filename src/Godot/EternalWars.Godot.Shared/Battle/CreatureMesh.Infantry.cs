using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

internal sealed partial class CreatureMesh
{
    private static readonly Color Belt = new("593520");
    private static readonly Color Brass = new("ffca62");
    private static readonly Color Iron = new("959ba6");

    private static Color Plate(string id, bool knight) => id switch
    {
        "neutral.golden-golem" => new Color("ecab40"),
        "academy.iron-golem" => new Color("686576"),
        "academy.animated-armor" => new Color("b2bece"),
        "inferno.pit-fiend" => new Color("73392c"),
        "inferno.pit-lord" => new Color("af3923"),
        "haven.zealot" => new Color("bb8257"),
        "haven.archer" => new Color("ad6639"),
        "sylvan.hunter" => new Color("68823b"),
        "sylvan.arcane-archer" => new Color("37624e"),
        _ => knight ? new Color("d6d7dc") : Iron,
    };

    private void Infantry(string id, CreatureRig rig)
    {
        var fiend = rig == CreatureRig.Fiend;
        var construct = rig == CreatureRig.Construct;
        var heavy = fiend || construct;
        var elf = id is "sylvan.hunter" or "sylvan.arcane-archer";
        var knight = id is "haven.guardian" or "haven.crusader" or "haven.inquisitor";
        var plate = Plate(id, knight);
        var trim = knight || elf || id is "academy.animated-armor" or "neutral.golden-golem" ? Brass : new Color("785539");
        var finish = fiend || elf || id is "haven.zealot" or "haven.archer" ? Finish.Hide : Finish.Metal;
        var waist = new Vector3(0, 0.53f, 0);
        var chest = new Vector3(fiend ? 0.08f : 0, 0.87f, 0);
        var width = heavy ? 0.24f : 0.154f;
        Link(0, plate, waist, chest, width * 0.72f, width, 8, finish);
        Oval(0, plate, chest, new(width * 0.88f, 0.134f, width), 7, finish);
        Link(0, fiend ? plate : Belt, waist, waist + Vector3.Up * 0.066f, width * 0.85f, width * 0.81f);
        Link(0, Colors.White, chest + Vector3.Up * 0.077f, chest + Vector3.Up * 0.11f,
            width * 0.67f, width * 0.57f, 7, Finish.Team);
        if (construct) Plating(plate, trim);
        if (fiend) FiendChest(plate, chest);
        var cloth = knight || id is "haven.zealot" or "haven.marksman" ? new Color("fff0ca") : plate.Darkened(0.29f);
        if (!fiend)
        {
            Link(0, cloth, new(0, knight ? 0.29f : 0.38f, 0), waist, width * 1.15f, width * 0.78f, 7,
                construct ? Finish.Metal : Finish.Hide);
            if (knight || elf || construct)
            {
                var point = chest + Vector3.Right * (width + 0.006f);
                Link(0, trim, point - Vector3.Up * 0.08f, point + Vector3.Up * 0.064f, 0.052f, 0, 4, Finish.Metal);
                Link(0, trim, point, waist + new Vector3(width * 0.84f, 0.03f, 0), 0.049f, 0, 4, Finish.Metal);
            }
        }
        Legs(plate, trim, finish, width, heavy, knight);
        if (elf || knight) Cape(chest, width, cloth, trim);
        if (fiend) Fiend(id == "inferno.pit-lord", chest, plate);
        else Helm(id, plate, trim, construct, elf);

        if (rig is CreatureRig.Bow or CreatureRig.Crossbow)
            Archer(id, plate, rig == CreatureRig.Crossbow);
        else if (rig == CreatureRig.Pikeman)
            Pike(plate, trim);
        else
            Arms(id, rig, chest, width, plate, trim, finish);
    }

    private void Legs(Color plate, Color trim, Finish finish, float width, bool heavy, bool knight)
    {
        foreach (var side in new[] { -1, 1 })
        {
            var hip = new Vector3(0, 0.47f, side * width * 0.59f);
            var knee = hip + new Vector3(0.052f + 0.058f * side, -0.206f, side * 0.026f);
            var heel = new Vector3(0.112f * side - 0.035f, 0.061f, knee.Z);
            var leg = Bone($"Leg{side}", 0, hip, CreatureJoint.Thigh, side);
            var shin = Bone($"Boot{side}", leg, knee, CreatureJoint.Shin, side);
            var r = heavy ? 0.106f : 0.064f;
            var boot = heavy || knight ? plate : Belt;
            Link(leg, plate.Darkened(0.27f), hip, knee, r, r * 0.78f, 5, finish);
            Link(shin, boot, knee, heel, r * 0.98f, r * 0.69f, 5, finish);
            Link(shin, boot, heel - Vector3.Right * r, heel + Vector3.Right * (r + 0.073f),
                0.064f, 0.05f, 5, finish);
            if (heavy || knight)
                Link(shin, trim, knee, knee.Lerp(heel, 0.23f), r, r * 1.07f, 6, Finish.Metal);
        }
    }

    private void Cape(Vector3 chest, float width, Color cloth, Color trim)
    {
        foreach (var side in new[] { -1, 1 })
        {
            var hem = new Vector3(-0.27f, 0.17f, side * 0.18f);
            Sail(0, cloth, chest with { Z = side * width }, hem, new(-0.37f, 0.22f, 0), 0);
            Sail(0, cloth, new(-0.37f, 0.22f, 0), chest with { Z = side * width }, chest, 0);
            Sail(0, trim, chest with { Z = side * width }, hem, hem + Vector3.Right * 0.059f, 0);
        }
    }

    private void FiendChest(Color plate, Vector3 chest)
    {
        foreach (var side in new[] { -1, 1 })
        {
            Oval(0, plate, chest + new Vector3(0.096f, -0.02f, side * 0.115f), new(0.144f, 0.098f, 0.138f));
            for (var i = 0; i < 3; i++)
            {
                var rib = new Vector3(0.185f, 0.745f - i * 0.052f, side * 0.043f);
                Link(0, plate.Lightened(0.13f), rib, rib + new Vector3(-0.109f, 0.068f, side * 0.144f),
                    0.034f, 0.016f, 4);
            }
        }
    }

    private void Plating(Color plate, Color trim)
    {
        for (var i = 0; i < 3; i++)
        {
            var edge = new Vector3(0, 0.58f + 0.073f * i, 0);
            var radius = 0.205f + i * 0.015f;
            Link(0, plate, edge, edge + Vector3.Up * 0.079f, radius, radius - 0.006f, 8, Finish.Metal);
            Link(0, plate.Darkened(0.63f), edge, edge + Vector3.Up * 0.019f, radius + 0.003f, radius, 8, Finish.Metal);
        }
        foreach (var side in new[] { -1, 1 })
        {
            var point = new Vector3(0.244f, 0.854f, side * 0.023f);
            Link(0, trim, point, new(0.101f, 0.954f, side * 0.209f), 0.028f, 0.018f, 5, Finish.Metal);
        }
    }

    private void Helm(string id, Color plate, Color trim, bool construct, bool elf)
    {
        var at = new Vector3(0.032f, 1.063f, 0);
        var skull = Bone("Helm", 0, at, CreatureJoint.Skull);
        var face = new Color("e6ad7c");
        var r = construct ? 0.129f : 0.108f;
        var bare = id is "haven.zealot" or "haven.inquisitor";
        var soft = elf || id == "haven.archer";
        Oval(skull, bare ? face : plate, at, new(r, r * 1.22f, r), 7, soft || bare ? Finish.Hide : Finish.Metal);
        var brow = at + Vector3.Right * r;
        if (construct)
        {
            Link(skull, plate, at - Vector3.Up * r, at, r * 0.84f, r, 7, Finish.Metal);
            Link(skull, new Color("ff922e"), brow - Vector3.Back * 0.081f, brow + Vector3.Back * 0.081f,
                0.022f, 0.022f, 4, Finish.Glow);
            Link(skull, trim, at + Vector3.Up * 0.031f, at + Vector3.Up * 0.055f, r * 1.1f, r, 7, Finish.Metal);
        }
        else
        {
            Link(skull, face, brow - Vector3.Up * 0.083f, brow + Vector3.Up * 0.038f, 0.04f, 0.066f, 5);
            if (bare)
                Link(skull, Belt, brow - Vector3.Up * 0.04f, brow - Vector3.Up * 0.15f, 0.062f, 0, 6);
            else
                Link(skull, soft ? plate : trim, at + Vector3.Up * 0.021f, at + Vector3.Up * 0.069f,
                    soft ? 0.139f : 0.177f, 0.11f, 7, soft ? Finish.Hide : Finish.Metal);
            if (elf)
                Link(skull, plate, at, at + new Vector3(-0.21f, 0.075f, 0), 0.131f, 0, 6);
        }
    }

    private void Fiend(bool lord, Vector3 chest, Color hide)
    {
        var claw = new Color(lord ? "ffa338" : "c69578");
        var ember = new Color("ff5512");
        var neck = Bone("Neck", 0, chest, CreatureJoint.Neck);
        var head = chest + new Vector3(0.13f, 0.132f, 0);
        Link(neck, hide, chest, head, 0.16f, 0.111f);
        Head("Skull", neck, head, 0.96f, hide.Darkened(0.32f), claw, ember);
        Tail(new(-0.086f, 0.49f, 0), hide, claw, true);
        foreach (var side in new[] { -1, 1 })
        {
            var root = new Vector3(-0.06f, 0.89f, side * 0.126f);
            var knuckle = new Vector3(-0.27f, 1.29f, side * 0.27f);
            var wing = Bone($"Spur{side}", 0, root, CreatureJoint.Shoulder, side);
            var hook = Bone($"Hook{side}", wing, knuckle, CreatureJoint.Wrist, side);
            Link(wing, hide, root, knuckle, 0.055f, 0.027f, 5);
            Link(hook, claw, knuckle, knuckle + new Vector3(0.11f, 0.1f, 0), 0.032f, 0, 5);
            var previous = root;
            for (var i = 0; i < 3; i++)
            {
                var tip = new Vector3(-0.58f + 0.073f * i, 1.02f - 0.21f * i, side * (0.32f + 0.04f * i));
                Link(hook, lord ? ember : hide, knuckle, tip, 0.029f, 0, 5, lord ? Finish.Glow : Finish.Hide);
                var notch = tip + new Vector3(0.126f, -0.067f, 0);
                Sail(i == 0 ? wing : hook, hide.Darkened(0.39f), previous, knuckle, tip, hook);
                Sail(hook, hide.Darkened(0.19f), tip, knuckle, notch, hook);
                previous = notch;
            }
        }
    }
}
