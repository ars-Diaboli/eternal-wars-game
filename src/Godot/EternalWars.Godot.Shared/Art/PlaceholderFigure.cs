using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Heroes;
using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>The primitive a <see cref="FigurePart"/> is, and what its <see cref="FigurePart.Size"/> holds.</summary>
public enum FigureShape
{
    /// <summary>Size: width, height, depth.</summary>
    Box,

    /// <summary>Size: the radius.</summary>
    Sphere,

    /// <summary>Size: the top radius, the bottom radius (one of them 0: a cone), the height.</summary>
    Cylinder,

    /// <summary>Size: the radius, the whole height (at least twice the radius).</summary>
    Capsule,

    /// <summary>Size: the inner radius, the outer radius; it lies flat.</summary>
    Torus,
}

/// <summary>What a piece is painted: the creature's own colour and its shades, a fixed material, or the side's colour.</summary>
public enum FigurePaint
{
    /// <summary>The creature's colour (the one a hit flashes).</summary>
    Body,

    /// <summary>The colour darkened: legs, belts, tails.</summary>
    Trim,

    /// <summary>The colour lightened: wings, snouts, sleeves.</summary>
    Cloth,

    Skin,
    GreenSkin,
    Bone,

    /// <summary>Eyes and orbs: bright, lit by themselves where the view can.</summary>
    Glow,

    Metal,
    Wood,
    Gold,

    /// <summary>A rider's horse.</summary>
    Mount,

    /// <summary>The side's or the owner's colour: shields, banners.</summary>
    Side,
}

/// <summary>One piece of a figure: its centre <see cref="Position"/> from the figure's feet, turned by <see cref="Rotation"/> (degrees).</summary>
public readonly record struct FigurePart(FigureShape Shape, Vector3 Size, Vector3 Position, Vector3 Rotation, FigurePaint Paint)
{
    /// <summary>The piece's place and turn as a transform from the figure's feet.</summary>
    public Transform3D Transform => new(Basis.FromEuler(Rotation * (Mathf.Pi / 180f)), Position);
}

/// <summary>
/// The stand-in figure of a creature or a hero until its model exists, put together from primitives so its kind reads at a glance: a
/// humanoid with sword and shield, a bow and quiver, or a staff; a beast on four legs; a rider on a horse with a lance; a dragon with a long
/// neck, horns and wings; a blocky construct with a glowing eye; an elemental of floating spheres. Flyers get wings, holy creatures a halo,
/// demons horns, the undead pale heads with glowing eyes. A figure stands on its feet at the origin, faces +X, and a small creature's is
/// about one unit high; the battlefield and the adventure map scale and turn it. The battle (<c>BattleUnitView</c>), the map's monsters
/// (<c>MapObjectsView</c>) and heroes (<c>HeroView</c>) all draw it.
/// </summary>
public static class PlaceholderFigure
{
    /// <summary>The figure of <paramref name="creature"/>.</summary>
    public static IReadOnlyList<FigurePart> Of(CreatureDefinition creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        var sketch = new Sketch();
        bool Is(string tag) => creature.HasTag(tag);
        var flying = creature.IsFlying;
        if (Is(CreatureTags.Construct))
        {
            Construct(sketch);
        }
        else if (Is(CreatureTags.Elemental))
        {
            Elemental(sketch);
        }
        else if (Is(CreatureTags.Dragon))
        {
            Beast(sketch, FigurePaint.Body, dragon: true, reptile: false, Is(CreatureTags.Undead));
            Wings(sketch, 0.62f, 1.5f, FigurePaint.Trim);
            flying = false; // its wings are drawn
        }
        else if (Is(CreatureTags.Mounted))
        {
            Rider(sketch, FigurePaint.Body, Head(creature));
            Lance(sketch);
        }
        else if (Is(CreatureTags.Beast) && !Is(CreatureTags.Human) && !Is(CreatureTags.Elf) && !Is(CreatureTags.Orc))
        {
            Beast(sketch, FigurePaint.Body, dragon: false, Is(CreatureTags.Reptile), undead: Is(CreatureTags.Undead));
            if (Is(CreatureTags.Demon))
            {
                Horns(sketch, new Vector3(0.45f, 0.86f, 0), 0.05f);
            }
        }
        else
        {
            var bulk = Is(CreatureTags.Giant) || Is(CreatureTags.Orc) ? 1.25f : Is(CreatureTags.Elf) || Is(CreatureTags.Fey) ? 0.85f : 1f;
            Humanoid(sketch, bulk, Head(creature), Is(CreatureTags.Undead));
            if (creature.IsRanged)
            {
                Bow(sketch);
            }
            else if (creature.Has(CapabilityKind.Caster))
            {
                Staff(sketch);
            }
            else
            {
                SwordAndShield(sketch);
            }

            if (Is(CreatureTags.Demon))
            {
                Horns(sketch, new Vector3(0, 0.92f, 0), 0.07f);
                sketch.Rod(0.012f, 0.035f, 0.34f, new Vector3(-0.2f, 0.32f, 0), FigurePaint.Trim, new Vector3(0, 0, 55)); // a tail
            }

            if (Is(CreatureTags.Reptile))
            {
                sketch.Rod(0.015f, 0.06f, 0.42f, new Vector3(-0.22f, 0.24f, 0), FigurePaint.Body, new Vector3(0, 0, 65));
            }
        }

        if (Is(CreatureTags.Holy) && !Is(CreatureTags.Human))
        {
            sketch.Ring(0.08f, 0.105f, new Vector3(0, sketch.Top + 0.08f, 0), FigurePaint.Gold);
        }

        if (flying)
        {
            Wings(sketch, sketch.Top * 0.62f, Is(CreatureTags.Fey) ? 0.8f : 1.1f, FigurePaint.Cloth);
        }

        return sketch.Parts;
    }

