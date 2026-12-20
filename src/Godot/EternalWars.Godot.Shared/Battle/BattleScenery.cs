using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Scene-local references to the imported adventure art. No map objects or map shader state are required.</summary>
internal sealed class BattleScenery(Node3D field, BattleLandscape land, GraphicsLevel graphics)
{
    private SceneryModels _models = new(graphics.ModelTextures);
    private readonly Node3D _dressing = new() { Name = "Dressing" };
    private readonly List<BattleObstacle> _rocks = [];
    private int _columns;
    private readonly Dictionary<string, SceneryModel?> _art = [];

    public SceneryModel? Guard(string id) => land.Meadow ? _models.FindGuard(id) : null;

    // Change the imported art without interrupting the animation queue or resetting the fort.
    public void SetGraphics(GraphicsLevel level)
    {
        graphics = level;
        _models = new SceneryModels(level.ModelTextures);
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
        _columns = width;
        field.AddChild(_dressing);
        Dress();
        if (!land.Meadow)
        {
            return;
        }

        var size = new Vector2(width, height) * BattleSpace.CellSize;
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_meadow.gdshader") };
        const string textures = "res://shared/textures/";
        mat.SetShaderParameter("grass", GD.Load<Texture2D>(textures + "terrain/grass.png"));
        mat.SetShaderParameter("soil", GD.Load<Texture2D>(textures + "terrain/dirt.png"));
        mat.SetShaderParameter("grass_relief", GD.Load<Texture2D>(textures + "terrain/grass_normal.png"));
        mat.SetShaderParameter("soil_relief", GD.Load<Texture2D>(textures + "terrain/dirt_normal.png"));
        mat.SetShaderParameter("stones", GD.Load<Texture2D>(textures + "paths/road_cobblestone.png"));
        mat.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
        mat.SetShaderParameter("extent", size);
        mat.SetShaderParameter("variation", land.Pattern);
        mat.SetShaderParameter("wall", land.Haven ? SiegeRules.WallX * BattleSpace.CellSize : 0f);
        field.AddChild(new MeshInstance3D
        {
            Name = "Meadow",
            Mesh = new PlaneMesh { Size = new Vector2(384, 192), Material = mat },
            Position = BattleSpace.ToWorld(width / 2f, height / 2f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private void Dress()
    {
        if (Haven)
        {
            Street(_columns);
        }

        var border = new Node3D { Name = "Surround", Position = BattleSpace.Origin };
        _dressing.AddChild(border);
        foreach (var group in land.Surround(graphics == GraphicsLevel.Low).GroupBy(p => (p.Model, p.Casts)))
        {
            if (Find(group.Key.Model) is not { } model)
            {
                continue;
            }

            var transforms = group.Select(p => Fit(model, p.Size, p.Size, new Vector3(p.X, -p.Size * 0.025f, p.Z), p.Turn)).ToList();
            Batch(border, model, group.Key.Model, transforms, group.Key.Casts);
        }
    }

    public bool TryRock(BattleObstacle obstacle)
    {
        if (!land.Meadow || obstacle.Class is not (ObstacleClass.Small or ObstacleClass.Big or ObstacleClass.Rubble))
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
        var big = obstacle.Class == ObstacleClass.Big;
        var rubble = obstacle.Class == ObstacleClass.Rubble;
        if (Find(big ? "obstacle_ivy_crag" : "obstacle_ivy_boulder") is not { } model)
        {
            return false;
        }

        var size = obstacle.Rect.Width * BattleSpace.CellSize;
        var center = BattleSpace.Center(obstacle.Rect);
        var place = Fit(model, size * 0.98f, size * (rubble ? 0.42f : 0.8f), center - (Vector3.Up * 0.03f), (obstacle.Id % 4) * Mathf.Pi / 2);
        Batch(_dressing, model, $"Obstacle_{obstacle.Id}", [place], true);
        return true;
    }

    public bool Haven => land.Haven;
    public bool Paved => land.Meadow && Haven;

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

        static Material Surface(bool bridge)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_crossing.gdshader") };
            mat.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
            mat.SetShaderParameter("bridge", bridge);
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
        var town = new Node3D { Name = "HavenStreet", Position = BattleSpace.Origin };
        _dressing.AddChild(town);
        foreach (var tavern in new[] { true, false })
        {
            if (_models.HavenHouse(tavern) is not { } model)
            {
                continue;
            }

            var places = new List<Transform3D>();
            for (var i = 0; i <= land.Fort; i++)
            {
                var north = (i % 2 == 0) == tavern;
                var x = (width * BattleSpace.CellSize) + 1.55f + ((i / 2) * 2.45f) + (tavern ? 0.45f : 0f);
                var z = (north ? 1.7f : 10.1f) + (tavern ? -1.19f : 1.19f) + (i / 2 * 0.62f);
                places.Add(Fit(model, 2.05f, 1.4f, new Vector3(x, -0.035f, z), (tavern ? -0.32f : 0.30f) + (i / 2 * 0.17f)));
            }

            Batch(town, model, tavern ? "Inns" : "Houses", places, true);
        }
    }

    private SceneryModel? Find(string name)
    {
        if (!_art.TryGetValue(name, out var model))
        {
            var art = SceneryArt.Default.Models.FirstOrDefault(a => a.Model == name);
            _art[name] = model = art is null ? null : _models.FindArt(art);
        }

        return model;
    }

    private static Transform3D Fit(SceneryModel model, float width, float height, Vector3 at, float turn)
    {
        var bounds = model.Bounds;
        var size = bounds.Size;
        var scale = Math.Min(width / Math.Max(size.X, size.Z), height / size.Y);
        var foot = bounds.GetCenter() with { Y = bounds.Position.Y };
        var basis = new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale);
        return new Transform3D(basis, at - (basis * foot));
    }

    private static void Batch(Node3D parent, SceneryModel model, string name, List<Transform3D> places, bool casts)
    {
        foreach (var (mesh, place) in model.Parts)
        {
            var batch = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = places.Count,
            };
            for (var i = 0; i < places.Count; i++)
            {
                batch.SetInstanceTransform(i, places[i] * place);
            }

            parent.AddChild(new MultiMeshInstance3D
            {
                Name = name,
                Multimesh = batch,
                MaterialOverride = model.Material,
                CastShadow = casts ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
