using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>A LAN game found on the network, as listed: the address to join, a line about it, and whether it can be joined.</summary>
public sealed record LanGameListing(string Address, string Text, bool CanJoin);

/// <summary>
/// Multiplayer from the main menu (ADR-194): the player's name; "Host a game" (the host's lobby, where the host sets the game up); "Host a saved
/// game" (the lobby for a save, ADR-196); the LAN games
/// found, each joined with a click; an address to type for a host that is not found (another network, a blocked broadcast); Back. The app keeps
/// the list of games up to date (<see cref="ShowGames"/>).
/// </summary>
public partial class MultiplayerScreen : PanelContainer
{
    private readonly LineEdit _name = new() { CustomMinimumSize = UiSizes.Width(UiSizes.NameFieldWidth), MaxLength = 24 };
    private readonly VBoxContainer _games = new();
    private readonly ScrollContainer _gamesScroll = new() { CustomMinimumSize = UiSizes.Size(440, 240) };
    private readonly LineEdit _address = new() { PlaceholderText = "192.168.1.20", CustomMinimumSize = UiSizes.Width(UiSizes.NameFieldWidth) };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };

    /// <summary>"Host a game", with the player's name.</summary>
    public event Action<string>? HostRequested;

    public bool AllowLiveClientSaves { get; private set; }

    /// <summary>"Host a saved game", with the player's name.</summary>
    public event Action<string>? HostSavedRequested;

    /// <summary>Join the game at an address (the player's name, the address).</summary>
    public event Action<string, string>? JoinRequested;

    public event Action? BackRequested;

    /// <summary>Builds the screen with the player's name filled in.</summary>
    public void Bind(string playerName)
    {
        this.UseMenuPanel();
        var rows = new VBoxContainer { CustomMinimumSize = UiSizes.Width(520) };
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        rows.AddChild(new Label { Text = Texts.Line("lan.title"), HorizontalAlignment = HorizontalAlignment.Center });
        _name.Text = playerName;
        rows.AddRow(Texts.Line("lan.name"), _name, 140);

        var groups = new HBoxContainer();
        groups.AddThemeConstantOverride("separation", UiSpacing.Section);
        rows.AddChild(groups);

        var hostGroup = new VBoxContainer { CustomMinimumSize = UiSizes.Width(300) };
        hostGroup.AddThemeConstantOverride("separation", UiSpacing.Gap);
        groups.AddChild(hostGroup);
        hostGroup.AddChild(new Label { Text = Texts.Key("lan.host.group"), ThemeTypeVariation = UiTheme.HeadingLabel });
        var host = new Button { Text = Texts.Line("lan.host"), TooltipText = Texts.Line("lan.host.tip") }.WithIcon(UiIcon.Confirm, keepText: true);
        host.Pressed += () => HostRequested?.Invoke(PlayerName);
        hostGroup.AddChild(host);
        var saved = new Button { Text = Texts.Line("lan.host.save"), TooltipText = Texts.Line("lan.host.save.tip") };
        saved.Pressed += () => HostSavedRequested?.Invoke(PlayerName);
        hostGroup.AddChild(saved);
        var saves = new CheckBox { Text = Texts.Key("lan.live-saves") };
        saves.Toggled += enabled => AllowLiveClientSaves = enabled;
        hostGroup.AddChild(saves);

        var discoverGroup = new VBoxContainer();
        discoverGroup.AddThemeConstantOverride("separation", UiSpacing.Gap);
        groups.AddChild(discoverGroup);
        discoverGroup.AddChild(new Label { Text = Texts.Key("lan.discover.group"), ThemeTypeVariation = UiTheme.HeadingLabel });
        _gamesScroll.AddChild(_games);
        discoverGroup.AddChild(_gamesScroll);
        ShowGames([]);

        var join = new Button { Text = Texts.Line("lan.join") };
        join.Pressed += JoinTyped;
        _address.TextSubmitted += _ => JoinTyped();
        var addressRow = discoverGroup.AddRow(Texts.Line("lan.address"), _address, 140);
        addressRow.AddChild(join);
        discoverGroup.AddChild(_message);

        var back = new Button { Text = Texts.Line("lan.back") }.WithIcon(UiIcon.ArrowLeft, keepText: true);
        back.Pressed += () => BackRequested?.Invoke();
        rows.AddChild(Screens.ButtonRow(back));
        host.CallDeferred(Control.MethodName.GrabFocus);
    }

    private string PlayerName => _name.Text.Trim().Length > 0 ? _name.Text.Trim() : Texts.Line("lan.player");

    /// <summary>The games found; one button each, which joins it.</summary>
    public void ShowGames(IReadOnlyList<LanGameListing> games)
    {
        _games.ClearChildren(detach: true);
        if (games.Count == 0)
        {
            _games.AddChild(new Label { Text = Texts.Line("lan.search") });
            return;
        }

        foreach (var game in games)
        {
            var button = new Button { Text = game.Text, Disabled = !game.CanJoin, Alignment = HorizontalAlignment.Left, TooltipText = game.Address };
            button.Pressed += () => JoinRequested?.Invoke(PlayerName, game.Address);
            _games.AddChild(button);
        }
    }

    /// <summary>Why something did not work (a port in use, an address that does not read).</summary>
    public void ShowMessage(string text) => _message.Text = text;

    private void JoinTyped()
    {
        if (_address.Text.Trim().Length == 0)
        {
            ShowMessage(Texts.Line("lan.enter.address"));
            return;
        }

        JoinRequested?.Invoke(PlayerName, _address.Text.Trim());
    }
}
