using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The adventure HUD's minimap (ADR-309): the map's proportions, towns and heroes as pictograms, the camera's frame on it, sunk into the side
/// column (ADR-310) and at most a third of the screen's height (ADR-316); under it, on one line, the level caption ("Surface" or "Underground"
/// with its icon, on two-level maps; a click switches level), then the zoom buttons, which zoom the camera as the wheel does.
/// </summary>
internal sealed partial class AdventureMinimap : VBoxContainer
{
    /// <summary>The minimap's longer side at most, and at least however low the screen.</summary>
    private const float MinimapSide = 320, MinimapLeastSide = 140;

    /// <summary>The gap between the minimap's slot and the map in it: the slot's rim.</summary>
    private const int MinimapInset = 3;

    private StrategyCamera _camera = null!;
    private MinimapWidget _map = null!;

    public void ShowSelected(HeroId? hero) => _map.ShowSelected(hero is { } id ? [id] : []);

    public AdventureMinimap()
    {
        AddThemeConstantOverride("separation", UiSpacing.Cell);
    }

    /// <summary>The level caption (two-level maps); null on a one-level map.</summary>
    public Button? LevelCaption { get; private set; }

    /// <summary>
    /// Shows <paramref name="session"/>'s map through <paramref name="context"/>. Clicking or dragging centres
    /// <paramref name="camera"/> on the exact point under the pointer. The map shrinks with <paramref name="layout"/>'s height.
    /// </summary>
    public void Bind(GameSession session, MapViewContext context, StrategyCamera camera, AdventureHudLayout layout)
    {
        _camera = camera;
        var map = session.State.Map;
        _map = new MinimapWidget
        {
            CellPixels = MinimapSide / Math.Max(map.Width, map.Height), ClipContents = true, SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        };
        // Sunk into the column (ADR-310), the map filling the slot up to its rim.
        var framed = new PanelContainer { Name = "MinimapFrame", SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        UiFrames.Bevel(framed, BevelKind.Slot, padding: MinimapInset);
        framed.AddChild(_map);
        AddChild(framed);

        // At most a third of the screen's height for the minimap's panel (ADR-316): a lower screen shrinks the map, and the panel with it.
        void Fit()
        {
            var overhead = GetCombinedMinimumSize().Y - _map.CustomMinimumSize.Y + (2 * AdventureHudLayout.Margin);
            var side = Math.Clamp((layout.Size.Y / 3) - overhead, MinimapLeastSide, MinimapSide);
            var cell = side / Math.Max(map.Width, map.Height);
            if (Math.Abs(cell - _map.CellPixels) > 0.01f)
            {
                _map.CellPixels = cell;
            }
        }

        this.WhileInTree(() => layout.Resized += Fit, () => layout.Resized -= Fit);
        Ready += Fit;
        _map.Bind(context);
        _map.WorldPointSelected += camera.FocusOn;
        _map.ViewFrame = ViewFrame;
        _map.FollowCamera(camera);

        var caption = new HBoxContainer();
        caption.AddThemeConstantOverride("separation", UiSpacing.Cell);
        AddChild(caption);
        if (map.Levels > 1)
        {
            caption.AddChild(LevelButton(context, map.Levels));
        }
        else
        {
            caption.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        }

        caption.AddChild(ZoomButton(Texts.Key("hud.minimap.zoom-in"), UiIcon.ZoomIn, 1));
        caption.AddChild(ZoomButton(Texts.Key("hud.minimap.zoom-out"), UiIcon.ZoomOut, -1));
    }

    /// <summary>The level caption: the level shown, with its icon; a click switches to the next level.</summary>
    private Button LevelButton(MapViewContext context, int levels)
    {
        var level = new Button
        {
            FocusMode = FocusModeEnum.None, Flat = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = HorizontalAlignment.Left,
        };
        LevelCaption = level;
        void ShowLevel()
        {
            level.Text = MapLevels.Name(context.Level);
            level.TooltipText = AdventureHotkeys.Of(AdventureAction.SwitchLevel).Hint;
            level.Icon = UiIcons.Get(context.Level == 0 ? UiIcon.LevelSurface : UiIcon.LevelUnderground, UiIcons.StatusBarSize);
        }

        level.Rewritten(_ => ShowLevel());
        level.WhileInTree(() => context.LevelChanged += ShowLevel, () => context.LevelChanged -= ShowLevel);
        level.Pressed += () => context.SetLevel((context.Level + 1) % levels);
        return level;
    }

    /// <summary>A zoom button: the camera zooms by <paramref name="steps"/>, as the mouse wheel does.</summary>
    private Button ZoomButton(string text, UiIcon icon, int steps)
    {
        var zoom = new Button { Text = text, TooltipText = Texts.Key("hud.minimap.wheel"), FocusMode = FocusModeEnum.None }
            .WithIcon(icon, UiIcons.StatusBarSize);
        UiFrames.Bevel(zoom, BevelKind.Button);
        zoom.Pressed += () => _camera.Zoom(steps);
        return zoom;
    }

    /// <summary>The ground under the screen's corners, in tiles: the camera's frame on the minimap; none when a corner looks past the ground.</summary>
    private bool ViewFrame(Span<Vector2> frame) =>
        _camera.IsInsideTree() && _camera.Current
        && MinimapWidget.FrameUnder(_camera, new Rect2(Vector2.Zero, _camera.GetViewport().GetVisibleRect().Size), frame);
}
