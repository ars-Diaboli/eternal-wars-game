using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One stationary scenery batch. Keep native casting until its replacement is complete (ADR-718).</summary>
internal sealed class StaticShadowCache
{
    private const int Budget = 64 * 1024 * 1024;
    private static int _reserved;
    private readonly MultiMeshInstance3D _owner;
    private readonly ArrayMesh _source;
    private Point3 _light;
    private int _waitingForBytes;
    private int _bytes;
    private CancellationTokenSource? _pending;
    private MeshInstance3D? _draw;
    private ImageTexture? _depth;
    private ShaderMaterial? _material;
    private ArrayMesh? _mesh;

    private StaticShadowCache(MultiMeshInstance3D owner, ArrayMesh source) => (_owner, _source) = (owner, source);

    public static StaticShadowCache? For(MultiMeshInstance3D owner)
    {
        if (owner.MaterialOverlay is not null || owner.CastShadow != GeometryInstance3D.ShadowCastingSetting.On
            || owner.Multimesh.Mesh is not ArrayMesh mesh || mesh.GetSurfaceCount() != 1
            || mesh.SurfaceGetPrimitiveType(0) != Mesh.PrimitiveType.Triangles || mesh.SurfaceGetArrayIndexLen(0) < 6000
            || RenderingServer.GetCurrentRenderingMethod() != "forward_plus") return null;

        var material = owner.MaterialOverride ?? mesh.SurfaceGetMaterial(0);
        if (material?.NextPass is not null) return null;
        if (material is StandardMaterial3D { CullMode: BaseMaterial3D.CullModeEnum.Disabled,
            Transparency: BaseMaterial3D.TransparencyEnum.Disabled, BillboardMode: BaseMaterial3D.BillboardModeEnum.Disabled,
            Grow: false } && mesh.ShadowMesh is ArrayMesh depth)
            return new(owner, depth);

        if (material is ShaderMaterial { Shader.ResourcePath: "res://shared/shaders/scenery_detail.gdshader" } detail
            && detail.GetShaderParameter("alpha_scissor").AsSingle() == 0
            && !detail.GetShaderParameter("cull_backfaces").AsBool() && !detail.GetShaderParameter("cull_frontfaces").AsBool())
            return new(owner, mesh);

        return null;
    }

    public void Clear()
    {
        _pending?.Cancel();
        _pending = null;
        _light = default;
        _waitingForBytes = 0;
        if (_draw is not null)
        {
            _owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            if (_owner is SceneryBatch batch) batch.CachedShadow = null;
            _draw.Visible = false;
            _draw.Mesh = null;
            _draw.QueueFree();
            _draw = null;
        }
        _mesh?.Dispose();
        _material?.Dispose();
        _depth?.Dispose();
        _mesh = null;
        _material = null;
        _depth = null;
        _reserved -= _bytes;
        _bytes = 0;
    }

    public void Update(Point3 light, bool changed, ShadowGroup group, float[] buffer, Aabb bounds)
    {
        // A camera move alone needs no bake. The atlas travels with its objects.
        // Remember rejected layouts too. Retry a budget miss only once its tiles fit.
        if (!changed && _light == light && (_waitingForBytes == 0 || _waitingForBytes > Budget - _reserved)) return;
        Clear();
        _light = light;
        if (light == default || group.Visible is < 2 or > 32 || group.Parts != 1) return;
        using var surfaces = _source.Get("_surfaces").AsGodotArray();
        using var data = surfaces[0].AsGodotDictionary();
        using var lods = data.TryGetValue("lods", out var levels) ? levels.AsGodotArray() : new global::Godot.Collections.Array();
        var columns = 1 + lods.Count / 2;
        var slots = new int[group.Visible];
        group.Gather(0, slots, out _, out _);
        var places = new Transform3D[slots.Length];
        var sun = Basis.LookingAt(new(light.X, light.Y, light.Z));
        var span = 0f;
        var box = _source.GetAabb();
        for (var i = 0; i < slots.Length; i++)
        {
            var a = buffer.AsSpan(slots[i] * CellBatch.Stride, CellBatch.Stride);
            places[i] = new(new(a[0], a[4], a[8]), new(a[1], a[5], a[9]), new(a[2], a[6], a[10]), new(a[3], a[7], a[11]));
            var size = (new Transform3D(sun.Transposed() * places[i].Basis, Vector3.Zero) * box).Size;
            span = Math.Max(span, Math.Max(size.X, size.Y));
        }

        if (ShadowTileGrid.Fit(columns, slots.Length, span, Budget) is not { } layout) return;
        if (layout.Bytes > Budget - _reserved)
        {
            _waitingForBytes = layout.Bytes;
            return;
        }

        using var arrays = _source.SurfaceGetArrays(0);
        var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indices = new int[columns][];
        indices[0] = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (indices[0].Length == 0) return;
        var stride = data["index_data"].AsByteArray().Length / indices[0].Length;
        if (stride is not (2 or 4)) return;
        var cuts = new float[columns - 1];
        for (var i = 1; i < columns; i++)
        {
            cuts[i - 1] = lods[2 * i - 2].AsSingle();
            var packed = lods[2 * i - 1].AsByteArray();
            indices[i] = stride == 4 ? MemoryMarshal.Cast<byte, int>(packed).ToArray()
                : Array.ConvertAll(MemoryMarshal.Cast<byte, ushort>(packed).ToArray(), static p => (int)p);
        }

        _reserved += layout.Bytes;
        _pending = new CancellationTokenSource();
        _ = Prepare(new(vertices, indices, places, sun, layout), cuts, bounds, _pending);
    }

