using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private readonly Dictionary<string, (string Mesh, string Paint)?> _guardFiles = new(StringComparer.Ordinal);

    public SceneryModel? FindGuard(string id) =>
        GuardFiles(id) is { } files ? LoadSource(files.Mesh, false, files.Paint) : null;

    private (string Mesh, string Paint)? GuardFiles(string id)
    {
        if (!_guardFiles.TryGetValue(id, out var files))
        {
            files = ModelTextureSets.Guard(GuardFolder, id, Textures);
            if (files is { } pair && (!ResourceLoader.Exists(pair.Mesh) || !ResourceLoader.Exists(pair.Paint))) files = null;
            _guardFiles[id] = files;
        }

        return files;
    }

    private void IncludeGuard(string id, HashSet<string> paths)
    {
        if (GuardFiles(id) is not { } files || _loaded.ContainsKey(files.Mesh)) return;
        paths.Add(files.Mesh);
        paths.Add(files.Paint);
    }

    private Mesh PaintGuard(Mesh mesh, Mesh imported, string path)
    {
        // The levelled mesh belongs to this view. The fallback can still be the
        // shared scene resource, also in use by another texture tier.
        if (mesh == imported) mesh = (Mesh)mesh.Duplicate();
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/guard_idle.gdshader") };
        material.SetShaderParameter("paint", (Texture2D)TakeResource(path));
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}
