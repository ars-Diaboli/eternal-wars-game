using System.Runtime.InteropServices;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private readonly Dictionary<ArrayMesh, ArrayMesh> _reversed = [];

    // Godot chooses the front face for a whole MultiMesh, not each instance (ADR-594).
    // Use the final transform: a catalog reflection and an editor flip can cancel.
    public Mesh ForInstance(Mesh mesh, Transform3D transform) =>
        transform.Basis.Determinant() < 0 && mesh is ArrayMesh source ? Reversed(source) : mesh;

    private ArrayMesh Reversed(ArrayMesh source)
    {
        if (_reversed.TryGetValue(source, out var cached))
        {
            return cached;
        }

        // ArrayMesh's serialized surfaces retain the packed vertex streams, materials and LOD
        // thresholds exactly. Only the triangle indices change, including the shadow pass.
        var surfaces = source.Get("_surfaces").AsGodotArray();
        foreach (var item in surfaces)
        {
            var surface = item.AsGodotDictionary();
            if ((Mesh.PrimitiveType)surface["primitive"].AsInt32() != Mesh.PrimitiveType.Triangles)
            {
                continue;
            }

            var indices = surface["index_data"].AsByteArray();
            var width = indices.Length / surface["index_count"].AsInt32();
            surface["index_data"] = ReverseTriangles(indices, width);
            if (surface.TryGetValue("lods", out var levels))
            {
                ReverseLevels(levels.AsGodotArray(), width);
            }
        }

        // Keep mirrored instances attributable to their source in geometry captures.
        var copy = new ArrayMesh { ResourceName = source.ResourceName };
        copy.Set("_surfaces", surfaces);
        SceneryLod.CopyBias(source, copy);
        if (source.HasMeta(SceneryLod.ShadowWood))
        {
            using var lods = source.GetMeta(SceneryLod.ShadowWood).AsGodotArray().Duplicate();
            using var wood = surfaces[0].AsGodotDictionary();
            ReverseLevels(lods, wood["index_data"].AsByteArray().Length / wood["index_count"].AsInt32());
            copy.SetMeta(SceneryLod.ShadowWood, lods);
        }
        if (source.ShadowMesh is { } shadow)
        {
            copy.ShadowMesh = Reversed(shadow);
        }

        return _reversed[source] = copy;
    }

    private static void ReverseLevels(global::Godot.Collections.Array lods, int width)
    {
        // Alternating distance and packed index buffer for each level.
        for (var i = 1; i < lods.Count; i += 2)
        {
            lods[i] = ReverseTriangles(lods[i].AsByteArray(), width);
        }
    }

    private static byte[] ReverseTriangles(byte[] data, int width)
    {
        if (width == sizeof(ushort))
        {
            Flip(MemoryMarshal.Cast<byte, ushort>(data.AsSpan()));
        }
        else
        {
            Flip(MemoryMarshal.Cast<byte, uint>(data.AsSpan()));
        }

        return data;

        static void Flip<T>(Span<T> indices)
        {
            for (var i = 0; i < indices.Length; i += 3)
            {
                (indices[i], indices[i + 1]) = (indices[i + 1], indices[i]);
            }
        }
    }
}
