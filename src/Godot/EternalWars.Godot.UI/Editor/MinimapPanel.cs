using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The editor's minimap (ADR-261), under the right region's tabs: the game's <see cref="MinimapWidget"/> of the shown level, fitted into a
/// square, with the camera's view outlined. A click or a drag on it moves the view there. On a map of two levels a box shows the other
/// level faintly through the shown one, here and in the map view (the view context's <see cref="MapViewContext.GhostOtherLevel"/>, ADR-287).
/// It is made again for every map and every new size of one.
/// </summary>
public partial class MinimapPanel : VBoxContainer
{
    /// <summary>The side of the square the map is fitted into, in pixels.</summary>
    public const float Side = 200f;

    private readonly MinimapWidget _minimap = new() { Name = "Minimap" };

    /// <summary>Centre the ground under the pointer in <paramref name="mapView"/> and outline the visible area.</summary>
    public void Bind(MapEditorSession editor, MapViewContext context, EditorCamera camera, Control mapView)
    {
        var map = editor.Scenario.Map;
        _minimap.CellPixels = Side / Math.Max(map.Width, map.Height);
        _minimap.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _minimap.WorldPointSelected += point =>
        {
            point.Y = MapSpace.GroundY(map, context.Level, point.X, point.Z);
            camera.Centre(point, mapView.GetGlobalRect());
        };
        _minimap.ViewFrame = frame => Frame(camera, mapView, frame);
        AddChild(UiIcons.IconLabel(UiIcon.Minimap, "Minimap"));
        AddChild(_minimap);
        _minimap.Bind(context);
        _minimap.FollowCamera(camera);
        _minimap.ShowSelected(editor.Selection.Heroes);
        this.SubscribeWhileInTree<SelectionChanged>(editor.Events, _ => _minimap.ShowSelected(editor.Selection.Heroes));

        // The view's frame is the map view's corners: it moves with them too.
        this.WhileInTree(
            () =>
            {
                mapView.ItemRectChanged += _minimap.RefreshFrame;
                mapView.VisibilityChanged += _minimap.RefreshFrame;
            },
            () =>
            {
                mapView.ItemRectChanged -= _minimap.RefreshFrame;
                mapView.VisibilityChanged -= _minimap.RefreshFrame;
            });

        _minimap.GhostOtherLevel = context.GhostOtherLevel;
        if (map.Levels > 1)
        {
            var ghost = new CheckBox
            {
                Text = "Ghost the other level", ButtonPressed = context.GhostOtherLevel,
                TooltipText = "The other level's terrain shows faintly through the shown one, here and on the map",
            };
            ghost.Toggled += on => context.GhostOtherLevel = on;
            AddChild(ghost);
            void Follow()
            {
                ghost.SetPressedNoSignal(context.GhostOtherLevel);
                _minimap.GhostOtherLevel = context.GhostOtherLevel;
            }

            this.WhileInTree(() => context.GhostOtherLevelChanged += Follow, () => context.GhostOtherLevelChanged -= Follow);
        }

        // Also cover bulk edits and undo operations that replace map data.
        this.SubscribeWhileInTree<UndoHistoryChanged>(editor.Events, _ => _minimap.Refresh());
    }

    /// <summary>The ground under the map view's corners, in tiles; none when a corner looks past the ground's plane.</summary>
    private static bool Frame(EditorCamera camera, Control mapView, Span<Vector2> frame) =>
        camera.IsInsideTree() && mapView.IsVisibleInTree() && MinimapWidget.FrameUnder(camera, mapView.GetGlobalRect(), frame);
}
