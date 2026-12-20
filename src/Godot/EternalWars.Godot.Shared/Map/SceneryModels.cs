using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Art;
using EternalWars.Core.Domain.Settings;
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
internal sealed partial class SceneryModels(int textures = ModelTextureSets.Full)
{
    private readonly Dictionary<SceneryModel, SceneryModel> _details = [];

    public const string Folder = "res://shared/models/scenery/";
    internal const string GuardFolder = "res://shared/models/creatures/";

    private static string GuardName(string id) => "guard_" + id.Replace('.', '_');

    public SceneryModel? FindGuard(string id) => Load(GuardFolder, GuardName(id), 0f);

    internal SceneryModel? HavenHouse(bool tavern) => Load(ObjectFolder, tavern ? "object_tavern_haven" : "object_dwelling_haven");

    /// <summary>The folder of the other objects' models (ADR-437).</summary>
    public const string ObjectFolder = "res://shared/models/objects/";

    /// <summary>The folders of the nature catalog's models (ADR-554): trees, shrubs and obstacles; the clutter.</summary>
    public const string NatureFolder = "res://shared/models/nature/";
    public const string ClutterFolder = "res://shared/models/clutter/";

    /// <summary>How large a tree is drawn: a tenth of a tile a metre, at most <see cref="TreeHeight"/> tall and <see cref="TreeWidth"/> across.</summary>
    public const float TreeScale = 0.1f;

    public const float TreeHeight = 1.9f;

    public const float TreeWidth = 1.5f;

    /// <summary>How large a shrub is drawn: about a third of a tile a metre, at most <see cref="ShrubWidth"/> across.</summary>
    public const float ShrubScale = 0.32f;

    public const float ShrubWidth = 0.95f;

    /// <summary>How large an obstacle is drawn: half a tile a metre, at most a little over its footprint across.</summary>
    public const float ObstacleScale = 0.5f;

    /// <summary>
    /// How much larger than their fit the large models are drawn, trees, dead trees and obstacles (the owner's note of 2026-12-13): their crowns
    /// and edges reach a little over their tiles, as woods and rocks do; shrubs and plants keep their size.
    /// </summary>
    public const float LargeGrowth = 1.18f;

    /// <summary>How large a piece of the catalog's clutter is drawn, in tiles a metre (a plant a few hands across is about 0.4 tiles).</summary>
    public const float ClutterScale = 1.6f;

    /// <summary>How far a dressed model is sunk into the ground, in tiles, so its foot does not float on a slope.</summary>
    private const float Sink = 0.03f;

    private readonly Dictionary<string, SceneryModel?> _loaded = [];
    private readonly Dictionary<(string Row, string Family), SceneryModel?> _found = [];
    private readonly Dictionary<string, Resource> _prefetched = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _files = new(StringComparer.Ordinal);

    /// <summary>The texture set the models are read from, in pixels (<see cref="ModelTextureSets.Normalized"/>).</summary>
    public int Textures { get; } = ModelTextureSets.Normalized(textures);

    /// <summary>
    /// Resolve the files needed immediately before instantiating any hierarchies (ADR-628).
    /// Blocking threaded gets for shared dependencies can fail inside Godot's loader.
    /// Keep worker batches for the next viewer, where they can actually overlap play.
    /// </summary>
    public void Prefetch(AdventureMap map, IEnumerable<KnownObject> drawn, RegionalArchitecture architecture)
    {
        CollectBatch();
        foreach (var path in Missing(Paths(map, drawn, architecture)))
        {
            if (ResourceLoader.Load(path) is { } resource)
            {
                _prefetched.Add(path, resource);
            }
        }
    }

    private readonly Queue<string> _upcoming = new();
    private string[] _pending = [];

    // Hot-seat only. Keep at most one batch in flight and never attach the other viewer's objects.
    public void PrepareViewer(AdventureMap map, IEnumerable<KnownObject> known, RegionalArchitecture architecture)
    {
        var queued = _upcoming.ToHashSet(StringComparer.Ordinal);
        foreach (var path in Missing(Paths(map, known, architecture)).Where(queued.Add))
        {
            _upcoming.Enqueue(path);
        }
    }

    public bool IsPreparing => _pending.Length > 0 || _upcoming.Count > 0;

