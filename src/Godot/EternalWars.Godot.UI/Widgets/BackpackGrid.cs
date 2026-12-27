using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>A backpack cell: the artifact's place in the hero's backpack, or none for an empty cell.</summary>
public sealed record BackpackPlace(int? Index, Core.Domain.Common.ArtifactId? Artifact);

/// <summary>
/// The backpack as a paged grid of <see cref="ArtifactTile"/>s (ADR-407, HXS-9): its count ("17/50"), a sort (slot, tier, value, newest) and a
/// filter by slot kind, and pages turned by the arrows or the wheel. The sort and the filter change only the view (<see cref="ArtifactOrder"/>),
/// never the backpack; the screen keeps them (<see cref="ViewChanged"/>). The cells stay from one <see cref="Show"/> to the next, so a screen
/// binds their clicks once (<see cref="Tiles"/>) and reads at the time of the click what a cell holds (<see cref="PlaceOf"/>), which changes
/// with every page, sort and filter; the empty cells take what is dropped into the backpack.
/// </summary>
public partial class BackpackGrid : VBoxContainer
{
    private static readonly BackpackSort[] Sorts = Enum.GetValues<BackpackSort>();
    private static readonly ArtifactSlot[] Kinds = [.. ArtifactSlots.All];

    private readonly Label _count = new();
    private readonly LineEdit _search = new() { PlaceholderText = Texts.Key("inventory.search"), ClearButtonEnabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _sort = new();
    private readonly OptionButton _filter = new();
    private readonly Button _previous = new Button { Text = Texts.Key("widget.backpack-grid.previous-page") }.WithIcon(UiIcon.ArrowLeft, UiIcons.ButtonSize);
    private readonly Button _next = new Button { Text = Texts.Key("widget.backpack-grid.next-page") }.WithIcon(UiIcon.ArrowRight, UiIcons.ButtonSize);
    private readonly Label _page = new();
    private readonly GridContainer _grid = new();
    private readonly ArtifactTile[] _tiles;
    private readonly BackpackPlace[] _places;
    private GameState? _state;
    private Hero? _hero;
    private Func<ArtifactDefinition, string>? _details;
    private Func<BackpackPlace, DropMark>? _mark;
    private Color? _destination;
    private int _pageIndex;
    private readonly ScrollContainer? _scroll;
    private readonly int _tileSize;

    /// <param name="columns">Cells in a row (10 on the hero screen, 8 at small sizes).</param>
    /// <param name="rows">Rows on a page.</param>
    /// <param name="tile">A cell's side in pixels.</param>
    public BackpackGrid(int columns = 10, int rows = 2, int tile = ArtifactTile.DefaultSize, bool scrolling = false)
    {
        _tileSize = tile;
        var header = new HBoxContainer();
        var singleRow = scrolling && rows == 1;
        header.AddThemeConstantOverride("separation", singleRow ? UiSpacing.Cell : UiSpacing.Gap);
        if (singleRow)
        {
            _sort.SizeFlagsStretchRatio = 1.25f; // allow for the sort icon beside the selected order
            header.AddChild(_count);
            header.AddChild(_search);
        }
        else if (scrolling)
        {
            var heading = new HBoxContainer();
            heading.AddChild(_count);
            heading.AddChild(_search);
            AddChild(heading);
        }
        else
        {
            header.AddChild(_count);
            header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        }
        var sortIcon = UiIcons.Get(UiIcon.Sort); // a drop-down shows its chosen item's icon, so every item has it
        foreach (var _ in Sorts)
        {
            _sort.AddIconItem(sortIcon, ""); // no icon when its file is missing
        }

        _sort.Rewritten(sorts =>
        {
            for (var i = 0; i < Sorts.Length; i++)
            {
                sorts.SetItemText(i, Texts.Line("widget.backpack-grid.sort", ("sort", Sorts[i])));
            }
        });
        _filter.AddItem(Texts.Key("widget.backpack-grid.all-slots"));
        foreach (var kind in Kinds)
        {
            _filter.AddItem(EnumNames.Key(kind));
        }

        _sort.ItemSelected += index =>
        {
            Sort = Sorts[index];
            ViewChanged?.Invoke();
        };
        _filter.ItemSelected += index =>
        {
            Filter = index == 0 ? null : Kinds[index - 1];
            ViewChanged?.Invoke();
        };
        _previous.Pressed += () => Turn(-1);
        _next.Pressed += () => Turn(1);
        header.AddChild(_sort);
        if (scrolling)
        {
            foreach (var choice in new[] { _sort, _filter })
            {
                // They share the grid's width: as wide as its longest words, a language's own would push the other hero off the exchange screen.
                (choice.FitToLongestItem, choice.ClipText, choice.SizeFlagsHorizontal) = (false, true, SizeFlags.ExpandFill);
                choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            }
        }

        if (!singleRow && UiIcons.Get(UiIcon.Filter) is { } funnel)
        {
            header.AddChild(new TextureRect { Texture = funnel, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Ignore });
        }

        header.AddChild(_filter);
        header.AddChild(_previous);
        header.AddChild(_page);
        header.AddChild(_next);
        _previous.Visible = _page.Visible = _next.Visible = !scrolling;
        AddChild(header);
        if (!scrolling)
        {
            AddChild(_search);
        }

        _search.TextChanged += _ =>
        {
            _pageIndex = 0;
            if (_scroll is not null)
            {
                _scroll.ScrollVertical = 0;
            }

            Refresh();
        };

        _grid.Columns = columns;
        _grid.Resized += QueueRedraw;
        var gap = singleRow ? UiSpacing.CompactBackpackGap : UiSpacing.Cell;
        _grid.AddThemeConstantOverride("h_separation", gap);
        _grid.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        if (scrolling)
        {
            _scroll = new ScrollContainer
            {
                FollowFocus = true,
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto, // only while the shown rows do not fit (ADR-463)
                SizeFlagsVertical = SizeFlags.ExpandFill,
            };
            var barWidth = _scroll.GetVScrollBar().GetCombinedMinimumSize().X;
            if (rows == 1)
            {
                _scroll.CustomMinimumSize = UiSizes.Height(tile);
                _scroll.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                _scroll.Resized += () =>
                {
                    var available = _scroll.Size.X - barWidth + gap;
                    _grid.Columns = Math.Max(1, (int)(available / (tile + gap)));
                };
            }
            else
            {
                _scroll.CustomMinimumSize = UiSizes.Width(columns * tile + (columns - 1) * UiSpacing.Cell + barWidth);
            }
            AddChild(_scroll);
            _scroll.AddChild(_grid);
            _scroll.Resized += Refresh; // as many rows as the box holds
        }
        else
        {
            AddChild(_grid);
            _grid.GuiInput += Wheel;
        }

        _tiles = new ArtifactTile[scrolling ? ArtifactSlots.BackpackSize : columns * rows];
        _places = new BackpackPlace[_tiles.Length];
        for (var i = 0; i < _tiles.Length; i++)
        {
            var cell = _tiles[i] = new ArtifactTile(tile);
            cell.Draw += () =>
            {
                if (_destination is { } colour && (cell.IsHovered() || cell.HasFocus(ignoreHiddenFocus: true)))
                {
                    cell.DrawRect(new Rect2(Vector2.Zero, cell.Size).Grow(-3), colour with { A = 0.32f });
                }
            };
            if (!scrolling)
            {
                _tiles[i].GuiInput += Wheel;
            }
            _places[i] = new BackpackPlace(null, null);
            _grid.AddChild(_tiles[i]);
        }
    }

    /// <summary>The player changed the sort or the filter (the screen remembers them, HXS-9).</summary>
    public event Action? ViewChanged;

    /// <summary>The cells show anew (a show, a page, a sort or a filter): what a screen lays over them (the exchange's hover badges) goes again.</summary>
    public event Action? TilesShown;

    /// <summary>The view's order.</summary>
    public BackpackSort Sort
    {
        get => Sorts[Math.Max(0, _sort.Selected)];
        set
        {
            _sort.Select(Array.IndexOf(Sorts, value));
            if (_scroll is not null)
            {
                _scroll.ScrollVertical = 0;
            }
            _pageIndex = 0;
            Refresh();
        }
    }

    /// <summary>The slot kind shown, or null for all (also the filter by a click on an empty doll slot).</summary>
    public ArtifactSlot? Filter
    {
        get => _filter.Selected <= 0 ? null : Kinds[_filter.Selected - 1];
        set
        {
            _filter.Select(value is { } kind ? Array.IndexOf(Kinds, kind) + 1 : 0);
            if (_scroll is not null)
            {
                _scroll.ScrollVertical = 0;
            }
            _pageIndex = 0;
            Refresh();
        }
    }

    /// <summary>The page shown, from 0.</summary>
    public int Page => _pageIndex;

    /// <summary>What <paramref name="tile"/> holds now: its place in the backpack, or none for an empty cell.</summary>
    public BackpackPlace PlaceOf(ArtifactTile tile) => _places[Array.IndexOf(_tiles, tile)];

    /// <summary>The shown page's cells and their tiles, in reading order: a snapshot, until the next page, sort or filter.</summary>
    public IReadOnlyList<(BackpackPlace Place, ArtifactTile Tile)> Places => [.. _places.Zip(_tiles)];

    /// <summary>The cells' tiles, for a window's focus order.</summary>
    public IReadOnlyList<ArtifactTile> Tiles => _tiles;

    /// <summary>The sort, filter and page buttons, for a window's focus order.</summary>
    public IReadOnlyList<Control> Controls => [_search, _sort, _filter, _previous, _next];

    /// <summary>
    /// Shows <paramref name="hero"/>'s backpack in the view's order; <paramref name="details"/> gives an artifact's tooltip lines after its name
    /// (what it gives, the compare with what it would replace).
    /// </summary>
    public void Show(GameState state, Hero hero, Func<ArtifactDefinition, string>? details = null)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        ArgumentNullException.ThrowIfNull(hero);
        if (_scroll is not null && _hero?.Id != hero.Id)
        {
            _scroll.ScrollVertical = 0;
        }
        if (_hero?.Id != hero.Id)
        {
            _search.Text = "";
            _pageIndex = 0;
        }

        _hero = hero;
        _details = details;
        Refresh();
    }

