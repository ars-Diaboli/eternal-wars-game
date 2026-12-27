using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Fog of war over one level for the context's viewer (ADR-176): a full-screen pass (<c>shaders/fog_of_war.gdshader</c>) that reads a fog mask,
/// one texel a tile. Unexplored tiles are hidden by the chosen <see cref="MapViewContext.FogLook"/>. Explored tiles out of sight
/// (refog mode) are veiled. Without a viewer (the editor, a replay's whole-map view) every tile is clear and only the void past the map's edge
/// shows, never the renderer's bare background.
/// </summary>
/// <remarks>
/// The mask fades instead of switching: a tile the viewer's hero reveals starts opening when the hero's step starts to play (the core reveals it at
/// once, the views show the walk later), so the fog rolls back as the hero walks. A large reveal (a captured town, a Crypt, a spell) opens as a
/// wave from its middle. A new viewer or level snaps the mask without fading; a level not shown snaps when it shows again (ADR-531). The fades
/// of a level not shown go on, but its mask is uploaded only when it shows again. Rules keep their cell-by-cell visibility; this is drawing only.
/// </remarks>
public partial class FogView : Node3D
{
    private const string ShaderPath = "res://shared/shaders/fog_of_war.gdshader";
    private const string TextureFolder = "res://shared/textures/fog/";

    // Distance fading moves foliage and clutter into the transparent pass at priority 0.
    // Draw fog after them regardless of camera position, below captions and route markers.
    internal const int Priority = 1;

    /// <summary>How long a tile takes to open; how long a tile takes to be veiled or unveiled when it leaves or enters sight.</summary>
    private const double RevealSeconds = 0.9;
    private const double SightSeconds = 0.5;

    /// <summary>A large reveal opens outwards from its middle at this many seconds a tile.</summary>
    private const double WaveSecondsPerTile = 0.035;
    private const int WaveFromTiles = 30;

    private MapViewContext _context = null!;
    private int _level;
    private int _width;
    private int _height;
    private Image _image = null!;
    private ImageTexture _texture = null!;

    /// <summary>This level's fading hidden and out-of-sight channels, including the hidden border.</summary>
    internal Texture2D Mask => _texture;

    /// <summary>Conservative neighbourhoods of the same fading mask (ADR-530).</summary>
    internal Texture2D Reach => _reachTexture;

    internal void ReleaseResources()
    {
        _context.TemporalViewChanged -= UpdateStars;
        _stars?.QueueFree();
        _stars = null;
        _released = true;
        ReleaseEdgeField();
        _screen.MaterialOverride = null;
        AdventureMapView.Replace(_screen, null);
        _material.Dispose();
        _texture.Dispose();
        _image.Dispose();
        _reachTexture.Dispose();
        _reachImage.Dispose();
    }

    private ShaderMaterial _material = null!;
    private CanvasLayer? _stars;
    private ShaderMaterial? _starMaterial;
    private bool _released;
    private MeshInstance3D _screen = null!;
    private bool _canCacheEdge;
    private bool _edgeCached;

    // What the blurred mask can be near each tile (ADR-530), uploaded with the mask: the shader skips its blur and its sky where it is known.
    private FogReach _reach = null!;
    private Image _reachImage = null!;
    private ImageTexture _reachTexture = null!;

    // The texels written since the last upload (inclusive; none when the right is left of the left): their reach is worked out again.
    private int _dirtyLeft = int.MaxValue;
    private int _dirtyTop = int.MaxValue;
    private int _dirtyRight = -1;
    private int _dirtyBottom = -1;

    // Per texel of the mask (map size plus a hidden border of one): shown and wanted amounts, and when a fade may start.
    private byte[] _bytes = [];
    private float[] _hidden = [];
    private float[] _hiddenTarget = [];
    private float[] _unseen = [];
    private float[] _unseenTarget = [];
    private double[] _startAt = [];
    private readonly HashSet<int> _fading = [];
    private readonly List<int> _done = [];

    /// <summary>Whether the mask changed while the level was hidden and is not uploaded yet.</summary>
    private bool _stale;

    /// <summary>Whether the viewer changed while the level was hidden: its mask is worked out whole once it shows.</summary>
    private bool _snapPending;

