using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's artifacts (ADR-407): the <see cref="PaperDoll"/>, under it the relics it can Join or Take apart (a relic's or set's
/// progress is in its pieces' tooltips and information, ADR-501), Take off all, and the <see cref="BackpackGrid"/>. ADR-162's moves stay: drag an artifact onto the
/// doll or into the backpack. A click picks an artifact, and a click on a place that takes it moves it there; while one is picked or dragged, the
/// place it goes to is ringed (the first free place of its slot, else the first, which the core replaces) and the rest dim. A double click
/// (or Enter on a focused one) puts a carried artifact on or takes a worn one off. A click on an empty doll place filters the backpack to its slot. While a question waits
/// (a level-up) nothing is picked: the core would refuse every move. A carried artifact's tooltip says what putting it on would change (<see cref="ArtifactWearPreview"/>),
/// a relic's piece how many of its pieces are worn.
/// <para>
/// On the exchange screen each hero has one, paired (<see cref="Partner"/>): one artifact is picked at a time over both, and the other hero's
/// doll and backpack take it too (<see cref="GiveArtifactCommand"/>: onto its doll where the core puts it, a full slot's artifact going to its
/// backpack, or into its backpack). Each artifact's hover badge (<see cref="Arrow"/>) gives it across, worn where the other hero's slot is free,
/// else carried; with Shift, carried (HXS-4).
/// </para>
/// </summary>
internal sealed class HeroGearSection : HeroSection
{
    private static string WaitingText => Texts.Line("hero.gear.waiting");

