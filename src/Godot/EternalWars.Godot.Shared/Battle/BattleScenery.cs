using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Scene-local references to the imported adventure art. No map objects or map shader state are required.</summary>
internal sealed class BattleScenery(Node3D field, BattleLandscape land, GraphicsLevel graphics, SceneryModels? reuse)
{
    internal SceneryModels Models { get; private set; } = reuse?.Textures == graphics.ModelTextures ? reuse : new(graphics.ModelTextures);
    private readonly List<CellBatch> _batches = [];
    private readonly Node3D _dressing = new() { Name = "Dressing" };
    private readonly List<BattleObstacle> _rocks = [];
    private readonly SceneryContact _contact = SceneryContact.On(land.Terrain);
    private Vector4 Deposits => new(_contact.Moss, _contact.Sediment, _contact.Dampness, _contact.Snow);
    private ShaderMaterial? _ground;
    internal TerrainType Terrain => land.Terrain;
    internal TerrainType? Footing(float x) => land.Fort > 0 &&
        x >= (SiegeRules.WallX - (land.Fort >= 2 ? SiegeRules.MoatColumns : 0)) * BattleSpace.CellSize ? null : land.Terrain;
    internal void SetAtmosphere(bool enabled) => _ground?.SetShaderParameter("breeze", enabled);
    private int _columns;
    private readonly Dictionary<string, SceneryModel?> _art = [];

    // Test missing guard art through the ordinary lookup without moving shared files.
    private readonly bool _omitGuards = OS.IsDebugBuild() && LaunchArguments.AutoInput is not null &&
        OS.GetCmdlineUserArgs().Contains("--battle-missing-guards");

    public SceneryModel? Guard(string id) => _omitGuards ? null : Models.FindGuard(id);

    // Change the imported art without interrupting the animation queue or resetting the fort.
    public void SetGraphics(GraphicsLevel level)
    {
        graphics = level;
        if (Models.Textures != level.ModelTextures) Models = new SceneryModels(level.ModelTextures);
        Release();
        _art.Clear();
        _dressing.ClearChildren();
        Dress();
        foreach (var rock in _rocks)
        {
            PlaceRock(rock);
        }
    }

