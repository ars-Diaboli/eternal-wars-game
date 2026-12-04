using System.Buffers;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Renders one level of an <see cref="AdventureMap"/>: the ground as meshes of <see cref="ChunkTiles"/> × <see cref="ChunkTiles"/> tiles (a
/// change of heights rebuilds only the chunks it reaches; the camera skips those out of view), shaped by the map's relief (ADR-182) as the smooth <see cref="ReliefSurface"/> shows it (ADR-209): every tile is
/// <see cref="Subdivisions"/> × <see cref="Subdivisions"/> squares of four triangles each, on the surface where <see cref="MapSpace.ToGround"/>
/// puts things, so neighbouring tiles always meet. The mesh is splat-shaded (ADR-183,
/// <see cref="TerrainSplat"/>): the terrains' textures from <c>res://shared/textures/terrain/</c> run into each other where biomes meet;
/// terrains without a texture use their flat <see cref="Palette"/> colour. Painting changes only the painted tiles' texels of the terrain map. The tile grid is an overlay of the same shader, shown when
/// <see cref="MapViewContext.ShowGrid"/> is on. Roads and rivers are textured strips along their tiles (<see cref="PathStrips"/>, ADR-428). While there is fog (a viewer),
/// the ground goes on <see cref="ApronTiles"/> tiles past the map's edge, its edge tiles' terrain and heights continued, for the fog to
/// swallow along a wandering shoreline (<c>fog_of_war.gdshader</c>): the land never ends in a straight cut. The water's surface lies over the
/// ground (<see cref="WaterView"/>, ADR-478); painting terrain changes the shown ground too (rock rises, gentle dry ground is evened out:
/// <see cref="ReliefSurface.ReachOfPaint"/>), so the chunks it reaches are rebuilt.
/// </summary>
public partial class AdventureMapView : Node3D
{
    /// <summary>The strips' whole widths in tiles, their soft edges included: a road's trodden part is about 0.55 of a tile, a river's water and banks about 0.9.</summary>
    private const float RoadWidth = 0.65f;
    private const float RiverWidth = 1f;
    private const float RoadLift = 0.035f;
    private const float RiverLift = 0.02f;

    /// <summary>
    /// The strips' order among transparent things: rivers under roads (a road over a river reads as a bridge), each kind's joints over its
    /// strips, all before the fog and the overlays (priority 0).
    /// </summary>
    private const int RiverPriority = -4;
    private const int RoadPriority = -2;
    private const string TextureFolder = "res://shared/textures/terrain/";

    /// <summary>How many tiles one texture repeat covers, whatever the mesh's squares (the shader reads world space; it hides the repeat, ADR-212, ADR-415).</summary>
    private const float TilesPerTextureRepeat = 8f;

    /// <summary>How far the ground goes on past the map's edge, in tiles: past the fog's farthest shoreline.</summary>
    public const int ApronTiles = 4;

    /// <summary>The side of a ground chunk, in tiles.</summary>
    public const int ChunkTiles = 32;

    /// <summary>How many squares of the ground mesh a tile's side is split into.</summary>
    public const int Subdivisions = 3;

    private readonly MeshInstance3D _apron = new() { Name = "Apron" };
    private readonly WaterView _water = new() { Name = "Water" };
    private MeshInstance3D[,] _chunks = new MeshInstance3D[0, 0];
    private AdventureMap? _map;
    private int _level;
    private byte[] _terrainBytes = [];
    private Image _terrainImage = null!;
    private ImageTexture _terrainTexture = null!;
    private ShaderMaterial _material = null!;
    private PathStrips? _roads;
    private PathStrips? _rivers;

    public void Bind(MapViewContext context, int level = 0)
    {
        var map = context.State.Map;
        var events = context.Events;
        _map = map;
        _level = level;
        MapSpace.ForgetGroundRange(map, level); // views made again for a resized or shifted map: its ground is another
        _terrainBytes = TerrainSplat.TerrainMap(map, level);
        _terrainImage = Image.CreateFromData(map.Width, map.Height, false, Image.Format.R8, _terrainBytes);
        _terrainTexture = ImageTexture.CreateFromImage(_terrainImage);
        var seaY = MapSpace.ToWorld(new MapPosition(0, 0, level)).Y + (ReliefLimits.SeaLevel * MapSpace.TileSize / ReliefLimits.StepsPerCell);
        _material = TerrainSplat.Material(_terrainTexture, map.Width, map.Height, TilesPerTextureRepeat * MapSpace.TileSize, seaY);
        _chunks = new MeshInstance3D[(map.Width + ChunkTiles - 1) / ChunkTiles, (map.Height + ChunkTiles - 1) / ChunkTiles];
        var all = new List<(int X, int Y)>();
        for (var cy = 0; cy < _chunks.GetLength(1); cy++)
        {
            for (var cx = 0; cx < _chunks.GetLength(0); cx++)
            {
                AddChild(_chunks[cx, cy] = new MeshInstance3D { Name = $"Ground{cx}_{cy}" });
                all.Add((cx, cy));
            }
        }

        RebuildChunks(all);

        AddChild(_apron);
        RebuildApron();
        AddChild(_water);
        _water.Bind(map, level);
        void ShowApron() => _apron.Visible = _water.ApronVisible = context.Viewer is not null; // no fog (the editor, the whole map in a replay): the map's own edge
        ShowApron();
        this.WhileInTree(() => context.ViewerChanged += ShowApron, () => context.ViewerChanged -= ShowApron);
        ShowGrid();
        void ShowGrid() => _material.SetShaderParameter("grid", context.ShowGrid ? 1f : 0f);
        this.WhileInTree(() => context.ShowGridChanged += ShowGrid, () => context.ShowGridChanged -= ShowGrid);

        var roads = new Node3D { Name = "Roads" };
        var rivers = new Node3D { Name = "Rivers" };
        AddChild(roads);
        AddChild(rivers);
        _roads = new PathStrips(roads, map, level, rivers: false, RoadWidth, RoadLift, RoadPriority);
        _rivers = new PathStrips(rivers, map, level, rivers: true, RiverWidth, RiverLift, RiverPriority);

        // The editor's layers (ADR-262): the ground, the roads and the rivers each hide.
        void ShowLayers()
        {
            foreach (var chunk in _chunks)
            {
                chunk.Visible = context.Shows(MapLayer.Terrain);
            }

            _water.Visible = context.Shows(MapLayer.Terrain);

            GetNode<Node3D>("Roads").Visible = context.Shows(MapLayer.Roads);
            GetNode<Node3D>("Rivers").Visible = context.Shows(MapLayer.Rivers);
        }

        ShowLayers();
        this.WhileInTree(() => context.HiddenChanged += ShowLayers, () => context.HiddenChanged -= ShowLayers);

        // Painting changes texels of the terrain map (the painted tiles' bytes; the texture is uploaded whole, Godot has no partial update),
        // the shown ground round the painted tiles (ADR-478) and the water.
        this.SubscribeWhileInTree<TerrainPainted>(events, e =>
        {
            var painted = new List<MapPosition>();
            foreach (var position in e.Positions)
            {
                if (position.Level == _level && map.Contains(position))
                {
                    _terrainBytes[(position.Y * map.Width) + position.X] = (byte)map.GetTerrain(position);
                    painted.Add(position);
                }
            }

            if (painted.Count > 0)
            {
                _terrainImage.SetData(map.Width, map.Height, false, Image.Format.R8, _terrainBytes);
                _terrainTexture.Update(_terrainImage);
                MapSpace.ForgetGroundRange(map, _level);
                Reshape(ReliefSurface.ReachOfPaint(painted));
                _water.Refresh();
            }
        });
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _level)
            {
                MapSpace.ForgetGroundRange(map, _level); // picking reads the level's height range again

                if (!e.Area.IsEmpty)
                {
                    Reshape(ReliefSurface.Reach(e.Area));
                    _water.Refresh();
                }
            }
        });
        this.SubscribeWhileInTree<RoadsPainted>(events, e => _roads!.Refresh(e.Positions));
        this.SubscribeWhileInTree<RiversPainted>(events, e => _rivers!.Refresh(e.Positions));
    }

    /// <summary>The map-sized texture of this level's terrains (one texel a tile), kept up to date as tiles are painted.</summary>
    public Texture2D TerrainTexture => _terrainTexture;

    /// <summary>
    /// Mixes another level's terrain colours faintly into this ground (ADR-287): <paramref name="other"/> is that level's
    /// <see cref="TerrainTexture"/>; null mixes nothing.
    /// </summary>
    public void Ghost(Texture2D? other)
    {
        _material.SetShaderParameter("ghost_map", other is null ? default : Variant.From(other));
        _material.SetShaderParameter("ghost", other is null ? 0f : GhostShare);
    }

    /// <summary>How much of the other level's colour a tile shows while ghosted, here and on the minimap.</summary>
    public const float GhostShare = 0.35f;

    /// <summary>
    /// The battlefield's ground (ADR-473): the same picture and maps as the adventure map's splat, when
    /// <c>textures/terrain/&lt;terrain&gt;.png</c> exists, else the flat palette colour. World-space triplanar UVs; one texture repeat covers
    /// <paramref name="worldUnitsPerRepeat"/>. The <c>_normal</c>, <c>_roughness</c>, <c>_ao</c> and <c>_emissive</c> maps beside the picture
    /// are read when they are there; the occlusion darkens the sun's light by <see cref="TerrainSplat.OcclusionLightAffect"/>, as on the map.
    /// </summary>
    public static StandardMaterial3D TerrainMaterial(TerrainType terrain, float worldUnitsPerRepeat)
    {
        var path = TexturePath(terrain);
        if (!ResourceLoader.Exists(path))
        {
            return new StandardMaterial3D { AlbedoColor = Palette.ForTerrain(terrain) };
        }

        var material = new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>(path),
            AlbedoColor = Tint(terrain),
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = Vector3.One / worldUnitsPerRepeat,
            Roughness = 0.95f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        if (MapOf(path, "normal") is { } normal)
        {
            material.NormalEnabled = true;
            material.NormalTexture = normal;
            material.NormalScale = TerrainSplat.NormalStrength;
        }

        if (MapOf(path, "roughness") is { } roughness)
        {
            material.RoughnessTexture = roughness;
            material.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Red;
            material.Roughness = 1f;
        }

        if (MapOf(path, "ao") is { } occlusion)
        {
            material.AOEnabled = true;
            material.AOTexture = occlusion;
            material.AOTextureChannel = BaseMaterial3D.TextureChannel.Red;
            material.AOLightAffect = TerrainSplat.OcclusionLightAffect;
        }

        if (MapOf(path, "emissive") is { } emission)
        {
            material.EmissionEnabled = true;
            material.EmissionTexture = emission;
            material.Emission = Colors.White;
            material.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply; // the map itself, not white added to it
            material.EmissionEnergyMultiplier = TerrainSplat.EmissionEnergy;
        }

        return material;

        static Texture2D? MapOf(string picture, string map) =>
            TerrainSplat.Suffixed(picture, map) is var file && ResourceLoader.Exists(file) ? GD.Load<Texture2D>(file) : null;
    }

    /// <summary>Where a terrain's texture is: its own, else a borrowed one (<see cref="BorrowedFrom"/>); the file may be missing.</summary>
    internal static string TexturePath(TerrainType terrain) => OwnPath(Borrows(terrain) ? BorrowedFrom(terrain) : terrain);

    private static string OwnPath(TerrainType terrain) => $"{TextureFolder}{FileName(terrain)}.png";

    /// <summary>A terrain whose own texture is missing borrows a related one and is told apart by <see cref="Tint"/>.</summary>
    private static bool Borrows(TerrainType terrain) => BorrowedFrom(terrain) != terrain && !ResourceLoader.Exists(OwnPath(terrain));

    private static TerrainType BorrowedFrom(TerrainType terrain) => terrain switch
    {
        TerrainType.ShallowWater => TerrainType.Water,
        TerrainType.RockyGround => TerrainType.Rough,
        TerrainType.CursedLands => TerrainType.Wasteland,
        TerrainType.Ice => TerrainType.Snow,
        TerrainType.Tundra => TerrainType.Highlands,
        TerrainType.StoneCircles => TerrainType.RockyGround,
        TerrainType.CoalMine => TerrainType.Subterranean,
        _ => terrain,
    };

    /// <summary>
    /// Colour multiplied into a borrowed texture, so the borrower reads as itself; a terrain's own texture is shown as painted (ADR-473: a
    /// tint on it shifted the owner's colours).
    /// </summary>
    internal static Color Tint(TerrainType terrain) => !Borrows(terrain) ? Colors.White : terrain switch
    {
        TerrainType.ShallowWater => new Color(0.55f, 0.75f, 0.95f),
        TerrainType.RockyGround => new Color(0.45f, 0.48f, 0.55f), // dark blue-grey granite (ADR-284)
        TerrainType.CursedLands => new Color(0.60f, 0.60f, 0.60f),
        TerrainType.Tundra => new Color(1.00f, 0.55f, 0.50f),
        TerrainType.CoalMine => new Color(0.45f, 0.45f, 0.45f),
        _ => Colors.White,
    };

    /// <summary>File name of a terrain's texture: snake_case of the enum name (ForestFloor → forest_floor).</summary>
    public static string FileName(TerrainType terrain) =>
        string.Concat(terrain.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? $"_{char.ToLowerInvariant(c)}" : $"{char.ToLowerInvariant(c)}"));

    /// <summary>
    /// The ground where the shown surface moved (<paramref name="changed"/>: <see cref="ReliefSurface.Reach"/> or
    /// <see cref="ReliefSurface.ReachOfPaint"/> of a change): a vertex's normal reads the surface just beside it, so the tiles with a corner
    /// within one of that area are rebuilt, chunk by chunk, and the roads and rivers on tiles touching it; the apron when it comes to the edge.
    /// </summary>
    private void Reshape(CornerArea changed)
    {
        var map = _map!;
        var reach = changed.Grow(1).Clip(map);

        // The tiles with a corner in the reach: x from Left - 1 to Right, y from Top - 1 to Bottom, within the map.
        var (left, top) = (Math.Max(reach.Left - 1, 0), Math.Max(reach.Top - 1, 0));
        var (right, bottom) = (Math.Min(reach.Right, map.Width - 1), Math.Min(reach.Bottom, map.Height - 1));
        var chunks = new List<(int X, int Y)>();
        for (var cy = top / ChunkTiles; cy <= bottom / ChunkTiles; cy++)
        {
            for (var cx = left / ChunkTiles; cx <= right / ChunkTiles; cx++)
            {
                chunks.Add((cx, cy));
            }
        }

        RebuildChunks(chunks);

        if (reach.Left <= 0 || reach.Top <= 0 || reach.Right >= map.Width || reach.Bottom >= map.Height)
        {
            RebuildApron();
        }

        // Roads and rivers lie on the ground of their tile, which its own corners set.
        var tiles = new List<MapPosition>();
        for (var y = Math.Max(changed.Top - 1, 0); y <= Math.Min(changed.Bottom, map.Height - 1); y++)
        {
            for (var x = Math.Max(changed.Left - 1, 0); x <= Math.Min(changed.Right, map.Width - 1); x++)
            {
                tiles.Add(new MapPosition(x, y, _level));
            }
        }

        _roads!.Refresh(tiles);
        _rivers!.Refresh(tiles);
    }

    /// <summary>
    /// Chunks of the ground (<see cref="Surface"/>): their surfaces worked out side by side on the thread pool, the meshes made on the main
    /// thread (ADR-278: a large map opens, and a reshape across chunks redraws, in a fraction of the time one after another takes).
    /// </summary>
    private void RebuildChunks(IReadOnlyList<(int X, int Y)> chunks)
    {
        var map = _map!;
        var surfaces = new GroundSurface[chunks.Count];
        Parallel.For(0, chunks.Count, i =>
        {
            var (x0, y0) = (chunks[i].X * ChunkTiles, chunks[i].Y * ChunkTiles);
            surfaces[i] = Surface([(x0, y0, Math.Min(ChunkTiles, map.Width - x0), Math.Min(ChunkTiles, map.Height - y0))]);
        });
        for (var i = 0; i < chunks.Count; i++)
        {
            Replace(_chunks[chunks[i].X, chunks[i].Y], ToMesh(surfaces[i]));
        }
    }

    /// <summary>
    /// Puts <paramref name="mesh"/> on <paramref name="node"/> and disposes the mesh it had (only that node held it): left to the garbage
    /// collector, every height or road stroke's old meshes would wait in video memory for a collection (as ADR-308 found for the town scene).
    /// </summary>
    internal static void Replace(MeshInstance3D node, Mesh mesh)
    {
        var old = node.Mesh;
        node.Mesh = mesh;
        old?.Dispose();
    }

    /// <summary>
    /// The ground past the map's edge: <see cref="ApronTiles"/> rings of tiles around it, as four strips (top and bottom the full width, the
    /// sides between them). The surface takes the nearest edge corners' heights there, and the shader the nearest edge tile's terrain.
    /// </summary>
    private void RebuildApron()
    {
        var (width, height) = (_map!.Width, _map.Height);
        Replace(_apron, ToMesh(Surface([
            (-ApronTiles, -ApronTiles, width + (2 * ApronTiles), ApronTiles), (-ApronTiles, height, width + (2 * ApronTiles), ApronTiles),
            (-ApronTiles, 0, ApronTiles, height), (width, 0, ApronTiles, height)])));
    }

    /// <summary>
    /// Ground over rectangles of tiles (left, top, width, height), on the smooth surface (<see cref="MapSpace.GroundY"/>,
    /// <see cref="ReliefSurface"/>): every tile is <see cref="Subdivisions"/> × <see cref="Subdivisions"/> squares, each four triangles from
    /// its corners to its centre, clockwise seen from above (Godot's front faces). A corner vertex is shared by the squares around it. Normals
    /// come from the surface's heights half a square either way, so light runs smoothly over the slopes and a vertex on a chunk's edge is
    /// worked out the same in both chunks: they meet without a seam.
    /// </summary>
    private GroundSurface Surface((int Left, int Top, int Width, int Height)[] rectangles)
    {
        const int steps = Subdivisions * 2; // samples per tile: the squares' corners and centres
        const float step = MapSpace.TileSize / steps;
        var count = 0;
        foreach (var r in rectangles)
        {
            count += r.Width * r.Height;
        }

        // The arrays come from a pool and go back once the mesh is made: a chunk's are too large for the young heap, and new ones for every
        // stroke kept the collector doing full collections while painting (ADR-278).
        var squares = count * Subdivisions * Subdivisions;
        var vertices = ArrayPool<Vector3>.Shared.Rent(squares + (count * (Subdivisions + 1) * (Subdivisions + 1))); // an overestimate of the shared corners
        var normals = ArrayPool<Vector3>.Shared.Rent(vertices.Length);
        var indices = ArrayPool<int>.Shared.Rent(squares * 12);
        var (used, next) = (0, 0);
        var floor = MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y;
        foreach (var (left, top, width, height) in rectangles)
        {
            // The surface on a grid of samples, one more on every side for the normals.
            var (columns, rows) = ((width * steps) + 3, (height * steps) + 3);
            var (firstX, firstZ) = (((left - 0.5f) * MapSpace.TileSize) - step, ((top - 0.5f) * MapSpace.TileSize) - step);
            var heights = ReliefSurface.Grid(_map!, _level, firstX / MapSpace.TileSize, firstZ / MapSpace.TileSize, step / MapSpace.TileSize, columns, rows);
            float Y(int i, int j) => floor + (heights[i, j] * MapSpace.TileSize);

            int Add(int i, int j)
            {
                vertices[used] = new Vector3(firstX + (i * step), Y(i, j), firstZ + (j * step));
                normals[used] = new Vector3(Y(i - 1, j) - Y(i + 1, j), 2 * step, Y(i, j - 1) - Y(i, j + 1)).Normalized();
                return used++;
            }

            // The squares' corners are the even samples, their centres the odd ones.
            var (across, down) = (width * Subdivisions, height * Subdivisions);
            var first = used;
            for (var y = 0; y <= down; y++)
            {
                for (var x = 0; x <= across; x++)
                {
                    Add((2 * x) + 1, (2 * y) + 1);
                }
            }

            int Corner(int x, int y) => first + (y * (across + 1)) + x;
            for (var y = 0; y < down; y++)
            {
                for (var x = 0; x < across; x++)
                {
                    // a top-left, b top-right, c bottom-left, d bottom-right; then the centre.
                    var (a, b, c, d) = (Corner(x, y), Corner(x + 1, y), Corner(x, y + 1), Corner(x + 1, y + 1));
                    var centre = Add((2 * x) + 2, (2 * y) + 2);
                    foreach (var index in (ReadOnlySpan<int>)[a, b, centre, b, d, centre, d, c, centre, c, a, centre])
                    {
                        indices[next++] = index;
                    }
                }
            }
        }

        return new GroundSurface(vertices, normals, used, indices, next);
    }

    /// <summary>A piece of the ground as a mesh with the terrain's material (on the main thread).</summary>
    private ArrayMesh ToMesh(GroundSurface surface)
    {
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(surface.Vertices.AsSpan(0, surface.VertexCount));
        arrays[(int)Mesh.ArrayType.Normal] = Variant.CreateFrom(surface.Normals.AsSpan(0, surface.VertexCount));
        arrays[(int)Mesh.ArrayType.Index] = Variant.CreateFrom(surface.Indices.AsSpan(0, surface.IndexCount));
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _material);
        ArrayPool<Vector3>.Shared.Return(surface.Vertices);
        ArrayPool<Vector3>.Shared.Return(surface.Normals);
        ArrayPool<int>.Shared.Return(surface.Indices);
        return mesh;
    }

    /// <summary>The vertices, normals and triangles of a piece of the ground, before it is a mesh: the first counts of pooled arrays.</summary>
    private sealed record GroundSurface(Vector3[] Vertices, Vector3[] Normals, int VertexCount, int[] Indices, int IndexCount);
}
