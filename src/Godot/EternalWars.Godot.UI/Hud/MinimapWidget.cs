using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// Minimap of the shown level through the context's viewer (<see cref="Minimap.Build"/>): unexplored black,
/// terrain colours, objects as cells in their owner's colour, towns and heroes as small pictograms over them (<see cref="Minimap.Pictograms"/>,
/// ADR-309). Clicking reports the tile. The tiles are an image, one pixel each. The cells are kept change by change (<see cref="MinimapLayer"/>):
/// the events of a frame are noted and read once at its end, and only the pixels of the cells they reach are written again (a hero's step
/// writes its two cells, painted terrain the painted tiles', ADR-278); a new viewer or level, and the editor's <see cref="Refresh"/>, build it
/// whole.
/// The map editor (ADR-261) also has it follow a drag (<see cref="DragMoves"/>), draw the view's frame (<see cref="ViewFrame"/>) and show
/// the other level faintly through the shown one (<see cref="GhostOtherLevel"/>).
/// </summary>
public partial class MinimapWidget : Control
{
    private static readonly Color Unexplored = new(0.03f, 0.03f, 0.04f);
    private MapViewContext _context = null!;
    private MinimapLayer? _layer;
    private MinimapLayer? _ghostLayer;
    private Image? _image;
    private ImageTexture? _texture;
    private IReadOnlyList<MinimapPictogram> _pictograms = [];
    private RefreshScheduler? _update;
    private bool _whole = true;
    private readonly List<int> _changed = [];
    private bool _ghost;
    private bool _dragging;

    /// <summary>The frame's corners as drawn, and as read last (no array of its own per read); whether there is one.</summary>
    private readonly Vector2[] _frame = new Vector2[4];
    private readonly Vector2[] _frameRead = new Vector2[4];
    private readonly Vector2[] _outline = new Vector2[5];
    private bool _hasFrame;
    private bool _framePending;
    private readonly Callable _readFrame;

