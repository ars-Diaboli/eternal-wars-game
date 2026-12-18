using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// Shared game and editor chart. Events update the viewer's <see cref="MinimapLayer"/> once per frame.
/// The ground, camera outline and strategic symbols draw separately so dragging only redraws the frame.
/// The game and editor follow a drag (<see cref="WorldPointSelected"/>) and draw the camera's frame (<see cref="ViewFrame"/>).
/// The editor (ADR-261) can also show the other level faintly through the shown one (<see cref="GhostOtherLevel"/>).
/// </summary>
public partial class MinimapWidget : Control
{
    private MapViewContext _context = null!;
    private MinimapLayer? _layer;
    private MinimapLayer? _ghostLayer;
    private readonly MinimapChart _chart = new();
    private readonly MinimapSymbols _symbols = new();
    private IReadOnlyCollection<HeroId> _selected = [];
    private RefreshScheduler? _update;
    private bool _whole = true;
    private readonly List<int> _changed = [];
    private bool _ghost;
    private bool _dragging;

    /// <summary>The frame's corners as drawn, and as read last (no array of its own per read); whether there is one.</summary>
    private readonly Vector2[] _frame = new Vector2[4];
    private readonly Vector2[] _frameRead = new Vector2[4];
    private readonly Vector2[] _outline = new Vector2[MinimapFrame.MaxCorners + 1];
    private readonly Vector2[] _accent = new Vector2[3];
    private bool _hasFrame;
    private bool _framePending;
    private readonly Callable _readFrame;

    public void ShowSelected(IReadOnlyCollection<HeroId> heroes)
    {
        _selected = heroes;
        ShowSymbols();
    }

    private void ShowSymbols()
    {
        if (_layer is not null)
        {
            _symbols.ShowMarkers(_layer.Pictograms, _selected, CellPixels, CustomMinimumSize);
        }
    }

    /// <summary>Size of one tile in pixels; a change after <see cref="Bind"/> resizes the widget.</summary>
    public float CellPixels
    {
        get => _cellPixels;
        set
        {
            _cellPixels = value;
            if (_context is not null)
            {
                CustomMinimumSize = new Vector2(_context.State.Map.Width, _context.State.Map.Height) * value;
                _chart.Size = CustomMinimumSize;
                ShowSymbols();
                QueueRedraw();
            }
        }
    }

    private float _cellPixels = 6f;

    /// <summary>The exact point on the shown level's base under the pointer on left press and throughout a drag.</summary>
    public event Action<Vector3>? WorldPointSelected;

    /// <summary>
    /// When set: fills the four corners of what the camera shows, in tiles (a tile's centre at its whole numbers), drawn as an outline, and returns
    /// true; false draws none. Read when <see cref="RefreshFrame"/> says the view moved (once a frame however often), and when the minimap
    /// shows again; never every frame.
    /// </summary>
    public ViewFrameSource? ViewFrame
    {
        get => _viewFrame;
        set
        {
            _viewFrame = value;
            RefreshFrame();
        }
    }

    private ViewFrameSource? _viewFrame;

    /// <summary>On a map of two levels, the other level shows faintly through the shown one.</summary>
    public bool GhostOtherLevel
    {
        get => _ghost;
        set
        {
            _ghost = value;
            Refresh();
        }
    }

    public MinimapWidget() => _readFrame = Callable.From(ReadFrame);

    /// <summary>Builds it whole at the end of the frame: for changes no event of its own tells (the editor calls it after every edit).</summary>
    public void Refresh()
    {
        _whole = true;
        _update?.Request();
    }

    /// <summary>The view moved: its frame is read again at the end of the frame.</summary>
    public void RefreshFrame()
    {
        if (_framePending || _viewFrame is null)
        {
            return;
        }

        _framePending = true;
        _readFrame.CallDeferred(); // one callable for good: nothing made per move
    }

