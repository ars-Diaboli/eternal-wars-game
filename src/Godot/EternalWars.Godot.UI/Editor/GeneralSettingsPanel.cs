using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The map settings window's General tab (EDIT-1, ADR-256): the map's name and description, its difficulty (what a game with "Map default"
/// complexity counts as in the ranking, ADR-101), the hero limit per player (ADR-068), the arena switch (ADR-097, ARN-2: the map becomes
/// one battle and its victory and loss conditions count for nothing) and the tournament switch (ADR-366: the two players build up apart,
/// then one battle decides; it fixes the hero limit at 1, the players' own limits too, and hides the arena switch, and the Victory and loss
/// tab greys out). Every change is an
/// undoable <see cref="MapEditorSession"/> edit.
/// </summary>
public partial class GeneralSettingsPanel : VBoxContainer
{
    /// <summary>The "not set" item's id: -1 would make Godot number the item itself, and the row would then show nothing selected.</summary>
    private const int DifficultyNotSet = 1000;

    private readonly LineEdit _name = new();
    private readonly TextEdit _description = new() { CustomMinimumSize = UiSizes.Height(90), WrapMode = TextEdit.LineWrappingMode.Boundary };
    private readonly OptionButton _difficulty = new() { TooltipText = Texts.Key("editor.general-settings.difficulty-tip") };
    private readonly SpinBox _maxHeroes = new() { MinValue = 1, MaxValue = ScenarioRules.HeroLimit, Step = 1, Format = Texts.Line("number.heroes", ("value", "%d")) };

    private readonly CheckBox _arena = new()
    {
        Text = Texts.Key("editor.general-settings.arena"),
        TooltipText = Texts.Key("editor.general-settings.arena-tip"),
    };

    private readonly CheckBox _tournament = new()
    {
        Text = Texts.Key("editor.general-settings.tournament"),
        TooltipText = Texts.Key("editor.general-settings.tournament-tip"),
    };

    private readonly Label _status = new();
    private MapEditorSession _editor = null!;

    public void Bind(MapEditorSession editor)
    {
        _editor = editor;
        AddChild(new Label { Text = Texts.Key("editor.general-settings.name") });
        AddChild(_name);
        AddChild(new Label { Text = Texts.Key("editor.general-settings.description") });
        AddChild(_description);
        var apply = new Button { Text = Texts.Key("editor.general-settings.apply") };
        apply.Pressed += () => _editor.Map.SetProperties(_name.Text.Trim(), _description.Text);
        AddChild(apply);
        AddChild(new HSeparator());

        _difficulty.AddItem(Texts.Line("editor.general-settings.difficulty-not-set"), DifficultyNotSet);
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            _difficulty.AddItem(Texts.Line("editor.general-settings.difficulty", ("level", level)), (int)level);
        }

        _difficulty.ItemSelected += index => Change(r => r with
        {
            Difficulty = _difficulty.GetItemId((int)index) is var id and not DifficultyNotSet ? (Difficulty)id : null,
        });
        AddChild(_difficulty);
        _maxHeroes.ValueChanged += v => Change(r => r with { MaxHeroes = (int)v });
        AddChild(_maxHeroes);
        _arena.Toggled += on => Change(r => r with { Arena = on });
        AddChild(_arena);
        _tournament.Toggled += on => Show(_editor.Map.SetTournament(on));
        AddChild(_tournament);
        AddChild(_status);

        Refresh();
        new RefreshScheduler(this, Refresh).OnlyWhileShown().On<ScenarioRulesChanged>(editor.Events).On<UndoHistoryChanged>(editor.Events);
    }

    private void Refresh()
    {
        var scenario = _editor.Scenario;
        if (!_name.HasFocus())
        {
            _name.Text = scenario.Map.Name;
        }

        if (!_description.HasFocus())
        {
            _description.Text = scenario.Map.Description;
        }

        var rules = scenario.Rules;
        _difficulty.Selected = _difficulty.GetItemIndex(rules.Difficulty is { } difficulty ? (int)difficulty : DifficultyNotSet);
        _maxHeroes.SetValueNoSignal(rules.MaxHeroes);
        _maxHeroes.Editable = !rules.Tournament;
        _maxHeroes.TooltipText = rules.Tournament ? Texts.Key("editor.general-settings.tournament-one-hero") : "";
        _arena.SetPressedNoSignal(rules.Arena);
        _arena.Visible = !rules.Tournament || rules.Arena; // a loaded map with both shows the arena that Problems names
        _tournament.SetPressedNoSignal(rules.Tournament);
    }

    private void Change(Func<ScenarioRules, ScenarioRules> change) => Show(_editor.Map.SetRules(change(_editor.Scenario.Rules)));

    private void Show(EditResult result)
    {
        _status.Text = RulesRefusal(result);
        if (result != EditResult.Ok)
        {
            Refresh();
        }
    }

    /// <summary>What the settings tabs show for a rules edit's result: empty for Ok, else why it was refused.</summary>
    internal static string RulesRefusal(EditResult result) => result switch
    {
        EditResult.Ok => "",
        EditResult.HeroLimit => Texts.Line("editor.general-settings.too-many-heroes"),
        _ => result.Name(),
    };
}