    public void Advance()
    {
        if (_pending.Length > 0)
        {
            if (_pending.Any(path => ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress))
            {
                return;
            }

            CollectBatch();
        }

        if (_upcoming.Count > 0)
        {
            var batch = new List<string>();
            while (batch.Count < 12 && _upcoming.TryDequeue(out var path))
            {
                if (!_loaded.ContainsKey(path) && !_prefetched.ContainsKey(path))
                {
                    batch.Add(path);
                }
            }

            Request(batch);
        }
    }

    private IEnumerable<string> Missing(IEnumerable<string> paths) =>
        paths.Where(p => !_loaded.ContainsKey(p) && !_prefetched.ContainsKey(p));

    private void Request(IEnumerable<string> batch) =>
        _pending = batch.Where(path => ResourceLoader.LoadThreadedRequest(path) == Error.Ok).ToArray();

    // Release retained mesh and texture wrappers even if a retired view is awaiting finalization.
    public void ReleaseModels()
    {
        CollectBatch();
        _upcoming.Clear();
        _prefetched.Clear();
        _loaded.Clear();
        _found.Clear();
        _details.Clear();
        _reversed.Clear();
        _rocks.Clear();
        _variants.Clear();
        _finishes.Clear();
        _materials.Clear();
        _prepared.Clear();
        _coated.Clear();
    }

    public void CollectBatch()
    {
        foreach (var path in _pending)
        {
            if (ResourceLoader.LoadThreadedGet(path) is { } resource)
            {
                _prefetched.Add(path, resource);
            }
        }

        _pending = [];
    }

    private HashSet<string> Paths(AdventureMap map, IEnumerable<KnownObject> drawn, RegionalArchitecture architecture)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var all = drawn.ToList();
        foreach (var known in all.Where(k => k.Definition.Kind != MapObjectKind.Scenery))
        {
            if (MapObjectsView.GuardOf(known) is { } guard)
            {
                paths.UnionWith(FilesOf(GuardFolder, GuardName(guard.Value)).Take(1));
            }

            paths.UnionWith(FilesOf(ObjectFolder, ObjectModelName(known, architecture.Variant(known))).Take(1));
        }

        // The scenery's families worked out side by side (they read the terrain only), each row and family looked for once; a dressed piece's
        // nature models (ADR-554) likewise.
        var scenery = all.Where(k => k.Definition.Kind == MapObjectKind.Scenery).ToList();
        var rows = scenery.Where(k => !SceneryDressing.Dresses(k.Definition)).AsParallel()
            .Select(k => (k.Definition, Family: SceneryFamilies.Of(map, k.Position, k.Footprint),
                Variant: SceneryVariants.Select(map, k.Definition, k.Position, k.Footprint)))
            .DistinctBy(r => (r.Definition.Id, r.Family, r.Variant)).ToList();
        foreach (var (definition, family, variant) in rows)
        {
            if (variant is not null)
            {
                IncludeFinishes(variant, paths);
            }

            paths.UnionWith(variant is not null && ScreeArt.For(variant) is { } scree ? FilesOf(ScreeFolder(scree), scree.Mesh).Take(1)
                : variant is not null ? FilesOf(Folder, VariantMesh(variant)).Take(1)
                : SceneryFamilies.Order(family).SelectMany(f => FilesOf(Folder, RockMeshName(SceneryFamilies.ModelName(definition, f))).Take(1)).Take(1));
        }

        var dressed = scenery.Where(k => SceneryDressing.Dresses(k.Definition)).AsParallel()
            .SelectMany(k => SceneryDressing.Of(map, k.Definition, k.Position, k.Footprint, k.Orientation).Select(d => d.Model))
            .Distinct().ToList();
        foreach (var art in dressed.Where(a => a.Role != SceneryRole.Clutter))
        {
            IncludeFinishes(art.Model, paths);
            paths.UnionWith(ScreeArt.For(art.Model) is { } scree
                ? FilesOf(ScreeFolder(scree), scree.Mesh).Take(1) : FilesOf(FolderOf(art), art.Model).Take(1));
        }

