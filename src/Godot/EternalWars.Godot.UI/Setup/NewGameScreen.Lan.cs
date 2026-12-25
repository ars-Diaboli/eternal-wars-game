using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>A LAN host's lobby (ADR-194): the host's player and this computer's addresses, for the players who type one.</summary>
public sealed record LanHosting(string HostName, string Addresses);

/// <summary>How a colour of a LAN game is played: on the host's computer, by a player on another computer, or by the computer.</summary>
public enum LanSeatKind
{
    Here,
    Remote,
    Computer,
}

/// <summary>A colour of the game as the host has set it up: how it is played, and a line about its town, hero and team.</summary>
public sealed record LanSeat(PlayerId Id, string Colour, LanSeatKind Kind, KeyedLine Details);

/// <summary>
/// The game as the host has set it up, for the joined players: the map, a line for each setting (never the seed), the colours. The lines go to
/// them by their keys, so each reads them in the language of their own computer (ADR-756).
/// </summary>
public sealed record LanSetup(KeyedLine Game, IReadOnlyList<KeyedLine> Settings, IReadOnlyList<LanSeat> Seats);

/// <summary>
/// The LAN host's lobby on the new-game screen (ADR-194). Every control the lobby's setup reads raises a change through its own signal (ADR-454):
/// the setup is described once at the end of the frame and sent when the joined players would see something new. What the lobby sends back (who
/// has joined, <see cref="ShowLanPlayers"/>) only changes the Joined labels, never a setting, so it is not sent on again.
/// </summary>
public partial class NewGameScreen
{
    /// <summary>The setup the joined players were last shown, in words.</summary>
    private string _lanShown = "";

    /// <summary>A change waits for the end of the frame to be shown.</summary>
    private bool _lanQueued;

    private bool _openConfirmed;

    /// <summary>
    /// The simultaneous first week's switch (a LAN host's lobby only: made when first asked for, so a screen out of the tree holds no node; hidden
    /// for a tournament, whose days are always played at once).
    /// </summary>
    private CheckBox? _simultaneousBox;

    /// <summary>What the switch does with this map and these colours (a LAN host's lobby only).</summary>
    private Label? _simultaneousNote;

    private Label? _waitingPlayers;

    private ChatPanel? _chat;

    /// <summary>The days are played at once: always in a tournament (ADR-366, which has no switch for it), else when the host ticks the switch.</summary>
    private bool SimultaneousOn => IsTournament || _simultaneousBox?.ButtonPressed == true;

    private CheckBox Simultaneous => _simultaneousBox ??= new()
    {
        Text = Texts.Key("lan.simultaneous"),
        FocusMode = Control.FocusModeEnum.None,
        TooltipText = Texts.Key("lan.simultaneous.tip"),
    };

    /// <summary>Set before <see cref="Bind"/>: the screen is a LAN host's lobby.</summary>
    public LanHosting? Lan { get; set; }

    /// <summary>The lobby's chat (a LAN host's lobby only: made when first asked for, so a screen out of the tree holds no node).</summary>
    public ChatPanel Chat => _chat ??= new ChatPanel();

    /// <summary>The setup changed: the app shows it to the joined players.</summary>
    public event Action<LanSetup>? LanChanged;

    /// <summary>The game as set up now.</summary>
    public LanSetup DescribeLan()
    {
        var settings = new List<KeyedLine>();
        if (SelectedTemplate is not null)
        {
            settings.Add(KeyedLine.Of("lan.size", ("size", _random.SizeText), ("limit", _random.MaxHeroes)));
        }

        if (_scenario.Arena)
        {
            settings.Add(KeyedLine.Of("lan.arena"));
        }

        if (IsTournament)
        {
            settings.Add(KeyedLine.Of("lan.tournament", ("length", TournamentRules.Length(_length.Days))));
        }

        settings.Add(KeyedLine.Of("lan.fog", ("fog", _options.Fog)));
        settings.Add(KeyedLine.Of("lan.difficulty", ("difficulty", _options.Difficulty), ("timer", _options.Timer)));
        settings.Add(SimultaneousLine());

        List<LanSeat> seats = [.. _table.Seats.Select((s, i) => new LanSeat(s.Id, s.Name, _table.KindOf(s.Id), SeatDetails(s.Id, i)))];
        var game = SelectedTemplate is { } template ? KeyedLine.Of("lan.random", ("map", template.Name)) : KeyedLine.Written(SelectedMap?.Name ?? "");
        return new LanSetup(game, settings, seats);
    }

    /// <summary>Shows who has joined each colour played on another computer.</summary>
    public void ShowLanPlayers(Func<PlayerId, string?> playerAt, Func<PlayerId, bool>? readyAt = null) => _table.ShowJoined(playerAt, readyAt);

    /// <summary>Shows players waiting because every LAN colour is taken.</summary>
    public void ShowLanWaiting(IReadOnlyList<string> players) => _waitingPlayers!.Text = players.Count == 0
        ? ""
        : Texts.Line("lan.waiting.no-seat", ("players", string.Join(", ", players)));

    /// <summary>A colour's town, hero and team: the template's row, or the map's player.</summary>
    private KeyedLine SeatDetails(PlayerId id, int index) => (SelectedTemplate is not null ? _random.Details(index) : null) ?? _scenario.Details(id);

