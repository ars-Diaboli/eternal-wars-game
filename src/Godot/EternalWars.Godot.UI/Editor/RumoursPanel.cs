using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The map settings window's Rumours tab (ADR-257): the map's rumours, one a line, which the game's taverns tell one a week in turn. "Apply
/// rumours" sets them as one undoable rules edit; blank lines are left out.
/// </summary>
public partial class RumoursPanel : VBoxContainer
{
    private readonly TextEdit _text = new()
    {
        PlaceholderText = Texts.Key("editor.rumours.example"),
        WrapMode = TextEdit.LineWrappingMode.Boundary,
        CustomMinimumSize = UiSizes.Height(320),
        SizeFlagsVertical = SizeFlags.ExpandFill,
    };

    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private MapEditorSession _editor = null!;

    /// <summary>The text last shown from the map: a refresh keeps lines typed over it and not applied yet.</summary>
    private string _shown = "";

    public void Bind(MapEditorSession editor)
    {
        _editor = editor;
        AddChild(new Label
        {
            Text = Texts.Line("editor.rumours.tip", ("most", ScenarioRules.MaxRumours), ("length", ScenarioRules.RumourLength)),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        AddChild(_text);
        var apply = new Button { Text = Texts.Key("editor.rumours.apply"), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        apply.Pressed += Apply;
        AddChild(apply);
        AddChild(_status);
        Refresh();
        new RefreshScheduler(this, Refresh).OnlyWhileShown().On<ScenarioRulesChanged>(editor.Events).On<UndoHistoryChanged>(editor.Events);
    }

    /// <summary>The rumours the text holds: its lines, trimmed, without the blank ones.</summary>
    public static IReadOnlyList<string> Lines(string text) =>
        [.. text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)];

    private void Apply()
    {
        var rumours = Lines(_text.Text);
        if (rumours.SequenceEqual(_editor.Scenario.Rules.Rumours))
        {
            _text.Text = _shown; // only blank lines or spaces changed
            return;
        }

        var before = _shown;
        _shown = _text.Text; // the refresh after the edit then shows the applied lines
        var result = _editor.Map.SetRules(_editor.Scenario.Rules with { Rumours = rumours });
        if (result == EditResult.Ok)
        {
            return; // the refresh shows the count
        }

        _shown = before; // refused: the typed lines stay until applied

        _status.Text = result == EditResult.InvalidValue
            ? Texts.Line("editor.rumours.too-many", ("most", ScenarioRules.MaxRumours), ("length", ScenarioRules.RumourLength))
            : GeneralSettingsPanel.RulesRefusal(result);
    }

    private void Refresh()
    {
        var rumours = _editor.Scenario.Rules.Rumours;
        var text = string.Join('\n', rumours);
        if (!_text.HasFocus() && _text.Text == _shown)
        {
            _text.Text = text;
        }

        _shown = text;

        _status.Text = rumours.Count switch
        {
            0 => Texts.Line("editor.rumours.none"),
            1 => Texts.Plural("editor.rumours.count", 1),
            _ => Texts.Plural("editor.rumours.count", rumours.Count),
        };
    }
}