    public void Build(int width, int height)
    {
        var timer = LaunchArguments.PerfBattle is not null || (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
            ? System.Diagnostics.Stopwatch.StartNew() : null;
        _columns = width;
        field.AddChild(_dressing);
        // Only independent resources share a worker batch (ADR-628). The normal loader
        // still handles cached art, dependencies, unavailable files and the remaining props.
        var props = land.Surround(graphics == GraphicsLevel.Low).ToList();
        var pending = Request(GroundImages(land.Terrain).Concat(Models.BattleSources(props.Select(p => p.Model)))).ToArray();
        var resources = pending.Select(p => ResourceLoader.LoadThreadedGet(p)).ToArray();
        var loaded = timer?.Elapsed.TotalMilliseconds ?? 0;
        Dress(props);
        if (timer is not null) GD.Print($"Battle dressing ms: batch={loaded:F2} assembly={timer.Elapsed.TotalMilliseconds - loaded:F2} requests={pending.Length}");
        var size = new Vector2(width, height) * BattleSpace.CellSize;
        var mat = _ground = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_ground.gdshader") };
        using var surface = AdventureMapView.TerrainMaterial(land.Terrain, 4f);
        var wear = AdventureMapView.TexturePath(land.Art.Wear);
        var relief = TerrainSplat.Suffixed(wear, "normal");
        mat.SetShaderParameter("ground", surface.AlbedoTexture);
        mat.SetShaderParameter("ground_colour", surface.AlbedoTexture is null ? surface.AlbedoColor : AdventureMapView.Tint(land.Terrain));
        mat.SetShaderParameter("ground_relief", surface.NormalTexture);
        mat.SetShaderParameter("occlusion", surface.AOTexture);
        mat.SetShaderParameter("roughness_map", surface.RoughnessTexture);
        mat.SetShaderParameter("lava_light", surface.EmissionTexture);
        if (ResourceLoader.Exists(wear)) mat.SetShaderParameter("soil", GD.Load<Texture2D>(wear));
        if (ResourceLoader.Exists(relief)) mat.SetShaderParameter("soil_relief", GD.Load<Texture2D>(relief));
        GC.KeepAlive(resources); // Keep the resource cache populated through the last texture lookup.
        if (land.Fort > 0)
        {
            var road = land.Town?.Value switch
            {
                TownIds.Stronghold or TownIds.SwampBestiary => "dirt",
                TownIds.Sylvan or TownIds.Inferno or TownIds.Necropolis => "gravel",
                _ => "cobblestone",
            };
            mat.SetShaderParameter("stones", GD.Load<Texture2D>($"res://shared/textures/paths/road_{road}.png"));
            mat.SetShaderParameter("unpaved", road == "dirt");
            mat.SetShaderParameter("keep", land.Fort >= 2);
        }

        mat.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
        var pattern = land.Ground;
        mat.SetShaderParameter("landmark_trail", new Vector2(pattern.LandmarkTrail.Z, pattern.LandmarkTrail.Slope));
        using var image = Image.CreateFromData(pattern.Width, pattern.Height, false, Image.Format.Rgb8, pattern.Raster());
        mat.SetShaderParameter("deposits", ImageTexture.CreateFromImage(image));
        mat.SetShaderParameter("margin", BattleGroundPattern.Margin);
        mat.SetShaderParameter("contact", Deposits);
        mat.SetShaderParameter("forest", land.Terrain == TerrainType.ForestFloor);
        mat.SetShaderParameter("dirt_field", land.Terrain == TerrainType.Dirt);
        mat.SetShaderParameter("highlands", land.Terrain == TerrainType.Highlands);
        mat.SetShaderParameter("snow", land.Terrain == TerrainType.Snow);
        mat.SetShaderParameter("tundra", land.Terrain == TerrainType.Tundra);
        mat.SetShaderParameter("circles", land.Terrain == TerrainType.StoneCircles);
        mat.SetShaderParameter("rocky", land.Terrain == TerrainType.RockyGround);
        mat.SetShaderParameter("wasteland", land.Terrain == TerrainType.Wasteland);
        mat.SetShaderParameter("cursed", land.Terrain == TerrainType.CursedLands);
        mat.SetShaderParameter("sand", land.Terrain == TerrainType.Sand);
        mat.SetShaderParameter("grit", land.Terrain == TerrainType.Rough);
        SetTown(mat);
        mat.SetShaderParameter("meadow", land.Terrain == TerrainType.Grass);
        mat.SetShaderParameter("lava", land.Terrain == TerrainType.Lava);
        mat.SetShaderParameter("marsh", land.Terrain == TerrainType.Swamp);
        mat.SetShaderParameter("shallows", land.Terrain == TerrainType.ShallowWater);
        mat.SetShaderParameter("coast", land.Terrain == TerrainType.Beach);
        mat.SetShaderParameter("ice", land.Terrain == TerrainType.Ice);
        mat.SetShaderParameter("coal", land.Terrain == TerrainType.CoalMine);
        mat.SetShaderParameter("cavern", land.Family == SceneryFamilies.Deep);
        mat.SetShaderParameter("yard_colour", SiegeLook.Of(land.Town).Yard);
        mat.SetShaderParameter("extent", size);
        mat.SetShaderParameter("variation", land.Pattern);
        mat.SetShaderParameter("wall", land.Fort > 0 ? SiegeRules.WallX * BattleSpace.CellSize : 0f);
        field.AddChild(new MeshInstance3D
        {
            Name = land.Terrain.ToString(),
            Mesh = BattleGroundMesh.Build(land.Relief, mat),
            Position = BattleSpace.Origin,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    // While Tactics is waiting for input, use the default width to identify likely
    // art. Placement and any missing sources still come from the selected width.
    internal static IEnumerable<string> WidthRequests(BattleState battle, GraphicsLevel level)
    {
        var preview = new BattleLandscape(battle.Terrain, battle.Location, battle.Width, battle.IsAmbush, null);
        var models = new SceneryModels(level.ModelTextures);
        var names = preview.Surround(level == GraphicsLevel.Low).Select(p => p.Model);
        return Request(GroundImages(preview.Terrain).Concat(models.BattleSources(names)));
    }

    private static IEnumerable<string> Request(IEnumerable<string> paths) =>
        paths.Distinct(StringComparer.Ordinal)
            .Where(p => ResourceLoader.Exists(p) && !ResourceLoader.HasCached(p))
            .Take(12)
            .Where(p => ResourceLoader.LoadThreadedRequest(p) == Error.Ok);

    private static IEnumerable<string> GroundImages(TerrainType terrain)
    {
        var ground = AdventureMapView.TexturePath(terrain);
        yield return ground;
        foreach (var channel in new[] { "normal", "ao", "roughness", "emissive" })
            yield return TerrainSplat.Suffixed(ground, channel);
        var wear = AdventureMapView.TexturePath(BattleBiome.Of(terrain).Wear);
        yield return wear;
        yield return TerrainSplat.Suffixed(wear, "normal");
    }

    private void Dress(IEnumerable<BattleLandscape.Prop>? props = null)
    {
        if (land.Fort > 0)
        {
            Street(_columns);
        }

        var border = new Node3D { Name = "Surround" };
        _dressing.AddChild(border);
        props ??= land.Surround(graphics == GraphicsLevel.Low);
        foreach (var group in props.GroupBy(p => (p.Model, p.Casts, p.Fine)))
        {
            if (Find(group.Key.Model) is not { } model)
            {
                continue;
            }

            var transforms = group.Select(p => Fit(model, p.Size, p.Size,
                BattleSpace.Origin + new Vector3(p.X, land.Relief.HeightAt(p.X, p.Z) - (p.Pressed ? 0.0005f : p.Size * 0.025f), p.Z),
                p.Turn, p.Pressed)).ToList();
            Batch(border, model, group.Key.Model, transforms, group.Key.Casts);
        }
    }

    public bool TryRock(BattleObstacle obstacle)
    {
        if (obstacle.Class == ObstacleClass.Wall)
        {
            return false;
        }

        if (!PlaceRock(obstacle))
        {
            return false;
        }

        _rocks.Add(obstacle);
        return true;
    }

    private bool PlaceRock(BattleObstacle obstacle)
    {
        var cliff = obstacle.Class == ObstacleClass.Cliff;
        var big = cliff || obstacle.Class == ObstacleClass.Big;
        var rubble = obstacle.Class == ObstacleClass.Rubble;
        var name = rubble ? "obstacle_river_shingle" : big ? land.Art.Big : land.Art.Small;
        var model = Find(name) ?? Find(big ? "obstacle_folded_gneiss" : "obstacle_granite_erratic");
        if (model is null)
        {
            return false;
        }

        var width = obstacle.Rect.Width * BattleSpace.CellSize;
        var center = BattleSpace.Center(obstacle.Rect) - (Vector3.Up * 0.02f);
        var places = new List<Transform3D>();
        if (cliff)
        {
            var start = center - (Vector3.Back * obstacle.Rect.Height * BattleSpace.CellSize / 2);
            foreach (var (z, length) in BattleLandscape.CliffSpans(obstacle.Rect.Height))
            {
                var turn = places.Count * Mathf.Pi / 2;
                var height = length < width ? 0.65f : 0.97f + 0.18f * Mathf.Sin(land.Pattern + z * 2.2f);
                places.Add(Block(model, new Vector3(width, height, length),
                    start + (Vector3.Back * z), turn));
            }
        }
        else
        {
            var height = width * (rubble ? 0.42f : 0.8f);
            places.Add(Block(model, new Vector3(width, height, width), center, (obstacle.Id % 4) * Mathf.Pi / 2));
        }

        Batch(_dressing, model, $"Obstacle_{obstacle.Id}", places, true, groundContact: !rubble);
        return true;
    }

    // Only physical cover fills a rectangular base. Decorative props keep their original aspect ratio.
    private static Transform3D Block(SceneryModel model, Vector3 size, Vector3 center, float turn)
    {
        var rotation = new Basis(Vector3.Up, turn);
        var bounds = model.Bounds;
        var span = (rotation * bounds.Size).Abs();
        var foot = bounds.GetCenter() with { Y = bounds.Position.Y };
        var basis = rotation.Scaled((size / span) * 0.98f);
        return new Transform3D(basis, center - (basis * foot));
    }

    // Both materials follow the visible fort, even when it stands on foreign ground.
    private void SetTown(ShaderMaterial mat)
    {
        var style = land.Town?.Value switch
        {
            TownIds.Haven => "haven",
            TownIds.Sylvan => "sylvan",
            TownIds.Academy => "academy",
            TownIds.Necropolis => "necropolis",
            TownIds.Inferno => "inferno",
            TownIds.Dungeon => "dungeon",
            TownIds.Stronghold => "stronghold",
            TownIds.SwampBestiary => "bestiary",
            _ => null,
        };
        if (style != null) mat.SetShaderParameter(style, true);
    }

    public void Crossing(SiegeLayout layout)
    {
        if (layout.Moat.Count == 0)
        {
            return;
        }

        var water = Surface(false);
        foreach (var rect in layout.Moat)
        {
            Add("Moat", rect, water);
        }

        var gate = layout.Structures.Single(s => s.Kind == SiegeStructureKind.Gate).Rect;
        Add("Bridge", new CellRect(gate.X - SiegeRules.MoatColumns, gate.Y, SiegeRules.MoatColumns, gate.Height), Surface(true));

        Material Surface(bool bridge)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_crossing.gdshader") };
            mat.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
            var look = SiegeLook.Of(land.Town);
            mat.SetShaderParameter("bridge", bridge);
            mat.SetShaderParameter("water_tint", look.Moat);
            mat.SetShaderParameter("timber", look.Gate);
            SetTown(mat);
            mat.SetShaderParameter("prism", land.Town?.Value == TownIds.Conflux);
            return mat;
        }

        void Add(string name, CellRect rect, Material mat) => field.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = new PlaneMesh { Size = new Vector2(rect.Width, rect.Height) * BattleSpace.CellSize, Material = mat },
            Position = BattleSpace.Center(rect) + (Vector3.Up * 0.005f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private void Street(int width)
    {
        var town = new Node3D { Name = "TownStreet" };
        _dressing.AddChild(town);
        var edge = width * BattleSpace.CellSize;
        var district = land.Town is { } style && style.Value != TownIds.Haven && BuiltInMapObjects.PlayableTowns.Contains(style)
            ? style.Value.Replace('-', '_') : null;
        // Face the open approach with a pair of houses. Higher forts extend the street outwards.
        Place(BuiltInMapObjects.Dwelling, "Houses", 2.15f, 1.65f,
            (1.60f, 2.48f, 0.30f), (1.74f, 9.44f, -0.48f));
        Place(BuiltInMapObjects.MapTavern, "Inn", 2.42f, 1.82f, (2.18f, 0.22f, -0.30f));
        if (land.Fort >= 2)
        {
            Place(BuiltInMapObjects.Marketplace, "Market", 2.52f, 1.66f,
                (2.35f, 11.93f, 0.32f), (4.25f, 2.37f, -0.12f));
        }

        if (land.Fort == 3)
        {
            Place(BuiltInMapObjects.Dwelling, "OuterRow", 2.30f, 1.86f,
                (4.8f, -0.04f, 0.24f), (4.66f, 9.34f, -0.23f));
        }

        if (district != null)
        {
            // Let the local vegetation or scree return at the edges of the street.
            // Stay beyond the ranks, the shooter and the two ends of the crossing.
            if (Find(land.Art.Brush) is { } brush)
            {
                Batch(town, brush, "Verge",
                [
                    Fit(brush, 1.14f, 1.37f, At(-0.74f, -1.87f), 1.8f),
                    Fit(brush, 0.58f, 0.53f, At(-0.52f, -0.72f), 3.5f),
                    Fit(brush, 1.12f, 0.94f, At(3.21f, 8.86f), 0.35f),
                    Fit(brush, 0.87f, 0.72f, At(0.60f, 11.83f), 2.3f),
                ], true);
            }
            if (graphics != GraphicsLevel.Low && Find(land.Art.Tuft) is { } tuft)
            {
                var patches = new List<Transform3D>();
                foreach (var (x, z) in new[] { (-4.65f, -0.32f), (0.50f, 2.1f), (0.64f, 8.94f), (2.96f, 10.1f), (-2.37f, 12.62f) })
                {
                    patches.Add(Fit(tuft, 0.46f, 0.34f, At(x, z), x));
                    patches.Add(Fit(tuft, 0.33f, 0.25f, At(x + 0.33f, z + 0.12f), z));
                    patches.Add(Fit(tuft, 0.25f, 0.17f, At(x + 0.63f, z - 0.05f), -z));
                }
                Batch(town, tuft, "StreetEdge", patches, false);
            }
        }

        Vector3 At(float x, float z) => BattleSpace.Origin + new Vector3(edge + x, -0.035f, z);

        void Place(string id, string name, float span, float height, params (float X, float Z, float Turn)[] plots)
        {
            // The common inn and market have no regional variants. Use the local
            // hamlet art for these plots, with the old street as a fallback.
            var local = district == null ? null : id switch
            {
                BuiltInMapObjects.MapTavern => Find("village_" + district),
                BuiltInMapObjects.Marketplace => Find("workshop_" + district),
                _ => null,
            };
            if ((local ?? Models.StreetHouse(land.Town, id)) is { } model)
            {
                var places = plots.Select(p => Fit(model, span, height, At(p.X, p.Z), p.Turn)).ToList();
                Batch(town, model, name, places, true);
            }
        }
    }

    private SceneryModel? Find(string name)
    {
        if (!_art.TryGetValue(name, out var model))
        {
            _art[name] = model = Models.BattleProp(name);
        }

        return model;
    }

    private static Transform3D Fit(SceneryModel model, float width, float height, Vector3 at, float turn, bool pressed = false)
    {
        var bounds = model.Bounds;
        var size = bounds.Size;
        var scale = Math.Min(width / Math.Max(size.X, size.Z), height / size.Y);
        var foot = bounds.GetCenter() with { Y = bounds.Position.Y };
        // Keep the leaf spread below the grid at 0.01 m, including the contour around one-cell holes.
        var rise = pressed ? Math.Min(scale, 0.009f / size.Y) : scale;
        var basis = new Basis(Vector3.Up, turn).Scaled(new Vector3(scale, rise, scale));
        return new Transform3D(basis, at - (basis * foot));
    }

    public void Release()
    {
        foreach (var batch in _batches) batch.Release();
        _batches.Clear();
    }

    // CellBatch fits in world space. Keep the parent at identity, including the field's 200 m offset
    // in the instances so the distance to the battle camera selects the reviewed mesh and paint.
    private void Batch(Node3D parent, SceneryModel model, string name, List<Transform3D> places, bool casts, bool groundContact = false)
    {
        foreach (var (mesh, place) in model.Parts)
        {
            var batch = new CellBatch(mesh, null, static _ => { }, model.Material, false, null, false, null, null);
            _batches.Add(batch);
            batch.Node.Name = name;
            if (groundContact)
            {
                batch.Node.SetInstanceShaderParameter("battle_contact", Deposits);
                batch.Node.SetInstanceShaderParameter("battle_floor", BattleSpace.Origin.Y);
            }
            batch.Node.CastShadow = casts ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            foreach (var transform in places) batch.Add(transform * place, Colors.White);
            batch.Upload();
            parent.AddChild(batch.Node);
        }
    }
}
