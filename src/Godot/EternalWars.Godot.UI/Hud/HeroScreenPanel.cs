using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The hero screen (ADR-407, ADR-461), on one page that scrolls only when the window is too small for it (ADR-460):
/// <list type="bullet">
/// <item>the title row: previous and next hero, the crest and the name (a click opens the hero's information window), the strip of the
/// player's heroes (the shown one raised; a click switches), Dismiss hero (<see cref="HeroDismissSection"/>), close;</item>
/// <item>three columns: the portrait card (<see cref="HeroPortraitCard"/>: the preferred creature and the specialty beside the portrait, the
/// stats, morale, luck and scouting, the bars, waiting level-ups); the paper doll with its misc column on the left and the war machines upright
/// on its right (in colour), the relics and sets under it; the tabs Skills, Spells (the book by school and the adventure spells) and Biography
/// (when the map's author wrote one, ADR-257);</item>
/// <item>the bottom row, in halves: the army (its slots filling the half) with its action strip, and the backpack.</item>
/// </list>
/// Refusals and notes go to the status bar (ADR-204).
/// The parts are <see cref="HeroSection"/>s (ADR-223), each rebuilt alone on its own events; the screen rebuilds them all when it opens and when
/// the turn passes or a hero leaves. The keys are <see cref="HeroScreenKeys"/>': Escape drops what is picked (an artifact, a stack), else closes
/// the screen; H closes it; [ and ] step through the heroes; Ctrl + Tab walks the tabs. Tab walks the focus through the panels left to right
/// and top to bottom (<see cref="FocusOrder"/>), the arrows to the nearest control that way, and Enter acts on the focused control (an
/// artifact: put on or take off). The keys stay off while a question is open, a text field has the focus or a window covers the screen.
/// </summary>
public partial class HeroScreenPanel : PanelContainer, IHeroSectionHost
{
    private const int StripPortrait = 36;
    private const int ShownPortrait = 48;

    /// <summary>The doll's, the backpack's and the war machines' tiles on a wide window: larger than the exchange screen's (ADR-461).</summary>
    private const int GearTile = 64;

    /// <summary>Under this many pixels of UI width the gear takes the default tiles and the backpack 8 × 2, so the page fits 1280 × 720.</summary>
    private const int NarrowWidth = 1600;

    private readonly HeroHeaderSection _header;
    private readonly HeroCardSection _card;
    private HeroGearSection _gear = null!; // sized for the window when the screen is built
    private readonly HeroSkillIconsSection _skills;
    private readonly SpellSchoolsSection _spells;
    private readonly AdventureSpellsSection _adventure;
    private readonly HeroArmySection _army;
    private WarMachineSlotsSection _machines = null!;
    private readonly HeroDismissSection _dismiss;
    private HeroSection[] _sections = [];
    private readonly VBoxContainer _page = new();
    private readonly HBoxContainer _heroStrip = new();
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly Label _biography = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private HBoxContainer _columns = null!;
    private HBoxContainer _bottom = null!;
    private bool _mirrored;
    private bool _narrow; // a window under NarrowWidth: smaller tiles and narrower side columns
    private GameSession _session = null!;
    private HeroId? _hero;

    public HeroScreenPanel()
    {
        _header = new HeroHeaderSection(this);
        _card = new HeroCardSection(this);
        _skills = new HeroSkillIconsSection(this);
        _spells = new SpellSchoolsSection(this);
        _adventure = new AdventureSpellsSection(this);
        _army = new HeroArmySection(this);
        _dismiss = new HeroDismissSection(this);
    }

    public event Action? Closed;

    /// <summary>
    /// An adventure spell that is aimed at a cell was picked for the hero (Dimension Door, Distant Vision, Eavesdrop, Town Portal from rank II):
    /// the map's next click is its cell. The screen closes.
    /// </summary>
    public event Action<HeroId, string>? AdventureSpellArmed;

    /// <summary>Ledger of Ages III is open on the hero for the week: read it again (no cost).</summary>
    public event Action<HeroId>? LedgerReopened;

    /// <summary>Eavesdrop III listens to a town for the week: show it again (no cost).</summary>
    public event Action<HeroId, MapObjectId>? EavesdropReopened;

