using Godot;

namespace EternalWars.Godot.Shared.Map;

// Faceted stone, timber and small working parts. UV2 carries the motion group and phase.
// An entire assemblage is one mesh, shared by every instance of the same kind.
internal sealed class RelicMesh
{
    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _paint = [];
    private readonly List<Vector2> _groups = [];
    private readonly List<Vector2> _uv = [];
    public Vector2 Group { get; set; }

    public void Block(Vector3 centre, Vector3 size, Color paint, float yaw = 0, float roll = 0, float taper = .89f)
    {
        var basis = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Back, roll);
        var half = size * .5f;
        Vector3 Corner(int i, int y)
        {
            var k = y > 0 ? taper : 1;
            return centre + (basis * new Vector3(i is 0 or 3 ? -half.X * k : half.X * k,
                half.Y * y, i < 2 ? -half.Z * k : half.Z * k));
        }

        for (var i = 0; i < 4; i++)
        {
            var j = (i + 1) % 4;
            Face(Corner(i, -1), Corner(j, -1), Corner(j, 1), Corner(i, 1), paint.Darkened(.09f));
        }

        Face(Corner(0, 1), Corner(1, 1), Corner(2, 1), Corner(3, 1), paint);
        Face(Corner(3, -1), Corner(2, -1), Corner(1, -1), Corner(0, -1), paint.Darkened(.24f));
    }

    public void Fan(Color paint) =>
        Face(new(0, 0, -.025f), new(1.86f, 0, -.32f), new(1.86f, 0, .32f), new(0, 0, .025f), paint);

    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c, a, c, d])
        {
            _points.Add(point);
            _normals.Add(normal);
            _paint.Add(paint);
            _groups.Add(Group);
            _uv.Add(Math.Abs(normal.Y) > .6f ? new(point.X, point.Z) :
                Math.Abs(normal.X) > .6f ? new(point.Z, point.Y) : new(point.X, point.Y));
        }
    }

    public Mesh Finish(Material? material = null)
    {
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = _groups.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material ?? new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .93f,
        });
        return mesh;
    }
}
