using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Common;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>A colour of a saved game: whether a person plays it (else the computer does, for good) and a line about what it holds.</summary>
public sealed record SavedSeat(PlayerId Id, string Colour, bool IsPerson, KeyedLine Details);

/// <summary>A saved game as loaded: its title (map and save), lines about it (date, whose turn) and its colours still in the game.</summary>
public sealed record SavedGameView(KeyedLine Title, IReadOnlyList<KeyedLine> Lines, IReadOnlyList<SavedSeat> Seats);

/// <summary>
/// A saved game with several people's colours, before it goes on (ADR-196): the save (a list of the saves), and for each colour a person plays
/// how it is played from now on: here (on this computer; several make a hot-seat game), by the computer (for the rest of the game) or, in a LAN
/// host's lobby (<see cref="Lan"/>), by a LAN player, with who has joined it and the chat. The app loads the save picked
/// (<see cref="SaveChosen"/>, then <see cref="ShowGame"/>) and starts it (<see cref="StartRequested"/>).
/// </summary>
public partial class SavedGameScreen : PanelContainer
{
    private const int Here = 0;
    private const int Remote = 1;
    private const int Computer = 2;

    private readonly OptionButton _saves = new() { CustomMinimumSize = UiSizes.Width(420) };
    private readonly Label _title = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly Label _lines = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly GridContainer _seats = new() { Columns = 4 };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly Label _waiting = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly Button _start = new Button { Text = Texts.Key("lan.start") }.WithIcon(UiIcon.Confirm, keepText: true);
    private readonly Dictionary<PlayerId, OptionButton> _controllers = [];
    private readonly Dictionary<PlayerId, Label> _joined = [];
    private readonly List<string> _paths = [];
    private SavedGameView? _game;
    private Func<PlayerId, string?> _playerAt = _ => null;
    private Func<PlayerId, bool> _readyAt = _ => false;
    private bool _openConfirmed;
    private ChatPanel? _chat;

    /// <summary>Set before <see cref="Bind"/>: the screen is a LAN host's lobby for the saved game.</summary>
    public LanHosting? Lan { get; set; }

    /// <summary>The lobby's chat (a LAN host's lobby only).</summary>
    public ChatPanel Chat => _chat ??= new ChatPanel();

    /// <summary>A save was picked (its path): the app loads it and shows it (<see cref="ShowGame"/>), or says why it does not load.</summary>
    public event Action<string>? SaveChosen;

    /// <summary>Start: how each colour of <see cref="ShowGame"/>'s game is played from now on.</summary>
    public event Action<IReadOnlyList<LanSeat>>? StartRequested;

    /// <summary>The game or how a colour is played changed: the app shows it to the joined players (a LAN host's lobby).</summary>
    public event Action<LanSetup>? LanChanged;

    public event Action? BackRequested;

    /// <summary>The save picked now; null when there is none.</summary>
    public string? SelectedPath => _saves.Selected >= 0 && _saves.Selected < _paths.Count ? _paths[_saves.Selected] : null;

    /// <summary>Builds the screen with the saves that load, newest first; <paramref name="selected"/> is picked (else the first).</summary>
    public void Bind(IReadOnlyList<SaveItem> saves, string? selected)
    {
        this.UseMenuPanel();
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        AddChild(columns);
        var rows = new VBoxContainer { CustomMinimumSize = UiSizes.Width(UiSizes.ScreenColumnWidth) };
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        columns.AddChild(rows);

        rows.AddChild(new Label { Text = Lan is null ? Texts.Key("lan.load") : Texts.Key("lan.saved"), ThemeTypeVariation = UiTheme.TitleLabel, HorizontalAlignment = HorizontalAlignment.Center });
        foreach (var save in saves.Where(s => s.Loadable))
        {
            _saves.AddItem(save.Label);
            _paths.Add(save.Path);
        }

        _saves.Select(Math.Max(0, selected is null ? 0 : _paths.IndexOf(selected)));
        _saves.ItemSelected += _ => Choose();
        rows.AddRow(Texts.Key("lan.save"), _saves, 80);
        rows.AddChild(_title);
        rows.AddChild(_lines);
        _seats.AddThemeConstantOverride("h_separation", UiSpacing.Gap * 2);
        rows.AddChild(_seats);
        _waiting.Visible = Lan is not null;
        rows.AddChild(_waiting);
        if (Lan is not null)
        {
            rows.AddChild(new Label
            {
                Text = Texts.Line("lan.host.address", ("address", Lan.Addresses)),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth),
            });
        }

        rows.AddChild(_message);
        var back = new Button { Text = Texts.Key("lan.back") }.WithIcon(UiIcon.ArrowLeft, keepText: true);
        back.Pressed += () => BackRequested?.Invoke();
        _start.Pressed += Start;
        rows.AddChild(Screens.ButtonRow(_start, back));

        if (Lan is not null)
        {
            Chat.CustomMinimumSize = UiSizes.Size(UiSizes.LobbyChatSize);
            columns.AddChild(Chat);
        }

        if (_paths.Count == 0)
        {
            ShowGame(null);
            ShowMessage(Texts.Line("lan.empty"));
        }

