using EternalWars.Godot.UI.Editor.Inspector;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// What was typed or picked in a panel's fields and not applied yet, by a key the panel gives each field. A panel that is rebuilt after
/// every edit of the map (an undo step made in any panel, or on the map) shows it again in the rebuilt field, so an edit made elsewhere
/// does not cost the typing. A field the next rebuild does not build again loses its entry, and so does one set back to what it showed.
/// </summary>
internal sealed class TypedFields
{
    private readonly Dictionary<string, object> _typed = [];
    private readonly HashSet<string> _kept = [];

    /// <summary>The panel is about to build its fields again.</summary>
    public void BeginRebuild() => _kept.Clear();

    /// <summary>The panel has built its fields: the entries of fields it did not build are dropped.</summary>
    public void EndRebuild()
    {
        foreach (var key in _typed.Keys.Where(k => !_kept.Contains(k)).ToList())
        {
            _typed.Remove(key);
        }
    }

    /// <summary>The field's value was applied (or thrown away): the next rebuild shows what the map holds.</summary>
    public void Forget(string key) => _typed.Remove(key);

    /// <summary>
    /// Shows in <paramref name="field"/> (a line or text field, a spin box, a tick box, a drop-down list or a picture picker) what was typed
    /// there under <paramref name="key"/> before the rebuild, and keeps what is typed from now on. Call it once the field holds what the
    /// map says, before its own handlers are connected.
    /// </summary>
    public void Keep(string key, Control field)
    {
        _kept.Add(key);
        var typed = _typed.GetValueOrDefault(key);
        switch (field)
        {
            case LineEdit line:
                var lineShown = line.Text;
                line.Text = typed as string ?? lineShown;
                line.TextChanged += text => Note(key, text, text == lineShown);
                break;
            case TextEdit text:
                var textShown = text.Text;
                text.Text = typed as string ?? textShown;
                text.TextChanged += () => Note(key, text.Text, text.Text == textShown);
                break;
            case SpinBox spin:
                var spinShown = spin.Value;
                spin.Value = typed as double? ?? spinShown;
                spin.ValueChanged += value => Note(key, value, value == spinShown);
                break;
            case PicturePicker picker:
                var pickerShown = picker.Value();
                picker.Select(typed as string ?? pickerShown);
                picker.Picked += picked => Note(key, picked, picked == pickerShown);
                break;
            case OptionButton option:
                var optionShown = option.Selected;
                option.Selected = typed as int? ?? optionShown;
                option.ItemSelected += index => Note(key, (int)index, index == optionShown);
                break;
            case BaseButton { ToggleMode: true } toggle:
                var toggleShown = toggle.ButtonPressed;
                toggle.ButtonPressed = typed as bool? ?? toggleShown;
                toggle.Toggled += on => Note(key, on, on == toggleShown);
                break;
            default:
                throw new ArgumentException($"{field.GetType().Name} is not a field whose typing can be kept.", nameof(field));
        }
    }

    /// <summary>
    /// <see cref="Keep"/> for every field under <paramref name="roots"/>, in tree order (a form with nothing behind it on the map). The keys
    /// carry the number of fields, so a form that comes back with other fields (a player added to its list) starts empty.
    /// </summary>
    public void KeepAll(string prefix, IEnumerable<Node> roots)
    {
        var fields = roots.SelectMany(Fields).ToList();
        for (var i = 0; i < fields.Count; i++)
        {
            Keep($"{prefix}{fields.Count}:{i}", fields[i]);
        }
    }

    /// <summary>What was typed under <paramref name="key"/>, or null; the entry stays over this rebuild. For a field the panel fills itself.</summary>
    public object? Typed(string key)
    {
        _kept.Add(key);
        return _typed.GetValueOrDefault(key);
    }

    /// <summary>The field of <paramref name="key"/> now holds <paramref name="value"/>: typing, unless it is what the field showed.</summary>
    public void Note(string key, object value, bool asShown)
    {
        if (asShown)
        {
            _typed.Remove(key);
        }
        else
        {
            _typed[key] = value;
        }
    }

    private static IEnumerable<Control> Fields(Node node)
    {
        if (node is LineEdit or TextEdit or SpinBox or PicturePicker or OptionButton or BaseButton { ToggleMode: true })
        {
            return [(Control)node];
        }

        return node.GetChildren().SelectMany(Fields);
    }
}
