using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The adventure map's HUD (ADR-050, ADR-186, ADR-309): this layer holds the map's parts as the "Layout" tab's mirror places them (the minimap
/// and the town list in the side column, the hero list at the other edge, the turn banner at the top centre, and the bottom row: the selected
/// hero's card and army, the 2×5 action buttons and End turn), the <see cref="StatusBar"/> along the bottom (the subject, the detail and the
/// calendar) and the <see cref="TopBar"/> with the resources (both on a layer over the full-screen panels), the questions and notices in
/// the middle of the screen (the map dimmed behind them and the LAN pause card), and the hover card beside the pointer that names another
/// player as the owner (<see cref="HoverCard"/>); a second layer above it, added beside it, holds the full-screen panels (town, hero, exchange,
/// dwelling, marketplace, services, Thieves' Guild, tavern, kingdom, quest log, puzzle map, intel) and the spell book. A hero stepping into an own
/// town, a dwelling, a marketplace or a service opens its screen. In the replay viewer (<c>playing</c> false) nothing here issues a command:
/// no End turn, questions or exchange; Move and the hero, spell book, Dig and Marketplace buttons are disabled, and the town list only moves
/// the camera (ADR-164). It composes its parts (ADR-455): the <see cref="AdventureMinimap"/>, the <see cref="AdventureActionButtons"/>, the
/// <see cref="EndTurnQuestionPanel"/>, the screens' <see cref="AdventureScreenLayer"/> and the <see cref="GameFlowStatus"/> lines.
/// </summary>
public partial class AdventureHud : CanvasLayer
{
    /// <summary>How wide the questions and notices in the middle of the screen are.</summary>
    private const float PopUpWidth = 520;

    private GameSession _session = null!;
    private MapViewContext _context = null!;
    private Callable _clearPointOverHud;
    private readonly UnreadNews _news = new();
    private StrategyCamera _camera = null!;
    private AdventureHudLayout _layout = null!;
    private AdventureScreenLayer _screens = null!;
    private AdventureActionButtons _actions = null!;
    private AdventureMinimap _minimap = null!;
    private EndTurnQuestionPanel _endTurnQuestion = null!;
    private Control _popUps = null!;
    private ColorRect _dim = null!;
    private Control _hold = null!;
    private MapObjectVisited? _visiting; // the hero is still walking there
    private MapObjectVisited? _visited; // its screen opens once the cards of the visit are read
    private DecisionPanel? _decisions;
    private NoticePanel? _notices;
    public event Action<Core.Domain.Commands.GameCommand>? HintSkipped;
    private Control _cardFrame = null!;
    private Control _armyFrame = null!;
    private bool _paused;
    private bool _playing;
    private HeroId? _selected;

    public AdventureHud()
    {
        Name = "Hud";
    }

    /// <summary>A hero was picked in the hero list.</summary>
    public event Action<HeroId>? HeroSelected;

    /// <summary>The Dig button (ADR-140).</summary>
    public event Action? DigRequested;

    /// <summary>The Move button (ADR-309): the selected hero walks the route shown on the map.</summary>
    public event Action? MoveRequested;

    /// <summary>An adventure spell was armed on the hero screen and waits for its cell; the status line says what to click.</summary>
    public event Action<HeroId, string>? SpellAimed;

    /// <summary>The Menu action button (F10): the app opens or closes its game menu.</summary>
    public event Action? MenuRequested;

    /// <summary>The HUD's parts were placed again, or a full screen opened or closed: the chat's place may have moved, or be covered.</summary>
    public event Action? ChatPlaceChanged;

    /// <summary>The status line on the status bar: the HUD's and the map's messages.</summary>
    public Label Status => StatusBar.Message;

    /// <summary>The stripe along the bottom of the screen (ADR-186, ADR-309): the subject, the detail and the calendar.</summary>
    public StatusBar StatusBar { get; private set; } = null!;

    /// <summary>The resources in the top corner away from the minimap (ADR-309).</summary>
    public ResourceTopBar TopBar { get; private set; } = null!;

    public HeroListPanel HeroList { get; private set; } = null!;

