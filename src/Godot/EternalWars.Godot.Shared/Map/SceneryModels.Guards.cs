using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private readonly Dictionary<string, (string Mesh, string Paint)?> _guardFiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _guardScenes = new(StringComparer.Ordinal);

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

    private string? GuardScene(string id)
    {
        if (_guardScenes.TryGetValue(id, out var cached)) return cached;
        if (!CreatureCatalog.Default.Contains(new(id))) return null;
        var path = CreatureMesh.PathFor(id);
        return _guardScenes[id] = ResourceLoader.Exists(path) ? path : null;
    }

    private void IncludeGuard(string id, HashSet<string> paths)
    {
        if (GuardScene(id) is not { } path || _loaded.ContainsKey(path) || !paths.Add(path)) return;
        if (GuardLevels(id) is { } levels) paths.Add(levels);
    }

    private static string? GuardLevels(string id) => SceneryLod.ActorLevels("guard_" + id.Replace('.', '_'));

    public SceneryModel? MapGuard(CreatureDefinition creature)
    {
        if (GuardScene(creature.Id.Value) is not { } path) return null;
        if (_loaded.TryGetValue(path, out var guard)) return guard;
        if (TakeResource(path) is PackedScene scene)
        {
            var levels = GuardLevels(creature.Id.Value) is { } resource ? TakeResource(resource) : null;
            guard = GuardSkin.Create(creature, scene, levels);
        }
        return _loaded[path] = guard;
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
