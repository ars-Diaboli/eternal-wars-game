using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Assemble the authored exterior once per look. Only the cloth receives instance dye.</summary>
internal sealed class MapTownModels(SceneryModels scenery)
{
    private const string Folder = "res://shared/models/map-towns/";
    private readonly Dictionary<(string Town, int Tier), SceneryModel?> _models = [];
    private readonly Dictionary<(string Key, string Finish), Mesh> _parts = [];
    private readonly Dictionary<(string Town, string Finish), ShaderMaterial> _materials = [];
    private readonly Surfaces? _surfaces = Surfaces.Load();
    private ShaderMaterial? _wall;

    public static bool IsFlag(Mesh mesh) => mesh.ResourceName == "town_standards";

    public SceneryModel? Find(string faction, int tier)
    {
        if (_models.TryGetValue((faction, tier), out var cached)) return cached;
        return _models[(faction, tier)] = Assemble(faction, tier);
    }

    private SceneryModel? Assemble(string faction, int tier)
    {
        if (_surfaces is null) return null;
        var path = $"{Folder}{faction}_{tier}.res";
        if (!ResourceLoader.Exists(path)) return null;
        // The layout is a wall mesh with a small cloth mesh and placements keyed by
        // source path. Keep the two painted meshes local to this view's cache.
        if (ResourceLoader.Load<ArrayMesh>(path, cacheMode: ResourceLoader.CacheMode.Ignore) is not { } wall)
            return null;
        using var placements = wall.GetMeta("placements").AsGodotDictionary();
        var border = wall.GetMeta("border").AsStringArray();
        var cloth = wall.GetMeta("flags").As<ArrayMesh>();
        wall.SurfaceSetMaterial(0, _wall ??= Wall(_surfaces));
        cloth.ResourceName = "town_standards";
        List<(Mesh, Transform3D)> parts = [(wall, Transform3D.Identity), (cloth, Transform3D.Identity)];
        foreach (var (source, positions) in placements)
        {
            var key = source.AsString();
            var mesh = key.StartsWith("towns/", StringComparison.Ordinal)
                ? Building(key, faction, _surfaces)
                : Prop(key, faction, border.Contains(key));
            if (mesh is null) return null;
            using var transforms = positions.AsGodotArray();
            foreach (var transform in transforms) parts.Add((mesh, transform.AsTransform3D()));
        }

        return new SceneryModel(parts);
    }

    private Mesh? Building(string key, string faction, Surfaces surfaces)
    {
        if (_parts.TryGetValue((key, faction), out var cached)) return cached;
        using var packed = GD.Load<PackedScene>($"res://shared/models/{key}.glb");
        if (packed is null) return null;
        var root = packed.Instantiate<Node3D>();
        try
        {
            var building = root as MeshInstance3D ??
                root.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>().FirstOrDefault();
            if (building?.Mesh is not { } original) return null;
            // Do not change the town screen's shared glTF resource.
            var mesh = (Mesh)original.Duplicate();
            for (var i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                if (original.SurfaceGetMaterial(i) is not StandardMaterial3D source) continue;
                var name = source.ResourceName;
                if (!_materials.TryGetValue((faction, name), out var finish))
                {
                    finish = name is "Glow" or "Ember" ? TownFinishes.Light(faction) : Architecture(source, faction, surfaces);
                    _materials[(faction, name)] = finish;
                }
                mesh.SurfaceSetMaterial(i, finish);
            }
            if (key.EndsWith("/blacksmith_1", StringComparison.Ordinal)) mesh.SetMeta("town_forge", true);
            return _parts[(key, faction)] = mesh;
        }
        finally
        {
            root.Free();
        }
    }

