using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Build a single indexed skin in bind space. X faces the enemy, +Z is the near flank.</summary>
internal sealed partial class CreatureMesh
{
    internal readonly record struct Joint(string Name, int Parent, Vector3 Pivot, CreatureJoint Motion, float Side);
    internal sealed record Model(ArrayMesh Mesh, Skin Skin, Joint[] Bones, int Triangles);

    internal enum Finish { Hide, Metal, Glow, Team, Fur }
    private readonly List<Joint> _joints = [];
    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _paint = [];
    private readonly List<Finish> _finishes = [];
    private readonly List<int> _bones = [];
    private readonly List<float> _weights = [];
    private readonly List<int> _indices = [];

    internal Model Build(string id, CreatureRig rig, Material material)
    {
        Bone("Body", -1, new(0, 0.39f, 0), CreatureJoint.Body);
        switch (rig)
        {
            case CreatureRig.Dragon: Dragon(id); break;
            case CreatureRig.Hydra: Hydra(id); break;
            case CreatureRig.Steed: Cavalry(id); break;
            case CreatureRig.Pegasus:
                Cavalry(id, winged: true);
                FeatherWings(rig, Plumage.For(id), false);
                break;
            case CreatureRig.Griffin:
            case CreatureRig.Firebird:
            case CreatureRig.Raptor:
                Bird(id, rig);
                break;
            case CreatureRig.Swordsman:
            case CreatureRig.Pikeman:
            case CreatureRig.Hammer:
            case CreatureRig.Construct:
            case CreatureRig.Fiend:
            case CreatureRig.Bow:
            case CreatureRig.Crossbow:
                Infantry(id, rig);
                break;
            case CreatureRig.Wolf:
            case CreatureRig.WolfMount:
            case CreatureRig.Hound:
            case CreatureRig.Manticore:
            case CreatureRig.Courser:
            case CreatureRig.Gorgon:
            case CreatureRig.Mammoth:
                new BeastMesh(this).Build(id, rig);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(rig));
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
        var scales = rig is CreatureRig.Hydra or CreatureRig.Gorgon || (rig == CreatureRig.Dragon && id.StartsWith("dragon-utopia.", StringComparison.Ordinal));
        arrays[(int)Mesh.ArrayType.TexUV] = _finishes.Select(f => new Vector2((float)f, scales ? 1 : 0)).ToArray();
        // Paint in bind space so the grain follows a flexing neck, wing or saddle.
        arrays[(int)Mesh.ArrayType.TexUV2] = _points.Select(p =>
            new Vector2(p.X + 0.28f * p.Z, p.Y - 0.56f * p.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Bones] = _bones.ToArray();
        arrays[(int)Mesh.ArrayType.Weights] = _weights.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        var skin = new Skin();
        for (var i = 0; i < _joints.Count; i++)
            skin.AddBind(i, new Transform3D(Basis.Identity, -_joints[i].Pivot));
        return new Model(mesh, skin, [.. _joints], _indices.Count / 3);
    }

    internal int Bone(string name, int parent, Vector3 at, CreatureJoint motion, float side = 0)
    {
        _joints.Add(new Joint(name, parent, at, motion, side));
        return _joints.Count - 1;
    }

    private void Vertex(int bone, Vector3 p, Vector3 n, Color tint, Finish finish)
    {
        _points.Add(p);
        _normals.Add(n);
        _paint.Add(tint.SrgbToLinear());
        _finishes.Add(finish);
        _bones.Add(bone);
        _weights.Add(1);
        for (var i = 1; i < 4; i++)
        {
            _bones.Add(0);
            _weights.Add(0);
        }
    }

    private void Face(int a, int b, int c)
    {
        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);
    }

    private void Join(int start, int sides)
    {
        for (var i = 0; i < sides; i++)
        {
            var a = start + i;
            var b = start + (i + 1) % sides;
            Face(a, b, a + sides);
            Face(b, b + sides, a + sides);
        }
    }

    // Tapered cross sections. The two rings may follow different joints, e.g. a stretched tendon.
    internal void Link(int bone, Color tint, Vector3 a, Vector3 b, float r, float end,
        int sides = 6, Finish finish = Finish.Hide, int tip = -1)
    {
        var axis = (b - a).Normalized();
        var u = axis.Cross(Math.Abs(axis.Z) > 0.9f ? Vector3.Up : Vector3.Back).Normalized();
        var v = u.Cross(axis);
        var start = _points.Count;
        var slope = (r - end) / a.DistanceTo(b);
        if (tip < 0) tip = bone;
        for (var j = 0; j < (end > 0 ? 2 : 1); j++)
        for (var i = 0; i < sides; i++)
        {
            var angle = i * Mathf.Tau / sides;
            var radial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Vertex(j == 0 ? bone : tip, j == 0 ? a + radial * r : b + radial * end,
                (radial + axis * slope).Normalized(), tint, finish);
        }
        if (end > 0) Join(start, sides);
        var cap = _points.Count;
        Vertex(bone, a, -axis, tint, finish);
        Vertex(tip, b, axis, tint, finish);
        var last = end > 0 ? start + sides : start;
        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            Face(cap, start + next, start + i);
            Face(cap + 1, last + i, last + next);
        }
    }

    internal void Oval(int bone, Color tint, Vector3 centre, Vector3 radius, int sides = 7, Finish finish = Finish.Hide)
    {
        var start = _points.Count;
        for (var ring = -1; ring <= 1; ring++)
        {
            var y = ring * 0.72f;
            var width = Mathf.Sqrt(1 - y * y);
            for (var i = 0; i < sides; i++)
            {
                var a = i * Mathf.Tau / sides;
                var dir = new Vector3(Mathf.Cos(a) * width, y, Mathf.Sin(a) * width);
                Vertex(bone, centre + radius * dir, (dir / radius).Normalized(), tint, finish);
            }
        }
        Join(start, sides);
        Join(start + sides, sides);
        var pole = _points.Count;
        Vertex(bone, centre - Vector3.Up * radius.Y, Vector3.Down, tint, finish);
        Vertex(bone, centre + Vector3.Up * radius.Y, Vector3.Up, tint, finish);
        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            Face(pole, start + next, start + i);
            Face(pole + 1, start + 2 * sides + i, start + 2 * sides + next);
        }
    }

    internal void Sail(int bone, Color tint, Vector3 a, Vector3 b, Vector3 c, int tip, Finish finish = Finish.Hide)
    {
        var n = (c - a).Cross(b - a).Normalized();
        var start = _points.Count;
        Vertex(bone, a, n, tint.Darkened(0.27f), finish);
        Vertex(tip, b, n, tint, finish);
        Vertex(tip, c, n, tint.Lightened(0.10f), finish);
        Face(start, start + 1, start + 2);
    }
}