    /// <summary>The town screen (ADR-246, ADR-296); today's <see cref="TownPanel"/> stays in the 2D harness as a tool (TOWN-16).</summary>
    public TownScreen.TownScreenPanel TownScreen => _screens.TownScreen;

    /// <summary>The hero screen (ADR-407).</summary>
    public HeroScreenPanel HeroScreen => _screens.HeroScreen;

    public KingdomOverviewPanel KingdomScreen => _screens.KingdomScreen;

    public QuestLogPanel QuestScreen => _screens.QuestScreen;

    public PuzzleMapPanel PuzzleScreen => _screens.PuzzleScreen;

    /// <summary>A full-screen panel covers the map and takes the input (Escape closes it); the Thieves' Guild and the intel window do not count.</summary>
    public bool IsScreenOpen => _screens.IsScreenOpen;

    /// <summary>A window stands over the map, one that leaves it the input too (<see cref="AdventureScreenLayer.IsMapCovered"/>).</summary>
    public bool IsMapCovered => _screens.IsMapCovered;

    /// <summary>The card beside the pointer that names another player as the owner, where the status bar tells something else (ADR-309, ADR-755).</summary>
    public MapHoverCard HoverCard { get; private set; } = null!;

    /// <summary>Where the LAN chat goes over the map (ADR-309): under the town list, or beside it on a short screen.</summary>
    public Rect2 ChatRect => _layout.ChatRect;

    /// <summary>
    /// A town, hero or exchange screen is open: the chat's place over the map is under it, so the chat stays out of sight until it closes
    /// (ADR-460; <see cref="ChatPlaceChanged"/> comes as one opens or closes).
    /// </summary>
    public bool ScreenOverChat => _screens.FullScreens.Any(s => s.Visible);

    /// <summary>The selected hero's card in the bottom row (ADR-309); hidden with no own hero selected.</summary>
    public SelectedHeroCard HeroCard { get; private set; } = null!;

    /// <summary>The selected hero's army beside its card (ADR-309); hidden with it.</summary>
    public ArmyStrip ArmyStrip { get; private set; } = null!;

    /// <summary>End turn's tile (ADR-309); null in the replay viewer.</summary>
    public TurnPanel? EndTurnTile { get; private set; }

    /// <summary>End turn's question while a hero can still move (ADR-309); hidden otherwise.</summary>
    public PanelContainer EndTurnQuestion => _endTurnQuestion;

    /// <summary>The turn banner at the top centre (ADR-309); null in the replay viewer.</summary>
    public TurnBannerPanel? Banner { get; private set; }

    /// <summary>The minimap's level caption (two-level maps); null on a one-level map.</summary>
    public Button? LevelCaption { get; private set; }

    /// <summary>Whether the app's game menu (F10) is open over the screens: the hero and exchange screens' keys stay off under it.</summary>
    public Func<bool>? MenuOpen { get; set; }

    /// <summary>
    /// Whether the map takes no command (ADR-754): a notice card is open, or a hero is still walking to one or to a question. Neither a click nor
    /// a key moves a hero or ends the turn, so no second window can open over the first. A question that is open holds the game itself.
    /// </summary>
    public bool HoldsMap => _notices?.HoldsMap == true || _decisions?.IsWaiting == true;

    /// <summary>The walks this screen's player orders (ADR-761), for End turn to wait for; null until the map's input is there.</summary>
    public HeroWalks? Walks { get; set; }

    /// <summary>
    /// Whether a hero under way waits on its tile (ADR-761): something holds the map or covers it (a question, a card, a screen or one about to
    /// open, the game menu, a battle, a LAN pause), so nothing happens out of the player's sight.
    /// </summary>
    public bool HoldsWalks =>
        _session.State.PendingDecision is not null || HoldsMap || IsMapCovered || Paused || !Visible || MenuOpen?.Invoke() == true
        || ((_visiting ?? _visited) is { } visit && !IsPassing(visit.Hero) && _screens.HasScreen(visit));

    /// <summary>Whether the hero is only on its way through where it stands: its route goes on (an own garrison's gate).</summary>
    private bool IsPassing(HeroId hero) => Walks?.DestinationOf(hero) is not null;

    /// <summary>Whether the HUD's parts take no click either: the map is held, or a question is open over it.</summary>
    public bool IsHeld => _hold.Visible;

