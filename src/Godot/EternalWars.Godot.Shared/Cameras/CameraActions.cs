using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>Apps supply defaults. Existing InputMap entries take precedence.</summary>
public static class CameraActions
{
    public const string LeftTurn = "camera_leftturn";
    public const string RightTurn = "camera_rightturn";
    public const string Left = "camera_left";
    public const string Right = "camera_right";
    public const string Forward = "camera_forward";
    public const string Back = "camera_back";
    public const string Modifier = "camera_modifier";
    public const string ZoomIn = "camera_zoomin";
    public const string ZoomOut = "camera_zoomout";
    public const string Grab = "camera_grab";

    public static void InstallDefaults()
    {
        Bind(LeftTurn, new InputEventKey { Keycode = Key.Q });
        Bind(RightTurn, new InputEventKey { Keycode = Key.E });
        Bind(Left, new InputEventKey { Keycode = Key.A });
        Bind(Right, new InputEventKey { Keycode = Key.D });
        Bind(Forward, new InputEventKey { Keycode = Key.W });
        Bind(Back, new InputEventKey { Keycode = Key.S });
        Bind(Modifier, new InputEventKey { Keycode = Key.Ctrl });
        Bind(ZoomIn, new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp });
        Bind(ZoomOut, new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown });
        Bind(Grab, new InputEventMouseButton { ButtonIndex = MouseButton.Middle });
    }

    private static void Bind(string action, InputEvent input)
    {
        if (!InputMap.HasAction(action))
        {
            InputMap.AddAction(action);
            InputMap.ActionAddEvent(action, input);
        }
    }

    internal static int Zoom(InputEvent input) => input.IsActionPressed(ZoomIn) ? -1 : input.IsActionPressed(ZoomOut) ? 1 : 0;
}