    /// <summary>The frame follows <paramref name="camera"/>: read again when it moves and when the window's size changes, while the minimap is in the tree.</summary>
    public void FollowCamera(IMapCamera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        Viewport? viewport = null;
        this.WhileInTree(
            () =>
            {
                camera.Moved += RefreshFrame;
                viewport = GetViewport();
                viewport.SizeChanged += RefreshFrame;
                RefreshFrame();
            },
            () =>
            {
                camera.Moved -= RefreshFrame;
                if (viewport is not null && IsInstanceValid(viewport))
                {
                    viewport.SizeChanged -= RefreshFrame;
                }
            });
    }

    /// <summary>
    /// The ground under the corners of <paramref name="screen"/> (a rectangle of the viewport), clockwise from its top left, in tiles, into
    /// <paramref name="corners"/>: a <see cref="ViewFrame"/>. False when a corner looks past the ground.
    /// </summary>
    public static bool FrameUnder(IMapCamera camera, Rect2 screen, Span<Vector2> corners)
    {
        ArgumentNullException.ThrowIfNull(camera);
        for (var i = 0; i < 4; i++)
        {
            var point = i switch
            {
                0 => screen.Position,
                1 => new Vector2(screen.End.X, screen.Position.Y),
                2 => screen.End,
                _ => new Vector2(screen.Position.X, screen.End.Y),
            };
            if (camera.GroundAt(point) is not { } ground)
            {
                return false;
            }

            corners[i] = new Vector2(ground.X, ground.Z) / MapSpace.TileSize;
        }

        return true;
    }

    public void Bind(MapViewContext context)
    {
        _context = context;
        var map = context.State.Map;
        CustomMinimumSize = new Vector2(map.Width, map.Height) * CellPixels;
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        AddChild(_chart);
        _chart.Bind();
        _chart.Size = CustomMinimumSize;
        AddChild(_symbols);
        _symbols.Bind(context.State);
        Rebuild();

        _update = new RefreshScheduler(this, Update);
        this.WhileInTree(
            () =>
            {
                context.ViewerChanged += Refresh;
                context.LevelChanged += Refresh;
            },
            () =>
            {
                context.ViewerChanged -= Refresh;
                context.LevelChanged -= Refresh;
            });

        // What MinimapLayer.Events lists: noted as they come, read once at the end of the frame.
        void Follow<TEvent>()
            where TEvent : IEvent => this.SubscribeWhileInTree<TEvent>(context.Events, e => Note(e));
        Follow<TilesRevealed>();
        Follow<TerrainPainted>();
        Follow<RoadsPainted>();
        Follow<RiversPainted>();
        Follow<GroundHeightsChanged>();
        Follow<KnownObjectsChanged>();
        Follow<SightChanged>();
        Follow<HeroMoved>();
        Follow<HeroTeleported>();
        Follow<HeroDefeated>();
        Follow<HeroDismissed>();
        Follow<HeroPlaced>();
        Follow<HeroRemoved>();
        Follow<HeroRepositioned>();
        Follow<HeroStatusGained>();
        Follow<HeroStatusesExpired>();
        Follow<HeroHired>();
        Follow<HeroFreed>();
        Follow<HeroEnteredGarrison>();
        Follow<HeroLeftGarrison>();
        Follow<MapEventHeroGiven>();
        Follow<MapObjectPlaced>();
        Follow<MapObjectRemoved>();
        Follow<MapObjectMoved>();
        Follow<MapObjectChanged>();
        Follow<ObjectOwnerChanged>();
    }

    private void Note(IEvent e)
    {
        if (_whole)
        {
            return; // built whole at the end of the frame anyway
        }

        _layer?.Note(e);
        _ghostLayer?.Note(e);
        _update?.Request();
    }

