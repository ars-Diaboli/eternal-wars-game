using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// The new-game screen's players grid: per player its colour swatch and name (picking another player's colour swaps the two, ADR-225), how it is
/// played and, in a LAN host's lobby (ADR-194), who has joined it; the columns after them are the map's (<see cref="ScenarioForm"/>) or the
/// template's (<see cref="RandomMapForm"/>).
/// </summary>
internal sealed class PlayerTable
{
    private readonly List<Seat> _seats = [];
    private Func<PlayerId, string?> _playerAt = _ => null;
    private Func<PlayerId, bool> _readyAt = _ => false;

    public GridContainer Grid { get; } = new() { Columns = 3 };

    /// <summary>Set before the first row: the table is a LAN host's lobby's, with a Joined column.</summary>
    public LanHosting? Lan { get; set; }

    /// <summary>A player's colour was picked (and the player that had it took the other's).</summary>
    public event Action? ColourChanged;

    /// <summary>The players in their order, by the names the game will call them.</summary>
    public IEnumerable<(PlayerId Id, string Name)> Seats => _seats.Select(s => (s.Id, s.Shown));

    /// <summary>Takes every row away.</summary>
    public void Clear()
    {
        Grid.ClearChildren(detach: true);
        _seats.Clear();
    }

    /// <summary>The headings: player, controller, joined (a LAN host's lobby), then <paramref name="columns"/> and an empty one when asked.</summary>
    public void Header(IReadOnlyList<string> columns, bool blank = false)
    {
        List<string> headings = [Texts.Key("setup.colour-player"), Texts.Key("setup.controlled-by"), .. Lan is null ? Array.Empty<string>() : new[] { Texts.Key("setup.joined") }, .. columns];
        Grid.Columns = headings.Count + (blank ? 1 : 0);
        foreach (var heading in headings)
        {
            Grid.AddChild(new Label { Text = heading, ThemeTypeVariation = UiTheme.HeadingLabel });
        }

        if (blank)
        {
            Grid.AddChild(new Control());
        }
    }

    /// <summary>
    /// A player's first cells: its colour swatch and name, <paramref name="controlledBy"/> (an <see cref="OptionButton"/> of
    /// <see cref="SeatControllers"/>, or a label when the map decides) and, in a LAN host's lobby, who has joined it.
    /// </summary>
    public void AddPlayer(PlayerId id, string name, int colour, Control controlledBy)
    {
        var seat = new Seat(id, name, new ColourPicker(colour), new Label { VerticalAlignment = VerticalAlignment.Center })
        {
            Controller = controlledBy as OptionButton,
        };
        _seats.Add(seat);
        var cell = new HBoxContainer();
        cell.AddThemeConstantOverride("separation", UiSpacing.Gap);
        seat.Picker.Changed += picked => SwapColour(seat, picked);
        cell.AddChild(seat.Picker);
        cell.AddChild(seat.Label);
        ShowName(seat);
        Grid.AddChild(cell);
        Grid.AddChild(controlledBy);
        if (Lan is not null)
        {
            seat.Joined = new Label { Text = JoinedText(seat), CustomMinimumSize = UiSizes.Width(UiSizes.JoinedWidth) };
            Grid.AddChild(seat.Joined);
        }
    }

    public int ColourOf(PlayerId id) => SeatOf(id).Picker.Colour;

    /// <summary>How the player is played: a player without a choice of it is the computer's or the map's, never a LAN player's.</summary>
    public LanSeatKind KindOf(PlayerId id) =>
        _seats.Find(s => s.Id == id)?.Controller is { } controller ? SeatControllers.KindOf(controller) : LanSeatKind.Computer;

    /// <summary>The colours chosen for the players (ADR-225), by player number; null when every player keeps its own.</summary>
    public IReadOnlyDictionary<int, int>? ChosenColours()
    {
        var chosen = _seats.Where(s => s.Picker.Colour != s.Id.Value % Core.Domain.Players.Player.ColourCount)
            .ToDictionary(s => s.Id.Value, s => s.Picker.Colour);
        return chosen.Count == 0 ? null : chosen;
    }

    /// <summary>Whether each player with a choice of it is played by a person; null when the map decides every one.</summary>
    public IReadOnlyDictionary<PlayerId, bool>? ChosenHumans()
    {
        var chosen = _seats.Where(s => s.Controller is not null)
            .ToDictionary(s => s.Id, s => s.Controller!.GetSelectedId() != SeatControllers.Computer);
        return chosen.Count == 0 ? null : chosen;
    }

    /// <summary>Shows who has joined each colour played on another computer, as <paramref name="playerAt"/> says (the last one given when null).</summary>
    public void ShowJoined(Func<PlayerId, string?>? playerAt = null, Func<PlayerId, bool>? readyAt = null)
    {
        _playerAt = playerAt ?? _playerAt;
        _readyAt = readyAt ?? _readyAt;
        foreach (var seat in _seats)
        {
            if (seat.Joined is { } label)
            {
                label.Text = JoinedText(seat);
            }
        }
    }

    /// <summary>The player joined to a colour played on another computer; null while it is open.</summary>
    public string? PlayerAt(PlayerId id) => _playerAt(id);

    private Seat SeatOf(PlayerId id) => _seats.First(s => s.Id == id);

    /// <summary>The host's name on a colour played here, the joined player's (or "open") on a LAN player's colour.</summary>
    private string JoinedText(Seat seat) => seat.Controller is not { } controller ? "" : SeatControllers.KindOf(controller) switch
    {
        LanSeatKind.Here => Texts.Line("lan.you.host", ("player", Lan!.HostName)),
        LanSeatKind.Remote => JoinedRemote(seat.Id),
        _ => "",
    };

    private string JoinedRemote(PlayerId seat) => _playerAt(seat) is { } player
        ? Texts.Line(_readyAt(seat) ? "lan.joined.ready" : "lan.joined.not-ready", ("player", player))
        : Texts.Key("setup.open");

    /// <summary>Gives <paramref name="seat"/> the colour <paramref name="colour"/>; the player that had it takes <paramref name="seat"/>'s.</summary>
    private void SwapColour(Seat seat, int colour)
    {
        var mine = seat.Picker.Colour;
        foreach (var other in _seats)
        {
            if (other != seat && other.Picker.Colour == colour)
            {
                other.Picker.Colour = mine;
                ShowName(other);
            }
        }

        seat.Picker.Colour = colour;
        ShowName(seat);
        ColourChanged?.Invoke();
    }

    /// <summary>
    /// The player's name in its colour; a player named after its own colour takes the chosen one's name, as the game will call it
    /// (<see cref="Core.Domain.Players.Player.Colour"/>).
    /// </summary>
    private static void ShowName(Seat seat)
    {
        var colour = seat.Picker.Colour;
        var names = Core.Domain.Players.Player.ColourNames;
        seat.Shown = seat.Name == names[seat.Id.Value % names.Count] ? names[colour] : seat.Name;
        seat.Label.Text = seat.Shown;
        seat.Label.AddThemeColorOverride("font_color", Palette.ForColour(colour).Lightened(0.3f));
    }

    /// <summary>A player's row: its name as the map or template gives it and as shown, its colour swatch, how it is played, who has joined it.</summary>
    private sealed class Seat(PlayerId id, string name, ColourPicker picker, Label label)
    {
        public PlayerId Id { get; } = id;

        public string Name { get; } = name;

        public string Shown { get; set; } = name;

        public ColourPicker Picker { get; } = picker;

        public Label Label { get; } = label;

        public OptionButton? Controller { get; init; }

        public Label? Joined { get; set; }
    }
}