    /// <summary>The hero the screen shows, if it is open.</summary>
    public HeroId? CurrentHero => Visible ? _hero : null;

    /// <summary>
    /// The map's mirror (ADR-313, ADR-460): the columns run tabs, doll, portrait card, and the bottom row backpack, machines, army, so the screen
    /// keeps the map's sides. The focus order follows, still left to right.
    /// </summary>
    public bool Mirrored
    {
        get => _mirrored;
        set
        {
            if (value == _mirrored)
            {
                return;
            }

            _mirrored = value;
            if (_columns is not null) // else Bind builds them so
            {
                ReverseRows();
            }
        }
    }

    /// <summary>The columns and the bottom row in the other order (<see cref="Mirrored"/>).</summary>
    private void ReverseRows()
    {
        foreach (var row in new[] { _columns, _bottom })
        {
            foreach (var child in row.GetChildren())
            {
                row.MoveChild(child, 0); // each to the front in turn: the order reversed
            }
        }
    }

    /// <summary>Whether a window covers the screen (the ledger reopened over it, the game menu): its keys and focus are left alone.</summary>
    public Func<bool>? IsCovered { get; set; }

    /// <summary>Repeats a refusal or note on the status bar (ADR-204), where the screen's own line may be out of the eye's way; the HUD sets it.</summary>
    public Action<string>? Announce { get; set; }

    GameSession IHeroSectionHost.Session => _session;

    Hero? IHeroSectionHost.Shown => Shown;

    private Hero? Shown => Visible && _hero is { } id ? Of(id) : null;

    public void Bind(GameSession session)
    {
        _session = session;
        _narrow = IsInsideTree() && GetViewportRect().Size.X < NarrowWidth;
        var tile = _narrow ? ArtifactTile.DefaultSize : GearTile;
        _gear = new HeroGearSection(this, tile, columns: _narrow ? 8 : 10);
        _machines = new WarMachineSlotsSection(this, vertical: true, coloured: true, tile);
        _sections = [_header, _card, _gear, _skills, _spells, _adventure, _army, _machines, _dismiss];
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -StatusBar.Height; // the status bar stays in sight below (ADR-204)
        OffsetTop = ResourceTopBar.Height; // and the top bar above (ADR-309)
        this.UseOpaqueBackground(UiSpacing.Padding);
        _page.AddThemeConstantOverride("separation", UiSpacing.Gap);
        this.AddScrollingPage(_page); // scrolls only when the window is too small for it (ADR-460)
        _page.AddChild(TitleRow());
        _columns = Columns();
        _page.AddChild(_columns);
        _bottom = BottomRow();
        _page.AddChild(_bottom);
        if (_mirrored)
        {
            ReverseRows();
        }
        Visible = false;

        // Whether the hero is still the current player's, and the strip of heroes.
        new RefreshScheduler(this, Refresh)
            .On<TurnStarted>(session.Events)
            .On<HeroDefeated>(session.Events)
            .On<HeroDismissed>(session.Events);
        this.SubscribeWhileInTree<RelicReady>(session.Events, e =>
            ((IHeroSectionHost)this).ShowStatus($"All pieces of {_session.State.Artifacts.Get(e.Relic).Name} are worn: press Join to assemble it."));
        foreach (var section in _sections)
        {
            section.Watch(session.Events);
        }

        _army.Strip.KeysAllowed = KeysOn; // Delete too stays off under the game menu or the ledger
        _card.Card.LevelUpRequested += _ => Close(); // the level-up question waits over the map
    }

    public void Open(HeroId hero)
    {
        _hero = hero;
        _army.Bars.Picked = null;
        _gear.Reset();
        ((IHeroSectionHost)this).ShowStatus("");
        if (IsInsideTree() && GetViewport().GuiGetFocusOwner() is { } owner && !IsAncestorOf(owner))
        {
            owner.ReleaseFocus(); // Enter or Space must not press the map's button that opened the screen, now behind it
        }

        Refresh();
    }

    public void Close()
    {
        var wasOpen = _hero is not null;
        _hero = null;
        Visible = false;
        if (wasOpen)
        {
            Closed?.Invoke();
        }
    }