    /// <summary>Shown again: the view's frame is read, as it may have moved meanwhile.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && IsVisibleInTree())
        {
            RefreshFrame();
        }
    }

    public override void _Draw()
    {
        if (!_hasFrame)
        {
            return;
        }

        // Clip the projected edges as lines. Clamping corners separately tilts the frame near map borders.
        const float inset = 1.5f;
        var size = CustomMinimumSize - (Vector2.One * (2 * inset));
        if (size.X <= 0 || size.Y <= 0)
        {
            return;
        }

        Span<System.Numerics.Vector2> corners = stackalloc System.Numerics.Vector2[MinimapFrame.MaxCorners];
        for (var i = 0; i < _frame.Length; i++)
        {
            var p = ((_frame[i] + (Vector2.One * 0.5f)) * CellPixels) - (Vector2.One * inset);
            corners[i] = new(p.X, p.Y);
        }

        var count = MinimapFrame.Clip(corners, new(size.X, size.Y));
        if (count < 3)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            _outline[i] = new Vector2(corners[i].X + inset, corners[i].Y + inset);
        }

        _outline[count] = _outline[0];
        var edge = _outline.AsSpan(0, count + 1);
        DrawPolyline(edge, new Color(0.06f, 0.05f, 0.05f, 0.86f), 3f, true);
        DrawPolyline(edge, new Color(1f, 0.97f, 0.82f), 1.25f, true);
        for (var i = 0; i < count; i++)
        {
            _accent[1] = _outline[i];
            _accent[0] = Arm(_outline[(i + count - 1) % count]);
            _accent[2] = Arm(_outline[i + 1]);
            DrawPolyline(_accent, new Color(1f, 0.87f, 0.54f), 2.8f, true);
        }

        Vector2 Arm(Vector2 end) => _accent[1].MoveToward(end, Math.Min(7f, _accent[1].DistanceTo(end) * 0.28f));
    }

    /// <summary>The view's frame as <see cref="ViewFrame"/> gives it now, drawn again if it differs; while hidden it waits until shown.</summary>
    private void ReadFrame()
    {
        _framePending = false;
        if (!IsInstanceValid(this) || !IsInsideTree() || _viewFrame is null || !IsVisibleInTree())
        {
            return;
        }

        var has = _viewFrame(_frameRead);
        if (has != _hasFrame || (has && !_frameRead.AsSpan().SequenceEqual(_frame)))
        {
            _hasFrame = has;
            _frameRead.CopyTo(_frame.AsSpan());
            QueueRedraw();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _dragging = button.Pressed;
                if (button.Pressed)
                {
                    Report(button.Position);
                }

                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _dragging:
                if (!motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                {
                    _dragging = false; // let go outside the minimap
                    break;
                }

                Report(motion.Position);
                AcceptEvent();
                break;
        }
    }

    private void Report(Vector2 at)
    {
        var cell = at / CellPixels;
        var map = _context.State.Map;
        if (new Rect2(0, 0, map.Width, map.Height).HasPoint(cell))
        {
            // Invert the frame's half-cell offset so small drags also move the camera within a tile.
            WorldPointSelected?.Invoke(MapSpace.ToWorld(cell - (Vector2.One * 0.5f), _context.Level));
        }
    }

    private void Update()
    {
        if (_whole || _layer is null)
        {
            Rebuild();
            return;
        }

        _changed.Clear();
        var symbols = _layer.Pictograms;
        _layer.Apply(_changed);
        _ghostLayer?.Apply(_changed);
        if (_layer.GroundChanged || _ghostLayer?.GroundChanged == true)
        {
            _chart.Paint(_layer, _ghostLayer, _context.State.Map.Width, _changed);
        }

        if (!ReferenceEquals(symbols, _layer.Pictograms))
        {
            ShowSymbols();
        }
    }

    private void Rebuild()
    {
        _whole = false;
        var map = _context.State.Map;
        _changed.Clear();
        var ghost = _ghost && map.Levels > 1;
        var fresh = ghost != (_ghostLayer is not null);
        _layer = Layer(_layer, _context.Level);
        _ghostLayer = ghost ? Layer(_ghostLayer, _context.Level == 0 ? 1 : 0) : null;

        MinimapLayer Layer(MinimapLayer? previous, int level)
        {
            if (previous is not null && previous.TryRebuild(_context.State, _context.Viewer, level, _changed))
            {
                return previous;
            }

            fresh = true;
            return new MinimapLayer(_context.State, _context.Viewer, level);
        }

        _chart.Paint(_layer, _ghostLayer, map.Width, fresh ? null : _changed);
        ShowSymbols();
    }
}

/// <summary>Fills the four corners of the view's frame on the minimap, in tiles; false when there is none (<see cref="MinimapWidget.ViewFrame"/>).</summary>
public delegate bool ViewFrameSource(Span<Vector2> corners);