        paths.UnionWith(paths.Where(p => !_loaded.ContainsKey(p)).Select(SceneryLod.LevelsFor).OfType<string>().ToArray());
        return paths;
    }

    private Resource TakeResource(string path)
    {
        CollectBatch();
        return _prefetched.Remove(path, out var resource) ? resource : ResourceLoader.Load(path);
    }

    private SceneryModel? _aqueduct;

    /// <summary>Named set piece, terrain variant, then the original family models.</summary>
    public SceneryModel? Find(AdventureMap map, KnownObject known)
    {
        var definition = known.Definition;
        if (definition.Id == "scenery.ruins.medium" && LandscapeHistory.Aqueduct(known.Position, map.GetTerrain(known.Position)))
        {
            return _aqueduct ??= LandscapeRemnants.Aqueduct();
        }

        if (SceneryVariants.Select(map, definition, known.Position, known.Footprint) is { } variant && LoadVariant(variant) is { } selected)
        {
            return selected;
        }

        var family = SceneryFamilies.Of(map, known.Position, known.Footprint);
        if (!_found.TryGetValue((definition.Id, family), out var model))
        {
            model = SceneryFamilies.Order(family).Select(f => LoadRockOrModel(SceneryFamilies.ModelName(definition, f), null)).FirstOrDefault(m => m is not null);
            _found[(definition.Id, family)] = model;
        }

        return model;
    }

    /// <summary>
    /// The nature models <paramref name="known"/> is drawn with (ADR-554), each placed: <see cref="SceneryDressing"/>'s models, sized by their
    /// role (<see cref="BaseScale"/>) and their own share, turned, standing on the ground where they are. Null for a row that is not dressed,
    /// and for one none of whose models is imported yet (it keeps its family model or boxes).
    /// </summary>
    public IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)>? Dress(AdventureMap map, KnownObject known)
    {
        if (known.Definition.Kind != MapObjectKind.Scenery || !SceneryDressing.Dresses(known.Definition))
        {
            return null;
        }

        var placed = new List<(SceneryModel, Transform3D, float)>();
        var corner = MapSpace.ToWorld(known.Position);
        var longest = Math.Max(known.Footprint.Width, known.Footprint.Height);
        foreach (var piece in SceneryDressing.Of(map, known.Definition, known.Position, known.Footprint, known.Orientation))
        {
            if (FindArt(piece.Model) is not { } model)
            {
                continue;
            }

            if (piece.SnowCovered)
            {
                model = SnowCovered(model);
            }

            var scale = BaseScale(piece.Model, model.Bounds, longest) * piece.Size;
            // Sparse single-cell grass obstacles need a dense root clump. Keep the
            // second tuft in the same mesh batch and inside the outer blades.
            var tussock = IsTussock(known);
            if (tussock)
            {
                var span = Math.Max(model.Bounds.Size.X, model.Bounds.Size.Z);
                scale = Math.Max(scale, 0.99f / Math.Max(span, 0.01f));
            }
            var (x, z) = (corner.X + (piece.X * MapSpace.TileSize), corner.Z + (piece.Y * MapSpace.TileSize));
            var ground = MapSpace.GroundY(map, known.Position.Level, x, z);
            var basis = new Basis(Vector3.Up, -Mathf.Tau * piece.Turn) // clockwise seen from above (y grows south)
                * Basis.FromScale(new Vector3(piece.Mirrored ? -scale : scale, scale, scale));
            // A waterline model's origin is its waterline: at the water's surface over water, on the ground elsewhere (ADR-561).
            var y = piece.Model.Seat == ScenerySeat.Waterline
                ? Math.Max(ground, MapSpace.WaterY(known.Position.Level))
                : ground - (model.Bounds.Position.Y * scale) - (Sink * MapSpace.TileSize);
            var origin = new Vector3(x, y, z);
            placed.Add((model, new Transform3D(basis, origin), piece.Brightness));
            if (tussock)
            {
                var roots = basis.Rotated(Vector3.Up, 2.4f).Scaled(new Vector3(0.82f, 0.72f, 0.82f));
                var rootY = ground - (model.Bounds.Position.Y * scale * 0.72f) - (Sink * MapSpace.TileSize);
                placed.Add((model, new Transform3D(roots, new Vector3(x, rootY, z)), piece.Brightness));
            }
        }

        return placed.Count > 0 ? placed : null;
    }

    internal static bool IsTussock(KnownObject known) => known.Definition.Dressing == SceneryTreatment.Tussock;

    /// <summary>
    /// How large a nature model is drawn, in tiles a model unit, before its piece's own share: a tree a tenth of a tile a metre (no taller than
    /// <see cref="TreeHeight"/> and no wider than <see cref="TreeWidth"/>, or than its own row's footprint), a shrub about a third, an obstacle
    /// half (no wider than a little over its footprint), the clutter <see cref="ClutterScale"/>.
    /// </summary>
    public static float BaseScale(SceneryArtModel art, Aabb bounds, int footprintTiles)
    {
        var size = bounds.Size;
        var (height, width) = (Math.Max(size.Y, 0.01f), Math.Max(Math.Max(size.X, size.Z), 0.01f));
        if (art.Scale is { } own)
        {
            return own * (art.Role is SceneryRole.Shrub or SceneryRole.Clutter ? 1f : LargeGrowth);
        }

        return art.Role switch
        {
            SceneryRole.Tree or SceneryRole.DeadTree => LargeGrowth * Math.Min(TreeScale, Math.Min(TreeHeight / height,
                (art.Row is null ? TreeWidth : footprintTiles * 0.95f) / width)),
            SceneryRole.Shrub => Math.Min(ShrubScale, ShrubWidth / width),
            SceneryRole.Obstacle => LargeGrowth * Math.Min(ObstacleScale, footprintTiles * 1.05f / width),
            _ => ClutterScale,
        };
    }

    /// <summary>The nature model <paramref name="art"/> names, or null when its file is not there (or not imported yet).</summary>
    public SceneryModel? FindArt(SceneryArtModel art)
    {
        var source = art.Role == SceneryRole.Clutter
            ? ClutterModels.Instance.Plant(art.Model) : ScreeArt.For(art.Model) is not null
            ? LoadVariant(art.Model) : Load(FolderOf(art), art.Model, SwayOf(art), tree: art.Role is SceneryRole.Tree or SceneryRole.DeadTree);
        if (source is null || !(art.Role == SceneryRole.Clutter ||
            (art.Role == SceneryRole.Shrub && source.Bounds.Size.Y * BaseScale(art, source.Bounds, 1) <= MapSpace.TileSize)))
        {
            return source;
        }

        if (!_details.TryGetValue(source, out var detail))
        {
            _details[source] = detail = new SceneryModel(source.Parts, source.Material) { Small = true, WinterBatch = source.WinterBatch };
        }

        return detail;
    }

    /// <summary>The folder a nature model is in.</summary>
    public static string FolderOf(SceneryArtModel art) => art.Role == SceneryRole.Clutter ? ClutterFolder : NatureFolder;

    /// <summary>How far a nature model's top moves in the wind, in its heights (ADR-489): trees a twentieth, dead trees and shrubs less, plants more.</summary>
    private static float SwayOf(SceneryArtModel art) => !art.Sways ? 0f : art.Role switch
    {
        SceneryRole.Tree => 0.05f,
        SceneryRole.DeadTree => 0.03f,
        SceneryRole.Shrub => 0.06f,
        _ => 0.12f,
    };

    /// <summary>
    /// A tree's meshes sway in the wind (ADR-489), from the model's foot up, its top moving a twentieth of its height (a forest's less, it is
    /// wide); rocks and the other objects stand still.
    /// </summary>
    private static float SwayOf(string path)
    {
        var name = path.GetFile();
        return name.Contains("_forest_", StringComparison.Ordinal) ? 0.025f
            : name.Contains("_tree_", StringComparison.Ordinal) || name.Contains("_dead-tree_", StringComparison.Ordinal) ? 0.05f
            : 0f;
    }

    /// <summary>The meshes made to sway <paramref name="sway"/> of the model's height, from its foot up; as they are for 0.</summary>
    private static List<(Mesh Mesh, Transform3D Place)> Sway(float sway, List<(Mesh Mesh, Transform3D Place)> parts, bool tree, bool owned)
    {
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
                return (Foliage.Swaying(p.Mesh, Math.Min(low, high), Math.Abs(high - low), sway, tree: tree, inPlace: owned), p.Place);
            }),
        ];
    }

    /// <summary>The model of a map object other than scenery (ADR-437), or null when its file is not there.</summary>
    public SceneryModel? FindObject(KnownObject known, string? style, out string? drawnStyle)
    {
        var name = ObjectModelName(known, style);
        var model = Load(ObjectFolder, name);
        drawnStyle = model is null ? null : style;
        return model is null && name != ObjectModelName(known.Definition)
            ? Load(ObjectFolder, ObjectModelName(known.Definition)) : model;
    }

    // Only catalogued art can select a resource path. Unresolved pickups retain their tier shape.
    private static string ObjectModelName(KnownObject known, string? style)
    {
        if (known.Look.Artifact is { } id && ArtifactCatalog.Default.Contains(id))
        {
            return "object_artifact_" + ArtifactCatalog.BaseOf(id).Value;
        }

        var name = ObjectModelName(known.Definition);
        return style is null ? name : name + "_" + style;
    }

    /// <summary>The file name of <paramref name="definition"/>'s model without the extension: <c>object_pile_gold</c> for <c>pile.gold</c>.</summary>
    public static string ObjectModelName(MapObjectDefinition definition) =>
        definition.ArtifactTier == ArtifactTier.Treasure ? "object_artifact_minor" : "object_" + definition.Id.Replace('.', '_');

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

    /// <summary>
    /// The model <paramref name="name"/> of <paramref name="folder"/>: its first file that loads (a light copy not imported yet gives way to the full
    /// file), its meshes made to sway <paramref name="sway"/> (null: as its file name says, the family models').
    /// </summary>
    private SceneryModel? Load(string folder, string name, float? sway = null, string? variant = null, bool tree = false)
    {
        var binding = MaterialCatalog.Default.For(variant ?? name);
        if (binding is not null && (binding.Mesh != name || folder != NatureFolder) ||
            binding is null && MaterialCatalog.Default.For(name) is not null)
        {
            throw new InvalidDataException($"Inconsistent material assignment for {variant ?? name}");
        }

        foreach (var path in FilesOf(folder, name))
        {
            var wind = sway ?? SwayOf(path);
            if (LoadSource(path, binding is not null) is { } model)
            {
                return Prepare(path, model, binding, wind, tree || (sway is null && wind > 0f));
            }
        }

        return binding is null ? null : throw new InvalidDataException($"Missing converted geometry {name}");
    }

    /// <summary>
    /// The nature models' colours: their pictures are grey detail or shared atlases the vertex colours tint (as their makers say to keep), which
    /// Godot's glTF import leaves off.
    /// </summary>
    internal static void TintByVertices(Mesh mesh)
    {
        if (mesh is not ArrayMesh arrays)
        {
            return;
        }

        for (var surface = 0; surface < arrays.GetSurfaceCount(); surface++)
        {
            if ((arrays.SurfaceGetFormat(surface) & Mesh.ArrayFormat.FormatColor) != 0 && arrays.SurfaceGetMaterial(surface) is BaseMaterial3D material)
            {
                material.VertexColorUseAsAlbedo = true;
            }
        }
    }

    // Keep the custom surfaces independent of the textured structure and its winter finish.
    private static void ApplyObjectMaterials(Mesh mesh, string file)
    {
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            if (mesh.SurfaceGetMaterial(i) is not BaseMaterial3D material)
            {
                continue;
            }

            var shader = material.ResourceName switch
            {
                "Sails" or "Paddles" => "site_machinery",
                "Glow" => "site_glow",
                "Portal" => "site_portal",
                "MillSaw" => "mill_saw",
                "MineMotion" => "mine_motion",
                "MineAir" => "mine_air",
                "MineHeat" => "mine_heat",
                "Pickup_matte" or "Pickup_metal" when file == "object_pile_ore.glb" => "mine_mineral",
                "Pickup_metal" when file == "object_pile_mercury.glb" => "mine_mineral",
                "Pickup_metal" when mesh is ArrayMesh tagged &&
                    (tagged.SurfaceGetFormat(i) & Mesh.ArrayFormat.FormatTexUV2) != 0 => "mine_mineral",
                "Pickup_fire" => "campfire",
                "Pickup_coins" => "coin_gold",
                "Pickup_jewels" => "chest_jewels",
                "Pickup_crystal" => "red_crystal",
                _ => null,
            };
            if (shader is not null)
            {
                var effect = new ShaderMaterial
                {
                    ResourceName = material.ResourceName,
                    Shader = GD.Load<Shader>($"res://shared/shaders/{shader}.gdshader"),
                };
                if (shader == "site_machinery")
                {
                    effect.SetShaderParameter("wheel", material.ResourceName == "Paddles");
                }
                else if (shader == "coin_gold" && file == "object_chest.glb")
                {
                    effect.SetShaderParameter("under_lid", true);
                }
                else if (shader == "mine_mineral")
                {
                    effect.SetShaderParameter("stone", material.AlbedoTexture);
                    effect.SetShaderParameter("relief", material.NormalTexture);
                    effect.SetShaderParameter("loose_flask", file == "object_pile_mercury.glb");
                    effect.SetShaderParameter("ore_matrix", material.ResourceName == "Pickup_matte");
                }
                mesh.SurfaceSetMaterial(i, effect);
            }
            else if (mesh is ArrayMesh array && (array.SurfaceGetFormat(i) & Mesh.ArrayFormat.FormatColor) != 0)
            {
                material.VertexColorUseAsAlbedo = true;
            }
        }
    }

    private SceneryModel? LoadSource(string path, bool converted)
    {
        if (_loaded.TryGetValue(path, out var model))
        {
            return model;
        }

        // a file that fails to load (not imported in this app yet) keeps the boxes, as a missing one does
        var file = TakeResource(path) as PackedScene;
        if (file is { } loaded)
        {
            using var scene = loaded; // disposed now: the meshes are kept, not the scene (ADR-308)
            var root = scene.Instantiate<Node3D>();
            var parts = new List<(Mesh Mesh, Transform3D Place)>();
            foreach (var instance in root.FindChildren("*", nameof(MeshInstance3D), recursive: true, owned: false).Prepend(root).OfType<MeshInstance3D>())
            {
                if (instance.Mesh is { } mesh)
                {
                    if (path.StartsWith(NatureFolder, StringComparison.Ordinal) || path.StartsWith(ClutterFolder, StringComparison.Ordinal))
                    {
                        if (!converted)
                        {
                            if (Enumerable.Range(0, mesh.GetSurfaceCount()).Any(i =>
                                    mesh.SurfaceGetMaterial(i)?.ResourceName.StartsWith("ew_", StringComparison.Ordinal) == true))
                            {
                                root.Free();
                                throw new InvalidDataException($"Undeclared converted mesh {path}");
                            }

                            TintByVertices(mesh);
                        }
                    }
                    else if (path.StartsWith(ObjectFolder, StringComparison.Ordinal) &&
                             mesh.SurfaceGetMaterial(0)?.ResourceName is { } name && name.StartsWith("Artifact_", StringComparison.Ordinal))
                    {
                        var icon = IconLibrary.Path("icon_artifact_" + name["Artifact_".Length..], IconStyle.Coloured);
                        if (icon is null || GD.Load<Texture2D>(icon) is not { } paint)
                        {
                            root.Free();
                            return null;
                        }

                        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/artifact.gdshader") };
                        material.SetShaderParameter("paint", paint);
                        mesh.SurfaceSetMaterial(0, material);
                    }
                    else if (path.StartsWith(ObjectFolder, StringComparison.Ordinal))
                    {
                        ApplyObjectMaterials(mesh, path.GetFile());
                    }
                    else if (path.StartsWith(GuardFolder, StringComparison.Ordinal) && mesh.SurfaceGetMaterial(0) is BaseMaterial3D { AlbedoTexture: { } paint })
                    {
                        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/guard_idle.gdshader") };
                        material.SetShaderParameter("paint", paint);
                        mesh.SurfaceSetMaterial(0, material);
                    }

                    var place = Transform3D.Identity;
                    for (Node? node = instance; node is Node3D spatial && node != root; node = node.GetParent())
                    {
                        place = spatial.Transform * place;
                    }

                    if (SceneryLod.LevelsFor(path) is { } levels && TakeResource(levels) is { } indices)
                    {
                        mesh = SceneryLod.Prepare(path, mesh, indices);
                    }

                    if (path.StartsWith(ObjectFolder, StringComparison.Ordinal))
                    {
                        foreach (var piece in LastingEffects.SiteParts(mesh))
                        {
                            parts.Add((piece, place));
                        }
                    }
                    else
                    {
                        parts.Add((mesh, place));
                    }
                }
            }

            root.Free();
            model = parts.Count > 0 ? new SceneryModel(parts) : null;
        }

        _loaded[path] = model;
        return model;
    }
}

