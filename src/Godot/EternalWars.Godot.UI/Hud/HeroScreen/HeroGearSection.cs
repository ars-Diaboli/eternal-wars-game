using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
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
/// puts a carried artifact on or takes a worn one off. A click on an empty doll place filters the backpack to its slot. While a question waits
/// (a level-up) nothing is picked: the core would refuse every move. A carried artifact's tooltip says what putting it on would change (<see cref="ArtifactWearPreview"/>),
/// a relic's piece how many of its pieces are worn.
/// </summary>
internal sealed class HeroGearSection : HeroSection
{
    private Pick? _pick;

    /// <summary>The artifact the last click picked or dropped, if that click sent no command: the one a double click may then move.</summary>
    private ArtifactInHand? _clicked;

    public HeroGearSection(IHeroSectionHost panel)
        : base(panel)
    {
        foreach (var (_, tile) in Doll.Places)
        {
            var on = tile;
            on.Pressed += () => ClickDoll(on);
            on.GuiInput += e => DoubleClick(e, on, worn: true);
            on.WithArtifactDrag(() => Held(on, worn: true), item => DollTakes(item, Doll.PlaceOf(on)), item => Drop(item, toDoll: true))
                .WithInfo(detailed => on.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed) : null);
        }

        foreach (var tile in Backpack.Tiles)
        {
            var cell = tile;
            cell.Pressed += () => ClickBackpack(cell);
            cell.GuiInput += e => DoubleClick(e, cell, worn: false);
            cell.WithArtifactDrag(() => Held(cell, worn: false), BackpackTakes, item => Drop(item, toDoll: false))
                .WithInfo(detailed => cell.Artifact is { } artifact ? InfoSheets.Artifact(State, artifact.Id, detailed) : null);
        }