    /// <summary>
    /// The focus keys (Tab, Shift + Tab, the arrows, the d-pad), ahead of the GUI: the order is chained afresh, as a section rebuilds its controls
    /// alone, and a focus outside the screen (the map's button that opened it, or none) comes to the screen's first control.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (KeysOn() && FocusOrder.IsFocusKey(@event) && FocusOrder.Enter(this, ChainFocus(), @event))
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
        if (!KeysOn())
        {
            return;
        }

        var handled = true;
        if (HeroScreenKeys.Pressed(@event, HeroKey.Back))
        {
            Back();
        }
        else if (HeroScreenKeys.Pressed(@event, HeroKey.Close))
        {
            Close();
        }
        else if (HeroScreenKeys.Pressed(@event, HeroKey.PreviousHero))
        {
            Step(-1);
        }
        else if (HeroScreenKeys.Pressed(@event, HeroKey.NextHero))
        {
            Step(1);
        }
        else if (HeroScreenKeys.Pressed(@event, HeroKey.NextTab))
        {
            NextTab();
        }
        else if (HeroScreenKeys.Pressed(@event, HeroKey.ActionMenu))
        {
            OpenActions();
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

    public override void _Notification(int what)
    {
        // While an artifact is dragged the places that take it are marked (the drag data is set before the notification).
        if (what == NotificationDragBegin && Visible)
        {
            _gear.DragChanged(ArtifactDrag.Dragged(GetViewport()));
        }
        else if (what == NotificationDragEnd)
        {
            _gear.DragChanged(null);
        }
    }

    /// <summary>The screen's keys act: it shows, uncovered, with no question open and no text field (the LAN chat line) holding the focus.</summary>
    private bool KeysOn() =>
        Visible && !ConfirmDialog.AnyOpen && IsCovered?.Invoke() != true && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit);

    /// <summary>
    /// The focus order: the controls that take the focus in tree order, the title row, the three columns, then the bottom row. The hero strip
    /// stays out ([ and ] step through the heroes): its buttons are made anew whenever a hero opens.
    /// </summary>
    private List<Control> ChainFocus()
    {
        var chain = FocusOrder.Focusable(_page).Where(c => c is not BaseButton { Disabled: true } && c.GetParent() != _heroStrip).ToList();
        FocusOrder.Chain(chain);
        return chain;
    }

    /// <summary>Escape: drops what is picked (an artifact, then a stack), else closes.</summary>
    private void Back()
    {
        if (_gear.Unpick())
        {
            ((IHeroSectionHost)this).ShowStatus("");
        }
        else if (_army.Bars.Picked is not null)
        {
            _army.Bars.Picked = null;
        }
        else
        {
            Close();
        }
    }

    /// <summary>
    /// The Menu key, the controller's X (ADR-460): the focused stack's actions (the action strip's) or the focused artifact's (put on or take
    /// off, information) as a list under it.
    /// </summary>
    private void OpenActions()
    {
        switch (GetViewport().GuiGetFocusOwner())
        {
            case Button slot when _army.Bar.Slots.ToList().IndexOf(slot) is var index and >= 0:
                ActionMenu.Open(slot, _army.Strip.Actions(new ArmySlot(_army.Bar.ArmyKey, index)));
                break;
            case ArtifactTile tile:
                ActionMenu.Open(tile, _gear.Actions(tile));
                break;
        }
    }

    /// <summary>Ctrl + Tab: the next tab that shows (Skills, Spells, Biography when the hero has one), round.</summary>
    private void NextTab()
    {
        var count = _tabs.GetTabCount();
        for (var step = 1; step < count; step++)
        {
            var index = (_tabs.CurrentTab + step) % count;
            if (!_tabs.IsTabHidden(index))
            {
                _tabs.CurrentTab = index;
                return;
            }
        }
    }

    void IHeroSectionHost.ArmAdventureSpell(HeroId hero, string spell)
    {
        AdventureSpellArmed?.Invoke(hero, spell);
        Close();
    }

    void IHeroSectionHost.ReopenLedger(HeroId hero) => LedgerReopened?.Invoke(hero);

    void IHeroSectionHost.ReopenEavesdrop(HeroId hero, MapObjectId town) => EavesdropReopened?.Invoke(hero, town);