    /// <summary>How much of the other level's colour a cell shows with <see cref="GhostOtherLevel"/>.</summary>
    private const float GhostShare = AdventureMapView.GhostShare;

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
                QueueRedraw();
            }
        }
    }

    private float _cellPixels = 6f;

    public event Action<MapPosition>? TileClicked;

    /// <summary>A drag with the left button reports every tile it passes, as clicks do (the editor moves its view along).</summary>
    public bool DragMoves { get; set; }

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
        TextureFilter = TextureFilterEnum.Nearest;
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
        Follow<KnownObjectsChanged>();
        Follow<SightChanged>();
        Follow<HeroMoved>();
        Follow<HeroTeleported>();
        Follow<HeroDefeated>();
        Follow<HeroDismissed>();
        Follow<HeroPlaced>();
        Follow<HeroRemoved>();
        Follow<MapObjectPlaced>();
        Follow<MapObjectRemoved>();
        Follow<MapObjectMoved>();
        Follow<MapObjectChanged>();
        Follow<MineOwnerChanged>();
        Follow<DwellingOwnerChanged>();
        Follow<ProviderOwnerChanged>();
        Follow<GarrisonOwnerChanged>();
        Follow<TownOwnerChanged>();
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
        if (_texture is null)
        {
            return;
        }

        DrawTextureRect(_texture, new Rect2(Vector2.Zero, CustomMinimumSize), tile: false);
        foreach (var pictogram in _pictograms)
        {
            DrawPictogram(pictogram);
        }

        if (_hasFrame)
        {
            // Drawn inside the map's square: a corner past the map's edge is held at it.
            var size = CustomMinimumSize;
            for (var i = 0; i < _frame.Length; i++)
            {
                _outline[i] = ((_frame[i] + (Vector2.One * 0.5f)) * CellPixels).Clamp(Vector2.Zero, size);
            }

            _outline[^1] = _outline[0];
            DrawPolyline(_outline, Colors.White, 1.5f);
        }
    }

    /// <summary>The side of a pictogram in pixels: a few cells, never too small to tell apart.</summary>
    private float PictogramSide => Math.Clamp(CellPixels * 2.5f, 9f, 18f);

    /// <summary>A town as a little keep with three merlons, a hero as a pennant on its pole; in the owner's colour with a dark outline.</summary>
    private void DrawPictogram(MinimapPictogram pictogram)
    {
        var centre = (new Vector2((float)pictogram.X, (float)pictogram.Y) + (Vector2.One * 0.5f)) * CellPixels;
        var side = PictogramSide;
        var colour = pictogram.Owner is { } owner ? Palette.ForPlayer(_context.State, owner) : Palette.Neutral;
        var outline = new Color(0, 0, 0, 0.85f);
        var corner = centre - (Vector2.One * side / 2);
        if (pictogram.Kind == MinimapPictogramKind.Town)
        {
            var merlon = side / 5;
            Vector2[] keep =
            [
                corner + new Vector2(0, side), corner + new Vector2(0, 0), corner + new Vector2(merlon, 0), corner + new Vector2(merlon, merlon),
                corner + new Vector2(2 * merlon, merlon), corner + new Vector2(2 * merlon, 0), corner + new Vector2(3 * merlon, 0),
                corner + new Vector2(3 * merlon, merlon), corner + new Vector2(4 * merlon, merlon), corner + new Vector2(4 * merlon, 0),
                corner + new Vector2(side, 0), corner + new Vector2(side, side),
            ];
            DrawColoredPolygon(keep, colour);
            DrawPolyline([.. keep, keep[0]], outline, 1f);
            return;
        }

        var pole = corner.X + (side * 0.25f);
        Vector2[] pennant = [new(pole, corner.Y), new(corner.X + side, corner.Y + (side * 0.3f)), new(pole, corner.Y + (side * 0.6f))];
        DrawLine(new Vector2(pole, corner.Y), new Vector2(pole, corner.Y + side), outline, 2f);
        DrawColoredPolygon(pennant, colour);
        DrawPolyline([.. pennant, pennant[0]], outline, 1f);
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
                _dragging = button.Pressed && DragMoves;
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
        var tile = new MapPosition((int)Math.Floor(at.X / CellPixels), (int)Math.Floor(at.Y / CellPixels), _context.Level);
        if (_context.State.Map.Contains(tile))
        {
            TileClicked?.Invoke(tile);
        }
    }

    private Color ColorOf(MinimapCell cell) =>
        !cell.Explored ? Unexplored
        : cell.Marker == MinimapMarker.None ? Palette.ForTerrain(cell.Terrain)
        : cell.Owner is { } owner ? Palette.ForPlayer(_context.State, owner)
        : cell.Marker == MinimapMarker.Object ? Palette.Neutral.Darkened(0.3f)
        : Palette.Neutral;

    /// <summary>The changes noted this frame: the pixels of the cells they reach are written again, and the picture goes up once.</summary>
    private void Update()
    {
        var map = _context.State.Map;
        if (_whole || _layer is null || _image is null || _image.GetWidth() != map.Width || _image.GetHeight() != map.Height
            || _layer.Cells.Count != map.Width * map.Height)
        {
            Rebuild();
            return;
        }

        _changed.Clear();
        var pictograms = _layer.Apply(_changed);
        _ghostLayer?.Apply(_changed);
        foreach (var index in _changed)
        {
            WritePixel(index, map.Width);
        }

        if (_changed.Count > 0)
        {
            _texture!.Update(_image);
        }

        if (pictograms || _changed.Count > 0)
        {
            _pictograms = _layer.Pictograms;
            QueueRedraw();
        }
    }

    /// <summary>A cell's pixel: its colour, and with the ghost the other level's mixed in.</summary>
    private void WritePixel(int index, int width)
    {
        var colour = ColorOf(_layer!.Cells[index]);
        _image!.SetPixel(index % width, index / width, _ghostLayer is null ? colour : colour.Lerp(ColorOf(_ghostLayer.Cells[index]), GhostShare));
    }

    /// <summary>Built whole for the viewer and level shown now; only the pixels whose cells differ from before are written again.</summary>
    private void Rebuild()
    {
        _whole = false;
        var map = _context.State.Map;
        var (old, oldGhost) = (_layer, _ghostLayer);
        _layer = new MinimapLayer(_context.State, _context.Viewer, _context.Level);
        _ghostLayer = _ghost && map.Levels > 1 ? new MinimapLayer(_context.State, _context.Viewer, _context.Level == 0 ? 1 : 0) : null;
        var (cells, ghost) = (_layer.Cells, _ghostLayer?.Cells);

        // A ghosted pixel is its cell and the other level's: written again when either changed, and all of them when the ghost comes or goes.
        var fresh = _image is null || _image.GetWidth() != map.Width || _image.GetHeight() != map.Height || old is null || cells.Count != old.Cells.Count
            || (ghost is null) != (oldGhost is null);
        if (fresh)
        {
            _image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgba8);
        }

        for (var i = 0; i < cells.Count; i++)
        {
            if (fresh || cells[i] != old!.Cells[i] || (ghost is not null && ghost[i] != oldGhost!.Cells[i]))
            {
                WritePixel(i, map.Width);
            }
        }

        _pictograms = _layer.Pictograms;
        if (_texture is null || fresh)
        {
            _texture = ImageTexture.CreateFromImage(_image);
        }
        else
        {
            _texture.Update(_image);
        }

        QueueRedraw();
    }
}

/// <summary>Fills the four corners of the view's frame on the minimap, in tiles; false when there is none (<see cref="MinimapWidget.ViewFrame"/>).</summary>
public delegate bool ViewFrameSource(Span<Vector2> corners);
