using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The hero screen (ADR-407, ADR-461), on one page that scrolls only when the window is too small for it (ADR-460):
/// <list type="bullet">
/// <item>three columns: the portrait card (<see cref="HeroPortraitCard"/>: the name, level and class, the preferred creature and the specialty
/// under the portrait, the stats, morale, luck and scouting, the bars, waiting level-ups, the secondary skills by whole groups, ADR-463); the
/// paper doll with its misc column on the left and the war machines upright on its right (in colour), the relics and sets under it, the spell
/// book's, Take off all's and Dismiss hero's buttons, and the backpack beside it, its scroll bar only while the artifacts do not fit; the
/// player's heroes in a column on the right, from the top;</item>
/// <item>under the doll the army with its formation (loose or tight, ADR-462) and its action strip.</item>
/// </list>
/// The close button stands on the resources' bar above the screen (ADR-463); every panel is 16 px inside at the sides, 12 at the top and bottom.
/// The spell book opens as a window over the screen.
/// Refusals and notes go to the status bar (ADR-204).
/// The parts are <see cref="HeroSection"/>s (ADR-223), each rebuilt alone on its own events; the screen rebuilds them all when it opens and when
/// the turn passes or a hero leaves. The keys are <see cref="HeroScreenKeys"/>': Escape drops what is picked (an artifact, a stack), else closes
/// the screen; H closes it; [ and ] step through the heroes; Ctrl + Tab toggles the spell book. Tab walks the focus through the panels left to right
/// and top to bottom (<see cref="FocusOrder"/>), the arrows to the nearest control that way, and Enter acts on the focused control (an
/// artifact: put on or take off). The keys stay off while a question is open, a text field has the focus or a window covers the screen.
/// </summary>
public partial class HeroScreenPanel : PanelContainer, IHeroSectionHost
{
    /// <summary>The doll's, the backpack's and the war machines' tiles on a wide window: larger than the exchange screen's (ADR-461).</summary>
    private const int GearTile = 72;

    /// <summary>Under this many pixels of UI width the gear takes the default tiles and the backpack 8 × 2, so the page fits 1280 × 720.</summary>
    private const int NarrowWidth = 1600;

