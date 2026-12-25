using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.UI.Editor.Inspector;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

/// <summary>
/// Places what is chosen in the object browser (EDIT-1, ADR-253), its top-left tile where clicked. Before the click a ghost shows the
/// cells it would take, red where it does not fit. A hero is placed for the player the tool's options name and opens in the inspector; a
/// thing with an owner (a town, a mine, a dwelling, …) for the player they name, or neutral (ADR-279).
/// </summary>
public sealed class ObjectTool(EditorToolContext context) : EditorTool(context)
{
    private PlayerId _owner = context.Editor.Scenario.Players[0].Id;
    private MapPosition? _hovered;

    /// <summary>Who a thing with an owner is placed for; null: neutral.</summary>
    private PlayerId? _thingOwner;

    /// <summary>Whether a click places a random variant of the chosen entry (ADR-286).</summary>
    private bool _randomVariant;

    /// <summary>Whether the entrance is moved onto or beside a road near the pointer (ADR-286).</summary>
    private bool _snapToRoad;

    public override string Id => "object";

    public override string Name => Texts.Line("editor.tool.object");

    public override string ClickHint => Entry is { } entry
        ? Texts.Line(_snapToRoad ? Texts.Key("editor.click.object-hint-road")
            : Texts.Key("editor.click.object-hint"), ("object", RandomVariant ? Texts.Line("editor.click.random-variant-of", ("object", entry.Name)) : entry.Name))
        : Texts.Line("editor.click.object-pick-hint");

    public override UiIcon? Icon => UiIcon.ToolObject;

    public override Key? Shortcut => Key.O;

    private BrowserEntry? Entry => Context.Choice.Entry;

    /// <summary>What a click picks among: the chosen entry's variants with the random variant on, else the entry alone.</summary>
    private IReadOnlyList<BrowserEntry> Variants(BrowserEntry entry) =>
        _randomVariant && Context.Browser is { } browser ? browser.VariantsOf(entry) : [entry];

    /// <summary>Whether a click picks among several entries.</summary>
    private bool RandomVariant => Entry is { } entry && Variants(entry).Count > 1;

    /// <summary>The player a hero is placed for: the picked one, or the first when that player has left the map.</summary>
    private PlayerId Owner => Editor.Scenario.HasPlayer(_owner) ? _owner : Editor.Scenario.Players[0].Id;

    /// <summary>The owner a click places the chosen entry for: a hero's player, a thing's owner (null: neutral, also once that player has left).</summary>
    private PlayerId? OwnerOf(BrowserEntry entry) =>
        entry.Placement == BrowserPlacement.Hero ? Owner
        : EntryEditor.HasOwner(entry) && _thingOwner is { } player && Editor.Scenario.HasPlayer(player) ? player
        : null;

    public override void BuildOptions(ToolOptions options)
    {
        if (Entry is not { } entry)
        {
            return; // the status bar's hint (ClickHint) says to pick in the browser
        }

        if (entry.Placement == BrowserPlacement.Hero)
        {
            options.Choice(Texts.Line("common.owner"), Editor.Scenario.Players.Select(p => (p.Name, p.Id)), Owner, p =>
            {
                _owner = p;
                ShowGhost(_hovered);
            });
        }

        else if (EntryEditor.HasOwner(entry))
        {
            options.Choice(
                Texts.Line("common.owner"), Editor.Scenario.Players.Select(p => (p.Name, (PlayerId?)p.Id)).Prepend((Texts.Line("editor.click.neutral"), null)),
                OwnerOf(entry), p => _thingOwner = p);
        }

        if (Context.Browser is { } browser && browser.VariantsOf(entry).Count is > 1 and var count)
        {
            var random = new CheckBox
            {
                Text = Texts.Key("editor.click.random-variant"), ButtonPressed = _randomVariant,
                TooltipText = Texts.Line("editor.click.random-variant-tip", ("count", count), ("group", entry.Group)),
            };
            random.Toggled += on =>
            {
                _randomVariant = on;
                ShowGhost(_hovered);
                Context.Say(ClickHint);
            };
            options.Add(random);
        }

        if (entry.Footprint.HasVisit && entry.Placement != BrowserPlacement.Hero)
        {
            var snap = new CheckBox
            {
                Text = Texts.Key("editor.click.snap"), ButtonPressed = _snapToRoad,
                TooltipText = Texts.Line("editor.click.snap-tip", ("tiles", EntryEditor.SnapReach)),
            };
            snap.Toggled += on =>
            {
                _snapToRoad = on;
                ShowGhost(_hovered);
                Context.Say(ClickHint);
            };
            options.Add(snap);
        }

        // What a click does is the status bar's (ClickHint) and the ghost's to say: the browser below keeps the room.
    }