    /// <summary>A LAN game is paused (ADR-195): the map is dimmed behind the pause card.</summary>
    public bool Paused
    {
        get => _paused;
        set
        {
            _paused = value;
            RefreshDim();
        }
    }

    /// <summary>
    /// Whether the map's parts (the info block, the minimap, the lists, the action buttons) and its notices are put away: behind the town
    /// screen's 3D scene (ADR-297), which shows through the screen's main area, as the screen's backdrop hid them before. The status bar
    /// stays; a question hides the town screen, so it shows as usual.
    /// </summary>
    public bool MapPartsHidden
    {
        get => !_layout.Visible;
        set
        {
            _layout.Visible = _popUps.Visible = !value;
            HoverCard.Leave();
            RefreshDim();
        }
    }

    /// <summary>
    /// Builds the HUD for <paramref name="session"/> seen through <paramref name="context"/>, placed as <paramref name="layout"/> says; the
    /// full-screen panels' layer goes into <paramref name="screens"/>. The minimap, the quest log and the town screen move
    /// <paramref name="camera"/>.
    /// </summary>
    public void Bind(
        GameSession session, MapViewContext context, AdventureWorldView world, StrategyCamera camera, bool playing, LayoutSettings layout, Node screens)
    {
        (_session, _context, _camera, _playing) = (session, context, camera, playing);
        _clearPointOverHud = Callable.From(ClearPointOverHud);

        // The side panel's parts (ADR-191), on the side the "Layout" tab's mirror picks (ADR-309): the info block, the minimap, the lists and the action panel.
        _layout = new AdventureHudLayout();
        AddChild(_layout);
        BuildBars(playing);
        var popUps = BuildPopUps(playing);
        // The turn banner at the top centre (ADR-309), put away with the map's other parts; the replay viewer has none.
        if (playing)
        {
            Banner = new TurnBannerPanel();
            _layout.AddChild(Banner);
            Banner.Bind(session);
            var warmup = new PictureWarmup(); // the next people's pictures read before their turns (ADR-531)
            AddChild(warmup);
            warmup.Bind(session.State, context);
        }

        BuildSideParts(playing);
        BuildBottomRow(playing, popUps);

        // The full-screen panels and the windows over the map; a hero of this screen's player visiting an object with a screen opens it.
        _screens = new AdventureScreenLayer();
        screens.AddChild(_screens);
        _screens.Bind(session, context, world, camera, playing, text => Status.Text = text, () => MenuOpen?.Invoke() == true);
        _screens.SpellAimed += (hero, spell) => SpellAimed?.Invoke(hero, spell);
        this.SubscribeWhileInTree<MapObjectVisited>(session.Events, e =>
        {
            if (playing && session.InShownTurn && WalkOwners.IsCurrentPlayers(session.State, e.Hero)) // another person's visit is theirs (ADR-366)
            {
                // At the frame's end: with no walk to play the visit is still being carried out, its cards and questions not yet told.
                _visiting = e;
                context.AfterPlayback(() => Callable.From(() =>
                {
                    if (IsInstanceValid(this))
                    {
                        _visiting = ReferenceEquals(_visiting, e) ? null : _visiting;
                        _visited = e;
                        OpenVisited();
                    }
                }).CallDeferred());
            }
        });
        _actions.Bind(session, world, playing, () => OwnHero(_selected), OnAction);

        // The status bar and the top bar stand over the town, hero and exchange screens too (ADR-204, ADR-309), which stop short of
        // them: their own layer above theirs, shown while the HUD is. While one of those screens is open the top bar runs across it.
        var barLayer = new CanvasLayer { Name = "StatusBarLayer", Layer = 1 };
        screens.AddChild(barLayer);
        StatusBar.Reparent(barLayer, keepGlobalTransform: false);
        TopBar.Reparent(barLayer, keepGlobalTransform: false);
        VisibilityChanged += () => barLayer.Visible = Visible;
        foreach (var screen in _screens.FullScreens)
        {
            screen.VisibilityChanged += () =>
            {
                TopBar.Wide = _screens.FullScreens.Any(s => s.Visible);
                StatusBar.FullWidth = TopBar.Wide;
                // The hero screen's close (ADR-463), else the town screen's while nothing covers it.
                var town = _screens.TownScreen.Visible && _screens.FullScreens.All(s => s == _screens.TownScreen || !s.Visible);
                if (_screens.HeroScreen.Visible)
                {
                    TopBar.ShowClose(_screens.HeroScreen.Close, HeroScreenPanel.CloseLabel);
                }
                else
                {
                    TopBar.ShowClose(town ? _screens.TownScreen.Close : null, Hud.TownScreen.TownScreenPanel.CloseLabel);
                }
                ChatPlaceChanged?.Invoke(); // the chat hides under the screen, or comes back
                _endTurnQuestion.Visible &= !screen.Visible; // a screen opened over it: asked again on the next End turn
                HoverCard.Leave();
            };
        }

        _layout.BottomReserve = StatusBar.Height + StatusBar.BottomOffset; // the bottom parts stand above the status bar
        _layout.Placed += () => ChatPlaceChanged?.Invoke();
        ApplyLayout(layout);
    }

