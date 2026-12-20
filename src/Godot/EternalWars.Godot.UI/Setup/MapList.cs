using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>The new-game screen's category filters, in their order.</summary>
internal enum MapTab
{
    Scenarios = 1, // zero is the "All maps" item
    RandomMaps,
    Arenas,
    Tournaments,
    Campaign,
}

/// <summary>A hand-made map or random map template, with its category and size classes (<see cref="MapSizeClass"/>).</summary>
internal sealed record MapEntry(string Name, MapTab Category, ScenarioChoice? Map, RandomMapChoice? Template, IReadOnlyList<int> Sizes);

/// <summary>
/// The new-game screen's map browser (ADR-201, ADR-204): one searchable list across categories, with sort, size and category filters. Selection is
/// kept when its map remains visible, so sorting does not reset setup.
/// </summary>
internal sealed class MapList
{
    private const int AllCategories = 0; // OptionButton reserves -1 for automatic IDs.

    private readonly List<MapEntry> _entries = [];
    private readonly Dictionary<MapTab, MapEntry> _lastSelected = [];
    private readonly Button _sortByName = new() { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly Button _sortBySize = new() { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly OptionButton _sizeFilter = new() { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly OptionButton _categoryFilter = new() { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly LineEdit _search = new() { PlaceholderText = Texts.Key("maps.search"), ClearButtonEnabled = true };
    private MapListView _view = MapListView.Default;
    private int _category = AllCategories;
    private MapEntry? _preferred;

    /// <summary>Every map that passes the current filters, as one selectable list.</summary>
    public VBoxContainer List { get; } = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

    /// <summary>The map chosen; null when the filters show none.</summary>
    public MapEntry? Selected { get; private set; }

    /// <summary>The player chose a map, or a filter chose another.</summary>
    public event Action<MapEntry>? Chosen;

    /// <summary>The list shows no map: its category and why it is empty.</summary>
    public event Action<string, string>? NoneShown;

    /// <summary>The player sorted or filtered the list (ADR-204).</summary>
    public event Action<MapListView>? ViewChanged;

    /// <summary>
    /// Lists the maps and templates together, sorted and filtered as <paramref name="view"/> says. The first choice is preferred when the browser
    /// opens (a map given with --map comes first).
    /// </summary>
    public void Bind(IReadOnlyList<ScenarioChoice> choices, IReadOnlyList<RandomMapChoice> templates, MapListView view)
    {
        _view = view;
        _entries.Clear();
        _lastSelected.Clear();
        Selected = null;
        _preferred = null;
        _category = AllCategories;
        foreach (var choice in choices)
        {
            var size = MapSizeClass.Of(choice.Width, choice.Height);
            var entry = new MapEntry(choice.Name, TabOf(choice.Kind), choice, null, size is { } s ? [s] : []);
            _entries.Add(entry);
            _preferred ??= entry;
        }

        foreach (var template in templates)
        {
            var category = template.Tournament ? MapTab.Tournaments : MapTab.RandomMaps;
            _entries.Add(new MapEntry(template.Name, category, null, template, MapSizeClass.OfTemplate(template.Sizes)));
        }
    }

    /// <summary>
    /// The sort buttons and filters above the list (ADR-204): pressing the active sort again reverses it. The app keeps the sort and size filter.
    /// </summary>
    public VBoxContainer Controls()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Row);
        var sort = new HBoxContainer();
        sort.AddThemeConstantOverride("separation", UiSpacing.Gap);
        sort.AddChild(new Label { Text = Texts.Key("maps.sort") });
        sort.AddChild(_sortByName);
        sort.AddChild(_sortBySize);
        _sortByName.Pressed += () => ChangeView(_view.Pressed(MapSort.Name));
        _sortBySize.Pressed += () => ChangeView(_view.Pressed(MapSort.Size));
        box.AddChild(sort);

        _sizeFilter.AddItem(Texts.Key("maps.size.all"), MapListView.AllSizes);
        foreach (var size in Core.Domain.Map.MapSizes.Standard)
        {
            _sizeFilter.AddItem($"{size}×{size}", size);
        }

        _sizeFilter.TooltipText = Texts.Key("maps.size.tip");
        _sizeFilter.ItemSelected += index => ChangeView(_view.Filtered(_sizeFilter.GetItemId((int)index)));
        var filter = new HBoxContainer();
        filter.AddThemeConstantOverride("separation", UiSpacing.Gap);
        filter.AddChild(new Label { Text = Texts.Key("maps.size") });
        filter.AddChild(_sizeFilter);
        box.AddChild(filter);

        var categories = new HBoxContainer();
        categories.AddThemeConstantOverride("separation", UiSpacing.Gap);
        categories.AddChild(new Label { Text = Texts.Key("maps.category") });
        _categoryFilter.AddItem(CategoryLabel(null), AllCategories);
        foreach (var category in Enum.GetValues<MapTab>())
        {
            _categoryFilter.AddItem(CategoryLabel(category), (int)category);
        }

        _categoryFilter.ItemSelected += index => ChangeCategory(_categoryFilter.GetItemId((int)index));
        categories.AddChild(_categoryFilter);
        box.AddChild(categories);

        box.AddChild(_search);
        _search.TextChanged += _ =>
        {
            ShowList();
        };
        ShowListControls();
        return box;
    }

    /// <summary>Shows the preferred opening choice, or the first map in the combined list.</summary>
    public void Open() => ShowList();

    private static MapTab TabOf(MapKind kind) => kind switch
    {
        MapKind.Arena => MapTab.Arenas,
        MapKind.Tournament => MapTab.Tournaments,
        MapKind.Campaign => MapTab.Campaign,
        _ => MapTab.Scenarios,
    };

    private static string CategoryLabel(MapTab? category) => Texts.Key(category switch
    {
        null => "maps.category.all",
        MapTab.Scenarios => "maps.category.scenarios",
        MapTab.RandomMaps => "maps.category.random",
        MapTab.Arenas => "maps.category.arenas",
        MapTab.Tournaments => "maps.category.tournaments",
        _ => "maps.category.campaign",
    });

    /// <summary>What an empty category says in place of a map.</summary>
    private static string EmptyCategory(MapTab? category) => Texts.Key(category switch
    {
        null => "maps.empty.all",
        MapTab.Campaign => "maps.empty.campaign",
        MapTab.Arenas => "maps.empty.arenas",
        MapTab.Tournaments => "maps.empty.tournaments",
        MapTab.RandomMaps => "maps.empty.random",
        _ => "maps.empty.scenarios",
    });

    /// <summary>Maps that pass category, size and search filters, in the chosen order (ADR-204).</summary>
    private IReadOnlyList<MapEntry> Shown() => _view.Arrange(_entries, e => e.Name, e => e.Sizes)
        .Where(e => _category == AllCategories || (int)e.Category == _category)
        .Where(e => e.Name.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The sort buttons and the size filter as the view is: the active sort pressed, with its direction.</summary>
    private void ShowListControls()
    {
        var byName = _view.Sort == MapSort.Name;
        _sortByName.SetPressedNoSignal(byName);
        _sortBySize.SetPressedNoSignal(!byName);
        _sortByName.Text = !byName ? Texts.Key("maps.sort.name") : Texts.Key(_view.Reversed ? "maps.sort.name-descending" : "maps.sort.name-ascending");
        _sortBySize.Text = byName ? Texts.Key("maps.sort.size") : Texts.Key(_view.Reversed ? "maps.sort.size-descending" : "maps.sort.size-ascending");
        _sortByName.TooltipText = Texts.Key(byName ? "maps.sort.name.active-tip" : "maps.sort.name.tip");
        _sortBySize.TooltipText = Texts.Key(!byName ? "maps.sort.size.active-tip" : "maps.sort.size.tip");
        _sizeFilter.Select(_sizeFilter.GetItemIndex(_view.Size));
        _categoryFilter.Select(_categoryFilter.GetItemIndex(_category));
    }

    /// <summary>The player changed a saved sort or size filter.</summary>
    private void ChangeView(MapListView view)
    {
        _view = view;
        ShowListControls();
        ShowList();
        ViewChanged?.Invoke(view);
    }

    private void ChangeCategory(int category)
    {
        _category = category;
        ShowListControls();
        ShowList();
    }

    /// <summary>
    /// Shows the single list. Keep the current selection when it remains visible; otherwise reopen that category's last map, then the preferred map,
    /// then the first listed. Sorting never replaces a still-visible setup.
    /// </summary>
    private void ShowList()
    {
        List.ClearChildren(detach: true);
        var group = new ButtonGroup();
        var entries = Shown();
        var category = _category == AllCategories ? (MapTab?)null : (MapTab)_category;
        var chosen = Selected is not null && entries.Contains(Selected) ? Selected
            : category is { } tab && _lastSelected.TryGetValue(tab, out var last) && entries.Contains(last) ? last
            : _category == AllCategories && _preferred is not null && entries.Contains(_preferred) ? _preferred
            : entries.Count > 0 ? entries[0] : null;
        foreach (var entry in entries)
        {
            var button = new Button
            {
                Text = entry.Name,
                ToggleMode = true,
                ButtonGroup = group,
                Alignment = HorizontalAlignment.Left,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = entry.Name,
                ButtonPressed = entry == chosen,
            };
            button.Pressed += () => Select(entry);
            List.AddChild(button);
        }

        if (chosen is not null)
        {
            if (chosen != Selected)
            {
                Select(chosen);
            }

            return;
        }

        Selected = null;
        var inCategory = category is { } selectedCategory ? _entries.Where(e => e.Category == selectedCategory).ToList() : _entries;
        var why = inCategory.Count == 0 ? EmptyCategory(category)
            : !string.IsNullOrWhiteSpace(_search.Text) ? Texts.Key("maps.no-match")
            : Texts.Line("maps.no-size-match", ("size", _view.Size));
        NoneShown?.Invoke(category is null ? CategoryLabel(null) : CategoryLabel(category), why);
    }

    private void Select(MapEntry entry)
    {
        Selected = entry;
        _lastSelected[entry.Category] = entry;
        Chosen?.Invoke(entry);
    }
}
