using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Towns;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The town screen (the town screen plan, ADR-246, ADR-294, ADR-296), under the resource bar, whose close button leaves it. The main area:
/// the town's 3D scene (<see cref="Scene"/>, ADR-297) where its town type has a layout, else the faction's key painting. A click on a
/// building of the scene opens its window, as its grid button does; a right click its information; a click on
/// land the town can still build on opens the Hall with that building selected (ADR-304), whose "Show in town" shows a ghost of it on its plot. The
/// building under the pointer, or reached by ← and → (the controller's ring of plots), has its name and state on the status bar. A building put
/// up here closes the window for its construction scene (none at instant speed). In its top-right corner the player's towns float, as the
/// adventure map's <see cref="TownListPanel"/> (a click opens another; [ and ] step through them). The bottom bar: in its left-hand corner the
/// faction's emblem; a column of Swap, Exchange (the garrison hero and the visitor trade on the exchange screen, HXS-6) and the garrison hero's
/// button; the garrison over the visiting hero as <see cref="ArmyBar"/>s led by the heroes' portraits; then grids of square icon buttons, as the
/// adventure HUD's action grid: the <see cref="ArmyActionStrip"/> two wide and four high (Split, One, Spread, Singles, Gather, Send, Send all
/// and Dismiss for the picked stack, ADR-407); three high, the quick windows, the governor's and the built buildings without a window of their own
/// (dwellings are reached from the recruitment window). On the right the income, the week's growth (its parts on hover), Upgrade all and
/// Recruit all over the quick recruitment row (seven cells, a built line's in each with how many wait; a click opens its dwelling window);
/// the date is the status bar's. One window at a time over the dimmed main area (the windows are this class's other parts); Escape
/// closes the window, a second Escape leaves. The keys are <see cref="TownScreenKeys"/>'.
/// </summary>
public partial class TownScreenPanel : Control, ITownScreen, ITownSectionHost
{
    private const string PaintingFolder = "res://shared/textures/ui/backgrounds/towns/";

    /// <summary>How fast Q and E turn the scene's view.</summary>
    private const float TurnDegreesPerSecond = 60f;

    private readonly TownArmiesSection _armies;
    private readonly ArmyActionStrip _actions;
    /// <summary>The faction's emblem in the bottom bar's left-hand corner.</summary>
    private const int EmblemSize = 120;