    public void Bind(MapViewContext context, int level)
    {
        _context = context;
        _level = level;
        var map = context.State.Map;
        _width = map.Width + 2;
        _height = map.Height + 2;
        var count = _width * _height;
        _bytes = new byte[count * 2];
        _hidden = new float[count];
        _hiddenTarget = new float[count];
        _unseen = new float[count];
        _unseenTarget = new float[count];
        _startAt = new double[count];
        Array.Fill(_hidden, 1f);
        Array.Fill(_hiddenTarget, 1f);
        WriteAll();
        _image = Image.CreateFromData(_width, _height, false, Image.Format.Rg8, _bytes);
        _texture = ImageTexture.CreateFromImage(_image);
        _reach = new FogReach(_width, _height); // every tile mixed until the first upload works it out
        _reachImage = Image.CreateFromData(_width, _height, false, Image.Format.Rg8, _reach.Rg);
        _reachTexture = ImageTexture.CreateFromImage(_reachImage);

        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath), RenderPriority = Priority };
        _material.SetShaderParameter("fog_mask", _texture);
        _material.SetShaderParameter("fog_reach", _reachTexture);
        _material.SetShaderParameter("mask_size", new Vector2(_width, _height));
        _material.SetShaderParameter("ground_y", MapSpace.ToWorld(new MapPosition(0, 0, level)).Y);
        SetTop();
        _screen = new MeshInstance3D
        {
            Name = "FogPass",
            Mesh = new QuadMesh { Size = new Vector2(2, 2) },
            MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // Drawn over the whole screen whatever the camera sees: never culled.
            ExtraCullMargin = 16384f,
        };
        AddChild(_screen);
        ApplyLook();
        Snap();

        this.WhileInTree(
            () =>
            {
                context.ViewerChanged += Snap;
                context.FogLookChanged += ApplyLook;
                context.TemporalViewChanged += UpdateStars;
                UpdateStars();
                context.GroundQualityChanged += ApplyEdgeQuality;
                ApplyEdgeQuality();
            },
            () =>
            {
                context.ViewerChanged -= Snap;
                context.FogLookChanged -= ApplyLook;
                context.TemporalViewChanged -= UpdateStars;
                context.GroundQualityChanged -= ApplyEdgeQuality;
            });
        this.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                Reveal(e.Positions);
            }
        });
        this.SubscribeWhileInTree<SightChanged>(context.Events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                FadeSight(e.Entered.Concat(e.Left));
            }
        });
        this.SubscribeWhileInTree<GroundHeightsChanged>(context.Events, e =>
        {
            if (e.Level == _level)
            {
                SetTop();
            }
        });
    }

    /// <summary>The cloud layers float above the level's highest ground (never below its base).</summary>
    private void SetTop() =>
        _material.SetShaderParameter("top_y", Math.Max(MapSpace.GroundRange(_context.State.Map, _level).High, MapSpace.ToWorld(new MapPosition(0, 0, _level)).Y));

    public override void _Process(double delta)
    {
        if (_canCacheEdge && IsVisibleInTree())
        {
            // The camera is installed after the level. Allocate on the first
            // ordinary map view and retain the field across cinematic shots.
            var play = GetViewport().GetCamera3D() is StrategyCamera { Cinematic: false };
            if (play) _context.EdgeField ??= new EdgeFogField(this);
            UseEdgeField(play && _context.EdgeField is { Ready: true });
        }

        if (_snapPending && IsVisibleInTree())
        {
            SnapNow();
        }

        if (_fading.Count == 0)
        {
            if (_stale && IsVisibleInTree())
            {
                Upload();
            }

            return;
        }

        var now = _context.Now;
        var done = _done;
        done.Clear();
        foreach (var index in _fading)
        {
            if (now < _startAt[index])
            {
                continue;
            }

            _hidden[index] = Approach(_hidden[index], _hiddenTarget[index], (float)(delta / RevealSeconds));
            _unseen[index] = Approach(_unseen[index], _unseenTarget[index], (float)(delta / SightSeconds));
            Write(index);
            if (_hidden[index] == _hiddenTarget[index] && _unseen[index] == _unseenTarget[index])
            {
                done.Add(index);
            }
        }

        _fading.ExceptWith(done);
        if (IsVisibleInTree())
        {
            Upload();
        }
        else
        {
            _stale = true; // another level's fog: the fades go on, the mask is uploaded once it is shown
        }
    }

    /// <summary>Shown again (its level): a mask that changed while hidden is uploaded before the frame is drawn.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && _material is not null && !_released) UpdateStars();
        if (what == NotificationVisibilityChanged && _snapPending && IsVisibleInTree())
        {
            SnapNow();
        }
        else if (what == NotificationVisibilityChanged && _stale && IsVisibleInTree())
        {
            Upload();
        }
    }

    private void ApplyEdgeQuality()
    {
        _canCacheEdge = _context.LowGround && _context.CastsShadows && !LaunchArguments.LegacyEdgeFog
            && RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        if (!_canCacheEdge) ReleaseEdgeField();
    }

    private void ReleaseEdgeField()
    {
        _canCacheEdge = false;
        UseEdgeField(false);
        _context.EdgeField?.Release();
        _context.EdgeField = null;
    }

    private void UseEdgeField(bool enabled)
    {
        if (_edgeCached == enabled) return;
        _edgeCached = enabled;
        _material.SetShaderParameter("edge_field", enabled ? _context.EdgeField!.Texture : default(Variant));
        _material.SetShaderParameter("use_edge_cache", enabled);
        _starMaterial?.SetShaderParameter("edge_field", enabled ? _context.EdgeField!.Texture : default(Variant));
        _starMaterial?.SetShaderParameter("use_edge_cache", enabled);
    }

    private void UpdateStars()
    {
        // CanvasLayer does not inherit the 3D level's visibility.
        var camera = _context.TemporalCamera;
        var active = camera is not null && _context.FogLook == FogLook.Dark && IsVisibleInTree();
        if (!active && _stars is null) return;
        if (_stars is null)
        {
            _starMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_stars.gdshader") };
            foreach (var key in new[] { "fog_mask", "fog_reach", "mask_size", "ground_y", "edge_field", "use_edge_cache", "framed" })
                _starMaterial.SetShaderParameter(key, _material.GetShaderParameter(key));
            _stars = new CanvasLayer { Name = "MapStars", Layer = -99, Visible = false };
            var quad = new ColorRect { Material = _starMaterial, MouseFilter = Control.MouseFilterEnum.Ignore };
            quad.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _stars.AddChild(quad);
            AddChild(_stars);
        }

        if (active != _stars.Visible)
        {
            _stars.Visible = active;
            _material.SetShaderParameter("defer_stars", active);
        }
        if (!active) return;
        var lens = camera!.GetCameraProjection();
        _starMaterial!.SetShaderParameter("half_extent", new Vector2(1f / lens.X.X, 1f / lens.Y.Y));
        _starMaterial.SetShaderParameter("camera_world", camera.GetCameraTransform());
    }

    private void ApplyLook()
    {
        // Share one sampler across looks. The default procedural sky needs no artwork.
        var artwork = _context.FogLook switch
        {
            FogLook.Clouds => "cumulus.png",
            FogLook.Parchment => "parchment.png",
            _ => ResourceLoader.Exists(TextureFolder + "nebula.png") ? "nebula.png" : null,
        };
        _material.SetShaderParameter("look", (int)_context.FogLook);
        _material.SetShaderParameter("fog_art", artwork is null ? default(Variant) : GD.Load<Texture2D>(TextureFolder + artwork));
        _material.SetShaderParameter("has_nebula_texture", _context.FogLook == FogLook.Dark && artwork is not null);
        _material.SetShaderParameter("framed", _context.MapEdge == MapEdgeStyle.OrnamentalFrame);
        _starMaterial?.SetShaderParameter("framed", _context.MapEdge == MapEdgeStyle.OrnamentalFrame);
        if (IsInsideTree()) UpdateStars();
    }

    /// <summary>
    /// The whole mask as the viewer knows the map now, without fading: every tile, as a new viewer's fog may differ anywhere. A level not shown
    /// uploads it once it shows (its first mask, at <see cref="Bind"/>, goes up at once).
    /// </summary>
    private void Snap()
    {
        _material.SetShaderParameter("show_edge", _context.Viewer is not null);
        _fading.Clear();
        if (IsInsideTree() && !IsVisibleInTree())
        {
            _snapPending = true; // another level's fog: worked out once it shows (ADR-531)
            return;
        }

        SnapNow();
    }

    /// <summary>
    /// <see cref="Snap"/> worked out: with a viewer every tile hidden first, then the tiles it has explored read one by one (a few hundred on
    /// the first days, not the level's tens of thousands); without one every tile read.
    /// </summary>
    private void SnapNow()
    {
        _snapPending = false;
        var map = _context.State.Map;
        if (_context.Viewer is { } viewer)
        {
            for (var y = 0; y < map.Height; y++)
            {
                var index = IndexOf(new MapPosition(0, y, _level));
                for (var x = 0; x < map.Width; x++, index++)
                {
                    (_hidden[index], _hiddenTarget[index], _unseen[index], _unseenTarget[index]) = (1f, 1f, 0f, 0f);
                    (_bytes[index * 2], _bytes[(index * 2) + 1]) = (255, 0);
                }
            }

            (_dirtyLeft, _dirtyTop, _dirtyRight, _dirtyBottom) = (0, 0, _width - 1, _height - 1);

            foreach (var position in _context.State.Fog.ExploredOf(viewer))
            {
                if (position.Level == _level)
                {
                    SnapTile(position);
                }
            }
        }
        else
        {
            foreach (var position in map.Positions(_level))
            {
                SnapTile(position);
            }
        }

        Upload();
    }

    private void SnapTile(MapPosition position)
    {
        var index = IndexOf(position);
        SetTargets(position, index);
        _hidden[index] = _hiddenTarget[index];
        _unseen[index] = _unseenTarget[index];
        Write(index);
    }

    private void Reveal(IReadOnlyList<MapPosition> positions)
    {
        var onLevel = positions.Where(p => p.Level == _level).ToList();
        if (onLevel.Count == 0 || _snapPending) // a pending snap reads every tile anyway
        {
            return;
        }

        // The core reveals at once; the view opens the fog when the step that revealed it starts to play.
        var start = Math.Max(_context.Now, _context.LastStepStart);
        var middleX = onLevel.Average(p => p.X);
        var middleY = onLevel.Average(p => p.Y);
        foreach (var position in onLevel)
        {
            var wave = onLevel.Count < WaveFromTiles ? 0 : Math.Sqrt(Math.Pow(position.X - middleX, 2) + Math.Pow(position.Y - middleY, 2)) * WaveSecondsPerTile;
            Fade(position, start + wave);
        }
    }

    private void FadeSight(IEnumerable<MapPosition> positions)
    {
        if (_snapPending)
        {
            return; // a pending snap reads every tile anyway
        }

        var start = Math.Max(_context.Now, _context.LastStepStart);
        foreach (var position in positions.Where(p => p.Level == _level))
        {
            Fade(position, start);
        }
    }

    private void Fade(MapPosition position, double start)
    {
        var index = IndexOf(position);
        SetTargets(position, index);
        // A tile already fading keeps its earlier start.
        _startAt[index] = _fading.Add(index) ? start : Math.Min(_startAt[index], start);
    }

    private void SetTargets(MapPosition position, int index)
    {
        var explored = _context.IsExplored(position);
        _hiddenTarget[index] = explored ? 0f : 1f;
        _unseenTarget[index] = explored && !_context.IsInSight(position) ? 1f : 0f;
    }

    private static float Approach(float value, float target, float step) =>
        value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);

    private int IndexOf(MapPosition position) => ((position.Y + 1) * _width) + position.X + 1;

    private void Write(int index)
    {
        var hidden = (byte)Math.Round(_hidden[index] * 255);
        var unseen = (byte)Math.Round(_unseen[index] * 255);
        if (_bytes[index * 2] == hidden && _bytes[(index * 2) + 1] == unseen)
        {
            return;
        }

        (_bytes[index * 2], _bytes[(index * 2) + 1]) = (hidden, unseen);
        var (y, x) = Math.DivRem(index, _width);
        (_dirtyLeft, _dirtyRight) = (Math.Min(_dirtyLeft, x), Math.Max(_dirtyRight, x));
        (_dirtyTop, _dirtyBottom) = (Math.Min(_dirtyTop, y), Math.Max(_dirtyBottom, y));
    }

    private void WriteAll()
    {
        for (var index = 0; index < _hidden.Length; index++)
        {
            Write(index);
        }
    }

    private void Upload()
    {
        _stale = false;
        if (_dirtyRight >= _dirtyLeft)
        {
            _image.SetData(_width, _height, false, Image.Format.Rg8, _bytes);
            _texture.Update(_image);
            _reach.Update(_bytes, _dirtyLeft, _dirtyTop, _dirtyRight, _dirtyBottom);
            (_dirtyLeft, _dirtyTop, _dirtyRight, _dirtyBottom) = (int.MaxValue, int.MaxValue, -1, -1);
            _reachImage.SetData(_width, _height, false, Image.Format.Rg8, _reach.Rg);
            _reachTexture.Update(_reachImage);
        }
    }
}
