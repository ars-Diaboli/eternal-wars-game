using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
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

    private const int Chunk = AdventureMapView.ChunkTiles;
    private readonly Dictionary<(int X, int Y), MeshInstance3D> _chunks = [];
    private readonly MeshInstance3D _apron = new() { Name = "Apron" };
    private AdventureMap _map = null!;
    private int _level;
    private ShaderMaterial _material = null!;
    internal ShaderMaterial Surface => _material;
    private Image _bedImage = null!;
    private ImageTexture _bedTexture = null!;
    private byte[] _bedBytes = [];
    private int _bedDensity;
    private ImageTexture? _styles;
    private bool _stylesPending;

    /// <summary>Which tiles are deep or shallow water, as the surface was last built over them, and how many.</summary>
    private bool[] _water = [];
    private int _waterTiles;

    /// <summary>The side, in tiles, of the blocks the bed is worked out in at first.</summary>
    private const int BedBlock = 8;

    internal void ReleaseResources()
    {
        foreach (var chunk in _chunks.Values) AdventureMapView.Replace(chunk, null);
        _chunks.Clear();
        AdventureMapView.Replace(_apron, null);
        _material.Dispose();
        _bedTexture.Dispose();
        _bedImage.Dispose();
        _styles?.Dispose();
    }

    /// <summary>Builds the surface for <paramref name="level"/> of <paramref name="map"/>; <see cref="Refresh"/> after its terrain or heights change.</summary>
    public void Bind(MapViewContext context, int level)
    {
        var map = context.State.Map;
        _map = map;
        _level = level;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath), RenderPriority = Priority };
        CloudShadows.Bind(_material);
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
        AddChild(_apron);
        _apron.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Refresh();

        // A single painted channel can join two whole lakes. Coalesce changes from the same
        // editor stroke and refresh the small style texture independently of the relief mesh.
        var sceneryIds = new HashSet<MapObjectId>();
        void UpdateStyles()
        {
            if (_stylesPending && (!IsInstanceValid(this) || !IsInsideTree()))
            {
                return;
            }

            _stylesPending = false;
            sceneryIds.Clear();
            var scenery = context.State.ObjectsOf<Scenery>().Where(s => s.Position.Level == level).ToList();
            foreach (var piece in scenery)
            {
                sceneryIds.Add(piece.Id);
            }

            var bytes = WaterSurfaces.ForLevel(map, level, scenery);
            using var image = Image.CreateFromData(map.Width, map.Height, false, Image.Format.R8, bytes);
            if (_styles is null)
            {
                _styles = ImageTexture.CreateFromImage(image);
                _material.SetShaderParameter("surface_styles", _styles);
                _material.SetShaderParameter("map_size", new Vector2(map.Width, map.Height));
            }
            else
            {
                _styles.Update(image);
            }
        }

        void ScheduleStyles()
        {
            if (!_stylesPending)
            {
                _stylesPending = true;
                Callable.From(UpdateStyles).CallDeferred();
            }
        }

        UpdateStyles();
        this.SubscribeWhileInTree<TerrainPainted>(context.Events, e =>
        {
            // WaterSurfaces votes come only from the body and its one-tile shore.
            // Check the previous mask too so draining an isolated pool clears its style.
            if (!_stylesPending && e.Positions.Any(p => p.Level == level && map.Contains(p) &&
                (map.GetTerrain(p) is TerrainType.Water or TerrainType.ShallowWater ||
                 WaterWithin(p.X - 1, p.Y - 1, p.X + 1, p.Y + 1))))
            {
                ScheduleStyles();
            }
        });
        this.SubscribeWhileInTree<MapObjectPlaced>(context.Events, e =>
        {
            if (e.Position.Level == level && context.State.FindObject(e.Object) is Scenery)
            {
                ScheduleStyles();
            }
        });
        this.SubscribeWhileInTree<MapObjectMoved>(context.Events, e =>
        {
            if ((e.From.Level == level || e.To.Level == level) && context.State.FindObject(e.Object) is Scenery)
            {
                ScheduleStyles();
            }
        });
        this.SubscribeWhileInTree<MapObjectRemoved>(context.Events, e =>
        {
            if (sceneryIds.Contains(e.Object))
            {
                ScheduleStyles();
            }
        });
        this.SubscribeWhileInTree<MapObjectChanged>(context.Events, e =>
        {
            if (sceneryIds.Contains(e.Object))
            {
                ScheduleStyles();
            }
        });
    }

    /// <summary>Whether the surface past the map's edge shows (with the ground's apron, while there is fog).</summary>
    public bool ApronVisible
    {
        get => _apron.Visible;
        set => _apron.Visible = value;
    }

    /// <summary>Builds the surface and the bed's heights again, for the whole level.</summary>
    public void Refresh()
    {
        var (width, height) = (_map.Width, _map.Height);
        _water = new bool[width * height];
        _waterTiles = 0;
        var terrain = _map.Terrains(_level);
        for (var i = 0; i < _water.Length; i++)
        {
            if (terrain[i] is TerrainType.Water or TerrainType.ShallowWater)
            {
                _water[i] = true;
                _waterTiles++;
            }
        }

        WholeBed();
        BuildSurface(0, 0, width - 1, height - 1);
    }

    /// <summary>
    /// The shown ground moved over <paramref name="changed"/> (<see cref="ReliefSurface.Reach"/> or <see cref="ReliefSurface.ReachOfPaint"/>
    /// of an edit), its terrain too: the bed's heights there are worked out again, and the surface built again when the tiles it covers changed
    /// (ADR-533).
    /// </summary>
    public void Refresh(CornerArea changed)
    {
        var (width, height) = (_map.Width, _map.Height);
        if (_water.Length != width * height)
        {
            Refresh();
            return;
        }

        // The tiles touching the area: x from Left - 1 to Right, y from Top - 1 to Bottom.
        var (left, top) = (Math.Max(changed.Left - 1, 0), Math.Max(changed.Top - 1, 0));
        var (right, bottom) = (Math.Min(changed.Right, width - 1), Math.Min(changed.Bottom, height - 1));
        var covered = false;
        var terrain = _map.Terrains(_level);
        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                var i = (y * width) + x;
                var water = terrain[i] is TerrainType.Water or TerrainType.ShallowWater;
                if (water != _water[i])
                {
                    (_water[i], covered) = (water, true);
                    _waterTiles += water ? 1 : -1;
                }
            }
        }

        if (_bedDensity != (_waterTiles > 0 ? BedDensity : 1))
        {
            Refresh(); // the level's first water, or its last gone: the bed's texture changes its size
            return;
        }

        // The samples are read only under the surface (the water and a tile round it): with no water within three tiles, those over the area
        // stay as they are.
        if (_waterTiles > 0 && WaterWithin(left - 3, top - 3, right + 3, bottom + 3))
        {
            // The samples over those tiles and a tile round them (a sample on a tile's edge is read from both sides).
            var (columns, rows) = (_bedImage.GetWidth(), _bedImage.GetHeight());
            var (i0, j0) = (Math.Max((left - 1) * BedDensity, 0), Math.Max((top - 1) * BedDensity, 0));
            var (i1, j1) = (Math.Min((right + 2) * BedDensity, columns - 1), Math.Min((bottom + 2) * BedDensity, rows - 1));
            BedSamples(i0, j0, i1, j1);
            UploadBed();
        }

        if (covered)
        {
            BuildSurface(Math.Max(0, left - 1), Math.Max(0, top - 1),
                Math.Min(width - 1, right + 1), Math.Min(height - 1, bottom + 1));
        }
    }

    // Only chunks whose one-tile shore overlaps an edit need new geometry.
    private void BuildSurface(int left, int top, int right, int bottom)
    {
        var (width, height) = (_map.Width, _map.Height);
        var rectangles = new List<WaterRectangle>();
        for (var y = top / Chunk * Chunk; y <= bottom; y += Chunk)
        for (var x = left / Chunk * Chunk; x <= right; x += Chunk)
        {
            rectangles.Clear();
            if (_waterTiles > 0)
                WaterRectangle.Append(rectangles, _water, width, height, x, y, Math.Min(x + Chunk, width), Math.Min(y + Chunk, height));
            if (rectangles.Count == 0)
            {
                if (_chunks.Remove((x, y), out var empty))
                {
                    AdventureMapView.Replace(empty, null);
                    empty.QueueFree();
                }
                continue;
            }

            if (!_chunks.TryGetValue((x, y), out var chunk))
            {
                chunk = new MeshInstance3D { Name = $"Surface{x}_{y}", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _chunks.Add((x, y), chunk);
                AddChild(chunk);
            }
            AdventureMapView.Replace(chunk, ToMesh(rectangles));
        }

        if (left > 0 && top > 0 && right < width - 1 && bottom < height - 1) return;
        // The fog apron toggles independently. Top and bottom own the corners.
        const int apron = AdventureMapView.ApronTiles;
        rectangles.Clear();
        if (_waterTiles > 0)
        {
            WaterRectangle.Append(rectangles, _water, width, height, -apron, -apron, width + apron, 0);
            WaterRectangle.Append(rectangles, _water, width, height, -apron, height, width + apron, height + apron);
            WaterRectangle.Append(rectangles, _water, width, height, -apron, 0, 0, height);
            WaterRectangle.Append(rectangles, _water, width, height, width, 0, width + apron, height);
        }
        AdventureMapView.Replace(_apron, rectangles.Count == 0 ? null : ToMesh(rectangles));
    }

    /// <summary>
    /// The shown ground's height in cells (the shader's <c>bed_heights</c>), <see cref="BedDensity"/> texels a tile from the map's first corner to
    /// its last; a texel alone (no depth anywhere) while the level has no water. The shader reads it only under the surface (the water and the
    /// tiles round it), so only the blocks of samples near water are worked out; the others stay 0 until an edit's reach works them out.
    /// </summary>
    private void WholeBed()
    {
        _bedDensity = _waterTiles > 0 ? BedDensity : 1;
        var (columns, rows) = _waterTiles > 0 ? ((_map.Width * BedDensity) + 1, (_map.Height * BedDensity) + 1) : (1, 1);
        _bedBytes = new byte[columns * rows * 2];
        if (_waterTiles > 0)
        {
            // Blocks of BedBlock × BedBlock tiles with water within two tiles of them, side by side on the thread pool.
            var near = Near(2);
            var blocks = new List<(int X, int Y)>();
            for (var by = 0; by * BedBlock < _map.Height; by++)
            {
                for (var bx = 0; bx * BedBlock < _map.Width; bx++)
                {
                    if (AnyNear(near, bx * BedBlock, by * BedBlock))
                    {
                        blocks.Add((bx, by));
                    }
                }
            }

            var side = BedBlock * BedDensity;
            Parallel.For(0, blocks.Count, b =>
            {
                var (bx, by) = blocks[b];
                BedSamples(bx * side, by * side, Math.Min((bx + 1) * side, columns - 1), Math.Min((by + 1) * side, rows - 1));
            });
        }

        var image = Image.CreateFromData(columns, rows, false, Image.Format.Rh, _bedBytes);
        if (_bedTexture is not null && _bedImage.GetWidth() == columns && _bedImage.GetHeight() == rows)
        {
            _bedImage?.Dispose();
            _bedImage = image;
            _bedTexture.Update(image);
        }
        else
        {
            _bedImage?.Dispose();
            _bedImage = image;
            _bedTexture = ImageTexture.CreateFromImage(image);
            _material.SetShaderParameter("bed_heights", _bedTexture);
        }

        _material.SetShaderParameter("corner_count", new Vector2(columns, rows));
        _material.SetShaderParameter("bed_density", (float)_bedDensity);
    }

    /// <summary>The bed's samples from (<paramref name="i0"/>, <paramref name="j0"/>) to (<paramref name="i1"/>, <paramref name="j1"/>) worked out.</summary>
    private void BedSamples(int i0, int j0, int i1, int j1)
    {
        // The step is a power of two, so a sample's place is the same whatever block it is worked out in.
        var (columns, count, rowCount) = ((_map.Width * BedDensity) + 1, i1 - i0 + 1, j1 - j0 + 1);
        var heights = LandscapeSurface.Grid(_map, _level, -0.5f + (i0 / (float)BedDensity), -0.5f + (j0 / (float)BedDensity), 1f / BedDensity, count, rowCount);
        for (var j = 0; j < rowCount; j++)
        {
            for (var i = 0; i < count; i++)
            {
                BitConverter.TryWriteBytes(_bedBytes.AsSpan((((j0 + j) * columns) + i0 + i) * 2), (Half)heights[i, j]);
            }
        }
    }

    private void UploadBed()
    {
        _bedImage.SetData(_bedImage.GetWidth(), _bedImage.GetHeight(), false, Image.Format.Rh, _bedBytes);
        _bedTexture.Update(_bedImage);
    }

    /// <summary>Whether a tile from (<paramref name="left"/>, <paramref name="top"/>) to (<paramref name="right"/>, <paramref name="bottom"/>) on the map has water.</summary>
    private bool WaterWithin(int left, int top, int right, int bottom)
    {
        var width = _map.Width;
        for (var y = Math.Max(top, 0); y <= Math.Min(bottom, _map.Height - 1); y++)
        {
            if (_water.AsSpan((y * width) + Math.Max(left, 0), Math.Max(Math.Min(right, width - 1) - Math.Max(left, 0) + 1, 0)).Contains(true))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Each tile with water within <paramref name="reach"/> tiles of it (the map's edge tiles going on past it).</summary>
    private bool[] Near(int reach)
    {
        var (width, height) = (_map.Width, _map.Height);
        var across = new bool[_water.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                for (var dx = -reach; dx <= reach && !across[(y * width) + x]; dx++)
                {
                    across[(y * width) + x] = _water[(y * width) + Math.Clamp(x + dx, 0, width - 1)];
                }
            }
        }

        var near = new bool[_water.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                for (var dy = -reach; dy <= reach && !near[(y * width) + x]; dy++)
                {
                    near[(y * width) + x] = across[(Math.Clamp(y + dy, 0, height - 1) * width) + x];
                }
            }
        }

        return near;
    }

    /// <summary>Whether a tile of the block from (<paramref name="x0"/>, <paramref name="y0"/>), or of the row and the column past it, is near water.</summary>
    private bool AnyNear(bool[] near, int x0, int y0)
    {
        var (width, height) = (_map.Width, _map.Height);
        for (var y = y0; y <= Math.Min(y0 + BedBlock, height - 1); y++)
        {
            for (var x = x0; x <= Math.Min(x0 + BedBlock, width - 1); x++)
            {
                if (near[(y * width) + x])
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Water uses world coordinates for the bed, waves, foam and reflections.
    // A flat rectangle needs only two triangles, regardless of the tiles it spans.
    private ArrayMesh ToMesh(List<WaterRectangle> rectangles)
    {
        var level = MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y;
        var surface = level + (((ReliefLimits.SeaLevel / (float)ReliefLimits.StepsPerCell) - Below) * MapSpace.TileSize);
        var vertices = new Vector3[rectangles.Count * 6];
        var i = 0;
        foreach (var rect in rectangles)
        {
            var left = (rect.Left - 0.5f) * MapSpace.TileSize;
            var top = (rect.Top - 0.5f) * MapSpace.TileSize;
            var right = (rect.Right - 0.5f) * MapSpace.TileSize;
            var bottom = (rect.Bottom - 0.5f) * MapSpace.TileSize;
            vertices[i] = vertices[i + 3] = new(left, surface, top);
            vertices[i + 1] = new(right, surface, top);
            vertices[i + 2] = vertices[i + 4] = new(right, surface, bottom);
            vertices[i + 5] = new(left, surface, bottom);
            i += 6;
        }

        var mesh = new ArrayMesh();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, vertices.Length).ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _material);
        return mesh;
    }
}