    private Pick? _pick
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PickChanged?.Invoke();
            }
        }
    }

    public event Action? PickChanged;

    public ArtifactInHand? Selection => _pick?.Item;

    /// <summary>The artifact the last click picked or dropped, if that click sent no command: the one a double click may then move.</summary>
    private ArtifactInHand? _clicked;
    private Color _selectionColour;

    /// <param name="tile">The side of the doll's and the backpack's tiles.</param>
    /// <param name="scrollingBackpack">Shows the scrolling backpack beside the paper doll.</param>
    /// <param name="exchange">Use a single backpack row and compact action buttons.</param>
    public HeroGearSection(IHeroSectionHost panel, int tile = ArtifactTile.DefaultSize, bool scrollingBackpack = false, bool exchange = false)
        : base(panel)
    {
        Doll = new PaperDoll(tile);
        _compact = tile is ArtifactTile.CompactSize or ArtifactTile.CompactHeroSize;
        _exchange = exchange;
        BookButton.CustomMinimumSize = UiSizes.Square(tile);
        if (tile == ArtifactTile.CompactHeroSize)
        {
            BookButton.ThemeTypeVariation = UiTheme.SlotButton;
        }

        BookButton.AddThemeColorOverride("icon_disabled_color", UiTheme.DimmedMissing);
        var bookSize = tile == ArtifactTile.CompactHeroSize ? ArtifactTile.CompactHeroIconSize : tile - 16;
        _bookIcon = UiIcons.Get(UiIcon.SpellBook, bookSize);
        _disabledBookIcon = IconLibrary.Path("spell_book", IconStyle.Aluminium) is { } silverBook
            ? UiIcons.LoadScaled(silverBook, bookSize) : _bookIcon;
        var columns = _compact ? 4 : 5;
        Backpack = new BackpackGrid(columns: scrollingBackpack ? columns : 10, rows: exchange ? 1 : 2, tile: tile, scrolling: scrollingBackpack);
        foreach (var (_, dollTile) in Doll.Places)
        {
            var on = dollTile;
            on.Pressed += () => ClickDoll(on);
            on.GuiInput += e => TileInput(e, on, worn: true);
            on.WithArtifactDrag(() => Held(on, worn: true), item => DollTakes(item, Doll.PlaceOf(on)), item => Drop(item, toDoll: true))
                .WithInfo(detailed => on.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed, Shown) : null);
        }

        foreach (var cellTile in Backpack.Tiles)
        {
            var cell = cellTile;
            cell.Pressed += () => ClickBackpack(cell);
            cell.GuiInput += e => TileInput(e, cell, worn: false);
            cell.WithArtifactDrag(() => Held(cell, worn: false), BackpackTakes, item => Drop(item, toDoll: false))
                .WithInfo(detailed => cell.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed, Shown) : null);
        }

        // Let go anywhere on the figure or the grid: the figure puts a carried artifact on, the grid takes a worn one off.
        Doll.WithArtifactDrag(() => null, item => Shown is { } hero && DollTarget(hero, item) is not null, item => Drop(item, toDoll: true));
        Backpack.WithArtifactDrag(() => null, BackpackTakes, item => Drop(item, toDoll: false));
        Backpack.ViewChanged += () => ShowMarks(PickedItem);
        Backpack.TilesShown += ShowBackpackBadges;
        TakeOffAll.Pressed += () =>
        {
            if (Shown is { } hero)
            {
                Unpick();
                Run(new UnequipAllCommand(State.CurrentPlayer.Id, hero.Id));
            }
        };
    }

    public PaperDoll Doll { get; }

    public Button BookButton { get; } = new Button { Text = Texts.Key("book.title") }.WithIcon(UiIcon.SpellBook);
    private readonly Texture2D? _bookIcon;
    private readonly Texture2D? _disabledBookIcon;

    public HBoxContainer Equipment(Control machines)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", _compact ? UiSpacing.Gap : UiSpacing.Section);
        column.AddChild(machines);
        if (!_exchange)
        {
            Doll.MiscSlots.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        }

        Doll.MiscSlots.SizeFlagsVertical = Control.SizeFlags.Expand | Control.SizeFlags.ShrinkEnd;
        column.AddChild(Doll.MiscSlots);

        var centre = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        centre.AddThemeConstantOverride("separation", UiSpacing.Gap);
        centre.AddChild(Doll);
        Relics.AddThemeConstantOverride("separation", UiSpacing.Cell);
        centre.AddChild(Relics);
        var actions = new VBoxContainer();
        actions.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _relicName.AddThemeFontSizeOverride("font_size", UiFonts.CompactBodySize);
        _relicName.AddThemeConstantOverride("outline_size", 3);
        _relicName.AddThemeColorOverride("font_outline_color", Colors.Black);
        TakeOffAll.CustomMinimumSize = UiSizes.Width(_exchange ? 86 : 112);
        if (_exchange)
        {
            actions.AddChild(_relicName);
            // Leave room for the boots in the narrower equipment column.
            TakeOffAll.Icon = null;
        }
        else
        {
            _heroRelic = new VBoxContainer().WithCellGap();
            _heroRelic.CustomMinimumSize = TakeOffAll.CustomMinimumSize;
            _heroRelicButton = new VBoxContainer();
            _heroRelic.AddChild(_relicName);
            _heroRelic.AddChild(_heroRelicButton);
            Doll.PlaceRelic(_heroRelic);
        }

        actions.AddChild(TakeOffAll);
        Relics.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        Relics.CustomMinimumSize = TakeOffAll.CustomMinimumSize;
        Doll.PlaceActions(BookButton, actions, exchange: _exchange);
        Relics.Hide();

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", _compact ? UiSpacing.Gap : UiSpacing.Section);
        row.AddChild(column);
        row.AddChild(centre);
        return row;
    }

    public BackpackGrid Backpack { get; }

    /// <summary>Under the figure: each relic and set the hero has pieces of.</summary>
    public VBoxContainer Relics { get; } = new();
    private VBoxContainer? _heroRelic;
    private VBoxContainer? _heroRelicButton;
    private readonly bool _compact;
    private readonly bool _exchange;
    private readonly Label _relicName = new() { HorizontalAlignment = HorizontalAlignment.Center, ClipText = true, Visible = false };

    /// <summary>Takes off everything worn into the backpack (<see cref="UnequipAllCommand"/>).</summary>
    public Button TakeOffAll { get; } = new Button { Text = Texts.Key("hero.gear.take-off-all") }.WithIcon(UiIcon.TakeOffAll, keepText: true);

    /// <summary>The exchange's other hero's gear (ADR-407): picks and drags cross to it, and the hover badges give to it. Null on the hero screen.</summary>
    public HeroGearSection? Partner { get; set; }

    /// <summary>The hover badge's arrow, pointing to the <see cref="Partner"/>'s hero.</summary>
    public string Arrow { get; set; } = "→";

    /// <summary>Whether an artifact is picked.</summary>
    public bool HasPick => _pick is not null;

    protected override Node Anchor => Doll;

    /// <summary>The artifact picked on this side or the partner's.</summary>
    private ArtifactInHand? PickedItem => _pick?.Item ?? Partner?._pick?.Item;

    /// <summary>The exchange's other hero, while both are shown.</summary>
    private Hero? Other => Partner?.Shown;

    public override void Show(Hero hero)
    {
        BookButton.Disabled = !hero.HasSpellBook;
        BookButton.Icon = hero.HasSpellBook ? _bookIcon : _disabledBookIcon;
        var selection = SlotOverlay.SelectionColour(State, hero.Owner);
        if (selection != _selectionColour)
        {
            _selectionColour = selection;
            foreach (var tile in Doll.Tiles.Concat(Backpack.Tiles))
            {
                tile.AddThemeColorOverride(UiTheme.SelectionColor, selection);
            }
        }

        Doll.Show(State, hero, artifact => Details(hero, artifact, carried: false));
        ShowDollBadges(hero);
        Backpack.Show(State, hero, artifact => Details(hero, artifact, carried: true));
        // The pick goes when its artifact is no longer where it was picked.
        var backpack = hero.Artifacts.Backpack;
        if (_pick is { } pick && (pick.Item.Hero != hero.Id
            || (pick.Place is { } place ? Doll.TileAt(place).Artifact?.Id != pick.Item.Id
                : pick.Index is not { } index || index >= backpack.Count || backpack[index] != pick.Item.Id)))
        {
            _pick = null;
            Partner?.ShowMarks(null); // it marked the places of its hero that took the pick
        }

        ShowMarks(PickedItem);
        ShowRelics(hero);
        var worn = hero.Artifacts.AllWorn.Count();
        TakeOffAll.Disabled = worn == 0;
        TakeOffAll.TooltipText = worn == 0 ? Texts.Line("hero.gear.wears-nothing", ("hero", hero.Name)) : "";
    }

    /// <summary>Drops what is picked on this side; whether something was.</summary>
    public bool Unpick()
    {
        if (_pick is null)
        {
            return false;
        }

        _pick = null;
        ShowMarks(null);
        Partner?.ShowMarks(null);
        Panel.ShowStatus("");
        return true;
    }

    /// <summary>
    /// The action list of a doll or backpack tile (the Menu key, the controller's X; ADR-460): put it on or take it off, give it to the
    /// exchange's other hero, and its information. Empty for an empty tile or one that is not this section's.
    /// </summary>
    public IReadOnlyList<MenuAction> Actions(ArtifactTile tile)
    {
        var worn = Doll.Tiles.Contains(tile);
        if ((!worn && !Backpack.Tiles.Contains(tile)) || Shown is not { } hero || Held(tile, worn) is not { } held)
        {
            return [];
        }

        var id = held.Item.Id;
        var refusal = Waiting ? WaitingText
            : worn ? (hero.Artifacts.BackpackFull ? Texts.Line("hero.gear.backpack-full") : null)
            : ArtifactWearPreview.Of(State, hero, id).Refusal?.Text;
        var actions = new List<MenuAction> { new(worn ? Texts.Line("hero.gear.take-off")
            : Texts.Line("hero.gear.put-on"), refusal, () => Drop(held.Item, toDoll: !worn)) };
        if (Other is { } other)
        {
            var (from, to) = (hero.Id, other.Id);
            actions.Add(new MenuAction(Texts.Line("hero.gear.give", ("other", other.Name)), Waiting ? WaitingText : null, () =>
            {
                Unpick();
                Partner?.Unpick();
                var preview = ArtifactWearPreview.Of(State, State.GetHero(to), id, fromOtherHero: true);
                Run(new GiveArtifactCommand(State.CurrentPlayer.Id, from, id, to, worn, Wear: preview.CanWear && preview.TakesOff is null));
            }));
        }

        return actions;
    }

    /// <summary>A screen opens on another hero: nothing picked, the backpack unfiltered (its sort stays, HXS-9).</summary>
    public void Reset()
    {
        _pick = null;
        Backpack.Filter = null;
        ShowMarks(null);
    }

    /// <summary>A drag began (the artifact dragged) or ended (null): the places that take it are marked, then the pick's again.</summary>
    public void DragChanged(ArtifactInHand? dragged)
    {
        // Show reapplies the current marks when this screen opens.
        if (Doll.IsVisibleInTree())
        {
            ShowMarks(dragged ?? PickedItem);
        }
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => OnArtifacts(refresh, events);

    /// <summary>A question waits (a level-up): the core refuses every move until it is answered. The exchange's own question lets them through.</summary>
    private bool Waiting => State.PendingDecision is not null and not HeroExchangeDecision;

    /// <summary>Whether <paramref name="item"/> is the exchange's other hero's.</summary>
    private bool FromOther(ArtifactInHand item) => Other is { } other && item.Hero == other.Id;

    private (ArtifactInHand Item, string Name)? Held(ArtifactTile tile, bool worn) =>
        tile.Artifact is { } artifact && Shown is { } hero ? (new ArtifactInHand(hero.Id, artifact.Id, worn), artifact.Name) : null;

    /// <summary>
    /// The doll place an artifact goes to on <paramref name="hero"/>: its own carried one put on, or the other hero's given to be worn. It is the
    /// slot's first free place, else the first (the core takes off the slot's first worn artifact); none when it cannot be worn or a question waits.
    /// </summary>
    private DollPlace? DollTarget(Hero hero, ArtifactInHand item)
    {
        var mine = item.Hero == hero.Id;
        if (Waiting || (mine ? item.Worn || !ArtifactWearPreview.Of(State, hero, item.Id).CanWear
                : !FromOther(item) || !ArtifactWearPreview.Of(State, hero, item.Id, fromOtherHero: true).CanWear))
        {
            return null;
        }

        var slot = State.Artifacts.Get(item.Id).Slot;
        var places = Doll.Places.Where(p => p.Place.Slot == slot).ToList();
        foreach (var (place, tile) in places)
        {
            if (tile.Artifact is null && tile.HeldBy is null)
            {
                return place;
            }
        }

        return places.Count > 0 ? places[0].Place : null;
    }

    /// <summary>An artifact onto the place it goes to.</summary>
    internal bool DollTakes(ArtifactInHand item, DollPlace place) => Shown is { } hero && DollTarget(hero, item) == place;

    /// <summary>A worn artifact of the shown hero, or any of the exchange's other hero, into the backpack when it has room.</summary>
    private bool BackpackTakes(ArtifactInHand item) =>
        Shown is { } hero && !hero.Artifacts.BackpackFull && !Waiting && (item.Hero == hero.Id ? item.Worn : FromOther(item));

    private void Drop(ArtifactInHand item, bool toDoll)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        var player = State.CurrentPlayer.Id;
        if (item.Hero != hero.Id)
        {
            if (FromOther(item))
            {
                Unpick();
                Partner?.Unpick();
                _clicked = null;
                Run(new GiveArtifactCommand(player, item.Hero, item.Id, hero.Id, item.Worn, Wear: toDoll));
            }

            return;
        }

        if (item.Worn == toDoll)
        {
            return;
        }

        Unpick();
        _clicked = null;
        Run(toDoll ? new EquipArtifactCommand(player, hero.Id, item.Id) : new UnequipArtifactCommand(player, hero.Id, item.Id));
    }

    /// <summary>
    /// Enter (A on the controller) on a focused artifact puts it on, or takes it off, at once (ADR-407's keys); a click still picks. A double
    /// click does the same: to the artifact the first click picked or dropped, still on this tile. When the first click moved something, the
    /// second is a plain click.
    /// </summary>
    private void TileInput(InputEvent @event, ArtifactTile tile, bool worn)
    {
        if (@event is not InputEventMouseButton && @event.IsActionPressed("ui_accept") && Held(tile, worn) is { } focused)
        {
            tile.AcceptEvent(); // the button does not pick it too
            if (Waiting)
            {
                Panel.ShowStatus(WaitingText);
                return;
            }

            Drop(focused.Item, toDoll: !worn);
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left } && Held(tile, worn) is { } held
            && held.Item == _clicked)
        {
            tile.AcceptEvent(); // the button does not take the second press as a click
            Drop(held.Item, toDoll: !worn);
        }
    }

    /// <summary>
    /// A click on a doll place: a picked artifact goes on where the place takes it (the own carried one, or the other hero's); else the place's
    /// artifact is picked (again: dropped); an empty place filters the backpack to its slot (again: all).
    /// </summary>
    private void ClickDoll(ArtifactTile tile)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        var place = Doll.PlaceOf(tile);
        if (PickedItem is { } picked && DollTakes(picked, place))
        {
            Drop(picked, toDoll: true);
            return;
        }

        if (tile.Artifact is { } artifact)
        {
            Toggle(new Pick(new ArtifactInHand(hero.Id, artifact.Id, Worn: true), place, null), artifact);
            return;
        }

        Unpick();
        Partner?.Unpick();
        _clicked = null;
        Backpack.Filter = Backpack.Filter == place.Slot ? null : place.Slot;
        Panel.ShowStatus(Backpack.Filter is { } slot ? Texts.Line("hero.gear.filtered", ("slot", slot)) : Texts.Line("hero.gear.unfiltered"));
    }

    /// <summary>
    /// A click on a backpack cell: a picked worn artifact is taken off, the other hero's picked one carried; else the cell's artifact is picked
    /// (again: dropped).
    /// </summary>
    private void ClickBackpack(ArtifactTile tile)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        if (PickedItem is { } picked && (picked.Hero != hero.Id || picked.Worn))
        {
            Drop(picked, toDoll: false);
            return;
        }

        var place = Backpack.PlaceOf(tile);
        if (tile.Artifact is { } artifact && place.Index is { } index)
        {
            Toggle(new Pick(new ArtifactInHand(hero.Id, artifact.Id, Worn: false), null, index), artifact);
            return;
        }

        Unpick();
        _clicked = null;
    }

    private void Toggle(Pick pick, ArtifactDefinition artifact)
    {
        _clicked = pick.Item;
        Partner?.Unpick(); // one pick over both heroes
        if (Waiting)
        {
            Unpick();
            Panel.ShowStatus(WaitingText);
            return;
        }

        if (_pick == pick)
        {
            Unpick();
            return;
        }

        _pick = pick;
        ShowMarks(pick.Item);
        Partner?.ShowMarks(pick.Item);
        Panel.ShowStatus(pick.Item.Worn
            ? Texts.Line(Other is null ? Texts.Key("hero.gear.picked-worn")
                : Texts.Key("hero.gear.picked-worn-give"), ("artifact", artifact.Name), ("other", Other?.Name))
            : Texts.Line(Other is null ? Texts.Key("hero.gear.picked") : Texts.Key("hero.gear.picked-give"), ("artifact", artifact.Name), ("other", Other?.Name)));
    }

    /// <summary>
    /// Highlight the picked artifact and mark the places that take <paramref name="item"/>. One rim covers the entire receiving
    /// backpack since every cell takes the same drop. In an exchange the sender can still unequip without a second outline.
    /// </summary>
    private void ShowMarks(ArtifactInHand? item)
    {
        if (item is null || Shown is not { } hero || (item.Hero != hero.Id && !FromOther(item)))
        {
            Doll.Mark(null);
            Backpack.Mark(null);
            return;
        }

        var pick = _pick?.Item == item ? _pick : null;
        if (item.Hero != hero.Id)
        {
            var place = DollTarget(hero, item);
            Doll.Mark(p => p == place ? DropMark.Takes : DropMark.Dimmed);
            MarkBackpack(item, receiving: true);
        }
        else if (item.Worn)
        {
            Doll.Mark(place => pick?.Place == place ? DropMark.Picked : DropMark.Dimmed);
            MarkBackpack(item, receiving: Partner is null);
        }
        else
        {
            var target = DollTarget(hero, item);
            Doll.Mark(place => place == target ? DropMark.Takes : DropMark.Dimmed);
            Backpack.Mark(place => pick is not null && place.Index == pick.Index ? DropMark.Picked : DropMark.Dimmed);
        }
    }

    private void MarkBackpack(ArtifactInHand item, bool receiving)
    {
        if (BackpackTakes(item))
        {
            Backpack.Mark(null, receiving ? _selectionColour : null);
        }
        else
        {
            Backpack.Mark(_ => DropMark.Dimmed);
        }
    }

    /// <summary>The worn artifacts' hover badges, on the exchange screen.</summary>
    private void ShowDollBadges(Hero hero)
    {
        foreach (var (_, tile) in Doll.Places)
        {
            Badge(hero, tile, worn: true);
        }
    }

    /// <summary>The shown backpack page's hover badges, on the exchange screen (again after each page, sort and filter).</summary>
    private void ShowBackpackBadges()
    {
        if (Shown is not { } hero)
        {
            return;
        }

        foreach (var tile in Backpack.Tiles)
        {
            Badge(hero, tile, worn: false);
        }
    }

    /// <summary>
    /// The badge giving <paramref name="tile"/>'s artifact to the other hero (HXS-4): worn where its slot is free, else carried; with Shift,
    /// carried.
    /// </summary>
    private void Badge(Hero hero, ArtifactTile tile, bool worn)
    {
        if (Other is not { } other || tile.Artifact is not { } artifact)
        {
            return;
        }

        var (from, to, id) = (hero.Id, other.Id, artifact.Id);
        tile.SetBadge(Arrow, Texts.Line("hero.gear.give-tip", ("other", other.Name)), shift =>
        {
            Unpick();
            Partner?.Unpick();
            _clicked = null;
            var preview = ArtifactWearPreview.Of(State, State.GetHero(to), id, fromOtherHero: true);
            Run(new GiveArtifactCommand(State.CurrentPlayer.Id, from, id, to, worn, Wear: !shift && preview.CanWear && preview.TakesOff is null));
        });
    }

    /// <summary>
    /// A tile's lines: what it gives (after its slot in the backpack, where no place shows it), its relic or set with how many pieces are worn;
    /// for a carried artifact what putting it on would change ("Put on: +2 Attack, −1 Knowledge; takes off Helm of …") if that is more than its
    /// own bonus, or why it cannot be worn. Each piece and what the whole gives are in the information window (ADR-501, ADR-757).
    /// </summary>
    private string Details(Hero hero, ArtifactDefinition artifact, bool carried)
    {
        var artifacts = State.Artifacts;
        var bonus = ArtifactBonuses.Of(artifacts.EffectsOf(artifact)).Describe(State.Spells);
        var lines = new List<string> { carried ? Texts.Labelled(artifact.Slot.Name(), bonus) : bonus };
        if (artifact.IsAssembled)
        {
            lines.Add(Texts.Line("hero.gear.pieces", ("pieces", string.Join(", ", artifact.Pieces.Select(p => Texts.Shown(artifacts.Get(p).Name))))));
        }

        lines.AddRange(InfoSheets.ArtifactProgress(State, artifact, hero));

        if (carried && ArtifactWearPreview.Of(State, hero, artifact.Id) is { IsMoreThanItsBonus: true } preview)
        {
            lines.Add(Texts.Line("hero.gear.put-on-result", ("effect", preview.Describe(artifacts))));
        }

        return string.Join('\n', lines);
    }

    /// <summary>
    /// The relics the hero can do something with: Take apart for one it has whole, Join for one whose pieces it wears. A relic's or a set's
    /// progress is in its pieces' tooltips and information (ADR-501), not here.
    /// </summary>
    private void ShowRelics(Hero hero)
    {
        Relics.ClearChildren(detach: true);
        _heroRelicButton?.ClearChildren(detach: true);
        _relicName.Hide();
        var state = State;
        var artifacts = state.Artifacts;
        var player = state.CurrentPlayer.Id;
        var has = hero.Artifacts.AllWorn.Select(w => w.Id).Concat(hero.Artifacts.Backpack).ToHashSet();
        var ready = ArtifactService.Assemblable(artifacts, hero).Select(r => r.Id).ToHashSet();
        foreach (var relic in artifacts.Relics)
        {
            var id = relic.Id;
            var bonus = ArtifactBonuses.Of(artifacts.EffectsOf(relic)).Describe(state.Spells);
            if (has.Contains(id))
            {
                var apart = new Button { Text = Texts.Key("hero.gear.take-apart") }.WithIcon(UiIcon.TakeApart, keepText: true);
                apart.Pressed += () =>
                {
                    Unpick(); // the backpack's places move
                    Run(new TakeRelicApartCommand(player, hero.Id, id));
                };
                AddRelic(relic, bonus, apart);
            }
            else if (ready.Contains(id))
            {
                var join = new Button { Text = Texts.Key("hero.gear.join") }.WithIcon(UiIcon.Join, keepText: true);
                join.Pressed += () =>
                {
                    Unpick(); // the pieces leave their places
                    Run(new AssembleRelicCommand(player, hero.Id, id));
                };
                AddRelic(relic, bonus, join);
            }
        }

        Relics.Visible = Relics.GetChildCount() > 0;
        if (_heroRelic is not null)
        {
            _heroRelic.Visible = _relicName.Visible;
        }
    }

    private void AddRelic(ArtifactDefinition relic, string bonus, Button button)
    {
        var label = _relicName;
        if (label.Visible)
        {
            label = new Label { ClipText = true, HorizontalAlignment = HorizontalAlignment.Center };
            Relics.AddChild(label);
        }

        label.Text = relic.Name;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.TooltipText = bonus;
        label.MouseFilter = Control.MouseFilterEnum.Pass;
        label.AddThemeColorOverride("font_color", ArtifactLook.Colour(relic));
        label.Show();
        if (_exchange)
        {
            button.Icon = null;
        }

        // Extra relics still get their own rows instead of covering equipment slots.
        if (_heroRelicButton is not null && label == _relicName)
        {
            _heroRelicButton.AddChild(button);
        }
        else
        {
            Relics.AddChild(button);
        }
    }

    /// <summary>The picked artifact and its place: a doll place, or a backpack index.</summary>
    private sealed record Pick(ArtifactInHand Item, DollPlace? Place, int? Index);
}
