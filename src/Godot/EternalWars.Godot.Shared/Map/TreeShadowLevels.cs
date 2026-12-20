using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Shadow meshes shared by every batch of one tree model on a level (ADR-706, ADR-711).</summary>
internal sealed class TreeShadowLevels(ArrayMesh source)
{
    private readonly Dictionary<(int Wood, int Leaves), ArrayMesh> _levels = [];
    private LeafShadowLod? _cards;
    private bool _measured;
    private int _available = 2;

    public ArrayMesh? For(int level, float budget, ref int leafLevel)
    {
        level = Math.Min(level, _available);
        if (level == 0) return null;
        if (!_measured && budget > 0)
        {
            _measured = true;
            _cards = MeasureCards();
        }
        leafLevel = _cards?.Select(budget, leafLevel) ?? 0;
        if (_levels.TryGetValue((level, leafLevel), out var cached)) return cached;

        // Only replace indices on a private surface description. The visible mesh,
        // alpha texture, vertex streams and wind shader remain shared.
        using var surfaces = source.Get("_surfaces").AsGodotArray();
        using var wood = surfaces[0].AsGodotDictionary();
        if (!wood.TryGetValue("lods", out var cuts) || !wood.TryGetValue("index_data", out var indices)
            || !wood.TryGetValue("index_count", out var count) || count.AsInt32() <= 0)
        {
            _available = 0;
            return null;
        }

        using var lods = cuts.AsGodotArray();
        _available = Math.Min(2, lods.Count / 2);
        level = Math.Min(level, _available);
        if (level == 0) return null;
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
        if (leafLevel > 0 && _cards is not null)
        {
            using var leaves = surfaces[1].AsGodotDictionary();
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
        return _levels[(level, leafLevel)] = mesh;
    }

    private LeafShadowLod? MeasureCards()
    {
        if (source.SurfaceGetPrimitiveType(1) != Mesh.PrimitiveType.Triangles || source.SurfaceGetArrayIndexLen(1) <= 0) return null;
        using var arrays = source.SurfaceGetArrays(1);
        if (arrays[(int)Mesh.ArrayType.TexUV].VariantType != Variant.Type.PackedVector2Array) return null;
        var material = (ShaderMaterial)source.SurfaceGetMaterial(1);
        if (material.GetShaderParameter("use_vertex_colour").AsBool() &&
            arrays[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.PackedColorArray &&
            arrays[(int)Mesh.ArrayType.Color].AsColorArray().Any(colour => colour.A != 1f)) return null;
        var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uv = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        return new LeafShadowLod(
            Array.ConvertAll(positions, static p => new System.Numerics.Vector3(p.X, p.Y, p.Z)),
            Array.ConvertAll(uv, static p => new System.Numerics.Vector2(p.X, p.Y)), indices,
            material.GetShaderParameter("sway_base").AsSingle(), material.GetShaderParameter("sway_height").AsSingle(),
            Foliage.WindReach(source, null, out _));
    }

    public void Release()
    {
        foreach (var mesh in _levels.Values) mesh.Dispose();
    }
}