    /// <summary>
    /// The status bar along the bottom (ADR-186, ADR-309): the hints line first, then the messages and what the pointer is over; the calendar
    /// on the right. In the replay viewer it stands above the viewer's bar. The resources are on the top bar.
    /// </summary>
    private void BuildBars(bool playing)
    {
        StatusBar = new StatusBar
        {
            BottomOffset = playing ? 0 : ReplayControlBar.ReservedHeight, // the menu button is one of the action buttons (ADR-210)
        };
        AddChild(StatusBar);
        StatusBar.Bind(_session);
        TopBar = new ResourceTopBar();
        AddChild(TopBar);
        TopBar.Bind(_session, () => _context.ListedPlayer);
        Status.Text = "";
    }

    /// <summary>
    /// The dimmed map, the hover card, and the questions and notices in the middle of the screen, over the map (ADR-186); returns the column
    /// they stand in.
    /// </summary>
    private VBoxContainer BuildPopUps(bool playing)
    {
        // The map behind a question, a notice card, End turn's question and the LAN pause card is dimmed (ADR-309): over the map, under the
        // HUD's parts.
        _dim = new ColorRect { Name = "Dim", Color = UiTheme.WindowDim, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        AddChild(_dim);
        MoveChild(_dim, 0);
        _dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        HoverCard = new MapHoverCard();
        AddChild(HoverCard);
        VisibilityChanged += HoverCard.Leave;
        Callable.From(RefreshDim).CallDeferred(); // once in the tree: a loaded game may already be waiting for an answer

        // Over the HUD's parts while a window holds the screen (ADR-754): it takes their clicks and lets the camera's wheel through.
        _hold = new Control { Name = "Hold", MouseFilter = Control.MouseFilterEnum.Pass, Visible = false };
        AddChild(_hold);
        StatusBar.Cover = _hold;
        _hold.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var middle = new CenterContainer { Name = "PopUps", MouseFilter = Control.MouseFilterEnum.Ignore };
        _popUps = middle;
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var popUps = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(PopUpWidth, 0) };
        popUps.AddThemeConstantOverride("separation", UiSpacing.Gap);
        middle.AddChild(popUps);
        if (playing)
        {
            // A replay answers from the record and has no local player to dismiss queued cards.
            _decisions = new DecisionPanel();
            _decisions.UseOpaqueBackground();
            popUps.AddChild(_decisions);
            _decisions.VisibilityChanged += RefreshDim;
            _decisions.HintSkipped += command => HintSkipped?.Invoke(command);
            _decisions.Refreshed += RefreshDim;
            _decisions.Bind(_session, _context.PlaysHere, () => _context.ShowHints, _context.AfterPlayback);

            _notices = new NoticePanel();
            _notices.UseOpaqueBackground();
            popUps.AddChild(_notices);
            _notices.VisibilityChanged += RefreshDim;
            _notices.Changed += RefreshDim;
            _notices.IsCovered = () => MenuOpen?.Invoke() == true;
            _notices.Bind(_session, _context.PlaysHere, _context.AfterPlayback, TellVisit);
        }
        return popUps;
    }

