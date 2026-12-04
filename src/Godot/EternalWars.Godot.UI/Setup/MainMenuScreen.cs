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

    private readonly Button _continue = new() { Text = "Continue", Disabled = true, FocusMode = FocusModeEnum.None, TooltipText = "No saved game yet." };
    private readonly Button _newGame = new() { Text = "New game" };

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

    public event Action? QuitRequested;

    public MainMenuScreen()
    {
        this.UseMenuPanel();
        var rows = new VBoxContainer { CustomMinimumSize = UiSizes.Width(320) };
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        var title = new Label { Text = "Eternal Wars", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", UiFonts.MenuTitleSize);
        rows.AddChild(title);
        rows.AddChild(UiSpacing.Space(UiSpacing.Gap));

        rows.AddChild(Item(_continue, () => ContinueRequested?.Invoke()));
        rows.AddChild(Item(_newGame, () => NewGameRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Load" }, () => LoadRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Multiplayer", TooltipText = "Host a game on this network, or join one" }, () => MultiplayerRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Prologue", TooltipText = "Learn the game on a small map, with hints; the first map of Border Watch" }, () => PrologueRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Campaign", TooltipText = "Maps played one after another, heroes carried from one to the next" }, () => CampaignRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Watch a replay", TooltipText = "Play back a saved replay or a save, on the map and in battles" }, () => WatchRequested?.Invoke()));
        rows.AddChild(Item(new Button { Text = "Leaderboard" }, () => LeaderboardRequested?.Invoke()));
        rows.AddChild(UiSpacing.Space(UiSpacing.Gap));
        rows.AddChild(Item(new Button { Text = "Quit" }, () => QuitRequested?.Invoke()));
        _newGame.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Offers Continue for the newest save, described by <paramref name="latest"/> (its name, map and date); null leaves it disabled.</summary>
    public void ShowContinue(string? latest)
    {
        _continue.Disabled = latest is null;
        _continue.FocusMode = latest is null ? FocusModeEnum.None : FocusModeEnum.All;
        _continue.TooltipText = latest is null ? "No saved game yet." : $"Load the newest save: {latest}";
        (latest is null ? _newGame : _continue).CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Ready()
    {
        // Vertically centred on the left of the picture, growing both ways as the column does.
        GrowVertical = GrowDirection.Both;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft, LayoutPresetMode.Minsize, (int)LeftMargin);
    }

    private static Button Item(Button button, Action pressed)
    {
        button.Pressed += pressed;
        return button;
    }

}
