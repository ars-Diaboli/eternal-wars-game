using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;
using Orientation = EternalWars.Core.Domain.Objects.Orientation;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The scenery's own models (ADR-429): <c>models/scenery/scenery_&lt;kind&gt;_&lt;size&gt;_&lt;family&gt;.glb</c>, the family the ground's
/// under the piece (<see cref="SceneryFamilies"/>), or the nearest family drawn. A row with no model in any family keeps its stand-in boxes.
/// Each model is loaded once, as its meshes; the map draws them as instances (<see cref="MapObjectsView"/>). The other objects' models
/// (ADR-437) are <c>models/objects/object_&lt;id&gt;.glb</c>, the definition's id with its dots as underscores (<c>object_pile_gold.glb</c>),
/// one for every ground; an object without one keeps its boxes. Each is read from the texture set asked for (<see cref="ModelTextureSets"/>,
/// ADR-552): the light set's copy in the folder's <c>256/</c> where there is one, else the full file.
/// </summary>
/// <param name="textures">The texture set, its pictures' largest side in pixels (the graphics level's, or the editor's preference).</param>
internal sealed class SceneryModels(int textures = ModelTextureSets.Full)
{
    public const string Folder = "res://shared/models/scenery/";

    /// <summary>The folder of the other objects' models (ADR-437).</summary>
    public const string ObjectFolder = "res://shared/models/objects/";

    private readonly Dictionary<string, SceneryModel?> _loaded = [];
    private readonly Dictionary<(string Row, string Family), SceneryModel?> _found = [];
    private readonly HashSet<string> _requested = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _files = new(StringComparer.Ordinal);

    /// <summary>The texture set the models are read from, in pixels (<see cref="ModelTextureSets.Normalized"/>).</summary>
    public int Textures { get; } = ModelTextureSets.Normalized(textures);

    /// <summary>
    /// Starts loading on worker threads the files <paramref name="drawn"/> will first be drawn from (ADR-533): a scenery row's first family with
    /// a file, an object's own file. <see cref="Load"/> then takes each when it is ready instead of reading the files one after another.
    /// </summary>
    public void Prefetch(AdventureMap map, IEnumerable<KnownObject> drawn)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var all = drawn.ToList();
        foreach (var known in all.Where(k => k.Definition.Kind != MapObjectKind.Scenery))
        {
            paths.UnionWith(FilesOf(ObjectFolder, ObjectModelName(known.Definition)).Take(1));
        }

        // The scenery's families worked out side by side (they read the terrain only), each row and family looked for once.
        var rows = all.Where(k => k.Definition.Kind == MapObjectKind.Scenery).AsParallel()
            .Select(k => (Definition: k.Definition, Family: SceneryFamilies.Of(map, k.Position, k.Footprint)))
            .DistinctBy(r => (r.Definition.Id, r.Family)).ToList();
        foreach (var (definition, family) in rows)
        {
            paths.UnionWith(SceneryFamilies.Order(family).SelectMany(f => FilesOf(Folder, SceneryFamilies.ModelName(definition, f)).Take(1)).Take(1));
        }