    /// <summary>A hero on the adventure map: a rider in its owner's colour, a warrior with helmet, lance and shield, a mage with hat and staff, and a banner.</summary>
    public static IReadOnlyList<FigurePart> Hero(HeroClass heroClass)
    {
        var sketch = new Sketch();
        Rider(sketch, FigurePaint.Body, FigurePaint.Skin);
        if (heroClass == HeroClass.Mage)
        {
            sketch.Rod(0, 0.1f, 0.24f, new Vector3(-0.04f, 1.2f, 0), FigurePaint.Trim); // the pointed hat
            sketch.Rod(0.11f, 0.12f, 0.02f, new Vector3(-0.04f, 1.09f, 0), FigurePaint.Trim);
            sketch.Rod(0.014f, 0.014f, 0.75f, new Vector3(0.06f, 0.92f, 0.17f), FigurePaint.Wood);
            sketch.Ball(0.045f, new Vector3(0.06f, 1.31f, 0.17f), FigurePaint.Glow);
        }
        else
        {
            sketch.Ball(0.1f, new Vector3(-0.04f, 1.06f, 0), FigurePaint.Metal); // the helmet
            sketch.Box(new Vector3(0.18f, 0.05f, 0.025f), new Vector3(-0.06f, 1.15f, 0), FigurePaint.Side); // its crest
            Lance(sketch);
        }

        // The banner on the rider's back.
        sketch.Rod(0.014f, 0.014f, 0.8f, new Vector3(-0.2f, 1.15f, -0.06f), FigurePaint.Wood);
        // Sweep the free end back so the flag still has a face from directly above.
        sketch.Box(new Vector3(0.43f, 0.3f, 0.025f), new Vector3(-0.42f, 1.42f, -0.06f), FigurePaint.Side, new Vector3(-35, 0, 0));
        return sketch.Parts;
    }

    /// <summary>The height of the figure's highest point.</summary>
    public static float Height(IReadOnlyList<FigurePart> parts) => parts.Count == 0 ? 0 : parts.Max(p => p.Position.Y + Reach(p));

    /// <summary>The colour of <paramref name="paint"/> for a figure of colour <paramref name="body"/> on the side of colour <paramref name="side"/>.</summary>
    public static Color Colour(FigurePaint paint, Color body, Color side) => paint switch
    {
        FigurePaint.Body => body,
        FigurePaint.Trim => body.Darkened(0.45f),
        FigurePaint.Cloth => body.Lightened(0.35f),
        FigurePaint.Skin => new Color(0.86f, 0.69f, 0.56f),
        FigurePaint.GreenSkin => new Color(0.42f, 0.56f, 0.30f),
        FigurePaint.Bone => new Color(0.88f, 0.86f, 0.76f),
        FigurePaint.Glow => new Color(1f, 0.86f, 0.4f),
        FigurePaint.Metal => new Color(0.72f, 0.74f, 0.78f),
        FigurePaint.Wood => new Color(0.42f, 0.28f, 0.16f),
        FigurePaint.Gold => new Color(0.95f, 0.77f, 0.25f),
        FigurePaint.Mount => new Color(0.40f, 0.28f, 0.18f),
        _ => side,
    };