    public override void Hover(MapPosition? tile)
    {
        if (tile != _hovered)
        {
            ShowGhost(tile);
        }
    }

    public override void Press(MapPosition tile)
    {
        if (Entry is not { } entry)
        {
            Context.Say(Texts.Line("editor.click.pick-first"));
            return;
        }

        if (Context.Report(Editor.Placing.PlaceAny(Variants(entry), tile, _snapToRoad, out var placed, out var chosen, OwnerOf(entry))))
        {
            Context.Choice.NotePlaced(entry); // the chosen entry goes to Recent, not the variant drawn
            if (chosen != entry)
            {
                Context.Say(Texts.Line("editor.click.placed", ("object", chosen!.Name)));
            }

            if (placed.Hero is { } hero)
            {
                Context.Inspect(hero);
            }
        }

        ShowGhost(tile);
    }

    public override void Drag(MapPosition tile) => Hover(tile);

    public override void Refresh() => ShowGhost(_hovered);

    public override void Cancel() => ShowGhost(null);

    private void ShowGhost(MapPosition? tile)
    {
        _hovered = tile;
        Context.Marks?.ShowMove(tile is { } at && Entry is { } entry ? Editor.Placing.Preview(Variants(entry), at, _snapToRoad, OwnerOf(entry)).Check : null);
    }
}

/// <summary>Places a monster guard; before the click a ghost shows its cell, red where it does not fit (ADR-290).</summary>
public sealed class MonsterTool(EditorToolContext context) : EditorTool(context)
{
    private string _creature = MonsterGuard.DefaultCreature;
    private MapPosition? _hovered;

    /// <summary>Null: rolled from the tier at game start.</summary>
    private int? _count;
    private GuardDisposition _disposition = GuardDisposition.Aggressive;

    public override string Id => "monster";

    public override string Name => Texts.Line("editor.tool.monster");

    public override Key? Shortcut => Key.N;

    public override string ClickHint => Texts.Line("editor.click.monster-hint");

    public override UiIcon? Icon => UiIcon.ToolMonster;

    public override void BuildOptions(ToolOptions options)
    {
        options.Picker(Texts.Line("editor.click.creature"), PickerItems.Creatures(Editor.Scenario), _creature, c =>
        {
            _creature = c;
            ShowGhost(_hovered);
        });
        var count = new SpinBox { MinValue = 0, MaxValue = 999, Value = _count ?? 0, TooltipText = Texts.Key("editor.click.count-tip") };
        count.ValueChanged += v => _count = v > 0 ? (int)v : null;
        options.Labelled(Texts.Line("editor.click.count"), count);
        options.Choice(Texts.Line("editor.click.disposition"), Enum.GetValues<GuardDisposition>().Select(d => (d.Name(), d)), _disposition,
            d => _disposition = d);
    }

    public override void Hover(MapPosition? tile)
    {
        if (tile != _hovered)
        {
            ShowGhost(tile);
        }
    }

    public override void Press(MapPosition tile)
    {
        Context.Report(Editor.Monsters.Place(tile, _creature, _count, _disposition, neverFlees: false, out _));
        ShowGhost(tile);
    }

    public override void Drag(MapPosition tile) => Hover(tile);

    public override void Refresh() => ShowGhost(_hovered);

    public override void Cancel() => ShowGhost(null);

    private void ShowGhost(MapPosition? tile)
    {
        _hovered = tile;
        Context.Marks?.ShowMove(tile is { } at ? Editor.Monsters.Check(at, _creature) : null);
    }
}

/// <summary>
/// Places a hero of the chosen player and opens it in the inspector; before the click a ghost shows its tile, red where it does not fit
/// (ADR-290).
/// </summary>
public sealed class HeroTool(EditorToolContext context) : EditorTool(context)
{
    private PlayerId _owner = context.Editor.Scenario.Players[0].Id;
    private MapPosition? _hovered;

    public override string Id => "hero";

    public override string Name => Texts.Line("editor.tool.hero");

    public override Key? Shortcut => Key.H;

    public override string ClickHint => Texts.Line("editor.click.hero-hint");

    public override UiIcon? Icon => UiIcon.Hero;

    /// <summary>The player a hero is placed for: the picked one, or the first when that player has left the map.</summary>
    private PlayerId Owner => Editor.Scenario.HasPlayer(_owner) ? _owner : Editor.Scenario.Players[0].Id;