    private async Task Prepare(Bake job, float[] cuts, Aabb bounds, CancellationTokenSource request)
    {
        var published = false;
        try
        {
            var atlas = await Task.Run(() => job.Render(request.Token));
            if (request.IsCancellationRequested || !GodotObject.IsInstanceValid(_owner) || !_owner.IsInsideTree()) return;
            Publish(atlas, job.Corners, job.Grid, cuts, bounds);
            _bytes = job.Grid.Bytes;
            published = true;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (_pending == request) Clear();
            GD.PushWarning($"Static shadow bake failed: {error.Message}");
        }
        finally
        {
            if (_pending == request) _pending = null;
            if (!published) _reserved -= job.Grid.Bytes;
            request.Dispose();
        }
    }

    private void Publish(StaticShadowDepth atlas, Vector3[] corners, ShadowTileGrid grid, float[] cuts, Aabb bounds)
    {
        var rows = corners.Length / 4;
        var columns = cuts.Length + 1;
        using var image = Image.CreateFromData(atlas.Width, atlas.Height,
            false, Image.Format.Rh, atlas.Pixels);
        _depth = ImageTexture.CreateFromImage(image);
        var shader = GD.Load<Shader>("res://shared/shaders/static_shadow.gdshader") ?? throw new InvalidDataException("Missing depth shader");
        _material = new ShaderMaterial { Shader = shader };
        _material.SetShaderParameter("static_depth", _depth);

        // Identical native LOD thresholds, bounds and bias. Each index buffer points to
        // a different column, so shadow cascades can choose different depth tiles.
        var vertices = new Vector3[corners.Length * columns];
        var uv = new Vector2[vertices.Length];
        using var lods = new global::Godot.Collections.Dictionary();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        for (var column = 0; column < columns; column++)
        {
            // Godot requires strictly smaller index buffers at later levels.
            // Trailing zero triangles let every level draw exactly one quad per copy.
            var indices = new int[rows * 6 + (columns - 1 - column) * 3];
            for (var row = 0; row < rows; row++)
            {
                var start = (column * rows + row) * 4;
                for (var k = 0; k < 4; k++)
                {
                    vertices[start + k] = corners[row * 4 + k];
                    uv[start + k] = new((grid.X(column, row) + (k & 1)) / (float)grid.Width, (grid.Y(row) + (k >> 1)) / (float)grid.Height);
                }

                Span<int> quad = indices.AsSpan(row * 6, 6);
                quad[0] = start;
                quad[1] = quad[3] = start + 1;
                quad[2] = quad[5] = start + 2;
                quad[4] = start + 3;
            }

            if (column == 0) arrays[(int)Mesh.ArrayType.Index] = indices;
            else lods[cuts[column - 1]] = indices;
        }

        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        _mesh = new ArrayMesh { CustomAabb = bounds };
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, lods: lods);
        _mesh.SurfaceSetMaterial(0, _material);
        _draw = new MeshInstance3D
        {
            Name = "StaticShadow", Mesh = _mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            Layers = _owner.Layers, LodBias = _owner.LodBias, CustomAabb = bounds,
        };
        _owner.AddChild(_draw);
        if (_owner is SceneryBatch batch) batch.CachedShadow = _draw;
        _owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    // Only value types and managed arrays cross the worker boundary.
    private sealed class Bake(Vector3[] vertices, int[][] indices, Transform3D[] places, Basis sun, ShadowTileGrid grid)
    {
        public ShadowTileGrid Grid => grid;
        public Vector3[] Corners { get; } = new Vector3[places.Length * 4];

        public StaticShadowDepth Render(CancellationToken cancel)
        {
            var atlas = new StaticShadowDepth(grid.Width, grid.Height, grid.Side);
            var projected = new Point3[vertices.Length];
            for (var row = 0; row < places.Length; row++)
            {
                var place = places[row];
                var basis = sun.Transposed() * place.Basis;
                var box = new Aabb(basis * vertices[0], Vector3.Zero);
                foreach (var vertex in vertices) box = box.Expand(basis * vertex);
                box = box.Grow(0.002f);
                for (var k = 0; k < 4; k++)
                {
                    var corner = box.Position + new Vector3((k & 1) * box.Size.X, (k >> 1) * box.Size.Y, 0);
                    Corners[row * 4 + k] = place.Origin + sun * corner;
                }

                for (var i = 0; i < vertices.Length; i++)
                {
                    var p = basis * vertices[i] - box.Position;
                    projected[i] = new(p.X / box.Size.X, p.Y / box.Size.Y, p.Z);
                }

                for (var column = 0; column < indices.Length; column++)
                {
                    cancel.ThrowIfCancellationRequested();
                    atlas.Bake(grid.X(column, row), grid.Y(row), projected, indices[column]);
                }
            }

            return atlas;
        }
    }
}
