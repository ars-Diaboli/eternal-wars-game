using EternalWars.Core.Domain.Presentation;
using Godot;
using SurfaceArray = Godot.Collections.Array;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Shadow meshes shared by every batch of one tree model on a level (ADR-706, ADR-711).</summary>
internal sealed class TreeShadowLevels(ArrayMesh source)
{
    private readonly Dictionary<(int Wood, int Leaves), (ArrayMesh Mesh, int Triangles)> _levels = [];
    private SurfaceArray? _surfaces;
    private LeafShadowLod? _cards;
    private TreeWindBounds? _bounds;
    private ShaderMaterial? _woodDepth;
    private ShaderMaterial? _leafDepth;
    private bool _fitted;
    private bool _measured;
    private int _available = 2;

    public (ArrayMesh? Mesh, int Triangles) For(int level, float budget, ref int leafLevel)
    {
        level = Math.Min(level, _available);
        if (level == 0) return default;
        // The wide-bounds comparison skips the wind fit.
        if (!_measured && budget > 0)
        {
            _measured = true;
            _cards = MeasureCards();
        }
        leafLevel = _cards?.Select(budget, leafLevel) ?? 0;
        if (_levels.TryGetValue((level, leafLevel), out var cached)) return cached;

        // Each variant edits nested dictionaries and wood LODs. Never edit the shared snapshot.
        using var surfaces = _surfaces?.Duplicate(deep: true) ?? source.Get("_surfaces").AsGodotArray();
        using var wood = surfaces[0].AsGodotDictionary();
        if (source.HasMeta(SceneryLod.ShadowWood))
        {
            // Level two replaces a cut below. Keep the saved family data immutable.
            wood["lods"] = source.GetMeta(SceneryLod.ShadowWood).AsGodotArray().Duplicate();
        }
        if (!wood.TryGetValue("lods", out var cuts) || !wood.TryGetValue("index_data", out var indices)
            || !wood.TryGetValue("index_count", out var count) || count.AsInt32() <= 0)
        {
            _available = 0;
            return default;
        }

        using var lods = cuts.AsGodotArray();
        _available = Math.Min(2, lods.Count / 2);
        level = Math.Min(level, _available);
        if (level == 0) return default;
        var stride = indices.AsByteArray().Length / count.AsInt32();
        var replacement = lods[(level * 2) - 1];
        var bytes = replacement.AsByteArray().Length;
        if (stride is not (2 or 4) || bytes == 0 || bytes % (stride * 3) != 0 || bytes / stride >= count.AsInt32())
        {
            _available = level - 1;
            return For(_available, budget, ref leafLevel);
        }

        wood["index_data"] = replacement;
        wood["index_count"] = bytes / stride;
        // Keep the imported switch distances, but never let the first switch
        // restore denser branches after the base has already reached level two.
        if (level == 2) lods[1] = replacement;
        // Colour LODs may cull overlapping cards. Only the shadow projection
        // budget may alter the canopy on this private shadow caster.
        using var leaves = surfaces[1].AsGodotDictionary();
        leaves.Remove("lods");
        if (leafLevel > 0 && _cards is not null)
        {
            var data = leaves["index_data"].AsByteArray();
            var width = data.Length / leaves["index_count"].AsInt32();
            var length = _cards.Compact(data, width, leafLevel);
            if (length < data.Length)
            {
                leaves["index_data"] = data[..length];
                leaves["index_count"] = length / width;
            }
        }

        var mesh = new ArrayMesh { ResourceName = source.ResourceName };
        mesh.Set("_surfaces", surfaces);
        if (!LaunchArguments.FullShadowMaterials) BindDepthMaterials(mesh);
        // Cache the estimate with the variant. Godot can still select a cheaper native LOD.
        var triangles = (mesh.SurfaceGetArrayIndexLen(0) + mesh.SurfaceGetArrayIndexLen(1)) / 3;
        return _levels[(level, leafLevel)] = (mesh, triangles);
    }

    // One pair per model across all batches and mesh variants (ADR-716).
    private void BindDepthMaterials(ArrayMesh mesh)
    {
        var wood = (ShaderMaterial)source.SurfaceGetMaterial(0);
        var leaves = (ShaderMaterial)source.SurfaceGetMaterial(1);
        // Opaque wood can skip fragment tests only when both sides cast.
        if (!wood.GetShaderParameter("cull_backfaces").AsBool() && !wood.GetShaderParameter("cull_frontfaces").AsBool())
        {
            _woodDepth ??= DepthMaterial(wood, cutout: false);
            mesh.SurfaceSetMaterial(0, _woodDepth);
        }

        _leafDepth ??= DepthMaterial(leaves, cutout: true);
        mesh.SurfaceSetMaterial(1, _leafDepth);
    }

