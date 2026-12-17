using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private const string ModelRoot = "res://shared/models/";
    private readonly Dictionary<(string Id, int Tier), StandardMaterial3D> _materials = [];
    private readonly Dictionary<(string Path, string Finishes, int Tier, float Wind), SceneryModel> _prepared = [];

    private readonly Dictionary<SceneryModel, SceneryModel> _snow = [];

    // Apply after resolving shared geometry, needle textures and wind. Never edit a summer mesh (ADR-604).
    public SceneryModel SnowCovered(SceneryModel source)
    {
        if (_snow.TryGetValue(source, out var cached))
        {
            return cached;
        }

        return _snow[source] = new SceneryModel([.. source.Parts.Select(p =>
        {
            var bounds = p.Mesh.GetAabb();
            return (Foliage.Swaying(p.Mesh, bounds.Position.Y, bounds.Size.Y, 0f, snow: true, finish: source.Material), p.Place);
        })]);
    }

    private void PrefetchFinishes(string variant)
    {
        if (MaterialCatalog.Default.For(variant) is not { } binding)
        {
            return;
        }

        foreach (var slot in binding.Slots)
        {
            var path = ModelRoot + slot.Finish.PathFor(Textures);
            if (!_materials.ContainsKey((slot.Finish.Id, Textures)) && !_requested.Contains(path)
                && ResourceLoader.LoadThreadedRequest(path) == Error.Ok)
            {
                _requested.Add(path);
            }
        }
    }

    private StandardMaterial3D MaterialFor(MaterialFinish finish)
    {
        var key = (finish.Id, Textures);
        if (_materials.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var path = ModelRoot + finish.PathFor(Textures);
        var material = (_requested.Remove(path) ? ResourceLoader.LoadThreadedGet(path) : ResourceLoader.Load(path))
            as StandardMaterial3D ?? throw new InvalidDataException($"Missing finish {path}");
        bool Matches(Texture2D? texture, string stem) =>
            stem == "-" ? texture is null : texture?.ResourcePath == ModelRoot + MaterialFinish.MapPath(stem, Textures);
        var transparency = finish.Cutout ? BaseMaterial3D.TransparencyEnum.AlphaScissor : BaseMaterial3D.TransparencyEnum.Disabled;
        if (material.VertexColorUseAsAlbedo != finish.VertexTint || material.NormalEnabled != finish.Detailed ||
            material.Transparency != transparency || finish.Cutout && !Mathf.IsEqualApprox(material.AlphaScissorThreshold, 0.39f) ||
            material.CullMode != (finish.DoubleSided ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back) ||
            !Matches(material.AlbedoTexture, finish.Albedo) || !Matches(material.NormalTexture, finish.Normal) ||
            !Matches(material.RoughnessTexture, finish.Orm) || !Matches(material.MetallicTexture, finish.Orm) ||
            finish.Detailed && (material.RoughnessTextureChannel != BaseMaterial3D.TextureChannel.Green ||
            material.MetallicTextureChannel != BaseMaterial3D.TextureChannel.Blue))
        {
            throw new InvalidDataException($"Incorrect maps, tier or channels on {path}");
        }

        return _materials[key] = material;
    }

    // One imported part for converted nature meshes. Never edit a surface on that source or a cached finish.
    private SceneryModel Prepare(string path, SceneryModel source, MaterialBinding? binding, float wind)
    {
        if (binding is null && wind == 0f)
        {
            return source;
        }

        var key = (path, binding?.FinishKey ?? "", Textures, wind);
        if (_prepared.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var parts = source.Parts.ToList();
        if (binding is not null)
        {
            var (original, place) = parts.Single();
            binding.ValidateSlots(Enumerable.Range(0, original.GetSurfaceCount())
                .Select(i => original.SurfaceGetMaterial(i)?.ResourceName ?? ""));
            var copy = (Mesh)original.Duplicate();
            for (var i = 0; i < binding.Slots.Count; i++)
            {
                var finish = binding.Slots[i].Finish;
                var required = Mesh.ArrayFormat.FormatTexUV | Mesh.ArrayFormat.FormatNormal |
                    (finish.VertexTint ? Mesh.ArrayFormat.FormatColor : 0);
                if (original is not ArrayMesh mesh || (mesh.SurfaceGetFormat(i) & required) != required)
                {
                    throw new InvalidDataException($"Missing UV, normal or colour on {path} surface {i}");
                }

                copy.SurfaceSetMaterial(i, MaterialFor(finish));
            }

            parts[0] = (copy, place);
        }

        return _prepared[key] = new SceneryModel(Sway(wind, parts));
    }
}
