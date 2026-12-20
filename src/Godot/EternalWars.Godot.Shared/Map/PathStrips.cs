using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The roads and rivers of one level (ADR-428, ADR-572). Roads use world-space materials on the
/// smooth centre line (ADR-482). Their joints and ribbons use the same bend and stone pattern.
/// Rivers use the same spline ribbons with a broader meander and flowing materials (ADR-598).
/// The pieces lie on the ground's surface. The meshes are built per square of the ground's chunks (<see cref="MapViewContext.GroundChunkTiles"/>),
/// and a change rebuilds only the squares it reaches. Without a kind's texture the strip is its flat <see cref="Palette"/> colour.
/// </summary>
internal sealed partial class PathStrips
{
    private const string Folder = "res://shared/textures/paths/";

    /// <summary>How many pieces a strip's half is split into along and across, to follow the ground.</summary>
    private const int Steps = 2;

    private readonly Dictionary<int, Look?> _looks = [];
    private readonly Dictionary<int, StandardMaterial3D> _flats = [];

    private readonly RoadBed _roadBed;
    private readonly SiteTracks? _tracks;
    private readonly HashSet<MapPosition> _homes = [];
    private readonly HashSet<(int, int)> _changedRoads = [];

    public void MarkHome(MapPosition tile, bool inhabited)
    {
        if (tile.Level != _level || !(inhabited ? _homes.Add(tile) : _homes.Remove(tile))) return;

        // A new candidate can displace an existing span across a chunk boundary.
        const int reach = BridgeSites.RefreshRadius;
        for (var y = Math.Max(0, tile.Y - reach) / _size; y <= Math.Min(_map.Height - 1, tile.Y + reach) / _size; y++)
        for (var x = Math.Max(0, tile.X - reach) / _size; x <= Math.Min(_map.Width - 1, tile.X + reach) / _size; x++)
        {
            if (_curves.ContainsKey((x, y))) _changedRoads.Add((x, y));
        }
    }

    public void RefreshHomes()
    {
        if (_changedRoads.Count == 0) return;
        Build([.. _changedRoads]);
        _changedRoads.Clear();
    }
    private readonly RiverBed _bed;
    private readonly StandardMaterial3D _scenery;
    private readonly AdventureMap _map;
    private readonly int _level;
    private readonly bool _rivers;
    private readonly float _width;
    private readonly float _lift;
    private readonly int _priority;
    private readonly int _size;
    private readonly MeshInstance3D[,] _chunks;

    /// <summary>Curves and nodes by drawing square, and what each square was last built from.</summary>
    private Dictionary<(int, int), List<PathCurves.Piece>> _curves = [];
    private Dictionary<(int, int), List<(int X, int Y)>> _nodes = [];
    private readonly Dictionary<(int, int), int> _signatures = [];

