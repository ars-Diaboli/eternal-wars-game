using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The map settings window's Players tab: the player slots (name, human or computer by default, team, own hero limit, the factions it may take,
/// ADR-257; add a slot or remove the last one), whether the setup screen may change teams, and the team counts it must keep to (ADR-117).
/// </summary>
public partial class PlayersPanel : VBoxContainer
{
    private readonly GridContainer _rows = new() { Columns = 5 };
    private readonly Label _status = new();
    private readonly CheckBox _teamsLocked = new() { Text = Texts.Key("editor.players.teams-locked") };
    private readonly SpinBox _minTeams = new() { MinValue = 0, MaxValue = 8, Step = 1, TooltipText = Texts.Key("editor.players.fewest-teams") };
    private readonly SpinBox _maxTeams = new() { MinValue = 0, MaxValue = 8, Step = 1, TooltipText = Texts.Key("editor.players.most-teams") };
    private readonly List<PlayerRow> _built = [];
    private MapEditorSession _editor = null!;

    public void Bind(MapEditorSession editor)
    {
        _editor = editor;
        AddChild(_rows);
        _rows.AddChild(new Label { Text = Texts.Key("editor.players.name") });
        _rows.AddChild(new Label { Text = Texts.Key("common.human") });
        _rows.AddChild(new Label { Text = Texts.Key("editor.players.team") });
        _rows.AddChild(new Label { Text = Texts.Key("editor.players.max-heroes") });
        _rows.AddChild(new Label { Text = Texts.Key("editor.players.factions") });
        var buttons = new HBoxContainer();
        AddChild(buttons);
        var add = new Button { Text = Texts.Key("editor.players.add-player") }.WithIcon(UiIcon.Plus);
        add.Pressed += () => Report(_editor.Players.Add(Texts.Line("editor.players.player-name", ("number", _editor.Scenario.Players.Count + 1)),
            isHuman: false, out _));
        buttons.AddChild(add);
        var remove = new Button { Text = Texts.Key("editor.players.remove-last") }.WithIcon(UiIcon.Minus);
        remove.Pressed += () => Report(_editor.Players.RemoveLast());
        buttons.AddChild(remove);
        AddChild(_status);
        AddChild(new HSeparator());
        _teamsLocked.Toggled += locked => _editor.Players.SetTeamsLocked(locked);
        AddChild(_teamsLocked);

        // Team counts (ADR-117): 0 = no limit; a generated map starts with the template's, which this overrides.
        var counts = new HBoxContainer();
        counts.AddChild(new Label { Text = Texts.Key("editor.players.teams-from") });
        counts.AddChild(_minTeams);
        counts.AddChild(new Label { Text = Texts.Key("editor.players.teams-to") });
        counts.AddChild(_maxTeams);
        counts.AddChild(new Label { Text = Texts.Key("editor.players.zero-any") });
        _minTeams.ValueChanged += _ => ApplyTeamCounts();
        _maxTeams.ValueChanged += _ => ApplyTeamCounts();
        AddChild(counts);

        Refresh();
        new RefreshScheduler(this, Refresh).OnlyWhileShown().On<PlayerSlotsChanged>(editor.Events).On<UndoHistoryChanged>(editor.Events);
    }

    private void Refresh()
    {
        var scenario = _editor.Scenario;
        _teamsLocked.SetPressedNoSignal(scenario.TeamsLocked);
        _minTeams.SetValueNoSignal(scenario.MinTeams ?? 0);
        _maxTeams.SetValueNoSignal(scenario.MaxTeams ?? 0);

        // Each edit here is an undo step, which refreshes the panel: the same players keep their controls, given the values in place, so the
        // spin box being clicked keeps its focus and its held arrow. Rows from the first player that differs on go, and the players from there
        // get new rows (adding or removing the last slot touches only that row).
        var players = scenario.Players;
        var kept = 0;
        while (kept < _built.Count && kept < players.Count && _built[kept].Id == players[kept].Id)
        {
            kept++;
        }

        foreach (var gone in _built.Skip(kept))
        {
            foreach (var control in new Control[] { gone.Name, gone.Human, gone.Team, gone.Heroes, gone.Factions })
            {
                _rows.RemoveChild(control);
                control.QueueFree();
            }
        }

        _built.RemoveRange(kept, _built.Count - kept);
        foreach (var row in _built)
        {
            Show(row, scenario.GetPlayer(row.Id));
        }

        foreach (var player in players.Skip(kept))
        {
            var id = player.Id;
            var name = new LineEdit { Text = player.Name, CustomMinimumSize = UiSizes.Width(UiSizes.FormPickerWidth) };
            name.AddThemeColorOverride("font_color", Palette.ForSlot(id).Lightened(0.3f));
            PlayerRow? row = null;
            name.TextSubmitted += text =>
            {
                Report(_editor.Players.Update(id, text.Trim(), _editor.Scenario.GetPlayer(id).IsHuman));
                ShowName(row!, _editor.Scenario.GetPlayer(id).Name); // trimmed, or back to the name a refusal kept
            };
            _rows.AddChild(name);

            var human = new CheckBox { ButtonPressed = player.IsHuman };
            human.Toggled += on => _editor.Players.Update(id, _editor.Scenario.GetPlayer(id).Name, on);
            _rows.AddChild(human);

            var team = new SpinBox { MinValue = 0, MaxValue = GameState.MaxPlayers - 1, Value = player.Team.Value };
            team.ValueChanged += v => _editor.Players.SetTeam(id, new TeamId((int)v));
            _rows.AddChild(team);

            // ADR-068: a player's own hero limit for campaign-like maps; 0 = the map's limit.
            var heroes = new SpinBox { MinValue = 0, MaxValue = ScenarioRules.HeroLimit, Value = player.MaxHeroes ?? 0 };
            heroes.ValueChanged += v =>
            {
                Report(_editor.Players.SetHeroLimit(id, v == 0 ? null : (int)v));
                heroes.SetValueNoSignal(_editor.Scenario.GetPlayer(id).MaxHeroes ?? 0);
            };
            _rows.AddChild(heroes);
            var factions = Factions(player);
            _rows.AddChild(factions);
            row = new PlayerRow(id, name, human, team, heroes, factions) { ShownName = player.Name };
            _built.Add(row);
        }
    }

