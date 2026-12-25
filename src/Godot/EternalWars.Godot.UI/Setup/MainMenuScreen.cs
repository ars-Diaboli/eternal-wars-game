using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// The main menu the game opens on (ADR-101, UI-2, ADR-163): Continue, New game, Load, Multiplayer, Campaign, Watch a replay, Leaderboard,
/// Quit, in a column on the left of the <see cref="MenuBackground"/>. Continue loads the newest save (it names it in its tooltip); without one
/// it is disabled. Multiplayer opens the LAN games (ADR-194), Campaign the campaigns (ADR-241), Watch a replay the replay viewer (ADR-164);
/// disabled buttons take no focus, so the arrow keys move between the ones that work. Continue has the focus when there is a save, else New
/// game, so Enter picks it.
/// </summary>
public partial class MainMenuScreen : PanelContainer
{
    /// <summary>The menu column's distance from the window's left edge.</summary>
    public const float LeftMargin = 96;

    private readonly Button _continue = new() { Text = Texts.Key("menu.continue"), Disabled = true, FocusMode = FocusModeEnum.None, TooltipText = Texts.Key("menu.continue.none") };
    private readonly Button _newGame = new() { Text = Texts.Key("menu.new-game") };
    private readonly Button _settings = new() { Text = Texts.Key("game-menu.tab.settings") };

    public event Action? ContinueRequested;

    public event Action? NewGameRequested;

    public event Action? LoadRequested;

    /// <summary>"Multiplayer": hosting or joining a LAN game (ADR-194).</summary>
    public event Action? MultiplayerRequested;

    /// <summary>"Campaign": the campaigns to play (ADR-241).</summary>
    public event Action? CampaignRequested;

    /// <summary>The prologue, the game's tutorial (ADR-474).</summary>
    public event Action? PrologueRequested;

    /// <summary>"Watch a replay": the replay viewer's list of replays and saves (ADR-164).</summary>
    public event Action? WatchRequested;

    public event Action? LeaderboardRequested;

    public event Action? SettingsRequested;

    public event Action? QuitRequested;

    public MainMenuScreen()
    {
        this.UseMenuPanel();
        var rows = new VBoxContainer { CustomMinimumSize = UiSizes.Width(320) };
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        var title = new Label { Text = Texts.Key("menu.title"), HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", UiFonts.MenuTitleSize);
        title.AddThemeFontOverride("font", UiFonts.Heading ?? ThemeDB.FallbackFont);
        title.AddThemeColorOverride("font_color", UiTheme.Accent);
        rows.AddChild(title);
        rows.AddChild(UiSpacing.Space(UiSpacing.Gap));

        rows.AddChild(Item(_continue, () => ContinueRequested?.Invoke()));
        rows.AddChild(Item(_newGame, () => NewGameRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.load") }, () => LoadRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.multiplayer"), TooltipText = Texts.Key("menu.multiplayer.tip") }, () => MultiplayerRequested?.Invoke()));
        rows.AddChild(new HSeparator());
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.prologue"), TooltipText = Texts.Key("menu.prologue.tip") }, () => PrologueRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.campaign"), TooltipText = Texts.Key("menu.campaign.tip") }, () => CampaignRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.watch"), TooltipText = Texts.Key("menu.watch.tip") }, () => WatchRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.leaderboard") }, () => LeaderboardRequested?.Invoke()));
        rows.AddChild(Item(_settings, () => SettingsRequested?.Invoke()));
        rows.AddChild(UiSpacing.Space(UiSpacing.Section));
        rows.AddChild(Item(new Button { Text = Texts.Key("menu.quit") }, () => QuitRequested?.Invoke()));
        _newGame.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void ReturnFromSettings()
    {
        Show();
        _settings.GrabFocus();
    }

    /// <summary>
    /// Offers Continue for the newest save, described by <paramref name="latest"/> (its name, map and date); null leaves it disabled. It is asked
    /// again when the language changes, which this menu's settings do while it waits.
    /// </summary>
    public void ShowContinue(Func<string?> latest)
    {
        var none = latest() is null;
        _continue.Visible = !none;
        _continue.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
        _continue.CustomMinimumSize = UiSizes.Size(0, 48);
        _continue.Disabled = none;
        _continue.FocusMode = none ? FocusModeEnum.None : FocusModeEnum.All;
        _continue.Rewritten(b => b.TooltipText = latest() is { } save ? Texts.Line("menu.continue.newest", ("save", save)) : Texts.Key("menu.continue.none"));
        (none ? _newGame : _continue).CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Ready()
    {
        // Vertically centred on the left of the picture, growing both ways as the column does.
        GrowVertical = GrowDirection.Both;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft, LayoutPresetMode.Minsize, (int)LeftMargin);
    }

    private static Button Item(Button button, Action pressed)
    {
        button.CustomMinimumSize = UiSizes.Size(0, 38);
        button.Pressed += pressed;
        return button;
    }

}