    private static ShaderMaterial DepthMaterial(ShaderMaterial original, bool cutout)
    {
        var shader = GD.Load<Shader>(cutout ? "res://shared/shaders/tree_leaf_shadow.gdshader" : "res://shared/shaders/tree_wood_shadow.gdshader");
        var depth = new ShaderMaterial { Shader = shader };
        Copy("sway_base");
        Copy("sway_height");
        Copy("sway");
        if (cutout)
        {
            Copy("albedo");
            Copy("albedo_texture");
            Copy("alpha_scissor");
            Copy("leaf_mips_1_4");
            Copy("leaf_mips_5_8");
            Copy("use_vertex_colour");
            Copy("uv_scale");
            Copy("uv_offset");
            Copy("cull_backfaces");
            Copy("cull_frontfaces");
        }

        return depth;

        void Copy(StringName parameter) => depth.SetShaderParameter(parameter, original.GetShaderParameter(parameter));
    }

    // Fit only on a dirty instance upload. A camera move reuses this box (ADR-715).
    public Aabb ShadowBounds(Aabb box, Transform3D place)
    {
        if (!_fitted)
        {
            _fitted = true;
            _bounds = MeasureWind();
            // Read back the source once during fitting, before a pan requests a new variant.
            if (!LaunchArguments.FullLeafShadows) _surfaces = source.Get("_surfaces").AsGodotArray();
        }

        if (_bounds is null) return box;
        var basis = place.Basis;
        var (low, high) = _bounds.Fit(Point(basis.X), Point(basis.Y), Point(basis.Z));
        // Keep a millimetre for rounding at the model and map origins.
        var min = place.Origin + new Vector3(low.X, low.Y, low.Z) - (Vector3.One * 0.001f);
        var max = place.Origin + new Vector3(high.X, high.Y, high.Z) + (Vector3.One * 0.001f);
        return new Aabb(min, max - min);
    }

    private static System.Numerics.Vector3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    private TreeWindBounds? MeasureWind()
    {
        var box = source.GetAabb();
        var bounds = new TreeWindBounds(Point(box.Position), Point(box.Size), Foliage.PeakGust, Foliage.RiderStrength);
        for (var i = 0; i < source.GetSurfaceCount(); i++)
        {
            using var arrays = source.SurfaceGetArrays(i);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex];
            if (vertices.VariantType != Variant.Type.PackedVector3Array) return null;
            var positions = vertices.AsVector3Array();
            if (positions.Length == 0) return null;
            var material = (ShaderMaterial)source.SurfaceGetMaterial(i);
            var baseY = material.GetShaderParameter("sway_base").AsSingle();
            var height = material.GetShaderParameter("sway_height").AsSingle();
            var sway = material.GetShaderParameter("sway").AsSingle();
            foreach (var vertex in positions) bounds.Include(Point(vertex), baseY, height, sway);
            if (i == 1 && !_measured && !LaunchArguments.FullLeafShadows)
            {
                _measured = true;
                _cards = MeasureCards(arrays, positions, material, baseY, height);
            }
        }

        return bounds;
    }

    private LeafShadowLod? MeasureCards()
    {
        using var arrays = source.SurfaceGetArrays(1);
        var material = (ShaderMaterial)source.SurfaceGetMaterial(1);
        return MeasureCards(arrays, arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(), material,
            material.GetShaderParameter("sway_base").AsSingle(), material.GetShaderParameter("sway_height").AsSingle());
    }

    private LeafShadowLod? MeasureCards(SurfaceArray arrays, Vector3[] positions, ShaderMaterial material, float baseY, float height)
    {
        if (source.SurfaceGetPrimitiveType(1) != Mesh.PrimitiveType.Triangles || source.SurfaceGetArrayIndexLen(1) <= 0) return null;
        if (arrays[(int)Mesh.ArrayType.TexUV].VariantType != Variant.Type.PackedVector2Array) return null;
        if (material.GetShaderParameter("use_vertex_colour").AsBool() &&
            arrays[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.PackedColorArray &&
            arrays[(int)Mesh.ArrayType.Color].AsColorArray().Any(colour => colour.A != 1f)) return null;
        var uv = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        return new LeafShadowLod(
            Array.ConvertAll(positions, static p => new System.Numerics.Vector3(p.X, p.Y, p.Z)),
            Array.ConvertAll(uv, static p => new System.Numerics.Vector2(p.X, p.Y)), indices,
            baseY, height, Foliage.WindReach(source, null, out _));
    }

    public void Release()
    {
        foreach (var level in _levels.Values) level.Mesh.Dispose();
        _surfaces?.Dispose();
        _cards = null;
        _leafDepth?.Dispose();
        _woodDepth?.Dispose();
    }
}