    /// <summary>
    /// A player's controls, given its values without their signals. A name being typed (focused and changed since it was shown) is left as it
    /// is; a focused name not changed follows an undo.
    /// </summary>
    private static void Show(PlayerRow row, Core.Domain.Players.Player player)
    {
        if (!row.Name.HasFocus() || row.Name.Text == row.ShownName)
        {
            ShowName(row, player.Name);
        }

        row.Human.SetPressedNoSignal(player.IsHuman);
        row.Team.SetValueNoSignal(player.Team.Value);
        row.Heroes.SetValueNoSignal(player.MaxHeroes ?? 0);
        ShowFactions(row.Factions, player);
    }

    /// <summary>
    /// The factions the player may take (ADR-257): a menu of the playable towns to tick, and "Any faction"; the new-game screen offers only the
    /// ticked ones. The last one cannot be unticked.
    /// </summary>
    private MenuButton Factions(Core.Domain.Players.Player player)
    {
        var towns = BuiltInMapObjects.PlayableTowns;
        var button = new MenuButton
        {
            Flat = false,
            TooltipText = Texts.Key("editor.players.factions-tip"),
            CustomMinimumSize = UiSizes.Width(UiSizes.FormPickerWidth),
        };
        var menu = button.GetPopup();
        menu.AddItem(Texts.Line("editor.players.any-faction"), towns.Count);
        menu.AddSeparator();
        for (var i = 0; i < towns.Count; i++)
        {
            menu.AddCheckItem(BuiltInMapObjects.TownName(towns[i]), i);
            if (Heraldry.Crest(towns[i], UiIcons.ButtonSize) is { } crest)
            {
                menu.SetItemIcon(menu.GetItemIndex(i), crest);
            }
        }

        ShowFactions(button, player);
        var id = player.Id;
        menu.IdPressed += pressed =>
        {
            if (pressed == towns.Count)
            {
                Report(_editor.Players.SetFactions(id, null));
                return;
            }

            var town = towns[(int)pressed];
            var now = PlayerFactions.Allowed(_editor.Scenario.GetPlayer(id));
            var result = _editor.Players.SetFactions(id, now.Contains(town) ? [.. now.Where(t => t != town)] : [.. now, town]);
            _status.Text = result == EditResult.InvalidValue ? Texts.Line("editor.players.one-faction") : result == EditResult.Ok ? "" : result.Name();
        };
        return button;
    }

    /// <summary>The factions button's text and ticks for the player's factions now.</summary>
    private static void ShowFactions(MenuButton button, Core.Domain.Players.Player player)
    {
        var allowed = PlayerFactions.Allowed(player);
        var towns = BuiltInMapObjects.PlayableTowns;
        button.Text = player.Factions is null ? Texts.Line("editor.players.any-faction") : string.Join(", ", allowed.Select(BuiltInMapObjects.TownName));
        var menu = button.GetPopup();
        for (var i = 0; i < towns.Count; i++)
        {
            menu.SetItemChecked(menu.GetItemIndex(i), allowed.Contains(towns[i]));
        }
    }

    private void ApplyTeamCounts()
    {
        int? Count(SpinBox box) => box.Value < 2 ? null : (int)box.Value;
        if (!_editor.Players.SetTeamCounts(Count(_minTeams), Count(_maxTeams)))
        {
            Refresh(); // the fewest above the most: back to what the map has
        }
    }

    private void Report(EditResult result) => _status.Text = result == EditResult.Ok ? "" : result.Name();

    /// <summary>The controls of one player's row.</summary>
    private static void ShowName(PlayerRow row, string name)
    {
        row.Name.Text = name;
        row.ShownName = name;
    }

    private sealed record PlayerRow(PlayerId Id, LineEdit Name, CheckBox Human, SpinBox Team, SpinBox Heroes, MenuButton Factions)
    {
        /// <summary>The name last put in <see cref="Name"/>, to tell a name being typed from one only focused.</summary>
        public string ShownName { get; set; } = "";
    }
}