        // Let go anywhere on the figure or the grid: the figure puts a carried artifact on, the grid takes a worn one off.
        Doll.WithArtifactDrag(() => null, item => Shown is { } hero && TargetOf(hero, item) is not null, item => Drop(item, toDoll: true));
        Backpack.WithArtifactDrag(() => null, BackpackTakes, item => Drop(item, toDoll: false));
        Backpack.ViewChanged += () => ShowMarks(_pick?.Item);
        TakeOffAll.Pressed += () =>
        {
            if (Shown is { } hero)
            {
                Unpick();
                Run(new UnequipAllCommand(State.CurrentPlayer.Id, hero.Id));
            }
        };
    }

    public PaperDoll Doll { get; } = new();

    public BackpackGrid Backpack { get; } = new();

    /// <summary>Under the figure: each relic and set the hero has pieces of.</summary>
    public VBoxContainer Relics { get; } = new();

    /// <summary>Takes off everything worn into the backpack (<see cref="UnequipAllCommand"/>).</summary>
    public Button TakeOffAll { get; } = new() { Text = "Take off all" };

    /// <summary>Whether an artifact is picked.</summary>
    public bool HasPick => _pick is not null;

    protected override Node Anchor => Doll;

    public override void Show(Hero hero)
    {
        Doll.Show(State, hero, artifact => Details(hero, artifact, carried: false));
        Backpack.Show(State, hero, artifact => Details(hero, artifact, carried: true));
        // The pick goes when its artifact is no longer where it was picked.
        var backpack = hero.Artifacts.Backpack;
        if (_pick is { } pick && (pick.Item.Hero != hero.Id
            || (pick.Place is { } place ? Doll.TileAt(place).Artifact?.Id != pick.Item.Id
                : pick.Index is not { } index || index >= backpack.Count || backpack[index] != pick.Item.Id)))
        {
            _pick = null;
        }

        ShowMarks(_pick?.Item);
        ShowRelics(hero);
        var worn = hero.Artifacts.AllWorn.Count();
        TakeOffAll.Disabled = worn == 0;
        TakeOffAll.TooltipText = worn == 0 ? $"{hero.Name} wears nothing." : $"Take off all {worn} worn artifacts into the backpack";
    }

    /// <summary>Drops what is picked; whether something was.</summary>
    public bool Unpick()
    {
        if (_pick is null)
        {
            return false;
        }

        _pick = null;
        ShowMarks(null);
        return true;
    }

    /// <summary>A screen opens on another hero: nothing picked, the backpack unfiltered (its sort stays, HXS-9).</summary>
    public void Reset()
    {
        _pick = null;
        Backpack.Filter = null;
        ShowMarks(null);
    }

    /// <summary>A drag began (the artifact dragged) or ended (null): the places that take it are marked, then the pick's again.</summary>
    public void DragChanged(ArtifactInHand? dragged) => ShowMarks(dragged ?? _pick?.Item);

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => OnArtifacts(refresh, events);

    /// <summary>A question waits (a level-up): the core refuses every move until it is answered.</summary>
    private bool Waiting => State.PendingDecision is not null;

    private (ArtifactInHand Item, string Name)? Held(ArtifactTile tile, bool worn) =>
        tile.Artifact is { } artifact && Shown is { } hero ? (new ArtifactInHand(hero.Id, artifact.Id, worn), artifact.Name) : null;

    /// <summary>
    /// The doll place a carried artifact of <paramref name="hero"/> goes to when put on: its slot's first free place, else the first (the
    /// core takes off the slot's first worn artifact); none when it cannot be worn or a question waits.
    /// </summary>
    private DollPlace? TargetOf(Hero hero, ArtifactInHand item)
    {
        if (item.Worn || item.Hero != hero.Id || Waiting || !ArtifactWearPreview.Of(State, hero, item.Id).CanWear)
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

    /// <summary>A carried artifact onto the place it goes to.</summary>
    private bool DollTakes(ArtifactInHand item, DollPlace place) => Shown is { } hero && TargetOf(hero, item) == place;

    /// <summary>A worn artifact of the shown hero into the backpack, when it has room.</summary>
    private bool BackpackTakes(ArtifactInHand item) =>
        item.Worn && Shown is { } hero && item.Hero == hero.Id && !hero.Artifacts.BackpackFull && !Waiting;

    private void Drop(ArtifactInHand item, bool toDoll)
    {
        if (Shown is not { } hero || item.Hero != hero.Id || item.Worn != !toDoll)
        {
            return;
        }

        Unpick();
        _clicked = null;
        var player = State.CurrentPlayer.Id;
        Run(toDoll ? new EquipArtifactCommand(player, hero.Id, item.Id) : new UnequipArtifactCommand(player, hero.Id, item.Id));
    }

    /// <summary>
    /// A double click puts a carried artifact on, or takes a worn one off: the artifact the first click picked or dropped, still on this tile.
    /// When the first click moved something, the second is a plain click.
    /// </summary>
    private void DoubleClick(InputEvent @event, ArtifactTile tile, bool worn)
    {
        if (@event is InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left } && Held(tile, worn) is { } held
            && held.Item == _clicked)
        {
            tile.AcceptEvent(); // the button does not take the second press as a click
            Drop(held.Item, toDoll: !worn);
        }
    }

    /// <summary>
    /// A click on a doll place: a picked carried artifact goes on where the place takes it; else the place's artifact is picked (again: dropped);
    /// an empty place filters the backpack to its slot (again: all).
    /// </summary>
    private void ClickDoll(ArtifactTile tile)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        var place = Doll.PlaceOf(tile);
        if (_pick is { Item.Worn: false } carried && DollTakes(carried.Item, place))
        {
            Drop(carried.Item, toDoll: true);
            return;
        }

        if (tile.Artifact is { } artifact)
        {
            Toggle(new Pick(new ArtifactInHand(hero.Id, artifact.Id, Worn: true), place, null), artifact);
            return;
        }

        Unpick();
        _clicked = null;
        Backpack.Filter = Backpack.Filter == place.Slot ? null : place.Slot;
        Panel.ShowStatus(Backpack.Filter is { } slot ? $"The backpack shows the {slot} artifacts: click the slot again for all." : "The backpack shows every artifact.");
    }

    /// <summary>A click on a backpack cell: a picked worn artifact is taken off; else the cell's artifact is picked (again: dropped).</summary>
    private void ClickBackpack(ArtifactTile tile)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        if (_pick is { Item.Worn: true } worn)
        {
            Drop(worn.Item, toDoll: false);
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
        if (Waiting)
        {
            Unpick();
            Panel.ShowStatus("A question waits: answer it first (a level-up: Open on the card).");
            return;
        }

        if (_pick == pick)
        {
            Unpick();
            return;
        }

        _pick = pick;
        ShowMarks(pick.Item);
        Panel.ShowStatus(pick.Item.Worn
            ? $"{artifact.Name} picked: click the backpack to take it off, or double click it."
            : $"{artifact.Name} picked: click a ringed slot to put it on, or double click it.");
    }

    /// <summary>The places that take <paramref name="item"/> ringed, the rest dimmed, the picked artifact's own place ringed white; null: none.</summary>
    private void ShowMarks(ArtifactInHand? item)
    {
        if (item is null || Shown is not { } hero || item.Hero != hero.Id)
        {
            Doll.Mark(null);
            Backpack.Mark(null);
            return;
        }

        var pick = _pick?.Item == item ? _pick : null;
        if (item.Worn)
        {
            var takes = BackpackTakes(item);
            Doll.Mark(place => pick?.Place == place ? DropMark.Picked : DropMark.Dimmed);
            Backpack.Mark(_ => takes ? DropMark.Takes : DropMark.Dimmed);
        }
        else
        {
            var target = TargetOf(hero, item);
            Doll.Mark(place => place == target ? DropMark.Takes : DropMark.Dimmed);
            Backpack.Mark(place => pick is not null && place.Index == pick.Index ? DropMark.Picked : DropMark.Dimmed);
        }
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
                var apart = new Button { Text = "Take apart", TooltipText = $"Take {relic.Name} apart into its pieces" };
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
                var join = ready.Contains(id) ? new Button { Text = "Join", TooltipText = $"Assemble {relic.Name} from its worn pieces" } : null;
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
