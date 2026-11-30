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

/// <summary>A colour of the game as the host has set it up: how it is played, and its town, hero and team in words.</summary>
public sealed record LanSeat(PlayerId Id, string Colour, LanSeatKind Kind, string Details);

/// <summary>The game as the host has set it up, for the joined players: the map, its settings in words (never the seed), the colours.</summary>
public sealed record LanSetup(string Game, IReadOnlyList<string> Settings, IReadOnlyList<LanSeat> Seats);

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

    private ChatPanel? _chat;

    /// <summary>The days are played at once: always in a tournament (ADR-366, which has no switch for it), else when the host ticks the switch.</summary>
    private bool SimultaneousOn => IsTournament || _simultaneousBox?.ButtonPressed == true;

    private CheckBox Simultaneous => _simultaneousBox ??= new()
    {
        Text = "Simultaneous first week",
        FocusMode = Control.FocusModeEnum.None,
        TooltipText = "The people play each day of the first week at once, each on their own computer, the computer players after them. A hero "
                      + "entering another person's start zone, seeing another person's hero or visiting what another person visited that day has "
                      + "the day played again turn by turn, and every day after it. It needs a start zone for every person (random maps have "
                      + "them; hand-made maps get them in the editor) and one colour here; otherwise the days are played turn by turn. On an arena "
                      + "map it is the preparation day.",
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
        var settings = new List<string>();
        if (SelectedTemplate is not null)
        {
            settings.Add($"Size: {_random.SizeText}, hero limit {_random.MaxHeroes}");
        }

        if (_scenario.Arena)
        {
            settings.Add("Arena: day 1 is preparation; the strongest heroes meet in one battle on day 2.");
        }

        if (IsTournament)
        {
            settings.Add($"Tournament: {TournamentRules.LengthText(_length.Days)} apart, then the two heroes meet in one battle.");
        }

        settings.Add($"Fog of war: {_options.FogText}");
        settings.Add($"Difficulty: {_options.Difficulty}; turn timer: {_options.TimerText}");
        settings.Add(SimultaneousLine());

        List<LanSeat> seats = [.. _table.Seats.Select((s, i) => new LanSeat(s.Id, s.Name, _table.KindOf(s.Id), SeatDetails(s.Id, i)))];
        return new LanSetup(SelectedTemplate is { } template ? $"Random map: {template.Name}" : SelectedMap?.Name ?? "", settings, seats);
    }

    /// <summary>Shows who has joined each colour played on another computer.</summary>
    public void ShowLanPlayers(Func<PlayerId, string?> playerAt) => _table.ShowJoined(playerAt);

    /// <summary>A colour's town, hero and team in words: the template's row, or the map's player.</summary>
    private string SeatDetails(PlayerId id, int index) => (SelectedTemplate is not null ? _random.Details(index) : null) ?? _scenario.Details(id);

    /// <summary>
    /// The simultaneous first week in words (an arena map's preparation day, ADR-199; a tournament's every day before the battle, ADR-366), naming the people's colours without a start zone, which keep
    /// every day turn by turn.
    /// </summary>
    private string SimultaneousLine()
    {
        if (!SimultaneousOn)
        {
            return "Every day is played turn by turn.";
        }

        var days = _scenario.Arena ? "The preparation day is played at once"
            : IsTournament ? "Every day before the battle is played at once"
            : "The first week's days are played at once";
        var people = _table.Seats.Where(s => _table.KindOf(s.Id) != LanSeatKind.Computer).ToList();
        if (people.Count < 2)
        {
            return $"{days} only with two people or more; here every day is played turn by turn.";
        }

        List<string> without = _scenario.ZoneOwners is not { } owners ? [] : [.. people.Where(s => !owners.Contains(s.Id)).Select(s => s.Name)];
        return without.Count == 0
            ? $"{days}."
            : $"{days} only with a start zone for every person: {string.Join(", ", without)} {(without.Count == 1 ? "has" : "have")} none on this map, so every day is played turn by turn.";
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
            _simultaneousNote.Text = SimultaneousOn ? SimultaneousLine() : "";
        }

        _table.ShowJoined();
        var setup = DescribeLan();
        var shown = string.Join("\n", [setup.Game, .. setup.Settings, .. setup.Seats.Select(s => $"{s.Id.Value} {s.Colour} {s.Kind} {s.Details}")]);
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
        box.AddChild(new Label
        {
            Text = $"Players join from Multiplayer on their computers, or by typing this computer's address: {Lan!.Addresses}.",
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
            return "Play at least one colour here, on this computer.";
        }

        if (SimultaneousOn && seats.Count(s => s.Kind == LanSeatKind.Here) > 1)
        {
            return IsTournament
                ? "A tournament over the LAN plays every day at once, each person on their own computer: play one colour here."
                : "A simultaneous first week needs each person on their own computer: play one colour here, or turn it off.";
        }

        var open = seats.Where(s => s.Kind == LanSeatKind.Remote && _table.PlayerAt(s.Id) is null).Select(s => s.Colour).ToList();
        if (open.Count == 0 || _openConfirmed)
        {
            return null;
        }

        _openConfirmed = true;
        _start.SetLabel("Start anyway");
        return $"Nobody has joined {string.Join(", ", open)} yet: start anyway, and each waits for a player to join during the game, or wait.";
    }
}
