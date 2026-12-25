using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>
/// The "Resize map" window (EDIT-8, ADR-250), a box over the whole editor: a new width and height (the presets first) with a
/// nine-point anchor, or a shift of everything by some tiles. When objects, heroes, event cells or the Grail would end up off the
/// map, the window lists them and asks before they are removed in the same undo step. Escape or "Cancel" closes it with nothing changed.
/// </summary>
public partial class ResizeWindow : Control
{
    /// <summary>How many of the things that would leave the map are listed by name; the rest are counted.</summary>
    private const int Listed = 12;

    private static readonly string[] AnchorTexts = ["↖", "↑", "↗", "←", "•", "→", "↙", "↓", "↘"];

    private static readonly string[] AnchorTips =
    [
        Texts.Key("editor.resize.stays-top-left"), Texts.Key("editor.resize.stays-top"), Texts.Key("editor.resize.stays-top-right"),
        Texts.Key("editor.resize.stays-left"), Texts.Key("editor.resize.stays-middle"), Texts.Key("editor.resize.stays-right"),
        Texts.Key("editor.resize.stays-bottom-left"), Texts.Key("editor.resize.stays-bottom"), Texts.Key("editor.resize.stays-bottom-right"),
    ];

    /// <summary>What the question before things are removed says of a change: its title (with the new size) and its button.</summary>
    private sealed record Question(string Title, string Remove);

    private static readonly Question Cropping = new(Texts.Key("editor.resize.crop-to"), Texts.Key("editor.resize.crop-remove"));
    private static readonly Question Resizing = new(Texts.Key("editor.resize.resize-to"), Texts.Key("editor.resize.resize-remove"));
    private static readonly Question Shifting = new(Texts.Key("editor.resize.shift-to"), Texts.Key("editor.resize.shift-remove"));

    private MapEditorSession _editor = null!;
    private Action<string> _say = _ => { };
    private VBoxContainer _rows = null!;
    private ResizeAnchor _anchor = ResizeAnchor.TopLeft;

    /// <summary>Opens the window on its fields.</summary>
    public void Bind(MapEditorSession editor, Action<string> say)
    {
        (_editor, _say) = (editor, say);
        _rows = EditorOverlay.Build(this);
        ShowFields();
    }

