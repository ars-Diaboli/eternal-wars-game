using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>One read-only snapshot beside its source. Hold to peek, click to inspect, or pin while using other controls (ADR-685).</summary>
public partial class InfoWindow : CanvasLayer
{
    private const double HoldSeconds = 0.3;
    private const int StatIconSize = 22;
    private readonly PanelContainer _panel = new() { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.HeadingLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _kind = new() { ThemeTypeVariation = UiTheme.QuietLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly VBoxContainer _lines = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly Button _pin = new() { ToggleMode = true, FocusMode = Control.FocusModeEnum.None };
    private readonly Label _hint = new() { ThemeTypeVariation = UiTheme.QuietLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private Control? _source;
    private Vector2 _point;
    private double _shownFor;

    public static InfoWindow? Current { get; private set; }
    public bool Detailed { get; set; }
    public InfoSheet? Shown { get; private set; }

    public InfoWindow()
    {
        Layer = 50;
        _panel.UseOpaqueBackground();
        var box = new VBoxContainer { CustomMinimumSize = UiSizes.Width(440) };
        _panel.AddChild(box);
        var header = new HBoxContainer();
        var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        names.AddChild(_title);
        names.AddChild(_kind);
        header.AddChild(names);
        _pin.Toggled += pinned => _pin.Text = pinned ? Texts.Key("info.pinned") : Texts.Key("info.pin");
        _pin.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        header.AddChild(_pin);
        var close = Screens.CloseButton(Close);
        close.FocusMode = Control.FocusModeEnum.None;
        header.AddChild(close);
        box.AddChild(header);
        box.AddChild(new HSeparator());
        _scroll.AddChild(_lines);
        box.AddChild(_scroll);
        box.AddChild(new HSeparator());
        _hint.AddThemeFontSizeOverride("font_size", UiFonts.CompactBodySize);
        box.AddChild(_hint);
        AddChild(_panel);
        _lines.MinimumSizeChanged += Place;
        _panel.MinimumSizeChanged += Place;
    }

    public override void _EnterTree()
    {
        Current = this;
        GetViewport().SizeChanged += Place;
    }

    public override void _ExitTree()
    {
        Close();
        GetViewport().SizeChanged -= Place;
        if (Current == this)
        {
            Current = null;
        }
    }

    /// <summary>World picks have a screen point. UI controls supply their whole rectangle instead.</summary>
    public void Open(InfoSheet sheet, Vector2 at) => ShowSheet(sheet, at, null);

    internal void OpenBeside(InfoSheet sheet, Control control) => ShowSheet(sheet, default, control);

    private void ShowSheet(InfoSheet sheet, Vector2 point, Control? source)
    {
        Close();
        _point = point;
        _source = source;
        if (source is not null)
        {
            source.TreeExiting += Close;
            source.VisibilityChanged += Close;
            source.ItemRectChanged += Place;
        }

        _title.Text = sheet.Title;
        _kind.Text = sheet.Kind;
        _pin.SetPressedNoSignal(false);
        _pin.Text = Texts.Key("info.pin");
        _hint.Text = Texts.Key("info.hint");
        _scroll.ScrollVertical = 0;
        _lines.ClearChildren(detach: true);
        foreach (var line in sheet.Lines)
        {
            _lines.AddChild(HeroIcons.StatLine(line, StatIconSize)
                ?? new Label { Text = line.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }

        Shown = sheet;
        _shownFor = 0;
        _panel.Visible = true;
        Place();
    }

    public void Close()
    {
        if (_source is { } source && IsInstanceValid(source))
        {
            source.TreeExiting -= Close;
            source.VisibilityChanged -= Close;
            source.ItemRectChanged -= Place;
        }

        _source = null;
        Shown = null;
        _panel.Visible = false;
    }

    private void Place()
    {
        if (Shown is null)
        {
            return;
        }

        var screen = _panel.GetViewportRect().Size - new Vector2(0, StatusBar.Height);
        _scroll.CustomMinimumSize = UiSizes.Height(Math.Min(_lines.GetCombinedMinimumSize().Y, screen.Y * 0.65f));
        _panel.ResetSize();
        var rect = _source is null ? new Rect2(_point, Vector2.Zero)
            : _source.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, _source.Size);
        var size = _panel.Size;
        const int edge = UiSpacing.ScreenEdge;
        var right = rect.End.X + UiSpacing.Gap;
        var left = rect.Position.X - UiSpacing.Gap - size.X;
        var x = right + size.X <= screen.X - edge ? right : left;
        var y = rect.GetCenter().Y - size.Y / 2;
        if (x < edge)
        {
            // A wide control may leave no room on either side. Use the larger vertical gap.
            x = rect.GetCenter().X - size.X / 2;
            y = rect.GetCenter().Y < screen.Y / 2 ? rect.End.Y + UiSpacing.Gap : rect.Position.Y - size.Y - UiSpacing.Gap;
        }

        _panel.Position = new Vector2(Math.Clamp(x, edge, Math.Max(edge, screen.X - size.X - edge)),
            Math.Clamp(y, edge, Math.Max(edge, screen.Y - size.Y - edge)));
    }

    public override void _Process(double delta)
    {
        if (Shown is not null && _shownFor < HoldSeconds)
        {
            _shownFor += delta;
            if (_shownFor >= HoldSeconds && Input.IsMouseButtonPressed(MouseButton.Right))
            {
                _hint.Text = Texts.Key("info.hold");
            }
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Y })
        {
            if (Shown is not null)
            {
                Close();
                GetViewport().SetInputAsHandled();
            }
            else if (GetViewport().GuiGetFocusOwner() is { } focused && InfoWindowExtensions.Inspect(focused))
            {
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
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right } when _shownFor >= HoldSeconds && !_pin.ButtonPressed:
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Middle } click
                when !_pin.ButtonPressed && !_panel.GetGlobalRect().HasPoint(click.Position):
            case InputEventKey { Pressed: true, Keycode: Key.Escape }:
            case InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B }:
                Close();
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
            case InputEventKey { Pressed: true } when !_pin.ButtonPressed:
                Close();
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

    internal static bool Inspect(Control control)
    {
        if (InfoWindow.Current is not { } window || SheetOf(control, window.Detailed) is not { } sheet)
        {
            return false;
        }

        window.OpenBeside(sheet, control);
        return true;
    }

    internal static bool Registered(Control control) => Sheets.TryGetValue(control, out _);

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
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && Inspect(control))
            {
                control.AcceptEvent();
            }
        };
        return control;
    }
}
