using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Shadow meshes shared by every batch of one tree model on a level (ADR-706).</summary>
internal sealed class TreeShadowLevels(ArrayMesh source)
{
    private readonly ArrayMesh?[] _levels = new ArrayMesh?[2];
    private int _available = 2;

    public ArrayMesh? For(int level)
    {
        level = Math.Min(level, _available);
        if (level == 0) return null;
        if (_levels[level - 1] is { } cached) return cached;

        // Read a private surface description. Retain the original vertex streams, foliage
        // shader, materials and complete leaf surface. Only replace the wood indices.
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
            return For(_available);
        }

        wood["index_data"] = replacement;
        wood["index_count"] = bytes / stride;
        // Keep the imported switch distances, but never let the first switch
        // restore denser branches after the base has already reached level two.
        if (level == 2) lods[1] = replacement;
        var mesh = new ArrayMesh { ResourceName = source.ResourceName };
        mesh.Set("_surfaces", surfaces);
        return _levels[level - 1] = mesh;
    }

    public void Release()
    {
        foreach (var mesh in _levels) mesh?.Dispose();
    }
}
