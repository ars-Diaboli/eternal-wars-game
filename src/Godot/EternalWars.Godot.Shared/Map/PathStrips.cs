using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The roads or the rivers of one level as textured strips (ADR-428). A road follows its smooth centre line (<see cref="PathCurves"/>,
/// ADR-482): the strip bends with it, its picture laid along the line's length so it runs on unbroken through the bends, and the kind's
/// joint (a round patch, <c>&lt;strip&gt;_joint.png</c>), when there is one, covers each end, fork and lone tile. A river, a tile wide, is
/// too wide for curves that turn inside a tile: from each tile's centre a piece of its strip runs out to every neighbour it links to
/// (<see cref="PathLinks"/>), its picture along a line fixed in the world for each of the four directions, so a straight stretch shows it
/// unbroken; at a bend, a fork, an end or a lone tile the pieces reach on past the centre and the joint covers the middle.
/// The pieces lie on the ground's surface. The meshes are built per square of the ground's chunks (<see cref="MapViewContext.GroundChunkTiles"/>),
/// and a change rebuilds only the squares it reaches. Without a kind's texture the strip is its flat <see cref="Palette"/> colour.
/// </summary>
internal sealed class PathStrips
{
    private const string Folder = "res://shared/textures/paths/";

    /// <summary>How many pieces a strip's half is split into along and across, to follow the ground.</summary>
    private const int Steps = 2;

    /// <summary>The pictures <see cref="Prefetch"/> asked for and no strip has taken yet.</summary>
    private static readonly HashSet<string> Requested = new(StringComparer.Ordinal);

    private readonly Dictionary<int, Look?> _looks = [];
    private readonly Dictionary<int, StandardMaterial3D> _flats = [];

    private readonly AdventureMap _map;
    private readonly int _level;
    private readonly bool _rivers;
    private readonly float _width;
    private readonly float _lift;
    private readonly int _priority;
    private readonly int _size;
    private readonly MeshInstance3D[,] _chunks;

    /// <summary>The roads' curves and nodes by drawing square, and what each square was last built from (all null for rivers).</summary>
    private Dictionary<(int, int), List<PathCurves.Piece>>? _curves;
    private Dictionary<(int, int), List<(int X, int Y)>>? _nodes;
    private readonly Dictionary<(int, int), int> _signatures = [];

    /// <summary>
    /// The strips under <paramref name="parent"/>: <paramref name="width"/> the strip's whole width in tiles, <paramref name="lift"/> its
    /// height over the ground, <paramref name="priority"/> its order among the transparent things (the joints draw one later),
    /// <paramref name="size"/> the side of a square, in tiles.
    /// </summary>
    public PathStrips(Node3D parent, AdventureMap map, int level, bool rivers, float width, float lift, int priority, int size)
    {
        (_map, _level, _rivers, _width, _lift, _priority, _size) = (map, level, rivers, width, lift, priority, size);
        _chunks = new MeshInstance3D[(map.Width + size - 1) / size, (map.Height + size - 1) / size];
        Lay();
        var all = new List<(int, int)>();
        for (var cy = 0; cy < _chunks.GetLength(1); cy++)
        {
            for (var cx = 0; cx < _chunks.GetLength(0); cx++)
            {
                parent.AddChild(_chunks[cx, cy] = new MeshInstance3D
                {
                    Name = $"Strips{cx}_{cy}",
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                all.Add((cx, cy));
            }
        }

        Build(all);
    }

    /// <summary>
    /// Rebuilds the squares holding <paramref name="positions"/> or a neighbour of one (whose links they change), and for roads every square
    /// whose curves changed (a road's new bend or length moves its curves and their pictures further along).
    /// </summary>
    public void Refresh(IEnumerable<MapPosition> positions)
    {
        var chunks = new HashSet<(int, int)>();
        if (_curves is not null)
        {
            Lay();
            for (var cy = 0; cy < _chunks.GetLength(1); cy++)
            {
                for (var cx = 0; cx < _chunks.GetLength(0); cx++)
                {
                    if (_signatures.GetValueOrDefault((cx, cy)) != Signature(cx, cy))
                    {
                        chunks.Add((cx, cy));
                    }
                }
            }
        }

        AddSquaresOf(positions, chunks);
        Build([.. chunks]);
    }

    /// <summary>
    /// The ground moved under <paramref name="positions"/> (their roads and rivers stay as they are): the squares holding them or a neighbour of
    /// one are laid on it again, the curves kept (ADR-533).
    /// </summary>
    public void Reground(IEnumerable<MapPosition> positions)
    {
        var chunks = new HashSet<(int, int)>();
        AddSquaresOf(positions, chunks);
        Build([.. chunks.Where(HasStrips)]);
    }

    /// <summary>Whether a square holds any piece of strip: one without has no mesh or an empty one, and keeps it while the paths stay.</summary>
    private bool HasStrips((int X, int Y) chunk) => _chunks[chunk.X, chunk.Y].Mesh is { } mesh && mesh.GetSurfaceCount() > 0;

    private void AddSquaresOf(IEnumerable<MapPosition> positions, HashSet<(int, int)> chunks)
    {
        var size = _size;
        foreach (var p in positions.Where(p => p.Level == _level))
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var (x, y) = (p.X + dx, p.Y + dy);
                    if (x >= 0 && y >= 0 && x < _map.Width && y < _map.Height)
                    {
                        chunks.Add((x / size, y / size));
                    }
                }
            }
        }
    }

    /// <summary>The roads' curves, sorted into their drawing squares by the tile each half belongs to.</summary>
    private void Lay()
    {
        if (_rivers)
        {
            return;
        }

        var size = _size;
        var layout = PathCurves.Roads(_map, _level);
        _curves = [];
        _nodes = [];
        foreach (var piece in layout.Pieces)
        {
            var key = (piece.X / size, piece.Y / size);
            (_curves.TryGetValue(key, out var list) ? list : _curves[key] = []).Add(piece);
        }

        foreach (var node in layout.Nodes)
        {
            var key = (node.X / size, node.Y / size);
            (_nodes.TryGetValue(key, out var list) ? list : _nodes[key] = []).Add(node);
        }
    }

    /// <summary>What a square's roads are built from: its curves' places and lengths, its nodes, and the kinds of their tiles.</summary>
    private int Signature(int cx, int cy)
    {
        var hash = new HashCode();
        foreach (var piece in _curves!.GetValueOrDefault((cx, cy)) ?? [])
        {
            hash.Add(piece.X);
            hash.Add(piece.Y);
            hash.Add(KindAt(new MapPosition(piece.X, piece.Y, _level)));
            hash.Add(piece.StartLength);
            hash.Add(piece.Points[0]);
            hash.Add(piece.Points[^1]);
        }

        foreach (var (x, y) in _nodes!.GetValueOrDefault((cx, cy)) ?? [])
        {
            hash.Add(x);
            hash.Add(y);
            hash.Add(KindAt(new MapPosition(x, y, _level)));
        }

        return hash.ToHashCode();
    }

    private int KindAt(MapPosition p) => _rivers ? (int)_map.GetRiver(p) : (int)_map.GetRoad(p);

    private string FileName(int kind) => FileName(_rivers, kind);

    private static string FileName(bool rivers, int kind) => rivers
        ? $"river_{((RiverType)kind).ToString().ToLowerInvariant()}"
        : $"road_{((RoadType)kind).ToString().ToLowerInvariant()}";

    /// <summary>
    /// Starts loading on worker threads the pictures of the roads and rivers on <paramref name="map"/> (ADR-533), so the strips find them read
    /// instead of reading them one after another.
    /// </summary>
    public static void Prefetch(AdventureMap map)
    {
        var kinds = new HashSet<(bool Rivers, int Kind)>();
        for (var level = 0; level < map.Levels; level++)
        {
            foreach (var position in map.Positions(level))
            {
                kinds.Add((false, (int)map.GetRoad(position)));
                kinds.Add((true, (int)map.GetRiver(position)));
            }
        }

        foreach (var (rivers, kind) in kinds.Where(k => k.Kind != 0))
        {
            foreach (var path in (string[])[$"{Folder}{FileName(rivers, kind)}.png", $"{Folder}{FileName(rivers, kind)}_joint.png"])
            {
                if (!Requested.Contains(path) && ResourceLoader.Exists(path) && ResourceLoader.LoadThreadedRequest(path) == Error.Ok)
                {
                    Requested.Add(path);
                }
            }
        }
    }

    /// <summary>A picture, taken from <see cref="Prefetch"/>'s loading when it asked for it.</summary>
    private static Texture2D Picture(string path) =>
        Requested.Remove(path) && ResourceLoader.LoadThreadedGet(path) is Texture2D read ? read : GD.Load<Texture2D>(path);

    private Color FlatColour(int kind) => _rivers ? Palette.ForRiver((RiverType)kind) : Palette.ForRoad((RoadType)kind);

    /// <summary>
    /// Builds the squares <paramref name="chunks"/>: the kinds' looks loaded first, on the main thread, then the squares' strips worked out
    /// side by side on the thread pool (they read the map and the ground only), and their meshes made on the main thread.
    /// </summary>
    private void Build(IReadOnlyList<(int X, int Y)> chunks)
    {
        var size = _size;
        LookOf(0);
        foreach (var (cx, cy) in chunks)
        {
            for (var y = cy * size; y < Math.Min((cy + 1) * size, _map.Height); y++)
            {
                for (var x = cx * size; x < Math.Min((cx + 1) * size, _map.Width); x++)
                {
                    LookOf(KindAt(new MapPosition(x, y, _level)));
                }
            }
        }

        var built = new SortedDictionary<(int Kind, bool Joint), Surface>[chunks.Count];
        Parallel.For(0, chunks.Count, i => built[i] = Surfaces(chunks[i].X, chunks[i].Y));
        for (var i = 0; i < chunks.Count; i++)
        {
            if (_curves is not null)
            {
                _signatures[chunks[i]] = Signature(chunks[i].X, chunks[i].Y);
            }

            Finish(chunks[i].X, chunks[i].Y, built[i]);
        }
    }

    /// <summary>A square's strips by kind (and joint), every look already loaded (<see cref="Build"/>).</summary>
    private SortedDictionary<(int Kind, bool Joint), Surface> Surfaces(int cx, int cy)
    {
        var size = _size;
        var surfaces = new SortedDictionary<(int Kind, bool Joint), Surface>();
        if (_curves is not null)
        {
            BuildRoads(cx, cy, surfaces);
            return surfaces;
        }

        for (var y = cy * size; y < Math.Min((cy + 1) * size, _map.Height); y++)
        {
            for (var x = cx * size; x < Math.Min((cx + 1) * size, _map.Width); x++)
            {
                var position = new MapPosition(x, y, _level);
                var kind = KindAt(position);
                if (kind == 0)
                {
                    continue;
                }

                var look = LookOf(kind);
                var links = _rivers ? PathLinks.Rivers(_map, position) : PathLinks.Roads(_map, position);
                var straight = PathLinks.IsStraight(links);
                var strip = Get(surfaces, (kind, false));
                var normal = MapSpace.GroundNormal(_map, position);
                if (links == 0)
                {
                    Piece(strip, look, x, y, 0, -_width / 2, _width / 2, normal); // a lone tile: a short stretch north–south
                }

                for (var i = 0; i < 8; i++)
                {
                    if ((links & (1 << i)) != 0)
                    {
                        var (dx, dy) = PathLinks.Directions[i];
                        var reach = dx != 0 && dy != 0 ? MathF.Sqrt(0.5f) : 0.5f; // to the tile's edge, or to its corner
                        Piece(strip, look, x, y, i, straight ? 0 : -_width / 2, reach, normal);
                    }
                }

                if (!straight && look?.Joint is not null)
                {
                    Joint(Get(surfaces, (kind, true)), x, y, normal);
                }
            }
        }

        return surfaces;
    }

    /// <summary>A square's roads: each half curve as a strip along it, and the joint over each node.</summary>
    private void BuildRoads(int cx, int cy, SortedDictionary<(int Kind, bool Joint), Surface> surfaces)
    {
        foreach (var piece in _curves!.GetValueOrDefault((cx, cy)) ?? [])
        {
            var position = new MapPosition(piece.X, piece.Y, _level);
            var kind = KindAt(position);
            Ribbon(Get(surfaces, (kind, false)), LookOf(kind), piece, MapSpace.GroundNormal(_map, position));
        }

        foreach (var (x, y) in _nodes!.GetValueOrDefault((cx, cy)) ?? [])
        {
            var position = new MapPosition(x, y, _level);
            var kind = KindAt(position);
            var look = LookOf(kind);
            var normal = MapSpace.GroundNormal(_map, position);
            if (look?.Joint is not null)
            {
                Joint(Get(surfaces, (kind, true)), x, y, normal);
            }
            else if (PathLinks.Roads(_map, position) == 0)
            {
                Piece(Get(surfaces, (kind, false)), look, x, y, 0, -_width / 2, _width / 2, normal); // a lone tile: a short stretch north–south
            }
        }
    }

    /// <summary>
    /// A strip along <paramref name="piece"/>'s curve, as wide as the road and square to the curve at every sample; its picture runs along the
    /// chain's length, so it goes on unbroken into the next piece.
    /// </summary>
    private void Ribbon(Surface surface, Look? look, PathCurves.Piece piece, Vector3 normal)
    {
        var repeat = look?.Repeat ?? _width * 2;
        var first = surface.Vertices.Count;
        var length = piece.StartLength;
        for (var j = 0; j < piece.Points.Count; j++)
        {
            var point = new Vector2(piece.Points[j].X, piece.Points[j].Y);
            if (j > 0)
            {
                length += point.DistanceTo(new Vector2(piece.Points[j - 1].X, piece.Points[j - 1].Y));
            }

            var across = new Vector2(-piece.Tangents[j].Y, piece.Tangents[j].X);
            for (var k = 0; k <= Steps; k++)
            {
                var at = (point + (across * _width * (((float)k / Steps) - 0.5f))) * MapSpace.TileSize;
                surface.Vertices.Add(new Vector3(at.X, MapSpace.GroundY(_map, _level, at.X, at.Y) + _lift, at.Y));
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2((float)k / Steps, length / repeat));
            }
        }

        Grid(surface, first, flip: true, rows: piece.Points.Count - 1);
    }

    private void Finish(int cx, int cy, SortedDictionary<(int Kind, bool Joint), Surface> surfaces)
    {
        if (_chunks[cx, cy].Mesh is null && surfaces.Values.All(s => s.Indices.Count == 0))
        {
            return; // a square that never held a strip keeps no mesh (ADR-533)
        }

        var mesh = new ArrayMesh();
        foreach (var ((kind, joint), surface) in surfaces)
        {
            if (surface.Indices.Count == 0)
            {
                continue;
            }

            var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = surface.Vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = surface.Normals.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = surface.Uvs.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = surface.Indices.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            var look = LookOf(kind);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, joint ? look!.Joint! : look?.Strip ?? Flat(kind));
        }

        AdventureMapView.Replace(_chunks[cx, cy], mesh);
    }

    private static Surface Get(SortedDictionary<(int, bool), Surface> surfaces, (int, bool) key)
    {
        if (!surfaces.TryGetValue(key, out var surface))
        {
            surfaces[key] = surface = new Surface();
        }

        return surface;
    }

    /// <summary>
    /// One piece of strip from tile (<paramref name="x"/>, <paramref name="y"/>) in direction <paramref name="direction"/>, from
    /// <paramref name="from"/> to <paramref name="to"/> tiles along it. Its picture runs along the direction's world line (north–south for
    /// north and south, and so on), across from the tile's centre line.
    /// </summary>
    private void Piece(Surface surface, Look? look, int x, int y, int direction, float from, float to, Vector3 normal)
    {
        var (dx, dy) = PathLinks.Directions[direction];
        var along = new Vector2(dx, dy).Normalized();
        var axis = (direction % 4) switch
        {
            0 => new Vector2(0, 1),
            1 => new Vector2(1, -1).Normalized(),
            2 => new Vector2(1, 0),
            _ => new Vector2(1, 1).Normalized(),
        };
        var side = new Vector2(-axis.Y, axis.X);
        var repeat = look?.Repeat ?? _width * 2;
        var centre = new Vector2(x, y) * MapSpace.TileSize;
        var first = surface.Vertices.Count;
        for (var j = 0; j <= Steps; j++)
        {
            var t = from + ((to - from) * j / Steps);
            for (var k = 0; k <= Steps; k++)
            {
                var s = _width * ((float)k / Steps - 0.5f);
                var at = centre + (((along * t) + (new Vector2(-along.Y, along.X) * s)) * MapSpace.TileSize);
                surface.Vertices.Add(new Vector3(at.X, MapSpace.GroundY(_map, _level, at.X, at.Y) + _lift, at.Y));
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2(0.5f + ((at - centre).Dot(side) / (_width * MapSpace.TileSize)), at.Dot(axis) / (repeat * MapSpace.TileSize)));
            }
        }

        Grid(surface, first, flip: true); // across runs to the left of along: the other turn from the joint's
    }

    /// <summary>The kind's joint over the tile's centre: a square as wide as the strip, a little above it.</summary>
    private void Joint(Surface surface, int x, int y, Vector3 normal)
    {
        var first = surface.Vertices.Count;
        for (var j = 0; j <= Steps; j++)
        {
            for (var k = 0; k <= Steps; k++)
            {
                var (u, v) = ((float)k / Steps, (float)j / Steps);
                var (wx, wz) = ((x + ((u - 0.5f) * _width)) * MapSpace.TileSize, (y + ((v - 0.5f) * _width)) * MapSpace.TileSize);
                surface.Vertices.Add(new Vector3(wx, MapSpace.GroundY(_map, _level, wx, wz) + _lift + 0.004f, wz));
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2(u, v));
            }
        }

        Grid(surface, first, flip: false);
    }

    /// <summary>
    /// The triangles of a (<see cref="Steps"/> + 1)² grid of vertices starting at <paramref name="first"/>, clockwise seen from above (Godot's
    /// front faces, lit from above); <paramref name="flip"/> when the grid's rows turn the other way.
    /// </summary>
    private static void Grid(Surface surface, int first, bool flip, int rows = Steps)
    {
        for (var j = 0; j < rows; j++)
        {
            for (var k = 0; k < Steps; k++)
            {
                var a = first + (j * (Steps + 1)) + k;
                var (b, c, d) = (a + 1, a + Steps + 1, a + Steps + 2);
                surface.Indices.AddRange(flip ? [a, c, b, b, c, d] : [a, b, c, b, d, c]);
            }
        }
    }

    /// <summary>The kind's strip and joint materials, or null while its strip has no texture.</summary>
    private Look? LookOf(int kind)
    {
        if (_looks.TryGetValue(kind, out var look))
        {
            return look;
        }

        var name = FileName(kind);
        var path = $"{Folder}{name}.png";
        if (!ResourceLoader.Exists(path))
        {
            return _looks[kind] = null;
        }

        var texture = Picture(path);
        var jointPath = $"{Folder}{name}_joint.png";
        var glow = _rivers && kind == (int)RiverType.Lava;
        return _looks[kind] = new Look(
            Material(texture, glow, _priority),
            ResourceLoader.Exists(jointPath) ? Material(Picture(jointPath), glow, _priority + 1) : null,
            _width * texture.GetHeight() / texture.GetWidth());
    }

    private static StandardMaterial3D Material(Texture2D texture, bool glow, int priority)
    {
        var material = new StandardMaterial3D
        {
            AlbedoTexture = texture,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = 0.9f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            RenderPriority = priority,
        };
        if (glow)
        {
            material.EmissionEnabled = true;
            material.EmissionTexture = texture;
            material.Emission = Colors.White;
            material.EmissionEnergyMultiplier = 0.3f;
        }

        return material;
    }

    private StandardMaterial3D Flat(int kind)
    {
        if (!_flats.TryGetValue(kind, out var flat))
        {
            _flats[kind] = flat = new StandardMaterial3D { AlbedoColor = FlatColour(kind), CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 0.9f };
        }

        return flat;
    }

    /// <summary>A kind's materials, and how many tiles one repeat of its strip's picture runs along.</summary>
    private sealed record Look(StandardMaterial3D Strip, StandardMaterial3D? Joint, float Repeat);

    private sealed class Surface
    {
        public List<Vector3> Vertices { get; } = [];
        public List<Vector3> Normals { get; } = [];
        public List<Vector2> Uvs { get; } = [];
        public List<int> Indices { get; } = [];
    }
}
