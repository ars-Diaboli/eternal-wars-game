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
        var generic = standIns.Select(s => (Kind: s.Key, Fallback: s.Value, File: $"clutter_{GenericName(s.Key)}.glb")).ToList();
        var terrains = Enum.GetValues<TerrainType>().Select(terrain =>
        {
            var prefix = $"clutter_{AdventureMapView.FileName(terrain).Replace('_', '-')}_";
            return (Terrain: terrain, Files: files.Where(f => f.StartsWith(prefix, StringComparison.Ordinal) && f.EndsWith(".glb", StringComparison.Ordinal)).ToList());
        }).ToList();

        // Every model is read on Godot's loading threads side by side first (read one after another, they were most of the clutter's start).
        var requested = generic.Select(g => g.File).Concat(terrains.SelectMany(t => t.Files)).Select(file => Folder + file)
            .Where(path => ResourceLoader.Exists(path)).ToHashSet(StringComparer.Ordinal);
        foreach (var path in requested)
        {
            ResourceLoader.LoadThreadedRequest(path);
        }

        foreach (var (kind, fallback, file) in generic)
        {
            _generic[kind] = _models.Count;
            _models.Add(Load(file, tint: true, requested) ?? new Model(fallback.Mesh, fallback.Lift, Tint: true));
        }

        foreach (var (terrain, terrainFiles) in terrains)
        {
            var variants = new List<int>();
            foreach (var file in terrainFiles)
            {
                if (Load(file, tint: false, requested) is { } model)
                {
                    variants.Add(_models.Count);
                    _models.Add(model);
                }
            }

            _variants[terrain] = [.. variants];
        }
    }

    private static string GenericName(ClutterKind kind) => kind switch
    {
        ClutterKind.Tuft => "tufts",
        ClutterKind.Flower => "flowers",
        ClutterKind.Reed => "reeds",
        ClutterKind.Bone => "bones",
        _ => "pebbles",
    };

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

    /// <summary>A model read on the loading threads (<paramref name="requested"/>), or null when there is no such file or it holds no mesh.</summary>
    private static Model? Load(string file, bool tint, HashSet<string> requested)
    {
        var path = Folder + file;
        if (!requested.Contains(path) || ResourceLoader.LoadThreadedGet(path) is not PackedScene scene)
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

                var box = mesh.GetAabb();
                var stiff = file.Contains("pebbles", StringComparison.Ordinal) || file.Contains("bones", StringComparison.Ordinal)
                    || file.Contains("shingle", StringComparison.Ordinal) || file.Contains("slab", StringComparison.Ordinal)
                    || file.Contains("clods", StringComparison.Ordinal) || file.Contains("molehill", StringComparison.Ordinal);
                var swaying = stiff ? mesh : Foliage.Swaying(mesh, box.Position.Y, box.Size.Y, 0.12f); // grass and flowers bend in the wind (ADR-489)
                return new Model(swaying, -box.Position.Y, tint);
            }
            finally
            {
                root.Free();
            }
        }
    }

    public sealed record Model(Mesh Mesh, float Lift, bool Tint);
}
