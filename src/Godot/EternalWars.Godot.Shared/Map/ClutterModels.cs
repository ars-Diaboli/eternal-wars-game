using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>The walkable pack is one scene of named, vertex-coloured meshes (tools/ground-cover.py).
/// Load once on the calling thread, including plants shared with flower beds (ADR-566, ADR-601).</summary>
internal sealed class ClutterModels
{
    private const string Pack = "res://shared/models/ground_cover.glb";
    private readonly List<Model> _models = [];
    private readonly Dictionary<string, int> _byName = new(StringComparer.Ordinal);
    private readonly Dictionary<(TerrainType, ClutterKind), int[]> _pools = [];
    private readonly Dictionary<string, SceneryModel> _plants = new(StringComparer.Ordinal);
    private static ClutterModels? _shared;
    private readonly GraphicsQuality _quality;
    private readonly int _grass;
    private readonly int _trails;
    private readonly int _local;
    private readonly int _remnants;
    public int History(Remnant kind) => _remnants + (int)kind;
    public int Grass(GrassForm form) => _grass + (int)form;
    public bool IsGrass(int index) => index >= _grass && index < _trails;
    public int Trail(TrailKind kind) => _trails + (int)kind;
    public int Vine { get; }
    public int Flight { get; }
    public int Count => _models.Count;
    public Model this[int index] => _models[index];
    public int IndexOf(string name) => _byName[name];
    public SceneryModel? Plant(string name) => _plants.GetValueOrDefault(name);

    // Both levels and flower beds share one prepared pack. Changing presets on
    // the next map must not pin the previous tier or mutate a still visible map.
    public static ClutterModels For(GraphicsQuality quality)
    {
        if (_shared?._quality != quality) _shared = new ClutterModels(quality);
        return _shared;
    }

