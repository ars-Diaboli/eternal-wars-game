using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// Draws the cursor <see cref="GameCursors"/> shows as a picture over everything, where the last mouse event put the pointer: Movie Maker's
/// frames hold no system cursor, so a smoke run that checks a cursor (its badge: the days, a shot's factor, ADR-553) adds one with
/// <c>--show-cursor</c>. Not for play: the system cursor is the one a player sees.
/// </summary>
public partial class CursorMirror : CanvasLayer
{
    private readonly TextureRect _picture = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Vector2 _pointer;

    public CursorMirror()
    {
        Layer = 128; // above every screen and window
        AddChild(_picture);
    }

    public override void _EnterTree()
    {
        GameCursors.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => GameCursors.Changed -= Refresh;

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
        {
            _pointer = mouse.Position;
            Place();
        }
    }

    private void Refresh()
    {
        _picture.Texture = GameCursors.Current?.Image;
        Place();
    }

    private void Place() => _picture.Position = _pointer - (GameCursors.Current?.Hotspot ?? Vector2.Zero);
}
