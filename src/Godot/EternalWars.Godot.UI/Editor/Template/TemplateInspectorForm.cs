using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The rows the template editor's inspectors are made of, each labelled and applying at once: spin boxes, lists, tick boxes, grids of tick
/// boxes and texts, under headings. While <see cref="Clear"/> takes the rows out, a field losing the focus does not apply its text.
/// </summary>
internal sealed class TemplateInspectorForm(VBoxContainer box)
{
    private const int LabelWidth = 150;

    /// <summary>Where the rows go.</summary>
    public VBoxContainer Box => box;

    /// <summary>The inspector is being rebuilt: a field that loses the focus as it goes does not apply its text.</summary>
    public bool Rebuilding { get; private set; }

    /// <summary>Takes every row out, applying no field's text.</summary>
    public void Clear()
    {
        Rebuilding = true;
        try
        {
            box.ClearChildren(detach: true);
        }
        finally
        {
            Rebuilding = false;
        }
    }

    /// <summary>A labelled row to put controls in.</summary>
    public HBoxContainer Row(string label) => box.AddRow(label, labelWidth: LabelWidth);

    public void Heading(string text) => box.AddChild(new Label { Text = text, Modulate = UiTheme.TextCaution });

    public void Spin(string label, double value, double min, double max, Action<int> changed, double step = 1, string tooltip = "")
    {
        var spin = new SpinBox { MinValue = min, MaxValue = max, Step = step, Value = value, TooltipText = tooltip, CustomMinimumSize = UiSizes.Width(UiSizes.NumberFieldWidth) };
        spin.ValueChanged += v =>
        {
            if (!Rebuilding) // a SpinBox applies its typed text when it loses the focus, as the inspector is rebuilt too
            {
                changed((int)v);
            }
        };
        Row(label).AddChild(spin);
    }

    /// <summary>What a choice is called: what <paramref name="name"/> says, else an enum's value by its name in the text table, anything else as it is.</summary>
    private static string NameOf<T>(T value, Func<T, string>? name) =>
        name?.Invoke(value) ?? (value is Enum named ? EnumNames.Of(Texts.Catalog, Texts.Language, named) : value?.ToString() ?? "");

    /// <summary>A labelled list of <paramref name="values"/>; <paramref name="icon"/> gives an item its icon (null: none).</summary>
    public void Choice<T>(
        string label, IReadOnlyList<T> values, T current, Action<T> changed, Func<T, string>? name = null, Func<T, UiIcon?>? icon = null)
    {
        var option = new OptionButton();
        foreach (var value in values)
        {
            var text = NameOf(value, name);
            if (icon?.Invoke(value) is { } own && UiIcons.Get(own) is { } texture)
            {
                option.AddIconItem(texture, text);
            }
            else
            {
                option.AddItem(text);
            }
        }

        option.Select(Math.Max(0, values.ToList().IndexOf(current)));
        option.ItemSelected += i => changed(values[(int)i]);
        Row(label).AddChild(option);
    }

    public void Check(string label, bool value, Action<bool> changed, string tooltip = "")
    {
        var check = new CheckBox { ButtonPressed = value, TooltipText = tooltip };
        check.Toggled += on => changed(on);
        Row(label).AddChild(check);
    }

    /// <summary>
    /// A labelled grid of tick boxes, one per value; a tick or an untick gives the ticked values, in the order of <paramref name="values"/>
    /// (the pickers of terrains, town types, factions and road mines).
    /// </summary>
    public void Ticks<T>(string label, IReadOnlyList<T> values, IEnumerable<T> ticked, Action<IReadOnlyList<T>> changed, Func<T, string>? name = null, int columns = 3)
    {
        var on = ticked.ToHashSet();
        var grid = new GridContainer { Columns = columns };
        var boxes = new List<(T Value, CheckBox Box)>();
        foreach (var value in values)
        {
            var tick = new CheckBox { Text = NameOf(value, name), ButtonPressed = on.Contains(value) };
            if (value is string townType)
            {
                tick.WithCrest(townType); // a faction with its crest (ADR-281); no crest for anything else
            }

            tick.Toggled += _ => changed([.. boxes.Where(b => b.Box.ButtonPressed).Select(b => b.Value)]);
            boxes.Add((value, tick));
            grid.AddChild(tick);
        }

        Row(label).AddChild(grid);
    }

    /// <summary>A labelled text, applied when submitted or when it loses the focus; a <paramref name="multiline"/> one only then.</summary>
    public void Text(string label, string value, Action<string> submitted, bool multiline = false)
    {
        if (multiline)
        {
            var edit = new TextEdit { Text = value, CustomMinimumSize = UiSizes.Size(270, 70), WrapMode = TextEdit.LineWrappingMode.Boundary };
            edit.FocusExited += () =>
            {
                if (!Rebuilding)
                {
                    submitted(edit.Text);
                }
            };
            Row(label).AddChild(edit);
            return;
        }

        var line = new LineEdit { Text = value, CustomMinimumSize = UiSizes.Width(220) };
        line.TextSubmitted += text => submitted(text);
        line.FocusExited += () =>
        {
            if (!Rebuilding)
            {
                submitted(line.Text);
            }
        };
        Row(label).AddChild(line);
    }
}