    /// <summary>
    /// Crop to the selection, without the fields: runs at once when nothing would be lost, else opens the window on its question.
    /// Returns the window when it has to be shown (the caller adds it to the tree first), null when the crop was made or refused.
    /// </summary>
    public static ResizeWindow? Crop(MapEditorSession editor, Action<string> say)
    {
        var check = editor.CheckCrop();
        if (check.Result != EditResult.Ok)
        {
            say(check.Result == EditResult.InvalidTarget
                ? Texts.Line("editor.resize.select-first")
                : Texts.Line("editor.resize.too-small", ("least", MapSizes.MinDimension)));
            return null;
        }

        if (!check.LosesThings)
        {
            Done(editor.Crop(), check, say);
            return null;
        }

        var window = new ResizeWindow { Name = "Resize" };
        (window._editor, window._say) = (editor, say);
        window._rows = EditorOverlay.Build(window);
        window.Ask(check, Cropping, () => editor.Crop(), back: null);
        return window;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetViewport()?.SetInputAsHandled();
            EditorOverlay.Close(this);
        }
    }

    private static void Done(EditResult result, ResizeCheck check, Action<string> say)
    {
        var removed = check.Objects.Count + check.Heroes.Count;
        say(result != EditResult.Ok ? Texts.Line("common.refused", ("reason", result))
            : check.IsNoChange ? Texts.Line("editor.resize.no-change")
            : removed == 0 ? Texts.Line("editor.resize.done", ("width", check.Width), ("height", check.Height))
                : Texts.Plural("editor.resize.done-removed", removed, ("width", check.Width), ("height", check.Height)));
    }

    private void ShowFields()
    {
        Clear();
        var map = _editor.Scenario.Map;
        _rows.AddChild(new Label { Text = Texts.Key("editor.resize.title"), HorizontalAlignment = HorizontalAlignment.Center });
        _rows.AddChild(new Label { Text = Texts.Line("editor.resize.now", ("width", map.Width), ("height", map.Height)) });

        var width = Spin(MapSizes.MinDimension, MapSizes.MaxDimension, map.Width);
        var height = Spin(MapSizes.MinDimension, MapSizes.MaxDimension, map.Height);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Section);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        _rows.AddChild(grid);
        grid.AddChild(new Label { Text = Texts.Key("editor.resize.width") });
        grid.AddChild(width);
        grid.AddChild(new Label { Text = Texts.Key("editor.resize.height") });
        grid.AddChild(height);

        var presets = new HBoxContainer();
        _rows.AddChild(presets);
        presets.AddChild(new Label { Text = Texts.Key("editor.resize.square") });
        foreach (var size in MapSizes.Standard)
        {
            Button(presets, size.ToString(System.Globalization.CultureInfo.InvariantCulture), () => (width.Value, height.Value) = (size, size), 0)
                .TooltipText = Texts.Line("editor.resize.square-tip", ("size", size));
        }

        // Where the map as it is now sits in the resized one: ground is added or cut on the other sides.
        var anchorRow = new HBoxContainer();
        _rows.AddChild(anchorRow);
        anchorRow.AddChild(new Label { Text = Texts.Key("editor.resize.stays-at"), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var anchors = new GridContainer { Columns = 3 };
        anchorRow.AddChild(anchors);
        var group = new ButtonGroup();
        for (var i = 0; i < AnchorTexts.Length; i++)
        {
            var anchor = (ResizeAnchor)i;
            var button = new Button
            {
                Text = AnchorTexts[i], ToggleMode = true, ButtonGroup = group, ButtonPressed = anchor == _anchor,
                CustomMinimumSize = UiSizes.Size(34, 30), TooltipText = AnchorTips[i],
            };
            button.Pressed += () => _anchor = anchor;
            anchors.AddChild(button);
        }

        var message = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(380) };
        var resize = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _rows.AddChild(resize);
        Button(resize, Texts.Line("editor.resize.resize"), () =>
        {
            width.Apply(); // a number typed but not yet entered counts
            height.Apply();
            var (w, h, anchor) = ((int)width.Value, (int)height.Value, _anchor);
            Try(_editor.CheckResize(w, h, anchor), Resizing, () => _editor.Resize(w, h, anchor), message);
        });

        // The width has the focus, all of it selected: typing a number replaces it, Tab goes on to the height.
        width.GetLineEdit().CallDeferred(Control.MethodName.GrabFocus);
        width.GetLineEdit().CallDeferred(LineEdit.MethodName.SelectAll);
        height.GetLineEdit().SelectAllOnFocus = true;

        _rows.AddChild(new HSeparator());
        var shift = new HBoxContainer();
        _rows.AddChild(shift);
        var dx = Spin(1 - map.Width, map.Width - 1, 0);
        var dy = Spin(1 - map.Height, map.Height - 1, 0);
        dx.TooltipText = Texts.Key("editor.resize.right-tip");
        dy.TooltipText = Texts.Key("editor.resize.down-tip");
        shift.AddChild(new Label { Text = Texts.Key("editor.resize.shift-by") });
        shift.AddChild(dx);
        shift.AddChild(dy);
        Button(shift, Texts.Line("editor.resize.shift"), () =>
        {
            dx.Apply();
            dy.Apply();
            var (x, y) = ((int)dx.Value, (int)dy.Value);
            Try(_editor.CheckShift(x, y), Shifting, () => _editor.Shift(x, y), message);
        });

        _rows.AddChild(message);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _rows.AddChild(buttons);
        Button(buttons, Texts.Line("common.cancel"), () => EditorOverlay.Close(this));
    }

    /// <summary>Runs the change when nothing would be lost, asks first when something would, and says why when it is refused.</summary>
    private void Try(ResizeCheck check, Question words, Func<EditResult> run, Label message)
    {
        if (check.Result != EditResult.Ok)
        {
            message.Text = Texts.Line("common.refused", ("reason", check.Result));
        }
        else if (check.LosesThings)
        {
            Ask(check, words, run, ShowFields);
        }
        else if (EditorOverlay.Close(this))
        {
            Done(run(), check, _say);
        }
    }

    /// <summary>The question before things are removed: what would leave the map, then "Remove and …" or back (cancel when there are no fields to go back to).</summary>
    private void Ask(ResizeCheck check, Question words, Func<EditResult> run, Action? back)
    {
        Clear();
        _rows.AddChild(new Label { Text = Texts.Line(words.Title, ("width", check.Width), ("height", check.Height)),
            HorizontalAlignment = HorizontalAlignment.Center });
        _rows.AddChild(new Label
        {
            Text = Texts.Key("editor.resize.would-be-lost"),
            AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth),
        });

        var lines = check.Heroes.Select(h => Texts.Line("editor.resize.hero-at", ("hero", h.Name), ("x", h.Position.X), ("y", h.Position.Y)))
            .Concat(check.Objects.Select(o => Texts.Line("editor.resize.object-at", ("object", o.Definition.Name), ("x", o.Position.X), ("y", o.Position.Y))))
            .ToList();
        var list = new ItemList { CustomMinimumSize = UiSizes.Size(420, 220), FocusMode = FocusModeEnum.None };
        _rows.AddChild(list);
        foreach (var line in lines.Take(Listed))
        {
            list.AddItem(line, selectable: false);
        }

        if (lines.Count > Listed)
        {
            list.AddItem(Texts.Plural("editor.resize.more-lost", lines.Count - Listed), selectable: false);
        }

        if (check.EventCells > 0)
        {
            list.AddItem(Texts.Plural("editor.resize.event-cells", check.EventCells), selectable: false);
        }

        if (check.LosesGrail)
        {
            list.AddItem(Texts.Line("editor.resize.grail-lost"), selectable: false);
        }

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _rows.AddChild(buttons);
        Button(buttons, Texts.Line(words.Remove), () =>
        {
            if (EditorOverlay.Close(this))
            {
                Done(run(), check, _say);
            }
        }, 160).CallDeferred(Control.MethodName.GrabFocus);
        if (back is not null)
        {
            Button(buttons, Texts.Line("common.back"), back);
        }

        Button(buttons, Texts.Line("common.cancel"), () => EditorOverlay.Close(this));
    }

    private void Clear()
    {
        foreach (var child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static SpinBox Spin(int min, int max, int value) =>
        new() { MinValue = min, MaxValue = max, Value = value, Rounded = true, CustomMinimumSize = UiSizes.Width(UiSizes.NumberFieldWidth) };

    private static Button Button(Container parent, string text, Action pressed, int width = 110)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 0) };
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }
}