        foreach (var path in paths.Where(p => !_loaded.ContainsKey(p) && !_requested.Contains(p)))
        {
            if (ResourceLoader.LoadThreadedRequest(path) == Error.Ok)
            {
                _requested.Add(path);
            }
        }
    }

    /// <summary>The model of <paramref name="definition"/>'s row for a piece on <paramref name="family"/>'s ground, or null when none is drawn.</summary>
    public SceneryModel? Find(MapObjectDefinition definition, string family)
    {
        if (!_found.TryGetValue((definition.Id, family), out var model))
        {
            model = SceneryFamilies.Order(family).Select(f => Load(Folder, SceneryFamilies.ModelName(definition, f))).FirstOrDefault(m => m is not null);
            _found[(definition.Id, family)] = model;
        }

        return model;
    }

    /// <summary>
    /// A tree's meshes sway in the wind (ADR-489), from the model's foot up, its top moving a twentieth of its height (a forest's less, it is
    /// wide); rocks and the other objects stand still.
    /// </summary>
    private static List<(Mesh Mesh, Transform3D Place)> Sway(string path, List<(Mesh Mesh, Transform3D Place)> parts)
    {
        var name = path.GetFile();
        var sway = name.Contains("_forest_", StringComparison.Ordinal) ? 0.025f
            : name.Contains("_tree_", StringComparison.Ordinal) || name.Contains("_dead-tree_", StringComparison.Ordinal) ? 0.05f
            : 0f;
        if (sway == 0f)
        {
            return parts;
        }

        var bounds = parts.Select(p => p.Place * p.Mesh.GetAabb()).Aggregate((a, b) => a.Merge(b));
        return
        [
            .. parts.Select(p =>
            {
                var inverse = p.Place.AffineInverse();
                var (low, high) = ((inverse * bounds.Position).Y, (inverse * bounds.End).Y);
                return (Foliage.Swaying(p.Mesh, Math.Min(low, high), Math.Abs(high - low), sway), p.Place);
            }),
        ];
    }

    /// <summary>The model of a map object other than scenery (ADR-437), or null when its file is not there.</summary>
    public SceneryModel? FindObject(MapObjectDefinition definition) => Load(ObjectFolder, ObjectModelName(definition));

    /// <summary>The file name of <paramref name="definition"/>'s model without the extension: <c>object_pile_gold</c> for <c>pile.gold</c>.</summary>
    public static string ObjectModelName(MapObjectDefinition definition) => "object_" + definition.Id.Replace('.', '_');

    /// <summary>The files there are of the model <paramref name="name"/> of <paramref name="folder"/>, this texture set's first; none without one.</summary>
    private IReadOnlyList<string> FilesOf(string folder, string name)
    {
        var key = folder + name;
        if (!_files.TryGetValue(key, out var paths))
        {
            paths = [.. ModelTextureSets.Candidates(folder, name, Textures).Where(p => ResourceLoader.Exists(p))];
            _files[key] = paths;
        }

        return paths;
    }

    /// <summary>The model <paramref name="name"/> of <paramref name="folder"/>: its first file that loads (a light copy not imported yet gives way to the full file).</summary>
    private SceneryModel? Load(string folder, string name)
    {
        foreach (var path in FilesOf(folder, name))
        {
            if (Load(path) is { } model)
            {
                return model;
            }
        }

        return null;
    }

    private SceneryModel? Load(string path)
    {
        if (_loaded.TryGetValue(path, out var model))
        {
            return model;
        }

        // a file that fails to load (not imported in this app yet) keeps the boxes, as a missing one does
        var file = (_requested.Remove(path) ? ResourceLoader.LoadThreadedGet(path) : ResourceLoader.Load(path)) as PackedScene;
        if (file is { } loaded)
        {
            using var scene = loaded; // disposed now: the meshes are kept, not the scene (ADR-308)
            var root = scene.Instantiate<Node3D>();
            var parts = new List<(Mesh Mesh, Transform3D Place)>();
            foreach (var instance in root.FindChildren("*", nameof(MeshInstance3D), recursive: true, owned: false).Prepend(root).OfType<MeshInstance3D>())
            {
                if (instance.Mesh is { } mesh)
                {
                    var place = Transform3D.Identity;
                    for (Node? node = instance; node is Node3D spatial && node != root; node = node.GetParent())
                    {
                        place = spatial.Transform * place;
                    }

                    parts.Add((mesh, place));
                }
            }

            root.Free();
            model = parts.Count > 0 ? new SceneryModel(Sway(path, parts)) : null;
        }

        _loaded[path] = model;
        return model;
    }
}

/// <summary>A scenery model's meshes, each with its place in the model.</summary>
internal sealed class SceneryModel(IReadOnlyList<(Mesh Mesh, Transform3D Place)> parts)
{
    public IReadOnlyList<(Mesh Mesh, Transform3D Place)> Parts { get; } = parts;

    /// <summary>The box around the whole model, in its own space.</summary>
    public Aabb Bounds { get; } = parts.Select(p => p.Place * p.Mesh.GetAabb()).Aggregate((a, b) => a.Merge(b));

    /// <summary>The least and the most a resource pile is turned off the tile grid, in degrees (ADR-484).</summary>
    public const float PileSlantMin = 30f;

    /// <summary>The most a resource pile is turned off the tile grid, in degrees.</summary>
    public const float PileSlantMax = 45f;

