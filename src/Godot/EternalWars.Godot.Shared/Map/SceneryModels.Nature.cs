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

    private Mesh PaintNature(string folder, Mesh mesh, Mesh imported, Node root)
    {
        using var maps = root.GetMeta(NatureMaps).AsGodotArray();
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
