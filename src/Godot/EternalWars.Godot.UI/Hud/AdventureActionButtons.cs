using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The adventure HUD's action buttons (ADR-309, ADR-316): two rows of four square icon buttons, in <see cref="AdventureActionGrid.Order"/>:
/// Move, spell book, kingdom, quests; puzzle map, dig, marketplace, menu. Each one's name and key ("Dig [G]") go to the status bar on hover. A
/// button whose action cannot be taken now is greyed, with the reason after its name; they follow the selected hero, its route, the towns and
/// the turn. In the replay viewer the ones that would issue a command or open a hero's screens stay greyed.
/// </summary>
internal sealed partial class AdventureActionButtons : GridContainer
{
    /// <summary>An action button's icon side; the button is a square round it.</summary>
    private const int ActionIconSize = 36;

    private GameSession _session = null!;
    private AdventureWorldView _world = null!;
    private Func<Hero?> _hero = null!;
    private bool _playing;
    private Button _moveButton = null!;
    private Button _bookButton = null!;
    private Button _digButton = null!;
    private Button _marketButton = null!;

    public AdventureActionButtons()
    {
        Name = "Actions";
        Columns = AdventureActionGrid.Columns;
        AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        AddThemeConstantOverride("v_separation", UiSpacing.Cell);
    }

    /// <summary>Why the Marketplace button is greyed (its tooltip); null when it can be pressed.</summary>
    public string? MarketplaceRefusal => _marketButton.Disabled ? _marketButton.TooltipText : null;

    /// <summary>
    /// The buttons for <paramref name="session"/>; <paramref name="hero"/> gives the selected hero when it is the current player's (null: none),
    /// <paramref name="pressed"/> takes each press.
    /// </summary>
    public void Bind(GameSession session, AdventureWorldView world, bool playing, Func<Hero?> hero, Action<AdventureAction> pressed)
    {
        (_session, _world, _playing, _hero) = (session, world, playing, hero);
        var buttons = new Dictionary<AdventureAction, Button>();
        foreach (var action in AdventureActionGrid.Order)
        {
            buttons[action] = AddAction(action, Icon(action), () => pressed(action), Tooltip(action));
        }

        _moveButton = buttons[AdventureAction.Move];
        _bookButton = buttons[AdventureAction.SpellBook];
        _digButton = buttons[AdventureAction.Dig];
        _marketButton = buttons[AdventureAction.Marketplace];
        Refresh();
        new RefreshScheduler(this, Refresh) // once at the end of the frame, however many of these a command published (ADR-546)
            .On<TownBuilt>(session.Events)
            .On<ObjectOwnerChanged>(session.Events, e => e.Kind == MapObjectKind.Town)
            .On<TurnStarted>(session.Events)
            .On<SpellBookBought>(session.Events)
            .On<HeroDefeated>(session.Events)
            .On<HeroDismissed>(session.Events);

        // Move follows the route shown on the map.
        this.WhileInTree(() => world.PathPreview.Shown += OnRouteChanged, () => world.PathPreview.Shown -= OnRouteChanged);
        this.WhileInTree(() => world.PathPreview.Cleared += Refresh, () => world.PathPreview.Cleared -= Refresh);
    }

    private void OnRouteChanged(Core.Domain.Pathfinding.HeroPath _) => Refresh();

    private static UiIcon Icon(AdventureAction action) => action switch
    {
        AdventureAction.Move => UiIcon.Move,
        AdventureAction.SpellBook => UiIcon.SpellBook,
        AdventureAction.Kingdom => UiIcon.Kingdom,
        AdventureAction.Quests => UiIcon.Quests,
        AdventureAction.PuzzleMap => UiIcon.PuzzleMap,
        AdventureAction.Dig => UiIcon.Dig,
        AdventureAction.Marketplace => UiIcon.Marketplace,
        AdventureAction.Menu => UiIcon.Menu,
        _ => throw new InvalidOperationException($"No button for {action}"),
    };

    /// <summary>The tooltip of a button that is never greyed; <see cref="Refresh"/> gives the others theirs.</summary>
    private static string Tooltip(AdventureAction action) => action switch
    {
        AdventureAction.Kingdom => Texts.Key("hud.action-buttons.kingdom"),
        AdventureAction.Quests => Texts.Key("hud.action-buttons.quests"),
        AdventureAction.PuzzleMap => Texts.Key("hud.action-buttons.puzzle-map"),
        AdventureAction.Menu => Texts.Key("hud.action-buttons.menu"),
        _ => "",
    };

    private Button AddAction(AdventureAction action, UiIcon icon, Action pressed, string tooltip)
    {
        var button = new Button { TooltipText = tooltip, FocusMode = FocusModeEnum.None }.WithIcon(icon, ActionIconSize)
            .WithLabel(() => AdventureHotkeys.Of(action).Hint);
        var side = ActionIconSize + (2 * UiIcons.IconPadding);
        button.CustomMinimumSize = new Vector2(side, side); // square (ADR-310)
        button.SizeFlagsHorizontal = SizeFlags.Fill;
        UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding); // the theme's wider margins would stretch it
        button.Pressed += pressed;
        AddChild(button);
        return button;
    }

    /// <summary>Enables the buttons that depend on the selected hero, the towns or the replay viewer, and says why the others are not.</summary>
    public void Refresh()
    {
        var hero = _hero();
        var noHero = hero is null ? Texts.Line("hud.action-buttons.no-hero") : null;
        Enable(_moveButton, _playing ? AdventureActionGrid.MoveRefusal(hero, _world.PathPreview.Path) : Texts.Line("hud.not-in-replay"),
            Texts.Line("hud.action-buttons.move"));
        Enable(_bookButton, !_playing ? Texts.Line("hud.not-in-replay")
            : noHero ?? (hero!.HasSpellBook ? null : Texts.Line("hud.action-buttons.no-spell-book", ("hero", hero.Name))));
        Enable(_digButton, _playing ? noHero : Texts.Line("hud.not-in-replay"), Texts.Line("hud.action-buttons.dig"));
        Enable(_marketButton,
            !_playing ? Texts.Line("hud.not-in-replay") : MarketplacePanel.CanOpenFromTowns(_session.State) ? null : Texts.Line("hud.action-buttons.no-marketplace"),
            Texts.Line("hud.action-buttons.trade"));
    }

    private static void Enable(Button button, string? refusal, string tooltip = "")
    {
        button.Disabled = refusal is not null;
        button.TooltipText = refusal ?? tooltip;
    }
}