    private ClutterModels(GraphicsQuality quality)
    {
        _quality = quality;
        var catalog = SceneryArt.Default.Models.Where(m => m.Role == SceneryRole.Clutter).ToDictionary(m => m.Model);
        var finishes = new Dictionary<CoverFinish, BaseMaterial3D>();
        using var scene = GD.Load<PackedScene>(Pack);
        var root = scene.Instantiate();
        try
        {
            foreach (var node in root.GetChildren().OfType<MeshInstance3D>())
            {
                string name = node.Name;
                var mesh = node.Mesh;
                if (SceneryLod.ResourceFor(name) is { } path)
                {
                    mesh = SceneryLod.Prepare(name, mesh, GD.Load<Resource>(path));
                }

                // Prepare normally owns a private mesh. The imported-LOD path still
                // needs a private surface before assigning the selected material.
                if (mesh == node.Mesh) mesh = (Mesh)mesh.Duplicate();
                var size = mesh.GetAabb().Size;
                var original = (BaseMaterial3D)mesh.SurfaceGetMaterial(0);
                if (!original.HasMeta("cover_albedo"))
                    throw new InvalidDataException($"Reimport ground_cover.glb for {name} with cover_tiers.gd.");
                var finish = CoverFinish.For(name, original.GetMeta("cover_albedo").AsString(), quality);
                if (!finishes.TryGetValue(finish, out var material))
                {
                    material = (BaseMaterial3D)original.Duplicate();
                    material.VertexColorUseAsAlbedo = true;
                    material.AlbedoTexture = LoadMap(finish.Albedo);
                    if (finish.Normal is { } normal)
                    {
                        material.NormalEnabled = true;
                        material.NormalTexture = LoadMap(normal);
                        material.NormalScale = finish.Strength;
                    }

                    finishes.Add(finish, material);
                }

                mesh.SurfaceSetMaterial(0, material);
                var art = catalog.GetValueOrDefault(name);
                if (art?.Sways == true)
                {
                    mesh = Foliage.Swaying(mesh, 0, size.Y, 0.12f, inPlace: true);
                    var floating = MeadowMotion.Floats(name);
                    var rate = art.Dresses.Contains(SceneryArt.Reed) ? 0.67f : art.Dresses.Contains(SceneryArt.Flower) ? 1.34f : 1f;
                    for (var i = 0; i < mesh.GetSurfaceCount(); i++)
                    {
                        if (mesh.SurfaceGetMaterial(i) is ShaderMaterial plant)
                        {
                            plant.SetShaderParameter("stem_rate", rate);
                            plant.SetShaderParameter("floating_plant", floating);
                        }
                    }
                }

                _byName.Add(name, Count);
                // Equivalent sides from the fitted cover survey, divided by its model scale.
                var side = name switch { "clutter_bramble_runner" => 0.241f, "clutter_daisies" => 0.217f, _ => 0f };
                _models.Add(new Model(mesh, size, art?.Scale ?? (art is null ? 1.25f : SceneryModels.ClutterScale), side, name));
                if (art is not null)
                {
                    _plants.Add(name, new SceneryModel([(mesh, Transform3D.Identity)]));
                }
            }
        }
        finally
        {
            root.Free();
        }

        _grass = Count;
        foreach (var form in Enum.GetValues<GrassForm>())
        {
            var mesh = GroundVegetation.Grass(form);
            var size = mesh.GetAabb().Size;
            _models.Add(new Model(mesh, size, 1, MathF.Sqrt(size.X * size.Z), "grass"));
        }

        _trails = Count;
        foreach (var kind in Enum.GetValues<TrailKind>())
        {
            _models.Add(new Model(TrailMeshes.Create(kind), Vector3.Zero, 1));
        }

        _local = Count;
        foreach (var detail in Enum.GetValues<LocalDetail>())
        {
            var mesh = HabitatMeshes.Create(detail);
            var size = mesh.GetAabb().Size;
            var side = detail >= LocalDetail.FrozenReeds ? MathF.Sqrt(size.X * size.Z) : 0f;
            _models.Add(new Model(mesh, size, 1, side, detail.ToString()));
        }

        Vine = Count;
        _models.Add(new Model(GroundVegetation.Vine(), Vector3.Zero, 1));
        Flight = Count;
        _models.Add(new Model(GroundVegetation.Wings(), Vector3.Zero, 1));

        _remnants = Count;
        foreach (var kind in Enum.GetValues<Remnant>())
        {
            var mesh = LandscapeRemnants.Create(kind);
            _models.Add(new Model(mesh, mesh.GetAabb().Size, 1));
        }

        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            if (GroundClutter.Look(terrain) is not { } look)
            {
                continue;
            }

            foreach (var (kind, _) in look.Kinds)
            {
                _pools[(terrain, kind)] = [.. GroundCover.Models(terrain, kind).DefaultIfEmpty("clutter_pebbles").Select(n => _byName[n])];
            }
        }
    }

    private static Texture2D LoadMap(string path) => GD.Load<Texture2D>("res://shared/models/" + path)
        ?? throw new InvalidDataException($"Missing ground cover texture {path}.");

    /// <summary>Limit each kind to a few local varieties so even a mixed square needs few draw calls.</summary>
    public int Select(TerrainType terrain, CoverSite site, CommunityPiece item, int cx, int cy)
    {
        var piece = item.Piece;
        if (item.Model is { } name)
        {
            return _byName[name];
        }

        if ((item.Detail ?? LocalScatter.Pick(terrain, site, piece)) is { } detail)
        {
            return _local + (int)detail;
        }

        var choices = _pools[(terrain, piece.Kind)];
        var count = Math.Min(piece.Kind is ClutterKind.Tuft or ClutterKind.Pebbles ? 3 : 2, choices.Length);
        var pick = (int)(((piece.Shade + piece.Turn) % 1f) * count) % count;
        return choices[SquareChoice(choices.Length, count, pick, cx, cy, (int)terrain * 8 + (int)piece.Kind)];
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

    // Bounds are read here on the main thread. Chunk workers only need the values.
    public sealed record Model(Mesh Mesh, Vector3 Size, float Scale, float DensitySide = 0, string Family = "")
    {
        public float Bias { get; } = SceneryLod.BiasOf(Mesh);
    }
}
