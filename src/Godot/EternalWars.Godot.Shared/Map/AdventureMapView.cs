using System.Buffers;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Renders one level of an <see cref="AdventureMap"/>: the ground as square meshes of <see cref="MapViewContext.GroundChunkTiles"/> tiles a side (a
/// change of heights rebuilds only the chunks it reaches; the camera skips those out of view), shaped by the map's relief (ADR-182) as the rolling <see cref="LandscapeSurface"/> shows it (ADR-209): every tile is
/// <see cref="Subdivisions"/> × <see cref="Subdivisions"/> squares of four triangles each, on the surface where <see cref="MapSpace.ToGround"/>
/// puts things, so neighbouring tiles always meet. The mesh is splat-shaded (ADR-183,
/// <see cref="TerrainSplat"/>): the terrains' textures from <c>res://shared/textures/terrain/</c> run into each other where biomes meet;
/// terrains without a texture use their flat <see cref="Palette"/> colour. Painting changes only the painted tiles' texels of the terrain map. The tile grid is an overlay of the same shader, shown when
/// <see cref="MapViewContext.ShowGrid"/> is on. Roads and rivers are textured strips along their tiles (<see cref="PathStrips"/>, ADR-428). While there is fog (a viewer),
/// the ground goes on <see cref="ApronTiles"/> tiles past the map's edge, its edge tiles' terrain and heights continued, for the selected
/// boundary (ADR-612). The water's surface lies over the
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
    /// The strips' order among transparent things: rivers above roads at fords, each kind's joints over its
    /// strips, all before the overlays and fog.
    /// </summary>
    private const int RiverPriority = -2;
    private const int RoadPriority = -4;
    private const string TextureFolder = "res://shared/textures/terrain/";

    /// <summary>How many tiles one texture repeat covers, whatever the mesh's squares (the shader reads world space; it hides the repeat, ADR-212, ADR-415).</summary>
    private const float TilesPerTextureRepeat = 8f;

    /// <summary>How far the ground goes on past the map's edge, in tiles: up to the cliff mesh or around the frame.</summary>
    public const int ApronTiles = 1;

    private readonly MeshInstance3D _cliffs = new() { Name = "Cliffs", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private Vector3[] _rim = [];
    private bool _apronDirty;

    /// <summary>The side of a ground chunk in the game, in tiles (<see cref="MapViewContext.GroundChunkTiles"/>).</summary>
    public const int ChunkTiles = 32;

    /// <summary>The side of this level's ground chunks, in tiles (<see cref="MapViewContext.GroundChunkTiles"/>).</summary>
    private int _chunkTiles = ChunkTiles;

    /// <summary>How many squares of the ground mesh a tile's side is split into.</summary>
    public const int Subdivisions = 3;

    /// <summary>
    /// The ground casts the sun's shadow with its steep triangles only (ADR-534): a ray from a point of the ground (or of anything on it) to the
    /// sun meets the ground only by crossing a slope steeper than the sun is high, so the gentler ones (nineteen in twenty on a large map) can
    /// shadow nothing. The shown pieces cast none; each has a child that casts for it and is shown and hidden with it. The bound is the lowest
    /// the week's sun goes (ADR-489), less a margin, so no change of day calls for new casters.
    /// </summary>
    private static readonly float CasterSlopeCos =
        Mathf.Cos(Mathf.DegToRad(Enumerable.Range(1, GameDate.DaysPerWeek).Min(day => WeekLight.OfDay(day).SunElevation) - CasterSlopeMargin));

    /// <summary>How much gentler than the lowest sun a slope may be and still cast, in degrees.</summary>
    private const float CasterSlopeMargin = 5f;

    /// <summary>
    /// The casters' material, drawn from both sides: a ray to the sun crosses a steep slope that may face away from the sun (the far side
    /// of a ramp that ends in a cliff), and that face casts the shadow on the ground behind it.
    /// </summary>
    private static readonly StandardMaterial3D CasterMaterial = new() { CullMode = BaseMaterial3D.CullModeEnum.Disabled };

    private readonly MeshInstance3D _apron = new() { Name = "Apron", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly WaterView _water = new() { Name = "Water" };
    internal void SetFog(Texture2D mask, Texture2D reach)
    {
        _material.SetShaderParameter("fog_reach", reach);
        _water.Surface.SetShaderParameter("fog_mask", mask);
        _water.Surface.SetShaderParameter("reflect_banks", true);
    }
    private MeshInstance3D[,] _chunks = new MeshInstance3D[0, 0];

    /// <summary>Each chunk's surface heights as last worked out (<see cref="Heights"/>).</summary>
    private float[,][] _heights = new float[0, 0][];
    private AdventureMap? _map;

    /// <summary>Whether the ground builds its shadow casters: the scene's sun casts shadows (<see cref="MapViewContext.CastsShadows"/>).</summary>
    private bool _casts = true;
    private int _level;
    private byte[] _terrainBytes = [];
    private Image _terrainImage = null!;
    private ImageTexture _terrainTexture = null!;
    private ShaderMaterial _material = null!;
    internal ObjectGround ObjectGround { get; private set; } = null!;
    internal CoverSurface CoverSurface { get; private set; } = null!;
    private readonly RoadBed _roadBed = new();
    private readonly RiverBed _bed = new();
    private PathStrips? _roads;
    private PathStrips? _rivers;

    /// <summary>The corners whose shown ground moved this frame, shaped again at its end; null when none did.</summary>
    private CornerArea? _pending;

    /// <summary>The chunks <see cref="Bind"/> left for <see cref="BuildChunks"/>; empty once every chunk is built.</summary>
    private readonly HashSet<(int X, int Y)> _unbuilt = [];

    /// <summary>
    /// Draws <paramref name="level"/> of <paramref name="context"/>'s map; <paramref name="chunksLater"/> leaves the ground's chunks to
    /// <see cref="BuildChunks"/> (a level built while hidden, ADR-533), an edit meanwhile building those it reaches.
    /// </summary>
    public void Bind(MapViewContext context, int level = 0, bool chunksLater = false, CornerArea? first = null)
    {
        var map = context.State.Map;
        var events = context.Events;
        _map = map;
        _level = level;
        _casts = context.CastsShadows;
        _chunkTiles = context.GroundChunkTiles;
        _roadBed.Visible = context.Shows(MapLayer.Roads);
        _roadBed.Lay(map, level);
        _bed.Visible = context.Shows(MapLayer.Rivers);
        _bed.Lay(map, level);
        MapSpace.ForgetGroundRange(map, level); // views made again for a resized or shifted map: its ground is another
        _terrainBytes = TerrainSplat.TerrainMap(map, level);
        _terrainImage = Image.CreateFromData(map.Width, map.Height, false, Image.Format.R8, _terrainBytes);
        _terrainTexture = ImageTexture.CreateFromImage(_terrainImage);
        var seaY = MapSpace.WaterY(level);
        _material = TerrainSplat.Material(_terrainTexture, map.Width, map.Height, TilesPerTextureRepeat * MapSpace.TileSize, seaY);
        ObjectGround = new ObjectGround(map, _material);
        CoverSurface = new CoverSurface(map, _material);
        var air = new AtmosphereField { Name = "AtmosphereField" };
        AddChild(air);
        _chunks = new MeshInstance3D[(map.Width + _chunkTiles - 1) / _chunkTiles, (map.Height + _chunkTiles - 1) / _chunkTiles];
        _heights = new float[_chunks.GetLength(0), _chunks.GetLength(1)][];
        var all = new List<(int X, int Y)>();
        for (var cy = 0; cy < _chunks.GetLength(1); cy++)
        {
            for (var cx = 0; cx < _chunks.GetLength(0); cx++)
            {
                AddChild(_chunks[cx, cy] = Piece($"Ground{cx}_{cy}"));
                all.Add((cx, cy));
            }
        }

        Task<(GroundSurface Shown, GroundSurface? Caster)>? apron = chunksLater && context.Viewer is null
            ? null
            : Task.Run(ApronSurfaces); // beside the chunks'
        if (chunksLater)
        {
            _unbuilt.UnionWith(all);
        }
        else
        {
            RebuildChunks(all);
        }

        if (_casts)
        {
            _apron.AddChild(Caster());
        }

        AddChild(_apron);
        AddChild(_cliffs);
        _cliffs.Visible = false;
        if (apron is { } apronBuild)
        {
            ReplaceApron(apronBuild.Result);
        }
        else
        {
            _apronDirty = true;
        }

        AddChild(_water);
        _water.Bind(context, level);
        air.Bind(context, level, _material, _water.Surface);
        void ShowApron()
        {
            _apron.Visible = _water.ApronVisible = context.Viewer is not null;
            _cliffs.Visible = _apron.Visible && context.MapEdge == MapEdgeStyle.CliffsAndMist;
            if (_apron.Visible && _apronDirty)
            {
                RebuildApron();
            }

            if (_cliffs.Visible && _cliffs.Mesh is null)
            {
                BuildCliffs();
            }
        }
        ShowApron();
        this.WhileInTree(() => context.FogLookChanged += ShowApron, () => context.FogLookChanged -= ShowApron);
        this.WhileInTree(() => context.ViewerChanged += ShowApron, () => context.ViewerChanged -= ShowApron);
        ShowGrid();
        void ShowGrid() => _material.SetShaderParameter("grid", context.ShowGrid ? 1f : 0f);
        this.WhileInTree(() => context.ShowGridChanged += ShowGrid, () => context.ShowGridChanged -= ShowGrid);

        var roads = new Node3D { Name = "Roads" };
        var rivers = new Node3D { Name = "Rivers" };
        AddChild(roads);
        AddChild(rivers);
        _roads = new PathStrips(roads, map, level, rivers: false, RoadWidth, RoadLift, RoadPriority, _chunkTiles, _bed, _roadBed, ObjectGround.Tracks, first);
        ObjectGround.Roads = _roads;
        _rivers = new PathStrips(rivers, map, level, rivers: true, RiverWidth, RiverLift, RiverPriority, _chunkTiles, _bed, _roadBed, first: first);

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
            if (_roadBed.Visible != context.Shows(MapLayer.Roads) || _bed.Visible != context.Shows(MapLayer.Rivers))
            {
                _roadBed.Visible = context.Shows(MapLayer.Roads);
                _bed.Visible = context.Shows(MapLayer.Rivers);
                ReshapeLater(CornerArea.Whole(map));
            }
        }

        ShowLayers();
        this.WhileInTree(() => context.HiddenChanged += ShowLayers, () => context.HiddenChanged -= ShowLayers);

        // Painting changes texels of the terrain map (the painted tiles' bytes; the texture is uploaded whole, Godot has no partial update),
        // the shown ground round the painted tiles (ADR-478) and the water. The ground and the water are shaped again once a frame, over
        // every change of the frame (a stroke paints and then levels the heights in one command: ADR-533).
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
                ReshapeLater(ReliefSurface.ReachOfPaint(painted));
            }
        });
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _level)
            {
                MapSpace.ForgetGroundRange(map, _level); // picking reads the level's height range again
                if (!e.Area.IsEmpty)
                {
                    ReshapeLater(ReliefSurface.Reach(e.Area));
                }
            }
        });
        this.SubscribeWhileInTree<RoadsPainted>(events, e =>
        {
            var area = CornerArea.Of(e.Positions.Where(p => p.Level == level));
            if (!area.IsEmpty)
            {
                _roadBed.Lay(map, level);
                _roads!.Refresh(e.Positions);
                ReshapeLater(area.Grow(4).Clip(map));
            }
        });
        this.SubscribeWhileInTree<RiversPainted>(events, e =>
        {
            var area = CornerArea.Of(e.Positions.Where(p => p.Level == level));
            if (!area.IsEmpty)
            {
                _bed.Lay(map, level);
                _rivers!.Refresh(e.Positions);
                ReshapeLater(area.Grow(4).Clip(map));
            }
        });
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
            AlbedoColor = terrain == TerrainType.Grass ? new Color(0.94f, 0.84f, 0.97f) : Tint(terrain),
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

    /// <summary>The shown surface moved over <paramref name="changed"/>: the ground and the water are shaped again at the end of the frame, once.</summary>
    private void ReshapeLater(CornerArea changed)
    {
        if (_pending is { } pending)
        {
            _pending = new CornerArea(
                Math.Min(pending.Left, changed.Left), Math.Min(pending.Top, changed.Top), Math.Max(pending.Right, changed.Right),
                Math.Max(pending.Bottom, changed.Bottom));
            return;
        }

        _pending = changed;
        Callable.From(ReshapePending).CallDeferred();
    }

    private void ReshapePending()
    {
        var pending = _pending;
        _pending = null;
        if (pending is not { } changed || !IsInstanceValid(this) || !IsInsideTree())
        {
            return; // left the tree meanwhile (a resized map's views are made again)
        }

        Reshape(changed);
        _water.Refresh(changed);
    }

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
        for (var cy = top / _chunkTiles; cy <= bottom / _chunkTiles; cy++)
        {
            for (var cx = left / _chunkTiles; cx <= right / _chunkTiles; cx++)
            {
                chunks.Add((cx, cy));
            }
        }

        RebuildChunks(chunks, (left, top, right, bottom), reach);

        if (reach.Left <= 0 || reach.Top <= 0 || reach.Right >= map.Width || reach.Bottom >= map.Height)
        {
            RebuildApron();
        }
    }

    internal void BuildArea(CornerArea area) => RebuildChunks([.. _unbuilt.Where(c =>
        new CornerArea(c.X * _chunkTiles, c.Y * _chunkTiles, (c.X + 1) * _chunkTiles, (c.Y + 1) * _chunkTiles).Overlaps(area))]);

    /// <summary>Builds up to <paramref name="count"/> of the chunks <see cref="Bind"/> left for later; false once none is left.</summary>
    public bool BuildChunks(int count)
    {
        var chunks = _unbuilt.Take(count).ToArray();
        RebuildChunks(chunks);
        return _unbuilt.Count > 0;
    }

    /// <summary>
    /// Chunks of the ground (<see cref="Surface"/>): their surfaces worked out side by side on the thread pool, the meshes made on the main
    /// thread (ADR-278: a large map opens, and a reshape across chunks redraws, in a fraction of the time one after another takes).
    /// </summary>
    private void RebuildChunks(IReadOnlyList<(int X, int Y)> chunks, (int Left, int Top, int Right, int Bottom)? moved = null,
        CornerArea? reshape = null)
    {
        _roads?.BuildMissing(chunks);
        _rivers?.BuildMissing(chunks);
        var map = _map!;
        List<PathStrips.StripChunk> strips = [];
        var redirected = false;
        if (reshape is { } reach)
        {
            _roads!.PrepareReground(chunks, reach, strips);
            // A new outlet can reverse the current well outside the edited area.
            redirected = _bed.Layout.Nodes.Any(p => reach.Contains(p.X, p.Y)) && _bed.Redirect(map, _level);
            if (!redirected) _rivers!.PrepareReground(chunks, reach, strips);
        }

        var surfaces = new (GroundSurface Shown, GroundSurface? Caster)[chunks.Count];
        // Local edits usually reach just a few chunks. Compute strips beside the ground
        // in one fork/join, with all material lookup and mesh replacement on the main thread.
        Parallel.For(0, chunks.Count + strips.Count, i =>
        {
            if (i >= chunks.Count)
            {
                strips[i - chunks.Count].Compute();
                return;
            }

            var (x0, y0) = (chunks[i].X * _chunkTiles, chunks[i].Y * _chunkTiles);
            (int, int, int, int)[] rectangle = [(x0, y0, Math.Min(_chunkTiles, map.Width - x0), Math.Min(_chunkTiles, map.Height - y0))];
            var shown = CliffLedges(Surface(rectangle, Heights(chunks[i].X, chunks[i].Y, moved)), MapSpace.WaterY(_level));
            surfaces[i] = (shown, _casts ? Steep(shown) : null);
        });
        for (var i = 0; i < chunks.Count; i++)
        {
            Replace(_chunks[chunks[i].X, chunks[i].Y], surfaces[i]);
            _unbuilt.Remove(chunks[i]);
        }

        foreach (var strip in strips) strip.Apply();
        if (redirected) _rivers!.RefreshChunks([.. chunks]);
    }

    /// <summary>
    /// A chunk's surface heights on its grid of samples (<see cref="Surface"/>), kept from one rebuild to the next: worked out whole the first
    /// time, then only over the tiles whose shown ground <paramref name="moved"/> (from left, top to right, bottom), two tiles more on every
    /// side; each sample is worked out exactly as the whole grid works it out (ADR-533).
    /// </summary>
    private float[] Heights(int cx, int cy, (int Left, int Top, int Right, int Bottom)? moved)
    {
        const int steps = Subdivisions * 2;
        const float step = MapSpace.TileSize / steps;
        var map = _map!;
        var (x0, y0) = (cx * _chunkTiles, cy * _chunkTiles);
        var (columns, rows) = ((Math.Min(_chunkTiles, map.Width - x0) * steps) + 3, (Math.Min(_chunkTiles, map.Height - y0) * steps) + 3);
        var (firstX, firstZ) = (((x0 - 0.5f) * MapSpace.TileSize) - step, ((y0 - 0.5f) * MapSpace.TileSize) - step);
        var kept = _heights[cx, cy];
        if (kept is null || moved is not { } tiles)
        {
            kept = _heights[cx, cy] = new float[columns * rows];
            Sample(kept, columns, firstX, firstZ, 0, 0, columns, rows);
            return kept;
        }

        // Sample i lies at x0 - 1/2 - 1/6 + i/6 tiles: tile t's samples are 6 (t - x0) + 1 to 6 (t - x0 + 1) + 1, one more each way here.
        var (i0, j0) = (Math.Max(steps * (tiles.Left - MovedMargin - x0), 0), Math.Max(steps * (tiles.Top - MovedMargin - y0), 0));
        var (i1, j1) = (Math.Min((steps * (tiles.Right + MovedMargin - x0 + 1)) + 2, columns - 1), Math.Min((steps * (tiles.Bottom + MovedMargin - y0 + 1)) + 2, rows - 1));
        if (i0 > i1 || j0 > j1)
        {
            return kept;
        }

        Sample(kept, columns, firstX, firstZ, i0, j0, i1 - i0 + 1, j1 - j0 + 1);
        return kept;
    }

    // Keep the finished world heights, including the beds. Path edits expand the dirty area by
    // four tiles and toggling a path layer refreshes the whole map. Use the original grid origin
    // even for a partial update so shared vertices and their normals round identically.
    private void Sample(float[] ys, int stride, float firstX, float firstZ, int i0, int j0, int width, int height)
    {
        const float step = MapSpace.TileSize / (Subdivisions * 2);
        var floor = MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y;
        var part = LandscapeSurface.Grid(_map!, _level, firstX / MapSpace.TileSize, firstZ / MapSpace.TileSize,
            step / MapSpace.TileSize, i0, j0, width, height);
        for (var j = j0; j < j0 + height; j++)
        {
            for (var i = i0; i < i0 + width; i++)
            {
                var at = new Vector2(firstX + (i * step), firstZ + (j * step)) / MapSpace.TileSize;
                var cut = Math.Max(_bed.Cut(at), _roadBed.Cut(at));
                ys[(j * stride) + i] = floor + ((part[i - i0, j - j0] - cut) * MapSpace.TileSize);
            }
        }
    }

    /// <summary>How many tiles past those whose shown ground moved a chunk's heights are worked out again.</summary>
    private const int MovedMargin = 2;

    /// <summary>
    /// Puts <paramref name="mesh"/> on <paramref name="node"/> and disposes the mesh it had (only that node held it): left to the garbage
    /// collector, every height or road stroke's old meshes would wait in video memory for a collection (as ADR-308 found for the town scene).
    /// </summary>
    internal static void Replace(MeshInstance3D node, Mesh? mesh)
    {
        var old = node.Mesh;
        node.Mesh = mesh;
        old?.Dispose();
    }

    // Drop generated geometry before a replacement map starts building. The splat arrays
    // and caster material are shared across levels and games.
    internal void ReleaseResources()
    {
        foreach (var chunk in _chunks)
        {
            ReleasePiece(chunk);
        }

        ReleasePiece(_apron);
        Replace(_cliffs, null);
        _roads?.ReleaseMeshes();
        _rivers?.ReleaseMeshes();
        _water.ReleaseResources();
        _material.Dispose();
        _terrainTexture.Dispose();
        _terrainImage.Dispose();
        CoverSurface.Release();
        ObjectGround.Release();
    }

    /// <summary>A piece of the ground and its shadow caster (<see cref="CasterSlopeCos"/>) made again from their surfaces.</summary>
    private void Replace(MeshInstance3D piece, (GroundSurface Shown, GroundSurface? Caster) surfaces)
    {
        if (surfaces.Caster is { } caster)
        {
            Replace(piece.GetChild<MeshInstance3D>(0), ToMesh(caster, CasterMaterial));
        }

        Replace(piece, ToMesh(surfaces.Shown, _material));
    }

    /// <summary>A piece of the ground: it casts no shadow itself, its one child casts it for it (when the sun casts shadows).</summary>
    private MeshInstance3D Piece(string name)
    {
        var piece = new MeshInstance3D { Name = name, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (_casts)
        {
            piece.AddChild(Caster());
        }

        return piece;
    }

    private static MeshInstance3D Caster() => new() { Name = "Shadow", CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly };

    /// <summary>
    /// Ground over rectangles of tiles (left, top, width, height), on the smooth surface (<see cref="MapSpace.GroundY"/>,
    /// <see cref="ReliefSurface"/>): every tile is <see cref="Subdivisions"/> × <see cref="Subdivisions"/> squares, each four triangles from
    /// its corners to its centre, clockwise seen from above (Godot's front faces). A corner vertex is shared by the squares around it. Normals
    /// come from the surface's heights half a square either way, so light runs smoothly over the slopes and a vertex on a chunk's edge is
    /// worked out the same in both chunks: they meet without a seam.
    /// </summary>
    private GroundSurface Surface((int Left, int Top, int Width, int Height)[] rectangles, float[]? given = null)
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
        var coast = ShownRelief.Coast(_map!, _level);
        var profile = coast is null ? null : ArrayPool<Vector2>.Shared.Rent(vertices.Length);
        var (used, next) = (0, 0);
        foreach (var (left, top, width, height) in rectangles)
        {
            // The surface on a grid of samples, one more on every side for the normals.
            var (columns, rows) = ((width * steps) + 3, (height * steps) + 3);
            var (firstX, firstZ) = (((left - 0.5f) * MapSpace.TileSize) - step, ((top - 0.5f) * MapSpace.TileSize) - step);
            var ys = given ?? new float[columns * rows];
            if (given is null)
            {
                Sample(ys, columns, firstX, firstZ, 0, 0, columns, rows);
            }

            float Y(int i, int j) => ys[(j * columns) + i];

            int Add(int i, int j)
            {
                vertices[used] = new Vector3(firstX + (i * step), Y(i, j), firstZ + (j * step));
                normals[used] = new Vector3(Y(i - 1, j) - Y(i + 1, j), 2 * step, Y(i, j - 1) - Y(i, j + 1)).Normalized();
                if (coast is not null)
                {
                    var point = vertices[used] / MapSpace.TileSize;
                    var (water, lip) = ReliefSurface.CoastProfile(coast, _map!, point.X, point.Z);
                    profile![used] = new Vector2(water, lip);
                }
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
                    // A half-step derivative at the lip can put every fan centre
                    // on the other side of the cliff material threshold. Interpolate
                    // the corners there so long scarps don't grow a row of teeth.
                    if (normals[centre].Y < 0.95f)
                    {
                        var mean = (normals[a] + normals[b] + normals[c] + normals[d]).Normalized();
                        normals[centre] = normals[centre].Lerp(mean, 0.85f).Normalized();
                    }
                    foreach (var index in (ReadOnlySpan<int>)[a, b, centre, b, d, centre, d, c, centre, c, a, centre])
                    {
                        indices[next++] = index;
                    }
                }
            }
        }

        return new GroundSurface(vertices, normals, used, indices, next, profile);
    }

    /// <summary>
    /// The triangles of <paramref name="surface"/> steeper than <see cref="CasterSlopeCos"/> allows, with only the vertices they use: the
    /// ground's shadow caster.
    /// </summary>
    private static GroundSurface Steep(GroundSurface surface)
    {
        var vertices = ArrayPool<Vector3>.Shared.Rent(Math.Max(surface.VertexCount, 1));
        var normals = ArrayPool<Vector3>.Shared.Rent(vertices.Length);
        var indices = ArrayPool<int>.Shared.Rent(Math.Max(surface.IndexCount, 1));
        var moved = ArrayPool<int>.Shared.Rent(Math.Max(surface.VertexCount, 1));
        Array.Fill(moved, -1, 0, surface.VertexCount);
        var (used, next) = (0, 0);
        for (var t = 0; t < surface.IndexCount; t += 3)
        {
            var (a, b, c) = (surface.Indices[t], surface.Indices[t + 1], surface.Indices[t + 2]);
            var normal = (surface.Vertices[b] - surface.Vertices[a]).Cross(surface.Vertices[c] - surface.Vertices[a]);
            if (Math.Abs(normal.Y) >= CasterSlopeCos * normal.Length())
            {
                continue;
            }

            foreach (var index in (ReadOnlySpan<int>)[a, b, c])
            {
                if (moved[index] < 0)
                {
                    (vertices[used], normals[used], moved[index]) = (surface.Vertices[index], surface.Normals[index], used);
                    used++;
                }

                indices[next++] = moved[index];
            }
        }

        ArrayPool<int>.Shared.Return(moved);
        return new GroundSurface(vertices, normals, used, indices, next);
    }

    /// <summary>A piece of the ground as a mesh with <paramref name="material"/>, on the main thread; no surface when it has no triangles.</summary>
    private static ArrayMesh ToMesh(GroundSurface surface, Material material)
    {
        var mesh = new ArrayMesh();
        if (surface.IndexCount == 0)
        {
            Return(surface);
            return mesh;
        }

        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(surface.Vertices.AsSpan(0, surface.VertexCount));
        arrays[(int)Mesh.ArrayType.Normal] = Variant.CreateFrom(surface.Normals.AsSpan(0, surface.VertexCount));
        if (surface.Profile is { } profile)
        {
            arrays[(int)Mesh.ArrayType.TexUV] = Variant.CreateFrom(profile.AsSpan(0, surface.VertexCount));
        }
        arrays[(int)Mesh.ArrayType.Index] = Variant.CreateFrom(surface.Indices.AsSpan(0, surface.IndexCount));
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        Return(surface);
        return mesh;
    }

    private static void Return(GroundSurface surface)
    {
        ArrayPool<Vector3>.Shared.Return(surface.Vertices);
        ArrayPool<Vector3>.Shared.Return(surface.Normals);
        if (surface.Profile is { } profile)
        {
            ArrayPool<Vector2>.Shared.Return(profile);
        }
        ArrayPool<int>.Shared.Return(surface.Indices);
    }

    /// <summary>The vertices, normals and triangles of a piece of the ground, before it is a mesh: the first counts of pooled arrays.</summary>
    private sealed record GroundSurface(Vector3[] Vertices, Vector3[] Normals, int VertexCount, int[] Indices, int IndexCount, Vector2[]? Profile = null);
}