    /// <summary>
    /// The minimap in the top right, or the top left when mirrored, the town list in its own panel below it; the hero list in its own panel at
    /// the other edge (ADR-309, ADR-313). In the replay viewer the town list only moves the camera (ADR-164).
    /// </summary>
    private void BuildSideParts(bool playing)
    {
        _minimap = new AdventureMinimap();
        _minimap.Bind(_session, _context, _camera, _layout);
        LevelCaption = _minimap.LevelCaption;
        _layout.AddToColumn(_minimap);
        HeroList = new HeroListPanel();
        _layout.SetOpposite(ListFrame("HeroListFrame", HeroList), HeroList);
        HeroList.Bind(_session, () => _context.ListedPlayer);
        HeroList.HeroSelected += hero => HeroSelected?.Invoke(hero);
        var townList = new TownListPanel();
        _layout.SetTownList(ListFrame("TownListFrame", townList), townList);
        townList.Bind(_session, () => _context.ListedPlayer);
        townList.TownSelected += town =>
        {
            if (playing)
            {
                ShowTown(town);
            }
            else if (_session.State.FindObject(town) is { } watched)
            {
                _context.SetLevel(watched.VisitPosition.Level);
                _camera.FocusOn(MapSpace.ToWorld(watched.VisitPosition));
            }
        };
    }

    /// <summary>
    /// The map is dimmed while a question waits (a pending decision's, End turn's), a notice card is open or the LAN game is paused; the hover card
    /// goes. A question and the pause stand before the cards.
    /// </summary>
    private void RefreshDim()
    {
        if (!_session.InShownTurn)
        {
            // Another person's command of a simultaneous day (ADR-366): once the game is back in the turn shown here.
            Callable.From(() =>
            {
                if (IsInstanceValid(this) && IsInsideTree())
                {
                    RefreshDim();
                }
            }).CallDeferred();
            return;
        }

        var question = _decisions?.IsVisibleInTree() == true; // not over the town scene
        var asked = _paused || _endTurnQuestion?.IsVisibleInTree() == true || question;
        _notices?.Cover(asked);
        _dim.Visible = asked || _notices?.IsVisibleInTree() == true;
        var held = _hold.Visible;
        _hold.Visible = HoldsMap || (question && _context.PlaysHere(_session.State.CurrentPlayer.Id)); // not while others fight their battle
        if (_hold.Visible && !held)
        {
            GameCursors.Show(Core.Domain.Cursors.GameCursor.Pointer); // the map offers nothing to do until the window is answered
        }

        if (_dim.Visible)
        {
            _context.Point(null);
            HoverCard.Leave();
        }

        OpenVisited();
    }

    /// <summary>
    /// The screen of the object a hero visited opens once it has walked there (ADR-465), the visit's question is answered and its cards are read
    /// (ADR-754), if the hero still stands at the object then, to stay, and its player still plays. A visit that is a fight opens none: the battle's
    /// result leads back to the map.
    /// </summary>
    private void OpenVisited()
    {
        if (!Visible || _session.State.PendingDecision is Core.Domain.Decisions.BattleDecision)
        {
            _visited = null;
            return;
        }

        if (_visited is not { } e || _notices?.HasUnread == true || _session.State.PendingDecision is not null)
        {
            return;
        }

        _visited = null;
        var state = _session.State;
        if (IsInsideTree() && WalkOwners.IsCurrentPlayers(state, e.Hero) && state.MapHero(e.Hero) is { } hero
            && state.FindObject(e.Object) is { } visited && !IsPassing(hero.Id)
            && (visited.Footprint.IsAdjacent ? hero.AdjacentVisit == visited.Id : hero.Position == visited.VisitPosition))
        {
            _screens.OpenVisited(e);
        }
    }