    private readonly HeroHeaderSection _header;
    private readonly HeroCardSection _card;
    private HeroGearSection _gear = null!; // sized for the window when the screen is built
    private readonly HeroSkillIconsSection _skills;
    private readonly SpellSchoolsSection _spells;
    private readonly AdventureSpellsSection _adventure;
    private readonly HeroArmySection _army;
    private readonly HeroFormationSection _formation;
    private WarMachineSlotsSection _machines = null!;
    private readonly HeroDismissSection _dismiss;
    private HeroSection[] _sections = [];
    private readonly VBoxContainer _page = new();
    private readonly HeroListPanel _heroes = new() { CardToLeft = true };
    private readonly ColorRect _bookOverlay = new() { Color = UiTheme.WindowDim, Visible = false, MouseFilter = MouseFilterEnum.Stop };
    private readonly WindowFrame _book = new("Spell book");
    private readonly Button _bookButton = new Button { Text = "Spell book" }.WithIcon(UiIcon.SpellBook);
    private Texture2D? _disabledBookIcon;
    private HBoxContainer _columns = null!;
    private readonly HBoxContainer _equipmentRow = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
    private bool _mirrored;
    private bool _narrow; // a window under NarrowWidth: smaller tiles and narrower side columns
    private int GearTileSize => _narrow ? ArtifactTile.DefaultSize : GearTile;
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
        _formation = new HeroFormationSection(this);
        _dismiss = new HeroDismissSection(this);
    }

    public event Action? Closed;

    /// <summary>The close button's name and keys on the status bar; the button stands on the resources' bar (ADR-463).</summary>
    public static string CloseLabel => $"Close ({HeroScreenKeys.All[HeroKey.Close].Key}, Escape)";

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
                _heroes.CardToLeft = !value;
                ReverseRows();
            }
        }
    }

    /// <summary>The columns and the bottom row in the other order (<see cref="Mirrored"/>).</summary>
    private void ReverseRows()
    {
        foreach (var row in new[] { _columns, _equipmentRow })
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
        var tile = GearTileSize;
        _gear = new HeroGearSection(this, tile, scrollingBackpack: true);
        _machines = new WarMachineSlotsSection(this, vertical: true, coloured: true, tile);
        var slotGap = Mathf.RoundToInt(tile * 0.2f);
        _gear.Doll.SpaceMiscSlots(slotGap);
        _machines.Row.AddThemeConstantOverride("separation", slotGap);
        _sections = [_header, _card, _gear, _skills, _spells, _adventure, _army, _formation, _machines, _dismiss];
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -StatusBar.Height; // the status bar stays in sight below (ADR-204)
        OffsetTop = ResourceTopBar.Height; // and the top bar above (ADR-309)
        this.UseOpaqueBackground(UiSpacing.Padding);
        _page.AddThemeConstantOverride("separation", UiSpacing.Gap);
        this.AddScrollingPage(_page); // scrolls only when the window is too small for it (ADR-460)
        _columns = Columns();
        _page.AddChild(_columns);
        BuildSpellWindow();
        if (_mirrored)
        {
            _heroes.CardToLeft = false;
            ReverseRows();
        }
        Visible = false;

        // Whether the hero is still the current player's, and the strip of heroes.
        new RefreshScheduler(this, Refresh)
            .On<SpellBookBought>(session.Events)
            .On<TurnStarted>(session.Events)
            .On<HeroDefeated>(session.Events)
            .On<HeroDismissed>(session.Events);
        this.SubscribeWhileInTree<RelicReady>(session.Events, e =>
            ((IHeroSectionHost)this).ShowStatus($"All pieces of {_session.State.Artifacts.Get(e.Relic).Name} are worn: press Join to assemble it."));
        foreach (var section in _sections)
        {
            section.Watch(session.Events);
        }

        _army.Strip.KeysAllowed = () => KeysOn() && !_bookOverlay.Visible; // Delete too stays off under the game menu or the ledger
        _card.Card.LevelUpRequested += _ => Close(); // the level-up question waits over the map
    }

    public void Open(HeroId hero)
    {
        _bookOverlay.Hide();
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
        _bookOverlay.Hide();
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
        if (KeysOn() && FocusOrder.IsFocusKey(@event) && FocusOrder.Enter(_bookOverlay.Visible ? _book : this, ChainFocus(), @event))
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

        if (_bookOverlay.Visible)
        {
            if (HeroScreenKeys.Pressed(@event, HeroKey.Back) || HeroScreenKeys.Pressed(@event, HeroKey.NextTab) || HeroScreenKeys.Pressed(@event, HeroKey.Close))
            {
                CloseBook();
            }
            GetViewport().SetInputAsHandled();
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
            OpenBook();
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
    /// The focus order: the controls that take the focus in tree order, the three columns, then the bottom row. The hero selector uses [ and ] to step through the heroes.
    /// </summary>
    private List<Control> ChainFocus()
    {
        var chain = FocusOrder.Focusable(_bookOverlay.Visible ? (Control)_book : _page).Where(c => c is not BaseButton { Disabled: true }).ToList();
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

    private void BuildSpellWindow()
    {
        AddChild(_bookOverlay);
        _bookOverlay.AddChild(_book);
        _book.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _book.AnchorLeft = 0.15f;
        _book.AnchorRight = 0.85f;
        _book.AnchorTop = 0.1f;
        _book.AnchorBottom = 0.9f;
        _book.CloseRequested += CloseBook;
        var spells = new VBoxContainer();
        spells.AddThemeConstantOverride("separation", UiSpacing.Row);
        spells.AddChild(_spells.Rows);
        spells.AddChild(Heading("Adventure spells (mana and 500 movement points)"));
        spells.AddChild(_adventure.Row);
        var scroll = Scrolled("Spells", spells);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        _book.Content.AddChild(scroll);
    }

    private void OpenBook()
    {
        if (Shown is not { } hero)
        {
            return;
        }

        if (!hero.HasSpellBook)
        {
            return;
        }

        _book.Title = $"{hero.Name} — Spell book";
        _bookOverlay.Show();
        _spells.Show(hero);
        _adventure.Show(hero);
        ChainFocus().FirstOrDefault()?.GrabFocus();
    }

    private void CloseBook()
    {
        _bookOverlay.Hide();
        ChainFocus();
        _bookButton.GrabFocus();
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

    /// <summary>
    /// A panel's frame: drawn by the shader (ADR-310), the flat box in high contrast; 16 px inside at the sides and 12 at the top and bottom
    /// (ADR-463).
    /// </summary>
    private static PanelContainer Frame(Control content)
    {
        var frame = new PanelContainer();
        var flat = UiTheme.Box(UiTheme.Face, UiTheme.Border, UiSpacing.PanelEnd);
        flat.ContentMarginLeft = flat.ContentMarginRight = UiSpacing.PanelSide;
        frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, UiSpacing.PanelEnd, horizontal: UiSpacing.PanelSide, flat: flat));
        frame.AddChild(content);
        return frame;
    }

    private static Label Heading(string text) => new() { Text = text, ThemeTypeVariation = UiTheme.QuietLabel };

    /// <summary>The portrait card, the doll and the hero selector.</summary>
    private HBoxContainer Columns()
    {
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap);

        var identity = new HBoxContainer();
        identity.AddThemeConstantOverride("separation", UiSpacing.Cell);
        identity.AddChild(_header.Crest);
        var title = _header.Title;
        title.MouseFilter = MouseFilterEnum.Stop;
        title.TooltipText = "The hero's information (or a right click)";
        title.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        title.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
        title.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && InfoWindow.Current is { } window && Shown is { } hero)
            {
                window.Open(InfoSheets.Hero(_session.State, hero, _session.State.CurrentPlayer.Id, window.Detailed));
                title.AcceptEvent();
            }
        };
        title.WithInfo(detailed => Shown is { } hero ? InfoSheets.Hero(_session.State, hero, _session.State.CurrentPlayer.Id, detailed) : null);
        // The name and, under it from the same edge, the level and class, both beside the crest (ADR-481).
        var lines = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", 0);
        lines.AddChild(title);
        _header.LevelAndClass.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        lines.AddChild(_header.LevelAndClass);
        identity.AddChild(lines);
        var header = _card.Card.Header!;
        header.AddChild(identity);

        var skills = Scrolled("SecondarySkills", _skills.Rows);
        skills.CustomMinimumSize = UiSizes.Height(HeroSkillIconsSection.TableHeight);
        _card.Card.AddChild(skills);
        var card = Frame(_card.Card);
        card.CustomMinimumSize = UiSizes.Width((_narrow ? 330 : 380) + 2 * UiSpacing.PanelSide);
        columns.AddChild(card);

        // The figure with its misc column, and the war machines upright on its right (ADR-461).
        var doll = new VBoxContainer();
        doll.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var figure = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        figure.AddThemeConstantOverride("separation", _gear.Doll.ColumnGap); // the machines as far from the figure as the misc column
        figure.AddChild(_gear.Doll);
        _machines.Row.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        figure.AddChild(_machines.Row);
        doll.AddChild(figure);
        _gear.Relics.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _gear.Relics.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; // under the figure, as wide as a long relic's line
        _gear.Relics.CustomMinimumSize = UiSizes.Width(340);
        doll.AddChild(_gear.Relics);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        actions.AddThemeConstantOverride("separation", UiSpacing.Gap);
        if (IconLibrary.Path("spell_book", IconStyle.Aluminium) is { } silverBook)
        {
            _disabledBookIcon = UiIcons.LoadScaled(silverBook, UiIcons.WindowSize);
        }
        _bookButton.AddThemeColorOverride("icon_disabled_color", UiTheme.DimmedMissing);
        _bookButton.Pressed += OpenBook;
        actions.AddChild(_bookButton);
        actions.AddChild(_gear.TakeOffAll);
        actions.AddChild(_dismiss.Button);
        doll.AddChild(actions);
        var inventory = new HBoxContainer();
        inventory.AddThemeConstantOverride("separation", UiSpacing.Section);
        doll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        inventory.AddChild(doll);
        inventory.AddChild(_gear.Backpack);
        var centre = Frame(inventory);
        centre.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _equipmentRow.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _equipmentRow.AddChild(centre);
        var side = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        side.AddThemeConstantOverride("separation", UiSpacing.Gap);
        side.AddChild(_equipmentRow);
        side.AddChild(BottomRow());
        columns.AddChild(side);
        _heroes.Bind(_session);
        _heroes.HeroSelected += id =>
        {
            if (_hero is { } current && HeroCard.CanSwitchTo(_session.State, current, id))
            {
                Open(id);
            }
        };

        // The hero list fills the right-hand column from the top; the close button is on the resources' bar above (ADR-463).
        var list = Frame(_heroes);
        list.SizeFlagsVertical = SizeFlags.ExpandFill;
        _equipmentRow.AddChild(list);
        return columns;
    }

    private static ScrollContainer Scrolled(string name, Control content)
    {
        var scroll = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(content);
        return scroll;
    }

    /// <summary>The army, its formation and its action strip.</summary>
    private HBoxContainer BottomRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);

        var army = new VBoxContainer();
        army.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", UiSpacing.Gap);
        header.AddChild(Heading("Army"));
        _army.Strip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _army.Strip.Alignment = FlowContainer.AlignmentMode.End;
        _army.Strip.AddChild(_formation.Row); // loose or tight in battle (ADR-462), on the right just before the stack's buttons
        _army.Strip.MoveChild(_formation.Row, 0);
        header.AddChild(_army.Strip);
        army.AddChild(header);
        _army.Bar.ShowsHero = false; // the screen's portrait card is the hero's
        _army.Bar.FillWidth = true;
        _army.Bar.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        army.AddChild(_army.Bar);
        var frame = Frame(army);
        frame.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(frame);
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
        _bookButton.Disabled = !hero.HasSpellBook;
        _bookButton.Icon = _bookButton.Disabled && _disabledBookIcon is not null ? _disabledBookIcon : UiIcons.Get(UiIcon.SpellBook, UiIcons.WindowSize);
        _heroes.ShowSelected(hero.Id);
        foreach (var section in _sections)
        {
            section.Show(hero);
        }

        ChainFocus();
    }
}