    void IHeroSectionHost.Run(GameCommand command) => ((IHeroSectionHost)this).RunAll([command]);

    bool IHeroSectionHost.RunAll(IReadOnlyList<GameCommand> commands)
    {
        ((IHeroSectionHost)this).ShowStatus("");
        foreach (var command in commands)
        {
            var result = _session.Execute(command);
            if (!result.IsAccepted)
            {
                ((IHeroSectionHost)this).ShowStatus($"Refused: {result.Error}");
                return false;
            }
        }

        return true;
    }

    void IHeroSectionHost.ShowStatus(string text)
    {
        if (Visible)
        {
            Announce?.Invoke(text); // a cleared line clears the bar too, so no picking hint or refusal outlives its moment; a hidden screen keeps off it
        }
    }

    /// <summary>A column's frame: a panel drawn by the shader (ADR-310), the flat box in high contrast.</summary>
    private static PanelContainer Frame(Control content)
    {
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, UiSpacing.Padding, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, UiSpacing.Padding)));
        frame.AddChild(content);
        return frame;
    }

    private static Label Heading(string text) => new() { Text = text, ThemeTypeVariation = UiTheme.QuietLabel };

    /// <summary>◄ crest name [heroes] ► … ×</summary>
    private HBoxContainer TitleRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var previous = new Button { Text = "Previous hero" }.WithIcon(UiIcon.ArrowLeft);
        previous.SetMeta(UiIcons.StatusLabelMeta, HeroScreenKeys.Hint(HeroKey.PreviousHero));
        previous.Pressed += () => Step(-1);
        row.AddChild(previous);
        row.AddChild(_header.Crest);
        var title = _header.Title;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.TooltipText = "The hero's information (or a right click)";
        title.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        title.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && InfoWindow.Current is { } window && Shown is { } hero)
            {
                window.Open(InfoSheets.Hero(_session.State, hero, _session.State.CurrentPlayer.Id, window.Detailed));
                title.AcceptEvent();
            }
        };
        title.WithInfo(detailed => Shown is { } hero ? InfoSheets.Hero(_session.State, hero, _session.State.CurrentPlayer.Id, detailed) : null);
        row.AddChild(title);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(UiSpacing.Section, 0), MouseFilter = MouseFilterEnum.Ignore });
        _heroStrip.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _heroStrip.Alignment = BoxContainer.AlignmentMode.Center;
        _heroStrip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(_heroStrip);
        var next = new Button { Text = "Next hero" }.WithIcon(UiIcon.ArrowRight);
        next.SetMeta(UiIcons.StatusLabelMeta, HeroScreenKeys.Hint(HeroKey.NextHero));
        next.Pressed += () => Step(1);
        row.AddChild(next);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(UiSpacing.Section, 0), MouseFilter = MouseFilterEnum.Ignore }); // set apart
        _dismiss.Button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_dismiss.Button);
        var close = Screens.CloseButton(Close);
        close.SetMeta(UiIcons.StatusLabelMeta, $"Close ({HeroScreenKeys.All[HeroKey.Close].Key}, Escape)");
        row.AddChild(close);
        return row;
    }

    /// <summary>The portrait card, the doll, the tabs.</summary>
    private HBoxContainer Columns()
    {
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap);

        var card = Frame(_card.Card);
        card.CustomMinimumSize = UiSizes.Width(_narrow ? 330 : 380);
        columns.AddChild(card);

        // The figure with its misc column, and the war machines upright on its right (ADR-461).
        var doll = new VBoxContainer();
        doll.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var figure = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        figure.AddThemeConstantOverride("separation", UiSpacing.Section);
        figure.AddChild(_gear.Doll);
        _machines.Row.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        figure.AddChild(_machines.Row);
        doll.AddChild(figure);
        _gear.Relics.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _gear.Relics.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; // under the figure, as wide as a long relic's line
        _gear.Relics.CustomMinimumSize = UiSizes.Width(340);
        doll.AddChild(_gear.Relics);
        _gear.TakeOffAll.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        doll.AddChild(_gear.TakeOffAll);
        var centre = Frame(doll);
        centre.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        columns.AddChild(centre);

        _tabs.AddChild(Scrolled("Skills", _skills.Rows));
        var spells = new VBoxContainer();
        spells.AddThemeConstantOverride("separation", UiSpacing.Row);
        spells.AddChild(_spells.Rows);
        spells.AddChild(Heading("Adventure spells (mana and 500 movement points)"));
        spells.AddChild(_adventure.Row);
        _tabs.AddChild(Scrolled("Spells", spells));
        _tabs.AddChild(Scrolled("Biography", _biography));
        _tabs.GetTabBar().TooltipText = $"Skills, spells and biography ({HeroScreenKeys.Hint(HeroKey.NextTab)})";
        var right = Frame(_tabs);
        right.CustomMinimumSize = UiSizes.Width(_narrow ? 340 : 480);
        columns.AddChild(right);
        return columns;
    }

    private static ScrollContainer Scrolled(string name, Control content)
    {
        var scroll = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(content);
        return scroll;
    }

    /// <summary>The army with its strip, and the backpack: each half the row (ADR-461).</summary>
    private HBoxContainer BottomRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);

        var army = new VBoxContainer();
        army.AddThemeConstantOverride("separation", UiSpacing.Cell);
        army.AddChild(Heading("Army"));
        _army.Bar.ShowsHero = false; // the screen's portrait card is the hero's
        _army.Bar.FillWidth = true;
        _army.Bar.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        army.AddChild(_army.Bar);
        army.AddChild(_army.Strip);
        foreach (var half in new[] { Frame(army), Frame(_gear.Backpack) })
        {
            half.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            half.SizeFlagsStretchRatio = 1;
            row.AddChild(half);
        }

        return row;
    }

    private Hero? Of(HeroId id)
    {
        var state = _session.State;
        return state.HeroesOf(state.CurrentPlayer.Id).FirstOrDefault(h => h.Id == id);
    }

    private void Step(int direction)
    {
        var state = _session.State;
        var heroes = state.HeroesOf(state.CurrentPlayer.Id).Select(h => h.Id).ToList();
        if (_hero is { } current && heroes.IndexOf(current) is var index and >= 0 && heroes.Count > 1)
        {
            Open(heroes[(index + direction + heroes.Count) % heroes.Count]);
        }
    }

    /// <summary>A small portrait of each of the player's heroes, the shown one larger and lit in the player's colour; a click switches to it.</summary>
    private void ShowHeroStrip(Hero shown)
    {
        _heroStrip.ClearChildren();
        var state = _session.State;
        var colour = Palette.ForPlayer(state, shown.Owner);
        foreach (var hero in state.HeroesOf(state.CurrentPlayer.Id))
        {
            var size = hero.Id == shown.Id ? ShownPortrait : StripPortrait;
            var button = new Button
            {
                Text = hero.Name,
                ToggleMode = true,
                ButtonPressed = hero.Id == shown.Id,
                FocusMode = FocusModeEnum.None,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            }.WithIcon(HeroIcons.PortraitOrPlaceholder(hero.PortraitHero, hero.Name, size), size);
            UiFrames.Bevel(button, BevelKind.Slot).SelectedTint = colour; // the shown hero's rim and glow in the player's colour (ADR-310)
            var id = hero.Id;
            button.Pressed += () =>
            {
                if (id == _hero)
                {
                    ShowHeroStrip(shown); // it stays raised
                    return;
                }

                Open(id);
            };
            _heroStrip.AddChild(button);
        }
    }

    private void Refresh()
    {
        if (_hero is not { } id)
        {
            return;
        }

        if (Of(id) is not { } hero)
        {
            Close();
            return;
        }

        Visible = true;
        ShowHeroStrip(hero);
        _biography.Text = hero.Biography ?? "";
        var biography = _tabs.GetTabIdxFromControl(_biography.GetParent<Control>());
        var onBiography = _tabs.CurrentTab == biography;
        _tabs.SetTabHidden(biography, hero.Biography is null);
        if (hero.Biography is null && onBiography)
        {
            _tabs.CurrentTab = 0; // back to the skills, not the tab Godot picks
        }

        foreach (var section in _sections)
        {
            section.Show(hero);
        }

        ChainFocus();
    }
}