    /// <summary>
    /// The bottom row (ADR-309), every part in a frame of one height: the selected hero's card and army strip, the action buttons and End
    /// turn; and End turn's question in the middle of the screen.
    /// </summary>
    private void BuildBottomRow(bool playing, Control popUps)
    {
        HeroCard = new SelectedHeroCard();
        _cardFrame = Framed("HeroCardFrame", HeroCard);
        HeroCard.SizeFlagsVertical = Control.SizeFlags.Fill; // the portrait as tall as the row: the same margin all round
        _layout.SetBottom(HudPart.HeroCard, _cardFrame);
        HeroCard.HeroScreenRequested += hero => ShowHero(hero);
        ArmyStrip = new ArmyStrip();
        _armyFrame = new CutPart("ArmyStripCut", Framed("ArmyStripFrame", ArmyStrip)); // cut with a fade on a narrow screen
        ArmyStrip.SizeFlagsVertical = Control.SizeFlags.Fill; // the slots as tall as the row
        _layout.SetBottom(HudPart.ArmyStrip, _armyFrame);
        ArmyStrip.HeroScreenRequested += hero => ShowHero(hero);

        _actions = new AdventureActionButtons();
        _layout.SetBottom(HudPart.Actions, Framed("ActionsFrame", _actions));

        _endTurnQuestion = new EndTurnQuestionPanel();
        _endTurnQuestion.HeroSelected += id => HeroSelected?.Invoke(id);
        _endTurnQuestion.Confirmed += () => EndTurnTile?.EndTurnNow();
        popUps.AddChild(_endTurnQuestion);
        _endTurnQuestion.VisibilityChanged += RefreshDim;

        if (playing)
        {
            EndTurnTile = new TurnPanel();
            EndTurnTile.Refused += error => Status.Text = error;
            _layout.SetBottom(HudPart.EndTurn, Framed("EndTurnFrame", EndTurnTile));
            EndTurnTile.SizeFlagsVertical = Control.SizeFlags.Fill; // the hourglass fills the row's height
            EndTurnTile.Bind(_session, endTurn: true, mine: () => _context.PlaysHere(_session.State.CurrentPlayer.Id), listed: () => _context.ListedPlayer);
            EndTurnTile.EndTurnPressed += RequestEndTurn;
            EndTurnTile.HoverTextChanged += StatusBar.DescribeControl;
        }

        RefreshHero();
        var refresh = new RefreshScheduler(this, () =>
        {
            RefreshHero();
            _actions.Refresh();
        }).OnHeroDisplay(_session.Events).OnLanguage();

        // End turn's question goes at once when the turn or the heroes change under it.
        this.SubscribeWhileInTree<TurnStarted>(_session.Events, _ => _endTurnQuestion.Visible = false);
        this.SubscribeWhileInTree<HeroMoved>(_session.Events, _ => _endTurnQuestion.Visible = false);
        this.SubscribeWhileInTree<HeroHired>(_session.Events, _ => _endTurnQuestion.Visible = false);
        this.SubscribeWhileInTree<DecisionRequested>(_session.Events, _ =>
        {
            if (_session.InShownTurn) // not another person's (ADR-366)
            {
                _endTurnQuestion.Visible = false;
                refresh.Request();
            }
        });
    }

    /// <summary>A bottom-row part in its frame, as tall as the row (the layout stretches the frame; the part stays centred).</summary>
    private static PanelContainer Framed(string name, Control part)
    {
        var frame = new PanelContainer { Name = name };
        UiFrames.Bevel(frame, BevelKind.Panel, UiFrames.Overlay(), UiSpacing.Padding); // the painted overlay's margins (ADR-310)

        part.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        frame.AddChild(part);
        return frame;
    }