    /// <summary>Marks individual places or outlines a receiving backpack as a single target, including after scrolling or filtering.</summary>
    public void Mark(Func<BackpackPlace, DropMark>? mark, Color? destination = null)
    {
        _mark = mark;
        if (_destination != destination)
        {
            _destination = destination;
            QueueRedraw();
            foreach (var tile in _tiles)
            {
                tile.QueueRedraw();
            }
        }

        for (var i = 0; i < _tiles.Length; i++)
        {
            _tiles[i].Mark(mark?.Invoke(_places[i]) ?? DropMark.None);
        }
    }

    public override void _Draw()
    {
        if (_destination is { } colour)
        {
            // The scroller can be wider than the cells and shorter than their full contents.
            var area = _scroll is null ? _grid.GetRect() : new Rect2(_scroll.Position, _grid.Size.Min(_scroll.Size));
            DrawRect(area.Grow(UiSpacing.Cell), colour, filled: false, width: BevelFrame.HighlightWidth);
        }
    }

    private int PageCount(int shown) => Math.Max(1, (shown + _tiles.Length - 1) / _tiles.Length);

    private void Turn(int by)
    {
        _pageIndex += by;
        Refresh();
    }

    private void Wheel(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel)
        {
            var by = wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1;
            if (!(by < 0 ? _previous : _next).Disabled)
            {
                Turn(by);
            }

            _grid.AcceptEvent();
        }
    }

    private void Refresh()
    {
        if (_state is null || _hero is null)
        {
            return;
        }

        var backpack = _hero.Artifacts.Backpack;
        var order = ArtifactOrder.Of(_state.Artifacts, backpack, Sort, Filter);
        if (_search.Text.Trim() is { Length: > 0 } query)
        {
            order = [.. order.Where(index => Texts.Shown(_state.Artifacts.Get(backpack[index]).Name).Contains(query, StringComparison.OrdinalIgnoreCase))];
        }

        var pages = PageCount(order.Count);
        _pageIndex = Math.Clamp(_pageIndex, 0, pages - 1);
        _count.Text = Texts.Line("widget.backpack-grid.count", ("count", backpack.Count),
            ("size", ArtifactSlots.BackpackSize)) + (Filter is { } kind ? $" · {order.Count} {kind.Name()}" : "");
        _page.Text = $"{_pageIndex + 1}/{pages}";
        _previous.Disabled = _pageIndex == 0;
        _next.Disabled = _pageIndex >= pages - 1;
        for (var i = 0; i < _tiles.Length; i++)
        {
            var at = _pageIndex * _tiles.Length + i;
            if (at < order.Count)
            {
                var index = order[at];
                var artifact = _state.Artifacts.Get(backpack[index]);
                _places[i] = new BackpackPlace(index, artifact.Id);
                _tiles[i].Show(artifact, null, _details is { } details ? () => details(artifact) : null);
            }
            else
            {
                _places[i] = new BackpackPlace(null, null);
                _tiles[i].Show(null, null);
            }
        }

        if (_scroll is not null)
        {
            // The rows the box holds, more only as the artifacts need them with an empty cell after them: the scroll bar shows only then.
            var fit = Math.Max(1, (int)((_scroll.Size.Y + UiSpacing.Cell) / (_tileSize + UiSpacing.Cell)));
            var needed = order.Count / _grid.Columns + 1;
            var shown = Math.Min(_tiles.Length, Math.Max(fit, needed) * _grid.Columns);
            for (var i = 0; i < _tiles.Length; i++)
            {
                _tiles[i].Visible = i < shown;
            }
        }

        Mark(_mark, _destination);
        TilesShown?.Invoke();
    }
}