    /// <summary>A stable, fairly saturated colour per creature id, so different creatures are told apart.</summary>
    public static Color ColourOf(string creatureId)
    {
        ArgumentNullException.ThrowIfNull(creatureId);
        var hash = 17;
        foreach (var c in creatureId)
        {
            hash = unchecked((hash * 31) + c);
        }

        return Color.FromHsv((hash & 0x7fffffff) % 360 / 360f, 0.45f, 0.75f);
    }

    /// <summary>The piece's mesh, without a material (sized as the part says; the scale is the node's or the instance's).</summary>
    public static PrimitiveMesh Mesh(FigureShape shape, Vector3 size) => shape switch
    {
        FigureShape.Box => new BoxMesh { Size = size },
        FigureShape.Sphere => new SphereMesh { Radius = size.X, Height = size.X * 2, RadialSegments = 14, Rings = 7 },
        FigureShape.Cylinder => new CylinderMesh { TopRadius = size.X, BottomRadius = size.Y, Height = size.Z, RadialSegments = 12, Rings = 1 },
        FigureShape.Capsule => new CapsuleMesh { Radius = size.X, Height = Math.Max(size.Y, size.X * 2), RadialSegments = 12, Rings = 4 },
        _ => new TorusMesh { InnerRadius = size.X, OuterRadius = size.Y, Rings = 20, RingSegments = 6 },
    };

    /// <summary>
    /// The figure as nodes under one root, scaled by <paramref name="scale"/>; <paramref name="material"/> gives each paint's material, so a
    /// view can share them or change one (a hit's flash).
    /// </summary>
    public static Node3D Build(IReadOnlyList<FigurePart> parts, float scale, Func<FigurePaint, Material> material)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(material);
        var root = new Node3D { Name = "Figure", Scale = Vector3.One * scale };
        foreach (var part in parts)
        {
            root.AddChild(new MeshInstance3D { Mesh = Mesh(part.Shape, part.Size), MaterialOverride = material(part.Paint), Transform = part.Transform });
        }

