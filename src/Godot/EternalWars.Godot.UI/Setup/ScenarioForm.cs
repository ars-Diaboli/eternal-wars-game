using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A hand-made map's players on the new-game screen (ADR-201), in the <see cref="PlayerTable"/>: per player how it is played (as the map says;
/// Human or Computer on an arena or a tournament map, ADR-159, ADR-366; Here, LAN player or Computer for a person's colour in a LAN host's lobby,
/// ADR-199), its team (fixed when the map locks the teams, ADR-032), its town, a crest where the map leaves the faction open (ADR-126), and the
/// hero it starts with, faded and not clickable: the map decides it (<see cref="HeroPicker.Fixed"/>).
/// </summary>
internal sealed class ScenarioForm(PlayerTable table)
{
    private readonly Dictionary<PlayerId, SpinBox> _teams = [];
    private readonly Dictionary<PlayerId, TownTypeId> _mapTowns = [];
    private readonly Dictionary<int, CrestPicker> _startTowns = [];

    /// <summary>The map shown is an arena map (ADR-097).</summary>
    public bool Arena { get; private set; }

    /// <summary>The map shown is a tournament's (ADR-366): its every day before the battle is played at once.</summary>
    public bool Tournament { get; private set; }

    /// <summary>The map's players with a start zone (ADR-197); null without a map shown.</summary>
    public IReadOnlySet<PlayerId>? ZoneOwners { get; private set; }

    /// <summary>A town was picked for a player.</summary>
    public event Action? TownChanged;

    /// <summary>A player's controller or team was changed.</summary>
    public event Action? SeatChanged;

    public void Clear()
    {
        _teams.Clear();
        _mapTowns.Clear();
        _startTowns.Clear();
        ZoneOwners = null;
        Arena = Tournament = false;
    }

    /// <summary>
    /// The map's players, a row each: on an arena or tournament map every player may be a person (in a LAN host's lobby its other colours wait for
    /// LAN players, ADR-199, ADR-366); the first person's colour is played here.
    /// </summary>
    public void Show(MapPreview preview)
    {
        ZoneOwners = preview.StartZoneOwners.ToHashSet();
        Arena = preview.Arena;
        Tournament = preview.Tournament;
        var everyone = preview.Arena || preview.Tournament;
        table.Header([
            Texts.Key("setup.faction-town"), Texts.Key("setup.hero"),
            preview.TeamsLocked ? Texts.Key("setup.team.locked-map") : Texts.Key("setup.team"),
        ]);
        var firstHuman = preview.Players.FirstOrDefault(p => p.IsHuman)?.Id;
        foreach (var player in preview.Players)
        {
            table.AddPlayer(player.Id, player.Name, player.Colour, Controller(player, player.Id == firstHuman, everyone));
            table.Grid.AddChild(TownChoice(player));
            table.Grid.AddChild(player.Hero is { } hero ? HeroPicker.Fixed(hero) : new Label { Text = "—" });
            var team = new SpinBox { MinValue = 0, MaxValue = GameState.MaxPlayers - 1, Value = player.Team.Value, Editable = !preview.TeamsLocked };
            team.ValueChanged += _ => SeatChanged?.Invoke();
            table.Grid.AddChild(team);
            _teams[player.Id] = team;
        }
    }

    /// <summary>The town and team of a player (a LAN lobby's colour): the town picked, or the one the map gives.</summary>
    public KeyedLine Details(PlayerId id)
    {
        var town = _startTowns.TryGetValue(id.Value, out var choice) ? KeyedLine.Of("setup.scenario.town", ("town", CrestPicker.LineOf(choice.Town)))
            : _mapTowns.TryGetValue(id, out var type) ? KeyedLine.Of("setup.scenario.town", ("town", type))
            : KeyedLine.Of("setup.no-town");
        return _teams.TryGetValue(id, out var spin) ? KeyedLine.Of("setup.seat-team", ("details", town), ("team", (int)spin.Value)) : town;
    }

    /// <summary>The teams as set.</summary>
    public IReadOnlyDictionary<PlayerId, TeamId> Teams() => _teams.ToDictionary(t => t.Key, t => new TeamId((int)t.Value.Value));

    /// <summary>The factions chosen for the map's players (ADR-126); null when nobody chose one.</summary>
    public IReadOnlyDictionary<int, TownTypeId>? ChosenTowns()
    {
        var chosen = _startTowns.Where(c => c.Value.Town is not null).ToDictionary(c => c.Key, c => new TownTypeId(c.Value.Town!));
        return chosen.Count == 0 ? null : chosen;
    }

    /// <summary>How the player is played: a choice for a person's colour in a LAN host's lobby and for every player of an arena or tournament map.</summary>
    private Control Controller(MapPreviewPlayer player, bool first, bool everyone)
    {
        var controller = table.Lan is not null && (player.IsHuman || everyone)
            ? SeatControllers.Lan(first ? SeatControllers.Here : SeatControllers.Remote, humanAllowed: true)
            : everyone ? SeatControllers.HumanOrComputer(player.IsHuman, humanAllowed: true)
            : null;
        if (controller is null)
        {
            return new Label { Text = player.IsHuman ? Texts.Key("common.human") : Texts.Key("common.computer") };
        }

        controller.ItemSelected += _ => SeatChanged?.Invoke();
        return controller;
    }

    /// <summary>
    /// The player's faction (ADR-126): a choice when the map leaves it open (a random town of the player's, or a hero placeholder without a fixed
    /// town) among the factions the map lets the player take (ADR-257), else the type of its first town, or a dash.
    /// </summary>
    private Control TownChoice(MapPreviewPlayer player)
    {
        if (!player.TownOpen)
        {
            if (player.TownType is not { } type)
            {
                return new Label { Text = "—" };
            }

            _mapTowns[player.Id] = type;
            return Heraldry.Titled(type, Heraldry.FactionName(type.Value));
        }

        var choice = new CrestPicker { Towns = [.. player.Factions.Select(f => f.Value)] };
        choice.Changed += () => TownChanged?.Invoke();
        _startTowns[player.Id.Value] = choice;
        return choice;
    }
}