    /// <summary>
    /// The line of the simultaneous first week (an arena map's preparation day, ADR-199; a tournament's every day before the battle, ADR-366), naming the people's colours without a start zone, which keep
    /// every day turn by turn.
    /// </summary>
    private KeyedLine SimultaneousLine()
    {
        if (!SimultaneousOn)
        {
            return KeyedLine.Of("lan.turns");
        }

        var days = _scenario.Arena ? KeyedLine.Of("lan.prep")
            : IsTournament ? KeyedLine.Of("lan.before")
            : KeyedLine.Of("lan.week");
        var people = _table.Seats.Where(s => _table.KindOf(s.Id) != LanSeatKind.Computer).ToList();
        if (people.Count < 2)
        {
            return KeyedLine.Of("lan.two", ("days", days));
        }

        List<string> without = _scenario.ZoneOwners is not { } owners ? [] : [.. people.Where(s => !owners.Contains(s.Id)).Select(s => s.Name)];
        return without.Count == 0
            ? KeyedLine.Of("lan.at-once", ("days", days))
            : KeyedLine.Of("lan.no.zones", ("days", days), ("players", string.Join(", ", without)));
    }

    /// <summary>The lobby is shown the setup from when the screen opens.</summary>
    public override void _EnterTree() => LanSetupChanged();

    /// <summary>A setting the lobby shows may have changed: it is shown once this frame's changes are done (a LAN host's lobby only).</summary>
    private void LanSetupChanged()
    {
        if (Lan is null || _lanQueued)
        {
            return;
        }

        _lanQueued = true;
        CallDeferred(MethodName.ShowLanSetup);
    }

    /// <summary>The switch, its note and the Joined labels as set up now; the joined players are shown the setup when it differs from what they saw.</summary>
    private void ShowLanSetup()
    {
        _lanQueued = false;
        if (!IsInsideTree())
        {
            return; // shown again when the screen enters the tree
        }

        if (_simultaneousBox is not null)
        {
            _simultaneousBox.Visible = !IsTournament;
        }

        if (_simultaneousNote is not null)
        {
            _simultaneousNote.Text = SimultaneousOn ? SimultaneousLine().Text : "";
        }

        _table.ShowJoined();
        var setup = DescribeLan();
        var shown = string.Join("\n", [setup.Game.Text, .. setup.Settings.Select(s => s.Text), .. setup.Seats.Select(s => $"{s.Id.Value} {s.Colour} {s.Kind} {s.Details}")]);
        if (shown != _lanShown)
        {
            _lanShown = shown;
            LanChanged?.Invoke(setup);
        }
    }

    /// <summary>The chat on the right of the setup.</summary>
    private HBoxContainer WithChat(Control setup)
    {
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        columns.AddChild(setup);
        Chat.CustomMinimumSize = UiSizes.Size(UiSizes.LobbyChatSize);
        columns.AddChild(Chat);
        return columns;
    }

    /// <summary>Where the players join, and the simultaneous first week with what it does here.</summary>
    private void AddLanRows(VBoxContainer box)
    {
        _waitingPlayers = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
        box.AddChild(_waitingPlayers);
        box.AddChild(new Label
        {
            Text = Texts.Line("lan.host.address", ("address", Lan!.Addresses)),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth),
        });
        Simultaneous.Toggled += _ => LanSetupChanged();
        box.AddChild(Simultaneous);
        _simultaneousNote = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
        box.AddChild(_simultaneousNote);
    }

    /// <summary>
    /// A LAN game's options: the simultaneous first week (MP-2, ADR-197; a tournament's every day, always, ADR-366), with the colour played here
    /// as the host's; off outside a LAN host's lobby.
    /// </summary>
    private GameOptions WithLan(GameOptions options) => Lan is null || !SimultaneousOn
        ? options
        : options with { SimultaneousFirstWeek = true, HostPlayer = DescribeLan().Seats.FirstOrDefault(s => s.Kind == LanSeatKind.Here)?.Id };

    /// <summary>
    /// Why a LAN game cannot start yet: no colour played here; or colours nobody has joined, which the host confirms with "Start anyway" (they
    /// wait for a player during the game).
    /// </summary>
    private string? LanStartProblem()
    {
        if (Lan is null)
        {
            return null;
        }

        var seats = DescribeLan().Seats;
        if (seats.All(s => s.Kind != LanSeatKind.Here))
        {
            return Texts.Line("lan.need.local");
        }

        if (SimultaneousOn && seats.Count(s => s.Kind == LanSeatKind.Here) > 1)
        {
            return IsTournament
                ? Texts.Line("lan.one.tournament")
                : Texts.Line("lan.one.week");
        }

        var open = seats.Where(s => s.Kind == LanSeatKind.Remote && _table.PlayerAt(s.Id) is null).Select(s => s.Colour).ToList();
        if (open.Count == 0 || _openConfirmed)
        {
            return null;
        }

        _openConfirmed = true;
        _start.SetLabel(Texts.Key("lan.anyway"));
        return Texts.Line("lan.unclaimed", ("colours", string.Join(", ", open)));
    }
}