        return root;
    }

    /// <summary>A material for <paramref name="paint"/>: glow lights itself.</summary>
    public static StandardMaterial3D Material(FigurePaint paint, Color body, Color side)
    {
        var colour = Colour(paint, body, side);
        var material = new StandardMaterial3D { AlbedoColor = colour, Roughness = paint is FigurePaint.Metal or FigurePaint.Gold ? 0.45f : 0.8f };
        if (paint is FigurePaint.Metal or FigurePaint.Gold)
        {
            material.Metallic = 0.6f;
        }

        if (paint == FigurePaint.Glow)
        {
            material.EmissionEnabled = true;
            material.Emission = colour;
            material.EmissionEnergyMultiplier = 1.5f;
        }

        return material;
    }

    /// <summary>How far above its centre the turned piece reaches (its unturned box's half sides, turned).</summary>
    private static float Reach(FigurePart part)
    {
        var half = part.Shape switch
        {
            FigureShape.Box => part.Size / 2,
            FigureShape.Sphere => Vector3.One * part.Size.X,
            FigureShape.Cylinder => new Vector3(Math.Max(part.Size.X, part.Size.Y), part.Size.Z / 2, Math.Max(part.Size.X, part.Size.Y)),
            FigureShape.Capsule => new Vector3(part.Size.X, part.Size.Y / 2, part.Size.X),
            _ => new Vector3(part.Size.Y, (part.Size.Y - part.Size.X) / 2, part.Size.Y),
        };
        var basis = part.Transform.Basis;
        return Math.Abs((basis * new Vector3(half.X, 0, 0)).Y) + Math.Abs((basis * new Vector3(0, half.Y, 0)).Y) + Math.Abs((basis * new Vector3(0, 0, half.Z)).Y);
    }

    private static FigurePaint Head(CreatureDefinition creature) =>
        creature.HasTag(CreatureTags.Undead) ? FigurePaint.Bone
        : creature.HasTag(CreatureTags.Orc) ? FigurePaint.GreenSkin
        : creature.HasTag(CreatureTags.Human) || creature.HasTag(CreatureTags.Elf) || creature.HasTag(CreatureTags.Giant) ? FigurePaint.Skin
        : FigurePaint.Cloth;

    /// <summary>Two legs, a torso, a belt, two arms hanging a little outwards and a head; <paramref name="bulk"/> widens or slims it.</summary>
    private static void Humanoid(Sketch s, float bulk, FigurePaint head, bool undead)
    {
        foreach (var z in new[] { -1, 1 })
        {
            s.Rod(0.055f * bulk, 0.05f * bulk, 0.36f, new Vector3(0, 0.18f, z * 0.075f * bulk), FigurePaint.Trim);
            s.Box(new Vector3(0.15f, 0.05f, 0.09f * bulk), new Vector3(0.03f, 0.025f, z * 0.075f * bulk), FigurePaint.Trim); // a foot
            s.Pill(0.045f * bulk, 0.34f, new Vector3(0.02f, 0.55f, z * 0.2f * bulk), undead ? FigurePaint.Bone : FigurePaint.Body, new Vector3(-z * 10, 0, 0));
            s.Ball(0.055f * bulk, new Vector3(0, 0.7f, z * 0.17f * bulk), FigurePaint.Trim); // a shoulder
        }

        s.Rod(0.16f * bulk, 0.12f * bulk, 0.36f, new Vector3(0, 0.54f, 0), FigurePaint.Body);
        s.Rod(0.127f * bulk, 0.127f * bulk, 0.045f, new Vector3(0, 0.39f, 0), FigurePaint.Trim);
        s.Ball(0.105f, new Vector3(0, 0.83f, 0), head);
        if (undead)
        {
            Eyes(s, new Vector3(0.09f, 0.85f, 0), 0.04f);
        }
    }

    private static void SwordAndShield(Sketch s)
    {
        s.Box(new Vector3(0.035f, 0.46f, 0.06f), new Vector3(0.15f, 0.59f, 0.25f), FigurePaint.Metal, new Vector3(0, 0, -25));
        s.Box(new Vector3(0.05f, 0.03f, 0.14f), new Vector3(0.06f, 0.39f, 0.25f), FigurePaint.Gold, new Vector3(0, 0, -25)); // the hilt
        s.Rod(0.15f, 0.15f, 0.035f, new Vector3(0.1f, 0.5f, -0.25f), FigurePaint.Side, new Vector3(0, 0, 90));
        s.Ball(0.035f, new Vector3(0.12f, 0.5f, -0.25f), FigurePaint.Metal); // the shield's boss
    }

    private static void Bow(Sketch s)
    {
        s.Rod(0.012f, 0.016f, 0.3f, new Vector3(0.15f, 0.68f, -0.22f), FigurePaint.Wood, new Vector3(0, 0, 22));
        s.Rod(0.016f, 0.012f, 0.3f, new Vector3(0.15f, 0.4f, -0.22f), FigurePaint.Wood, new Vector3(0, 0, -22));
        s.Box(new Vector3(0.008f, 0.54f, 0.008f), new Vector3(0.1f, 0.54f, -0.22f), FigurePaint.Bone); // the string
        s.Rod(0.05f, 0.045f, 0.32f, new Vector3(-0.17f, 0.62f, 0.07f), FigurePaint.Wood, new Vector3(20, 0, 18)); // the quiver
        s.Box(new Vector3(0.07f, 0.06f, 0.07f), new Vector3(-0.22f, 0.8f, 0.12f), FigurePaint.Cloth, new Vector3(20, 0, 18)); // its fletching
    }

    private static void Staff(Sketch s)
    {
        s.Rod(0.014f, 0.014f, 0.86f, new Vector3(0.1f, 0.47f, 0.25f), FigurePaint.Wood);
        s.Ball(0.05f, new Vector3(0.1f, 0.92f, 0.25f), FigurePaint.Glow);
    }

    /// <summary>A long lance held forward, and a shield on the left.</summary>
    private static void Lance(Sketch s)
    {
        s.Rod(0.018f, 0.022f, 1.0f, new Vector3(0.3f, 0.86f, 0.16f), FigurePaint.Wood, new Vector3(0, 0, -78));
        s.Rod(0, 0.03f, 0.12f, new Vector3(0.84f, 0.97f, 0.16f), FigurePaint.Metal, new Vector3(0, 0, -78));
        s.Rod(0.12f, 0.12f, 0.03f, new Vector3(-0.02f, 0.84f, -0.17f), FigurePaint.Side, new Vector3(90, 0, 0));
    }

    /// <summary>A four-legged body: a horse or hound, longer and horned for a dragon, low and long-tailed for a reptile.</summary>
    private static void Beast(Sketch s, FigurePaint hide, bool dragon, bool reptile, bool undead)
    {
        var length = dragon ? 1.2f : reptile ? 1.1f : 1f;
        var leg = reptile ? 0.22f : 0.32f;
        var back = leg + 0.14f;
        s.Pill(0.17f, 0.72f * length, new Vector3(0, back, 0), hide, new Vector3(0, 0, 90));
        foreach (var x in new[] { -1, 1 })
        {
            foreach (var z in new[] { -1, 1 })
            {
                s.Rod(0.05f, 0.042f, leg, new Vector3(x * 0.22f * length, leg / 2, z * 0.1f), FigurePaint.Trim);
            }
        }

        var neckTilt = dragon ? -25f : reptile ? -60f : -40f;
        var neckLength = dragon ? 0.44f : 0.28f;
        var neckBase = new Vector3(0.3f * length, back + 0.06f, 0);
        var neckDirection = new Vector3(-Mathf.Sin(Mathf.DegToRad(neckTilt)), Mathf.Cos(Mathf.DegToRad(neckTilt)), 0);
        s.Rod(0.07f, 0.09f, neckLength, neckBase + (neckDirection * neckLength / 2), hide, new Vector3(0, 0, neckTilt));
        var head = neckBase + (neckDirection * neckLength) + new Vector3(0.04f, 0.02f, 0);
        s.Ball(0.11f, head, undead ? FigurePaint.Bone : hide);
        s.Box(new Vector3(0.15f, 0.08f, 0.11f), head + new Vector3(0.11f, -0.03f, 0), FigurePaint.Cloth); // the snout
        if (dragon)
        {
            Horns(s, head, 0.06f);
            Eyes(s, head + new Vector3(0.08f, 0.04f, 0), 0.045f);
        }
        else if (!reptile)
        {
            foreach (var z in new[] { -1, 1 })
            {
                s.Rod(0, 0.03f, 0.08f, head + new Vector3(-0.03f, 0.11f, z * 0.055f), FigurePaint.Trim); // an ear
            }
        }

        var tail = dragon || reptile ? 0.5f : 0.3f;
        s.Rod(0.012f, 0.045f, tail, new Vector3(-(0.36f * length) - (tail * 0.4f), back - (reptile ? 0.08f : -0.04f), 0), FigurePaint.Trim,
            new Vector3(0, 0, reptile || dragon ? 75 : 55));
    }

    /// <summary>A rider (its colour <paramref name="body"/>) on a horse: legs on the flanks, a torso, arms and a head.</summary>
    private static void Rider(Sketch s, FigurePaint body, FigurePaint head)
    {
        Beast(s, FigurePaint.Mount, dragon: false, reptile: false, undead: false);
        s.Box(new Vector3(0.34f, 0.2f, 0.37f), new Vector3(-0.02f, 0.47f, 0), body); // the saddle cloth over the flanks
        foreach (var z in new[] { -1, 1 })
        {
            s.Pill(0.045f, 0.3f, new Vector3(0.02f, 0.58f, z * 0.17f), FigurePaint.Trim, new Vector3(0, 0, 25)); // a leg
            s.Pill(0.04f, 0.26f, new Vector3(0.04f, 0.84f, z * 0.14f), body, new Vector3(-z * 12, 0, -30)); // an arm
        }

        s.Rod(0.13f, 0.1f, 0.3f, new Vector3(-0.04f, 0.83f, 0), body);
        s.Ball(0.09f, new Vector3(-0.04f, 1.06f, 0), head);
    }

    /// <summary>A golem: block legs and torso, a block head with a glowing slit, heavy arms with fists.</summary>
    private static void Construct(Sketch s)
    {
        foreach (var z in new[] { -1, 1 })
        {
            s.Box(new Vector3(0.13f, 0.34f, 0.13f), new Vector3(0, 0.17f, z * 0.1f), FigurePaint.Trim);
            s.Box(new Vector3(0.12f, 0.36f, 0.12f), new Vector3(0.02f, 0.52f, z * 0.29f), FigurePaint.Trim);
            s.Box(new Vector3(0.16f, 0.13f, 0.16f), new Vector3(0.04f, 0.29f, z * 0.29f), FigurePaint.Body);
        }

        s.Box(new Vector3(0.3f, 0.38f, 0.46f), new Vector3(0, 0.53f, 0), FigurePaint.Body);
        s.Box(new Vector3(0.19f, 0.17f, 0.19f), new Vector3(0.02f, 0.82f, 0), FigurePaint.Body);
        s.Box(new Vector3(0.02f, 0.035f, 0.13f), new Vector3(0.12f, 0.83f, 0), FigurePaint.Glow);
    }

    /// <summary>A whirl narrowing to the ground, a body and a head of floating spheres, glowing eyes, and motes around it.</summary>
    private static void Elemental(Sketch s)
    {
        s.Rod(0.19f, 0.03f, 0.46f, new Vector3(0, 0.3f, 0), FigurePaint.Trim);
        s.Ball(0.2f, new Vector3(0, 0.62f, 0), FigurePaint.Body);
        s.Ball(0.12f, new Vector3(0.02f, 0.9f, 0), FigurePaint.Cloth);
        Eyes(s, new Vector3(0.12f, 0.92f, 0), 0.045f);
        foreach (var z in new[] { -1, 1 })
        {
            s.Pill(0.06f, 0.34f, new Vector3(0.04f, 0.6f, z * 0.25f), FigurePaint.Body, new Vector3(-z * 30, 0, -15));
        }

        s.Ball(0.045f, new Vector3(0.22f, 0.4f, 0.22f), FigurePaint.Cloth);
        s.Ball(0.04f, new Vector3(-0.2f, 0.78f, -0.22f), FigurePaint.Cloth);
        s.Ball(0.035f, new Vector3(-0.16f, 0.28f, 0.2f), FigurePaint.Cloth);
    }

    /// <summary>Two wings swept up and back from the shoulders at <paramref name="height"/>, <paramref name="span"/> times a humanoid's.</summary>
    private static void Wings(Sketch s, float height, float span, FigurePaint paint)
    {
        foreach (var z in new[] { -1, 1 })
        {
            // Long towards the back, raised at the tip and swept back, so it reads from above and from the side.
            s.Box(new Vector3(0.44f * span, 0.022f, 0.24f * span), new Vector3(-0.2f * span, height + (0.1f * span), z * 0.15f * span), paint, new Vector3(-z * 38, z * 28, 12));
        }
    }

    private static void Horns(Sketch s, Vector3 head, float apart)
    {
        foreach (var z in new[] { -1, 1 })
        {
            s.Rod(0, 0.03f, 0.15f, head + new Vector3(-0.02f, 0.1f, z * apart), FigurePaint.Bone, new Vector3(z * 28, 0, 15));
        }
    }

    private static void Eyes(Sketch s, Vector3 at, float apart)
    {
        foreach (var z in new[] { -1, 1 })
        {
            s.Ball(0.022f, at + new Vector3(0, 0, z * apart), FigurePaint.Glow);
        }
    }

    /// <summary>The pieces as they are added.</summary>
    private sealed class Sketch
    {
        public List<FigurePart> Parts { get; } = [];

        /// <summary>How high the figure reaches so far.</summary>
        public float Top => Height(Parts);

        public void Box(Vector3 size, Vector3 at, FigurePaint paint, Vector3 rotation = default) =>
            Parts.Add(new FigurePart(FigureShape.Box, size, at, rotation, paint));

        public void Ball(float radius, Vector3 at, FigurePaint paint) =>
            Parts.Add(new FigurePart(FigureShape.Sphere, new Vector3(radius, 0, 0), at, default, paint));

        public void Rod(float top, float bottom, float height, Vector3 at, FigurePaint paint, Vector3 rotation = default) =>
            Parts.Add(new FigurePart(FigureShape.Cylinder, new Vector3(top, bottom, height), at, rotation, paint));

        public void Pill(float radius, float height, Vector3 at, FigurePaint paint, Vector3 rotation = default) =>
            Parts.Add(new FigurePart(FigureShape.Capsule, new Vector3(radius, height, 0), at, rotation, paint));

        public void Ring(float inner, float outer, Vector3 at, FigurePaint paint) =>
            Parts.Add(new FigurePart(FigureShape.Torus, new Vector3(inner, outer, 0), at, default, paint));
    }
}
