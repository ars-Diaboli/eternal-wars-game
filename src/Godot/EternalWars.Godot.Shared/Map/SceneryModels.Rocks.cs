using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private readonly Dictionary<string, SceneryModel> _rocks = new(StringComparer.Ordinal);

    private static string RockMeshName(string name) => RockArt.For(name)?.Mesh ?? name;

    private static string ScreeFolder(ScreeArt art) => art.Mesh.StartsWith("scenery_", StringComparison.Ordinal)
        ? Folder : art.Mesh.StartsWith("clutter_", StringComparison.Ordinal) ? ClutterFolder : NatureFolder;

    private string FinishPrefix(string folder, string texture)
    {
        var prefix = folder + (Textures == ModelTextureSets.Light ? "256/" : "") + "textures/" + texture;
        return ResourceLoader.Exists(prefix + "_albedo.png") ? prefix : folder + "textures/" + texture;
    }

    private SceneryModel? LoadScree(string name, ScreeArt art)
    {
        var conifer = art.Mesh.StartsWith("tree_", StringComparison.Ordinal);
        var declared = MaterialCatalog.Default.For(name) is not null;
        // A declared variant already carries its own textures. Cache the swaying copy with its finish IDs.
        var source = Load(ScreeFolder(art), art.Mesh, declared && conifer ? 0.05f : 0f, name, tree: conifer);
        if (source is null || declared || name == art.Mesh && art.Mesh == ScreeArt.Shared)
        {
            return source;
        }

        var (mesh, local) = source.Parts.Single();
        BaseMaterial3D? material;
        if (conifer)
        {
            // Keep the bark, cutout and wind shader on separate surfaces.
            var boundsY = mesh.GetAabb();
            mesh = Foliage.Swaying(mesh, boundsY.Position.Y, boundsY.Size.Y, 0.05f, tree: true);
            var light = Folder + "256/" + art.Texture;
            var path = Textures == ModelTextureSets.Light && ResourceLoader.Exists(light) ? light : Folder + art.Texture;
            if (mesh.SurfaceGetMaterial(1) is ShaderMaterial needles)
            {
                needles.SetShaderParameter("albedo_texture", GD.Load<Texture2D>(path));
            }

            material = null;
        }
        else if (art.Texture.StartsWith("textures/", StringComparison.Ordinal))
        {
            material = Finish(mesh, art.Texture);
        }
        else if (art.Mesh == "obstacle_bald_cypress")
        {
            // A global override would paint the trunk and roots with the leaf cutout.
            mesh = (Mesh)mesh.Duplicate();
            string[] layers = ["backwater", "bark", "foliage"];
            for (var i = 0; i < layers.Length; i++)
            {
                var layer = (BaseMaterial3D)mesh.SurfaceGetMaterial(i).Duplicate();
                var path = FinishPrefix(NatureFolder, name + "_" + layers[i]);
                layer.AlbedoTexture = GD.Load<Texture2D>(path + "_albedo.png");
                mesh.SurfaceSetMaterial(i, layer);
            }

            material = null;
        }
        else
        {
            material = (BaseMaterial3D)mesh.SurfaceGetMaterial(0).Duplicate();
            var prefix = FinishPrefix(art.Texture.StartsWith("clutter_", StringComparison.Ordinal) ? ClutterFolder : NatureFolder, art.Texture);

            material.AlbedoTexture = GD.Load<Texture2D>(prefix + "_albedo.png");
            material.NormalTexture = GD.Load<Texture2D>(prefix + "_normal.png");
            material.RoughnessTexture = material.MetallicTexture = GD.Load<Texture2D>(prefix + "_orm.png");
            material.AlbedoColor = new Color(name switch
            {
                "obstacle_river_shingle" => "817a6e",
                "obstacle_sea_cobbles" => "b3a78c",
                "obstacle_salt_ridge" => "f3ead4",
                "obstacle_lichen_crown" => "e4e0bd",
                _ => "4d3633",
            });
        }

        // The source has very dark obsidian vertex colours, unsuitable for the other palettes.
        if (material is not null)
        {
            material.VertexColorUseAsAlbedo = art.Mesh.StartsWith("scenery_", StringComparison.Ordinal) || art.Mesh == "obstacle_riven_tor";
        }
        var turn = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(art.Degrees)), Vector3.Zero);
        var rotated = turn * local;
        var bounds = rotated * mesh.GetAabb();
        var size = new Vector3(art.Width, art.Height, art.Depth);
        var scale = size / bounds.Size;
        var offset = conifer || art.Mesh == "obstacle_bald_cypress" || art.Mesh.StartsWith("scenery_", StringComparison.Ordinal)
            ? Vector3.Zero : (Vector3.Up * size.Y * 0.5f) - bounds.GetCenter() * scale;
        var fit = new Transform3D(Basis.FromScale(scale), offset);
        return _variants[name] = new SceneryModel([(mesh, fit * rotated)], material);
    }

    private SceneryModel? LoadRockOrModel(string name, float? sway = 0f)
    {
        if (_rocks.TryGetValue(name, out var cached))
        {
            return cached;
        }

        if (RockArt.For(name) is not { } rock || rock.Mesh == name)
        {
            return Load(Folder, name, sway);
        }

        if (Load(Folder, rock.Mesh, 0f) is not { } source ||
            source.Parts[0].Mesh.SurfaceGetMaterial(0) is not BaseMaterial3D original)
        {
            return null;
        }

        // A shallow copy keeps the imported PBR channel mapping and the shared mesh intact.
        var material = (BaseMaterial3D)original.Duplicate();
        var prefix = Folder + (Textures == ModelTextureSets.Light ? "256/" : "") + "textures/" + rock.Texture;
        if (!ResourceLoader.Exists(prefix + "_albedo.png"))
        {
            prefix = Folder + "textures/" + rock.Texture;
        }

        material.AlbedoTexture = GD.Load<Texture2D>(prefix + "_albedo.png");
        material.NormalTexture = GD.Load<Texture2D>(prefix + "_normal.png");
        var orm = GD.Load<Texture2D>(prefix + "_orm.png");
        material.AOTexture = material.RoughnessTexture = material.MetallicTexture = orm;
        if (rock.Texture.EndsWith("_fire", StringComparison.Ordinal))
        {
            material.EmissionEnabled = true;
            material.Emission = Colors.White;
            material.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply;
            material.EmissionEnergyMultiplier = 1.1f;
            material.EmissionTexture = GD.Load<Texture2D>(prefix + "_emissive.png");
        }

        var basis = new Basis(Vector3.Up, Mathf.DegToRad(rock.Degrees));
        var turn = new Transform3D(rock.Mirror ? basis.Scaled(new Vector3(-1, 1, 1)) : basis, Vector3.Zero);
        return _rocks[name] = new SceneryModel(source.Parts.Select(p => (p.Mesh, turn * p.Place)).ToList(), material);
    }
}
