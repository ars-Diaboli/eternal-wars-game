using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Temporary views of the current player's map. Keep rendering and the game clock running, with map commands locked out.</summary>
public partial class MapCapture : Node
{
    private readonly Dictionary<(PlayerId? Viewer, int Level, Key Slot), AdventureView> _bookmarks = [];
    private AdventureWorldView _world = null!;
    private StrategyCamera _camera = null!;
    private MapViewContext _context = null!;
    private Func<bool> _blocked = null!;
    private Action<string> _report = null!;
    private Action<string, Action<System.IO.Stream>> _write = null!;
    private AdventureView? _return;
    private uint _canvas;
    private Input.MouseModeEnum _mouse;
    private bool _saving;
    private bool _quick;
    private string? _message;

    public void Bind(AdventureWorldView world, StrategyCamera camera, MapViewContext context, Func<bool> blocked, Action<string> report,
        Action<string, Action<System.IO.Stream>> write)
    {
        _write = write;
        (_world, _camera, _context, _blocked, _report) = (world, camera, context, blocked, report);
        SetProcess(false);
        this.WhileInTree(
            () => { context.ViewerChanged += Cancel; context.LevelChanged += CancelLevel; },
            () => { context.ViewerChanged -= Cancel; context.LevelChanged -= CancelLevel; });
        this.SubscribeWhileInTree<TurnStarted>(context.Events, _ => Cancel());
        this.SubscribeWhileInTree<DecisionRequested>(context.Events, _ =>
        {
            if (context.Choosing) Cancel();
        });
    }

    private bool Blocked() => !_camera.Current || !_world.IsVisibleInTree() || _context.Choosing || _blocked();

    public override void _Process(double delta)
    {
        if (Blocked()) Cancel();
    }

    public override void _ExitTree()
    {
        if (_return.HasValue)
        {
            if (_saving) RenderingServer.FramePostDraw -= SaveFrame;
            RestoreControls();
        }
    }

    public override void _Input(InputEvent input)
    {
        var active = _return.HasValue;
        var key = input is InputEventKey { Pressed: true, Echo: false } pressed ? pressed.Keycode : Key.None;
        if (!active && key is not (Key.F7 or Key.F8 or Key.F11 or Key.F12)) return;
        if (Blocked() || (!active && GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit))
        {
            Cancel();
            return;
        }

        // Consume before GUI dispatch. Invisible HUD buttons must not receive clicks or shortcuts.
        GetViewport().SetInputAsHandled();
        if (key == Key.Escape || (active && (key == Key.F8 && _camera.Cinematic || key == Key.F11 && !_camera.Cinematic)))
        {
            Close();
            return;
        }

        if (!active) Open();
        Handle(input, key, active);
    }

    private void Open()
    {
        _return = _camera.View;
        _canvas = GetViewport().CanvasCullMask;
        _mouse = Input.MouseMode;
        GetViewport().CanvasCullMask = 0;
        Input.MouseMode = Input.MouseModeEnum.Hidden;
        _world.CleanView(true);
        _camera.Show(_return.Value);
        SetProcess(true);
    }

    private void Handle(InputEvent input, Key key, bool active)
    {
        switch (key)
        {
            case Key.F7:
                _camera.FlyOver();
                break;
            case Key.F8:
                _camera.FrameCinematic();
                break;
            case Key.F11:
                if (active && _return is { } original) _camera.Show(original);
                break;
            case Key.F12 when !_saving:
                _quick = !active;
                _saving = true;
                RenderingServer.FramePostDraw += SaveFrame;
                break;
            case >= Key.Key1 and <= Key.Key9:
                var slot = (_context.Viewer, _context.Level, key);
                if (input is InputEventKey { CtrlPressed: true }) _bookmarks[slot] = _camera.View;
                else if (_bookmarks.TryGetValue(slot, out var saved)) _camera.Show(saved);
                break;
            default:
                if (input is InputEventMouseButton { Pressed: true } button)
                {
                    if (button.ButtonIndex == MouseButton.WheelUp) _camera.Zoom(1);
                    if (button.ButtonIndex == MouseButton.WheelDown) _camera.Zoom(-1);
                }

                break;
        }
    }

    private void SaveFrame()
    {
        RenderingServer.FramePostDraw -= SaveFrame;
        _saving = false;
        if (Blocked())
        {
            Cancel();
            return;
        }

        var folder = ProjectSettings.GlobalizePath("user://screenshots");
        var path = System.IO.Path.Combine(folder, $"EternalWars-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
        try
        {
            System.IO.Directory.CreateDirectory(folder);
            using var image = GetViewport().GetTexture().GetImage();
            var png = image.SavePngToBuffer();
            if (png.Length == 0) throw new System.IO.IOException(Error.FileCantWrite.ToString());
            _write(path, stream => stream.Write(png));
            _message = Texts.Line("capture.saved", ("path", path));
        }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
        {
            _message = Texts.Line("capture.failed", ("folder", folder), ("error", error.Message));
            Close();
            return;
        }

        if (_quick) Close();
    }

    private void Cancel()
    {
        _message = null;
        Close();
    }

    private void CancelLevel()
    {
        if (_return is not { } view) return;
        _return = view with { Focus = new Vector3(view.Focus.X, -_context.Level * MapSpace.LevelSpacing, view.Focus.Z), Lift = 0 };
        Cancel();
    }

    private void Close()
    {
        if (_return is not { } view) return;
        if (_saving) RenderingServer.FramePostDraw -= SaveFrame;
        _saving = false;
        RestoreControls();
        _world.CleanView(false);
        _camera.Show(view);
        _camera.IgnoreHeldKeys();
        if (_message is { } text) _report(text);
        _message = null;
    }

    private void RestoreControls()
    {
        SetProcess(false);
        GetViewport().CanvasCullMask = _canvas;
        Input.MouseMode = _mouse;
        _return = null;
    }
}
