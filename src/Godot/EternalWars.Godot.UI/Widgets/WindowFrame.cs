using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A window's frame (ADR-294, ADR-310): the shader's opaque frame with the faction's accent on its rim, a title in the heading face over a
/// divider, an optional "×" that raises
/// <see cref="CloseRequested"/>, and the <see cref="Content"/> box below; a <see cref="Side"/> column may stand on the left over the window's
/// whole height, the title and the content beside it (the recruitment window's creatures, ADR-516). The town screen's windows and the dialogs
/// are built in it; the frame does not place itself.
/// </summary>
public partial class WindowFrame : PanelContainer
{
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.TitleLabel, VerticalAlignment = VerticalAlignment.Center };
    private readonly HBoxContainer _header = new();
    private readonly HBoxContainer _row = new();
    private Button? _close;
    private Control? _side;

    public WindowFrame(string title, Color? accent = null, bool closable = true)
    {
        Accent = accent ?? UiTheme.BorderBright;
        _row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(_row);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", UiSpacing.Row);
        _row.AddChild(box);
        _title.Text = title;
        _header.AddChild(_title);
        box.AddChild(_header);

        if (closable)
        {
            _close = _header.AddCloseButton(() => CloseRequested?.Invoke());
        }

        box.AddChild(new HSeparator());

        Content.SizeFlagsVertical = SizeFlags.ExpandFill;
        box.AddChild(Content);
    }

    /// <summary>The "×" was pressed.</summary>
    public event Action? CloseRequested;

    /// <summary>The window's body.</summary>
    public VBoxContainer Content { get; } = new();

    /// <summary>
    /// The column on the left over the window's whole height, a divider between it and the title and content; null for none. Setting it frees
    /// the one there was.
    /// </summary>
    public Control? Side
    {
        get => _side;
        set
        {
            if (_side?.GetParent() is { } old) // the column with its divider
            {
                _row.RemoveChild(old);
                old.QueueFree();
            }

            _side = value;
            if (value is not null)
            {
                var column = new HBoxContainer();
                column.AddThemeConstantOverride("separation", UiSpacing.Gap);
                column.AddChild(value);
                column.AddChild(new VSeparator());
                _row.AddChild(column);
                _row.MoveChild(column, 0);
            }
        }
    }

    /// <summary>The title row: the title, then controls added after it (before the "×").</summary>
    public HBoxContainer Header => _header;

    public string Title
    {
        get => _title.Text;
        set => _title.Text = value;
    }

    /// <summary>The colour the frame's rim takes: the faction's accent (<see cref="UiFrames.Accent"/>); the default leaves it grey.</summary>
    public Color Accent
    {
        get;
        set
        {
            field = value;
            var tint = value == UiTheme.BorderBright ? (Color?)null : value;
            AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, UiSpacing.ScreenPadding, tint: tint, flat: UiFrames.Window(value)));
        }
    }

    /// <summary>Adds <paramref name="control"/> to the title row, before the "×".</summary>
    public void AddToHeader(Control control)
    {
        _header.AddChild(control);
        if (_close is not null)
        {
            if (control.SizeFlagsHorizontal.HasFlag(SizeFlags.Expand))
            {
                _header.GetChild<Control>(_close.GetIndex() - 1).Hide(); // this control fills the spacer's role
            }

            _header.MoveChild(control, _close.GetIndex() - 1); // before the spacer and the ×
        }
    }
}