        _start.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>
    /// The loaded save's colours, each a person plays played here (on a LAN host the first here, the others by LAN players); null: nothing to
    /// start (the save did not load).
    /// </summary>
    public void ShowGame(SavedGameView? game)
    {
        _game = game;
        _openConfirmed = false;
        _start.SetLabel(Texts.Key("lan.start"));
        _start.Disabled = game is null;
        _title.Text = game?.Title.Text ?? "";
        _lines.Text = game is null ? "" : string.Join("\n", game.Lines.Select(l => l.Text));
        _message.Text = "";
        _seats.ClearChildren(detach: true);
        _controllers.Clear();
        _joined.Clear();
        if (game is null)
        {
            return;
        }

        var first = true;
        foreach (var seat in game.Seats)
        {
            var colour = new Label { Text = seat.Colour, CustomMinimumSize = UiSizes.Width(80) };
            colour.AddThemeColorOverride("font_color", Palette.ForSlot(seat.Id).Lightened(0.3f));
            _seats.AddChild(colour);
            if (seat.IsPerson)
            {
                var controller = Controller(first || Lan is null ? Here : Remote);
                controller.ItemSelected += _ => Changed();
                _controllers[seat.Id] = controller;
                _seats.AddChild(controller);
                first = false;
            }
            else
            {
                _seats.AddChild(new Label { Text = Texts.Key("lan.computer") });
            }

            var joined = new Label { CustomMinimumSize = UiSizes.Width(Lan is null ? 0 : UiSizes.JoinedWidth) };
            _joined[seat.Id] = joined;
            _seats.AddChild(joined);
            _seats.AddChild(new Label { Text = seat.Details.Text });
        }

        Changed();
    }

    /// <summary>Why a save does not load, or why the game cannot start.</summary>
    public void ShowMessage(string text) => _message.Text = text;

    /// <summary>Shows who has joined each colour played by a LAN player.</summary>
    public void ShowLanPlayers(Func<PlayerId, string?> playerAt, Func<PlayerId, bool>? readyAt = null)
    {
        _playerAt = playerAt;
        _readyAt = readyAt ?? _readyAt;
        ShowJoined();
    }

    /// <summary>Shows players waiting because every LAN colour is taken.</summary>
    public void ShowLanWaiting(IReadOnlyList<string> players) => _waiting.Text = players.Count == 0
        ? ""
        : Texts.Line("lan.waiting.no-seat", ("players", string.Join(", ", players)));

    /// <summary>The game as set up now: how each colour is played, for the joined players.</summary>
    public LanSetup Describe() => new(
        _game?.Title ?? KeyedLine.Written(""),
        _game?.Lines ?? [],
        _game is null ? [] : [.. _game.Seats.Select(s => new LanSeat(s.Id, s.Colour, KindOf(s.Id), s.Details))]);

    /// <summary>Loads the save picked: the app answers with <see cref="ShowGame"/>.</summary>
    public void Choose()
    {
        if (SelectedPath is { } path)
        {
            ShowGame(null);
            SaveChosen?.Invoke(path);
        }
    }

    private OptionButton Controller(int selected)
    {
        var controller = new OptionButton
        {
            TooltipText = Lan is null
                ? Texts.Key("lan.here.tip")
                : Texts.Key("lan.remote.tip"),
        };
        controller.AddItem(Texts.Key("lan.here"), Here);
        if (Lan is not null)
        {
            controller.AddItem(Texts.Key("lan.remote"), Remote);
        }

        controller.AddItem(Texts.Key("lan.computer"), Computer);
        controller.Select(controller.GetItemIndex(selected));
        return controller;
    }

    private LanSeatKind KindOf(PlayerId id) => !_controllers.TryGetValue(id, out var controller) ? LanSeatKind.Computer : controller.GetSelectedId() switch
    {
        Remote => LanSeatKind.Remote,
        Computer => LanSeatKind.Computer,
        _ => LanSeatKind.Here,
    };

    private void Changed()
    {
        _openConfirmed = false;
        _start.SetLabel(Texts.Key("lan.start"));
        ShowJoined();
        LanChanged?.Invoke(Describe());
    }

    /// <summary>The host's name on a colour played here, the joined player's (or "open") on a LAN player's colour.</summary>
    private void ShowJoined()
    {
        foreach (var (id, label) in _joined)
        {
            label.Text = Lan is null ? "" : KindOf(id) switch
            {
                LanSeatKind.Here => Texts.Line("lan.you.host", ("player", Lan.HostName)),
                LanSeatKind.Remote => _playerAt(id) is { } player
                    ? Texts.Line(_readyAt(id) ? "lan.joined.ready" : "lan.joined.not-ready", ("player", player))
                    : Texts.Line("lan.open"),
                _ => "",
            };
        }
    }

    private void Start()
    {
        if (_game is null)
        {
            return;
        }

        var seats = Describe().Seats;
        if (seats.All(s => s.Kind != LanSeatKind.Here))
        {
            ShowMessage(Texts.Line("lan.need.local"));
            return;
        }

        var open = seats.Where(s => s.Kind == LanSeatKind.Remote && _playerAt(s.Id) is null).Select(s => s.Colour).ToList();
        if (open.Count > 0 && !_openConfirmed)
        {
            _openConfirmed = true;
            _start.SetLabel(Texts.Key("lan.anyway"));
            ShowMessage(Texts.Line("lan.unclaimed", ("colours", string.Join(", ", open))));
            return;
        }

        StartRequested?.Invoke(seats);
    }
}
