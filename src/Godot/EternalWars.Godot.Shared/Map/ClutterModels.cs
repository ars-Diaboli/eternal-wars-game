using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Ground-centred, single-mesh clutter models, shared by every map level. A tuft, flower or reed is one of the nature catalog's plants made for
/// the tile's ground (<see cref="SceneryArt"/>, ADR-554), a square of clutter drawing at most a few of them (<see cref="TuftsPerSquare"/>…), so
/// the ground grows in patches; pebbles and bones are the stony pieces made for the ground (<c>clutter_&lt;terrain&gt;_*.glb</c>, and for pebbles
/// the catalog's that dress <c>pebbles</c> on it, at most <see cref="PebblesPerSquare"/> a square, ADR-561) or the generic ones, tinted by the map's palette; a kind with no model keeps its stand-in. Each is read from the texture set asked for (ADR-552; the view always asks for the light one, ADR-562), its light copy
/// in <c>256/</c> when it has one.
/// </summary>
internal sealed class ClutterModels
{
    /// <summary>The most catalog plants of a kind one square draws on one ground.</summary>
    public const int TuftsPerSquare = 3;

    public const int FlowersPerSquare = 2;

    public const int ReedsPerSquare = 2;

    /// <summary>The most stony models one square draws for pebbles on one ground (its own, the catalog's and the generic one), so a cold ground's
    /// many stones (ADR-561) cost a square few batches.</summary>
    public const int PebblesPerSquare = 3;

    private const string Folder = SceneryModels.ClutterFolder;
    private readonly List<Model> _models = [];
    private readonly Dictionary<ClutterKind, int> _generic = [];
    private readonly Dictionary<TerrainType, int[]> _variants = [];
    private readonly Dictionary<TerrainType, int[]> _pebbles = [];
    private readonly Dictionary<(TerrainType Terrain, ClutterKind Kind), int[]> _plants = [];

    private readonly int _textures;

    public ClutterModels(IReadOnlyDictionary<ClutterKind, (Mesh Mesh, float Lift)> standIns, int textures)
    {
        _textures = textures;
        var plants = SceneryArt.Default.Models.Where(m => m.Role == SceneryRole.Clutter).ToList();
        // A ground's own stony pieces are its clutter_<terrain>_ files the catalog does not list (a catalog model serves the grounds it lists, ADR-561).
        var catalog = plants.Select(p => $"{p.Model}.glb").ToHashSet(StringComparer.Ordinal);
        var files = ResourceLoader.ListDirectory(Folder).Where(f => !catalog.Contains(f)).Order(StringComparer.Ordinal).ToArray();
        var generic = standIns.Select(s => (Kind: s.Key, Fallback: s.Value, File: $"clutter_{GenericName(s.Key)}.glb")).ToList();
        var terrains = Enum.GetValues<TerrainType>().Select(terrain =>
        {
            var prefix = $"clutter_{AdventureMapView.FileName(terrain).Replace('_', '-')}_";
            return (Terrain: terrain, Files: files.Where(f => f.StartsWith(prefix, StringComparison.Ordinal) && f.EndsWith(".glb", StringComparison.Ordinal)).ToList());
        }).ToList();

        // Clutter is loaded once per process. Concurrent scene requests for this large set can deadlock
        // Godot workers even before the first mesh is duplicated (ADR-566). Keep this batch on the calling thread.
        foreach (var (kind, fallback, file) in generic)
        {
            _generic[kind] = _models.Count;
            _models.Add(Load(file, tint: true) ?? new Model(fallback.Mesh, fallback.Lift, Tint: true));
        }

        foreach (var (terrain, terrainFiles) in terrains)
        {
            var variants = new List<int>();
            foreach (var file in terrainFiles)
            {
                if (Load(file, tint: false, sway: 0f) is { } model)
                {
                    variants.Add(_models.Count);
                    _models.Add(model);
                }
            }

            _variants[terrain] = [.. variants];
        }

        var loaded = new Dictionary<SceneryArtModel, int>();
        var shared = new SceneryModels(textures);
        var sharedMeshes = plants.Select(p => ScreeArt.For(p.Model)?.Mesh).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var plant in plants)
        {
            Model? model;
            if (sharedMeshes.Contains(plant.Model) || ScreeArt.For(plant.Model) is not null)
            {
                if (shared.FindArt(plant) is not { } source)
                {
                    continue;
                }

                var (mesh, place) = source.Parts.Single();
                model = new Model(mesh, -source.Bounds.Position.Y, false, SceneryModels.ClutterScale, source.Material, place);
            }
            else
            {
                model = Load($"{plant.Model}.glb", tint: false, plant.Sways ? 0.12f : 0f, SceneryModels.ClutterScale);
            }

            if (model is not null)
            {
                loaded[plant] = _models.Count;
                _models.Add(model);
            }
        }

        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            foreach (var (kind, dress) in new[] { (ClutterKind.Tuft, SceneryArt.Tuft), (ClutterKind.Flower, SceneryArt.Flower), (ClutterKind.Reed, SceneryArt.Reed) })
            {
                _plants[(terrain, kind)] = [.. SceneryArt.Default.Dressing(dress, terrain).Where(loaded.ContainsKey).Select(p => loaded[p])];
            }

