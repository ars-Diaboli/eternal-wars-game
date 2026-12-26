using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    private readonly Dictionary<string, SceneryModel> _variants = [];
    private readonly Dictionary<(Mesh, string, string?), BaseMaterial3D> _finishes = [];

    private static string VariantMesh(string name) =>
        WallArt.For(name) is not null ? WallArt.Segment : TerrainArt.For(name)?.Mesh ?? RockMeshName(name);

    private string SceneryTexture(string texture)
    {
        var light = Folder + "256/" + texture;
        return Textures == ModelTextureSets.Light && ResourceLoader.Exists(light) ? light : Folder + texture;
    }

    private BaseMaterial3D Finish(Mesh mesh, string texture, string? emission = null)
    {
        if (!_finishes.TryGetValue((mesh, texture, emission), out var finish))
        {
            finish = (BaseMaterial3D)mesh.SurfaceGetMaterial(0).Duplicate();
            finish.AlbedoTexture = (Texture2D)TakeResource(SceneryTexture(texture));
            finish.VertexColorUseAsAlbedo = true;
            if (TerrainArt.ReliefFor(texture) is { } relief)
            {
                // Preserve the imported tangent scale and packed R/G/B channel selectors.
                finish.NormalTexture = (Texture2D)TakeResource(SceneryTexture(relief + "_normal.png"));
                var orm = (Texture2D)TakeResource(SceneryTexture(relief + "_orm.png"));
                finish.AOTexture = finish.RoughnessTexture = finish.MetallicTexture = orm;
            }

            if (emission is not null)
            {
                finish.EmissionEnabled = true;
                finish.Emission = Colors.White;
                finish.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply;
                finish.EmissionTexture = (Texture2D)TakeResource(Folder + emission);
            }
            _finishes[(mesh, texture, emission)] = finish;
        }

        return finish;
    }

    private SceneryModel? LoadVariant(string variant)
    {
        if (_variants.TryGetValue(variant, out var cached))
        {
            return cached;
        }

        if (ScreeArt.For(variant) is { } scree)
        {
            return LoadScree(variant, scree);
        }

        if (TerrainArt.For(variant) is { } art)
        {
            if (Load(Folder, art.Mesh, 0f) is not { } source)
            {
                return null;
            }

            var basis = new Basis(Vector3.Up, Mathf.DegToRad(art.Degrees));
            var pose = new Transform3D(art.Mirror ? basis.Scaled(new Vector3(-1, 1, 1)) : basis, Vector3.Zero);
            var placed = source.Parts.Select(p => (p.Mesh, pose * p.Place)).ToList();
            return _variants[variant] = new SceneryModel(placed, Finish(source.Parts[0].Mesh, art.Texture, art.EmissionTexture));
        }

        if (WallArt.For(variant) is not { } wall)
        {
            return LoadRockOrModel(variant);
        }

        if (Load(Folder, WallArt.Segment, 0f) is not { } segment)
        {
            return null;
        }

        // All lengths and both diagonals use the same GPU mesh. Batches choose a material per ground.
        var (mesh, local) = segment.Parts.Single();
        var turn = new Basis(Vector3.Up, -wall.Angle) * Basis.FromScale(new Vector3(wall.SegmentLength, 1f, 1f));
        var parts = wall.Cells.Select(c => (mesh, new Transform3D(turn, new Vector3(c.X, 0, c.Z) * MapSpace.TileSize) * local));
        return _variants[variant] = new SceneryModel(parts.ToList(), Finish(mesh, wall.Texture));
    }
}