    public override void BuildOptions(ToolOptions options) =>
        options.Choice(Texts.Line("common.owner"), Editor.Scenario.Players.Select(p => (p.Name, p.Id)), Owner, p =>
        {
            _owner = p;
            ShowGhost(_hovered);
        });

    public override void Hover(MapPosition? tile)
    {
        if (tile != _hovered)
        {
            ShowGhost(tile);
        }
    }

    public override void Press(MapPosition tile)
    {
        if (Context.Report(Editor.Heroes.Place(Owner, tile, Texts.Line("editor.click.hero-name", ("number", Editor.Scenario.NextHeroId().Value)), out var placed)))
        {
            Context.Inspect(placed);
        }

        ShowGhost(tile);
    }

    public override void Drag(MapPosition tile) => Hover(tile);

    public override void Refresh() => ShowGhost(_hovered);

    public override void Cancel() => ShowGhost(null);

    private void ShowGhost(MapPosition? tile)
    {
        _hovered = tile;
        Context.Marks?.ShowMove(tile is { } at && Editor.Heroes.CanPlace(Owner, at) is var fits ? new MoveCheck(fits, [new MoveCell(at, fits == EditResult.Ok)]) : null);
    }
}

/// <summary>
/// Links gates: the first click picks a two-way gate or a one-way entrance, the second its partner or exit. While the tool is picked the
/// map draws every link as an arrow (ADR-290), and the gate picked first is outlined until the second click or Escape.
/// </summary>
public sealed class LinkGatesTool(EditorToolContext context) : EditorTool(context)
{
    private MapObjectId? _from;

    public override string Id => "linkgates";

    public override string Name => Texts.Line("editor.tool.linkgates");

    public override Key? Shortcut => Key.K;

    public override string ClickHint => Texts.Line("editor.click.link-hint");

    public override UiIcon? Icon => UiIcon.ToolLinkGates;

    /// <summary>Whether a gate is picked and waits for its partner: Escape drops it first (ADR-290).</summary>
    public override bool IsBusy => _from is not null;

    public override void BuildOptions(ToolOptions options) => options.Hint(Texts.Line("editor.click.link-tip"));

    public override void Activate() => Context.Marks?.ShowLinks(true);

    /// <summary>The map's views were made again (a resize) or the map changed: the arrows and the picked gate's outline again.</summary>
    public override void Refresh()
    {
        Context.Marks?.ShowLinks(true);
        if (_from is { } from && Editor.Scenario.FindObject(from) is { } picked)
        {
            Context.Marks?.ShowBrush([.. picked.OccupiedCells().Select(c => c.Position)]);
        }
        else
        {
            Drop(); // the picked gate went (an undo, a crop)
        }
    }

    public override void Cancel()
    {
        Context.Marks?.ShowLinks(false);
        Drop();
    }

    public override void Abort()
    {
        Drop();
        Context.Say(Texts.Line("editor.click.linking-dropped"));
    }

    private void Drop()
    {
        _from = null;
        Context.Marks?.ShowBrush(null);
    }

    public override void Press(MapPosition tile)
    {
        var clicked = Editor.Scenario.ObjectCellAt(tile)?.Object;
        if (_from is not { } from)
        {
            if (clicked is TwoWayGate or OneWayGateEntrance)
            {
                _from = clicked.Id;
                Context.Marks?.ShowBrush([.. clicked.OccupiedCells().Select(c => c.Position)]);
                Context.Say(Texts.Line("editor.click.linking", ("gate", EditorToolContext.NameOf(clicked))));
            }
            else
            {
                Context.Say(Texts.Line("editor.click.link-first"));
            }

            return;
        }

        Drop();
        var source = Editor.Scenario.GetObject(from);
        Context.Report(clicked is null ? EditResult.InvalidTarget
            : source is OneWayGateEntrance ? Editor.Objects.SetGateExit(from, clicked.Id)
            : Editor.Objects.LinkGates(from, clicked.Id));
    }
}

/// <summary>Buries the Grail where clicked, or takes it away when its cell is clicked again (ADR-140).</summary>
public sealed class GrailTool(EditorToolContext context) : EditorTool(context)
{
    public override string Id => "grail";

    public override string Name => Texts.Line("editor.tool.grail");

    public override Key? Shortcut => Key.B;

    public override string ClickHint => Texts.Line("editor.click.grail-hint");

    public override UiIcon? Icon => UiIcon.ToolGrail;

    public override void BuildOptions(ToolOptions options) => options.Hint(
        Texts.Line("editor.click.grail-tip"));

    public override void Press(MapPosition tile) => Context.Report(Editor.Map.SetGrail(Editor.Scenario.Grail.Position == tile ? null : tile));
}