    /// <summary>
    /// A list's panel: the HUD's bevelled panel with the painted column's margins (ADR-310), the list inside scrolling with the wheel, with
    /// no bar, when it is taller than the room.
    /// </summary>
    private static PanelContainer ListFrame(string name, Control list)
    {
        var frame = new PanelContainer { Name = name };
        UiFrames.Bevel(frame, BevelKind.Panel, padding: UiSpacing.Padding); // the same padding on every side
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
        };
        frame.AddChild(scroll);
        scroll.AddChild(list);
        return frame;
    }

    /// <summary>
    /// Shows the selected hero's card and army (a hero of the listed player: in a LAN game this screen's player's in another's turn), or hides
    /// both with no such hero. Its clicks open the hero screen only in its owner's turn, and never in the replay viewer.
    /// </summary>
    private void RefreshHero()
    {
        var hero = _selected is { } wanted ? _session.State.HeroesOf(_context.ListedPlayer).FirstOrDefault(h => h.Id == wanted) : null;
        _cardFrame.Visible = _armyFrame.Visible = hero is not null;
        if (hero is null)
        {
            HeroCard.Clear();
            return;
        }

        var card = Core.Domain.Heroes.HeroCard.Of(hero);
        var refusal = !_playing ? Texts.Line("hud.not-in-replay")
            : hero.Owner != _session.State.CurrentPlayer.Id ? Texts.Line("hud.other-players-turn") : null;
        HeroCard.Show(card, refusal, Core.Domain.Heroes.HeroCard.Limit(_session.State, hero.Owner));
        ArmyStrip.Show(_session.State, card, refusal);
    }

    /// <summary>
    /// End turn (the hourglass, Z): asks first when a hero can still move ("Mara and Aldric can still move. End the turn?"), else ends the turn.
    /// While the question is open, Z answers it. While a hero is still walking the turn waits for it (ADR-761), unless a window opens on the way.
    /// </summary>
    public void RequestEndTurn()
    {
        if (EndTurnTile is not { CanEndTurn: true } tile || _session.State.PendingDecision is not null || HoldsMap)
        {
            return;
        }

        if (Walks is { IsWalking: true } walks)
        {
            var player = _session.State.CurrentPlayer.Id;
            Status.Text = Texts.Key("hud.end-turn-question.after-walk");
            walks.WhenStill(() =>
            {
                if (_session.State.CurrentPlayer.Id == player)
                {
                    RequestEndTurn();
                }
            });
            return;
        }

        if (_endTurnQuestion.Visible)
        {
            _endTurnQuestion.Visible = false;
            tile.EndTurnNow();
            return;
        }

        if (EndTurnCheck.Question(_session.State, _session.State.CurrentPlayer.Id) is not { } question)
        {
            tile.EndTurnNow();
            return;
        }

        _endTurnQuestion.Ask(question, EndTurnCheck.HeroesThatCanMove(_session.State, _session.State.CurrentPlayer.Id));
    }

    /// <summary>Enter answers End turn's question while it shows, before a focused button takes the key.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion && _context?.Pointed is not null)
        {
            // GUI picking runs after _Input. A control can consume the motion before the map sees it.
            _clearPointOverHud.CallDeferred();
        }

        if (_endTurnQuestion?.IsVisibleInTree() == true && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter }
            && !IsScreenOpen && _session.State.PendingDecision is null && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
        {
            GetViewport().SetInputAsHandled();
            RequestEndTurn();
        }
    }

    private void ClearPointOverHud()
    {
        if (IsInsideTree() && GetViewport().GuiGetHoveredControl() is not null) _context.Point(null);
    }

    /// <summary>An action button was pressed (ADR-309); trading belongs to the player, not a hero: the Marketplace button (ADR-067).</summary>
    private void OnAction(AdventureAction action)
    {
        switch (action)
        {
            case AdventureAction.Move:
                MoveRequested?.Invoke();
                break;
            case AdventureAction.SpellBook:
                OpenSpellBook(_selected);
                break;
            case AdventureAction.Kingdom:
                KingdomScreen.Open(_session.State.CurrentPlayer.Id);
                break;
            case AdventureAction.Quests:
                QuestScreen.Open(_session.State.CurrentPlayer.Id);
                break;
            case AdventureAction.PuzzleMap:
                PuzzleScreen.Open(_session.State.CurrentPlayer.Id);
                break;
            case AdventureAction.Dig:
                DigRequested?.Invoke();
                break;
            case AdventureAction.Marketplace:
                OpenMarketplace();
                break;
            case AdventureAction.Menu:
                MenuRequested?.Invoke();
                break;
        }
    }

    /// <summary>M, or the Marketplace button: the marketplace, when one of the player's towns has one.</summary>
    public void OpenMarketplace()
    {
        if (_actions.MarketplaceRefusal is { } refusal)
        {
            Status.Text = refusal;
            return;
        }

        _screens.OpenMarketplace();
    }

    /// <summary>
    /// What the pointer is over on the map goes to the status bar (its name as the subject, its description as the detail; null: nothing
    /// there) and, where it has a card, to the hover card at <paramref name="pointer"/>; none while the map is dimmed.
    /// </summary>
    public void ShowHover(MapDescription? description, Vector2 pointer)
    {
        StatusBar.ShowSubject(description?.Name, description?.Status);
        HoverCard.Point(_dim.Visible ? null : description, pointer);
    }

    /// <summary>
    /// Another player takes the screen: nothing the last one pointed at or was told stays on the status bar or the hover card. The bar tells the
    /// news that waited for the next one.
    /// </summary>
    public void ForgetHover()
    {
        HoverCard.Point(null, Vector2.Zero);
        StatusBar.StartAgain(_news.Take(_context.Viewer) ?? "");
    }

    /// <summary>The pointer moved on the same cell: the hover card goes with it, or comes back unless the map is dimmed.</summary>
    public void FollowHover(Vector2 pointer)
    {
        if (!_dim.Visible)
        {
            HoverCard.Follow(pointer);
        }
    }

    /// <summary>Places the parts as <paramref name="layout"/> says (the "Layout" tab changed): the default or its mirror (ADR-309).</summary>
    public void ApplyLayout(LayoutSettings layout)
    {
        _layout.Apply(layout);
        var mirrored = HudArrangement.SideOf(layout, HudPart.Minimap) == ScreenSide.Left;
        TopBar.OnRight = mirrored; // the corner away from the minimap
        HeroList.CardToLeft = mirrored; // the hero list on the right: its card opens towards the middle
        _screens.Mirrored = layout.Mirrored; // the hero screen's columns follow the map's sides (ADR-460)
    }

    /// <summary>The hero the app selected (on the map or in the list): the list shows it, the hero, spell book and dig buttons act on it.</summary>
    public void ShowSelected(HeroId? hero)
    {
        _selected = hero;
        _minimap.ShowSelected(hero);
        HeroList.ShowSelected(hero);
        RefreshHero();
        _actions.Refresh();
    }

    /// <summary>C, or the spell book button: the book of the selected hero, if it has one.</summary>
    public void OpenSpellBook(HeroId? id) => _screens.OpenSpellBook(OwnHero(id));

    /// <summary>The hero of the player whose turn it is with this id, or null (none selected, or someone else's).</summary>
    private Hero? OwnHero(HeroId? id) =>
        id is { } wanted ? _session.State.HeroesOf(_session.State.CurrentPlayer.Id).FirstOrDefault(h => h.Id == wanted) : null;

    /// <summary>
    /// The status line tells of the game's flow: the deciding battle's day (ADR-097, ADR-366), defeats, a lost last town's grace period, and a
    /// human's lost town or hero (ADR-317).
    /// </summary>
    public void ReportGameFlow() => GameFlowStatus.Report(this, _session, TellNews);

    /// <summary>
    /// The status line tells <paramref name="text"/> to the players it is for (<paramref name="readers"/>, null for all): now to the one at the
    /// screen, and to each other one when they take it.
    /// </summary>
    public void TellNews(string text, IReadOnlyList<PlayerId>? readers = null)
    {
        if (_news.Tell(text, readers ?? [.. _session.State.Players.Select(p => p.Id)], _context.Viewer))
        {
            Status.Text = text;
        }
    }

    /// <summary>The status line tells <paramref name="player"/> what a visit brought: now, or when they take the screen.</summary>
    private void TellVisit(PlayerId player, string line)
    {
        if (_news.TellVisit(line, player, _context.Viewer, StatusBar.LatestMessage) is { } shown)
        {
            Status.Text = shown;
        }
    }

    /// <summary>Closes the screens over the map (town, hero, dwelling, market, services, kingdom, quest log, Thieves' Guild, spell book).</summary>
    public void CloseScreens() => _screens.CloseAll();

    /// <summary>The town screen of an own town: the map centres on it first.</summary>
    public void ShowTown(MapObjectId id) => _screens.ShowTown(id);

    /// <summary>The hero screen of an own hero (H: the selected one).</summary>
    public void ShowHero(HeroId? id) => _screens.ShowHero(id);

    /// <summary>T: the town screen of the next own town.</summary>
    public void OpenNextTown() => _screens.OpenNextTown();
}