    private Mesh? Prop(string key, string faction, bool border)
    {
        var name = key.GetFile();
        var house = name.StartsWith("building_", StringComparison.Ordinal);
        var beech = faction == TownIds.Sylvan && name.StartsWith("tree_", StringComparison.Ordinal);
        var paint = house || beech ? faction : "";
        if (_parts.TryGetValue((key, paint), out var cached)) return cached;
        var folder = key.StartsWith("nature/", StringComparison.Ordinal) ? SceneryModels.NatureFolder : SceneryModels.Folder;
        if (scenery.Load(folder, name, 0) is not { } source) return null;
        var original = source.Parts[0].Mesh;
        var detail = $"{Folder}detail/{name}.res";
        var mesh = ResourceLoader.Exists(detail)
            ? ResourceLoader.Load<ArrayMesh>(detail, cacheMode: ResourceLoader.CacheMode.Ignore)
            : (Mesh)original.Duplicate();
        if (mesh.GetSurfaceCount() != original.GetSurfaceCount())
            throw new InvalidDataException($"Rebake map town detail for {name}");
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var material = source.Material ?? original.SurfaceGetMaterial(i);
            if ((house || beech) && material is BaseMaterial3D basePaint)
            {
                var copy = (BaseMaterial3D)basePaint.Duplicate();
                if (house)
                {
                    // Retain the house's own tiered texture atlas. Roof tiles
                    // and plaster need to read at the same angle as the keep.
                    copy.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
                    copy.NormalScale = 1.12f;
                    copy.Roughness = .86f;
                }
                copy.AlbedoColor = new Color(beech ? "719447" : faction switch
                {
                    TownIds.Sylvan => "c8d9a5", TownIds.Academy => "eef0ff", TownIds.Necropolis => "c8cee4",
                    TownIds.Inferno => "ffb58f", TownIds.Dungeon => "c5b2fc", TownIds.Stronghold => "f9c38b",
                    TownIds.SwampBestiary => "cfdcb6", _ => "ebdbc3",
                });
                material = copy;
            }
            mesh.SurfaceSetMaterial(i, material);
        }
        if (border) mesh.SetMeta("town_border", true);
        return _parts[(key, paint)] = mesh;
    }

    private sealed record Surfaces(Texture2D Stone, Texture2D Wood, Texture2D Fibres, Texture2D Normal, Texture2D Orm)
    {
        public static Surfaces? Load() =>
            Filtered("stone") is { } stone && Filtered("grain") is { } wood &&
            Filtered("grain", woodRelief: true) is { } fibres &&
            Filtered("normal") is { } normal && Filtered("orm") is { } orm
                ? new(stone, wood, fibres, normal, orm) : null;
    }

    // The four 256 px workshop maps have no mip chain. Filter once per map view
    // for the small projected buildings without changing the shared imports.
    private static ImageTexture? Filtered(string channel, bool woodRelief = false)
    {
        var path = $"res://shared/models/objects/textures/object_quarry_{channel}.png";
        if (!ResourceLoader.Exists(path)) return null;
        using var image = ImportedPictures.Read(path, out _) ?? GD.Load<Texture2D>(path)?.GetImage();
        if (image is null || image.IsEmpty()) return null;
        if (image.IsCompressed() && image.Decompress() != Error.Ok) return null;
        // Follow the painted fibres instead of embossing wood with quarry pits.
        if (woodRelief) image.BumpMapToNormalMap(1.7f);
        if (image.GenerateMipmaps(woodRelief || channel == "normal") != Error.Ok) return null;
        return ImageTexture.CreateFromImage(image);
    }

    private static ShaderMaterial Architecture(StandardMaterial3D source, string faction, Surfaces surfaces)
    {
        var material = TownFinishes.Create(source, faction);
        material.SetShaderParameter("miniature", true);
        var wood = source.ResourceName == "Timber";
        material.SetShaderParameter("paint", wood ? surfaces.Wood : surfaces.Stone);
        material.SetShaderParameter("relief", wood ? surfaces.Fibres : surfaces.Normal);
        material.SetShaderParameter("orm", surfaces.Orm);
        return material;
    }

    private static ShaderMaterial Wall(Surfaces surfaces)
    {
        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_town_wall.gdshader") };
        stone.SetShaderParameter("finish", surfaces.Stone);
        stone.SetShaderParameter("grain", surfaces.Wood);
        stone.SetShaderParameter("fibres", surfaces.Fibres);
        stone.SetShaderParameter("relief", surfaces.Normal);
        stone.SetShaderParameter("orm", surfaces.Orm);
        return stone;
    }
}
