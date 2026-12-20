using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// The window mode setting on the screen (ADR-186, ADR-672): windowed, or Godot's borderless fullscreen at the screen's own size (not exclusive).
/// Alt+Enter switches it in the game and the map editor.
/// </summary>
public static class WindowModes
{
    private static readonly Vector2I MinWindowSize = new(64, InterfaceSettings.MinWindowHeight);
    private static readonly Vector2I MaxWindowSize = new(32768, InterfaceSettings.MaxWindowHeight);

    /// <summary>Shows the window as <paramref name="mode"/> says and constrains windowed sizes to 720–2560 pixels high.</summary>
    public static void Apply(WindowMode mode, Window window)
    {
        window.MinSize = MinWindowSize;
        window.MaxSize = MaxWindowSize;
        var wanted = mode == WindowMode.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        var current = DisplayServer.WindowGetMode();
        var fullscreen = current is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        if (fullscreen != (wanted == DisplayServer.WindowMode.Fullscreen))
        {
            DisplayServer.WindowSetMode(wanted);
        }

        if (mode == WindowMode.Windowed)
        {
            var size = window.Size;
            var bounded = new Vector2I(
                Math.Clamp(size.X, MinWindowSize.X, MaxWindowSize.X),
                Math.Clamp(size.Y, MinWindowSize.Y, MaxWindowSize.Y));
            if (size != bounded)
            {
                window.Size = bounded;
            }
        }
    }

    /// <summary>Alt+Enter (either Enter key), pressed now.</summary>
    public static bool IsToggleKey(InputEvent @event) =>
        @event is InputEventKey { Pressed: true, Echo: false, AltPressed: true, Keycode: Key.Enter or Key.KpEnter };
}
