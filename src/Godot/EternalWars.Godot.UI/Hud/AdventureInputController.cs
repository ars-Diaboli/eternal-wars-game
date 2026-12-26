using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The mouse and keys on the adventure map for the player whose turn it is, and the selected hero. Click an own hero to select it, click a tile
/// to preview the route (markers coloured by day), click the same tile again to go. A hero under way (<see cref="HeroWalks"/>, ADR-761) stops
/// on a map click or Escape and keeps its destination (ADR-770). An armed adventure spell casts on the next clicked cell.
/// Right click clears the preview (and the armed spell) and opens the information window of what is there (ADR-154). Keys: arrows/numpad
/// step, and the hotkey table's (<see cref="AdventureHotkeys"/>): Tab next hero, T next town, H hero screen, C spell book, K kingdom, Q quest
/// log, P puzzle map, G dig, L switch level, M marketplace, Space move along the route, Z end turn (Z answers its question, as Enter does). Results, and the name of what the pointer
/// is over, go to the HUD's status line.
/// </summary>
public sealed partial class AdventureInputController(
    GameSession session, MapViewContext context, AdventureWorldView world, StrategyCamera camera, AdventureHud hud, InfoWindow info, HeroWalks walks)
{
    private HeroRoutePlans Plans => session.RoutePlans;

    public HeroId? PlannedHero(PlayerId player) => Plans.ForTurn(player);

    public void RefreshRoute()
    {
        var player = session.State.CurrentPlayer.Id;
        if (_travel is not null || SelectedHero is not { } hero || walks.DestinationOf(hero) is not null || !world.Visible
            || context.Viewer != player || !context.PlaysHere(player)
            || Plans.Destination(player, hero) is null) return;

        if (Plans.Remaining(player, hero) is { } path)
        {
            world.PathPreview.Show(path, AdventureCursors.RouteEndOf(session.State, player, path));
        }
        else if (Plans.Destination(player, hero) is { } blocked)
        {
            world.PathPreview.ShowBlocked(blocked);
        }
        else
        {
            world.PathPreview.Clear();
        }
    }

    private PlayerId? _sentBy;

    /// <summary>The hero and the aimed adventure spell waiting for its cell (Dimension Door, Distant Vision, Eavesdrop, Town Portal II): the next map click casts it there.</summary>
    private (HeroId Hero, string Spell)? _aimedSpell;

    /// <summary>The cell last named on the status line.</summary>
    private MapPosition? _hovered;

    /// <summary>The cell and the state the cursor was last chosen for (ADR-204); cleared when a selection, a spell or a move may change it.</summary>
    private MapPosition? _cursorCell;
    private bool _cursorHeld;

    /// <summary>The own hero the keys and clicks move; null for none.</summary>
    public HeroId? SelectedHero { get; private set; }

    /// <summary>Handles an unhandled input event on the map (no battle, menu or question in the way); true when it was the map's.</summary>
    public bool Handle(InputEvent @event)
    {
        if (hud.QuestScreen.Visible && @event is InputEventKey { Pressed: true, Echo: false } closeQuests && ActionOf(closeQuests) == AdventureAction.Quests)
        {
            hud.QuestScreen.Visible = false;
            camera.IgnoreHeldKeys(); // Q also turns the camera; this press only closes the log
            return true;
        }

        if (hud.PuzzleScreen.Visible && @event is InputEventKey { Pressed: true, Echo: false } closePuzzle && ActionOf(closePuzzle) == AdventureAction.PuzzleMap)
        {
            hud.PuzzleScreen.Visible = false;
            return true;
        }

        if (hud.IsScreenOpen)
        {
            return false; // a full-screen panel takes the input (Escape closes it)
        }

        if (@event is InputEventMouseMotion motion)
        {
            ShowHover(motion.Position);
            return false; // the camera and the HUD see the pointer too
        }

        if (session.State.PendingDecision is not null || hud.HoldsMap)
        {
            return false; // a question or a card is open, or the hero is on the way to it (ADR-754)
        }

        if ((_travel is not null || _pending is not null) && @event is InputEventKey { Pressed: true } pressed
            && ActionOf(pressed) != AdventureAction.EndTurn) return true;

        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                if (MapSpace.PickTile(camera, click.Position, session.State.Map, context.Level) is { } tile && session.State.Map.Contains(tile))
                {
                    ClickTile(tile);
                }

                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } rightClick:
                world.PathPreview.Clear();
                if (SelectedHero is { } cancelled) Plans.Forget(session.State.CurrentPlayer.Id, cancelled);
                _aimedSpell = null;
                RefreshCursor();
                if (MapSpace.PickTile(camera, rightClick.Position, session.State.Map, context.Level) is { } pointed
                    && InfoSheets.MapCell(session.State, session.State.CurrentPlayer.Id, pointed, info.Detailed) is { } sheet)
                {
                    info.Open(sheet, rightClick.Position);
                }

                break;
            case InputEventKey { Pressed: true } key when ActionOf(key) == AdventureAction.NextHero:
                SelectNextHero();
                break;
            case InputEventKey { Pressed: true } key when ActionOf(key) == AdventureAction.NextTown:
                hud.OpenNextTown();
                break;
            case InputEventKey { Pressed: true } key when ActionOf(key) == AdventureAction.HeroScreen:
                hud.ShowHero(SelectedHero);
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.SpellBook && context.PlaysHere(session.State.CurrentPlayer.Id):
                hud.OpenSpellBook(SelectedHero);
                break;
            case InputEventKey { Pressed: true } key when ActionOf(key) == AdventureAction.Kingdom && context.PlaysHere(session.State.CurrentPlayer.Id):
                hud.KingdomScreen.Open(session.State.CurrentPlayer.Id);
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.Quests && context.PlaysHere(session.State.CurrentPlayer.Id):
                hud.QuestScreen.Open(session.State.CurrentPlayer.Id);
                camera.IgnoreHeldKeys(); // Q also turns the camera; this press only opens the log
                break;
            case InputEventKey { Pressed: true } key when ActionOf(key) == AdventureAction.SwitchLevel:
                context.SetLevel((context.Level + 1) % session.State.Map.Levels);
                camera.FocusOn(MapSpace.ToWorld(new MapPosition(session.State.Map.Width / 2, session.State.Map.Height / 2, context.Level)));
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.PuzzleMap && context.PlaysHere(session.State.CurrentPlayer.Id):
                hud.PuzzleScreen.Open(session.State.CurrentPlayer.Id);
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.Dig && context.PlaysHere(session.State.CurrentPlayer.Id):
                Dig();
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.Marketplace && context.PlaysHere(session.State.CurrentPlayer.Id):
                hud.OpenMarketplace();
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.Move && context.PlaysHere(session.State.CurrentPlayer.Id):
                MoveAlongRoute();
                break;
            case InputEventKey { Pressed: true, Echo: false } key when ActionOf(key) == AdventureAction.EndTurn:
                hud.RequestEndTurn();
                break;
            case InputEventKey { Pressed: true } key when hud.IsMapCovered && KeyboardDirections.ToDirection(key.Keycode) is not null:
                break; // the hero waits for the window to close (ADR-761): the steps would all come then
            case InputEventKey { Pressed: true } key when SelectedHero is { } hero && KeyboardDirections.ToDirection(key.Keycode) is { } direction:
                world.PathPreview.Clear();
                _sentBy = context.Viewer;
                var down = key.Keycode;
                walks.Step(session.State.CurrentPlayer.Id, hero, direction, key.Echo ? () => Input.IsKeyPressed(down) : null);
                break;
            default:
                return false;
        }

        return true;
    }

    /// <summary>
    /// What the pointer is over goes to the status line (ADR-186): the name the information window would give, once per cell. The hover card
    /// beside the pointer names another player as the owner where that line tells something else (ADR-755). The cursor says what a click would
    /// do there (ADR-204).
    /// </summary>
    private void ShowHover(Vector2 pointer)
    {
        var cell = MapSpace.PickTile(camera, pointer, session.State.Map, context.Level);
        context.Point(hud.IsHeld || _aimedSpell is not null ? null : cell);
        if (cell != _cursorCell || hud.IsHeld != _cursorHeld)
        {
            (_cursorCell, _cursorHeld) = (cell, hud.IsHeld);
            GameCursors.Show(_cursorHeld ? GameCursor.Pointer : CursorAt(cell)); // held: a click does nothing here (ADR-754)
        }

        if (cell == _hovered && !hud.StatusBar.ControlSubject)
        {
            hud.FollowHover(pointer);
            return; // named already, unless a HUD control took the subject since
        }

        _hovered = cell;
        // In the words of whoever the map is drawn for: in a computer's turn, or the hot-seat handover, not the player whose turn it is.
        var viewer = context.Viewer ?? session.State.CurrentPlayer.Id;
        hud.ShowHover(cell is { } pointed ? MapDescriptions.At(session.State, viewer, pointed) : null, pointer);
    }

    /// <summary>
    /// The cursor over <paramref name="cell"/>: busy on a turn not played here, else what the chosen hero would do there, with the days its route
    /// takes (ADR-204).
    /// </summary>
    private CursorChoice CursorAt(MapPosition? cell)
    {
        var player = session.State.CurrentPlayer.Id;
        if (!context.PlaysHere(player))
        {
            return GameCursor.Busy;
        }

        if (cell is not { } pointed)
        {
            return GameCursor.Pointer;
        }

        var hero = SelectedHero is { } chosen && session.State.HeroesOf(player).Any(h => h.Id == chosen) ? chosen : (HeroId?)null;
        if (_aimedSpell is null)
        {
            pointed = AdventureCursors.RouteTarget(session.State, player, pointed);
        }

        var turns = hero is { } id && _aimedSpell is null && session.State.Map.Contains(pointed) ? session.Queries.HoverTurns(id, pointed) : null;
        return AdventureCursors.ForHover(session.State, player, hero, pointed, turns, _aimedSpell is not null);
    }

    /// <summary>
    /// Another player takes the screen (hot-seat): the cell under the pointer was named in the last one's words, with what only they know, so it
    /// is named again at the next pointer move. A spell the last one aimed is not the next one's to cast.
    /// </summary>
    public void ForgetHover()
    {
        _hovered = null;
        _aimedSpell = null;
        RefreshCursor();
        hud.ForgetHover();
    }

    /// <summary>The cursor is chosen again at the next pointer move (a selection, a spell or a move changed what a click does).</summary>
    private void RefreshCursor() => _cursorCell = null;

    /// <summary>Selects <paramref name="hero"/> (none: null) in the world and the hero list; <paramref name="focus"/> moves the camera to it.</summary>
    public void Select(HeroId? hero, bool focus)
    {
        SelectedHero = hero;
        RefreshCursor();
        world.Select(hero);
        world.PathPreview.Clear();
        hud.ShowSelected(hero);
        if (hero is { } selected && context.Viewer is { } viewer)
        {
            Plans.Select(viewer, selected);
            RefreshRoute();
        }
        if (hero is { } id && focus)
        {
            var position = session.State.GetHero(id).Position;
            var levelChanged = context.Level != position.Level;
            context.SetLevel(position.Level);
            if (levelChanged)
            {
                camera.FocusOn(MapSpace.ToWorld(position)); // another level: no way to glide there
            }
            else
            {
                camera.GlideTo(MapSpace.ToWorld(position)); // ADR-485: the next hero, a new turn's first
            }
        }
    }

    /// <summary>An adventure spell armed on the hero screen: the next map click casts it there.</summary>
    public void Aim(HeroId hero, string spell)
    {
        _aimedSpell = (hero, spell);
        RefreshCursor();
    }

    /// <summary>The selected hero digs where it stands (ADR-140): a whole day's movement, for the Grail.</summary>
    public void Dig()
    {
        if (SelectedHero is not { } hero)
        {
            hud.Status.Text = Texts.Key("hud.input-controller.no-digger");
            return;
        }

        world.PathPreview.Clear();
        Execute(new DigCommand(session.State.CurrentPlayer.Id, hero));
    }

    private void ClickTile(MapPosition tile)
    {
        var state = session.State;
        var player = state.CurrentPlayer.Id;
        RefreshCursor();
        if (_aimedSpell is { } aimed)
        {
            _aimedSpell = null;
            world.PathPreview.Clear();
            walks.CallOff(aimed.Hero);
            Execute(new CastAdventureSpellCommand(player, aimed.Hero, aimed.Spell, tile));
            return;
        }

        tile = AdventureCursors.RouteTarget(state, player, tile);
        // Another own hero the selected one can reach is a meeting (ADR-153, ADR-465): the route to it, and the second click walks there and
        // opens the exchange, as the cursor's exchange mark promises. Otherwise a click on an own hero selects it (the hero list does too).
        if (state.HeroAt(tile) is { } clicked && clicked.Owner == player
            && (SelectedHero is not { } selected || selected == clicked.Id || session.Queries.FindPath(selected, tile) is null))
        {
            Select(clicked.Id, focus: false);
            return;
        }

        if (SelectedHero is not { } hero || walks.DestinationOf(hero) == tile)
        {
            return; // none chosen, or it is on its way there
        }

        // Second click on the previewed destination: go.
        if (world.PathPreview.Path is { } planned && planned.Hero == hero && planned.Destination == tile)
        {
            Send(hero, tile);
        }
        else if (!Plan(hero, tile))
        {
            world.PathPreview.ShowBlocked(tile);
            hud.Status.Text = Texts.Key("hud.input-controller.no-route");
        }
    }

    /// <summary>
    /// Shows the route of <paramref name="hero"/> to <paramref name="tile"/>, from the tile it stands on or is stepping onto: a new destination
    /// stops a hero under way. False when there is none; the hero then walks on.
    /// </summary>
    private bool Plan(HeroId hero, MapPosition tile)
    {
        var state = session.State;
        if (Plans.Plan(state.CurrentPlayer.Id, hero, tile) is not { } path)
        {
            return false;
        }

        walks.CallOff(hero);
        world.PathPreview.Show(path, path.Steps.Count == 0 ? RouteEnd.None : AdventureCursors.RouteEndOf(state, state.CurrentPlayer.Id, path));
        hud.Status.Text = path.MovementOnArrival is { } remaining
            ? Texts.Line("route.arrival", ("days", path.Turns), ("points", remaining))
            : MoveOutcomeText.Route(path);
        return true;
    }

    /// <summary>The hero walks the route shown, a step at a time (ADR-761); the status line says how it went once it has (<see cref="ShowOutcome"/>).</summary>
    private void Send(HeroId hero, MapPosition destination)
    {
        world.PathPreview.Clear();
        RefreshHover();
        _sentBy = context.Viewer;
        if (session.State.GetHero(hero).IsFlying && session.Queries.FindPath(hero, destination) is { } path)
        {
            Travel(path);
        }
        else
        {
            walks.Walk(session.State.CurrentPlayer.Id, hero, destination);
        }
    }

    /// <summary>Move (the button, Space): the selected hero walks the route shown on the map; the status line says why not.</summary>
    public void MoveAlongRoute()
    {
        if (_travel is not null || _pending is not null || Moving) return;
        var hero = SelectedHero is { } id ? session.State.HeroesOf(session.State.CurrentPlayer.Id).FirstOrDefault(h => h.Id == id) : null;
        var route = world.PathPreview.Path;
        if (AdventureActionGrid.MoveRefusal(hero, route) is { } refusal)
        {
            hud.Status.Text = refusal + ".";
            return;
        }

        Send(hero!.Id, route!.Destination);
    }

    /// <summary>
    /// The hotkey table (ADR-309) by Godot key. Each name is parsed when the controller's type first loads, so a name that is not a
    /// <see cref="Key"/> fails at start rather than leaving its key dead.
    /// </summary>
    private static readonly Dictionary<Key, AdventureAction> HotkeyActions = AdventureHotkeys.All.ToDictionary(h => Enum.Parse<Key>(h.Key), h => h.Action);

    /// <summary>The action the hotkey table puts on <paramref name="key"/>; null for none.</summary>
    private static AdventureAction? ActionOf(InputEventKey key) => HotkeyActions.TryGetValue(key.Keycode, out var action) ? action : null;

    private void SelectNextHero()
    {
        var heroes = session.State.HeroesOf(session.State.CurrentPlayer.Id).Select(h => h.Id).ToList();
        if (heroes.Count > 0)
        {
            var next = SelectedHero is { } current ? heroes[(heroes.IndexOf(current) + 1) % heroes.Count] : heroes[0];
            Select(next, focus: true);
        }
    }

    /// <summary>The status line says how <paramref name="command"/> went, unless it ended the player's turn and the next one has the screen.</summary>
    private void Execute(GameCommand command)
    {
        _sentBy = context.Viewer;
        ShowOutcome(session.Execute(command));
    }

    /// <summary>The status line says how the last command went, or a hero's walk, once it has ended or stopped on the way.</summary>
    public void ShowOutcome(CommandResult result)
    {
        RefreshHover();
        if (context.Viewer == _sentBy)
        {
            hud.Status.Text = MoveOutcomeText.Of(result);
        }
    }

    /// <summary>The pointer can stay still while the object beneath it is collected: what it is over is named again at its next move.</summary>
    private void RefreshHover()
    {
        RefreshCursor();
        _hovered = null;
        hud.ShowHover(null, Vector2.Zero);
    }
}