    private readonly TownListPanel _towns = new();
    private readonly ColorRect _backdrop = new() { Color = UiTheme.Background, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The main area's input for the 3D scene: the pointer's hover and clicks (it lets them by while the painting shows).</summary>
    private readonly Control _stage = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly TextureRect _painting = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Over the painting while the town's layout loads (ADR-558).</summary>
    private readonly TownLoadingPanel _loading = new();
    private readonly TextureRect _portrait = new() { StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = UiSizes.Square(EmblemSize) };
    private readonly Button _governor = new() { TooltipText = "The governor: a hero with Stewardship makes building and recruiting cheaper here" };
    /// <summary>The windows' quick buttons, the governor's, then the built buildings without a quick button, <see cref="GridRows"/> high.</summary>
    private readonly GridContainer _windowGrid = Grid(1);
    private readonly List<Button> _buildingButtons = [];
    private readonly HBoxContainer _income = new();
    private readonly Label _growth = new() { MouseFilter = MouseFilterEnum.Pass };
    private Books.SpellBookView? _tavernBook; // a tavern hero's book over the screen (ADR-508), made when first opened: a node never in the tree is never freed
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Button _upgradeAll = new() { Text = "Upgrade all" };
    /// <summary>The quick recruitment row: a slot per line with how many wait (<see cref="RecruitmentWindowSection.ShowQuickRecruit"/>).</summary>
    private readonly HBoxContainer _quickRecruit = new();

    /// <summary>The room the quick recruitment row has on the bar; the row is fitted into it (<see cref="RecruitmentWindowSection.FitQuickRecruit"/>).</summary>
    private readonly Control _quickRecruitFrame = new()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = UiSizes.Height(32),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Recruits the most of every line, top tier first, after its summary (as the recruitment window's Recruit all).</summary>
    private readonly Button _recruitAll = new() { Text = "Recruit all" };
    private readonly Button _swap = new() { Text = "Swap" };
    private readonly Button _exchange = new() { Text = "Exchange" };
    private readonly ColorRect _dim = new() { Color = UiTheme.WindowDim, MouseFilter = MouseFilterEnum.Stop, Visible = false };
    private readonly CenterContainer _windowHost = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Dictionary<TownWindow, Button> _quick = [];
    private readonly Control _parked = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly CaravanSection _caravan;
    private readonly TransformerSection _transformer;
    private GameSession _session = null!;
    private MapObjectId? _town;
    private WindowFrame? _window;
    private CreatureId? _dwelling;
    private TownScene3D? _scene;
    /// <summary>The bar's parts (the header and income, the strip, the buttons, the growth, the quick recruitment row, the armies), each rebuilt alone.</summary>
    private TownSection[] _parts = [];

    /// <summary>The open window as a part (ADR-223): its own events while it is open; null while none is.</summary>
    private TownSection? _windowPart;

    /// <summary>The open window's scroll, kept while the window is open so a rebuild keeps its place, and the box it scrolls.</summary>
    private ScrollContainer? _windowScroll;

    private VBoxContainer? _windowBody;

    private readonly DefencesWindowSection _defencesSection;
    private readonly HallWindowSection _hallSection;
    private readonly RecruitmentWindowSection _recruitmentSection;
    private readonly ShopsWindowSection _shopsSection;

    internal CaravanSection Caravan => _caravan;

    internal TransformerSection Transformer => _transformer;

    internal Label Status => _status;

    internal WindowFrame? Window => _window;

    internal CreatureId? Dwelling => _dwelling;

    internal HBoxContainer QuickRecruit => _quickRecruit;

    internal Control QuickRecruitFrame => _quickRecruitFrame;

    internal Books.SpellBookView? TavernBook { get => _tavernBook; set => _tavernBook = value; }

    internal void RequestGuild() => ThievesGuildRequested?.Invoke();

    public TownScreenPanel()
    {
        _defencesSection = new DefencesWindowSection(this);
        _hallSection = new HallWindowSection(this);
        _recruitmentSection = new RecruitmentWindowSection(this);
        _shopsSection = new ShopsWindowSection(this);
        Armies = TownArmiesSection.Group(this);
        Armies.OpenHero = hero => HeroRequested?.Invoke(hero); // a click on the visitor's portrait, as H
        _armies = new TownArmiesSection(this);
        _caravan = new CaravanSection(this);
        Armies.PickChanged += () =>
        {
            if (OpenWindow == TownWindow.Caravan)
            {
                _caravan.Refresh();
            }
        };
        _transformer = new TransformerSection(this);
        _actions = new ArmyActionStrip(Armies) { KeysAllowed = () => OpenWindow is null && IsCovered?.Invoke() != true };
    }

    public event Action? Closed;

    /// <summary>The resource bar's close button over this screen: leaves the town. "Close", as the hero screen's, is what scripts press.</summary>
    public static string CloseLabel => "Close the town (Escape, twice with a window open)";

    /// <summary>The marketplace is a window of this screen: it never asks for another.</summary>
    event Action? ITownScreen.TradeRequested { add { } remove { } }

    public event Action? ThievesGuildRequested;

    /// <summary>The tavern is a window of this screen: it never asks for another.</summary>
    event Action<MapObjectId>? ITownScreen.TavernRequested { add { } remove { } }

    /// <summary>H: the visiting hero's screen.</summary>
    public event Action<HeroId>? HeroRequested;

    /// <summary>◄ ► or [ ]: another own town; the adventure HUD centres the map on it and opens it. Without a listener the screen opens it itself.</summary>
    public event Action<MapObjectId>? SwitchRequested;

    /// <summary>
    /// The name and the state of the scene's building under the pointer, or nulls when it left them: the app shows them on the status bar as its
    /// subject and detail (ADR-309).
    /// </summary>
    public event Action<string?, string?>? Hovered;

    /// <summary>
    /// The town's 3D scene behind the bars (ADR-297), set by the game app once; without it (the harness) or for a town type without a layout the
    /// main area is the key painting.
    /// </summary>
    public TownScene3D? Scene
    {
        get => _scene;
        set
        {
            _scene = value;
            if (value is not null)
            {
                value.BuildingHovered += ShowHovered;
                value.BuildingPicked += OpenPlot;
                value.HighlightColour = UiTheme.BorderBright;
                value.ConstructionStarted += _ => CloseWindow(); // the new building rises in sight
                value.LayoutLoaded += () =>
                {
                    if (Visible && Current is { } town)
                    {
                        ShowScene(town); // the layout the town waited for is in (ADR-558)
                    }
                };
            }
        }
    }

    /// <summary>Whether another screen covers this one (the hero screen, the Thieves' Guild): its keys then stay off.</summary>
    public Func<bool>? IsCovered { get; set; }

    /// <summary>The window open over the main area, if any.</summary>
    public TownWindow? OpenWindow { get; private set; }

    public MapObjectId? CurrentTown => Visible ? _town : null;

    public GameSession Session => _session;

    public Town? Shown => Visible && _session.State.PendingDecision is null ? Current : null;

    public ArmyBarGroup Armies { get; }

    public bool HasTavernScreen => false; // the tavern is a window of this screen

    internal Town? Current =>
        _town is { } id && _session.State.FindObject(id) is Town town && town.Owner == _session.State.CurrentPlayer.Id ? town : null;

    internal GameState State => _session.State;

    internal PlayerId Player => _session.State.CurrentPlayer.Id;

    internal ResourceSet Treasury => _session.State.CurrentPlayer.Resources;

    public void Bind(GameSession session)
    {
        _session = session;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -StatusBar.Height; // the status bar stays in sight below (ADR-204)
        OffsetTop = ResourceTopBar.Height; // and the top bar above (ADR-309)
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 0);
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // The main area with the town list floating in its corner, as on the adventure map; the bottom bar under it. The close button is the
        // resource bar's (the adventure HUD's, as the hero screen's).
        page.AddChild(MainArea());
        _towns.TownSelected += town =>
        {
            if (town != _town)
            {
                SwitchTo(town);
            }
        };
        page.AddChild(BottomBar());
        _towns.Bind(session);
        AddChild(_parked);
        _parked.AddChild(_caravan.Rows);
        _parked.AddChild(_transformer.Row);
        Visible = false;
        VisibilityChanged += () =>
        {
            if (!Visible)
            {
                _scene?.Close();
                _loadingDelay?.Kill();
                _townFade?.Kill();
                _previousTown.Texture = null;
                _loading.Visible = false;
            }
        };

        // What the screen shows at all (the town and its owner, a decision over it, the turn): the whole screen. Each part below rebuilds alone,
        // once a frame, on its own events and on the town's buildings and governor, which nearly every part reads (ADR-223, ADR-545).
        var events = session.Events;
        new RefreshScheduler(this, Refresh)
            .On<ObjectOwnerChanged>(events, e => e.Object == _town)
            .On<DecisionRequested>(events)
            .On<DecisionResolved>(events)
            .On<TurnStarted>(events);
        var header = new TownScreenPart(this, _income, ShowHeader, (refresh, all) => refresh.OnBuildings(all, this));
        var strip = new TownScreenPart(this, _windowGrid, town =>
        {
            ShowStrip(town);
            ShowQuick(town); // the Tavern button's next hire
        }, (refresh, all) => refresh.On<HeroHired>(all).On<HeroDismissed>(all).OnBuildings(all, this));
        // Swap, Exchange, Upgrade all and Recruit all: recruitment's events (who waits, the armies' room, the visitor, the treasury).
        var buttons = new TownScreenPart(this, _upgradeAll, ShowTownButtons, (refresh, all) => _recruitmentSection.RecruitmentEvents(refresh.OnBuildings(all, this), all));
        // Growth counts the owner's heroes' artifacts (the Legion pieces, ADR-111): any hero coming, going or changing what it carries.
        var growth = new TownScreenPart(this, _growth, town => ShowGrowth(TownOverview.Of(State, town)), (refresh, all) => refresh.OnBuildings(all, this)
            .On<HeroHired>(all).On<HeroDismissed>(all).On<HeroDefeated>(all).On<HeroFreed>(all).On<MapEventHeroGiven>(all).On<HeroRemoved>(all)
            .On<HeroArtifactsChanged>(all));
        var waiting = new TownScreenPart(this, _quickRecruit, _recruitmentSection.ShowQuickRecruit, (refresh, all) => refresh.OnWaiting(all, this).OnBuildings(all, this));
        _parts = [header, strip, buttons, growth, waiting, _armies];
        foreach (var part in _parts)
        {
            part.Watch(events);
        }

        // A building put up here plays its construction scene, which closes the window: closed now, so it is not filled again first.
        this.SubscribeWhileInTree<TownBuilt>(events, e => CloseForConstruction(e.Town, e.Building.Value));
        this.SubscribeWhileInTree<DwellingBuilt>(events, e => CloseForConstruction(e.Town, TownOverview.DwellingPlot(e.Line)));
        this.SubscribeWhileInTree<SpellsLearned>(session.Events, e =>
        {
            if (e.Town == _town)
            {
                _shopsSection.LearnedHere.UnionWith(e.Spells); // the guild's "learned now" marks
            }
        });
    }

    public void Open(MapObjectId town)
    {
        if (_town != town)
        {
            _shopsSection.LearnedHere.Clear();
            _hallSection.Select(null);
        }

        _town = town;
        Armies.Picked = null;
        ShowStatus("");
        CloseWindow();
        Refresh();
    }

    public void Close()
    {
        var wasOpen = _town is not null;
        _town = null;
        CloseWindow();
        Visible = false;
        if (wasOpen)
        {
            Closed?.Invoke();
        }
    }

    public void OpenTavern(MapObjectId town)
    {
        if (_town != town)
        {
            Open(town);
        }

        ShowWindow(TownWindow.Tavern);
    }

    public void Run(GameCommand command) => RunAll([command]);

    public bool RunAll(IReadOnlyList<GameCommand> commands)
    {
        ShowStatus("");
        foreach (var command in commands)
        {
            var result = _session.Execute(command);
            if (!result.IsAccepted)
            {
                ShowStatus($"Refused: {result.Error}");
                return false;
            }
        }

        return true;
    }

    /// <summary>Repeats a refusal or note on the status bar (ADR-204), where the screen's own line may be out of the eye's way; the HUD sets it.</summary>
    public Action<string>? Announce { get; set; }

    public void ShowStatus(string text)
    {
        _status.Text = text;
        if (Visible)
        {
            Announce?.Invoke(text); // a cleared line clears the bar too, so no picking hint or refusal outlives its moment; a hidden screen keeps off it
        }
    }

    /// <summary>Opens <paramref name="window"/> over the main area, closing the one open; the same window again closes it.</summary>
    public void ShowWindow(TownWindow window)
    {
        if (OpenWindow == window && window != TownWindow.Dwelling)
        {
            CloseWindow();
            return;
        }

        CloseWindow();
        if (Current is not { } town)
        {
            return;
        }

        OpenWindow = window;
        _scene?.Hover(null); // the window covers the building that was under the pointer
        // As large as the main area allows, the painting showing around it; the tavern only as wide as its offers and sheet (ADR-512), the
        // recruitment window as its creatures, card and picture (ADR-516).
        var room = _windowHost.Size - new Vector2(UiSpacing.ScreenEdge * 8, UiSpacing.ScreenEdge * 4);
        var size = room.Max(UiSizes.Size(1040, 560));
        var frame = new WindowFrame(Title(town, window), UiFrames.Accent(town.TownType))
        {
            CustomMinimumSize = window switch
            {
                TownWindow.Tavern => new Vector2(0, size.Y + UiSpacing.ScreenEdge * 2), // a little taller, for the sheet
                TownWindow.Recruitment => new Vector2(0, room.Y),
                TownWindow.Dwelling => UiSizes.Size(800, 475).Min(room),
                TownWindow.Blacksmith => UiSizes.Size(650, 460).Min(room),
                TownWindow.Governor => UiSizes.Size(940, 425).Min(room),
                TownWindow.Caravan => UiSizes.Size(1060, 520).Min(room),
                TownWindow.Transformer => UiSizes.Size(960, 520).Min(room),
                TownWindow.Marketplace => UiSizes.Size(1200, 490).Min(_windowHost.Size - UiSizes.Size(16, 8)),
                TownWindow.Guild => UiSizes.Size(1050, 650).Min(room),
                TownWindow.Fort => UiSizes.Size(800, 450).Min(room),
                _ => size,
            },
        };
        _window = frame;
        _window.CloseRequested += CloseWindow;
        _windowScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _windowBody = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _windowScroll.AddChild(_windowBody);
        _window.Content.AddChild(_windowScroll);
        _windowHost.AddChild(_window);
        _dim.Visible = true;

        // The window rebuilds alone on its own kind's events while it is open (its scroll's subscriptions end with it).
        _windowPart = new TownScreenPart(this, _windowScroll, shown =>
        {
            if (_window == frame)
            {
                FillWindow(shown);
            }
        }, (refresh, events) => WindowEvents(window, refresh, events));
        _windowPart.Watch(_session.Events);
        FillWindow(town);
        if (_scene is { IsOpen: true } scene && PlotOf(window) is { } plot)
        {
            scene.FocusOn(plot.Id); // the window is open already; the camera eases toward its building behind it (TOWN-14)
        }
    }

    /// <summary>The scene's built plot whose window <paramref name="window"/> is (the dwelling's, for the dwelling window), if any.</summary>
    private PlotInfo? PlotOf(TownWindow window) =>
        _scene?.Plots.FirstOrDefault(p => p.State is PlotState.Built or PlotState.BuiltToday
                                          && (p.Line is { } line ? window == TownWindow.Dwelling && line == _dwelling : WindowOf(p.Building) == window));

    /// <summary>Opens the dwelling window of <paramref name="line"/> (a dwelling of the building strip).</summary>
    public void ShowDwelling(CreatureId line)
    {
        _dwelling = line;
        ShowWindow(TownWindow.Dwelling);
    }

    public void CloseWindow()
    {
        _transformer.Reset();
        OpenWindow = null;
        _tavernBook?.Close();
        _scene?.Unfocus(); // the camera eases back from the building
        if (_scene is { HasGhost: true } scene)
        {
            HideGhost(scene);
        }
        if (_window is not null)
        {
            Release(_window.Content);
            _window.QueueFree();
        }

        _window = null;
        _windowPart = null;
        _windowScroll = null;
        _windowBody = null;
        _hallSection.Close();
        _dim.Visible = false;
    }

    /// <summary>A building of <paramref name="town"/> went up on <paramref name="plot"/>: the window closes now when the shown scene will play its construction.</summary>
    private void CloseForConstruction(MapObjectId town, string plot)
    {
        if (town == CurrentTown && _scene is { IsOpen: true } scene && scene.PlaysConstruction(plot))
        {
            CloseWindow();
        }
    }

    /// <summary>"Show in town"'s ghost goes, with its line under the bottom bar's growth.</summary>
    private void HideGhost(TownScene3D scene)
    {
        if (scene.HasGhost)
        {
            scene.HideGhost();
            ShowStatus("");
        }
    }

    /// <summary>The camera's turn keys, held (TOWN-14): Q and E turn the scene's view while no window is open, as on the adventure map.</summary>
    public override void _Process(double delta)
    {
        if (!Visible || _scene is not { IsOpen: true } scene || OpenWindow is not null || ConfirmDialog.AnyOpen || IsCovered?.Invoke() == true
            || Current is null || Input.IsKeyPressed(Key.Ctrl) || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
        {
            return;
        }

        var turn = (TownScreenKeys.Held(TownKey.TurnRight) ? 1f : 0f) - (TownScreenKeys.Held(TownKey.TurnLeft) ? 1f : 0f);
        if (turn != 0f)
        {
            scene.Turn(turn * TurnDegreesPerSecond * (float)delta);
        }
    }

    /// <summary>
    /// The ring of plots (ADR-304): ← → (the d-pad) and Enter (A) while no window is open, ahead of the GUI, so a button focused by a click does
    /// not take them; a key that finds nothing to walk or open goes on (Enter to the chat line, say).
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (!Visible || Current is null || OpenWindow is not null || ConfirmDialog.AnyOpen || IsCovered?.Invoke() == true
            || _scene is not { IsOpen: true } ring || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
        {
            return;
        }

        var step = TownScreenKeys.Pressed(@event, TownKey.RingRight) ? 1 : TownScreenKeys.Pressed(@event, TownKey.RingLeft) ? -1 : 0;
        bool done;
        if (step != 0)
        {
            HideGhost(ring);
            done = ring.Step(step);
        }
        else
        {
            done = TownScreenKeys.Pressed(@event, TownKey.RingOpen) && ring.PickHovered();
        }

        if (done)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>The controller's buttons (ADR-304) go where the keys go.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventJoypadButton)
        {
            _UnhandledKeyInput(@event);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!Visible || Current is not { } town || ConfirmDialog.AnyOpen || IsCovered?.Invoke() == true)
        {
            return;
        }

        if (TownScreenKeys.Pressed(@event, TownKey.Back))
        {
            if (_tavernBook is { Visible: true } book)
            {
                book.Close(); // the book first, then the tavern window
            }
            else if (OpenWindow is not null)
            {
                CloseWindow();
            }
            else if (_scene is { IsConstructing: true } building)
            {
                building.FinishConstruction();
            }
            else if (_scene is { HasGhost: true } ghost)
            {
                HideGhost(ghost);
            }
            else
            {
                Close();
            }

            GetViewport().SetInputAsHandled();
            return;
        }

        if (OpenWindow is null && _scene is { IsOpen: true } scene
            && (TownScreenKeys.Pressed(@event, TownKey.ZoomIn) || TownScreenKeys.Pressed(@event, TownKey.ZoomOut)))
        {
            scene.Zoom(TownScreenKeys.Pressed(@event, TownKey.ZoomIn) ? 1 : -1);
            GetViewport().SetInputAsHandled();
            return;
        }

        foreach (var window in QuickWindows)
        {
            if (TownScreenKeys.Pressed(@event, KeyOf(window)))
            {
                if (Unbuilt(town, window) is { } refusal)
                {
                    ShowStatus(refusal); // greyed on the strip too (ADR-435)
                }
                else
                {
                    ShowWindow(window);
                }

                GetViewport().SetInputAsHandled();
                return;
            }
        }

        var handled = true;
        if (TownScreenKeys.Pressed(@event, TownKey.PreviousTown))
        {
            Switch(town, -1);
        }
        else if (TownScreenKeys.Pressed(@event, TownKey.NextTown))
        {
            Switch(town, 1);
        }
        else if (TownScreenKeys.Pressed(@event, TownKey.SwapHeroes))
        {
            Run(new SwapTownHeroesCommand(Player, town.Id));
        }
        else if (TownScreenKeys.Pressed(@event, TownKey.Exchange))
        {
            Exchange(town);
        }
        else if (TownScreenKeys.Pressed(@event, TownKey.Hero))
        {
            if (TownRules.VisitingHero(State, town) is { } hero)
            {
                HeroRequested?.Invoke(hero.Id);
            }
        }
        else if (TownScreenKeys.Pressed(@event, TownKey.UpgradeAll))
        {
            UpgradeAll(town);
        }
        else
        {
            handled = false;
        }

        if (handled)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>The windows with a quick button and a hotkey.</summary>
    private static readonly TownWindow[] QuickWindows =
        [TownWindow.Hall, TownWindow.Recruitment, TownWindow.Guild, TownWindow.Tavern, TownWindow.Marketplace, TownWindow.Blacksmith, TownWindow.Fort, TownWindow.Caravan];

    /// <summary>
    /// Why a quick window's button is greyed (ADR-435): its building is not built yet (the mage guild or the war lodge, the tavern, the
    /// marketplace, the blacksmith, the fort, the caravan); null while it opens. The Hall and Recruitment always open.
    /// </summary>
    private string? Unbuilt(Town town, TownWindow window)
    {
        BuildingId[] needs = window switch
        {
            TownWindow.Guild => [BuiltInBuildings.MageGuild, BuiltInBuildings.WarLodge],
            TownWindow.Tavern => [BuiltInBuildings.Tavern],
            TownWindow.Marketplace => [BuiltInBuildings.Marketplace],
            TownWindow.Blacksmith => [BuiltInBuildings.Blacksmith],
            TownWindow.Fort => [BuiltInBuildings.Fort],
            TownWindow.Caravan => [BuiltInBuildings.Caravan],
            _ => [],
        };
        if (needs.Length == 0 || needs.Any(b => town.Level(b) > 0))
        {
            return null;
        }

        var catalog = TownRules.Buildings(State, town);
        var known = needs.Where(b => catalog.Contains(b)).ToList();
        return known.Count == 0
            ? $"{town.Name} cannot build a {TownScreenKeys.All[KeyOf(window)].Label.ToLowerInvariant()}."
            : $"{town.Name} has no {catalog.Get(known[0], 1).Name.ToLowerInvariant()} yet: build it in the Hall.";
    }

    /// <summary>Greys the quick buttons whose building <paramref name="town"/> has not built (ADR-435), the reason as their tooltip.</summary>
    private void ShowQuick(Town town)
    {
        foreach (var (window, button) in _quick)
        {
            var refusal = Unbuilt(town, window);
            button.Disabled = refusal is not null;
            var hint = TownScreenKeys.Hint(KeyOf(window));
            if (window == TownWindow.Tavern && refusal is null && TavernRules.Offers(State, Player, town) is [{ } nextHire, ..])
            {
                hint += $"\nNext hire: {nextHire.Name}";
            }

            button.TooltipText = refusal is null ? hint : $"{hint}\n{refusal}";
        }
    }

    private static TownKey KeyOf(TownWindow window) => window switch
    {
        TownWindow.Hall => TownKey.Hall,
        TownWindow.Recruitment => TownKey.Recruitment,
        TownWindow.Guild => TownKey.Guild,
        TownWindow.Tavern => TownKey.Tavern,
        TownWindow.Marketplace => TownKey.Marketplace,
        TownWindow.Blacksmith => TownKey.Blacksmith,
        TownWindow.Fort => TownKey.Fort,
        _ => TownKey.Caravan,
    };

    private string Title(Town town, TownWindow window) => window switch
    {
        TownWindow.Dwelling when _dwelling is { } line && State.Creatures.TryGet(line, out var creature) => $"{creature.Name} dwelling",
        TownWindow.Guild when town.Level(BuiltInBuildings.WarLodge) > 0 => BuildingName(town, BuiltInBuildings.WarLodge),
        TownWindow.Governor => "Governor",
        TownWindow.Transformer => BuildingName(town, UndeadTransformer.Building),
        _ => TownScreenKeys.All[KeyOf(window)].Label,
    };

    internal string BuildingName(Town town, BuildingId building) =>
        TownRules.Buildings(State, town).Contains(building)
            ? TownRules.Buildings(State, town).Get(building, Math.Clamp(town.Level(building), 1, TownRules.Buildings(State, town).MaxLevel(building))).Name
            : building.Value;
}