/// <summary>A scenery model's meshes, each with its place in the model.</summary>
internal sealed class SceneryModel(IReadOnlyList<(Mesh Mesh, Transform3D Place)> parts, Material? material = null)
{
    public Material? Material { get; } = material;

    public bool WinterBatch { get; init; }
    public bool Small { get; init; }

    public IReadOnlyList<(Mesh Mesh, Transform3D Place)> Parts { get; } = parts;

    public int RegionTiles { get; } = SceneryLod.RegionTiles(parts[0].Mesh);

    /// <summary>The box around the whole model, in its own space.</summary>
    public Aabb Bounds { get; } = parts.Select(p => p.Place * p.Mesh.GetAabb()).Aggregate((a, b) => a.Merge(b));

    private static readonly string GoldPileId = BuiltInMapObjects.PileId(ResourceType.Gold);

    public const float ArtifactScale = 0.7f;
    public const float LumberPileScale = 0.8f;
    private static readonly string LumberPileId = BuiltInMapObjects.PileId(ResourceType.Lumber);

    // The local mast passes through the roof even after an editor rotation or reflection.
    public (Vector3 Top, float Length) Banner(AdventureMap map, KnownObject known, Vector3 top)
    {
        var place = Place(map, known);
        var bounds = place * Bounds;
        if (MapObjectKinds.Get(known.Definition.Kind).Entrance != MapObjectKinds.EntranceRole.ResourceSite)
        {
            var mast = known.Definition.Id switch
            {
                BuiltInMapObjects.Windmill => new Vector3(-0.252f, 0, -0.558f),
                BuiltInMapObjects.MysticalGarden => new Vector3(-0.47f, 0, -0.42f),
                BuiltInMapObjects.Dwelling => new Vector3(1.05f, 0, -0.32f),
                _ when known.Definition.Town.HasValue => new Vector3(0.65f, 0, -1.42f),
                _ => new Vector3(0, 0, -0.505f),
            };
            var anchor = place * mast;
            top.X = anchor.X;
            top.Z = anchor.Z;
        }

        top.Y = Math.Max(top.Y, bounds.End.Y + (known.Definition.Town.HasValue ? 0.28f : 0.16f));
        return (top, top.Y - bounds.Position.Y);
    }