            // The catalog's stones for the ground join its own and the generic one (ADR-561): a pack's stones serve every ground they suit, not
            // one by their name.
            _pebbles[terrain] = [.. _variants[terrain], .. SceneryArt.Default.Dressing(SceneryArt.Pebbles, terrain).Where(loaded.ContainsKey).Select(p => loaded[p]),
                _generic[ClutterKind.Pebbles]];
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

    /// <summary>
    /// The model of a piece on <paramref name="terrain"/> in square (<paramref name="cx"/>, <paramref name="cy"/>): a tuft, flower, reed or pebbles
    /// one of the square's few models of that kind for the ground; anything else one of the ground's own pieces or the generic one of its kind.
    /// </summary>
    public int Select(TerrainType terrain, ClutterPiece piece, int cx, int cy)
    {
        var roll = (piece.Shade + piece.Turn) % 1f;
        var few = piece.Kind == ClutterKind.Pebbles ? _pebbles[terrain]
            : _plants.TryGetValue((terrain, piece.Kind), out var plants) && plants.Length > 0 ? plants : null;
        if (few is not null)
        {
            var most = piece.Kind switch
            {
                ClutterKind.Tuft => TuftsPerSquare, ClutterKind.Flower => FlowersPerSquare, ClutterKind.Pebbles => PebblesPerSquare, _ => ReedsPerSquare,
            };
            var count = Math.Min(most, few.Length);
            var pick = (int)(roll * count) % count;
            return few[SquareChoice(few.Length, count, pick, cx, cy, (int)terrain * 8 + (int)piece.Kind)];
        }

        var variants = _variants[terrain];
        var choice = (int)(roll * (variants.Length + 1));
        return choice < variants.Length ? variants[choice] : _generic[piece.Kind];
    }

    /// <summary>
    /// The <paramref name="pick"/>-th of the <paramref name="count"/> of <paramref name="length"/> plants a square draws: a run of the list from a
    /// start, by a step, the square decides (each step prime to the length, so the run holds no plant twice).
    /// </summary>
    private static int SquareChoice(int length, int count, int pick, int cx, int cy, int salt)
    {
        if (count >= length)
        {
            return pick;
        }

        var hash = (uint)((cx * 73856093) ^ (cy * 19349663) ^ (salt * 83492791));
        hash ^= hash >> 13;
        hash *= 0x5bd1e995;
        hash ^= hash >> 15;
        var start = (int)(hash % (uint)length);
        var step = 1 + (int)((hash >> 8) % (uint)(length - 1));
        while (Gcd(step, length) != 1)
        {
            step++;
        }

        return (start + (pick * step)) % length;
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

    /// <summary>
    /// A model from the selected texture set, or null when there is no such file or it holds no mesh: swaying
    /// <paramref name="sway"/> of its height (null: grass and flowers do, stones and bones not, by its file name), drawn
    /// <paramref name="scale"/> times its size.
    /// </summary>
    private Model? Load(string file, bool tint, float? sway = null, float scale = 1f)
    {
        foreach (var path in PathsOf(file))
        {
            if (ResourceLoader.Exists(path) && ResourceLoader.Load(path) is PackedScene scene && Load(scene, file, tint, sway, scale) is { } model)
            {
                return model;
            }
        }

        return null;
    }

    /// <summary>The files of <paramref name="file"/> to look for in this texture set, its light copy first when the light set is asked for.</summary>
    private IReadOnlyList<string> PathsOf(string file) => ModelTextureSets.Candidates(Folder, file[..^".glb".Length], _textures);

    private static Model? Load(PackedScene scene, string file, bool tint, float? sway, float scale)
    {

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

                SceneryModels.TintByVertices(mesh);

                var box = mesh.GetAabb();
                var stiff = file.Contains("pebbles", StringComparison.Ordinal) || file.Contains("bones", StringComparison.Ordinal)
                    || file.Contains("shingle", StringComparison.Ordinal) || file.Contains("slab", StringComparison.Ordinal)
                    || file.Contains("clods", StringComparison.Ordinal) || file.Contains("molehill", StringComparison.Ordinal);
                var bend = sway ?? (stiff ? 0f : 0.12f);
                var swaying = bend == 0f ? mesh : Foliage.Swaying(mesh, box.Position.Y, box.Size.Y, bend); // grass and flowers bend in the wind (ADR-489)
                return new Model(swaying, -box.Position.Y, tint, scale);
            }
            finally
            {
                root.Free();
            }
        }
    }

    /// <summary>A clutter model: its mesh, how far its middle stands above its foot, whether the palette tints it, and how many times its size it is drawn.</summary>
    public sealed record Model(Mesh Mesh, float Lift, bool Tint, float Scale = 1f, Material? Finish = null, Transform3D? Place = null);
}
