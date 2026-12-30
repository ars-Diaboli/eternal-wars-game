using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    // nature_tiers.gd extracts the imported texture channels in surface order.
    private const string NatureMaps = "nature_maps";
    private readonly HashSet<string> _queuedMaps = new(StringComparer.Ordinal);

    private string NatureTexture(string folder, Variant slot)
    {
        var light = Textures == ModelTextureSets.Light;
        var file = slot.VariantType == Variant.Type.PackedStringArray
            ? slot.AsStringArray()[light ? 1 : 0] : slot.AsString();
        return folder + (light ? "256/textures/" : "textures/") + file;
    }

    // Discover the selected images without instantiating the scene. The next viewer's
    // worker must never block on a second load while collecting a batch (ADR-628).
    private void Remember(string path, Resource resource, bool background)
    {
        _prefetched.Add(path, resource);
        if (resource is not PackedScene scene) return;
        var folder = path.GetBaseDir() + "/";
        if (folder is not (NatureFolder or ClutterFolder or Folder)) return;

        using var state = scene.GetState();
        for (var i = 0; i < state.GetNodePropertyCount(0); i++)
        {
            if (state.GetNodePropertyName(0, i) != "metadata/" + NatureMaps) continue;
            using var maps = state.GetNodePropertyValue(0, i).AsGodotArray();
            foreach (var surface in maps)
            {
                using var slots = surface.AsGodotDictionary();
                foreach (var file in slots.Values)
                {
                    var image = NatureTexture(folder, file);
                    if (_prefetched.ContainsKey(image)) continue;
                    if (background)
                    {
                        if (_queuedMaps.Add(image)) _upcoming.Enqueue(image);
                    }
                    else
                    {
                        _prefetched.Add(image, ResourceLoader.Load<Texture2D>(image));
                    }
                }
            }

            return;
        }
    }

    // A town only needs the mesh from a static prop. Instancing and freeing
    // an intermediate MeshInstance3D can synchronize the rendering server.
    // Match exactly a root and a single imported mesh. Keep the ordinary
    // hierarchy path for nested scenes, converted materials and other assets.
    private SceneryModel? PackedProp(string path, PackedScene file)
    {
        using var state = file.GetState();
        if (state.GetNodeCount() != 2 || state.GetNodeType(0) != "Node3D" || state.GetNodeType(1) != "MeshInstance3D")
            return null;
        static Variant Property(SceneState state, int node, string key)
        {
            for (int i = 0; i < state.GetNodePropertyCount(node); i++)
                if (state.GetNodePropertyName(node, i) == key) return state.GetNodePropertyValue(node, i);
            return default;
        }

        using var metadata = Property(state, 0, "metadata/" + NatureMaps);
        if (metadata.VariantType != Variant.Type.Array) return null;
        using var resource = Property(state, 1, "mesh");
        if (resource.AsGodotObject() is not ArrayMesh imported) return null;
        if (Enumerable.Range(0, imported.GetSurfaceCount()).Any(i =>
                imported.SurfaceGetMaterial(i)?.ResourceName.StartsWith("ew_", StringComparison.Ordinal) == true))
            throw new InvalidDataException($"Undeclared converted mesh {path}");

        using var transform = Property(state, 1, "transform");
        var place = transform.VariantType == Variant.Type.Transform3D ? transform.AsTransform3D() : Transform3D.Identity;
        var mesh = SceneryLod.LevelsFor(path) is { } levels && TakeResource(levels) is { } indices
            ? SceneryLod.Prepare(path, imported, indices) : imported;
        using var maps = metadata.AsGodotArray();
        return new SceneryModel([(PaintNature(NatureFolder, mesh, imported, maps), place)]);
    }

    private Mesh PaintNature(string folder, Mesh mesh, Mesh imported, Node root)
    {
        using var maps = root.GetMeta(NatureMaps).AsGodotArray();
        return PaintNature(folder, mesh, imported, maps);
    }

    private Mesh PaintNature(string folder, Mesh mesh, Mesh imported, global::Godot.Collections.Array maps)
    {
        if (maps.Count != mesh.GetSurfaceCount()) throw new InvalidDataException($"Missing maps on {mesh.ResourceName}");
        if (mesh == imported) mesh = (Mesh)mesh.Duplicate();
        for (var i = 0; i < maps.Count; i++)
        {
            var material = (BaseMaterial3D)mesh.SurfaceGetMaterial(i).Duplicate();
            using var slots = maps[i].AsGodotDictionary();
            foreach (var (channel, file) in slots)
            {
                var image = NatureTexture(folder, file);
                var texture = TakeResource(image) as Texture2D ?? throw new InvalidDataException($"Missing nature map {image}");
                material.SetTexture((BaseMaterial3D.TextureParam)channel.AsInt32(), texture);
            }

            mesh.SurfaceSetMaterial(i, material);
        }

        if (folder is NatureFolder or ClutterFolder) TintByVertices(mesh);
        return mesh;
    }
}
