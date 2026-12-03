using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Ground-centred, single-mesh clutter models, shared by every map level.</summary>
internal sealed class ClutterModels
{
    private const string Folder = "res://shared/models/clutter/";
    private readonly List<Model> _models = [];
    private readonly Dictionary<ClutterKind, int> _generic = [];
    private readonly Dictionary<TerrainType, int[]> _variants = [];

    public ClutterModels(IReadOnlyDictionary<ClutterKind, (Mesh Mesh, float Lift)> standIns)
    {
        var files = ResourceLoader.ListDirectory(Folder).Order(StringComparer.Ordinal).ToArray();
        foreach (var (kind, fallback) in standIns)
        {
            var file = kind switch
            {
                ClutterKind.Tuft => "tufts",
                ClutterKind.Flower => "flowers",
                ClutterKind.Reed => "reeds",
                ClutterKind.Bone => "bones",
                _ => "pebbles",
            };
            _generic[kind] = _models.Count;
            _models.Add(Load($"clutter_{file}.glb", tint: true) ?? new Model(fallback.Mesh, fallback.Lift, Tint: true));
        }

        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            var prefix = $"clutter_{AdventureMapView.FileName(terrain).Replace('_', '-')}_";
            var variants = new List<int>();
            foreach (var file in files.Where(f => f.StartsWith(prefix, StringComparison.Ordinal) && f.EndsWith(".glb", StringComparison.Ordinal)))
            {
                if (Load(file, tint: false) is { } model)
                {
                    variants.Add(_models.Count);
                    _models.Add(model);
                }
            }

            _variants[terrain] = [.. variants];
        }
    }

    public int Count => _models.Count;

    public Model this[int index] => _models[index];

    /// <summary>One choice for each model of the terrain, plus the generic model for this piece's kind.</summary>
    public int Select(TerrainType terrain, ClutterPiece piece)
    {
        var variants = _variants[terrain];
        var roll = (piece.Shade + piece.Turn) % 1f;
        var choice = (int)(roll * (variants.Length + 1));
        return choice < variants.Length ? variants[choice] : _generic[piece.Kind];
    }

    private static Model? Load(string file, bool tint)
    {
        var path = Folder + file;
        if (!ResourceLoader.Exists(path) || ResourceLoader.Load<PackedScene>(path) is not { } scene)
        {
            return null;
        }

        using (scene)
        {
            var root = scene.Instantiate();
            try
            {
                var instance = root as MeshInstance3D ?? root.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>().FirstOrDefault();
                if (instance?.Mesh is not { } mesh)
                {
                    return null;
                }

                for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
                {
                    if (mesh.SurfaceGetMaterial(surface) is BaseMaterial3D material)
                    {
                        material.VertexColorUseAsAlbedo = true;
                    }
                }

                return new Model(mesh, -mesh.GetAabb().Position.Y, tint);
            }
            finally
            {
                root.Free();
            }
        }
    }

    public sealed record Model(Mesh Mesh, float Lift, bool Tint);
}