    /// <summary>
    /// Where the model of <paramref name="known"/> stands: centred on its footprint's box, on the lowest ground of its blocked cells, made no
    /// larger than the footprint before pickup scale, turned and mirrored as the piece lies. A footprint that looks the same turned a quarter (or a half)
    /// is turned further by its tile, so the same rock does not stand alike everywhere.
    /// A pile turns 30–45°. Buildings turn up to 15° either way and keep their approach.
    /// </summary>
    public Transform3D Place(AdventureMap map, KnownObject known)
    {
        var drawn = known.Definition.Footprint;
        var outside = drawn == BuiltInMapObjects.MineFootprint || drawn == BuiltInMapObjects.CompactMineFootprint;
        var building = BuildingLayout.Applies(known.Definition);
        var layout = building
            ? BuildingLayout.Fit(drawn, Bounds.Size.X, Bounds.Size.Z, BuildingLayout.DegreesAt(known.Position))
            : default;
        var slant = Mathf.DegToRad(outside ? ResourceModelLayout.SiteDegrees(known.Position)
            : known.Definition.Kind == MapObjectKind.ResourcePile
                ? ResourceModelLayout.PileDegrees(known.Position, known.Definition.Id == LumberPileId)
                : 0f);
        var (cos, sin) = (MathF.Abs(MathF.Cos(slant)), MathF.Abs(MathF.Sin(slant)));
        // Pack the rows closer together while retaining roof height and the depth of the footing.
        var plan = outside
            ? new Vector3(ResourceModelLayout.YardWidth / Math.Max(ResourceModelLayout.YardWidth, Bounds.Size.X), 1,
                ResourceModelLayout.YardDepth / Math.Max(ResourceModelLayout.YardDepth, Bounds.Size.Z))
            : Vector3.One;
        if (known.Definition.Id.StartsWith("scenery.mountain.", StringComparison.Ordinal) &&
            SnowCover.Applies(map, known.Definition, known.Position, known.Footprint))
        {
            // Let the snow-covered slate carry the ridge, with the original peaks breaking its skyline.
            plan.Y = 0.31f;
        }

        var size = Bounds.Size * plan;
        var (across, deep) = ((size.X * cos) + (size.Z * sin), (size.X * sin) + (size.Z * cos)); // the turned model's box
        // The last row of a mine is the approach, including a possible independent guard (ADR-599).
        var depth = outside ? drawn.Height - 1 : drawn.Height;
        var scale = building ? layout.Scale :
            Math.Min(1f, Math.Min(drawn.Width * MapSpace.TileSize / Math.Max(across, 0.01f), depth * MapSpace.TileSize / Math.Max(deep, 0.01f)));
        // Visual scale only. Centre pickups on their original visit cell (ADR-587).
        scale *= known.Definition.Id switch
        {
            _ when known.Definition.ArtifactTier.HasValue => ArtifactScale,
            BuiltInMapObjects.TravelersWagon => 1.5f,
            BuiltInMapObjects.PandorasBox or BuiltInMapObjects.SupplyCrates => 1.2f,
            var id when id == GoldPileId => 1.3f,
            var id when id == LumberPileId => LumberPileScale,
            _ => 1f,
        };
        var centre = Bounds.GetCenter();
        var fit = new Transform3D(Basis.FromScale(plan * scale), new Vector3(-centre.X, -Bounds.Position.Y, -centre.Z) * plan * scale);

        var orientation = known.Orientation;
        // Keep authored openings, paired posts and pickup fronts in their map orientation.
        var turns = orientation.Turns + (drawn.HasVisit ? 0 : Spare(drawn, known));
        var mirror = orientation.Mirrored && !Same(drawn, drawn.Oriented(new Orientation(0, mirrored: true)))
            ? Basis.Identity.Scaled(new Vector3(-1, 1, 1))
            : Basis.Identity;
        var basis = new Basis(Vector3.Up, (-Mathf.Pi / 2 * turns) - slant) * mirror; // a quarter turn clockwise seen from above (y grows south)
        if (building)
        {
            fit = new Transform3D(new Basis(Vector3.Up, -Mathf.DegToRad(layout.Degrees)), Vector3.Right * layout.OffsetX) * fit;
        }

        var lying = known.Footprint;
        var ground = float.MaxValue;
        var highest = float.MinValue;
        var blocks = lying.OccupiedCells.Any(c => c.Cell == FootprintCell.Blocked); // a pile is all entrance (ADR-437): its own tile then
        foreach (var (dx, dy, cell) in lying.OccupiedCells)
        {
            var at = known.Position.Offset(dx, dy);
            if ((cell == FootprintCell.Blocked || !blocks) && map.Contains(at))
            {
                var surface = MapSpace.ToGround(map, at).Y;
                ground = Math.Min(ground, surface);
                highest = Math.Max(highest, surface);
            }
        }

        var corner = MapSpace.ToWorld(known.Position);
        var origin = new Vector3(
            corner.X + ((lying.Width - 1) * MapSpace.TileSize / 2),
            ground == float.MaxValue ? corner.Y : ground,
            corner.Z + (((outside ? depth : lying.Height) - 1) * MapSpace.TileSize / 2));
        if ((outside || known.Definition.Town.HasValue) && Bounds.Position.Y < 0 && highest != float.MinValue)
        {
            // Towns and resource sites have a buried footing below local y=0. Seat the work floor
            // on the high side of the rolling ground while keeping the foot sunk on the low side.
            var footing = -Bounds.Position.Y * scale;
            origin.Y = Math.Min(highest - footing, ground - 0.04f);
        }

        // A lake's very shallow bed disappears if seated like a building on the lowest
        // corner of a dune. Seat it partway up the bank, limiting the lift on cliffs.
        if (known.Definition.Id.StartsWith("scenery.lake.", StringComparison.Ordinal) ||
            known.Definition.Id.StartsWith("scenery.pond.", StringComparison.Ordinal))
        {
            origin.Y += Math.Clamp((highest - ground) * 0.36f, 0, 0.14f);
        }

        if (known.Definition.ArtifactTier.HasValue)
        {
            origin.Y += 0.13f;
        }

        return new Transform3D(basis, origin) * fit;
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
