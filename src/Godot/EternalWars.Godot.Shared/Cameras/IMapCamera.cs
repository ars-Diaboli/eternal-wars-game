using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>A camera over the adventure map, as the minimap draws its frame: where the ground lies under a point of the screen, and word when it moves.</summary>
public interface IMapCamera
{
    /// <summary>The point of the ground plane under <paramref name="screen"/>, a point of the viewport; null where the view looks past it.</summary>
    Vector3? GroundAt(Vector2 screen);

    /// <summary>The camera moved, turned or zoomed (raised as it happens, maybe several times a frame).</summary>
    event Action? Moved;
}
