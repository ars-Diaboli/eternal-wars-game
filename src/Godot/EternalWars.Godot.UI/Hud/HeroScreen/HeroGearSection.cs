using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's artifacts (ADR-407): the <see cref="PaperDoll"/>, the relics and sets the hero has pieces of under it (their progress, the
/// bonus in the tooltip, Join and Take apart), Take off all, and the <see cref="BackpackGrid"/>. ADR-162's moves stay: drag an artifact onto the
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
    private const string WaitingText = "A question waits: answer it first (a level-up: Open on the card).";

    private Pick? _pick;

    /// <summary>The artifact the last click picked or dropped, if that click sent no command: the one a double click may then move.</summary>
    private ArtifactInHand? _clicked;

    /// <param name="tile">The side of the doll's and the backpack's tiles: the exchange screen's are smaller.</param>
    /// <param name="scrollingBackpack">Shows the scrolling backpack beside the paper doll.</param>
    public HeroGearSection(IHeroSectionHost panel, int tile = ArtifactTile.DefaultSize, bool scrollingBackpack = false)
        : base(panel)
    {
        Doll = new PaperDoll(tile);
        Backpack = new BackpackGrid(columns: scrollingBackpack ? 5 : 10, tile: tile, scrolling: scrollingBackpack);
        foreach (var (_, dollTile) in Doll.Places)
        {
            var on = dollTile;
            on.Pressed += () => ClickDoll(on);
            on.GuiInput += e => TileInput(e, on, worn: true);
            on.WithArtifactDrag(() => Held(on, worn: true), item => DollTakes(item, Doll.PlaceOf(on)), item => Drop(item, toDoll: true))
                .WithInfo(detailed => on.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed) : null);
        }

        foreach (var cellTile in Backpack.Tiles)
        {
            var cell = cellTile;
            cell.Pressed += () => ClickBackpack(cell);
            cell.GuiInput += e => TileInput(e, cell, worn: false);
            cell.WithArtifactDrag(() => Held(cell, worn: false), BackpackTakes, item => Drop(item, toDoll: false))
                .WithInfo(detailed => cell.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed) : null);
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

    public BackpackGrid Backpack { get; }

    /// <summary>Under the figure: each relic and set the hero has pieces of.</summary>
    public VBoxContainer Relics { get; } = new();

    /// <summary>Takes off everything worn into the backpack (<see cref="UnequipAllCommand"/>).</summary>
    public Button TakeOffAll { get; } = new Button { Text = "Take off all" }.WithIcon(UiIcon.TakeOffAll, keepText: true);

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
        TakeOffAll.TooltipText = worn == 0 ? $"{hero.Name} wears nothing." : $"Take off all {worn} worn artifacts into the backpack";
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
            : worn ? (hero.Artifacts.BackpackFull ? "The backpack is full." : null)
            : ArtifactWearPreview.Of(State, hero, id).Refusal;
        var actions = new List<MenuAction> { new(worn ? "Take off" : "Put on", refusal, () => Drop(held.Item, toDoll: !worn)) };
        if (Other is { } other)
        {
            var (from, to) = (hero.Id, other.Id);
            actions.Add(new MenuAction($"Give to {other.Name}", Waiting ? WaitingText : null, () =>
            {
                Unpick();
                Partner?.Unpick();
                var preview = ArtifactWearPreview.Of(State, State.GetHero(to), id, fromOtherHero: true);
                Run(new GiveArtifactCommand(State.CurrentPlayer.Id, from, id, to, worn, Wear: preview.CanWear && preview.TakesOff is null));
            }));
        }

        actions.Add(new MenuAction("Information", null, () =>
        {
            if (InfoWindow.Current is { } window)
            {
                var rect = tile.GetGlobalRect();
                window.Open(InfoSheets.Artifact(State, id, window.Detailed), new Vector2(rect.End.X, rect.GetCenter().Y));
            }
        }));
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
    public void DragChanged(ArtifactInHand? dragged) => ShowMarks(dragged ?? PickedItem);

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
    private bool DollTakes(ArtifactInHand item, DollPlace place) => Shown is { } hero && DollTarget(hero, item) == place;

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
        Panel.ShowStatus(Backpack.Filter is { } slot ? $"The backpack shows the {slot} artifacts: click the slot again for all." : "The backpack shows every artifact.");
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
        var across = Other is { } other ? $", or a place of {other.Name}'s to give it" : "";
        Panel.ShowStatus(pick.Item.Worn
            ? $"{artifact.Name} picked: click the backpack to take it off, or double click it{across}."
            : $"{artifact.Name} picked: click a ringed slot to put it on, or double click it{across}.");
    }

    /// <summary>
    /// The places that take <paramref name="item"/> ringed, the rest dimmed, the picked artifact's own place ringed white; null: none. The other
    /// hero's artifact rings the place it would be worn in and the backpack.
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
            var carries = BackpackTakes(item);
            Doll.Mark(p => p == place ? DropMark.Takes : DropMark.Dimmed);
            Backpack.Mark(_ => carries ? DropMark.Takes : DropMark.Dimmed);
        }
        else if (item.Worn)
        {
            var takes = BackpackTakes(item);
            Doll.Mark(place => pick?.Place == place ? DropMark.Picked : DropMark.Dimmed);
            Backpack.Mark(_ => takes ? DropMark.Takes : DropMark.Dimmed);
        }
        else
        {
            var target = DollTarget(hero, item);
            Doll.Mark(place => place == target ? DropMark.Takes : DropMark.Dimmed);
            Backpack.Mark(place => pick is not null && place.Index == pick.Index ? DropMark.Picked : DropMark.Dimmed);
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
        tile.SetBadge(Arrow, $"Give it to {other.Name}: worn where the slot is free, else carried (Shift: into the backpack)", shift =>
        {
            Unpick();
            Partner?.Unpick();
            _clicked = null;
            var preview = ArtifactWearPreview.Of(State, State.GetHero(to), id, fromOtherHero: true);
            Run(new GiveArtifactCommand(State.CurrentPlayer.Id, from, id, to, worn, Wear: !shift && preview.CanWear && preview.TakesOff is null));
        });
    }

    /// <summary>
    /// A tile's lines after its name and rarity: the slot, what it gives, its relic's or set's progress; for a carried artifact what putting it on
    /// would change ("Put on: +2 Attack, −1 Knowledge; takes off Helm of …") or why it cannot be worn.
    /// </summary>
    private string Details(Hero hero, ArtifactDefinition artifact, bool carried)
    {
        var artifacts = State.Artifacts;
        var lines = new List<string> { $"{artifact.Slot}: {ArtifactBonuses.Of(artifacts.EffectsOf(artifact)).Describe(State.Spells)}" };
        if (artifact.IsAssembled)
        {
            lines.Add($"Pieces: {string.Join(", ", artifact.Pieces.Select(p => artifacts.Get(p).Name))}");
        }

        if (artifacts.RelicOf(artifact.Id) is { } relic)
        {
            var pieces = artifacts.Get(relic).Pieces;
            lines.Add($"A piece of {artifacts.Get(relic).Name}: {pieces.Count(hero.Artifacts.IsWorn)}/{pieces.Count} worn");
        }

        if (artifact.Set is { } set)
        {
            var pieces = artifacts.PiecesOf(set).ToList();
            lines.Add($"Set {artifacts.GetSet(set).Name}: {pieces.Count(p => hero.Artifacts.IsWorn(p.Id))}/{pieces.Count} worn");
        }

        if (carried)
        {
            lines.Add($"Put on: {ArtifactWearPreview.Of(State, hero, artifact.Id).Describe(artifacts)}");
        }

        return string.Join('\n', lines);
    }

    /// <summary>Each relic the hero has pieces of (or has whole) and each set: its progress, Join or Take apart.</summary>
    private void ShowRelics(Hero hero)
    {
        Relics.ClearChildren();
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
                var apart = new Button { Text = "Take apart", TooltipText = $"Take {relic.Name} apart into its pieces" }.WithIcon(UiIcon.TakeApart, keepText: true);
                apart.Pressed += () =>
                {
                    Unpick(); // the backpack's places move
                    Run(new TakeRelicApartCommand(player, hero.Id, id));
                };
                Relics.AddChild(Line(relic.Name, ArtifactLook.Colour(relic), $"{relic.Name}: {bonus}", apart));
            }
            else if (relic.Pieces.Any(has.Contains))
            {
                var pieces = relic.Pieces.Select(p => $"{artifacts.Get(p).Name}: {(hero.Artifacts.IsWorn(p) ? "worn" : has.Contains(p) ? "carried" : "missing")}");
                var join = ready.Contains(id) ? new Button { Text = "Join", TooltipText = $"Assemble {relic.Name} from its worn pieces" }.WithIcon(UiIcon.Join, keepText: true) : null;
                if (join is not null)
                {
                    join.Pressed += () =>
                    {
                        Unpick(); // the pieces leave their places
                        Run(new AssembleRelicCommand(player, hero.Id, id));
                    };
                }

                Relics.AddChild(Line($"{relic.Name} {relic.Pieces.Count(hero.Artifacts.IsWorn)}/{relic.Pieces.Count}", ArtifactLook.Colour(relic),
                    $"{relic.Name}: {bonus}\n{string.Join('\n', pieces)}", join));
            }
        }

        foreach (var set in artifacts.Sets)
        {
            var pieces = artifacts.PiecesOf(set.Id).ToList();
            if (!pieces.Any(p => has.Contains(p.Id)))
            {
                continue;
            }

            var worn = pieces.Count(p => hero.Artifacts.IsWorn(p.Id));
            var lines = pieces.Select(p => $"{p.Name}: {(hero.Artifacts.IsWorn(p.Id) ? "worn" : has.Contains(p.Id) ? "carried" : "missing")}");
            Relics.AddChild(Line($"{set.Name} {worn}/{pieces.Count}", UiTheme.RaritySetPiece,
                $"{set.Name}, when every piece is worn: {ArtifactBonuses.Of(set.Bonus).Describe(state.Spells)}\n{string.Join('\n', lines)}", null));
        }
    }

    private static HBoxContainer Line(string text, Color colour, string tooltip, Button? button)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var label = new Label
        {
            Text = text, TooltipText = tooltip, MouseFilter = Control.MouseFilterEnum.Pass, ClipText = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeColorOverride("font_color", colour);
        row.AddChild(label);
        if (button is not null)
        {
            row.AddChild(button);
        }

        return row;
    }

    /// <summary>The picked artifact and its place: a doll place, or a backpack index.</summary>
    private sealed record Pick(ArtifactInHand Item, DollPlace? Place, int? Index);
}
