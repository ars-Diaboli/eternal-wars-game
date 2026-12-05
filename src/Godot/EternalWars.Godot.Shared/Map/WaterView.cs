using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The water of one level (ADR-478): a flat surface at the sea level (<see cref="ReliefLimits.SeaLevel"/>) over every tile of deep or shallow
/// water and the tiles round them, drawn by <c>shaders/water.gdshader</c> over the ground, which lies under it as the bed. The surface reaches
/// a tile past the water so the waterline is where the bed rises out of it, not a tile's edge; dry ground never comes below the sea level, so
/// it hides the surface there. The shader reads the shown ground's height (<see cref="ReliefSurface"/>) from a texture, <see cref="BedDensity"/>
/// texels a tile, for the depth's colour and the foam, so both follow a beach's slope and a cliff coast's face (ADR-483). The surface goes on past the map's edge with the ground's apron while that shows.
/// </summary>
public partial class WaterView : Node3D
{
    private const string ShaderPath = "res://shared/shaders/water.gdshader";
    private const string PicturePath = "res://shared/textures/terrain/water.png";

    /// <summary>How far under the sea level the surface lies, in cells: just under, so the shoreline's corners (at the sea level) stay dry.</summary>
    private const float Below = 0.01f;

    /// <summary>The surface's place among transparent things: over the rivers' strips, under the roads' (a road through a ford shows) and the fog.</summary>
    public const int Priority = -3;

    /// <summary>The bed texture's samples a tile along each axis: fine enough for a cliff's face a third of a tile wide.</summary>
    public const int BedDensity = 4;

    private readonly MeshInstance3D _surface = new() { Name = "Surface" };
    private readonly MeshInstance3D _apron = new() { Name = "Apron" };
    private AdventureMap _map = null!;
    private int _level;
    private ShaderMaterial _material = null!;
    private Image _bedImage = null!;
    private ImageTexture _bedTexture = null!;

    /// <summary>Builds the surface for <paramref name="level"/> of <paramref name="map"/>; <see cref="Refresh"/> after its terrain or heights change.</summary>
    public void Bind(AdventureMap map, int level)
    {
        _map = map;
        _level = level;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath), RenderPriority = Priority };
        if (ResourceLoader.Exists(PicturePath))
        {
            _material.SetShaderParameter("surface_picture", GD.Load<Texture2D>(PicturePath));
        }

        var normal = TerrainSplat.Suffixed(PicturePath, "normal");
        if (ResourceLoader.Exists(normal))
        {
            _material.SetShaderParameter("wave_normal", GD.Load<Texture2D>(normal));
        }

        _material.SetShaderParameter("tile_size", MapSpace.TileSize);
        _material.SetShaderParameter("floor_y", MapSpace.ToWorld(new MapPosition(0, 0, level)).Y);
        AddChild(_surface);
        AddChild(_apron);
        _surface.CastShadow = _apron.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Refresh();
    }

    /// <summary>Whether the surface past the map's edge shows (with the ground's apron, while there is fog).</summary>
    public bool ApronVisible
    {
        get => _apron.Visible;
        set => _apron.Visible = value;
    }

    /// <summary>Builds the surface and the bed's heights again: the level's terrain or heights changed.</summary>
    public void Refresh()
    {
        var (width, height) = (_map.Width, _map.Height);
        var water = new bool[width * height];
        var any = false;
        foreach (var position in _map.Positions(_level))
        {
            if (_map.GetTerrain(position) is TerrainType.Water or TerrainType.ShallowWater)
            {
                water[(position.Y * width) + position.X] = any = true;
            }
        }

        bool Covered(int x, int y)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var (nx, ny) = (Math.Clamp(x + dx, 0, width - 1), Math.Clamp(y + dy, 0, height - 1));
                    if (water[(ny * width) + nx])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        UpdateBed(any);
        var inside = new List<Vector3>();
        var outside = new List<Vector3>();
        if (any)
        {
            var apron = AdventureMapView.ApronTiles;
            for (var y = -apron; y < height + apron; y++)
            {
                for (var x = -apron; x < width + apron; x++)
                {
                    var onMap = x >= 0 && y >= 0 && x < width && y < height;
                    if (Covered(Math.Clamp(x, 0, width - 1), Math.Clamp(y, 0, height - 1)))
                    {
                        AddTile(onMap ? inside : outside, x, y);
                    }
                }
            }
        }

        AdventureMapView.Replace(_surface, ToMesh(inside));
        AdventureMapView.Replace(_apron, ToMesh(outside));
    }

    /// <summary>
    /// The shown ground's height in cells (the shader's <c>bed_heights</c>), <see cref="BedDensity"/> texels a tile from the map's first corner to
    /// its last; a texel alone (no depth anywhere) while the level has no water.
    /// </summary>
    private void UpdateBed(bool water)
    {
        var density = water ? BedDensity : 1;
        var (columns, rows) = water ? ((_map.Width * density) + 1, (_map.Height * density) + 1) : (1, 1);
        var heights = water ? ReliefSurface.Grid(_map, _level, -0.5f, -0.5f, 1f / density, columns, rows) : new float[1, 1];
        var bytes = new byte[columns * rows * 4];
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < columns; i++)
            {
                BitConverter.TryWriteBytes(bytes.AsSpan(((j * columns) + i) * 4), heights[i, j]);
            }
        }

        var image = Image.CreateFromData(columns, rows, false, Image.Format.Rf, bytes);
        if (_bedTexture is not null && _bedImage.GetWidth() == columns && _bedImage.GetHeight() == rows)
        {
            _bedImage = image;
            _bedTexture.Update(image);
        }
        else
        {
            _bedImage = image;
            _bedTexture = ImageTexture.CreateFromImage(image);
            _material.SetShaderParameter("bed_heights", _bedTexture);
        }

        _material.SetShaderParameter("corner_count", new Vector2(columns, rows));
        _material.SetShaderParameter("bed_density", (float)density);
    }

    /// <summary>A tile's square of surface, two triangles clockwise seen from above (Godot's front faces).</summary>
    private void AddTile(List<Vector3> vertices, int x, int y)
    {
        var level = MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y;
        var surface = level + (((ReliefLimits.SeaLevel / (float)ReliefLimits.StepsPerCell) - Below) * MapSpace.TileSize);
        var (left, top) = ((x - 0.5f) * MapSpace.TileSize, (y - 0.5f) * MapSpace.TileSize);
        var (right, bottom) = (left + MapSpace.TileSize, top + MapSpace.TileSize);
        Vector3 a = new(left, surface, top), b = new(right, surface, top), c = new(left, surface, bottom), d = new(right, surface, bottom);
        vertices.AddRange([a, b, d, a, d, c]);
    }

    private ArrayMesh ToMesh(List<Vector3> vertices)
    {
        var mesh = new ArrayMesh();
        if (vertices.Count == 0)
        {
            return mesh;
        }

        var normals = Enumerable.Repeat(Vector3.Up, vertices.Count).ToArray();
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _material);
        return mesh;
    }
}