    /// <summary>
    /// The strips under <paramref name="parent"/>: <paramref name="width"/> the strip's whole width in tiles, <paramref name="lift"/> its
    /// height over the ground, <paramref name="priority"/> its order among the transparent things (the joints draw one later),
    /// <paramref name="size"/> the side of a square, in tiles.
    /// </summary>
    public PathStrips(Node3D parent, AdventureMap map, int level, bool rivers, float width, float lift, int priority, int size, RiverBed bed, RoadBed roadBed,
        SiteTracks? tracks = null, CornerArea? first = null)
    {
        (_map, _level, _rivers, _width, _lift, _priority, _size) = (map, level, rivers, width, lift, priority, size);
        _bed = bed;
        _roadBed = roadBed;
        _tracks = tracks;
        _scenery = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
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
                if (first is null || first.Value.Overlaps(new CornerArea(cx * size, cy * size, (cx + 1) * size, (cy + 1) * size)))
                {
                    all.Add((cx, cy));
                }
            }
        }

        Build(all);
    }

    public void ReleaseMeshes()
    {
        foreach (var chunk in _chunks)
        {
            AdventureMapView.Replace(chunk, null);
        }
    }

    // Edits can reach a deferred terrain chunk before its regular build step.
    public void BuildMissing(IReadOnlyList<(int X, int Y)> chunks)
    {
        if (_signatures.Count < _chunks.Length)
        {
            Build([.. chunks.Where(c => !_signatures.ContainsKey(c))]);
        }
    }

    /// <summary>
    /// Rebuilds the squares holding <paramref name="positions"/> or a neighbour of one (whose links they change), and every square
    /// whose curves changed (a road's new bend or length moves its curves and their pictures further along).
    /// </summary>
    public void Refresh(IEnumerable<MapPosition> positions)
    {
        var chunks = new HashSet<(int, int)>();
        AddSquaresOf(positions, chunks);
        RefreshChunks(chunks);
    }

    public void RefreshChunks(HashSet<(int, int)> chunks)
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

        Build([.. chunks]);
    }

    /// <summary>
    /// Only relay strips near the changed ground. Allow two extra tiles beyond the normal
    /// samples for banks, bridge ends and joint decorations. A changed course uses RefreshChunks.
    /// </summary>
    public void PrepareReground(IReadOnlyList<(int X, int Y)> chunks, CornerArea reach, List<StripChunk> work)
    {
        var area = reach.Grow(2);
        bool Nearby(int x, int y) => area.Touches(new MapPosition(x, y, _level));
        bool Affected((int X, int Y) chunk) => HasStrips(chunk) &&
            ((_nodes.TryGetValue(chunk, out var nodes) && nodes.Exists(n => Nearby(n.X, n.Y))) ||
             (_curves.TryGetValue(chunk, out var curves) && curves.Exists(p => Nearby(p.X, p.Y))));
        Prepare(chunks.Where(Affected), work);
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

    /// <summary>The curves, sorted into their drawing squares by the tile each half belongs to.</summary>
    private void Lay()
    {
        var size = _size;
        var layout = _rivers ? _bed.Layout : _roadBed.Layout;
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

    /// <summary>What a square's strips are built from: its curves' places and lengths, its nodes, and the kinds of their tiles.</summary>
    private int Signature(int cx, int cy)
    {
        var hash = new HashCode();
        foreach (var piece in _curves.GetValueOrDefault((cx, cy)) ?? [])
        {
            hash.Add(piece.X);
            hash.Add(piece.Y);
            hash.Add(KindAt(new MapPosition(piece.X, piece.Y, _level)));
            hash.Add(piece.StartLength);
            hash.Add(piece.Points[0]);
            hash.Add(piece.Points[^1]);
            hash.Add(_rivers && _bed.Flow.Reversed(piece));
        }

        foreach (var (x, y) in _nodes.GetValueOrDefault((cx, cy)) ?? [])
        {
            hash.Add(x);
            hash.Add(y);
            hash.Add(KindAt(new MapPosition(x, y, _level)));
        }

        return hash.ToHashCode();
    }

    private int KindAt(MapPosition p) => _rivers ? (int)_map.GetRiver(p) : (int)_map.GetRoad(p);

    private Color FlatColour(int kind) => _rivers ? Palette.ForRiver((RiverType)kind) : Palette.ForRoad((RoadType)kind);

    /// <summary>
    /// Builds the squares <paramref name="chunks"/>: the kinds' looks loaded first, on the main thread, then the squares' strips worked out
    /// side by side on the thread pool (they read the map and the ground only), and their meshes made on the main thread.
    /// </summary>
    private void Build(IReadOnlyList<(int X, int Y)> chunks)
    {
        if (chunks.Count == 0) return;
        var work = new List<StripChunk>(chunks.Count);
        Prepare(chunks, work);
        Parallel.ForEach(work, chunk => chunk.Compute());
        foreach (var chunk in work) chunk.Apply();
    }

    private void Prepare(IEnumerable<(int X, int Y)> chunks, List<StripChunk> work)
    {
        LookOf(0);
        foreach (var chunk in chunks)
        {
            foreach (var (x, y) in _nodes.GetValueOrDefault(chunk) ?? [])
            {
                LookOf(KindAt(new MapPosition(x, y, _level)));
            }
            foreach (var piece in _curves.GetValueOrDefault(chunk) ?? [])
            {
                LookOf(KindAt(new MapPosition(piece.X, piece.Y, _level)));
            }

            work.Add(new StripChunk(this, chunk.X, chunk.Y));
        }
    }

    // Workers read a stable layout and write private buffers. Only the main thread touches meshes.
    internal sealed class StripChunk(PathStrips owner, int x, int y)
    {
        private SortedDictionary<(int Kind, bool Joint), Surface> _surfaces = null!;
        private PathScenery? _scenery;

        public void Compute()
        {
            _surfaces = owner.Surfaces(x, y);
            if (owner._curves.ContainsKey((x, y)) || owner._nodes.ContainsKey((x, y)))
            {
                _scenery = owner.Scenery(x, y);
            }
        }

        public void Apply()
        {
            owner._signatures[(x, y)] = owner.Signature(x, y);
            owner.Finish(x, y, _surfaces, _scenery);
        }
    }

    /// <summary>A square's strips by kind (and joint), every look already loaded (<see cref="Build"/>).</summary>
    private SortedDictionary<(int Kind, bool Joint), Surface> Surfaces(int cx, int cy)
    {
        var surfaces = new SortedDictionary<(int Kind, bool Joint), Surface>();
        foreach (var piece in _curves.GetValueOrDefault((cx, cy)) ?? [])
        {
            var position = new MapPosition(piece.X, piece.Y, _level);
            var kind = KindAt(position);
            Ribbon(Get(surfaces, (kind, false)), LookOf(kind), piece, MapSpace.GroundNormal(_map, position));
        }

        foreach (var (x, y) in _nodes.GetValueOrDefault((cx, cy)) ?? [])
        {
            var position = new MapPosition(x, y, _level);
            var kind = KindAt(position);
            var look = LookOf(kind);
            var normal = MapSpace.GroundNormal(_map, position);
            if (look?.Joint is not null)
            {
                Joint(Get(surfaces, (kind, true)), x, y, normal);
            }
            else if ((_rivers ? PathLinks.Rivers(_map, position) : PathLinks.Roads(_map, position)) == 0)
            {
                Piece(Get(surfaces, (kind, false)), look, x, y, 0, -_width / 2, _width / 2, normal); // a lone tile: a short stretch north–south
            }
        }

        if (_rivers)
        {
            Cascades(cx, cy, surfaces);
        }

        return surfaces;
    }

    /// <summary>
    /// A strip along <paramref name="piece"/>'s curve, as wide as the road and square to the curve at every sample; its picture runs along the
    /// chain's length, so it goes on unbroken into the next piece.
    /// </summary>
    private void Ribbon(Surface surface, Look? look, PathCurves.Piece piece, Vector3 normal)
    {
        var repeat = look?.Repeat ?? _width * 2;
        const int columns = 8;
        var first = surface.Vertices.Count;
        var length = piece.StartLength;
        var road = _rivers ? RoadType.None : _map.GetRoad(new MapPosition(piece.X, piece.Y, _level));
        var reverse = _rivers && _bed.Flow.Reversed(piece);
        var descent = _rivers ? _bed.Reach(piece).Descent(_map) * (reverse ? -1 : 1) : 0f;
        var rapids = descent > 0 ? _bed.Reach(piece).Whitewater(descent) : 0f;
        for (var j = 0; j < piece.Points.Count; j++)
        {
            var point = new Vector2(piece.Points[j].X, piece.Points[j].Y);
            if (j > 0)
            {
                length += point.DistanceTo(new Vector2(piece.Points[j - 1].X, piece.Points[j - 1].Y));
            }

            var profile = _rivers ? RoadType.None : _roadBed.Profile(piece, j, road);
            var across = new Vector2(-piece.Tangents[j].Y, piece.Tangents[j].X);
            for (var k = 0; k <= columns; k++)
            {
                var offset = point + (across * _width * (((float)k / columns) - 0.5f));
                var at = (_rivers ? offset : RoadBed.Bend(offset)) * MapSpace.TileSize;
                Vertex(surface, at, road: profile, radius: Math.Abs(((float)k / columns) - 0.5f) * _width, rapids: rapids, flow: reverse ? 0 : 1);
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2((float)k / columns, length / repeat));
            }
        }

        Grid(surface, first, flip: true, rows: piece.Points.Count - 1, columns: columns);
    }

    private void Vertex(Surface surface, Vector2 at, float spring = 0, RoadType road = RoadType.None, float radius = 0, int links = 0,
        float rapids = 0, float flow = 1)
    {
        var tile = at / MapSpace.TileSize;
        var y = MapSpace.GroundY(_map, _level, at.X, at.Y) + _lift;
        if (_rivers)
        {
            var distance = _bed.Distance(tile);
            var foam = _bed.Foam(tile, _roadBed, out var wake);
            var ford = _roadBed.Coverage(tile);
            surface.Profile.Add(new Vector2(distance, Math.Max(spring, foam * (1 - ford))));
            surface.Regions.Add(new Color(ford, wake * (1 - ford), rapids * (1 - ford), flow));
            y -= 0.088f * (1 - Mathf.SmoothStep(0.245f, 0.48f, distance)) * MapSpace.TileSize;
        }
        else
        {
            var (region, bank) = RoadBed.Region(_map, _level, tile, _bed.Visible);
            var relief = RoadBed.Surface(road, tile, radius, region.A, out var mud);
            var river = _bed.Cut(tile);
            var height = (0.017f + relief) * (1 - Mathf.SmoothStep(0, 0.11f, river));
            y += (height - Math.Max(river, _roadBed.Cut(tile))) * MapSpace.TileSize;
            surface.Profile.Add(new Vector2(links, Math.Max(mud, bank)));
            surface.Regions.Add(region);
        }

        surface.Vertices.Add(new Vector3(at.X, y, at.Y));
    }

    private void Finish(int cx, int cy, SortedDictionary<(int Kind, bool Joint), Surface> surfaces, PathScenery? scenery)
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

            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = surface.Vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = surface.Normals.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = surface.Uvs.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV2] = surface.Profile.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = surface.Regions.ToArray();

            arrays[(int)Mesh.ArrayType.Index] = surface.Indices.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            var look = LookOf(kind);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, joint ? look!.Joint! : look?.Strip ?? Flat(kind));
        }

        scenery?.Append(mesh, _scenery);
        AdventureMapView.Replace(_chunks[cx, cy], mesh);
    }

    private PathScenery Scenery(int cx, int cy)
    {
        var scenery = new PathScenery(_map, _level, _bed, _roadBed, _homes);
        foreach (var piece in _curves.GetValueOrDefault((cx, cy)) ?? [])
        {
            if (_rivers)
            {
                scenery.Bank(piece);
            }
            else
            {
                scenery.Shoulder(piece);
            }
        }

        if (_rivers)
        {
            foreach (var (x, y) in _nodes.GetValueOrDefault((cx, cy)) ?? [])
            {
                scenery.Basin(x, y);
            }
        }

        return scenery;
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
                Vertex(surface, at);
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2(0.5f + ((at - centre).Dot(side) / (_width * MapSpace.TileSize)), at.Dot(axis) / (repeat * MapSpace.TileSize)));
            }
        }

        Grid(surface, first, flip: true); // across runs to the left of along: the other turn from the joint's
    }

    /// <summary>The kind's joint over the tile's centre: a square as wide as the strip, a little above it.</summary>
    private void Joint(Surface surface, int x, int y, Vector3 normal)
    {
        var tile = new MapPosition(x, y, _level);
        var links = _rivers ? 0 : PathLinks.Roads(_map, tile);
        var source = _rivers && _bed.Spring(_map, tile);
        var heading = _rivers ? _bed.Flow.Heading(tile) : default;
        var angle = heading == default ? .75f : .5f + MathF.Atan2(heading.Y, heading.X) / MathF.Tau;
        var width = RoadBed.Junction(links) ? _width * 1.56f : _width;
        const int columns = 10;
        var first = surface.Vertices.Count;
        for (var j = 0; j <= columns; j++)
        {
            for (var k = 0; k <= columns; k++)
            {
                var (u, v) = ((float)k / columns, (float)j / columns);
                var at = new Vector2(x + ((u - 0.5f) * width), y + ((v - 0.5f) * width));
                var world = (_rivers ? at : RoadBed.Bend(at)) * MapSpace.TileSize;
                Vertex(surface, world, source ? 1f - Mathf.SmoothStep(0.06f, 0.31f, at.DistanceTo(new Vector2(x, y))) : 0,
                    (RoadType)KindAt(tile), at.DistanceTo(new Vector2(x, y)), links, flow: angle);
                surface.Normals.Add(normal);
                surface.Uvs.Add(new Vector2(u, v));
            }
        }

        Grid(surface, first, flip: false, rows: columns, columns: columns);
    }

    /// <summary>
    /// The triangles of a (<see cref="Steps"/> + 1)² grid of vertices starting at <paramref name="first"/>, clockwise seen from above (Godot's
    /// front faces, lit from above); <paramref name="flip"/> when the grid's rows turn the other way.
    /// </summary>
    private static void Grid(Surface surface, int first, bool flip, int rows = Steps, int columns = Steps)
    {
        for (var j = 0; j < rows; j++)
        {
            for (var k = 0; k < columns; k++)
            {
                var a = first + (j * (columns + 1)) + k;
                var (b, c, d) = (a + 1, a + columns + 1, a + columns + 2);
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

        if (kind == 0)
        {
            return _looks[kind] = null;
        }

        if (!_rivers)
        {
            var shader = GD.Load<Shader>("res://shared/shaders/road.gdshader");
            return _looks[kind] = new Look(Road(shader, kind, false), Road(shader, kind, true), _width * 2);
        }

        var name = $"river_{((RiverType)kind).ToString().ToLowerInvariant()}";
        var path = $"{Folder}{name}.png";
        if (!ResourceLoader.Exists(path))
        {
            return _looks[kind] = null;
        }

        var texture = GD.Load<Texture2D>(path);
        var jointPath = $"{Folder}{name}_joint.png";
        return _looks[kind] = new Look(
            River(texture, kind, false),
            ResourceLoader.Exists(jointPath) ? River(GD.Load<Texture2D>(jointPath), kind, true) : null,
            _width * texture.GetHeight() / texture.GetWidth());
    }

    private ShaderMaterial River(Texture2D texture, int kind, bool joint)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/river.gdshader"), RenderPriority = _priority + (joint ? 1 : 0) };
        material.SetShaderParameter("joint", joint);
        material.SetShaderParameter("channel", texture);
        material.SetShaderParameter("kind", kind);
        return material;
    }

    private ShaderMaterial Road(Shader shader, int kind, bool joint)
    {
        var material = new ShaderMaterial { Shader = shader, RenderPriority = _priority + (joint ? 1 : 0) };
        _tracks?.Bind(material);
        material.SetShaderParameter("joint", joint);
        material.SetShaderParameter("kind", kind);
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
    private sealed record Look(global::Godot.Material Strip, global::Godot.Material? Joint, float Repeat);

    private sealed class Surface
    {
        public List<Vector3> Vertices { get; } = [];
        public List<Vector3> Normals { get; } = [];
        public List<Color> Regions { get; } = [];
        public List<Vector2> Profile { get; } = [];
        public List<Vector2> Uvs { get; } = [];
        public List<int> Indices { get; } = [];
    }
}
