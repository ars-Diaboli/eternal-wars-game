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

public partial class TownScreenPanel
{
    private readonly TextureRect _previousTown = new()
    {
        MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
    };
    private Tween? _townFade;
    private Tween? _loadingDelay;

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
        area.AddChild(_previousTown);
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
        // The bottom army strip can make the town page wider than the viewport.
        // Centre service windows within the visible part of that page.
        void FitHost() => _windowHost.OffsetRight = Math.Min(0, Size.X - area.Size.X);
        area.Resized += FitHost;
        Resized += FitHost;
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
        _portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        void FitEmblem() => _portrait.CustomMinimumSize = UiSizes.Square(Size.X < 1440 ? 64 : EmblemSize);
        Resized += FitEmblem;
        FitEmblem();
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
                _recruitmentSection.RecruitAll(town);
            }
        };
        // On the right: the income, the growth, Upgrade all and Recruit all over the status line, and the quick recruitment row filling the rest.
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var info = new HFlowContainer();
        info.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        info.AddChild(_income);
        info.AddChild(_growth);
        var all = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        all.AddThemeConstantOverride("separation", UiSpacing.Cell);
        all.AddChild(_upgradeAll);
        all.AddChild(_recruitAll);
        info.AddChild(all);
        right.AddChild(info);
        right.AddChild(_status);
        _quickRecruitFrame.AddChild(_quickRecruit);
        _quickRecruitFrame.Resized += _recruitmentSection.FitQuickRecruit;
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
        var switching = _scene is { Town: { } previous } && previous != town.Id;
        var shown = _scene?.Open(town.Id) ?? TownSceneShow.None;
        var inScene = shown == TownSceneShow.Shown;
        _loadingDelay?.Kill();
        _loading.Visible = false;
        var waiting = shown == TownSceneShow.Loading;
        if (waiting)
        {
            _loading.SetTown(town.Name);
            _loadingDelay = CreateTween();
            _loadingDelay.TweenInterval(0.3);
            _loadingDelay.TweenCallback(Callable.From(_loading.Show));
        }

        // Keep the old 3D town under a light scrim. Only the scenery dissolves, the bars stay interactive.
        _backdrop.Color = switching && waiting ? new Color(0, 0, 0, 0.27f) : UiTheme.Background;
        _backdrop.Visible = !inScene;
        if (switching && inScene)
        {
            DissolveTown();
        }

        _painting.Visible = shown == TownSceneShow.None;
        _painting.Texture = shown == TownSceneShow.None ? Painting(town.TownType) : null; // not while loading: a painting is a picture more to load
        _stage.MouseFilter = inScene ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        if (!inScene)
        {
            ShowHovered(null);
        }
    }

    private void DissolveTown()
    {
        var duration = ScreenMotion.Seconds(Core.Domain.Settings.SpeedSettings.Seconds(_scene!.Speed(), 0.2));
        if (duration <= 0 || GetViewport().GetTexture().GetImage() is not { } frame)
        {
            return;
        }

        _townFade?.Kill();
        using (frame)
        {
            _previousTown.Texture = ImageTexture.CreateFromImage(frame);
        }

        _previousTown.Size = GetViewportRect().Size;
        _previousTown.GlobalPosition = Vector2.Zero;
        _previousTown.Modulate = Colors.White;
        _townFade = CreateTween();
        _townFade.TweenProperty(_previousTown, "modulate:a", 0f, duration);
        _townFade.TweenCallback(Callable.From(() => _previousTown.Texture = null));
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
            _hallSection.Select(plot.Id); // the Hall's tile keys are the plot ids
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
                button.Pressed += () => InfoWindowExtensions.Inspect(button);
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
    internal void FillWindow(Town town)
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

        _hallSection.Close();
        _window.Side = null; // the recruitment window's creatures
        _window.Title = Title(town, window);
        switch (window)
        {
            case TownWindow.Hall:
                _hallSection.FillHall(town, body, _window.Content);
                break;
            case TownWindow.Recruitment:
                _recruitmentSection.FillRecruitment(town, body);
                break;
            case TownWindow.Dwelling:
                _recruitmentSection.FillDwelling(town, body);
                break;
            case TownWindow.Guild:
                _shopsSection.FillGuild(town, body);
                break;
            case TownWindow.Tavern:
                _shopsSection.FillTavern(town, body);
                break;
            case TownWindow.Marketplace:
                _shopsSection.FillMarketplace(town, body);
                break;
            case TownWindow.Blacksmith:
                _shopsSection.FillBlacksmith(town, body);
                break;
            case TownWindow.Fort:
                _defencesSection.FillFort(town, body);
                break;
            case TownWindow.Caravan:
                _defencesSection.FillCaravan(town, body);
                break;
            case TownWindow.Governor:
                _defencesSection.FillGovernor(town, body);
                break;
            case TownWindow.Transformer:
                _defencesSection.FillTransformer(town, body);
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
                _hallSection.HallEvents(refresh, events);
                break;
            case TownWindow.Recruitment or TownWindow.Dwelling:
                _recruitmentSection.RecruitmentEvents(refresh, events);
                break;
            case TownWindow.Guild:
                _shopsSection.GuildEvents(refresh, events);
                break;
            case TownWindow.Tavern:
                _shopsSection.TavernEvents(refresh, events);
                break;
            case TownWindow.Marketplace:
                _shopsSection.MarketplaceEvents(refresh, events);
                break;
            case TownWindow.Blacksmith:
                _shopsSection.BlacksmithEvents(refresh, events);
                break;
            case TownWindow.Fort:
                _defencesSection.FortEvents(refresh, events);
                break;
            case TownWindow.Caravan:
                _defencesSection.CaravanEvents(refresh, events);
                break;
            case TownWindow.Governor:
                _defencesSection.GovernorEvents(refresh, events);
                break;
            case TownWindow.Transformer:
                _defencesSection.TransformerEvents(refresh, events);
                break;
        }
    }

    /// <summary>Frees a window's node, hidden at once so its box lays out only what replaces it this frame.</summary>
    internal static void Discard(Node node)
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
    internal static void Adopt(Control kept, Container into)
    {
        if (kept.GetParent() is { } parent)
        {
            parent.RemoveChild(kept);
        }

        into.AddChild(kept);
    }

    /// <summary>A line of quiet text, wrapped.</summary>
    internal static Label Note(string text, Color? colour = null)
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
    internal Label NotBuilt(Town town, BuildingId building) =>
        Note($"{town.Name} has no {TownRules.Buildings(State, town).Get(building, 1).Name.ToLowerInvariant()} yet: build it in the Hall.");

    private static Texture2D? Painting(TownTypeId townType)
    {
        var path = $"{PaintingFolder}key_{townType}.jpg";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