    /// <summary>
    /// Where the model of <paramref name="known"/> stands: centred on its footprint's box, on the lowest ground of its blocked cells, made no
    /// larger than the footprint as drawn, turned and mirrored as the piece lies. A footprint that looks the same turned a quarter (or a half)
    /// is turned further by its tile, so the same rock does not stand alike everywhere. A resource pile is also turned
    /// <see cref="PileSlantMin"/>–<see cref="PileSlantMax"/>° off the grid by its tile (ADR-484), so the camera sees it from a corner, in depth,
    /// not face on; it is made small enough to stay inside its tile turned.
    /// </summary>
    public Transform3D Place(AdventureMap map, KnownObject known)
    {
        var drawn = known.Definition.Footprint;
        var slant = known.Definition.Kind == MapObjectKind.ResourcePile ? Mathf.DegToRad(Slant(known)) : 0f;
        var (cos, sin) = (MathF.Abs(MathF.Cos(slant)), MathF.Abs(MathF.Sin(slant)));
        var size = Bounds.Size;
        var (across, deep) = ((size.X * cos) + (size.Z * sin), (size.X * sin) + (size.Z * cos)); // the turned model's box
        var scale = Math.Min(1f, Math.Min(drawn.Width * MapSpace.TileSize / Math.Max(across, 0.01f), drawn.Height * MapSpace.TileSize / Math.Max(deep, 0.01f)));
        var centre = Bounds.GetCenter();
        var fit = new Transform3D(Basis.Identity.Scaled(Vector3.One * scale), new Vector3(-centre.X, -Bounds.Position.Y, -centre.Z) * scale);

        var orientation = known.Orientation;
        var turns = orientation.Turns + Spare(drawn, known);
        var mirror = orientation.Mirrored && !Same(drawn, drawn.Oriented(new Orientation(0, mirrored: true)))
            ? Basis.Identity.Scaled(new Vector3(-1, 1, 1))
            : Basis.Identity;
        var basis = new Basis(Vector3.Up, (-Mathf.Pi / 2 * turns) - slant) * mirror; // a quarter turn clockwise seen from above (y grows south)

        var lying = known.Footprint;
        var ground = float.MaxValue;
        var blocks = lying.OccupiedCells.Any(c => c.Cell == FootprintCell.Blocked); // a pile is all entrance (ADR-437): its own tile then
        foreach (var (dx, dy, cell) in lying.OccupiedCells)
        {
            var at = known.Position.Offset(dx, dy);
            if ((cell == FootprintCell.Blocked || !blocks) && map.Contains(at))
            {
                ground = Math.Min(ground, MapSpace.ToGround(map, at).Y);
            }
        }

        var corner = MapSpace.ToWorld(known.Position);
        var origin = new Vector3(
            corner.X + ((lying.Width - 1) * MapSpace.TileSize / 2),
            ground == float.MaxValue ? corner.Y : ground,
            corner.Z + ((lying.Height - 1) * MapSpace.TileSize / 2));
        return new Transform3D(basis, origin) * fit;
    }

    /// <summary>A pile's turn off the grid by its tile, from <see cref="PileSlantMin"/> to <see cref="PileSlantMax"/> degrees.</summary>
    private static float Slant(KnownObject known)
    {
        var hash = unchecked(((uint)known.Position.X * 2654435761u) ^ ((uint)known.Position.Y * 40503u) ^ ((uint)known.Position.Level * 97u));
        hash ^= hash >> 15;
        return PileSlantMin + ((PileSlantMax - PileSlantMin) * (hash % 1000) / 999f);
    }

    /// <summary>The quarter turns a piece may take beyond its own, by its tile: any for a shape a quarter turn keeps, 0 or 2 for one a half turn keeps.</summary>
    private static int Spare(Footprint drawn, KnownObject known)
    {
        var hash = (uint)((known.Position.X * 73856093) ^ (known.Position.Y * 19349663) ^ (known.Position.Level * 83492791));
        hash ^= hash >> 13;
        if (Same(drawn, drawn.Oriented(new Orientation(1))))
        {
            return (int)(hash % 4);
        }

        return Same(drawn, drawn.Oriented(new Orientation(2))) ? (int)(hash % 2) * 2 : 0;
    }

    private static bool Same(Footprint a, Footprint b) => a.Rows.SequenceEqual(b.Rows);
}
