using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Info;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The right-click information window (ADR-118, UI-3; ADR-154): one <see cref="InfoSheet"/> in a panel beside the pointer, above every screen.
/// A right click opens it; holding the button and letting go closes it again (read while held), a quick click leaves it open until the next
/// click or key. A left click that closes it does nothing else; a right click goes on to open the next window. On the controller Y opens the
/// focused control's window beside it and closes it again (ADR-460). <see cref="Detailed"/> is the "Detailed tooltips" setting the sheets are built
/// with. The app adds one; controls reach it through <see cref="InfoWindowExtensions.WithInfo{T}"/>.
/// </summary>
public partial class InfoWindow : CanvasLayer
{
    /// <summary>A right button held at least this long closes the window when it is let go.</summary>
    private const double HoldSeconds = 0.3;

    private const float Width = 440;

    /// <summary>A stat's icon in a line of numbers.</summary>
    private const int StatIconSize = 22;

    private readonly PanelContainer _panel = new();
    private readonly Label _title = new();
    private readonly Label _kind = new() { Modulate = new Color(0.75f, 0.75f, 0.8f) };
    private readonly VBoxContainer _lines = new();
    private double _shownFor; // in the frames' own time, so a recorded run's slow frames do not turn a click into a hold

    /// <summary>The window in the tree, if any.</summary>
    public static InfoWindow? Current { get; private set; }

    /// <summary>The "Detailed tooltips" setting: the sheets add their formulas and numbers.</summary>
    public bool Detailed { get; set; }

    /// <summary>The sheet shown, if the window is open.</summary>
    public InfoSheet? Shown { get; private set; }

    public InfoWindow()
    {
        Layer = 50;
        _panel.UseOpaqueBackground();
        _panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        var box = new VBoxContainer();
        _panel.AddChild(box);
        _title.AddThemeFontSizeOverride("font_size", UiFonts.PanelTitleSize);
        box.AddChild(_title);
        box.AddChild(_kind);
        box.AddChild(new HSeparator());
        box.AddChild(_lines);
        _panel.Visible = false;
        AddChild(_panel);
    }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    /// <summary>Shows <paramref name="sheet"/> beside <paramref name="at"/> (the pointer when null), kept on the screen.</summary>
    public void Open(InfoSheet sheet, Vector2? at = null)
    {
        Shown = sheet;
        _title.Text = sheet.Title;
        _kind.Text = sheet.Kind;
        // out now, so the panel's size is the new sheet's
        _lines.ClearChildren(detach: true);

        foreach (var line in sheet.Lines)
        {
            // a line of numbers shows each stat as its icon (ADR-435)
            _lines.AddChild(HeroIcons.StatLine(line, StatIconSize) is { } stats
                ? stats
                : new Label { Text = line, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Width, 0) });
        }

        _panel.Visible = true;
        _shownFor = 0;
        var pointer = at ?? _panel.GetViewport().GetMousePosition();
        Place(pointer);
        Callable.From(() => Place(pointer)).CallDeferred(); // the wrapped labels know their height a frame later
    }

    internal void OpenBeside(InfoSheet sheet, Control control)
    {
        var rect = control.GetGlobalRect();
        var side = rect.GetCenter().X < control.GetViewportRect().Size.X / 2 ? rect.End.X : rect.Position.X;
        Open(sheet, new Vector2(side, rect.GetCenter().Y));
    }

    public void Close()
    {
        Shown = null;
        _panel.Visible = false;
    }

    private void Place(Vector2 pointer)
    {
        _panel.Size = Vector2.Zero; // shrink to the content
        var screen = _panel.GetViewportRect().Size;
        var size = _panel.GetCombinedMinimumSize();
        var x = pointer.X + 16 + size.X > screen.X ? pointer.X - 16 - size.X : pointer.X + 16;
        var y = Math.Clamp(pointer.Y - (size.Y / 2), UiSpacing.ScreenEdge, Math.Max(UiSpacing.ScreenEdge, screen.Y - size.Y - UiSpacing.ScreenEdge));
        _panel.Position = new Vector2(Math.Clamp(x, UiSpacing.ScreenEdge, Math.Max(UiSpacing.ScreenEdge, screen.X - size.X - UiSpacing.ScreenEdge)), y);
    }

    public override void _Process(double delta)
    {
        if (Shown is not null)
        {
            _shownFor += delta;
        }
    }

    public override void _Input(InputEvent @event)
    {
        // The controller's Y (ADR-407, ADR-460): the focused control's window, or the open one closed.
        if (@event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Y })
        {
            if (Shown is not null)
            {
                Close();
                GetViewport().SetInputAsHandled();
            }
            else if (GetViewport().GuiGetFocusOwner() is { } focused && InfoWindowExtensions.SheetOf(focused, Detailed) is { } sheet)
            {
                OpenBeside(sheet, focused);
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (Shown is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right } when _shownFor >= HoldSeconds:
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Middle }:
            case InputEventKey { Pressed: true, Keycode: Key.Escape }:
                Close();
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
            case InputEventKey { Pressed: true }:
                Close(); // another right click goes on to open the next window
                break;
        }
    }
}

/// <summary>
/// Gives a control its information window (ADR-154): a right click opens it, and so does the controller's Y while the control has the focus
/// (<see cref="SheetOf"/>, ADR-460).
/// </summary>
public static class InfoWindowExtensions
{
    private static readonly ConditionalWeakTable<Control, Func<bool, InfoSheet?>> Sheets = new();

    /// <summary>
    /// The sheet of <paramref name="control"/> or the nearest control round it that has one (built with the "Detailed tooltips" setting), for
    /// the controller's Y on the focused control; null when none has one.
    /// </summary>
    public static InfoSheet? SheetOf(Control control, bool detailed)
    {
        for (Node? node = control; node is Control at; node = at.GetParent())
        {
            if (Sheets.TryGetValue(at, out var sheet))
            {
                return sheet(detailed);
            }
        }

        return null;
    }

    /// <summary>
    /// Names <paramref name="control"/>'s sheet for the controller's Y alone, where the control opens its window on a right click itself (an
    /// army slot, which also opens it on a double click).
    /// </summary>
    public static T WithFocusInfo<T>(this T control, Func<bool, InfoSheet?> sheet) where T : Control
    {
        Sheets.AddOrUpdate(control, sheet);
        return control;
    }

    /// <summary>
    /// A right click on the control opens <paramref name="sheet"/>'s window (built with the "Detailed tooltips" setting; null shows nothing).
    /// A label is made to take the click.
    /// </summary>
    public static T WithInfo<T>(this T control, Func<bool, InfoSheet?> sheet) where T : Control
    {
        if (control.MouseFilter == Control.MouseFilterEnum.Ignore)
        {
            control.MouseFilter = Control.MouseFilterEnum.Stop;
        }

        control.WithFocusInfo(sheet);
        control.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && InfoWindow.Current is { } window && sheet(window.Detailed) is { } shown)
            {
                window.OpenBeside(shown, control);
                control.AcceptEvent();
            }
        };
        return control;
    }
}
