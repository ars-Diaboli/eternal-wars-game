using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The roads or the rivers of one level as textured strips (ADR-428): from each tile's centre a piece of its kind's strip runs out to every
/// neighbour it links to (<see cref="PathLinks"/>), so a road reads as one band along its tiles, straight, diagonal, bending or forking.
/// The strip's picture runs along a line fixed in the world for each of the four directions (north–south, east–west and the two diagonals),
/// so a straight stretch shows it unbroken from tile to tile. At a bend, a fork, an end or a lone tile the pieces reach on past the centre
/// to close the corner, and the kind's joint (a round patch, <c>&lt;strip&gt;_joint.png</c>), when there is one, covers the middle.
/// The pieces lie on the ground's surface. The meshes are built per <see cref="AdventureMapView.ChunkTiles"/> square, and a change rebuilds
/// only the squares it reaches. Without a kind's texture the strip is its flat <see cref="Palette"/> colour.
/// </summary>
internal sealed class PathStrips
{
    private const string Folder = "res://shared/textures/paths/";

    /// <summary>How many pieces a strip's half is split into along and across, to follow the ground.</summary>
    private const int Steps = 2;

    private readonly Dictionary<int, Look?> _looks = [];
    private readonly Dictionary<int, StandardMaterial3D> _flats = [];

    private readonly AdventureMap _map;
    private readonly int _level;
    private readonly bool _rivers;
    private readonly float _width;
    private readonly float _lift;
    private readonly int _priority;
    private readonly MeshInstance3D[,] _chunks;

    /// <summary>
    /// The strips under <paramref name="parent"/>: <paramref name="width"/> the strip's whole width in tiles, <paramref name="lift"/> its
    /// height over the ground, <paramref name="priority"/> its order among the transparent things (the joints draw one later).
    /// </summary>
    public PathStrips(Node3D parent, AdventureMap map, int level, bool rivers, float width, float lift, int priority)
    {
        (_map, _level, _rivers, _width, _lift, _priority) = (map, level, rivers, width, lift, priority);
        var size = AdventureMapView.ChunkTiles;
        _chunks = new MeshInstance3D[(map.Width + size - 1) / size, (map.Height + size - 1) / size];
        for (var cy = 0; cy < _chunks.GetLength(1); cy++)
        {
            for (var cx = 0; cx < _chunks.GetLength(0); cx++)
            {
                parent.AddChild(_chunks[cx, cy] = new MeshInstance3D
                {
                    Name = $"Strips{cx}_{cy}",
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                Build(cx, cy);
            }
        }
    }

    /// <summary>Rebuilds the squares holding <paramref name="positions"/> or a neighbour of one (whose links they change).</summary>
    public void Refresh(IEnumerable<MapPosition> positions)
    {
        var size = AdventureMapView.ChunkTiles;
        var chunks = new HashSet<(int, int)>();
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

        foreach (var (cx, cy) in chunks)
        {
            Build(cx, cy);
        }
    }

    private int KindAt(MapPosition p) => _rivers ? (int)_map.GetRiver(p) : (int)_map.GetRoad(p);

    private string FileName(int kind) => _rivers
        ? $"river_{((RiverType)kind).ToString().ToLowerInvariant()}"
        : $"road_{((RoadType)kind).ToString().ToLowerInvariant()}";

    private Color FlatColour(int kind) => _rivers ? Palette.ForRiver((RiverType)kind) : Palette.ForRoad((RoadType)kind);

    private void Build(int cx, int cy)
    {
        var size = AdventureMapView.ChunkTiles;
        var surfaces = new SortedDictionary<(int Kind, bool Joint), Surface>();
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
    private static void Grid(Surface surface, int first, bool flip)
    {
        for (var j = 0; j < Steps; j++)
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

        var texture = GD.Load<Texture2D>(path);
        var jointPath = $"{Folder}{name}_joint.png";
        var glow = _rivers && kind == (int)RiverType.Lava;
        return _looks[kind] = new Look(
            Material(texture, glow, _priority),
            ResourceLoader.Exists(jointPath) ? Material(GD.Load<Texture2D>(jointPath), glow, _priority + 1) : null,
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
