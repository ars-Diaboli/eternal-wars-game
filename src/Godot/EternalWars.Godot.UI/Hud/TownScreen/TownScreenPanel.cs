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
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(300) };
    private readonly Button _upgradeAll = new() { Text = "Upgrade all" };
    /// <summary>The quick recruitment row: a slot per line with how many wait (<see cref="ShowQuickRecruit"/>).</summary>
    private readonly HBoxContainer _quickRecruit = new();

    /// <summary>The room the quick recruitment row has on the bar; the row is fitted into it (<see cref="FitQuickRecruit"/>).</summary>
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

    public TownScreenPanel()
    {
        Armies = TownArmiesSection.Group(this);
        Armies.OpenHero = hero => HeroRequested?.Invoke(hero); // a click on the visitor's portrait, as H
        _armies = new TownArmiesSection(this);
        _caravan = new CaravanSection(this);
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

    private Town? Current =>
        _town is { } id && _session.State.FindObject(id) is Town town && town.Owner == _session.State.CurrentPlayer.Id ? town : null;

    private GameState State => _session.State;

    private PlayerId Player => _session.State.CurrentPlayer.Id;

    private ResourceSet Treasury => _session.State.CurrentPlayer.Resources;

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
        var buttons = new TownScreenPart(this, _upgradeAll, ShowTownButtons, (refresh, all) => RecruitmentEvents(refresh.OnBuildings(all, this), all));
        // Growth counts the owner's heroes' artifacts (the Legion pieces, ADR-111): any hero coming, going or changing what it carries.
        var growth = new TownScreenPart(this, _growth, town => ShowGrowth(TownOverview.Of(State, town)), (refresh, all) => refresh.OnBuildings(all, this)
            .On<HeroHired>(all).On<HeroDismissed>(all).On<HeroDefeated>(all).On<HeroFreed>(all).On<MapEventHeroGiven>(all).On<HeroRemoved>(all)
            .On<HeroArtifactsChanged>(all));
        var waiting = new TownScreenPart(this, _quickRecruit, ShowQuickRecruit, (refresh, all) => refresh.OnWaiting(all, this).OnBuildings(all, this));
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
                _learnedHere.UnionWith(e.Spells); // the guild's "learned now" marks
            }
        });
    }

    public void Open(MapObjectId town)
    {
        if (_town != town)
        {
            _transformer.Reset();
            _learnedHere.Clear();
            _hallSelected = null;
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
                TownWindow.Recruitment => new Vector2(0, size.Y),
                TownWindow.Blacksmith => UiSizes.Size(530, 430),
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
        _hall = null;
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
            if (window == TownWindow.Tavern && refusal is null && TavernRules.Offers(State, Player, town).FirstOrDefault() is { } nextHire)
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

    private string BuildingName(Town town, BuildingId building) =>
        TownRules.Buildings(State, town).Contains(building)
            ? TownRules.Buildings(State, town).Get(building, Math.Clamp(town.Level(building), 1, TownRules.Buildings(State, town).MaxLevel(building))).Name
            : building.Value;

    private Control MainArea()
    {
        var area = new Control
        {
            SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore,
        };
        area.AddChild(_backdrop);
        _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        area.AddChild(_painting);
        _painting.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        area.AddChild(_loading);
        _loading.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _loading.GrowHorizontal = GrowDirection.Both;
        _loading.GrowVertical = GrowDirection.Both;

        // The 3D scene shows through where the backdrop and the painting are hidden; the stage hands it the pointer.
        area.AddChild(_stage);
        _stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _stage.GuiInput += OnStageInput;
        _stage.MouseExited += () => _scene?.Hover(null);

        // The player's towns floating in the top-right corner, as on the adventure map: as tall as its towns, scrolling with the wheel past the
        // room the area leaves; under the windows' dim.
        var list = new PanelContainer { Name = "TownScreenTownList" };
        UiFrames.Bevel(list, BevelKind.Panel, padding: UiSpacing.Padding);
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
        };
        list.AddChild(scroll);
        scroll.AddChild(_towns);
        area.AddChild(list);
        list.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        list.GrowHorizontal = GrowDirection.Begin;
        list.OffsetRight = -UiSpacing.ScreenEdge * 2;
        list.OffsetTop = UiSpacing.ScreenEdge * 2;
        void Fit()
        {
            var room = area.Size.Y - (UiSpacing.ScreenEdge * 4) - (UiSpacing.Padding * 2);
            scroll.CustomMinimumSize = new Vector2(0, Math.Max(0, Math.Min(_towns.GetCombinedMinimumSize().Y, room)));
            list.Size = list.GetCombinedMinimumSize(); // shrinks again when towns go
        }

        _towns.MinimumSizeChanged += Fit;
        area.Resized += Fit;

        area.AddChild(_dim);
        _dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _dim.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                CloseWindow(); // a click beside the window closes it
            }
        };
        area.AddChild(_windowHost);
        _windowHost.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return area;
    }

    /// <summary>
    /// X or Exchange: the garrison hero and the visitor meet on the exchange screen (HXS-6), which the decision opens over this screen; refused with
    /// the reason on the status line.
    /// </summary>
    private void Exchange(Town town)
    {
        if (TownRules.CheckExchange(State, town) is { } refusal)
        {
            ShowStatus(refusal);
            return;
        }

        Armies.Picked = null; // the exchange may empty the picked slot
        Run(new OpenTownExchangeCommand(Player, town.Id));
    }

    /// <summary>An icon of the town's button grids; the button is a square round it, as the adventure HUD's action grid (ADR-316).</summary>
    internal const int GridIconSize = 36;

    /// <summary>
    /// An icon of the army strip's grid, four high: its squares (the icon and its padding) with their gaps as tall as the two army rows, so
    /// the bar stays their height.
    /// </summary>
    private static readonly int StripIconSize =
        ((((int)ArmyBar.SlotSize.Y * 2) + UiSpacing.Cell - (3 * UiSpacing.Cell)) / 4) - (2 * UiIcons.IconPadding);

    /// <summary>The rows of the button grids: three squares are as tall as the two army rows.</summary>
    private const int GridRows = 3;

    /// <summary>
    /// Makes <paramref name="button"/> a square icon button of the town's grids, its icon <paramref name="size"/> pixels, its text the label on
    /// the status bar and the name scripts press it by; without the icon file it keeps its text.
    /// </summary>
    internal static T GridButton<T>(T button, UiIcon icon, int size = GridIconSize) where T : Button
    {
        button.WithIcon(icon, size);
        UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding); // the theme's wider margins would stretch it
        return button;
    }

    /// <summary>A grid of the bottom bar: squares with the action grid's gaps.</summary>
    private static GridContainer Grid(int columns)
    {
        var grid = new GridContainer { Columns = columns, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        return grid;
    }

    private Control BottomBar()
    {
        var bar = new PanelContainer { ThemeTypeVariation = UiTheme.BarPanel };
        var row = new HBoxContainer();
        bar.AddChild(row);
        // The faction's emblem in the left-hand corner; a column of the heroes' buttons (Swap, Exchange, the garrison hero's) beside their
        // portraits; the army rows; then grids of icon buttons, as the adventure HUD's action grid: what the picked stack can do, two wide and
        // four high (ADR-407); the town's windows, the governor's and the buildings'; Upgrade all.
        _portrait.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_portrait);
        row.AddChild(new VSeparator());
        row.AddChild(HeroButtons());
        row.AddChild(_armies.Rows);
        _actions.AsIcons(2, StripIconSize);
        _actions.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_actions);
        row.AddChild(new VSeparator());
        foreach (var window in QuickWindows)
        {
            var key = KeyOf(window);
            var button = GridButton(new Button { Text = TownScreenKeys.All[key].Label }, IconOf(window));
            button.SetMeta(UiIcons.StatusLabelMeta, TownScreenKeys.Hint(key));
            button.TooltipText = TownScreenKeys.Hint(key);
            button.Pressed += () => ShowWindow(window);
            _quick[window] = button;
            _windowGrid.AddChild(button);
        }

        GridButton(_governor, UiIcon.Governor);
        _governor.Pressed += () => ShowWindow(TownWindow.Governor);
        _windowGrid.AddChild(_governor); // before the buildings, which come and go with the town shown
        row.AddChild(_windowGrid);
        row.AddChild(new VSeparator());
        GridButton(_upgradeAll, UiIcon.UpgradeAll, size: StripIconSize);
        _upgradeAll.SetMeta(UiIcons.StatusLabelMeta, TownScreenKeys.Hint(TownKey.UpgradeAll));
        _upgradeAll.Pressed += () =>
        {
            if (Current is { } town)
            {
                UpgradeAll(town);
            }
        };
        GridButton(_recruitAll, UiIcon.Recruit, size: StripIconSize);
        _recruitAll.Pressed += () =>
        {
            if (Current is { } town)
            {
                RecruitAll(town);
            }
        };
        // On the right: the income, the growth, Upgrade all and Recruit all over the status line, and the quick recruitment row filling the rest.
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var info = new HBoxContainer();
        info.AddThemeConstantOverride("separation", UiSpacing.Gap * 4);
        info.AddChild(_income);
        info.AddChild(_growth);
        info.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        var all = new HBoxContainer();
        all.AddThemeConstantOverride("separation", UiSpacing.Cell);
        all.AddChild(_upgradeAll);
        all.AddChild(_recruitAll);
        info.AddChild(all);
        right.AddChild(info);
        right.AddChild(_status);
        _quickRecruitFrame.AddChild(_quickRecruit);
        _quickRecruitFrame.Resized += FitQuickRecruit;
        right.AddChild(_quickRecruitFrame);
        row.AddChild(right);
        return bar;
    }

    /// <summary>The column beside the heroes' portraits: Swap, Exchange and the garrison hero's button (into or out of the garrison).</summary>
    private GridContainer HeroButtons()
    {
        var buttons = Grid(1);
        GridButton(_swap, UiIcon.Swap);
        GridButton(_exchange, UiIcon.Exchange);
        _swap.SetMeta(UiIcons.StatusLabelMeta, TownScreenKeys.Hint(TownKey.SwapHeroes));
        _swap.Pressed += () =>
        {
            if (Current is { } town)
            {
                Run(new SwapTownHeroesCommand(Player, town.Id));
            }
        };
        _exchange.SetMeta(UiIcons.StatusLabelMeta, TownScreenKeys.Hint(TownKey.Exchange));
        _exchange.Pressed += () =>
        {
            if (Current is { } town)
            {
                Exchange(town);
            }
        };
        buttons.AddChild(_swap);
        buttons.AddChild(_exchange);
        var side = GridIconSize + (2 * UiIcons.IconPadding);
        _armies.HeroButton.CustomMinimumSize = new Vector2(side, side); // its cell keeps its place while both heroes leave it empty
        buttons.AddChild(_armies.HeroButton);
        return buttons;
    }

    private static UiIcon IconOf(TownWindow window) => window switch
    {
        TownWindow.Hall => UiIcon.TownHall,
        TownWindow.Recruitment => UiIcon.Recruit,
        TownWindow.Guild => UiIcon.MageGuild,
        TownWindow.Tavern => UiIcon.Tavern,
        TownWindow.Marketplace => UiIcon.Marketplace,
        TownWindow.Blacksmith => UiIcon.Blacksmith,
        TownWindow.Fort => UiIcon.TownFort,
        TownWindow.Caravan => UiIcon.Caravan,
        TownWindow.Transformer => UiIcon.Transformer,
        _ => UiIcon.BuildingInfo,
    };

    private void Refresh()
    {
        if (Current is not { } town || State.PendingDecision is not null)
        {
            Visible = false;
            CloseWindow();
            return;
        }

        Visible = true;
        ShowScene(town);
        foreach (var part in _parts)
        {
            part.Show(town);
        }

        _windowPart?.Show(town);
    }

    /// <summary>The faction's emblem, the governor's button's label and the income.</summary>
    private void ShowHeader(Town town)
    {
        var overview = TownOverview.Of(State, town);
        _portrait.Texture = Heraldry.Crest(town.TownType, EmblemSize);
        _governor.SetLabel(overview.Governor is { } who ? $"Governor: {who.Name}" : "No governor");
        _income.ClearChildren();
        _income.AddChild(new Label { Text = "Income", ThemeTypeVariation = UiTheme.QuietLabel });
        _income.AddChild(ResourceIcons.CostRow(overview.Income, " a day"));
    }

    /// <summary>The bottom bar's Swap, Exchange, Upgrade all and Recruit all: what the town's heroes and armies allow, and what the owner can pay.</summary>
    private void ShowTownButtons(Town town)
    {
        var state = State;
        var plan = TownPlans.Recruit(state, town);
        _recruitAll.Disabled = plan.IsEmpty;
        _recruitAll.TooltipText = plan.IsEmpty
            ? "Nothing waits that you can pay for and find room for."
            : $"The most of every line, top tier first: {ResourceIcons.Describe(plan.Cost)}";
        var swap = TownRules.CheckSwapHeroes(state, town);
        _swap.Disabled = swap is not null;
        _swap.TooltipText = swap ?? "The garrison hero and the visiting hero change places, each with its own troops.";
        var exchange = TownRules.CheckExchange(state, town);
        _exchange.Disabled = exchange is not null;
        _exchange.TooltipText = exchange ?? "The garrison hero and the visiting hero trade troops, war machines and artifacts on the exchange screen.";
        var upgrades = TownPlans.Upgrade(state, town);
        _upgradeAll.Disabled = upgrades.IsEmpty;
        _upgradeAll.TooltipText = upgrades.IsEmpty
            ? "Nothing here can be upgraded that you can pay for."
            : $"Upgrade {upgrades.Orders.Count} stack(s) for {ResourceIcons.Describe(upgrades.Cost)}";
    }

    /// <summary>
    /// The 3D scene where the town type has a layout (the backdrop and the painting hidden so it shows through), else the painting; while the layout
    /// loads, the backdrop with the loading panel over it (ADR-558).
    /// </summary>
    private void ShowScene(Town town)
    {
        var shown = _scene?.Open(town.Id) ?? TownSceneShow.None;
        var inScene = shown == TownSceneShow.Shown;
        _loading.Visible = shown == TownSceneShow.Loading;
        _backdrop.Visible = !inScene;
        _painting.Visible = shown == TownSceneShow.None;
        _painting.Texture = shown == TownSceneShow.None ? Painting(town.TownType) : null; // not while loading: a painting is a picture more to load
        _stage.MouseFilter = inScene ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        if (!inScene)
        {
            ShowHovered(null);
        }
    }

    private void OnStageInput(InputEvent @event)
    {
        if (_scene is not { IsOpen: true } scene)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseMotion motion:
                scene.Hover(motion.GlobalPosition);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } when scene.HasGhost:
                HideGhost(scene); // a click puts "Show in town" away
                _stage.AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                if (scene.Pick(click.GlobalPosition))
                {
                    _stage.AcceptEvent();
                }

                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                scene.Zoom(wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
                _stage.AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } info:
                scene.Hover(info.GlobalPosition);
                if (Current is { } town && scene.Hovered is { } plot)
                {
                    InfoWindow.Current?.Open(PlotSheet(town, plot, InfoWindow.Current.Detailed), info.GlobalPosition);
                    _stage.AcceptEvent();
                }

                break;
        }
    }

    /// <summary>The scene's building under the pointer: the hand cursor, its name and state on the status bar (the subject and the detail, ADR-309).</summary>
    private void ShowHovered(PlotInfo? plot)
    {
        _stage.MouseDefaultCursorShape = plot is null ? CursorShape.Arrow : CursorShape.PointingHand;
        Hovered?.Invoke(plot?.Name, plot is null ? null : HoverText(plot));
    }

    /// <summary>A building's state for the status bar's detail: built (today), or not; then what its next level waits for (ADR-304).</summary>
    private string HoverText(PlotInfo plot)
    {
        var built = plot.State switch
        {
            PlotState.BuiltToday => "built today",
            PlotState.Built => "built",
            _ => "not built",
        };
        if (Current is not { } town)
        {
            return built;
        }

        var status = plot.Line is { } line
            ? BuildingTree.DwellingStatus(State, town, State.Creatures.Get(line))
            : BuildingTree.For(State, town).FirstOrDefault(n => n.Building == plot.Building)?.Status ?? BuildingStatus.Complete;
        var next = status switch
        {
            BuildingStatus.Available => plot.Level > 0 ? "can be upgraded" : "can be built",
            BuildingStatus.CannotAfford => plot.Level > 0 ? "its upgrade costs more than you have" : "costs more than you have",
            BuildingStatus.NeedsBuildings => plot.Level > 0 ? "its upgrade needs other buildings" : "needs other buildings",
            BuildingStatus.BuiltToday when plot.State != PlotState.BuiltToday => "the town built today: tomorrow",
            _ => null,
        };
        var click = plot.State == PlotState.NotBuilt ? " · click for the Hall" : "";
        return $"{built}{(next is null ? "" : $" · {next}")}{click}";
    }

    /// <summary>A building of the scene was clicked: its window, a dwelling's window, or its information, as its strip button does.</summary>
    private void OpenPlot(PlotInfo plot)
    {
        if (Current is not { } town || ConfirmDialog.AnyOpen)
        {
            return;
        }

        if (plot.State == PlotState.NotBuilt)
        {
            _hallSelected = plot.Id; // the Hall's tile keys are the plot ids
            ShowWindow(TownWindow.Hall);
        }
        else if (plot.Line is { } line)
        {
            ShowDwelling(line);
        }
        else if (WindowOf(plot.Building) is { } window)
        {
            ShowWindow(window);
        }
        else
        {
            InfoWindow.Current?.Open(PlotSheet(town, plot, InfoWindow.Current.Detailed), GetViewport().GetMousePosition());
        }
    }

    private InfoSheet PlotSheet(Town town, PlotInfo plot, bool detailed) =>
        plot.Line is { } line
            ? InfoSheets.Dwelling(State, town, State.Creatures.Get(line), detailed)
            : InfoSheets.Building(State, town, plot.Building, detailed);

    /// <summary>Next Monday's growth with each line's parts in the tooltip (base, fort, artifacts, growth building, Grail; next week's event is not known yet).</summary>
    private void ShowGrowth(TownOverview overview)
    {
        var built = overview.Lines.Where(l => l.DwellingLevel > 0).ToList();
        _growth.Text = $"Growth: +{built.Sum(l => l.Week)} a week ▸";
        _growth.TooltipText = built.Count == 0
            ? "No dwelling built yet."
            : string.Join('\n', built.Select(l => $"{l.Line.Name}: +{l.Week} ({string.Join(", ", l.Parts.Select(p => $"{GrowthName(p.Source)} {p.Amount:+0;−0;0}"))})"))
              + "\nBefore next week's event, drawn on Monday.";
    }

    private static string GrowthName(GrowthSource source) => source switch
    {
        GrowthSource.Base => "base",
        GrowthSource.Fort => "fort",
        GrowthSource.Artifacts => "artifacts",
        GrowthSource.GrowthBuilding => "growth building",
        _ => "Grail",
    };

    /// <summary>
    /// The window grid's buildings after its quick buttons and the governor's: each built building whose window has no quick button (the
    /// Undead Transformer) and the buildings that show their information. The quick buttons stand for the rest; the dwellings are the quick
    /// recruitment row's. The grid takes as many columns as its buttons need in <see cref="GridRows"/> rows.
    /// </summary>
    private void ShowStrip(Town town)
    {
        var state = State;
        foreach (var old in _buildingButtons)
        {
            _windowGrid.RemoveChild(old);
            old.QueueFree();
        }

        _buildingButtons.Clear();
        var catalog = TownRules.Buildings(state, town);
        foreach (var building in catalog.TownBuildings.Where(b => town.Level(b) > 0))
        {
            var window = WindowOf(building);
            if (window is { } quick && QuickWindows.Contains(quick))
            {
                continue;
            }

            var button = GridButton(new Button { Text = BuildingName(town, building) }, window is { } own ? IconOf(own) : UiIcon.BuildingInfo);
            var id = building;
            button.WithInfo(detailed => InfoSheets.Building(_session.State, town, id, detailed));
            if (window is { } opens)
            {
                button.Pressed += () => ShowWindow(opens);
            }
            else
            {
                button.Pressed += () => InfoWindow.Current?.Open(InfoSheets.Building(_session.State, town, id, InfoWindow.Current.Detailed), button.GlobalPosition + new Vector2(0, -8));
            }

            _buildingButtons.Add(button);
        }

        foreach (var button in _buildingButtons)
        {
            _windowGrid.AddChild(button);
        }

        _windowGrid.Columns = (_windowGrid.GetChildCount() + GridRows - 1) / GridRows;
    }

    /// <summary>The window a built building opens from the strip, or null for one that shows its information.</summary>
    private static TownWindow? WindowOf(BuildingId building) => building.Value switch
    {
        BuiltInBuildings.TownHall => TownWindow.Hall,
        BuiltInBuildings.Fort => TownWindow.Fort,
        BuiltInBuildings.Tavern => TownWindow.Tavern,
        BuiltInBuildings.Marketplace => TownWindow.Marketplace,
        BuiltInBuildings.Blacksmith => TownWindow.Blacksmith,
        BuiltInBuildings.MageGuild or BuiltInBuildings.WarLodge => TownWindow.Guild,
        BuiltInBuildings.Caravan => TownWindow.Caravan,
        UndeadTransformer.Building => TownWindow.Transformer,
        _ => null,
    };

    /// <summary>Upgrade all (U): what it upgrades and the total, then <see cref="UpgradeAllCommand"/> (ADR-296).</summary>
    private void UpgradeAll(Town town)
    {
        var plan = TownPlans.Upgrade(State, town);
        if (plan.IsEmpty)
        {
            ShowStatus("Nothing here can be upgraded that you can pay for.");
            return;
        }

        var body = new VBoxContainer();
        foreach (var order in plan.Orders)
        {
            body.AddChild(new Label { Text = $"{order.Count} {State.Creatures.Get(order.From).Name} → {State.Creatures.Get(order.To).Name}" });
        }

        var total = new HBoxContainer();
        total.AddChild(new Label { Text = "Total", ThemeTypeVariation = UiTheme.QuietLabel });
        total.AddChild(new CostLabel(plan.Cost, Treasury));
        body.AddChild(total);
        ConfirmDialog.Open(this, "Upgrade all", body, "Upgrade", () => Run(new UpgradeAllCommand(Player, town.Id)));
    }

    private void Switch(Town? from, int step)
    {
        if (from is null)
        {
            return;
        }

        var towns = TownListPanel.TownsOf(State, Player);
        var index = towns.ToList().FindIndex(t => t.Id == from.Id);
        if (towns.Count < 2 || index < 0)
        {
            return;
        }

        SwitchTo(towns[(index + step + towns.Count) % towns.Count].Id);
    }

    /// <summary>Another own town: the adventure HUD centres the map on it and opens it, or without a listener the screen opens it itself.</summary>
    private void SwitchTo(MapObjectId target)
    {
        if (SwitchRequested is not null)
        {
            SwitchRequested(target);
        }
        else
        {
            Open(target);
        }
    }

    /// <summary>
    /// Fills the open window for <paramref name="town"/>: rebuilt whole when anything it shows changes (its kind's events, <see cref="WindowEvents"/>),
    /// in its kept scroll, which stays where it was.
    /// </summary>
    private void FillWindow(Town town)
    {
        if (_window is null || OpenWindow is not { } window || _windowScroll is null || _windowBody is not { } body)
        {
            return;
        }

        Release(_window.Content);
        foreach (var below in _window.Content.GetChildren().Where(c => c != _windowScroll))
        {
            Discard(below); // the Hall's card under its tiles
        }

        foreach (var child in body.GetChildren())
        {
            Discard(child);
        }

        _hall = null;
        _window.Side = null; // the recruitment window's creatures
        _window.Title = Title(town, window);
        switch (window)
        {
            case TownWindow.Hall:
                FillHall(town, body, _window.Content);
                break;
            case TownWindow.Recruitment:
                FillRecruitment(town, body);
                break;
            case TownWindow.Dwelling:
                FillDwelling(town, body);
                break;
            case TownWindow.Guild:
                FillGuild(town, body);
                break;
            case TownWindow.Tavern:
                FillTavern(town, body);
                break;
            case TownWindow.Marketplace:
                FillMarketplace(town, body);
                break;
            case TownWindow.Blacksmith:
                FillBlacksmith(town, body);
                break;
            case TownWindow.Fort:
                FillFort(town, body);
                break;
            case TownWindow.Caravan:
                FillCaravan(town, body);
                break;
            case TownWindow.Governor:
                FillGovernor(town, body);
                break;
            case TownWindow.Transformer:
                FillTransformer(town, body);
                break;
        }

        FocusOrder.Chain(FocusOrder.Focusable(_window));
    }

    /// <summary>
    /// The events that change what <paramref name="window"/> shows: the town's buildings and governor, as every part's, then its kind's own (beside
    /// the whole screen's: the town, a decision, the turn), each only for this town, its heroes or its owner.
    /// </summary>
    private void WindowEvents(TownWindow window, RefreshScheduler refresh, IEventSubscriber events)
    {
        refresh.OnBuildings(events, this);
        switch (window)
        {
            case TownWindow.Hall:
                HallEvents(refresh, events);
                break;
            case TownWindow.Recruitment or TownWindow.Dwelling:
                RecruitmentEvents(refresh, events);
                break;
            case TownWindow.Guild:
                GuildEvents(refresh, events);
                break;
            case TownWindow.Tavern:
                TavernEvents(refresh, events);
                break;
            case TownWindow.Marketplace:
                MarketplaceEvents(refresh, events);
                break;
            case TownWindow.Blacksmith:
                BlacksmithEvents(refresh, events);
                break;
            case TownWindow.Fort:
                FortEvents(refresh, events);
                break;
            case TownWindow.Caravan:
                CaravanEvents(refresh, events);
                break;
            case TownWindow.Governor:
                GovernorEvents(refresh, events);
                break;
            case TownWindow.Transformer:
                TransformerEvents(refresh, events);
                break;
        }
    }

    /// <summary>Frees a window's node, hidden at once so its box lays out only what replaces it this frame.</summary>
    private static void Discard(Node node)
    {
        if (node is CanvasItem item)
        {
            item.Visible = false;
        }

        node.QueueFree();
    }

    /// <summary>Parks the kept sections' nodes out of a window's content before it is freed, so they live on for the next window.</summary>
    private void Release(Node content)
    {
        foreach (var kept in new Control[] { _caravan.Rows, _transformer.Row })
        {
            if (kept.GetParent() is { } parent && (parent == content || content.IsAncestorOf(kept)))
            {
                kept.Reparent(_parked, keepGlobalTransform: false);
            }
        }
    }

    /// <summary>Moves a kept section's node from where it is parked into a window.</summary>
    private static void Adopt(Control kept, Container into)
    {
        if (kept.GetParent() is { } parent)
        {
            parent.RemoveChild(kept);
        }

        into.AddChild(kept);
    }

    /// <summary>A line of quiet text, wrapped.</summary>
    private static Label Note(string text, Color? colour = null)
    {
        var label = new Label
        {
            Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, ThemeTypeVariation = UiTheme.QuietLabel, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = UiSizes.Width(200),
        };
        if (colour is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        return label;
    }

    /// <summary>A window's text for a building the town has not built yet.</summary>
    private Label NotBuilt(Town town, BuildingId building) =>
        Note($"{town.Name} has no {TownRules.Buildings(State, town).Get(building, 1).Name.ToLowerInvariant()} yet: build it in the Hall.");

    private static Texture2D? Painting(TownTypeId townType)
    {
        var path = $"{PaintingFolder}key_{townType}.jpg";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
